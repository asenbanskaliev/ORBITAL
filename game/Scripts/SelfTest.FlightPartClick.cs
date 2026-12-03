using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    internal async Task CheckFlightPartClick(SceneTree tree)
    {
        for (int frames = 0; frames < 180 && _sim.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        await C22Wait(tree, 2);

        PartInstance engine = _vessel.Parts.Single(part => part.Definition.Id == "engine_kolibri");
        C22RequireFlight(_sim.Mode == FlightMode.Landed && engine.Attached && !engine.EngineOn
            && ActivationZones.Zones(_vessel, _sim, _fleet!).Any(zone => zone.Part == engine),
            "El motor de la nave real no ofrece la acción con que se comprueba el gesto.");
        Vector2 point = ScreenForTestPart(engine);

        ButtonAt(point, MouseButton.Left, true);
        C22RequireFlight(!engine.EngineOn, "La pulsación sin soltar activó el motor.");
        MotionAt(point + new Vector2(18, 0), new Vector2(18, 0));
        MotionAt(point, new Vector2(-18, 0));
        ButtonAt(point, MouseButton.Left, false);
        C22RequireFlight(!engine.EngineOn, "El arrastre activó al regresar al punto.");
        ButtonAt(point, MouseButton.Left, false);
        ButtonAt(point, MouseButton.Left, true, doubleClick: true);
        ButtonAt(point, MouseButton.Left, false);
        ButtonAt(point, MouseButton.Left, true);
        ButtonAt(point, MouseButton.Left, true);
        ButtonAt(point, MouseButton.Left, false);
        C22RequireFlight(!engine.EngineOn, "Una suelta huérfana o la segunda pulsación activó el motor.");

        ButtonAt(point, MouseButton.Left, true);
        ButtonAt(point, MouseButton.WheelUp, true);
        ButtonAt(point, MouseButton.Left, false);
        C22RequireFlight(!engine.EngineOn, "La rueda no canceló el gesto.");
        GD.Print("FLIGHTPARTCLICKTST DOWN DRAG WHEEL DOUBLE ORPHAN OK");

        C22TapFlightKey(Key.M);
        C22RequireFlight(_renderer.MapMode, "M no abrió el mapa real.");
        ButtonAt(point, MouseButton.Left, true);
        ButtonAt(point, MouseButton.Left, false);
        C22RequireFlight(!engine.EngineOn, "El mapa dejó pasar la activación.");
        C22TapFlightKey(Key.M);
        C22TapFlightKey(Key.Escape);
        C22RequireFlight(_paused && _pause.IsOpen, "Esc no abrió la pausa real.");
        ButtonAt(point, MouseButton.Left, true);
        ButtonAt(point, MouseButton.Left, false);
        C22RequireFlight(!engine.EngineOn, "La pausa dejó pasar la activación.");
        C22TapFlightKey(Key.Escape);
        C22RequireFlight(!_paused && !_renderer.MapMode, "No volvió la vista real de vuelo.");
        await C22Wait(tree, 2);
        point = ScreenForTestPart(engine);
        GD.Print("FLIGHTPARTCLICKTST MAP PAUSE OK");

        if (System.Environment.GetEnvironmentVariable("ORS_CI_FASE2_INTEGRATED") == "1")
        {
            // Interacción cruzada: el panel real de puntos debe bloquear el
            // motor aun cuando la pausa base ya se ocultó bajo ese panel.
            C22TapFlightKey(Key.Escape);
            await C22Wait(tree, 2);
            Button open = FindCheckpointControl<Button>(_pause, "OpenCheckpoints");
            Vector2 openPoint = open.GetGlobalRect().GetCenter();
            ButtonAt(openPoint, MouseButton.Left, true);
            ButtonAt(openPoint, MouseButton.Left, false);
            var modal = _checkpointPanel;
            C22RequireFlight(_paused && !_pause.IsOpen && modal is { IsOpen: true },
                "El botón real no abrió el panel modal de puntos.");
            await C22Wait(tree, 1);
            ButtonAt(point, MouseButton.Left, true);
            ButtonAt(point, MouseButton.Left, false);
            C22RequireFlight(!engine.EngineOn, "El panel de puntos dejó pasar el clic a la pieza.");
            if (modal!.IsOpen)
                PressCheckpointButton(modal, "CheckpointBack");
            C22RequireFlight(_paused && _pause.IsOpen, "El regreso del panel no restauró la pausa.");
            C22TapFlightKey(Key.Escape);
            await C22Wait(tree, 2);
            C22RequireFlight(!_paused, "La pausa no terminó tras cerrar el panel.");
            point = ScreenForTestPart(engine);
            GD.Print("FLIGHTPARTCLICKTST CHECKPOINT MODAL OK");
        }

        var blocker = new Control
        {
            Position = point - new Vector2(20, 20),
            Size = new Vector2(40, 40),
            MouseFilter = Control.MouseFilterEnum.Stop,
            FocusMode = Control.FocusModeEnum.None,
        };
        int consumedDown = 0, consumedUp = 0;
        blocker.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left } mouse)
            {
                if (mouse.Pressed) consumedDown++; else consumedUp++;
                blocker.AcceptEvent();
            }
        };
        AddChild(blocker);
        await C22Wait(tree, 1);
        ButtonAt(point, MouseButton.Left, true);
        blocker.Hide();
        ButtonAt(point, MouseButton.Left, false);
        C22RequireFlight(consumedDown == 1 && !engine.EngineOn, "Una pulsación consumida llegó al vuelo.");
        ButtonAt(point, MouseButton.Left, true);
        blocker.Show();
        // Godot does not necessarily give a release to a control that did not
        // own its press. Make it the real hovered GUI target first; either a
        // consumed or an unhandled-but-occluded release must leave flight alone.
        MotionAt(point, Vector2.Zero);
        C22RequireFlight(ReferenceEquals(GetViewport().GuiGetHoveredControl(), blocker),
            "El control de superposición no recibió el puntero.");
        ButtonAt(point, MouseButton.Left, false);
        blocker.Hide();
        MotionAt(point, Vector2.Zero);
        ButtonAt(point, MouseButton.Left, false);
        C22RequireFlight(!engine.EngineOn,
            $"Una suelta bajo la interfaz llegó al vuelo (eventos GUI de suelta: {consumedUp}).");
        blocker.QueueFree();
        GD.Print("FLIGHTPARTCLICKTST GUI DOWN UP OK");

        ButtonAt(point, MouseButton.Left, true);
        C22RequireFlight(!engine.EngineOn, "El motor cambió antes de soltar.");
        ButtonAt(point, MouseButton.Left, false);
        C22RequireFlight(engine.EngineOn && _hud.MessageText.Contains("Encender motor"),
            "El clic izquierdo completo y sin modificadores no llegó a la acción real del motor.");
        GD.Print("FLIGHTPARTCLICKTST COMPLETE OK engine=on modifiers=none");
    }

    private Vector2 ScreenForTestPart(PartInstance part)
    {
        bool haveO = _renderer.TryToWorld(Vector2.Zero, out Vec2d o);
        bool haveX = _renderer.TryToWorld(Vector2.Right, out Vec2d wx);
        bool haveY = _renderer.TryToWorld(Vector2.Down, out Vec2d wy);
        C22RequireFlight(haveO && haveX && haveY, "La vista de vuelo no dibujó los ejes.");
        Vec2d ux = wx - o, uy = wy - o;
        Vec2d delta = _sim.RigidBody.LocalPointToWorld(part.LocalCenter - _sim.RigidBody.LocalCenterOfMass) - o;
        var point = new Vector2((float)(Vec2d.Dot(delta, ux) / ux.SqrMagnitude), (float)(Vec2d.Dot(delta, uy) / uy.SqrMagnitude));
        C22RequireFlight(GetViewportRect().HasPoint(point) && ReferenceEquals(PickPartAtClick(point), part),
            $"El punto del motor no está en la vista: {point}");
        return point;
    }

    private void ButtonAt(Vector2 point, MouseButton button, bool pressed, bool doubleClick = false)
    {
        Vector2 position = GetViewport().GetFinalTransform() * point;
        Input.ParseInputEvent(new InputEventMouseButton
        {
            Position = position,
            GlobalPosition = position,
            ButtonIndex = button,
            Pressed = pressed,
            DoubleClick = doubleClick,
            ButtonMask = button == MouseButton.Left && pressed ? MouseButtonMask.Left : 0,
        });
        Input.FlushBufferedEvents();
    }

    private void MotionAt(Vector2 point, Vector2 distance)
    {
        Vector2 position = GetViewport().GetFinalTransform() * point;
        Input.ParseInputEvent(new InputEventMouseMotion
        {
            Position = position,
            GlobalPosition = position,
            Relative = distance,
            ButtonMask = MouseButtonMask.Left,
        });
        Input.FlushBufferedEvents();
    }
}
