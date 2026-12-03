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
    private async void RunBaseVisitorWindow()
    {
        SceneTree tree = GetTree();
        try
        {
            string? mode = System.Environment.GetEnvironmentVariable("ORS_BASE_VISITOR_PHASE");
            C22RequireReopen(mode is "serve" or "continue", "fase de base inválida");
            bool serve = mode == "serve";
            Editor.C22ValidateProfile(fresh: serve);
            C22RequireReopen(serve ? !File.Exists(GameFlow.SavePath) : File.Exists(GameFlow.SavePath),
                "slot incorrecto para la fase de base");
            string? previous = serve ? null : File.ReadAllText(GameFlow.SavePath);
            int height = System.Environment.GetEnvironmentVariable("ORS_BASE_VISITOR_HEIGHT") == "1080" ? 1080 : 720;
            tree.Root.ContentScaleSize = new Vector2I(height * 16 / 9, height);
            tree.Root.Size = tree.Root.ContentScaleSize;
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22ClickMenuButton(serve ? "menu.exampleBase" : "menu.continue");
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22RequireReopen(tree.CurrentScene is Main, "el menú no abrió vuelo de base");
            GD.Print($"BASEVISITOR menu={mode} pid={System.Environment.ProcessId} height={height}");
            await ((Main)tree.CurrentScene!).RunBaseVisitorWindowFlight(serve, previous, height);
            tree.Quit();
        }
        catch (Exception error)
        {
            GD.Print($"BASEVISITOR FAILED {error.GetType().Name}: {error.Message}");
            tree.Quit(1);
        }
    }
}

public partial class Main
{
    internal async Task RunBaseVisitorWindowFlight(bool serve, string? previous, int height)
    {
        SceneTree tree = GetTree();
        for (int i = 0; i < 180 && _fleet!.Vessels.Any(v => v.Mode == FlightMode.Physics); i++)
            await C22Wait(tree, 1);
        await C22Wait(tree, 3);

        RequireCheckpoint(GetViewportRect().Size == new Vector2(height * 16 / 9, height), "resolución inesperada de base");
        var fleet = _fleet ?? throw new InvalidOperationException("sin flota de base");
        RequireCheckpoint(fleet.Vessels.Count == 2 && ReferenceEquals(fleet.Active, _sim) &&
            _sim.CurrentBody.CodeName == "Moon" && _sim.Mode == FlightMode.Landed,
            $"no hay una base apoyada y activa desde el menú: n={fleet.Vessels.Count} " +
            $"active={ReferenceEquals(fleet.Active, _sim)} body={_sim.CurrentBody.CodeName} " +
            $"mode={_sim.Mode} height={_sim.Altitude:0.00} time={_sim.Time:0.00}");
        var visitor = fleet.Vessels[1];
        RequireCheckpoint(visitor.Mode == FlightMode.Landed && visitor.CurrentBody == _sim.CurrentBody &&
            (visitor.RigidBody.Position - _sim.RigidBody.Position).Magnitude <= BaseRules.MaxServiceDistance,
            "no llegó una visitante en alcance por el escenario real");
        var module = _vessel.Parts.Single(p => p.Definition.Id == "base_core_2x2");
        if (!serve)
        {
            var stored = FleetSaveService.LoadFile(GameFlow.SavePath, _system, out bool fromBackup, out _, out _);
            RequireCheckpoint(!fromBackup && stored.Count == 2 && _vessel.IsAnchored &&
                visitor.Vessel.FuelMass > 0.5 && C22Near(stored[1].Vessel.FuelMass, visitor.Vessel.FuelMass) &&
                C22Near(stored[0].Vessel.FuelMass, _vessel.FuelMass) &&
                previous == File.ReadAllText(GameFlow.SavePath) && !File.Exists(GameFlow.CareerPath),
                "Continuar no conservó la base/transferencia o escribió la carrera");
            Capture("reabierta");
            GD.Print($"BASEVISITOR resumed=True anchored=True fuel_preserved=True files_unchanged=True height={height}");
            return;
        }

        RequireCheckpoint(!_vessel.IsAnchored && C22Near(visitor.Vessel.FuelMass, 0.5), "estado inicial de ejercicio incorrecto");
        RequireCheckpoint(_hud.TutorialText == Localization.Get("flight.exampleBaseObjective"),
            "la práctica de base no tiene un objetivo propio y visible");

        ClickModule();
        RequireCheckpoint(_vessel.IsAnchored && _hud.MessageText.Contains("Anclar base"),
            "el clic real no ancló el módulo visible");
        int repairs = 0;
        while (BaseRules.HasDamagedParts(visitor.Vessel) && repairs++ < 15)
        {
            ClickModule();
            RequireCheckpoint(_vessel.IsAnchored && _hud.MessageText.Contains("Reparar desde base"),
                "la acción visible no reparó a la visitante");
            await C22Wait(tree, 1);
        }

        double baseBefore = _vessel.FuelMass, guestBefore = visitor.Vessel.FuelMass;
        ClickModule();
        double gain = visitor.Vessel.FuelMass - guestBefore;
        RequireCheckpoint(_hud.MessageText.Contains("Reabastecer desde base") && gain > 0 &&
            C22Near(baseBefore - _vessel.FuelMass, gain) && _vessel.IsAnchored && !File.Exists(GameFlow.CareerPath),
            "el clic no transfirió combustible de base/visitante o cambió economía/anclaje");
        await C22Wait(tree, 2);
        Capture("suministro");

        C22TapFlightKey(Key.Escape);
        await C22Wait(tree, 2);
        RequireCheckpoint(_paused && _pause.IsOpen, "la pausa real no se abrió");
        string caption = string.Format(Localization.Get("pause.save"), KeyMap.Label(KeyAction.Save));
        var save = _pause.FindChildren("*", "Button", true, false).OfType<Button>()
            .Single(x => x.IsVisibleInTree() && x.Text == caption);
        ClickOrdinaryButton(save);
        var saved = FleetSaveService.LoadFile(GameFlow.SavePath, _system, out bool backup, out _, out int index);
        RequireCheckpoint(!backup && saved.Count == 2 && index == 0 && saved[0].Vessel.IsAnchored &&
            C22Near(saved[1].Vessel.FuelMass, visitor.Vessel.FuelMass) && !File.Exists(GameFlow.CareerPath),
            "el guardado ordinario no conservó la operación o generó premio");
        GD.Print($"BASEVISITOR served=True anchored=True saved=True no_reward=True height={height}");

        void ClickModule()
        {
            var point = ScreenForTestPart(module);
            MotionAt(point, Vector2.Zero);
            ButtonAt(point, MouseButton.Left, true);
            ButtonAt(point, MouseButton.Left, false);
        }

        void Capture(string name)
        {
            string output = System.Environment.GetEnvironmentVariable("ORS_BASE_VISITOR_EVIDENCE")
                ?? throw new InvalidOperationException("sin destino de captura");
            var frame = tree.Root.GetTexture().GetImage();
            RequireCheckpoint(frame is not null && frame.SavePng(Path.Combine(output, $"{height}p-{name}.png")) == Error.Ok,
                "no se pudo guardar captura de vuelo");
        }
    }
}
