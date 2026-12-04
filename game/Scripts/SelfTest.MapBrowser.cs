using System;
using System.Threading.Tasks;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    internal static async void StartMapBrowserSelfTest()
    {
        try
        {
            var tree = (SceneTree)Engine.GetMainLoop();
            await MapUiFrames(tree, 3);
            if (tree.CurrentScene is not Main scene)
                throw new InvalidOperationException("falta la escena Main");

            var ui = scene._mapBrowser;
            var firstShip = scene._sim;
            var originalStage = firstShip.Vessel.ActiveStageIndex;
            var originalWarp = scene.Warp.Index;
            var body = firstShip.CurrentBody;
            var candidates = MapTransferDestinations(firstShip);
            NeedMapUi(candidates.Count >= 2 && scene._target is null, "perfil de prueba no limpio");
            NeedMapUi(!scene._renderer.MapMode && !ui.Surface.Visible, "el mapa debería empezar cerrado");

            Rect2 toggleRect = ui.ToggleButton.GetGlobalRect();
            NeedMapUi(toggleRect.HasArea() && ui.ToggleButton.IsVisibleInTree() && !ui.ToggleButton.Disabled,
                $"el botón no está listo: {toggleRect}");
            int togglePresses = 0;
            ui.ToggleButton.Pressed += () => togglePresses++;
            await MapUiClick(tree, toggleRect.GetCenter());
            if (ui.UsesCompactMap)
            {
                NeedMapUi(scene._renderer.MapMode && !ui.Surface.Visible, "el mapa compacto no abrió plegado");
                await MapUiClick(tree, ui.CompactMenuButton.GetGlobalRect().GetCenter());
            }
            NeedMapUi(scene._renderer.MapMode && ui.Surface.Visible,
                $"el botón no abre el mapa: rect={toggleRect}, viewport={tree.Root.GetVisibleRect()}, pressed={togglePresses}");
            var catcher = new MapUiPointerWitness();
            scene.AddChild(catcher);

            await MapUiClick(tree, ui.BodyButton(body).GetGlobalRect().GetCenter());
            NeedMapUi(ReferenceEquals(ui.Inspected, body) && scene._target is null, "inspeccionar cuerpo eligió destino");
            NeedMapUi(ui.SetButton.Disabled && ui.ReasonText.Length > 0, "falta razón visible del cuerpo no compatible");
            await MapUiClick(tree, ui.SetButton.GetGlobalRect().GetCenter());
            NeedMapUi(scene._target is null, "un botón deshabilitado eligió el cuerpo actual");

            // Mide routing real: ningún clic ni rueda sobre el panel llegó a
            // _UnhandledInput del juego. Luego prueba gesto que termina fuera.
            var padding = ui.Surface.GetGlobalRect().Position + new Vector2(4, 4);
            var prior = catcher.Unhandled;
            await MapUiClick(tree, padding);
            Vector2 wheel = tree.Root.GetFinalTransform() * padding;
            // El backend envía pulsación y suelta de rueda. Dejar sólo la
            // pulsación mantendría capturado el foco para el siguiente clic.
            foreach (bool pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventMouseButton
                {
                    ButtonIndex = MouseButton.WheelDown,
                    Pressed = pressed,
                    Position = wheel,
                    GlobalPosition = wheel,
                });
            Input.FlushBufferedEvents();
            await MapUiFrames(tree, 2);
            NeedMapUi(catcher.Unhandled == prior, "el panel dejó pasar clic o rueda");

            var name = ui.BodyButton(candidates[0]).GetGlobalRect().GetCenter();
            Transform2D pointer = tree.Root.GetFinalTransform();
            var outside = pointer * new Vector2(18, 12);
            MapUiMouse(pointer * name, true);
            Input.FlushBufferedEvents();
            await MapUiFrames(tree, 1);
            Input.ParseInputEvent(new InputEventMouseMotion
            {
                ButtonMask = MouseButtonMask.Left,
                Position = outside,
                GlobalPosition = outside,
                Relative = outside - pointer * name,
            });
            MapUiMouse(outside, false);
            Input.FlushBufferedEvents();
            await MapUiFrames(tree, 2);
            NeedMapUi(ReferenceEquals(ui.Inspected, body) && scene._target is null, "un arrastre se interpretó como clic");

            Button candidateButton = ui.BodyButton(candidates[0]);
            int candidatePresses = 0;
            candidateButton.Pressed += () => candidatePresses++;
            Rect2 candidateRect = candidateButton.GetGlobalRect();
            await MapUiClick(tree, candidateRect.GetCenter());
            NeedMapUi(ReferenceEquals(ui.Inspected, candidates[0]) && scene._target is null
                && !ui.SetButton.Disabled, $"inspeccionar objetivo no debe fijarlo: rect={candidateRect}, "
                    + $"before={name}, pressed={candidatePresses}, inspected={ui.Inspected?.DisplayName}, "
                    + $"target={scene._target?.DisplayName}, disabled={ui.SetButton.Disabled}");
            await MapUiClick(tree, ui.SetButton.GetGlobalRect().GetCenter());
            NeedMapUi(ReferenceEquals(scene._target, candidates[0])
                && ReferenceEquals(scene._renderer.Target, candidates[0])
                && ReferenceEquals(scene._hud.Target, candidates[0]), "selección no publicada por la ruta de vuelo");
            await MapUiClick(tree, ui.ClearButton.GetGlobalRect().GetCenter());
            NeedMapUi(scene._target is null && scene._renderer.Target is null && ui.ClearButton.Disabled,
                "Quitar destino no limpió el destino y su presentación");

            // Dejar el cableado de teclado vivo, también tras usar un botón.
            var targetKey = Enum.Parse<Key>(KeyMap.Label(Ors.Core.Settings.KeyAction.Target), true);
            Input.ParseInputEvent(new InputEventKey { Keycode = targetKey, Pressed = true });
            await MapUiFrames(tree, 2);
            Input.ParseInputEvent(new InputEventKey { Keycode = targetKey, Pressed = false });
            NeedMapUi(ReferenceEquals(scene._target, candidates[0]), "el atajo existente dejó de elegir destino");
            NeedMapUi(ReferenceEquals(scene._sim, firstShip) && firstShip.Vessel.ActiveStageIndex == originalStage
                && scene.Warp.Index == originalWarp && scene._transferPilot is null, "el panel accionó la nave");
            await MapUiClick(tree, ui.ToggleButton.GetGlobalRect().GetCenter());
            NeedMapUi(!scene._renderer.MapMode && !ui.Surface.Visible, "el botón no cierra el mapa");
            GD.Print("MAPBROWSER OK mouse=true inspect=true explicit_target=true clear=true keyboard=true input_isolated=true");
            SelfTest.Quit(0);
        }
        catch (Exception error)
        {
            GD.Print($"MAPBROWSER FAIL {error.GetType().Name}: {error.Message}");
            SelfTest.Quit(1);
        }
    }

    private static void NeedMapUi(bool valid, string message)
    {
        if (!valid)
            throw new InvalidOperationException(message);
    }

    private static async Task MapUiFrames(SceneTree tree, int count)
    {
        for (int i = 0; i < count; i++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    private static void MapUiMouse(Vector2 point, bool pressed)
        => Input.ParseInputEvent(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left,
            Pressed = pressed,
            ButtonMask = pressed ? MouseButtonMask.Left : 0,
            Position = point,
            GlobalPosition = point,
        });

    private static async Task MapUiClick(SceneTree tree, Vector2 point)
    {
        Vector2 input = tree.Root.GetFinalTransform() * point;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = input, GlobalPosition = input });
        Input.FlushBufferedEvents();
        await MapUiFrames(tree, 1);
        MapUiMouse(input, true);
        MapUiMouse(input, false);
        Input.FlushBufferedEvents();
        await MapUiFrames(tree, 3);
    }
}

public partial class MapUiPointerWitness : Node
{
    internal int Unhandled { get; private set; }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton)
            Unhandled++;
    }
}
