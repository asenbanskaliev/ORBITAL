using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private static bool F4SafetyProbeEnabled =>
        System.Environment.GetEnvironmentVariable("ORS_CI_F4_SAFETY_PROBE") == "1";

    private async Task F4VerifyGenuineLaunch(SceneTree tree)
    {
        FlightSimulator started = _sim;
        for (int frames = 0; frames < 180 && started.Mode == FlightMode.Physics; frames++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        FleetRestartProbe.Check(started.Mode == FlightMode.Landed && started.Time > 0
            && started.Vessel.Parts.All(p => !p.EngineOn), "Falta el apoyo real del caso positivo de F4.");
        double time = started.Time;
        TapFleetRestartKey(Key.Enter);
        FleetRestartProbe.Check(started.Mode == FlightMode.Physics && started.Vessel.Parts.Any(p => p.EngineOn),
            "Enter no lanzó la nave del caso positivo.");
        for (int i = 0; i < 2; i++)
        {
            FlightSimulator prior = _sim;
            TapFleetRestartKey(Key.F4);
            FleetRestartProbe.Check(!ReferenceEquals(prior, _sim) && _sim.Mode == FlightMode.Landed
                && Math.Abs(_sim.Time - time) < 1e-6
                && _sim.Vessel.Parts.All(p => !p.EngineOn) && _fleet?.Vessels.Count == 1,
                "F4 no conservó la reversión de un lanzamiento auténtico.");
        }
        GD.Print("F4FLEETTST GENUINE OK");

        TapFleetRestartKey(Key.F5);
        FleetRestartProbe.Check(File.Exists(GameFlow.SavePath), "F5 no escribió la nave de control.");
        FlightSimulator beforeLoad = _sim;
        TapFleetRestartKey(Key.F9);
        FlightSimulator loaded = _sim;
        FleetRestartProbe.Check(!ReferenceEquals(beforeLoad, loaded) && _fleet?.Vessels.Count == 1,
            "No se cargó la partida individual del control.");
        TapFleetRestartKey(Key.F4);
        FleetRestartProbe.Check(ReferenceEquals(loaded, _sim) && _fleet?.Vessels.Count == 1
            && _hud.MessageText.Contains("No hay un lanzamiento guardado para revertir.", StringComparison.Ordinal),
            "F4 heredó una foto anterior en una partida individual cargada por F9.");
        File.Delete(GameFlow.SavePath);
        GD.Print("F4FLEETTST SINGLE F9 NO SNAPSHOT OK");
    }

    private void F4VerifyRestoredFleet()
    {
        if (System.Environment.GetEnvironmentVariable("ORS_CI_F4_FINAL_REOPEN") == "1")
        {
            CheckFleetRestartSelection();
            GD.Print("F4FLEETTST RESAVED REOPEN OK");
            return;
        }

        string path = GameFlow.SavePath;
        byte[] before = File.ReadAllBytes(path);
        bool continued = F4VerifyNonDestructive("Continue", before);
        FlightSimulator beforeF9 = _sim;
        TapFleetRestartKey(Key.F9);
        FleetRestartProbe.Check(!ReferenceEquals(beforeF9, _sim), "F9 no cargó una nueva instancia.");
        CheckFleetRestartSelection();
        bool f9 = F4VerifyNonDestructive("F9", before);
        FleetRestartProbe.Check(continued && f9, "F4 hizo desaparecer naves o no indicó por qué no revirtió.");
        TapFleetRestartKey(Key.F5);
        CheckFleetRestartSelection();
        GD.Print("F4FLEETTST RESAVED OK");
    }

    private bool F4VerifyNonDestructive(string from, byte[] expected)
    {
        VesselFleet fleet = _fleet ?? throw new InvalidOperationException("No se restauró la flota.");
        FlightSimulator prior = _sim;
        FlightSimulator[] order = fleet.Vessels.ToArray();
        TapFleetRestartKey(Key.F4);
        bool preserved = ReferenceEquals(prior, _sim) && fleet.Vessels.SequenceEqual(order)
            && ReferenceEquals(_hud.Sim, prior) && ReferenceEquals(_renderer.Sim, prior);
        bool disk = File.ReadAllBytes(GameFlow.SavePath).SequenceEqual(expected);
        bool notice = _hud.MessageText.Contains("La foto de F4 no incluye toda la flota.", StringComparison.Ordinal);
        GD.Print($"F4FLEETTST {from} vessels={fleet.Vessels.Count} preserved={preserved} disk={disk} notice={notice}");
        if (!notice)
            GD.Print($"F4FLEETTST {from} hud={_hud.MessageText}");
        return preserved && disk && notice;
    }
}
