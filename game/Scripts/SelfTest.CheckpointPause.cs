using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using Ors.Core.Career;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    internal static async void StartCheckpointPauseSelfTest()
    {
        string? lifecycle = System.Environment.GetEnvironmentVariable("ORS_CI_CHECKPOINT_LIFECYCLE");
        string profile = lifecycle is null ? Path.Combine(Path.GetTempPath(), $"ors-checkpoint-pause-{Guid.NewGuid():N}")
            : System.Environment.GetEnvironmentVariable("ORS_CI_CHECKPOINT_PROFILE") ?? "";
        try
        {
            var tree = (SceneTree)Engine.GetMainLoop();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (tree.CurrentScene is not Main scene)
            {
                throw new InvalidOperationException("sin Main");
            }

            if (lifecycle is not null)
                RequireCheckpoint(lifecycle is "create" or "reopen" && Path.IsPathFullyQualified(profile) &&
                    Path.GetFileName(profile).StartsWith("ors-ci-recovery-", StringComparison.Ordinal) &&
                    profile == System.Environment.GetEnvironmentVariable("APPDATA") && Directory.Exists(profile),
                    "el perfil de ciclo de vida no está aislado");
            Directory.CreateDirectory(profile);
            GameFlow.UseUserDataDir(profile);
            if (lifecycle == "reopen")
                RunReopenedCheckpoint(scene, profile);
            else
                await RunCheckpointPauseFlow(scene, profile, lifecycle == "create");
            GD.Print("CHECKPOINTPAUSE OK");
            SelfTest.Quit(0);
        }
        catch (Exception error)
        {
            GD.Print($"CHECKPOINTPAUSE FALLIDO {error.GetType().Name}: {error.Message}");
            SelfTest.Quit(1);
        }
        finally
        {
            GameFlow.ResetUserDataDir();
            if (lifecycle is null && Directory.Exists(profile))
            {
                Directory.Delete(profile, recursive: true);
            }
        }
    }

    private static async System.Threading.Tasks.Task RunCheckpointPauseFlow(Main scene, string profile, bool retainFixture)
    {
        const string point = "Antes del descenso";
        string normalPath = GameFlow.SavePath;
        string careerPath = GameFlow.CareerPath;
        string history = Path.Combine(profile, FlightCheckpointStore.HistoryFileName);
        var career = CareerRules.NewCareer();
        double start = career.Funds;
        career.SaveFile(careerPath);
        scene._income = new FlightIncome(career);
        File.WriteAllText(normalPath, "slot normal de control");
        var expectedWorld = new WorldSettings { Difficulty = Difficulty.Normal, TerrainSeed = 4242 };
        var system = DefaultSolarSystem.Create(expectedWorld);
        var moon = system.Require("Moon");
        var first = C22LanderProbe(system, moon, 1_100.0);
        var active = C22LanderProbe(system, moon, 1_200.0);
        first.Vessel.Name = "Sonda de prueba";
        active.Vessel.Name = "Nave activa de prueba";
        scene.ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { first, active },
            system, expectedWorld, 0, 1));
        // La carga normal apunta el mando al segundo simulador, pero la flota
        // recién adoptada todavía puede anunciar el primero como Active.
        RequireCheckpoint(ReferenceEquals(scene._fleet!.Active, first) && ReferenceEquals(scene._sim, active),
            "el ensayo no reprodujo la selección dispar del cargador normal");
        scene._fleet.Warp.SetIndex(2);
        var tutorial = new TutorialProgress();
        tutorial.Complete(BuildTutorial.TutorialId);
        GameFlow.BeginTutorials(tutorial);
        var tank = active.Vessel.Parts[1];
        tank.Fuel = 13.25;
        active.AdvancePhysics(1.0);
        double time = active.Time;
        RequireCheckpoint(time > 0.0, "el reloj de la captura no se ejercitó");
        scene.PauseGame();
        PressCheckpointButton(scene._pause, "OpenCheckpoints");
        var panel = scene._checkpointPanel ?? throw new InvalidOperationException("sin panel");
        RequireCheckpoint(scene._paused && panel.IsOpen && !scene._pause.IsOpen, "pausa y panel no excluyentes");
        var name = FindCheckpointControl<LineEdit>(panel, "CheckpointName");
        name.Text = point;
        name.EmitSignal(LineEdit.SignalName.TextChanged, point);
        PressCheckpointButton(panel, "CheckpointSave");
        var entries = FindCheckpointControl<ItemList>(panel, "CheckpointList");
        RequireCheckpoint(entries.ItemCount == 1 && entries.GetItemText(0) == point && File.Exists(history),
            "la captura no aparece en la lista");
        RequireCheckpoint(ReferenceEquals(scene._fleet.Active, first) && ReferenceEquals(scene._sim, active),
            "capturar cambió la selección viva");
        GD.Print("CHECKPOINTPAUSE captured player=2 fleet_before=1 fleet_after=1");
        string savedHistory = File.ReadAllText(history);

        // Una misión real desde este tramo acredita y persiste mientras el
        // checkpoint y el slot ordinario no se tocan.
        scene.AnnounceFlightEvents();
        C22BrakeToContact(active, 0.02);
        RequireCheckpoint(active.Mode == FlightMode.Landed, "aterrizaje de control");
        scene.AnnounceFlightEvents();
        double paid = start + CareerRules.MissionReward;
        string savedCareer = File.ReadAllText(careerPath);
        RequireCheckpoint(C22Near(CareerState.FromJson(savedCareer).Funds, paid) && career.CompletedMissions == 1,
            "el control no cobró");
        var anotherWorld = new WorldSettings { TerrainSeed = 77 };
        var anotherSystem = DefaultSolarSystem.Create(anotherWorld);
        var live = C22LanderProbe(anotherSystem, anotherSystem.Require("Moon"), 1_100);
        scene.ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { live }, anotherSystem, anotherWorld, 1));

        entries.Select(0);
        entries.EmitSignal(ItemList.SignalName.ItemSelected, 0);
        PressCheckpointButton(panel, "CheckpointRequestRestore");
        RequireCheckpoint(ReferenceEquals(scene._sim, live), "la solicitud restauró sin confirmar");
        var cancel = FindCheckpointControl<Button>(panel, "CheckpointCancel");
        var confirm = FindCheckpointControl<Button>(panel, "CheckpointConfirm");
        RequireCheckpoint(ReferenceEquals(panel.GetViewport().GuiGetFocusOwner(), cancel), "el foco inicial no es Cancelar");
        var scope = FindCheckpointControl<Label>(panel, "CheckpointScope");
        RequireCheckpoint(scope.IsVisibleInTree() && scope.Text.Length > 20, "la UI no separa puntos de partida y vuelo libre");
        if (retainFixture && System.Environment.GetEnvironmentVariable("ORS_CI_CHECKPOINT_CAPTURE") is { } output)
        {
            for (int i = 0; i < 4; i++) await scene.ToSignal(scene.GetTree(), SceneTree.SignalName.ProcessFrame);
            RequireCheckpoint(cancel.GetGlobalRect().Position.X < confirm.GetGlobalRect().Position.X,
                "Cancelar no aparece primero en la fila");
            var frame = panel.GetViewport().GetTexture().GetImage();
            RequireCheckpoint(frame is not null && frame.SavePng(Path.Combine(output, "confirmar-cancelar.png")) == Error.Ok,
                "no se guardó evidencia de foco visible");
        }
        C22Press(Key.Enter, pressed: true);
        C22Press(Key.Enter, pressed: false);
        RequireCheckpoint(!cancel.IsVisibleInTree() && ReferenceEquals(scene._sim, live) &&
            File.ReadAllText(history) == savedHistory, "Enter sin mover el foco no canceló");
        GD.Print("CHECKPOINTPAUSE keyboard default=Cancel enter_cancel=True");
        PressCheckpointButton(panel, "CheckpointRequestRestore");
        PressCheckpointButton(panel, "CheckpointCancel");
        RequireCheckpoint(ReferenceEquals(scene._sim, live) && File.ReadAllText(history) == savedHistory,
            "cancelar cambió vuelo o historia");
        GD.Print("CHECKPOINTPAUSE cancel unchanged=True");

        PressCheckpointButton(panel, "CheckpointRequestRestore");
        confirm.GrabFocus();
        RequireCheckpoint(ReferenceEquals(panel.GetViewport().GuiGetFocusOwner(), confirm), "no se eligió el botón Sí");
        C22Press(Key.Enter, pressed: true);
        C22Press(Key.Enter, pressed: false);
        GD.Print("CHECKPOINTPAUSE keyboard explicit=Yes enter_confirm=True");
        var restored = scene._sim;
        RequireCheckpoint(!ReferenceEquals(restored, active) && !ReferenceEquals(restored, live) &&
            scene._fleet!.Vessels.Count == 2 && ReferenceEquals(scene._fleet.Active, restored) &&
            ReferenceEquals(scene._fleet.Vessels[1], restored) && ReferenceEquals(scene._hud.Sim, restored) &&
            ReferenceEquals(scene._renderer.Sim, restored), "no se reemplazó la flota completa y su mando");
        RequireCheckpoint(scene._paused && panel.IsOpen && scene._world.TerrainSeed == 4242 &&
            scene._fleet.Warp.Index == 2 && C22Near(restored.Time, time) &&
            C22Near(restored.Vessel.Parts[1].Fuel, 13.25) && GameFlow.Tutorials.IsCompleted(BuildTutorial.TutorialId),
            "no se recuperó mundo, reloj, recursos o tutorial");
        RequireCheckpoint(C22Near(career.Funds, paid) && File.ReadAllText(careerPath) == savedCareer &&
            File.ReadAllText(normalPath) == "slot normal de control" && File.ReadAllText(history) == savedHistory,
            "restaurar tocó los archivos normales o el historial");
        GD.Print($"CHECKPOINTPAUSE restored vessels=2 active=2 world=4242 time={restored.Time:0.000} fuel={restored.Vessel.Parts[1].Fuel:0.00} files_unchanged=True");

        // Un archivo incompleto debe fallar en la misma acción visible, sin
        // perder el vuelo actual ni corregir archivos por cuenta del usuario.
        var status = FindCheckpointControl<Label>(panel, "CheckpointStatus");
        string priorStatus = status.Text;
        File.WriteAllText(history, "{");
        PressCheckpointButton(panel, "CheckpointRequestRestore");
        PressCheckpointButton(panel, "CheckpointConfirm");
        RequireCheckpoint(ReferenceEquals(scene._sim, restored) && File.ReadAllText(history) == "{" &&
            File.ReadAllText(careerPath) == savedCareer && File.ReadAllText(normalPath) == "slot normal de control" &&
            !string.IsNullOrWhiteSpace(status.Text) && status.Text != priorStatus,
            "corrupción modificó la sesión o no se informó");
        GD.Print("CHECKPOINTPAUSE corrupt unchanged=True");

        PressCheckpointButton(panel, "CheckpointBack");
        RequireCheckpoint(scene._paused && scene._pause.IsOpen && !panel.IsOpen, "volver no devolvió la pausa");
        scene.AnnounceFlightEvents();
        C22BrakeToContact(restored, 0.02);
        RequireCheckpoint(restored.Mode == FlightMode.Landed, "no se repitió el aterrizaje real");
        scene.AnnounceFlightEvents();
        RequireCheckpoint(career.CompletedMissions == 1 && C22Near(career.Funds, paid) &&
            File.ReadAllText(careerPath) == savedCareer, "la recuperación volvió a pagar");
        GD.Print("CHECKPOINTPAUSE replay paid_again=False");

        // Test-only repair restores the original synthetic fixture after the corruption probe.
        // Closing the panel and starting a second process must both read persisted history.
        if (retainFixture)
        {
            File.WriteAllText(history, savedHistory);
            PressCheckpointButton(scene._pause, "OpenCheckpoints");
            RequireCheckpoint(panel.IsOpen && entries.ItemCount == 1 && entries.GetItemText(0) == point &&
                File.ReadAllText(careerPath) == savedCareer && File.ReadAllText(normalPath) == "slot normal de control",
                "cerrar/reabrir no recuperó exactamente la fila existente");
            PressCheckpointButton(panel, "CheckpointBack");
            GD.Print("CHECKPOINTPAUSE panel_reopened=True has_checkpoint=True");
        }
    }

    private static void RunReopenedCheckpoint(Main scene, string profile)
    {
        const string point = "Antes del descenso";
        string normalPath = GameFlow.SavePath;
        string careerPath = GameFlow.CareerPath;
        string history = Path.Combine(profile, FlightCheckpointStore.HistoryFileName);
        string previousHistory = File.ReadAllText(history);
        string previousCareer = File.ReadAllText(careerPath);
        var career = CareerState.FromJson(previousCareer);
        RequireCheckpoint(career.CompletedMissions == 1, "el proceso nuevo no leyó la carrera ya premiada");
        scene._income = new FlightIncome(career);
        scene.PauseGame();
        PressCheckpointButton(scene._pause, "OpenCheckpoints");
        var panel = scene._checkpointPanel ?? throw new InvalidOperationException("sin panel al reabrir");
        var entries = FindCheckpointControl<ItemList>(panel, "CheckpointList");
        RequireCheckpoint(entries.ItemCount == 1 && entries.GetItemText(0) == point, "no se reabrió el punto en una instancia nueva");
        entries.Select(0);
        entries.EmitSignal(ItemList.SignalName.ItemSelected, 0);
        var priorFlight = scene._sim;
        PressCheckpointButton(panel, "CheckpointRequestRestore");
        PressCheckpointButton(panel, "CheckpointConfirm");
        var restored = scene._sim;
        RequireCheckpoint(!ReferenceEquals(priorFlight, restored) && scene._paused &&
            scene._fleet!.Vessels.Count == 2 && scene._world.TerrainSeed == 4242, "falló la restauración entre procesos");
        PressCheckpointButton(panel, "CheckpointBack");
        double initialFunds = career.Funds;
        scene.AnnounceFlightEvents();
        C22BrakeToContact(restored, 0.02);
        RequireCheckpoint(restored.Mode == FlightMode.Landed, "falló el aterrizaje tras reabrir");
        scene.AnnounceFlightEvents();
        RequireCheckpoint(career.CompletedMissions == 1 && C22Near(career.Funds, initialFunds) &&
            File.ReadAllText(careerPath) == previousCareer && File.ReadAllText(history) == previousHistory &&
            File.ReadAllText(normalPath) == "slot normal de control", "el proceso nuevo pagó o escribió al recuperar");
        GD.Print("CHECKPOINTPAUSE restarted restored=True paid_again=False files_unchanged=True");
    }

    private static T FindCheckpointControl<T>(Node root, string name) where T : Node
        => root.FindChild(name, recursive: true, owned: false) as T
        ?? throw new InvalidOperationException($"falta control {name}");

    private static void PressCheckpointButton(Node root, string name)
    {
        var button = FindCheckpointControl<Button>(root, name);
        RequireCheckpoint(!button.Disabled && button.IsVisibleInTree(), $"botón inaccesible {name}");
        button.EmitSignal(Button.SignalName.Pressed);
    }

    private static void RequireCheckpoint(bool value, string error)
    {
        if (!value)
        {
            throw new InvalidOperationException(error);
        }
    }
}
