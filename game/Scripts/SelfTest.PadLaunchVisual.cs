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

// Captura comparativa de base/despegue desde mandos normales, sólo en CI.
internal static class PadVisualAudit
{
    internal static bool Enabled => Environment.GetEnvironmentVariable("ORS_CI_PAD_VISUAL") == "1";

    private static Vector2I Size => Environment.GetEnvironmentVariable("ORS_CI_PAD_VISUAL_SIZE") switch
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

    internal static async Task Capture(SceneTree tree, string name, string detail, System.Func<(bool Strip, bool Message, bool Tutorial, bool OneLine)> checkHud)
    {
        await Frames(tree, 5);
        var overlaps = checkHud();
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
        // Paleta de diseño: prueba de presencia en el framebuffer, no de cumplimiento de contraste.
        bool after = Environment.GetEnvironmentVariable("ORS_CI_PAD_VISUAL_VARIANT") == "after";
        Require(after ? !overlaps.Strip && !overlaps.Message && overlaps.Tutorial && (Size.Y != 1080 || overlaps.OneLine) : (name != "pad" || Size.Y != 720 || overlaps.Strip),
            $"Silueta tapada inesperadamente: after={after} {name} strip={overlaps.Strip} message={overlaps.Message}.");
        GD.Print($"PADVISUAL HUD after={after} {name} stripOverlap={overlaps.Strip} messageOverlap={overlaps.Message} tutorialComplete={overlaps.Tutorial} tutorialOneLine={overlaps.OneLine}");
        int platform = 0, exhaust = 0, platformLeft = 0, platformRight = 0;
        for (int y = Size.Y / 3; y < Size.Y * 9 / 10; y++)
        for (int x = Size.X / 20; x < Size.X * 19 / 20; x++)
        {
            Color pixel = image!.GetPixel(x, y);
            if (Near(pixel, 0x34, 0x46, 0x50))
            {
                platform++;
                if (x >= Size.X / 2 - 200 && x <= Size.X / 2 - 35) platformLeft++;
                if (x >= Size.X / 2 + 35 && x <= Size.X / 2 + 200) platformRight++;
            }
            if (Near(pixel, 0xff, 0xd5, 0x91)) exhaust++;
        }
        Require(after ? (name == "pad" ? platformLeft >= 70 && platformRight >= 70 && exhaust == 0 : exhaust >= 8)
                      : platform == 0 && exhaust == 0,
            $"Geometría ausente, oculta o fuera de su fase: after={after} {name} platform={platform} sides={platformLeft}/{platformRight} exhaust={exhaust}.");
        GD.Print($"PADVISUAL PIXELS after={after} {name} platform={platform} exhaust={exhaust}");
        static bool Near(Color c, int r, int g, int b) =>
            Math.Abs(c.R * 255 - r) <= 1 && Math.Abs(c.G * 255 - g) <= 1 && Math.Abs(c.B * 255 - b) <= 1;

        string folder = Environment.GetEnvironmentVariable("ORS_CI_PAD_VISUAL_OUTPUT")
            ?? throw new InvalidOperationException("Falta carpeta de evidencia.");
        Directory.CreateDirectory(folder);
        string prefix = Size.Y == 720 ? "720p" : "1080p";
        Require(image!.SavePng(Path.Combine(folder, $"{prefix}-{name}.png")) == Error.Ok, $"No se guardó {name}.");
        image.Resize(480, 270, Image.Interpolation.Lanczos);
        Require(image.SaveJpg(Path.Combine(folder, $"{prefix}-{name}-preview.jpg"), 0.84f) == Error.Ok, $"No se guardó miniatura {name}.");
        GD.Print($"PADVISUAL IMAGE {prefix} {name} size={Size.X}x{Size.Y} colors={colors.Count} {detail}");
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
    internal async Task CheckPadLaunchVisuals(SceneTree tree)
    {
        var real = _sim;
        for (int frames = 0; frames < 180 && real.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        PadVisualAudit.Require(real.Mode == FlightMode.Landed && real.CurrentBody.CodeName == "Earth"
            && real.Vessel.Parts.All(part => !part.IsEngine || !part.EngineOn)
            && !_renderer.MapMode && !_renderer.SystemView, "No se alcanzó la base real antes de arrancar.");
        await PadVisualAudit.Capture(tree, "pad",
            FormattableString.Invariant($"input body=Earth mode=Landed h={real.Altitude:F3}"), HudOverlaps);

        // Mismo orden que el recorrido verificado del vuelo: preparar W
        // sobre la base antes de Enter; encender a cero vuelve al suelo.
        await C22Hold(this, tree, Key.W, 80);
        PadVisualAudit.Require(real.Mode == FlightMode.Landed && C22Near(real.Throttle, 1),
            "No se preparó el mando de ascenso en la base.");
        C22TapFlightKey(Key.Enter);
        Key? steering = null;
        try
        {
            for (int i = 0; i < 240 && real.Mode == FlightMode.Physics && real.Altitude < 12; i++)
            {
                C22SteerForAscent(real, ref steering);
                await C22Wait(tree, 1);
            }
        }
        finally
        {
            if (steering is Key held)
                C22Press(held, false);
        }
        PadVisualAudit.Require(_sim == real && real.Mode == FlightMode.Physics && real.Altitude >= 12
            && real.VerticalSpeed > 0 && real.Vessel.Parts.Any(part => part.IsEngine && part.EngineOn),
            $"No hubo despegue bajo mandos reales: {real.Mode}/{real.Altitude:F3}.");
        await PadVisualAudit.Capture(tree, "liftoff",
            FormattableString.Invariant($"input body=Earth mode=Physics h={real.Altitude:F3} up={real.VerticalSpeed:F3}"), HudOverlaps);

        GD.Print("PADVISUAL OK captures=2");

        (bool Strip, bool Message, bool Tutorial, bool OneLine) HudOverlaps()
        {
            var strip = _hud.MeasureTelemetryStrip().Bounds;
            var notice = _hud.MeasureMessage();
            var parts = _renderer.PartMarks;
            PadVisualAudit.Require(parts.Count == 4, "No se dibujaron las cuatro piezas reales.");
            bool coversStrip = false, coversNotice = false;
            foreach (WorldRenderer.PartMark part in parts)
            {
                Rect2 box = new(part.Corners[0], Vector2.Zero);
                foreach (Vector2 corner in part.Corners)
                    box = box.Expand(corner);
                coversStrip |= strip.Intersects(box);
                coversNotice |= notice.Text.Length != 0 && notice.Bounds.Grow(4).Intersects(box);
            }
            string tutorial = _hud.TutorialText.TrimStart('\n');
            string telemetry = _hud.MeasureTelemetry().Text;
            bool complete = tutorial.Length > 0 && telemetry.Replace('\n', ' ').Contains(tutorial, StringComparison.Ordinal);
            return (coversStrip, coversNotice, complete, telemetry.Contains(tutorial, StringComparison.Ordinal));
        }
    }
}
