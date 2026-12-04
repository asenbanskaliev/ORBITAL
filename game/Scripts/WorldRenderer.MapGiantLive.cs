using System;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Dos CanvasItems del banco de Júpiter #261, más dos sólo si hay anillos;
    // un disco activo, no un renderizador por cuerpo. Sin lectura GPU->CPU.
    private Rid _giantBackdrop, _giantDisc, _giantRingFar, _giantRingNear;
    private ShaderMaterial? _giantMaterial, _giantRingMaterial;
    private Texture2D? _giantQuad;
    private readonly Texture2D?[] _giantSurfaces = new Texture2D?[4];
    private readonly bool[] _giantMissing = new bool[4];
    private Texture2D? _giantRingFarTexture, _giantRingNearTexture;
    private (Vector2 Size, Vector2 Center, float Radius, int Slot, bool Rings)? _giantGeometry;
    private CelestialBody? _giantBody;
    private bool _giantVisible;
    private bool _giantLightsValid;
    private double _giantLastTime = double.NaN;
    private static readonly (Vector2 Axis, Vector3 Rim, float Strength, float Shear, double DriftPeriod)[] GiantProfiles =
    {
        (new(-.10f, .10f), new(.87f, .64f, .41f), .18f, .040f, 106), // Júpiter: fotocapa y bandas
        (new(-.21f, .40f), new(.89f, .71f, .46f), .18f, .018f, 151), // Saturno: bandas bajas en contraste
        (new(-1.22f, .42f), new(.47f, .78f, .76f), .22f, .007f, 238), // Urano: tapa polar y neblina
        (new(-.18f, .19f), new(.41f, .70f, .84f), .20f, .025f, 182), // Neptuno: velos y bandas discretas
    };

    internal bool MapGiantLiveEnabled { get; set; }
        = System.Environment.GetEnvironmentVariable("ORS_GIANT_LIVE_OFF") != "1";
    internal bool MapGiantLiveSaturnEnabled { get; set; } = true;
    internal bool MapGiantLiveShimmerEnabled { get; set; } = true;
    internal double MapGiantWarpSpeed { get; set; } = 1;
    internal bool MapGiantLiveRingShadowEnabled { get; set; } = true;
    internal int MapGiantLiveMaterials { get; private set; }
    internal int MapGiantLiveMapLoads { get; private set; }
    internal int MapGiantLiveUpdates { get; private set; }
    internal bool MapGiantLiveVisible => _giantVisible;
    internal Vector3 MapGiantSun { get; private set; }
    internal float MapGiantLongitude { get; private set; }

    private bool TryDrawLiveGiant(Vector2 size)
    {
        if (!MapGiantLiveEnabled || !MapMode || SystemView || Sim is null || _mapPlanetLegacyLook
            || !MapPlanetVolumeEnabled || MapPlanetVolumeForceUnavailableForTest
            || !IsInsideTree() || !IsVisibleInTree() || DisplayServer.GetName() == "headless")
            return HideLiveGiant();
        CelestialBody body = Sim.CurrentBody;
        int slot = body.CodeName switch { "Jupiter" => 0, "Saturn" => 1, "Uranus" => 2, "Neptune" => 3, _ => -1 };
        if (slot < 0 || _giantMissing[slot] || (slot == 1 && (!MapGiantLiveSaturnEnabled || SaturnRingForceUnavailableForTest)))
            return HideLiveGiant();
        var disc = MapDiscFor(size);
        var center = disc.Center;
        float radius = disc.Radius;
        if (!center.IsFinite() || !float.IsFinite(radius) || radius < MapPlanetVolumeMinRadius
            || !new Rect2(Vector2.Zero, size).Intersects(new Rect2(center - Vector2.One * radius, Vector2.One * radius * 2)))
            return HideLiveGiant();
        bool rings = slot == 1 && SaturnRingEnabled;
        if (rings)
        {
            var ring = Features.RingFor(body.CodeName);
            if (ring is null || Math.Abs(ring.InnerRadius / body.Radius - 1.2) > 1e-6
                || Math.Abs(ring.OuterRadius / body.Radius - 2.3) > 1e-6)
                return HideLiveGiant();
        }

        bool changedBody = !ReferenceEquals(body, _giantBody);
        double time = Sim.Time;
        if (!double.IsFinite(time) || (changedBody && (GetTree().Paused || !TryGiantSun(body, disc, time, out _))))
            return HideLiveGiant();
        if (FindSupplementalPaint(body.CodeName) is not { } paint)
            return HideLiveGiant();

        if (_giantSurfaces[slot] is null)
        {
            _giantSurfaces[slot] = ResourceLoader.Load<Texture2D>(paint.SurfacePath);
            if (_giantSurfaces[slot] is null)
            {
                _giantMissing[slot] = true;
                return HideLiveGiant();
            }
            MapGiantLiveMapLoads++;
        }
        if (!EnsureLiveGiantCanvas(rings)) return HideLiveGiant();

        if (changedBody)
        {
            var profile = GiantProfiles[slot];
            _giantMaterial!.SetShaderParameter("surface_map", _giantSurfaces[slot]!);
            _giantMaterial.SetShaderParameter("axes", profile.Axis);
            _giantMaterial.SetShaderParameter("night", new Vector3(paint.Night.R, paint.Night.G, paint.Night.B));
            _giantMaterial.SetShaderParameter("rim", profile.Rim);
            _giantMaterial.SetShaderParameter("rim_gain", profile.Strength);
            _giantMaterial.SetShaderParameter("shear", profile.Shear);
            _giantBody = body;
            _giantLightsValid = false;
        }
        bool motion = MapGiantWarpSpeed > 0 && MapGiantWarpSpeed <= 5 && !GetTree().Paused;
        bool shadow = rings && MapGiantLiveRingShadowEnabled && SaturnRingShadowEnabled;
        if (_giantGeometry?.Rings != rings || _giantLastShadow != shadow || changedBody)
        {
            _giantMaterial!.SetShaderParameter("ring_shadow", shadow);
            _giantLastShadow = shadow;
        }
        if (!_giantLightsValid || (motion && time != _giantLastTime))
        {
            if (!TryGiantSun(body, disc, time, out var sun) || !double.IsFinite(body.RotationAt(time)))
                return HideLiveGiant();
            MapGiantSun = sun;
            MapGiantLongitude = (float)Math.IEEERemainder(body.RotationAt(time), Math.Tau);
            _giantMaterial!.SetShaderParameter("sun_direction", sun);
            _giantMaterial.SetShaderParameter("surface_longitude", MapGiantLongitude);
            double drift = GiantProfiles[slot].DriftPeriod;
            _giantMaterial.SetShaderParameter("band_phase",
                (float)(time % drift / drift * Math.Tau * Math.Sign(body.RotationPeriod)));
            _giantLastTime = time;
            _giantLightsValid = true;
            MapGiantLiveUpdates++;
        }
        // Al acelerar, conserva el Sol y longitud del último cuadro estable,
        // y suprime el brillo azimutal en la corona (igual que el corte #262).
        float strength = motion && radius >= 54 && MapGiantLiveShimmerEnabled ? .22f : 0f;
        if (rings && (changedBody || _giantLastTime != _giantLastRingTime || strength != _giantLastRingStrength
                      || _giantGeometry?.Rings != true))
        {
            _giantRingMaterial!.SetShaderParameter("sun_direction", MapGiantSun);
            _giantRingMaterial.SetShaderParameter("shimmer", strength);
            _giantRingMaterial.SetShaderParameter("ring_phase", (float)(_giantLastTime % 36 * (Math.Tau / 36)));
            _giantLastRingTime = _giantLastTime;
            _giantLastRingStrength = strength;
        }

        var geometry = (size, center, radius, slot, rings);
        if (_giantGeometry is not { } last || last.Size != size || last.Slot != slot || last.Rings != rings
            || last.Center.DistanceSquaredTo(center) > .0016f || Math.Abs(last.Radius - radius) > .04f)
        {
            var margin = Mathf.Max(2.6f, radius * .009f);
            var inner = Mathf.Max(1f, radius - margin);
            var half = Vector2.One * inner;
            RenderingServer.CanvasItemClear(_giantBackdrop);
            RenderingServer.CanvasItemClear(_giantDisc);
            RenderingServer.CanvasItemAddRect(_giantBackdrop, new Rect2(Vector2.Zero, size), SkyColor);
            // El relleno del disco pertenece a la capa del disco, por encima
            // del anillo trasero íntegro, no al fondo.
            RenderingServer.CanvasItemAddCircle(_giantBackdrop, center, radius, paint.Night, false);
            _giantMaterial!.SetShaderParameter("edge_width", Mathf.Clamp(1.6f / inner, .001f, .05f));
            _giantMaterial.SetShaderParameter("ring_scale", inner / radius);
            RenderingServer.CanvasItemAddTextureRect(_giantDisc, new Rect2(center - half, 2 * half), _giantQuad!.GetRid());
            if (rings)
            {
                // La cola trasera queda antes del disco. El círculo del fondo ya
                // se oculta en el anillo trasero mediante el diámetro físico.
                UpdateLiveGiantRingGeometry(center, radius);
            }
            _giantGeometry = geometry;
        }

        ShowLiveGiantRids(true, rings);
        return true;
    }

    private bool _giantLastShadow, _giantRingsVisible;
    private float _giantLastRingStrength = -1;
    private double _giantLastRingTime = double.NaN;

    private bool TryGiantSun(CelestialBody body, MapDisc disc, double time, out Vector3 sun)
    {
        sun = default;
        if (Sim.World.Root.CodeName != "Sun") return false;
        var origin = body.SolarSystemPosition(time);
        var relative = Sim.World.Root.SolarSystemPosition(time) - origin;
        Vector2 projected = MapPoint(disc, relative) - disc.Center;
        double magnitude = Math.Sqrt((double)projected.X * projected.X + (double)projected.Y * projected.Y);
        if (magnitude < 1e-7 || !double.IsFinite(magnitude)) return false;
        // Ejes de pantalla, con Y hacia arriba; el núcleo sólo tiene plano orbital.
        sun = new((float)(projected.X / magnitude), (float)(-projected.Y / magnitude), 0);
        return true;
    }

    private bool EnsureLiveGiantCanvas(bool rings)
    {
        if (_giantMaterial is null)
        {
            var shader = ResourceLoader.Load<Shader>(GiantShaderDirectory + "gigante-directo.gdshader");
            if (shader is null) return false;
            _giantQuad = new GradientTexture2D { Gradient = new Gradient(), Width = 2, Height = 2 };
            _giantMaterial = new ShaderMaterial { Shader = shader };
            TreeExiting += ReleaseLiveGiant;
            _giantBackdrop = NewGiantCanvas(-4);
            _giantDisc = NewGiantCanvas(-2, _giantMaterial);
            MapGiantLiveMaterials++;
        }
        if (rings && _giantRingMaterial is null)
        {
            var shader = ResourceLoader.Load<Shader>(GiantShaderDirectory + "saturno-anillos-directo.gdshader");
            _giantRingFarTexture = ResourceLoader.Load<Texture2D>(SaturnRingPath + "anillo-lejano.webp");
            _giantRingNearTexture = ResourceLoader.Load<Texture2D>(SaturnRingPath + "anillo-cercano.webp");
            if (shader is null || _giantRingFarTexture is null || _giantRingNearTexture is null) return false;
            _giantRingMaterial = new ShaderMaterial { Shader = shader };
            _giantRingFar = NewGiantCanvas(-3, _giantRingMaterial);
            _giantRingNear = NewGiantCanvas(-1, _giantRingMaterial);
            MapGiantLiveMaterials++;
        }
        return true;
    }

    private Rid NewGiantCanvas(int order, ShaderMaterial? material = null)
    {
        Rid item = RenderingServer.CanvasItemCreate();
        RenderingServer.CanvasItemSetParent(item, GetCanvasItem());
        RenderingServer.CanvasItemSetDrawBehindParent(item, true);
        RenderingServer.CanvasItemSetDrawIndex(item, order);
        if (material is not null) RenderingServer.CanvasItemSetMaterial(item, material.GetRid());
        return item;
    }

    private void ShowLiveGiantRids(bool visible, bool rings)
    {
        if (_giantVisible == visible && _giantRingsVisible == (visible && rings)) return;
        _giantRingsVisible = visible && rings;
        if (_giantBackdrop.IsValid) RenderingServer.CanvasItemSetVisible(_giantBackdrop, visible);
        if (_giantDisc.IsValid) RenderingServer.CanvasItemSetVisible(_giantDisc, visible);
        if (_giantRingFar.IsValid) RenderingServer.CanvasItemSetVisible(_giantRingFar, visible && rings);
        if (_giantRingNear.IsValid) RenderingServer.CanvasItemSetVisible(_giantRingNear, visible && rings);
        _giantVisible = visible;
    }

    private bool HideLiveGiant()
    {
        if (_giantVisible) ShowLiveGiantRids(false, false);
        return false;
    }

    private void ReleaseLiveGiant()
    {
        TreeExiting -= ReleaseLiveGiant;
        foreach (Rid item in new[] { _giantBackdrop, _giantDisc, _giantRingFar, _giantRingNear })
            if (item.IsValid) RenderingServer.FreeRid(item);
        _giantBackdrop = _giantDisc = _giantRingFar = _giantRingNear = default;
        _giantMaterial = _giantRingMaterial = null;
        _giantQuad = null;
        _giantGeometry = null;
        _giantBody = null;
        _giantVisible = _giantRingsVisible = false;
    }
}
