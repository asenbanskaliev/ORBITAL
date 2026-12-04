using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    private static async Task<int> RunHudReferenceProbe()
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        for (int i = 0; i < 3; i++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        if (tree.CurrentScene is not Main main)
            throw new InvalidOperationException("sin HUD de la escena de vuelo");
        if (System.Environment.GetEnvironmentVariable("ORS_FLIGHT_CLOCK") == "1")
            return await main.CheckPlayerFlightTimeControls();
        return await main.CheckPlayerHudReference();
    }
}

public partial class Main
{
    internal async Task<int> CheckPlayerHudReference()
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
        // Same known game terrain and existing integration, not two fabricated
        // display samples: park above a positive local relief height.
        double angle = Enumerable.Range(0, 96).Select(i => i * Math.Tau / 96)
            .MaxBy(a => system.SurfaceRadiusAt(moon, a));
        double surface = system.SurfaceRadiusAt(moon, angle);
        var vessel = new Vessel("Referencia HUD");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        var earlier = ParkAt(0);
        var flight = ParkAt(2);
        RequireCheckpoint(flight.Mode == FlightMode.Landed && Math.Abs(flight.Altitude) < 0.05 &&
            flight.AltitudeAboveSeaLevel > 10, "el relieve del juego debe separar superficie y radio base");
        ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { flight }, system, world, null));

        // Landed gameplay can keep the mission clock fixed. Seed two declared
        // times with genuine settled engine snapshots, through the real
        // recorder, rather than expecting stationary gameplay to advance it.
        RequireCheckpoint(earlier.Mode == FlightMode.Landed && _telemetry.TryRecord(earlier) &&
            _telemetry.TryRecord(flight) && _telemetry.Samples.Count >= 2 && ReferenceEquals(_hud.Telemetry, _telemetry),
            "la bitácora real no registró las instantáneas apoyadas");

        FlightSimulator ParkAt(double time)
        {
            var parked = new FlightSimulator(system, vessel.Clone(), moon,
                new OrbitalState(time, Vec2d.FromAngle(angle, surface + 0.5), Vec2d.Zero));
            for (int i = 0; i < 400 && parked.Mode == FlightMode.Physics; i++)
                parked.AdvancePhysics(0.02);
            return parked;
        }

        foreach (var language in new[] { Language.Spanish, Language.English })
        {
            Localization.SetLanguage(language);
            bool es = language == Language.Spanish;
            await C22Wait(tree, 3);
            RequireCheckpoint(!_hud.LogOpen, "la bitácora arranca abierta");
            C22TapFlightKey(Key.F1);
            await C22Wait(tree, 4);
            var (live, liveBox) = _hud.MeasureTelemetry();
            var (history, historyBox) = _hud.MeasureLog();
            double recorded = _telemetry.Log(1).Single().AltitudeMeters;
            string referenceHeight = Hud.Distance(recorded);
            Rect2 screen = GetViewportRect();
            var mapButton = _mapBrowser?.ToggleButton;
            RequireCheckpoint(_hud.LogOpen && screen.Size.Y == height && screen.Encloses(liveBox) &&
                screen.Encloses(historyBox) && !liveBox.Intersects(historyBox)
                && mapButton is { } && mapButton.IsVisibleInTree()
                && historyBox.Position.Y >= mapButton.GetGlobalRect().End.Y + 6,
                "la bitácora se corta o se solapa con la telemetría o el botón real de mapa");
            RequireCheckpoint(recorded > 10 && Math.Abs(_sim.Altitude) < 0.05 &&
                live.Split('\n')[0] == (es ? "Altura sobre superficie " : "Height above surface ") + Hud.Distance(_sim.Altitude) &&
                live.Contains(es ? "altura max (radio base)" : "peak altitude (base radius)") &&
                history.Contains(es ? "Altura registrada: sobre el radio base" : "Logged altitude: above the base radius") &&
                history.Split('\n').Any(line => line.StartsWith("t ", StringComparison.Ordinal) && line.Contains(referenceHeight)),
                $"referencias ambiguas: vivo={live.Split('\n')[0]} registro={recorded:0} m");
            var shot = tree.Root.GetTexture().GetImage();
            RequireCheckpoint(shot is not null && shot.GetHeight() == height &&
                shot.SavePng(Path.Combine(folder, $"{height}p-{language}.png")) == Error.Ok, "captura incompleta");
            C22TapFlightKey(Key.F1);
            await C22Wait(tree, 2);
            RequireCheckpoint(!_hud.LogOpen, "la misma tecla no cerró la bitácora");
            GD.Print($"HUDREFERENCE OK {height}p {language} surface=0 logged_nonzero=True summary=True separate=True");
        }
        return 0;
    }
}
