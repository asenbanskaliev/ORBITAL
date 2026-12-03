using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Environment = System.Environment;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

// Captura comparativa de horizontes con encuadre fijo, sólo en CI.
internal static class HorizonVisualAudit
{
    internal static bool Enabled => Environment.GetEnvironmentVariable("ORS_CI_HORIZON_VISUAL") == "1";
    internal static bool LightStudy => Environment.GetEnvironmentVariable("ORS_CI_EARTH_LIGHT_VISUAL") == "1";

    private static Vector2I Size => Environment.GetEnvironmentVariable("ORS_CI_HORIZON_VISUAL_SIZE") switch
    {
        "720p" => new(1280, 720),
        "1080p" => new(1920, 1080),
        _ => throw new InvalidOperationException("Resolución de auditoría desconocida."),
    };

    internal static async Task Prepare(SceneTree tree)
    {
        tree.Root.ContentScaleSize = Size;
        tree.Root.Size = Size;
        await Frames(tree, 5);
        Require(tree.Root.GetVisibleRect().Size == new Vector2(Size.X, Size.Y), "Viewport lógico inesperado.");
    }

    internal static async Task Capture(SceneTree tree, string name, string detail)
    {
        await Frames(tree, 5);
        var image = tree.Root.GetTexture().GetImage();
        Require(image is not null && !image.IsEmpty() && image.GetSize() == Size,
            $"El framebuffer de {name} no mide {Size} (actual: {image?.GetSize()}).");
        var colors = new HashSet<int>();
        for (int y = 12; y < Size.Y; y += 17)
        for (int x = 12; x < Size.X; x += 17)
        {
            Color pixel = image!.GetPixel(x, y);
            colors.Add(((int)(pixel.R * 31) << 10) | ((int)(pixel.G * 31) << 5) | (int)(pixel.B * 31));
        }

        Require(colors.Count >= 6, $"Framebuffer casi vacío: {name}, {colors.Count} colores.");
        bool after = Environment.GetEnvironmentVariable("ORS_CI_HORIZON_VISUAL_VARIANT") == "after";
        bool moon = name == "moon";
        bool orbital = name.EndsWith("-orbit", StringComparison.Ordinal);
        Color first = new(moon ? "#747b85" : "#405d73");
        Color second = new(moon ? "#252a32" : "#36576a");
        int a = 0, b = 0;
        for (int y = Size.Y / 3; y < Size.Y * 9 / 10; y += 2)
        for (int x = Size.X * 3 / 5; x < Size.X * 9 / 10; x += 2)
        {
            Color pixel = image!.GetPixel(x, y);
            if (LightStudy && orbital)
            {
                if (Near(pixel, new Color("#285875")) || Near(pixel, new Color("#365969"))) a++;
                if (pixel.R is > 0.30f and < 0.50f && pixel.G is > 0.46f and < 0.66f
                    && pixel.B is > 0.55f and < 0.75f) b++;
            }
            else
            {
                if (Near(pixel, first)) a++;
                if (Near(pixel, second)) b++;
            }
        }
        bool shouldShow = LightStudy ? !orbital || name == "earth-orbit" && after : after;
        Require(shouldShow ? a >= 24 && b >= 24 : a == 0 && b == 0,
            $"Capas del horizonte inesperadas: after={after} {name} samples={a}/{b}.");
        GD.Print($"HORIZONVISUAL PALETTE {name} after={after} samples={a}/{b}");
        static bool Near(Color c, Color reference) =>
            Math.Abs(c.R - reference.R) < 0.006f && Math.Abs(c.G - reference.G) < 0.006f
                && Math.Abs(c.B - reference.B) < 0.006f;

        string folder = Environment.GetEnvironmentVariable("ORS_CI_HORIZON_VISUAL_OUTPUT")
            ?? throw new InvalidOperationException("Falta carpeta de evidencia.");
        Directory.CreateDirectory(folder);
        string prefix = Size.Y == 720 ? "720p" : "1080p";
        Require(image!.SavePng(Path.Combine(folder, $"{prefix}-{name}.png")) == Error.Ok, $"No se guardó {name}.");
        var preview = Image.CreateFromData(Size.X, Size.Y, false, image.GetFormat(), image.GetData());
        preview.Resize(480, 270, Image.Interpolation.Lanczos);
        Require(preview.SaveJpg(Path.Combine(folder, $"{prefix}-{name}-preview.jpg"), 0.84f) == Error.Ok, $"No se guardó miniatura {name}.");

        // Se conserva el encuadre completo: el gris se deriva de la captura,
        // no es un filtro del juego ni una prueba humana de accesibilidad.
        image.Convert(Image.Format.Rgba8);
        byte[] data = image.GetData();
        for (int i = 0; i < data.Length; i += 4)
        {
            byte luma = (byte)((54 * data[i] + 183 * data[i + 1] + 19 * data[i + 2]) / 256);
            data[i] = data[i + 1] = data[i + 2] = luma;
        }
        var gray = Image.CreateFromData(Size.X, Size.Y, false, Image.Format.Rgba8, data);
        Require(gray.SavePng(Path.Combine(folder, $"{prefix}-{name}-gris.png")) == Error.Ok, $"Sin copia gris {name}.");
        gray.Resize(480, 270, Image.Interpolation.Lanczos);
        Require(gray.SaveJpg(Path.Combine(folder, $"{prefix}-{name}-gris-preview.jpg"), 0.84f) == Error.Ok, $"Sin miniatura gris {name}.");
        GD.Print($"HORIZONVISUAL IMAGE {prefix} {name} size={Size.X}x{Size.Y} colors={colors.Count} {detail}");
    }

    private static async Task Frames(SceneTree tree, int count)
    {
        for (int i = 0; i < count; i++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    internal static void Require(bool good, string note)
    {
        if (!good)
            throw new InvalidOperationException(note);
    }
}

public partial class Main
{
    internal async Task CheckHorizonVisuals(SceneTree tree)
    {
        SetProcess(false);
        var original = _sim;
        CelestialBody earth = _system.Require("Earth");
        CelestialBody moon = _system.Require("Moon");
        const double height = 8;
        double dry = Enumerable.Range(0, 360).Select(i => i * Math.Tau / 360)
            .First(angle => !_system.IsWaterAt(earth, angle)
                && !_system.IsWaterAt(earth, angle - 0.002) && !_system.IsWaterAt(earth, angle + 0.002));
        await Frame(earth, dry, "earth", height, 1);
        if (HorizonVisualAudit.LightStudy)
        {
            await Frame(earth, dry, "earth-orbit", 90_000, 0.65);
            await Frame(moon, dry, "moon-orbit", 30_000, 0.65);
            GD.Print("HORIZONVISUAL OK captures=3 gray=3");
        }
        else
        {
            await Frame(moon, 1.0, "moon", height, 1);
            GD.Print("HORIZONVISUAL OK captures=2 gray=2");
        }

        async Task Frame(CelestialBody body, double angle, string name, double frameHeight, double zoom)
        {
            var position = Vec2d.FromAngle(angle, _system.SurfaceRadiusAt(body, angle) + frameHeight);
            var fixture = new FlightSimulator(_system, original.Vessel.Clone("Encuadre visual"), body,
                new OrbitalState(0, position, CoRotation.VelocityAt(body, position)));
            fixture.RigidBody.Angle = angle - Math.PI / 2;
            ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { fixture }, _system, _world,
                null, 0, GameFlow.Tutorials));
            HorizonVisualAudit.Require(ReferenceEquals(_sim, fixture) && !_renderer.MapMode && !_renderer.SystemView,
                "No se instaló un encuadre de vuelo válido.");
            HorizonVisualAudit.Require(Math.Abs(fixture.Altitude - frameHeight) < 1e-6,
                "La altura del encuadre no coincide entre cuerpos.");
            _renderer.Zoom = zoom;
            _renderer.QueueRedraw();
            await HorizonVisualAudit.Capture(tree, name,
                FormattableString.Invariant($"fixture body={body.CodeName} altitude={fixture.Altitude:F3} angle={angle:F6} zoom={zoom:F2}"));
            if (zoom < 1)
            {
                Rect2 controls = _hud.MeasureControls().Bounds.Grow(4);
                Rect2 panel = _hud.MeasureTelemetryStrip().Bounds;
                var notice = _hud.MeasureMessage();
                var dots = _renderer.VesselDots;
                HorizonVisualAudit.Require(dots.Count > 0, "Falta el punto de nave en el cuadro lejano.");
                foreach (WorldRenderer.VesselDot dot in dots)
                {
                    Rect2 mark = new Rect2(dot.Position, Vector2.Zero).Grow(dot.Radius + 1);
                    HorizonVisualAudit.Require(!controls.Intersects(mark) && !panel.Intersects(mark)
                        && (notice.Text.Length == 0 || !notice.Bounds.Grow(4).Intersects(mark)),
                        "El HUD tapa un marcador de nave en el cuadro lejano.");
                }
                GD.Print($"CARTOGRAFIATST ORBIT_HUD {name} visibleVessel=True");
            }
        }
    }
}
