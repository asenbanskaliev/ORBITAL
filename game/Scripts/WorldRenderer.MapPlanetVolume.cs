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
    private const int LegacyMapPlanetTextureSize = 160;
    private const int ObservatoryPlanetTextureSize = 512;
    private readonly bool _mapPlanetLegacyLook
        = System.Environment.GetEnvironmentVariable("ORS_DIAG_MAP_PLANET_LEGACY_LOOK") == "1";
    private const int MapPlanetSlots = 9;
    private readonly Texture2D?[] _mapPlanetTextures = new Texture2D?[MapPlanetSlots];
    private readonly bool[] _mapPlanetPending = new bool[MapPlanetSlots];
    private readonly bool[] _mapPlanetUnavailable = new bool[MapPlanetSlots];
    private Shader? _mapPlanetShader;
    private bool? _mapPlanetDisplaySupported;
    internal bool MapPlanetVolumeEnabled { get; set; }
        = !string.Equals(System.Environment.GetEnvironmentVariable(MapPlanetVolumeOff), "1", StringComparison.Ordinal);
    internal bool MapPlanetVolumeForceUnavailableForTest { get; set; }
    internal int MapPlanetVolumeRequested { get; private set; }
    internal int MapPlanetVolumeCompleted { get; private set; }
    internal double MapPlanetVolumeLastCpuMs { get; private set; }
    internal bool MapPlanetVolumePending => Array.Exists(_mapPlanetPending, static pending => pending);

    // El sombreado y el color del disco son de presentación. Un proveedor no
    // implementado deja el mismo disco plano y no genera una textura.
    private sealed record MapPlanetPaint(string ShaderPath, string SurfacePath, string? DetailPath, Color Night);
    static partial void GetMarsPlanetPaint(string bodyCode, ref MapPlanetPaint? paint);
    static partial void GetInnerPlanetPaint(string bodyCode, ref MapPlanetPaint? paint);
    static partial void GetGiantPlanetPaint(string bodyCode, ref MapPlanetPaint? paint);

    private static MapPlanetPaint? FindSupplementalPaint(string code)
    {
        MapPlanetPaint? paint = null;
        switch (code)
        {
            case "Mars": GetMarsPlanetPaint(code, ref paint); break;
            case "Mercury": case "Venus": GetInnerPlanetPaint(code, ref paint); break;
            case "Jupiter": case "Saturn": case "Uranus": case "Neptune":
                GetGiantPlanetPaint(code, ref paint); break;
        }
        return paint;
    }

    // Esta capa ornamental es una orden de dibujo; no crea un Control sobre
    // el mapa, no recibe clic y no participa en el cálculo del radio.
    private void DrawMapPlanetVolume(CelestialBody body, Vector2 center, float radius, Vector2 size)
    {
        string code = body.CodeName;
        int slot = code switch
        {
            "Earth" => 0, "Moon" => 1, "Mars" => 2, "Mercury" => 3, "Venus" => 4,
            "Jupiter" => 5, "Saturn" => 6, "Uranus" => 7, "Neptune" => 8, _ => -1,
        };
        if (slot < 0 || !MapPlanetVolumeEnabled || MapPlanetVolumeForceUnavailableForTest
            || !center.IsFinite() || !float.IsFinite(radius) || radius < MapPlanetVolumeMinRadius
            || center.X + radius < 0 || center.X - radius > size.X
            || center.Y + radius < 0 || center.Y - radius > size.Y)
            return;
        MapPlanetPaint? paint = slot < 2 || _mapPlanetLegacyLook ? null : FindSupplementalPaint(code);
        if (slot >= 2 && paint is null)
            return;

        MarsMotionFrame? motion = slot == MarsMotionSlot && !_mapPlanetPending[slot]
            ? ReadMarsMotion(body, size) : null;
        if (_mapPlanetTextures[slot] is { } texture)
        {
            // La esfera ocupa 2/2.37 del cuadro fuente. El lienzo se escala
            // para que el diámetro de la esfera, no el del cuadro, siga al
            // disco. El borde físico conserva unos píxeles de margen.
            // Luna no tiene atmósfera: usa una transición corta. Reserva
            // margen para el muestreo lineal de la textura al ampliarla, además
            // del último píxel del contorno, que pertenece al disco original.
            float margin = !_mapPlanetLegacyLook ? Mathf.Max(2.6f, radius * .009f)
                : slot == 1 ? Mathf.Max(4.5f, radius * .0185f) : Mathf.Max(2f, radius * .024f);
            float extent = (radius - margin) * MapPlanetCameraExtent;
            var square = Vector2.One * extent;
            // El relleno base usa exactamente el círculo que ya dibuja el
            // mapa, sin ensancharlo. Sus colores anteriores (gris/azul claros)
            // no deben asomar como un halo alrededor de la parte no iluminada.
            if (!_mapPlanetLegacyLook)
            {
                Color night = paint?.Night ?? (slot == 1 ? new Color(.060f, .058f, .055f) : new Color(.035f, .081f, .123f));
                DrawCircle(center, radius, night, filled: true, antialiased: false);
            }
            DrawTextureRect(texture, new Rect2(center - square * .5f, square), false);
            if (motion is { } update && !_mapPlanetUnavailable[slot])
                ScheduleMapPlanetBake(slot, paint, update);
            return;
        }

        if (_mapPlanetUnavailable[slot] || _mapPlanetPending[slot] || !MayBakeMapPlanet()) return;
        ScheduleMapPlanetBake(slot, paint, motion);
    }

    private void ScheduleMapPlanetBake(int slot, MapPlanetPaint? paint, MarsMotionFrame? motion)
    {
        _mapPlanetPending[slot] = true;
        if (motion.HasValue)
            MarkMarsMotionRequest();
        Callable.From(() => BakeMapPlanet(slot, paint, motion)).CallDeferred();
    }

    private bool MayBakeMapPlanet()
        => IsInsideTree() && IsVisibleInTree() && (MapMode || SystemView) && !GetTree().Paused
            && MapPlanetVolumeEnabled && !MapPlanetVolumeForceUnavailableForTest
            && (_mapPlanetDisplaySupported ??= DisplayServer.GetName() != "headless") == true;

    private SubViewport CreateMapPlanetViewport(int slot, Shader shader, int textureSize, Texture2D? surface, Texture2D? detail, MarsMotionFrame? motion)
    {
        var world = new SubViewport
        {
            OwnWorld3D = true, TransparentBg = true, Size = new Vector2I(textureSize, textureSize),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Msaa3D = Viewport.Msaa.Msaa2X,
        };
        AddChild(world);
        var material = new ShaderMaterial { Shader = shader };
        if (slot < 2)
            material.SetShaderParameter("lunar", slot == 1);
        if (surface is not null)
            material.SetShaderParameter("surface_map", surface);
        if (detail is not null)
            material.SetShaderParameter("detail_map", detail);
        if (motion is { } sample)
        {
            material.SetShaderParameter("sun_direction", sample.Sun);
            material.SetShaderParameter("surface_longitude", sample.Longitude);
        }
        world.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 1, Height = 2, RadialSegments = _mapPlanetLegacyLook ? 48 : 128, Rings = _mapPlanetLegacyLook ? 32 : 64 },
            MaterialOverride = material,
        });
        world.AddChild(new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal, Size = MapPlanetCameraExtent,
            Position = new Vector3(0, 0, 4), Current = true,
        });
        return world;
    }

    private static double StampMs(long start)
        => (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;

    private async void BakeMapPlanet(int slot, MapPlanetPaint? paint, MarsMotionFrame? motion)
    {
        SubViewport? view = null;
        long cpuStart = Stopwatch.GetTimestamp();
        double submitMs = 0;
        try
        {
            if (!MayBakeMapPlanet() || (motion.HasValue && !CanAnimateMars())) return;
            bool lunar = slot == 1;
            var size = motion.HasValue ? MarsMotionTextureSize : _mapPlanetLegacyLook ? LegacyMapPlanetTextureSize : ObservatoryPlanetTextureSize;
            string body = lunar ? "moon" : "earth";
            string? detailPath = paint is null ? $"res://Assets/PlanetMaps/{body}-detail.jpg" : paint.DetailPath;
            Texture2D? surface = _mapPlanetLegacyLook ? null
                : GD.Load<Texture2D>(paint?.SurfacePath ?? $"res://Assets/PlanetMaps/{body}-surface.jpg");
            Texture2D? detail = _mapPlanetLegacyLook || detailPath is null ? null : GD.Load<Texture2D>(detailPath);
            Shader? shader = paint is not null ? GD.Load<Shader>(paint.ShaderPath)
                : (_mapPlanetShader ??= GD.Load<Shader>(_mapPlanetLegacyLook
                    ? "res://Shaders/map_planet_volume.gdshader" : "res://Shaders/map_planet_observatory.gdshader"));
            if (shader is null || (!_mapPlanetLegacyLook && (surface is null || (detailPath is not null && detail is null))))
            {
                _mapPlanetUnavailable[slot] = true;
                return;
            }

            view = CreateMapPlanetViewport(slot, shader, size, surface, detail, motion);
            view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            MapPlanetVolumeRequested++;
            submitMs = (Stopwatch.GetTimestamp() - cpuStart) * 1000.0 / Stopwatch.Frequency;
            long waiting = Stopwatch.GetTimestamp();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            double frameWaitMs = StampMs(waiting);
            if (!GodotObject.IsInstanceValid(view)) return;
            view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
            if (!MayBakeMapPlanet() || (motion.HasValue && !CanAnimateMars())) return;

            cpuStart = Stopwatch.GetTimestamp();
            var image = view.GetTexture().GetImage();
            double readbackMs = StampMs(cpuStart);
            long maskStart = Stopwatch.GetTimestamp();
            if (image is null || image.IsEmpty()
                || image.GetWidth() != size || image.GetHeight() != size)
            {
                _mapPlanetUnavailable[slot] = true;
                return;
            }
            image.Convert(Image.Format.Rgba8);
            float half = image.GetWidth() * .5f;
            float bodyRadius = image.GetWidth() / MapPlanetCameraExtent;
            var bytes = image.GetData();
            float fadeStart = !_mapPlanetLegacyLook ? .989f : lunar ? .975f : .935f;
            float opacity = !_mapPlanetLegacyLook ? 1f : lunar ? .997f : .93f;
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
            double maskMs = StampMs(maskStart);
            long uploadStart = Stopwatch.GetTimestamp();
            var masked = Image.CreateFromData(image.GetWidth(), image.GetHeight(), false, Image.Format.Rgba8, bytes);
            _mapPlanetTextures[slot] = ImageTexture.CreateFromImage(masked);
            MapPlanetVolumeCompleted++;
            MapPlanetVolumeLastCpuMs = submitMs + (Stopwatch.GetTimestamp() - cpuStart) * 1000.0 / Stopwatch.Frequency;
            if (motion is { } sample)
            {
                CommitMarsMotion(sample, MapPlanetVolumeLastCpuMs);
                if (MapMarsMotionMeasure)
                    RecordMarsMotionCost(submitMs, frameWaitMs, readbackMs, maskMs, StampMs(uploadStart));
            }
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
