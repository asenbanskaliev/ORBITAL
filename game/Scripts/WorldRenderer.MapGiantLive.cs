using System;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Dos CanvasItems detrás de las órbitas, un disco activo y el mismo cielo
    // que los demás mapas. Sin lectura GPU a CPU ni una segunda pasada de fondo.
    private Rid _giantBackdrop, _giantDisc;
    private ShaderMaterial? _giantMaterial;
    private Texture2D? _giantQuad;
    private readonly Texture2D?[] _giantSurfaces = new Texture2D?[3];
    private readonly bool[] _giantMissing = new bool[3];
    private (Vector2 Size, Vector2 Center, float Radius, int Slot, MapSkyMeasureMode Sky)? _giantGeometry;
    private CelestialBody? _giantBody;
    private bool _giantVisible;
    private bool _giantLightsValid;
    private double _giantLastTime = double.NaN;
    private static readonly (Vector2 Axis, Vector3 Rim, float Strength, float Shear, double DriftPeriod)[] GiantProfiles =
    {
        (new(-.10f, .10f), new(.87f, .64f, .41f), .18f, .040f, 106), // Júpiter: fotocapa y bandas
        (new(-1.22f, .42f), new(.47f, .78f, .76f), .22f, .007f, 238), // Urano: tapa polar y neblina
        (new(-.18f, .19f), new(.41f, .70f, .84f), .20f, .025f, 182), // Neptuno: velos y bandas discretas
    };

    internal bool MapGiantLiveEnabled { get; set; }
        = System.Environment.GetEnvironmentVariable("ORS_GIANT_LIVE_OFF") != "1";
    internal double MapGiantWarpSpeed { get; set; } = 1;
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
        int slot = body.CodeName switch { "Jupiter" => 0, "Uranus" => 1, "Neptune" => 2, _ => -1 };
        if (slot < 0 || _giantMissing[slot])
            return HideLiveGiant();
        var disc = MapDiscFor(size);
        var center = disc.Center;
        float radius = disc.Radius;
        if (!center.IsFinite() || !float.IsFinite(radius) || radius < MapPlanetVolumeMinRadius
            || !new Rect2(Vector2.Zero, size).Intersects(new Rect2(center - Vector2.One * radius, Vector2.One * radius * 2)))
            return HideLiveGiant();
        bool changedBody = !ReferenceEquals(body, _giantBody);
        double time = Sim.Time;
        bool frozen = MapPlanetMotionPaused || GetTree().Paused || MapGiantWarpSpeed is <= 0 or > 5;
        if (!double.IsFinite(time) || (changedBody && (frozen || !TryGiantSun(body, disc, time, out _))))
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
        if (!EnsureLiveGiantCanvas()) return HideLiveGiant();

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
        if (!_giantLightsValid || (!frozen && time != _giantLastTime))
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
        var geometry = (size, center, radius, slot, MapSkyBenchmark);
        if (_giantGeometry is not { } last || last.Size != size || last.Slot != slot || last.Sky != MapSkyBenchmark
            || last.Center.DistanceSquaredTo(center) > .0016f || Math.Abs(last.Radius - radius) > .04f)
        {
            var margin = Mathf.Max(2.6f, radius * .009f);
            var inner = Mathf.Max(1f, radius - margin);
            var half = Vector2.One * inner;
            RenderingServer.CanvasItemClear(_giantBackdrop);
            RenderingServer.CanvasItemClear(_giantDisc);
            if (!DrawMapBackdrop(size, _giantBackdrop))
                RenderingServer.CanvasItemAddRect(_giantBackdrop, new Rect2(Vector2.Zero, size), SkyColor);
            // El relleno oscuro del disco sigue encima del único fondo.
            RenderingServer.CanvasItemAddCircle(_giantBackdrop, center, radius, paint.Night, false);
            _giantMaterial!.SetShaderParameter("edge_width", Mathf.Clamp(1.6f / inner, .001f, .05f));
            RenderingServer.CanvasItemAddTextureRect(_giantDisc, new Rect2(center - half, 2 * half), _giantQuad!.GetRid());
            _giantGeometry = geometry;
        }

        ShowLiveGiantRids(true);
        return true;
    }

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

    private bool EnsureLiveGiantCanvas()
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

    private void ShowLiveGiantRids(bool visible)
    {
        if (_giantVisible == visible) return;
        if (_giantBackdrop.IsValid) RenderingServer.CanvasItemSetVisible(_giantBackdrop, visible);
        if (_giantDisc.IsValid) RenderingServer.CanvasItemSetVisible(_giantDisc, visible);
        _giantVisible = visible;
    }

    private bool HideLiveGiant()
    {
        if (_giantVisible) ShowLiveGiantRids(false);
        return false;
    }

    private void ReleaseLiveGiant()
    {
        TreeExiting -= ReleaseLiveGiant;
        foreach (Rid item in new[] { _giantBackdrop, _giantDisc })
            if (item.IsValid) RenderingServer.FreeRid(item);
        _giantBackdrop = _giantDisc = default;
        _giantMaterial = null;
        _giantQuad = null;
        _giantGeometry = null;
        _giantBody = null;
        _giantVisible = false;
    }
}
