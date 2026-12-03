using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;
using Ors.Core.Tutorials;
using Ors.Core.World;

namespace Ors.Game;

public partial class Menu
{
    private async void RunOrdinaryRecovery()
    {
        SceneTree tree = GetTree();
        try
        {
            string? mode = System.Environment.GetEnvironmentVariable("ORS_ORDINARY_RECOVERY_PHASE");
            C22RequireReopen(mode is "create" or "continue", "fase de reapertura inválida");
            bool create = mode == "create";
            Editor.C22ValidateProfile(fresh: create);
            string[] paths = Main.OrdinaryRecoveryPaths();
            if (create)
                C22RequireReopen(paths.All(p => !File.Exists(p)), "perfil de control no vacío");
            string[]? previous = create ? null : paths.Select(File.ReadAllText).ToArray();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22ClickMenuButton(create ? "menu.quick" : "menu.continue");
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22RequireReopen(tree.CurrentScene is Main, "el botón de menú no abrió vuelo normal");
            GD.Print($"ORDINARYRECOVERY menu={mode} pid={System.Environment.ProcessId}");
            await ((Main)tree.CurrentScene!).RunOrdinaryRecoveryProbe(create, previous);
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.Print($"ORDINARYRECOVERY FAILED {error.GetType().Name}: {error.Message}");
            tree.Quit(1);
        }
    }
}

public partial class Main
{
    private const string OrdinaryActive = "Descenso ordinario · nave al mando";
    private const string OrdinaryOther = "Descenso ordinario · segunda nave";
    private const string OrdinaryPoint = "Punto previo al premio";

    internal static string[] OrdinaryRecoveryPaths() =>
        new[] { GameFlow.SavePath, GameFlow.CareerPath, GameFlow.ChallengePath,
            Path.Combine(GameFlow.UserDataDir, FlightCheckpointStore.HistoryFileName) };

    internal async Task RunOrdinaryRecoveryProbe(bool create, string[]? previous)
    {
        SceneTree tree = GetTree();
        string[] paths = OrdinaryRecoveryPaths();
        if (create)
        {
            var world = new WorldSettings { Difficulty = Difficulty.Normal, TerrainSeed = 9341 };
            var system = DefaultSolarSystem.Create(world);
            var moon = system.Require("Moon");
            var inactive = C22LanderProbe(system, moon, 1_100);
            var active = C22LanderProbe(system, moon, 1_200);
            inactive.Vessel.Name = OrdinaryOther;
            active.Vessel.Name = OrdinaryActive;
            active.Vessel.Parts[1].Fuel = 13.25;
            ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { inactive, active }, system, world, 0, 1));
            _fleet!.SetActive(1); // The synthetic fixture starts with the second vessel selected.
            RequireCheckpoint(ReferenceEquals(_sim, active) && ReferenceEquals(_fleet.Active, active), "fixture no apunta a la segunda nave");
            var tutorials = new TutorialProgress();
            tutorials.Complete(BuildTutorial.TutorialId);
            GameFlow.BeginTutorials(tutorials);
            var climb = C22ClimbProbe(system, system.Require("Earth"), 11_000);
            (_challenge, _) = AdvanceChallengeState(_challenge, _challengeProgress, climb);
            RequireCheckpoint(_challengeProgress.Challenges.Any(c => c.CompletedSteps is { Count: > 0 }),
                "el fixture no contiene progreso real de desafío");
            OpenProbePause();
            await C22Wait(tree, 2);
            ClickOrdinaryButton(FindCheckpointControl<Button>(_pause, "OpenCheckpoints"));
            await C22Wait(tree, 2);
            var panel = _checkpointPanel ?? throw new InvalidOperationException("sin puntos de vuelo");
            var name = FindCheckpointControl<LineEdit>(panel, "CheckpointName");
            name.Text = OrdinaryPoint;
            name.EmitSignal(LineEdit.SignalName.TextChanged, OrdinaryPoint);
            ClickOrdinaryButton(FindCheckpointControl<Button>(panel, "CheckpointSave"));
            RequireCheckpoint(File.Exists(paths[3]), "Crear punto no escribió historial");
            ClickOrdinaryButton(FindCheckpointControl<Button>(panel, "CheckpointBack"));
            await C22Wait(tree, 2);
            string caption = string.Format(Localization.Get("pause.save"), KeyMap.Label(KeyAction.Save));
            var save = _pause.FindChildren("*", "Button", true, false).OfType<Button>()
                .Single(x => x.IsVisibleInTree() && x.Text == caption);
            ClickOrdinaryButton(save);
            RequireCheckpoint(File.Exists(paths[0]) && File.Exists(paths[2]), "Guardar partida no escribió slot/progreso");
            string slot = File.ReadAllText(paths[0]);
            string progress = File.ReadAllText(paths[2]);
            string history = File.ReadAllText(paths[3]);
            var saved = FleetSaveService.LoadFile(paths[0], system, out bool backup, out int? missions, out int index);
            RequireCheckpoint(!backup && saved.Count == 2 && index == 1 && saved[1].Vessel.Name == OrdinaryActive
                && saved[1].Mode == FlightMode.Physics && !saved[1].LandingPaid && missions == 0 &&
                Main.IsFleetSave(slot) && GameFlow.TutorialsForStart(paths[0], true).IsCompleted(BuildTutorial.TutorialId),
                "el guardado ordinario no conservó la segunda nave en vuelo o el tutorial previo al premio");
            FlightIncome income = _income ?? throw new InvalidOperationException("sin carrera ordinaria");
            double before = income.Career.Funds;
            ReplayOrdinaryContact(active);
            RequireCheckpoint(income.Career.CompletedMissions == 1 && C22Near(income.Career.Funds, before + CareerRules.MissionReward) &&
                File.Exists(paths[1]) && C22Near(CareerState.FromJson(File.ReadAllText(paths[1])).Funds, income.Career.Funds) &&
                slot == File.ReadAllText(paths[0]) && progress == File.ReadAllText(paths[2]) && history == File.ReadAllText(paths[3]),
                "el único premio real no se guardó o tocó la partida original");
            GD.Print($"ORDINARYRECOVERY saved=True vessels=2 active=2 progress=True checkpoint=True missions=1 pid={System.Environment.ProcessId}");
            return;
        }

        string[] baseline = previous ?? throw new InvalidOperationException("faltan archivos de la primera instancia");
        var resumed = _sim;
        var fleet = _fleet ?? throw new InvalidOperationException("sin flota al continuar");
        RequireCheckpoint(fleet.Vessels.Count == 2 && fleet.Vessels[0].Vessel.Name == OrdinaryOther &&
            ReferenceEquals(fleet.Vessels[1], resumed) && resumed.Vessel.Name == OrdinaryActive &&
            ReferenceEquals(_renderer.Sim, resumed) && ReferenceEquals(_hud.Sim, resumed) && _world.TerrainSeed == 9341 &&
            C22Near(resumed.Vessel.Parts[1].Fuel, 13.25), "Continuar no restauró nave al mando, mundo, recursos o HUD");
        RequireCheckpoint(ReferenceEquals(fleet.Active, resumed), "Continuar dejó la primera nave activa dentro de la flota");
        RequireCheckpoint(GameFlow.Tutorials.IsCompleted(BuildTutorial.TutorialId) &&
            ChallengeProgress.FromJson(baseline[2]).Challenges.Any(c => c.CompletedSteps is { Count: > 0 }) &&
            _challengeProgress.ToJson() == baseline[2] && resumed.LandingPaid,
            "Continuar no recuperó progreso o no reconoció un aterrizaje ya pagado");
        FlightIncome resumedIncome = _income ?? throw new InvalidOperationException("sin carrera cargada de disco");
        RequireCheckpoint(resumedIncome.Career.CompletedMissions == 1 &&
            C22Near(resumedIncome.Career.Funds, CareerState.FromJson(baseline[1]).Funds), "la carrera no se reabrió");
        OpenProbePause();
        await C22Wait(tree, 2);
        ReplayOrdinaryContact(resumed);
        RequireCheckpoint(resumedIncome.Career.CompletedMissions == 1 && File.ReadAllText(paths[1]) == baseline[1],
            "el slot ordinario repitió el premio");
        ClickOrdinaryButton(FindCheckpointControl<Button>(_pause, "OpenCheckpoints"));
        await C22Wait(tree, 2);
        var reopened = _checkpointPanel ?? throw new InvalidOperationException("sin panel al recuperar");
        var entries = FindCheckpointControl<ItemList>(reopened, "CheckpointList");
        RequireCheckpoint(entries.ItemCount == 1 && entries.GetItemText(0) == OrdinaryPoint, "no reabrió el punto de vuelo de la partida");
        entries.Select(0);
        entries.EmitSignal(ItemList.SignalName.ItemSelected, 0);
        ClickOrdinaryButton(FindCheckpointControl<Button>(reopened, "CheckpointRequestRestore"));
        await C22Wait(tree, 2);
        ClickOrdinaryButton(FindCheckpointControl<Button>(reopened, "CheckpointConfirm"));
        var restored = _sim;
        RequireCheckpoint(_paused && !ReferenceEquals(resumed, restored) && restored.Vessel.Name == OrdinaryActive &&
            _fleet!.Vessels.Count == 2 && ReferenceEquals(_fleet.Active, restored) && restored.LandingPaid,
            "la restauración del punto no conservó nave, pausa o protección del premio");
        ReplayOrdinaryContact(restored);
        RequireCheckpoint(resumedIncome.Career.CompletedMissions == 1 && baseline.SequenceEqual(paths.Select(File.ReadAllText)),
            "el punto repitió el premio o sobrescribió archivos");
        GD.Print($"ORDINARYRECOVERY reopened=True vessels=2 active=2 progress=True ordinary_replay_paid=False checkpoint_replay_paid=False files_unchanged=True pid={System.Environment.ProcessId}");
    }

    private void OpenProbePause()
    {
        C22Press(Key.Escape, pressed: true);
        C22Press(Key.Escape, pressed: false);
        RequireCheckpoint(_paused && _pause.IsOpen, "Escape no abrió la pausa real");
    }

    private void ReplayOrdinaryContact(FlightSimulator flight)
    {
        AnnounceFlightEvents();
        C22BrakeToContact(flight, 0.02);
        RequireCheckpoint(flight.Mode == FlightMode.Landed && flight.LastImpactSpeed > 0, "no hubo contacto de control");
        AnnounceFlightEvents();
    }

    private static void ClickOrdinaryButton(Button button)
    {
        RequireCheckpoint(!button.Disabled && button.IsVisibleInTree() && button.GetGlobalRect().Size.X > 0,
            $"control real no disponible: {button.Name}");
        var point = button.GetViewport().GetFinalTransform() * button.GetGlobalRect().GetCenter();
        foreach (bool pressed in new[] { true, false })
            Input.ParseInputEvent(new InputEventMouseButton
            {
                Position = point, GlobalPosition = point, ButtonIndex = MouseButton.Left, Pressed = pressed,
            });
        Input.FlushBufferedEvents();
    }
}
