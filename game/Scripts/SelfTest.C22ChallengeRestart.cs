using System;
using System.IO;
using System.Linq;
using Godot;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Menu
{
    private async void RunC22ChallengeReopen()
    {
        SceneTree tree = GetTree();
        try
        {
            Editor.C22ValidateProfile(fresh: false);
            string? mode = System.Environment.GetEnvironmentVariable(Main.C22ChallengeFlightMode);
            C22RequireReopen(mode is "save" or "omit", "Modo de reapertura invalido");
            bool saved = mode == "save";
            C22RequireReopen(File.Exists(GameFlow.CareerPath)
                && File.Exists(GameFlow.SavePath) == saved
                && File.Exists(GameFlow.ChallengePath) == saved,
                "Archivos inesperados en el proceso nuevo");
            string career = File.ReadAllText(GameFlow.CareerPath);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22ClickMenuButton("menu.continue");
            if (!saved)
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22RequireReopen(tree.CurrentScene == this
                    && _status.Text == Localization.Get("menu.noSave"),
                    "Continuar sin F5 no mostro que falta la partida");
                C22ClickMenuButton("menu.quick");
            }

            for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            C22RequireReopen(tree.CurrentScene is Main, "El boton del menu no abrio el vuelo");
            var flight = (Main)tree.CurrentScene!;
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22RequireReopen(flight.C22ChallengeStepInMemory(expected: saved)
                && flight.C22CareerRestored() && career == File.ReadAllText(GameFlow.CareerPath)
                && File.Exists(GameFlow.SavePath) == saved && File.Exists(GameFlow.ChallengePath) == saved,
                "El reinicio no recupero exactamente el paso guardado y la carrera pagada");
            GD.Print($"C22CHALLENGETST REOPEN OK mode={mode} steps={(saved ? 1 : 0)} funds=1398 missions=1 pid={System.Environment.ProcessId}");
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.PrintErr("C22BUILDTST FAILED reopen: " + error.Message);
            tree.Quit(1);
        }
    }

    private void C22ClickMenuButton(string key)
    {
        var control = _texts.Single(entry => entry.Key == key).Control;
        Vector2 position = GetViewport().GetFinalTransform() * control.GetGlobalRect().GetCenter();
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventMouseButton
            {
                Position = position,
                GlobalPosition = position,
                ButtonIndex = MouseButton.Left,
                Pressed = pressed,
            });
        }
        Input.FlushBufferedEvents();
    }

    private static void C22RequireReopen(bool condition, string detail)
    {
        if (!condition)
            throw new InvalidOperationException(detail);
    }
}
