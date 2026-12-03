using System;
using System.Linq;
using Godot;

namespace Ors.Game;

public partial class Menu
{
    internal const string Phase1ExportRouteFlag = "--phase1-export-route";

    private static bool CheckPhase1BlankProfile(SceneTree tree)
    {
        try
        {
            Editor.C22ValidateProfile(fresh: true);
            string profile = System.Environment.GetEnvironmentVariable("ORS_CI_C22_PROFILE")!;
            if (Main.C22ProfileSnapshot(profile).Length != 0)
                throw new InvalidOperationException("El perfil de la misión no está vacío.");
            string[] switches =
            {
                "ORS_CI_C22_TEN_KILOMETRES", "ORS_CI_C22_ORBIT", "ORS_CI_C22_RETURN",
                "ORS_CI_C22_SOFT_RETURN", "ORS_CI_C22_DRY_CANDIDATE",
            };
            if (!SelfTest.HasFlag("--c22-build-launch-test")
                || switches.Any(name => System.Environment.GetEnvironmentVariable(name) != "1"))
                throw new InvalidOperationException("No se pidió el recorrido orbital seco completo.");
            GD.Print($"PHASE1EXETST BLANK OK pid={System.Environment.ProcessId}");
            return true;
        }
        catch (Exception error)
        {
            FailPhase1Route(tree, error);
            return false;
        }
    }

    private async void ClickPhase1Build()
    {
        SceneTree tree = GetTree();
        try
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Button button = (Button)_texts.Single(item => item.Key == "menu.build").Control;
            Rect2 bounds = button.GetGlobalRect();
            if (!button.IsVisibleInTree() || button.Disabled || !bounds.HasArea())
                throw new InvalidOperationException("El botón Construir no está disponible.");
            Vector2 point = GetViewport().GetFinalTransform() * bounds.GetCenter();
            foreach (bool pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventMouseButton
                {
                    Position = point, GlobalPosition = point, ButtonIndex = MouseButton.Left, Pressed = pressed,
                });
            Input.FlushBufferedEvents();
            GD.Print("PHASE1EXETST MENU Build CLICK");

            for (int frames = 0; frames < 180 && tree.CurrentScene is not Editor; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (tree.CurrentScene is not Editor)
                throw new InvalidOperationException("Construir no abrió la escena del editor.");
        }
        catch (Exception error)
        {
            FailPhase1Route(tree, error);
        }
    }

    private static void FailPhase1Route(SceneTree tree, Exception error)
    {
        GD.PrintErr("PHASE1EXETST FAILED: " + error.Message);
        tree.Quit(1);
    }
}
