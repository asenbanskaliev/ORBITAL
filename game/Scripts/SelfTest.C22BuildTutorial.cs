using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Persistence;
using Ors.Core.Text;
using Ors.Core.Tutorials;

namespace Ors.Game;

public partial class Menu
{
    private async void RunC22BuildTutorial()
    {
        SceneTree tree = GetTree();
        try
        {
            string? phase = System.Environment.GetEnvironmentVariable("ORS_CI_C22_BUILD_TUTORIAL");
            C22RequireReopen(phase is "build" or "resume", "Fase de tutorial invalida");
            bool resume = phase == "resume";
            Editor.C22ValidateProfile(fresh: !resume);
            string? saved = resume ? File.ReadAllText(GameFlow.SavePath) : null;
            C22RequireReopen(resume
                ? SaveGameService.ReadTutorials(saved!).IsCompleted(BuildTutorial.TutorialId)
                : !File.Exists(GameFlow.SavePath),
                "La fase inicial no debe tener partida; la reapertura debe traer el tutorial real");
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22ClickMenuButton(resume ? "menu.continue" : "menu.build");
            for (int frames = 0; frames < 180
                && (resume ? tree.CurrentScene is not Main : tree.CurrentScene is not Editor); frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            if (resume)
            {
                // Continue carga directamente el vuelo, no un editor que
                // pueda recalcular «completo» por las piezas del diseno.
                C22RequireReopen(tree.CurrentScene is Main && GameFlow.Tutorials.IsCompleted(BuildTutorial.TutorialId)
                    && !GameFlow.Tutorials.IsCompleted(FlightTutorial.TutorialId)
                    && File.ReadAllText(GameFlow.SavePath) == saved,
                    "Continuar no leyo el tutorial de construccion guardado");
                GD.Print($"C22BUILDTUTORIALTST REOPEN OK tutorial=build flight=False pid={System.Environment.ProcessId}");
            }
            else
            {
                C22RequireReopen(tree.CurrentScene is Editor, "Construir no abrio el editor real");
                await ((Editor)tree.CurrentScene!).C22FollowBuildTutorial(tree);
            }
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.PrintErr("C22BUILDTST FAILED build tutorial: " + error.Message);
            tree.Quit(1);
        }
    }
}

public partial class Editor
{
    internal async Task C22FollowBuildTutorial(SceneTree tree)
    {
        C22Assert(_vessel.Parts.Count == 0 && !GameFlow.Tutorials.IsCompleted(BuildTutorial.TutorialId),
            "El tutorial debe empezar en un editor vacio");
        if (_symmetry)
            C22Key(Key.X);
        C22Assert(!_symmetry, "La simetria no se desconecto");

        void Expect(string current, params string[] prior)
        {
            C22Assert(_buildTutorial.Current is { } step && step.Id == current
                && _buildTutorial.CompletedStepIds.SequenceEqual(prior)
                && _status.Text.Contains(step.Title, StringComparison.Ordinal)
                && !GameFlow.Tutorials.IsCompleted(BuildTutorial.TutorialId),
                $"La guia visible no avanza al paso {current}: {_buildTutorial.Current?.Id}");
            GD.Print($"C22BUILDTUTORIALTST STEP next={current} completed={string.Join(",", prior)}");
        }

        Expect("command");
        await C22PlaceByInput(tree, "capsule_small", 0, 3, 1);
        Expect("tank", "command");
        await C22PlaceByInput(tree, "tank_1x2", 0, 1, 2);
        Expect("engine", "command", "tank");
        await C22PlaceByInput(tree, "engine_kolibri", 0, 0, 3);
        Expect("parachute", "command", "tank", "engine");
        // El paso «valid» no debe completarse solo por tener un paracaidas.
        await C22PlaceByInput(tree, "parachute_2x1", 4, 5, 4);
        Expect("valid", "command", "tank", "engine", "parachute");
        C22Assert(!_vessel.Validate().IsValid, "La pieza separada no dejo pendiente la validacion");
        await C22PlaceByInput(tree, "parachute_2x1", 0, 5, 5);
        Expect("valid", "command", "tank", "engine", "parachute");

        Vector2 point = GetViewport().GetFinalTransform() * ToScreen(4.5, 5.5);
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventMouseButton
            {
                Position = point,
                GlobalPosition = point,
                ButtonIndex = MouseButton.Right,
                Pressed = pressed,
            });
        }
        Input.FlushBufferedEvents();
        C22Assert(_vessel.Parts.Count == 4 && _vessel.Validate().IsValid
            && _buildTutorial.IsComplete && _buildTutorial.CompletedStepIds.SequenceEqual(
                new[] { "command", "tank", "engine", "parachute", "valid" })
            && _status.Text.Contains(Localization.Get("editor.tutorial.done"), StringComparison.Ordinal)
            && GameFlow.Tutorials.IsCompleted(BuildTutorial.TutorialId)
            && !File.Exists(GameFlow.SavePath),
            "El clic de correccion no marco la guia completa en memoria y en el editor");
        GD.Print("C22BUILDTUTORIALTST EDITOR COMPLETE OK");
        C22Key(Key.Enter);
        for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        C22Assert(tree.CurrentScene is Main, "Enter no abrio el vuelo posterior al tutorial");
        ((Main)tree.CurrentScene!).C22SaveBuildTutorial();
    }
}

public partial class Main
{
    internal void C22SaveBuildTutorial()
    {
        C22RequireFlight(GameFlow.Tutorials.IsCompleted(BuildTutorial.TutorialId)
            && !GameFlow.Tutorials.IsCompleted(FlightTutorial.TutorialId),
            "El lanzamiento desde el editor perdio el tutorial de construccion ya completado");
        C22TapFlightKey(Key.F5);
        C22RequireFlight(File.Exists(GameFlow.SavePath)
            && SaveGameService.ReadTutorials(File.ReadAllText(GameFlow.SavePath)).IsCompleted(BuildTutorial.TutorialId)
            && !SaveGameService.ReadTutorials(File.ReadAllText(GameFlow.SavePath)).IsCompleted(FlightTutorial.TutorialId),
            "F5 no guardo solamente el tutorial de construccion completado");
        GD.Print($"C22BUILDTUTORIALTST SAVE OK tutorial=build flight=False pid={System.Environment.ProcessId}");
    }
}
