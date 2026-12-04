using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

// Sólo traduce un gesto del jugador a la misma orden de cabina que A/D y W/S.
internal enum MapPilotCommand { Left, Right, More, Less }

internal sealed partial class MapFlightControls : PanelContainer
{
    internal readonly record struct Presentation(
        FlightSimulator Flight, bool Shown, string Block, double Throttle, double Angle,
        bool EngineOn, string EngineBlock);

    internal Func<Presentation> Read { get; set; } = null!;
    internal Action<FlightSimulator, bool> ChangeEngine { get; set; } = null!;
    internal Action<FlightSimulator> CancelTurn { get; set; } = null!;

    private readonly Dictionary<MapPilotCommand, Button> _buttons = new();
    private Button _fold = null!;
    private Button _motor = null!;
    private HBoxContainer _controls = null!;
    private Label _throttleText = null!;
    private Label _heading = null!;
    private Label _status = null!;
    private ProgressBar _throttle = null!;
    private (MapPilotCommand Action, FlightSimulator Flight)? _held;
    private (FlightSimulator Flight, bool WasOn)? _pressedMotor;
    private bool _gesture;
    private bool _focused;
    private bool _open;
    private Window? _window;

    internal Rect2? VisibleSpace => IsVisibleInTree() ? GetGlobalRect() : null;
    private static string Text(string es, string en) => Localization.Current == Language.English ? en : es;

    public override void _Ready()
    {
        Name = "MapFlightPilot";
        MouseFilter = MouseFilterEnum.Stop;
        MouseForcePassScrollEvents = false;
        ProcessMode = ProcessModeEnum.Always;
        AddThemeStyleboxOverride("panel", Surface());
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 2);
        AddChild(column);
        var header = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddChild(header);
        _fold = ButtonFor(header, "MapPilotFold");
        _fold.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _fold.Pressed += () =>
        {
            if (!_focused || !Read().Shown) return;
            _open = !_open;
            Cancel();
            Refresh();
        };
        _throttleText = TextLine(header, "MapPilotThrottle");
        _throttleText.VerticalAlignment = VerticalAlignment.Center;

        _controls = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _controls.AddThemeConstantOverride("separation", 6);
        column.AddChild(_controls);
        var turnArea = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        var powerArea = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        turnArea.AddThemeConstantOverride("separation", 1);
        powerArea.AddThemeConstantOverride("separation", 1);
        _controls.AddChild(turnArea);
        _controls.AddChild(powerArea);
        _heading = TextLine(turnArea, "MapPilotHeading");
        _heading.HorizontalAlignment = HorizontalAlignment.Center;
        var turnButtons = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        turnArea.AddChild(turnButtons);
        HoldButton(turnButtons, MapPilotCommand.Left, "MapPilotLeft", "↶");
        HoldButton(turnButtons, MapPilotCommand.Right, "MapPilotRight", "↷");
        _throttle = new ProgressBar
        {
            Name = "MapPilotPowerBar", ShowPercentage = false, MouseFilter = MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(0, 7), SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        powerArea.AddChild(_throttle);
        var powerButtons = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        powerArea.AddChild(powerButtons);
        HoldButton(powerButtons, MapPilotCommand.Less, "MapPilotLess", "−");
        HoldButton(powerButtons, MapPilotCommand.More, "MapPilotMore", "+");
        _motor = ButtonFor(powerButtons, "MapPilotMotor");
        _motor.CustomMinimumSize = new Vector2(102, 36);
        _motor.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mouse)
            {
                var state = Read();
                bool valid = Plain(mouse) && !mouse.DoubleClick;
                _pressedMotor = valid && Enabled(state) && state.EngineBlock.Length == 0 ? (state.Flight, state.EngineOn) : null;
                if (!valid) _motor.AcceptEvent();
            }
        };
        _motor.MouseExited += () => _pressedMotor = null;
        _motor.Pressed += () =>
        {
            var armed = _pressedMotor;
            _pressedMotor = null;
            var state = Read();
            if (armed is { } a && Enabled(state) && state.EngineBlock.Length == 0
                && ReferenceEquals(a.Flight, state.Flight) && a.WasOn == state.EngineOn)
                ChangeEngine(a.Flight, !a.WasOn);
        };
        _status = TextLine(column, "MapPilotStatus");
        _status.HorizontalAlignment = HorizontalAlignment.Center;
        _window = GetWindow();
        _focused = _window.HasFocus();
        _window.FocusEntered += GotFocus;
        _window.FocusExited += LostFocus;
        Refresh();
    }

    public override void _ExitTree()
    {
        if (_window is null) return;
        _window.FocusEntered -= GotFocus;
        _window.FocusExited -= LostFocus;
        Cancel();
    }

    public override void _Process(double delta) => Refresh();

    public override void _Input(InputEvent input)
    {
        if (_gesture && input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } up)
        {
            _gesture = false;
            Cancel();
            if (!(VisibleSpace?.HasPoint(up.Position) ?? false))
                GetViewport().SetInputAsHandled();
        }
    }

    internal void CancelInteraction() => Cancel();

    internal MapPilotCommand? CommandFor(FlightSimulator flight)
    {
        var state = Read();
        if (!Enabled(state))
        {
            Cancel();
            return null;
        }
        if (_held is not { } held)
            return null;
        if (ReferenceEquals(held.Flight, flight))
            return held.Action;
        Cancel();
        return null;
    }

    private bool Enabled(Presentation state) => _focused && _open && state.Shown && state.Block.Length == 0;

    private void Refresh()
    {
        var state = Read();
        if (!state.Shown)
        {
            _open = false;
            Cancel();
        }
        else if (!Enabled(state))
            Cancel();
        Visible = state.Shown;
        if (!Visible) return;

        _fold.Text = _open ? Text("Pilotar −", "Pilot −") : Text("Pilotar +", "Pilot +");
        _fold.TooltipText = Text("Mandos de vuelo por ratón. No cambia el reloj.", "Mouse flight controls. Does not change time.");
        int percent = (int)Math.Round(Math.Clamp(state.Throttle, 0, 1) * 100);
        _throttleText.Text = Text($"Acelerador {percent} %", $"Throttle {percent}%");
        _controls.Visible = _open;
        _status.Visible = _open && (!_focused || state.Block.Length > 0);
        _status.Text = !_focused ? Text("Sin foco · mandos bloqueados", "No focus · controls locked") : state.Block;
        _throttle.Value = percent;
        // El morro usa el eje local +Y del juego, no la flecha de velocidad.
        string angle = double.IsFinite(state.Angle)
            ? (((state.Angle * 180 / Math.PI + 90) % 360 + 360) % 360).ToString("0.#", CultureInfo.CurrentCulture)
            : "—";
        _heading.Text = Text($"Morro {angle}°", $"Nose {angle}°");
        _buttons[MapPilotCommand.Left].TooltipText = Text("Mantén para girar a la izquierda", "Hold to turn left");
        _buttons[MapPilotCommand.Right].TooltipText = Text("Mantén para girar a la derecha", "Hold to turn right");
        _buttons[MapPilotCommand.More].TooltipText = Text("Mantén para subir el acelerador del motor", "Hold to increase engine throttle");
        _buttons[MapPilotCommand.Less].TooltipText = Text("Mantén para bajar el acelerador del motor", "Hold to decrease engine throttle");
        foreach (var button in _buttons.Values)
            button.Disabled = !Enabled(state);
        _motor.Text = state.EngineOn ? Text("Apagar motor", "Switch engine off") : Text("Encender motor", "Switch engine on");
        _motor.Disabled = !Enabled(state) || state.EngineBlock.Length > 0;
        _motor.TooltipText = state.EngineBlock.Length > 0 ? state.EngineBlock
            : state.EngineOn ? Text("Motor encendido. Pulsa para apagar.", "Engine on. Select to switch it off.")
                : Text("Motor apagado. Pulsa para encender con acelerador a cero.", "Engine off. Select to switch it on at zero throttle.");
        Size = GetCombinedMinimumSize();
        Vector2 v = GetViewportRect().Size;
        Position = new Vector2(Math.Max(6, (v.X - Size.X) / 2), Math.Max(0, v.Y - Size.Y - 12));
    }

    private void GotFocus() { _focused = true; }
    private void LostFocus()
    {
        _focused = false;
        _gesture = false; // la liberación puede ocurrir en otra ventana
        Cancel();
    }
    private void Cancel()
    {
        var previous = _held;
        _held = null;
        _pressedMotor = null;
        if (previous is { Action: MapPilotCommand.Left or MapPilotCommand.Right } held)
            CancelTurn(held.Flight);
    }

    private static bool Plain(InputEventMouseButton input)
        => !input.AltPressed && !input.ShiftPressed && !input.CtrlPressed && !input.MetaPressed;

    private void HoldButton(Container parent, MapPilotCommand command, string name, string text)
    {
        var button = ButtonFor(parent, name);
        button.Text = text;
        button.CustomMinimumSize = new Vector2(44, 36);
        button.AddThemeFontSizeOverride("font_size", 18);
        button.GuiInput += input =>
        {
            if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mouse)
                return;
            button.AcceptEvent();
            var state = Read();
            if (!Enabled(state) || !Plain(mouse) || mouse.DoubleClick)
                return;
            _held = (command, state.Flight);
            _gesture = true;
        };
        button.MouseExited += () =>
        {
            if (_held?.Action == command)
                Cancel();
        };
        _buttons.Add(command, button);
    }

    private static Label TextLine(Container parent, string name)
    {
        var label = new Label { Name = name, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 13);
        parent.AddChild(label);
        return label;
    }

    private static Button ButtonFor(Container parent, string name)
    {
        var button = new Button
        {
            Name = name, CustomMinimumSize = new Vector2(0, 32),
            FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
        };
        parent.AddChild(button);
        return button;
    }

    private static StyleBoxFlat Surface()
    {
        var box = new StyleBoxFlat
        {
            BgColor = new Color(0.055f, 0.091f, 0.144f, 0.92f),
            BorderColor = new Color(0.30f, 0.48f, 0.64f, 0.75f),
            ContentMarginLeft = 8, ContentMarginRight = 8,
            ContentMarginTop = 2, ContentMarginBottom = 3,
        };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        return box;
    }
}
