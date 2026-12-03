using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Menu
{
    private async void RunDockStationWindow()
    {
        SceneTree tree = GetTree();
        try
        {
            string? mode = System.Environment.GetEnvironmentVariable("ORS_DOCK_PHASE");
            C22RequireReopen(mode is "dock" or "continue", "fase de atraque inválida");
            bool dock = mode == "dock";
            Editor.C22ValidateProfile(fresh: dock);
            string? previous = dock ? null : File.ReadAllText(GameFlow.SavePath);
            C22RequireReopen(!dock || !File.Exists(GameFlow.SavePath), "perfil de atraque no vacío");
            int height = System.Environment.GetEnvironmentVariable("ORS_DOCK_HEIGHT") == "1080" ? 1080 : 720;
            tree.Root.ContentScaleSize = new Vector2I(height * 16 / 9, height);
            tree.Root.Size = tree.Root.ContentScaleSize;
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22ClickMenuButton(dock ? "menu.exampleDock" : "menu.continue");
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22RequireReopen(tree.CurrentScene is Main, "el menú no abrió vuelo de atraque");
            GD.Print($"DOCKSTATION menu={mode} pid={System.Environment.ProcessId} height={height}");
            await ((Main)tree.CurrentScene!).RunDockStationFlight(dock, previous, height);
            tree.Quit();
        }
        catch (Exception error)
        {
            GD.Print($"DOCKSTATION FAILED {error.GetType().Name}: {error.Message}");
            tree.Quit(1);
        }
    }
}

public partial class Main
{
    internal async Task RunDockStationFlight(bool dock, string? previous, int height)
    {
        SceneTree tree = GetTree();
        await C22Wait(tree, 3);
        var fleet = _fleet ?? throw new InvalidOperationException("sin flota de atraque");
        RequireCheckpoint(GetViewportRect().Size == new Vector2(height * 16 / 9, height) &&
            ReferenceEquals(fleet.Active, _sim) && ReferenceEquals(_hud.Sim, _sim), "resolución o nave activa incorrectas");

        if (!dock)
        {
            RequireCheckpoint(fleet.Vessels.Count == 1 && _sim.Vessel.Name == DockStationTemplate.ShuttleName &&
                _vessel.Parts.Count(p => p.Definition.Category == PartCategory.Docking) == 2 &&
                _vessel.Parts.Count(p => p.Definition.Id == "probe_core") == 2 && !_vessel.IsAnchored &&
                previous == File.ReadAllText(GameFlow.SavePath) && !File.Exists(GameFlow.CareerPath),
                "Continuar no conservó la nave fusionada o escribió la carrera");
            Capture("fusion-reabierta");
            GD.Print($"DOCKSTATION resumed=True merged=True ports=2 files_unchanged=True height={height}");
            return;
        }

        RequireCheckpoint(fleet.Vessels.Count == 2 && _sim.Vessel.Name == DockStationTemplate.ShuttleName &&
            fleet.Vessels[1].Vessel.Name == DockStationTemplate.StationName &&
            _hud.TutorialText == Localization.Get("flight.exampleDockHint") && _vessel.HasReactionControl,
            "no hay encuentro ni objetivo visible propio");
        FlightSimulator station = fleet.Vessels[1];
        DockingCheck initial = DockingRules.Evaluate(_vessel, _sim.RigidBody, station.Vessel, station.RigidBody);
        int pieces = _vessel.Parts.Count + station.Vessel.Parts.Count;
        RequireCheckpoint(initial.HasPorts && !initial.DistanceOk && initial.AngleOk && initial.SpeedOk,
            "el fixture debe empezar fuera de alcance, alineado y sin impulso relativo");
        await C22Wait(tree, 35);
        RequireCheckpoint(fleet.Vessels.Count == 2, "se acoplaron antes de usar los controles");
        Capture("objetivo");

        C22TapFlightKey(KeyMap.KeyFor(KeyAction.Fleet));
        await C22Wait(tree, 2);
        RequireCheckpoint(ReferenceEquals(_sim, station) &&
            _hud.TutorialText == string.Format(Localization.Get("flight.exampleDockSwitch"), KeyMap.Label(KeyAction.Fleet)),
            "el objetivo no identificó el cambio real de mando a estación");
        C22TapFlightKey(KeyMap.KeyFor(KeyAction.Fleet));
        await C22Wait(tree, 2);
        RequireCheckpoint(_sim.Vessel.Name == DockStationTemplate.ShuttleName &&
            _hud.TutorialText == Localization.Get("flight.exampleDockHint"), "el mando no regresó a lanzadera");

        double starterFuel = _vessel.FuelMass;
        C22Press(Key.Shift, true);
        C22Press(Key.Up, true);
        await C22Wait(tree, 12);
        C22Press(Key.Up, false);
        C22Press(Key.Shift, false);
        DockingCheck afterInput = DockingRules.Evaluate(_vessel, _sim.RigidBody, station.Vessel, station.RigidBody);
        RequireCheckpoint(_vessel.FuelMass < starterFuel && afterInput.RelativeSpeed > initial.RelativeSpeed,
            $"las teclas reales no movieron la nave: velocidad={afterInput.RelativeSpeed:0.000}");
        for (int i = 0; i < 280 && fleet.Vessels.Count > 1; i++)
            await C22Wait(tree, 1);
        DockingCheck end = DockingRules.Evaluate(_vessel, _sim.RigidBody, station.Vessel, station.RigidBody);
        RequireCheckpoint(fleet.Vessels.Count == 1 && ReferenceEquals(fleet.Active, _sim) &&
            _vessel.Parts.Count == pieces && _vessel.Validate().IsValid &&
            _vessel.Parts.Count(p => p.Definition.Category == PartCategory.Docking) == 2 &&
            _hud.TutorialText == Localization.Get("flight.exampleDockDone"),
            $"no se completó el atraque real: d={end.Distance:0.000} v={end.RelativeSpeed:0.000} aviso={_hud.MessageText}");
        Capture("fusion");

        C22TapFlightKey(Key.Escape);
        await C22Wait(tree, 2);
        RequireCheckpoint(_paused && _pause.IsOpen, "la pausa real no se abrió");
        string caption = string.Format(Localization.Get("pause.save"), KeyMap.Label(KeyAction.Save));
        var save = _pause.FindChildren("*", "Button", true, false).OfType<Button>()
            .Single(x => x.IsVisibleInTree() && x.Text == caption);
        ClickOrdinaryButton(save);
        var saved = FleetSaveService.LoadFile(GameFlow.SavePath, _system, out bool backup, out _, out int index);
        RequireCheckpoint(!backup && saved.Count == 1 && index == 0 && saved[0].Vessel.Parts.Count == pieces &&
            !File.Exists(GameFlow.CareerPath), "el guardado no conservó la fusión o generó premio");
        GD.Print($"DOCKSTATION docked=True initial_separate=True input=True saved=True no_reward=True height={height}");

        void Capture(string name)
        {
            string directory = System.Environment.GetEnvironmentVariable("ORS_DOCK_EVIDENCE")
                ?? throw new InvalidOperationException("sin destino de captura");
            var frame = tree.Root.GetTexture().GetImage();
            RequireCheckpoint(frame is not null && frame.SavePng(Path.Combine(directory, $"{height}p-{name}.png")) == Error.Ok,
                "no se pudo guardar captura de atraque");
        }
    }
}
