using System;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    private const float VenusNearEnter = .19f;
    private const float VenusNearExit = .175f;
    private const double MaxVenusNearWarp = 2500;
    internal const ulong VenusNearIntervalMs = 1000;
    private readonly bool _venusNearDisabled = OS.GetEnvironment("ORS_DIAG_VENUS_NEAR_OFF") == "1";
    private Rid _venusNearBackground, _venusNearDisc;
    private ShaderMaterial? _venusNearMaterial;
    private Texture2D? _venusNearUv;
    private CelestialBody? _venusNearBody;
    private bool _venusNearResourceFailed;
    private (Vector2 Size, Vector2 Center, float Radius, MapSkyMeasureMode Sky, bool Baked)? _venusNearGeometry;
    private (Vector3 Sun, float Phase)? _venusNearSample;
    private ulong _venusNearSampleStamp;
    internal bool VenusNearClockAvailable { get; set; }
    internal Func<bool>? ReadVenusPauseForTest { get; set; }
    internal bool ForceVenusNearOffForTest { get; set; }
    internal bool VenusNearVisible { get; private set; }
    internal int VenusNearUpdates { get; private set; }
    internal (Vector3 Sun, float Phase)? VenusNearSample => _venusNearSample;
    internal float VenusNearCloudPhase => _venusNearMaterial?.GetShaderParameter("cloud_phase").AsSingle() ?? float.NaN;

    private bool TryDrawNearVenus(Vector2 size)
    {
        // El catálogo, los mapas aislados y las escenas no pilotables no
        // tienen reloj de pausa de la nave: usan el retrato existente.
        if (!VenusNearClockAvailable || _venusNearDisabled || ForceVenusNearOffForTest
            || _venusNearResourceFailed || Sim?.CurrentBody is not { CodeName: "Venus" } body
            || !MapMode || SystemView || _mapPlanetLegacyLook || !MayBakeMapPlanet())
            return HideNearVenus();
        MapDisc disc = MapDiscFor(size);
        var bounds = new Rect2(disc.Center - Vector2.One * disc.Radius, Vector2.One * (2 * disc.Radius));
        if (!disc.Center.IsFinite() || !float.IsFinite(disc.Radius)
            || disc.Radius < size.Y * (VenusNearVisible ? VenusNearExit : VenusNearEnter)
            || !bounds.Intersects(new Rect2(Vector2.Zero, size)))
            return HideNearVenus();

        if (!ReferenceEquals(body, _venusNearBody))
        {
            _venusNearBody = body;
            _venusNearSample = null;
        }
        // El mapa lejano usa el retrato existente. En pausa/warp alto se
        // conserva la última pose cercana; sin pose se usa también el retrato.
        bool freeze = (ReadVenusPauseForTest?.Invoke() ?? (MapPlanetMotionPaused || GetTree().Paused))
            || MapGiantWarpSpeed is <= 0 or > MaxVenusNearWarp;
        if (_venusNearSample is null && freeze)
            return HideNearVenus();

        if (_venusNearMaterial is null || _venusNearUv is null)
        {
            var shader = GD.Load<Shader>("res://Shaders/map_planet_venus_cercano.gdshader");
            var paint = FindSupplementalPaint(body.CodeName);
            var map = paint is null ? null : GD.Load<Texture2D>(paint.SurfacePath);
            if (shader is null || map is null)
            {
                _venusNearResourceFailed = true;
                return HideNearVenus();
            }

            _venusNearMaterial = new ShaderMaterial { Shader = shader };
            _venusNearMaterial.SetShaderParameter("surface_map", map);
            _venusNearMaterial.SetShaderParameter("cloud_phase", 0f);
            // Sólo genera UV del rectángulo, no se recaptura ni se lee por CPU.
            _venusNearUv = new GradientTexture2D { Gradient = new Gradient(), Width = 2, Height = 2 };
            _venusNearBackground = CreateVenusCanvas(-2);
            _venusNearDisc = CreateVenusCanvas(-1);
            RenderingServer.CanvasItemSetMaterial(_venusNearDisc, _venusNearMaterial.GetRid());
        }

        ulong wall = Time.GetTicksMsec();
        if (!freeze && (_venusNearSample is null || wall - _venusNearSampleStamp >= VenusNearIntervalMs))
        {
            double at = Sim.Time;
            var sun = body;
            while (sun.Parent is { } parent) sun = parent;
            var relative = sun.SolarSystemPosition(at) - body.SolarSystemPosition(at);
            Vector2 projected = MapPoint(disc, relative) - disc.Center;
            float lon = (float)Math.IEEERemainder(body.RotationAt(at) - body.InitialRotation - .15, Math.Tau);
            if (projected.IsFinite() && projected.LengthSquared() > 0 && float.IsFinite(lon))
            {
                var direction = projected.Normalized();
                // Cenital: Z=0, no se atribuye al cuerpo una fase 3D orbital falsa.
                var vector = new Vector3(direction.X, -direction.Y, 0);
                if (_venusNearSample is not { } last || vector.DistanceSquaredTo(last.Sun) >= .004f * .004f
                    || Math.Abs(Math.IEEERemainder(lon - last.Phase, Math.Tau)) >= .004)
                {
                    _venusNearMaterial.SetShaderParameter("sun_direction", vector);
                    _venusNearMaterial.SetShaderParameter("surface_longitude", lon);
                    _venusNearSample = (vector, lon);
                    _venusNearSampleStamp = wall;
                    VenusNearUpdates++;
                }
            }
        }
        if (_venusNearSample is null)
            return HideNearVenus();

        var inner = Mathf.Max(1f, disc.Radius - Mathf.Max(2.6f, disc.Radius * .009f));
        // Se actualiza antes de solicitar la pasada de GPU; ambas rutas
        // comparten exactamente las mismas texturas y uniforms de luz.
        if (_venusNearGeometry is not { } oldGeometry || oldGeometry.Radius != disc.Radius)
            _venusNearMaterial.SetShaderParameter("edge_width", Mathf.Clamp(1.6f / inner, .001f, .05f));
        bool baked = TryPrepareVenusBake(2 * inner, freeze, wall);
        var geometry = (size, disc.Center, disc.Radius, MapSkyBenchmark, baked);
        if (_venusNearGeometry != geometry)
        {
            var half = Vector2.One * inner;
            var night = FindSupplementalPaint(body.CodeName)!.Night;
            RenderingServer.CanvasItemClear(_venusNearBackground);
            RenderingServer.CanvasItemClear(_venusNearDisc);
            // El disco se dibuja detrás del CanvasItem de las órbitas. Trasladar
            // el mismo cielo a su capa anterior evita tapar Venus o dibujar dos fondos.
            if (!DrawMapBackdrop(size, _venusNearBackground))
                RenderingServer.CanvasItemAddRect(_venusNearBackground, new Rect2(Vector2.Zero, size), SkyColor);
            RenderingServer.CanvasItemAddCircle(_venusNearBackground, disc.Center, disc.Radius, night, false);
            var planet = baked ? _venusBakeView!.GetTexture() : _venusNearUv;
            RenderingServer.CanvasItemSetMaterial(_venusNearDisc,
                baked ? _venusBakeBlend!.GetRid() : _venusNearMaterial.GetRid());
            RenderingServer.CanvasItemAddTextureRect(_venusNearDisc, new Rect2(disc.Center - half, 2 * half), planet.GetRid());
            _venusNearGeometry = geometry;
        }

        if (!VenusNearVisible)
        {
            RenderingServer.CanvasItemSetVisible(_venusNearBackground, true);
            RenderingServer.CanvasItemSetVisible(_venusNearDisc, true);
        }
        VenusNearBakeDisplayed = baked;
        return VenusNearVisible = true;
    }

    private Rid CreateVenusCanvas(int index)
    {
        var item = RenderingServer.CanvasItemCreate();
        RenderingServer.CanvasItemSetParent(item, GetCanvasItem());
        RenderingServer.CanvasItemSetDrawBehindParent(item, true);
        RenderingServer.CanvasItemSetDrawIndex(item, index);
        return item;
    }

    private bool HideNearVenus()
    {
        VenusNearBakeDisplayed = false;
        if (VenusNearVisible)
        {
            RenderingServer.CanvasItemSetVisible(_venusNearBackground, false);
            RenderingServer.CanvasItemSetVisible(_venusNearDisc, false);
            VenusNearVisible = false;
        }
        return false;
    }

    public override void _ExitTree()
    {
        ReleaseVenusBake();
        if (!_venusNearBackground.IsValid) return;
        RenderingServer.FreeRid(_venusNearDisc);
        RenderingServer.FreeRid(_venusNearBackground);
        _venusNearDisc = _venusNearBackground = default;
        VenusNearVisible = false;
        _venusNearMaterial = null;
        _venusNearUv = null;
        _venusNearSample = null;
        _venusNearGeometry = null;
        _venusNearBody = null;
    }
}
