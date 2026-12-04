using System.Diagnostics;
using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    private Rid _planetDirectBackground;
    private Rid _planetDirectPlanet;
    private ShaderMaterial? _planetDirectMaterial;
    private Texture2D? _planetDirectQuad;
    private bool _planetDirectFailed;
    private string? _planetDirectCode;
    private bool _planetDirectActive;
    private bool _planetDirectGeometryReady;
    private (Vector2 Size, Vector2 Center, float Radius) _planetDirectGeometry;

    private ImageTexture? _venusTrialBackdropTexture;
    private bool _venusDepthTrial = OS.GetEnvironment("ORS_DIAG_VENUS_DEPTH") == "1";
    private bool _venusBackdropTrial = OS.GetEnvironment("ORS_DIAG_VENUS_BACKDROP") == "1";
    internal bool DirectPlanetTrialVisible => _planetDirectActive;
    internal float VenusCloudTrialPhase => _planetDirectCode == "Venus" && _planetDirectMaterial is { } material
        ? material.GetShaderParameter("cloud_phase").AsSingle() : float.NaN;

    internal void SetVenusAppearanceForTest(bool depth, bool backdrop)
    {
        if (_planetDirectCode != "Venus" || _planetDirectMaterial is null || _venusMotionTrial != "direct")
            return;
        _venusDepthTrial = depth;
        _venusBackdropTrial = backdrop;
        _planetDirectMaterial.SetShaderParameter("editorial_depth", depth);
        _planetDirectGeometryReady = false;
        QueueRedraw();
    }

    private bool TryDrawDirectPlanet(Vector2 size)
    {
        var body = Sim?.CurrentBody;
        if (_planetDirectFailed || !_marsMotionEnabled || body is null || !DirectTrial(body.CodeName)
            || !MapMode || SystemView || !MayBakeMapPlanet())
            return HideDirectPlanet();
        string code = body.CodeName;
        var disc = MapDiscFor(size);
        float radius = disc.Radius;
        if (!float.IsFinite(radius) || radius < MapPlanetVolumeMinRadius
            || !new Rect2(Vector2.Zero, size).Intersects(new Rect2(disc.Center - Vector2.One * radius, Vector2.One * (radius * 2f))))
            return HideDirectPlanet();

        if (_planetDirectCode != code)
        {
            ReleaseDirectPlanet();
            _planetDirectCode = code;
        }
        if (_planetDirectMaterial is null || _planetDirectQuad is null)
        {
            var shader = GD.Load<Shader>(code == "Venus" ? "res://Shaders/map_planet_venus_directo.gdshader"
                : "res://Shaders/Giants/jupiter-directo.gdshader");
            var paint = FindSupplementalPaint(code);
            var surface = paint is null ? null : GD.Load<Texture2D>(paint.SurfacePath);
            if (shader is null || surface is null || paint is null)
            {
                _planetDirectFailed = true;
                return HideDirectPlanet();
            }
            _planetDirectMaterial = new ShaderMaterial { Shader = shader };
            _planetDirectMaterial.SetShaderParameter("surface_map", surface);
            if (code == "Venus")
            {
                // No hay reloj meteorológico: fase relativa fija para el banco.
                _planetDirectMaterial.SetShaderParameter("cloud_phase", 0f);
                _planetDirectMaterial.SetShaderParameter("editorial_depth", _venusDepthTrial);
            }
            // Sólo genera UV 0–1 en el rectángulo; nunca se lee ni se actualiza.
            _planetDirectQuad = new GradientTexture2D { Gradient = new Gradient(), Width = 2, Height = 2 };
            _planetDirectBackground = RenderingServer.CanvasItemCreate();
            _planetDirectPlanet = RenderingServer.CanvasItemCreate();
            RenderingServer.CanvasItemSetParent(_planetDirectBackground, GetCanvasItem());
            RenderingServer.CanvasItemSetParent(_planetDirectPlanet, GetCanvasItem());
            RenderingServer.CanvasItemSetDrawBehindParent(_planetDirectBackground, true);
            RenderingServer.CanvasItemSetDrawBehindParent(_planetDirectPlanet, true);
            RenderingServer.CanvasItemSetDrawIndex(_planetDirectBackground, -2);
            RenderingServer.CanvasItemSetDrawIndex(_planetDirectPlanet, -1);
            RenderingServer.CanvasItemSetMaterial(_planetDirectPlanet, _planetDirectMaterial.GetRid());
        }

        if (ReadMarsMotion(body, size, code == "Venus" ? 4 : 5, code == "Venus" ? -.15f : 0f) is { } sample)
        {
            long start = Stopwatch.GetTimestamp();
            MarkMarsMotionRequest();
            _planetDirectMaterial.SetShaderParameter("sun_direction", sample.Sun);
            _planetDirectMaterial.SetShaderParameter("surface_longitude", sample.Longitude);
            double submit = StampMs(start);
            MapPlanetVolumeRequested++;
            MapPlanetVolumeCompleted++;
            MapPlanetVolumeLastCpuMs = submit;
            CommitMarsMotion(sample, submit);
            if (MapMarsMotionMeasure)
                RecordMarsMotionCost(submit, 0, 0, 0, 0);
        }
        if (!_marsLastFrame.HasValue || _marsLastFrame.Value.Code != code)
            return HideDirectPlanet();

        var geometry = (size, disc.Center, radius);
        if (!_planetDirectGeometryReady || _planetDirectGeometry != geometry)
        {
            var margin = Mathf.Max(2.6f, radius * .009f);
            var inner = Mathf.Max(1f, radius - margin);
            var half = Vector2.One * inner;
            var night = FindSupplementalPaint(code)!.Night;
            RenderingServer.CanvasItemClear(_planetDirectBackground);
            RenderingServer.CanvasItemClear(_planetDirectPlanet);
            RenderingServer.CanvasItemAddRect(_planetDirectBackground, new Rect2(Vector2.Zero, size), SkyColor);
            if (code == "Venus" && _venusBackdropTrial)
            {
                _venusTrialBackdropTexture ??= CreateMapBackdrop();
                RenderingServer.CanvasItemAddTextureRect(_planetDirectBackground,
                    new Rect2(Vector2.Zero, size), _venusTrialBackdropTexture.GetRid());
            }
            RenderingServer.CanvasItemAddCircle(_planetDirectBackground, disc.Center, radius, night, false);
            _planetDirectMaterial.SetShaderParameter("edge_width", Mathf.Clamp(1.6f / inner, 0.001f, .05f));
            RenderingServer.CanvasItemAddTextureRect(_planetDirectPlanet, new Rect2(disc.Center - half, half * 2), _planetDirectQuad.GetRid());
            _planetDirectGeometry = geometry;
            _planetDirectGeometryReady = true;
        }

        if (!_planetDirectActive)
        {
            RenderingServer.CanvasItemSetVisible(_planetDirectBackground, true);
            RenderingServer.CanvasItemSetVisible(_planetDirectPlanet, true);
        }
        return _planetDirectActive = true;
    }

    private bool HideDirectPlanet()
    {
        if (_planetDirectActive)
        {
            RenderingServer.CanvasItemSetVisible(_planetDirectBackground, false);
            RenderingServer.CanvasItemSetVisible(_planetDirectPlanet, false);
            _planetDirectActive = false;
        }
        return false;
    }

    public override void _ExitTree() => ReleaseDirectPlanet();

    private void ReleaseDirectPlanet()
    {
        if (!_planetDirectBackground.IsValid)
            return;
        RenderingServer.FreeRid(_planetDirectPlanet);
        RenderingServer.FreeRid(_planetDirectBackground);
        _planetDirectPlanet = default;
        _planetDirectBackground = default;
        _planetDirectMaterial = null;
        _planetDirectQuad = null;
        _planetDirectGeometryReady = _planetDirectActive = false;
    }
}
