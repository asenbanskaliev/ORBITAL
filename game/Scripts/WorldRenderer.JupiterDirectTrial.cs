using System.Diagnostics;
using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    private Rid _jupiterDirectBackground;
    private Rid _jupiterDirectPlanet;
    private ShaderMaterial? _jupiterDirectMaterial;
    private Texture2D? _jupiterDirectQuad;
    private bool _jupiterDirectFailed;
    private bool _jupiterDirectActive;
    private bool _jupiterDirectGeometryReady;
    private (Vector2 Size, Vector2 Center, float Radius) _jupiterDirectGeometry;

    private bool TryDrawDirectJupiter(Vector2 size)
    {
        const string code = "Jupiter";
        if (_jupiterDirectFailed || !_marsMotionEnabled || !Jupiter1080Trial(code) || _jupiterMotionTrial != "direct"
            || Sim?.CurrentBody.CodeName != code || !MapMode || SystemView || !MayBakeMapPlanet())
            return HideDirectJupiter();
        var disc = MapDiscFor(size);
        float radius = disc.Radius;
        if (!float.IsFinite(radius) || radius < MapPlanetVolumeMinRadius
            || !new Rect2(Vector2.Zero, size).Intersects(new Rect2(disc.Center - Vector2.One * radius, Vector2.One * (radius * 2f))))
            return HideDirectJupiter();

        if (_jupiterDirectMaterial is null || _jupiterDirectQuad is null)
        {
            var shader = GD.Load<Shader>("res://Shaders/Giants/jupiter-directo.gdshader");
            var paint = FindSupplementalPaint(code);
            var surface = paint is null ? null : GD.Load<Texture2D>(paint.SurfacePath);
            if (shader is null || surface is null || paint is null)
            {
                _jupiterDirectFailed = true;
                return HideDirectJupiter();
            }
            _jupiterDirectMaterial = new ShaderMaterial { Shader = shader };
            _jupiterDirectMaterial.SetShaderParameter("surface_map", surface);
            // Sólo genera UV 0–1 en el rectángulo; nunca se lee ni se actualiza.
            _jupiterDirectQuad = new GradientTexture2D { Gradient = new Gradient(), Width = 2, Height = 2 };
            _jupiterDirectBackground = RenderingServer.CanvasItemCreate();
            _jupiterDirectPlanet = RenderingServer.CanvasItemCreate();
            RenderingServer.CanvasItemSetParent(_jupiterDirectBackground, GetCanvasItem());
            RenderingServer.CanvasItemSetParent(_jupiterDirectPlanet, GetCanvasItem());
            RenderingServer.CanvasItemSetDrawBehindParent(_jupiterDirectBackground, true);
            RenderingServer.CanvasItemSetDrawBehindParent(_jupiterDirectPlanet, true);
            RenderingServer.CanvasItemSetDrawIndex(_jupiterDirectBackground, -2);
            RenderingServer.CanvasItemSetDrawIndex(_jupiterDirectPlanet, -1);
            RenderingServer.CanvasItemSetMaterial(_jupiterDirectPlanet, _jupiterDirectMaterial.GetRid());
        }

        if (ReadMarsMotion(Sim.CurrentBody, size, 5, 0) is { } sample)
        {
            long start = Stopwatch.GetTimestamp();
            MarkMarsMotionRequest();
            _jupiterDirectMaterial.SetShaderParameter("sun_direction", sample.Sun);
            _jupiterDirectMaterial.SetShaderParameter("surface_longitude", sample.Longitude);
            double submit = StampMs(start);
            MapPlanetVolumeRequested++;
            MapPlanetVolumeCompleted++;
            MapPlanetVolumeLastCpuMs = submit;
            CommitMarsMotion(sample, submit);
            if (MapMarsMotionMeasure)
                RecordMarsMotionCost(submit, 0, 0, 0, 0);
        }
        if (!_marsLastFrame.HasValue || _marsLastFrame.Value.Code != code)
            return HideDirectJupiter();

        var geometry = (size, disc.Center, radius);
        if (!_jupiterDirectGeometryReady || _jupiterDirectGeometry != geometry)
        {
            var margin = Mathf.Max(2.6f, radius * .009f);
            var inner = Mathf.Max(1f, radius - margin);
            var half = Vector2.One * inner;
            var night = FindSupplementalPaint(code)!.Night;
            RenderingServer.CanvasItemClear(_jupiterDirectBackground);
            RenderingServer.CanvasItemClear(_jupiterDirectPlanet);
            RenderingServer.CanvasItemAddRect(_jupiterDirectBackground, new Rect2(Vector2.Zero, size), SkyColor);
            RenderingServer.CanvasItemAddCircle(_jupiterDirectBackground, disc.Center, radius, night, false);
            _jupiterDirectMaterial.SetShaderParameter("edge_width", Mathf.Clamp(1.6f / inner, 0.001f, .05f));
            RenderingServer.CanvasItemAddTextureRect(_jupiterDirectPlanet, new Rect2(disc.Center - half, half * 2), _jupiterDirectQuad.GetRid());
            _jupiterDirectGeometry = geometry;
            _jupiterDirectGeometryReady = true;
        }

        if (!_jupiterDirectActive)
        {
            RenderingServer.CanvasItemSetVisible(_jupiterDirectBackground, true);
            RenderingServer.CanvasItemSetVisible(_jupiterDirectPlanet, true);
        }
        return _jupiterDirectActive = true;
    }

    private bool HideDirectJupiter()
    {
        if (_jupiterDirectActive)
        {
            RenderingServer.CanvasItemSetVisible(_jupiterDirectBackground, false);
            RenderingServer.CanvasItemSetVisible(_jupiterDirectPlanet, false);
            _jupiterDirectActive = false;
        }
        return false;
    }

    public override void _ExitTree()
    {
        if (!_jupiterDirectBackground.IsValid)
            return;
        RenderingServer.FreeRid(_jupiterDirectPlanet);
        RenderingServer.FreeRid(_jupiterDirectBackground);
        _jupiterDirectPlanet = default;
        _jupiterDirectBackground = default;
        _jupiterDirectMaterial = null;
        _jupiterDirectQuad = null;
        _jupiterDirectGeometryReady = _jupiterDirectActive = false;
    }
}
