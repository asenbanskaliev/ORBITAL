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

// Sólo observación manual de cinco vistas, activada explícitamente en CI.
internal static class VisualAudit
{
    internal static bool Enabled => Environment.GetEnvironmentVariable("ORS_CI_FIVE_VIEW") == "1";

    private static Vector2I Size => Environment.GetEnvironmentVariable("ORS_CI_FIVE_VIEW_SIZE") switch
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
        string folder = Environment.GetEnvironmentVariable("ORS_CI_FIVE_VIEW_OUTPUT")
            ?? throw new InvalidOperationException("Falta carpeta de evidencia.");
        Directory.CreateDirectory(folder);
        string prefix = Size.Y == 720 ? "720p" : "1080p";
        Require(image!.SavePng(Path.Combine(folder, $"{prefix}-{name}.png")) == Error.Ok, $"No se guardó {name}.");
        image.Resize(480, 270, Image.Interpolation.Lanczos);
        Require(image.SaveJpg(Path.Combine(folder, $"{prefix}-{name}-preview.jpg"), 0.84f) == Error.Ok, $"No se guardó miniatura {name}.");
        GD.Print($"FIVEVIEW IMAGE {prefix} {name} size={Size.X}x{Size.Y} colors={colors.Count} {detail}");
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
    internal async Task CheckFiveVisualViews(SceneTree tree)
    {
        var real = _sim;
        for (int frames = 0; frames < 180 && real.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        VisualAudit.Require(real.Mode == FlightMode.Landed && real.CurrentBody.CodeName == "Earth"
            && real.Vessel.Parts.All(part => !part.IsEngine || !part.EngineOn)
            && !_renderer.MapMode && !_renderer.SystemView, "No se alcanzó la base real antes de arrancar.");
        await VisualAudit.Capture(tree, "pad",
            FormattableString.Invariant($"input body=Earth mode=Landed h={real.Altitude:F3}"));

        // Mismo orden que el recorrido verificado del vuelo: preparar W
        // sobre la base antes de Enter; encender a cero vuelve al suelo.
        await C22Hold(this, tree, Key.W, 80);
        VisualAudit.Require(real.Mode == FlightMode.Landed && C22Near(real.Throttle, 1),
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
        VisualAudit.Require(_sim == real && real.Mode == FlightMode.Physics && real.Altitude >= 12
            && real.VerticalSpeed > 0 && real.Vessel.Parts.Any(part => part.IsEngine && part.EngineOn),
            $"No hubo despegue bajo mandos reales: {real.Mode}/{real.Altitude:F3}.");
        await VisualAudit.Capture(tree, "liftoff",
            FormattableString.Invariant($"input body=Earth mode=Physics h={real.Altitude:F3} up={real.VerticalSpeed:F3}"));

        // Estados de encuadre, no logros de vuelo. Instala el mismo modelo en
        // órbita/sobre la Luna sin alterar el renderizador ni simular un viaje.
        SetProcess(false);
        var earth = _system.Require("Earth");
        var moon = _system.Require("Moon");
        Install(earth, ConicOrbit.Circular(earth.Radius + 90_000, earth.Mass, 0, 0.3).Origin);
        await VisualAudit.Capture(tree, "earth-orbit",
            FormattableString.Invariant($"fixture body=Earth radius-alt={_sim.AltitudeAboveSeaLevel:F3}"));
        const double azimuth = 1.0;
        var radius = Vec2d.FromAngle(azimuth, moon.Radius + 6000);
        var downward = Vec2d.FromAngle(azimuth, -80);
        var tangent = Vec2d.FromAngle(azimuth + Math.PI / 2, 140);
        Install(moon, new OrbitalState(0, radius, downward + tangent));
        await VisualAudit.Capture(tree, "lunar-approach",
            FormattableString.Invariant($"fixture body=Moon radius-alt={_sim.AltitudeAboveSeaLevel:F3} vertical={_sim.VerticalSpeed:F3}"));
        GD.Print("FIVEVIEW OK captures=5");

        void Install(CelestialBody body, OrbitalState state)
        {
            var sample = new FlightSimulator(_system, real.Vessel.Clone("Nave de encuesta visual"), body, state);
            ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { sample }, _system, _world,
                null, 0, GameFlow.Tutorials));
            VisualAudit.Require(ReferenceEquals(_sim, sample) && !_renderer.MapMode && !_renderer.SystemView,
                "No se instaló un encuadre de vuelo válido.");
            _renderer.QueueRedraw();
        }
    }
}
