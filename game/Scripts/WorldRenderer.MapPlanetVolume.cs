using System;
using System.Diagnostics;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal const float MapPlanetVolumeMinRadius = 34f;
    private const string MapPlanetVolumeOff = "ORS_DIAG_MAP_PLANET_VOLUME_OFF";
    private const float MapPlanetCameraExtent = 2.37f;
    private const int MapPlanetTextureSize = 160;
    private readonly Texture2D?[] _mapPlanetTextures = new Texture2D?[2];
    private readonly bool[] _mapPlanetPending = new bool[2];
    private readonly bool[] _mapPlanetUnavailable = new bool[2];
    private Shader? _mapPlanetShader;
    private bool? _mapPlanetDisplaySupported;
    internal bool MapPlanetVolumeEnabled { get; set; }
        = !string.Equals(System.Environment.GetEnvironmentVariable(MapPlanetVolumeOff), "1", StringComparison.Ordinal);
    internal bool MapPlanetVolumeForceUnavailableForTest { get; set; }
    internal int MapPlanetVolumeRequested { get; private set; }
    internal int MapPlanetVolumeCompleted { get; private set; }
    internal double MapPlanetVolumeLastCpuMs { get; private set; }
    internal bool MapPlanetVolumePending => _mapPlanetPending[0] || _mapPlanetPending[1];

    // Esta capa ornamental es una orden de dibujo; no crea un Control sobre
    // el mapa, no recibe clic y no participa en el cálculo del radio.
    private void DrawMapPlanetVolume(CelestialBody body, Vector2 center, float radius, Vector2 size)
    {
        int slot = body.CodeName switch { "Earth" => 0, "Moon" => 1, _ => -1 };
        if (slot < 0 || !MapPlanetVolumeEnabled || MapPlanetVolumeForceUnavailableForTest
            || !center.IsFinite() || !float.IsFinite(radius) || radius < MapPlanetVolumeMinRadius
            || center.X + radius < 0 || center.X - radius > size.X
            || center.Y + radius < 0 || center.Y - radius > size.Y)
            return;

        if (_mapPlanetTextures[slot] is { } texture)
        {
            // La esfera ocupa 2/2.37 del cuadro fuente. El lienzo se escala
            // para que el diámetro de la esfera, no el del cuadro, siga al
            // disco. El borde físico conserva unos píxeles de margen.
            // Luna no tiene atmósfera: usa una transición corta. Reserva
            // margen para el muestreo lineal de la textura al ampliarla, además
            // del último píxel del contorno, que pertenece al disco original.
            float margin = slot == 1 ? Mathf.Max(4.5f, radius * .0185f) : Mathf.Max(2f, radius * .024f);
            float extent = (radius - margin) * MapPlanetCameraExtent;
            var square = Vector2.One * extent;
            DrawTextureRect(texture, new Rect2(center - square * .5f, square), false);
            return;
        }

        if (_mapPlanetUnavailable[slot] || _mapPlanetPending[slot] || !MayBakeMapPlanet()) return;
        _mapPlanetPending[slot] = true;
        Callable.From(() => BakeMapPlanet(slot)).CallDeferred();
    }

    private bool MayBakeMapPlanet()
        => IsInsideTree() && IsVisibleInTree() && (MapMode || SystemView) && !GetTree().Paused
            && MapPlanetVolumeEnabled && !MapPlanetVolumeForceUnavailableForTest
            && (_mapPlanetDisplaySupported ??= DisplayServer.GetName() != "headless") == true;

    private SubViewport CreateMapPlanetViewport(bool lunar, Shader shader)
    {
        var world = new SubViewport
        {
            OwnWorld3D = true, TransparentBg = true, Size = new Vector2I(MapPlanetTextureSize, MapPlanetTextureSize),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Msaa3D = Viewport.Msaa.Msaa2X,
        };
        AddChild(world);
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("lunar", lunar);
        world.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 48, Rings = 32 },
            MaterialOverride = material,
        });
        world.AddChild(new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal, Size = MapPlanetCameraExtent,
            Position = new Vector3(0, 0, 4), Current = true,
        });
        return world;
    }

    private async void BakeMapPlanet(int slot)
    {
        SubViewport? view = null;
        long cpuStart = Stopwatch.GetTimestamp();
        double submitMs = 0;
        try
        {
            if (!MayBakeMapPlanet()) return;
            _mapPlanetShader ??= GD.Load<Shader>("res://Shaders/map_planet_volume.gdshader");
            if (_mapPlanetShader is null)
            {
                _mapPlanetUnavailable[slot] = true;
                return;
            }

            view = CreateMapPlanetViewport(slot == 1, _mapPlanetShader);
            view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            MapPlanetVolumeRequested++;
            submitMs = (Stopwatch.GetTimestamp() - cpuStart) * 1000.0 / Stopwatch.Frequency;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (!GodotObject.IsInstanceValid(view)) return;
            view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
            if (!MayBakeMapPlanet()) return;

            cpuStart = Stopwatch.GetTimestamp();
            var image = view.GetTexture().GetImage();
            if (image is null || image.IsEmpty()
                || image.GetWidth() != MapPlanetTextureSize || image.GetHeight() != MapPlanetTextureSize)
            {
                _mapPlanetUnavailable[slot] = true;
                return;
            }
            image.Convert(Image.Format.Rgba8);
            float half = image.GetWidth() * .5f;
            float bodyRadius = image.GetWidth() / MapPlanetCameraExtent;
            var bytes = image.GetData();
            bool lunar = slot == 1;
            float fadeStart = lunar ? .975f : .935f;
            float opacity = lunar ? .997f : .93f;
            // El fundido termina dentro del relleno existente. Mantiene el
            // contorno, el anillo atmosférico y las trayectorias por encima.
            for (int y = 0; y < image.GetHeight(); y++)
            for (int x = 0; x < image.GetWidth(); x++)
            {
                float dx = (x + .5f - half) / bodyRadius;
                float dy = (y + .5f - half) / bodyRadius;
                float fade = 1f - Mathf.SmoothStep(fadeStart, .997f, Mathf.Sqrt(dx * dx + dy * dy));
                int alpha = (y * image.GetWidth() + x) * 4 + 3;
                bytes[alpha] = (byte)(bytes[alpha] * fade * opacity);
            }
            if (bytes[(image.GetWidth() * (int)half + (int)half) * 4 + 3] < 180)
            {
                _mapPlanetUnavailable[slot] = true;
                return;
            }
            var masked = Image.CreateFromData(image.GetWidth(), image.GetHeight(), false, Image.Format.Rgba8, bytes);
            _mapPlanetTextures[slot] = ImageTexture.CreateFromImage(masked);
            MapPlanetVolumeCompleted++;
            MapPlanetVolumeLastCpuMs = submitMs + (Stopwatch.GetTimestamp() - cpuStart) * 1000.0 / Stopwatch.Frequency;
        }
        catch (Exception)
        {
            if (GodotObject.IsInstanceValid(this)) _mapPlanetUnavailable[slot] = true;
        }
        finally
        {
            if (view is not null && GodotObject.IsInstanceValid(view)) view.QueueFree();
            _mapPlanetPending[slot] = false;
            if (GodotObject.IsInstanceValid(this) && IsInsideTree() && (MapMode || SystemView)) QueueRedraw();
        }
    }
}
