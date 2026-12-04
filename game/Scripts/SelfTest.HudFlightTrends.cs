using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    internal async Task<int> CheckPlayerFlightTrends()
    {
        var tree = GetTree();
        int height = System.Environment.GetEnvironmentVariable("ORS_HUD_REFERENCE_HEIGHT") == "1080" ? 1080 : 720;
        string folder = System.Environment.GetEnvironmentVariable("ORS_HUD_REFERENCE_EVIDENCE")
            ?? throw new InvalidOperationException("falta destino de la captura");
        tree.Root.ContentScaleSize = new Vector2I(height * 16 / 9, height);
        tree.Root.Size = tree.Root.ContentScaleSize;

        var world = WorldSettings.Default;
        var system = DefaultSolarSystem.Create(world);
        var moon = system.Require("Moon");
        // Declarar el estado del banco antes de abrir el HUD. Cada muestra
        // pasa por el registrador de la partida, sin inyectar píxeles ni polígonos.
        FlightSimulator Park(string name, double second, double angle, double fuel, double temperature)
        {
            var ship = new Vessel(name);
            ship.AddPart(PartCatalog.Require("capsule_small"), 0, 0).Temperature = temperature;
            ship.AddPart(PartCatalog.Require("tank_1x2"), 0, 2).Fuel = fuel;
            double surface = system.SurfaceRadiusAt(moon, angle);
            var flight = new FlightSimulator(system, ship, moon,
                new OrbitalState(second, Vec2d.FromAngle(angle, surface + 0.5), Vec2d.Zero));
            for (int i = 0; i < 400 && flight.Mode == FlightMode.Physics; i++)
                flight.AdvancePhysics(0.02);
            RequireCheckpoint(flight.Mode == FlightMode.Landed, "faltó estado de escena asentado");
            return flight;
        }

        var previous = Park("A", 0, 0, 1, 50);
        var active = Park("A", 3, 0, 0.4, 110);
        // Una visitante próxima conserva el encuadre del juego; el aislamiento
        // se exige por simulador y registro, no por distancia entre naves.
        var other = Park("B", 3, 0.00002, 0.1, 20);
        ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { active, other }, system, world, null));
        RequireCheckpoint(ReferenceEquals(_sim, active) && _telemetry.TryRecord(previous) && _telemetry.TryRecord(active)
            && _telemetry.Samples.Count == 2, "no existe historial del vehículo A");
        RequireCheckpoint(_telemetry.Samples[0].Fuel > _telemetry.Samples[1].Fuel
            && _telemetry.Samples[0].PeakTemperature < _telemetry.Samples[1].PeakTemperature,
            "las dos tendencias deben diferir en las muestras declaradas");
        var activeLog = _telemetry;

        foreach (var language in new[] { Language.Spanish, Language.English })
        {
            bool es = language == Language.Spanish;
            Localization.SetLanguage(language);
            await C22Wait(tree, 3);
            RequireCheckpoint(!_hud.LogOpen && _hud.FlightTrends is not { Visible: true }, "el HUD no debe abrir la gráfica por defecto");
            C22TapFlightKey(Key.F1);
            await C22Wait(tree, 4);
            var graph = _hud.FlightTrends ?? throw new InvalidOperationException("no se creó la gráfica de bitácora");
            Rect2 screen = GetViewportRect();
            Rect2 bounds = graph.GetGlobalRect();
            var (_, logBox) = _hud.MeasureLog();
            var (_, liveBox) = _hud.MeasureTelemetry();
            RequireCheckpoint(_hud.LogOpen && graph.IsVisibleInTree() && screen.Size.Y == height && screen.Encloses(bounds)
                && !bounds.Intersects(logBox) && !bounds.Intersects(liveBox)
                && graph.PointCounts == (2, 2)
                && graph.FuelText == (es ? "Combustible (t)" : "Fuel (t)")
                && graph.TemperatureText == (es ? "Temp. maxima de pieza (°)" : "Highest part temperature (°)"),
                "la gráfica no cabe, no usa los datos activos o no rotula ambas series");
            var image = tree.Root.GetTexture().GetImage();
            RequireCheckpoint(image is not null && image.GetHeight() == height
                && ColoredPixels(image, bounds, 27, 46, true) > 12
                && ColoredPixels(image, bounds, 70, 89, false) > 12
                && image.SavePng(Path.Combine(folder, $"{height}p-{language}-trends.png")) == Error.Ok,
                "el framebuffer no muestra las dos curvas");

            C22TapFlightKey(Key.F1);
            await C22Wait(tree, 2);
            RequireCheckpoint(!_hud.LogOpen && !graph.Visible, "F1 no oculta el gráfico");
            C22TapFlightKey(Key.C);
            await C22Wait(tree, 3);
            RequireCheckpoint(ReferenceEquals(_sim, other) && !ReferenceEquals(_telemetry, activeLog),
                "C no cambió a la nave B y su registro");
            C22TapFlightKey(Key.F1);
            await C22Wait(tree, 4);
            var emptyImage = tree.Root.GetTexture().GetImage();
            Rect2 emptyBounds = graph.GetGlobalRect();
            RequireCheckpoint(graph.IsVisibleInTree() && graph.PointCounts == (0, 0) && screen.Encloses(emptyBounds)
                && graph.EmptyText == (es ? "Historial insuficiente" : "Not enough history")
                && emptyImage is not null
                && ColoredPixels(emptyImage, emptyBounds, 27, 46, true) == 0
                && ColoredPixels(emptyImage, emptyBounds, 70, 89, false) == 0
                && emptyImage.SavePng(Path.Combine(folder, $"{height}p-{language}-empty.png")) == Error.Ok,
                "la nave B sin historial conserva trazos ajenos o no muestra el estado vacío");
            C22TapFlightKey(Key.F1);
            C22TapFlightKey(Key.C);
            await C22Wait(tree, 3);
            RequireCheckpoint(!_hud.LogOpen && ReferenceEquals(_sim, active) && ReferenceEquals(_telemetry, activeLog),
                "no se conservó el registro propio al volver a A");
            GD.Print($"HUDTRENDS OK {height}p {language} rendered=True bounds=True bothSeries=True isolated=True empty=True");
        }

        return 0;
    }

    private static int ColoredPixels(Image image, Rect2 box, int y0, int y1, bool fuel)
    {
        int count = 0;
        for (int y = (int)box.Position.Y + y0; y <= (int)box.Position.Y + y1; y++)
        for (int x = (int)box.Position.X + 5; x < (int)box.End.X - 5; x++)
        {
            Color px = image.GetPixel(x, y);
            if (fuel ? px.G > 0.60f && px.B > 0.51f && px.R < 0.51f
                : px.R > 0.7f && px.G > 0.38f && px.G < 0.78f && px.B < 0.44f)
                count++;
        }
        return count;
    }
}
