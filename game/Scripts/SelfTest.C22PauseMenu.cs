using System;
using System.Linq;
using Godot;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    // Caso P10 de C22: portar el trayecto de pausa del PR #20, sin la preparación
    // del salto ni los demás casos de aquella rama.
    private async void RunC22PauseMenuAudit()
    {
        const string mainPath = "res://Scenes/Main.tscn";
        const string menuPath = "res://Scenes/Menu.tscn";
        const int timeoutFrames = 180;
        SceneTree tree = GetTree();

        try
        {
            await C22Wait(tree, 2);
            Require(tree.CurrentScene == this && SceneFilePath == mainPath && !_pause.IsOpen && !_paused,
                "No se inició en vuelo sin pausa.");

            int seed = _world.TerrainSeed;
            Require(seed == 0, $"La semilla del terreno no es la de fábrica: {seed}.");
            GD.Print($"C22PAUSEMENU P10 CHECKPOINT inicio={mainPath} seed={seed} fotograma={Engine.GetProcessFrames()}");
            C22Press(Key.Escape, pressed: true);
            C22Press(Key.Escape, pressed: false);
            await C22Wait(tree, 2);
            Require(tree.CurrentScene == this && _pause.IsOpen && _paused, "Escape no abrió la pausa de vuelo.");

            var button = _pause.PanelRoot.FindChildren("*", "Button", true, false).OfType<Button>()
                .Single(item => item.IsVisibleInTree() && !item.Disabled && item.Text == Localization.Get("pause.menu"));
            Viewport viewport = GetViewport();
            Vector2 center = button.GetGlobalRect().GetCenter();
            Require(viewport.GetVisibleRect().HasPoint(center), "El botón de salida quedó fuera del viewport.");
            Vector2 position = viewport.GetFinalTransform() * center;
            // Solo cambia el botón del ratón en el control negativo; el resultado esperado no cambia.
            MouseButton click = SelfTest.HasFlag("--c22-pause-menu-wrong-button") ? MouseButton.Right : MouseButton.Left;
            GD.Print($"C22PAUSEMENU P10 CHECKPOINT pausa=True input=Escape,{click} posición={position} fotograma={Engine.GetProcessFrames()}");
            foreach (bool pressed in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventMouseButton
                {
                    Position = position,
                    GlobalPosition = position,
                    ButtonIndex = click,
                    Pressed = pressed,
                });
            }

            Input.FlushBufferedEvents();
            int frames = 0;
            while (tree.CurrentScene is not Menu && frames < timeoutFrames)
            {
                await C22Wait(tree, 1);
                ++frames;
            }

            Require(tree.CurrentScene is Menu && tree.CurrentScene.SceneFilePath == menuPath,
                $"No abrió Menu.tscn en {timeoutFrames} fotogramas.");
            GD.Print($"C22PAUSEMENU P10 OK inicio={mainPath} input=Escape,{click} fin={menuPath} fotogramas={frames}");
            SelfTest.Quit(0);
        }
        catch (Exception error)
        {
            GD.Print($"C22PAUSEMENU P10 FALLIDO {error.Message}");
            SelfTest.Quit(1);
        }

        static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
