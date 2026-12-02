using System;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Persistence;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Menu
{
    private async void RunC22LandingReplayResume()
    {
        SceneTree tree = GetTree();
        try
        {
            Editor.C22ValidateProfile(fresh: false);
            string airborneSlot = File.ReadAllText(GameFlow.SavePath);
            string paidCareer = File.ReadAllText(GameFlow.CareerPath);

            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22ClickMenuButton("menu.continue");
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            C22RequireReopen(tree.CurrentScene is Main, "Continuar no abrio la partida guardada en vuelo");
            await ((Main)tree.CurrentScene!).C22CheckNoSecondLandingReward(tree, "menu", airborneSlot, paidCareer);
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.PrintErr("C22BUILDTST FAILED replay resume: " + error.Message);
            tree.Quit(1);
        }
    }
}

public partial class Main
{
    private const string C22ReplayMode = "ORS_CI_C22_REPLAY";

    private string C22SaveForLandingReplay(FlightSimulator flight)
    {
        C22RequireFlight(flight.Mode == FlightMode.Physics && flight.Altitude > 1_000.0
            && flight.VerticalSpeed < 0 && flight.Vessel.DeployedParachuteArea > 0
            && !flight.LandingPaid && _income?.HasArmedLanding == true,
            "N12 necesita un vuelo real calificado, en descenso y todavia sin cobrar");
        C22TapFlightKey(Key.F5);
        var savedFleet = FleetSaveService.LoadFile(
            GameFlow.SavePath, _system, out bool backup, out int? missionsAtSave);
        C22RequireFlight(!backup && savedFleet.Count == 1
            && missionsAtSave == 0 && !savedFleet[0].LandingPaid
            && savedFleet[0].Mode == FlightMode.Physics
            && (savedFleet[0].RigidBody.Position - flight.RigidBody.Position).SqrMagnitude < 1e-8
            && savedFleet[0].Vessel.DeployedParachuteArea > 0
            && !File.Exists(GameFlow.CareerPath) && File.Exists(GameFlow.ChallengePath),
            "F5 no guardo el descenso real con cero misiones y paracaidas desplegado");
        GD.Print(FormattableString.Invariant(
            $"C22N12TST AIR SAVE OK altitude={flight.Altitude:F3} missionsAtSave={missionsAtSave} landedPaid={flight.LandingPaid} pid={System.Environment.ProcessId}"));
        return File.ReadAllText(GameFlow.SavePath);
    }

    internal async Task C22CheckNoSecondLandingReward(
        SceneTree tree, string route, string airborneSlot, string paidCareer)
    {
        FlightSimulator loaded = _sim;
        FlightIncome income = _income ?? throw new InvalidOperationException("No se cargo la carrera de N12");
        C22RequireFlight(loaded.Mode == FlightMode.Physics && loaded.Altitude > 1_000.0
            && loaded.VerticalSpeed < 0 && loaded.Vessel.DeployedParachuteArea > 0
            && loaded.LandingPaid && C22CareerRestored(),
            $"La ruta {route} no cargo el descenso marcado como ya pagado; {C22LiftState(loaded)}");
        await C22Wait(tree, 2);
        C22RequireFlight(income.HasArmedLanding && loaded.LandingPaid,
            $"La ruta {route} no observo el vuelo a reproducir");

        // No se cambia nada despues de cargar; el avance normal del juego
        // reproduce el descenso completo y alcanza un contacto nuevo real.
        for (int frames = 0; frames < 8400 && loaded.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        C22RequireFlight(_sim == loaded && loaded.Mode == FlightMode.Landed && loaded.LastImpactSpeed > 0
            && !income.HasArmedLanding && !loaded.LandingPaid && C22CareerRestored()
            && File.ReadAllText(GameFlow.CareerPath) == paidCareer
            && !File.Exists(GameFlow.CareerPath + PlayerFile.BackupSuffix)
            && File.ReadAllText(GameFlow.SavePath) == airborneSlot,
            $"La ruta {route} no aterrizo sin recobrar: modo={loaded.Mode}, saldo={income.Career.Funds}, misiones={income.Career.CompletedMissions}, marca={loaded.LandingPaid}");
        GD.Print(FormattableString.Invariant(
            $"C22N12TST REPLAY OK route={route} impact={loaded.LastImpactSpeed:F3} funds={income.Career.Funds:F0} missions={income.Career.CompletedMissions} pid={System.Environment.ProcessId}"));
    }
}
