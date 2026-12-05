using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

// Mandos del vuelo local. Repite el contrato de gesto de la consola del mapa, sin depender de su estado.
internal enum FlightPilotCommand { Left, Right, More, Less }

internal sealed partial class FlightPilotControls : PanelContainer
{
    internal readonly record struct Presentation(
        FlightSimulator Flight, bool Shown, string Block, double Throttle, double Angle,
        bool EngineOn, string EngineBlock, int Stage, bool Launching, double Course);

    internal Func<Presentation> Read { get; set; } = null!;
    internal Action<FlightSimulator, bool> ChangeEngine { get; set; } = null!;
    internal Action<FlightSimulator> CancelTurn { get; set; } = null!;

    private readonly Dictionary<FlightPilotCommand, Button> _buttons = new();
    private Button _motor = null!;
    private GridContainer _strip = null!;
    private HBoxContainer _turnGroup = null!;
    private HBoxContainer _powerGroup = null!;
    private Label _throttleText = null!;
    private Label _heading = null!;
    private Label _status = null!;
    private ProgressBar _throttle = null!;
    private (FlightPilotCommand Action, FlightSimulator Flight)? _held;
    private (FlightSimulator Flight, bool WasOn, int Stage, bool Launching, double Throttle)? _pressedMotor;
    private bool _gesture;
    private bool _focused;
    private Window? _window;

    internal Rect2? VisibleSpace => IsVisibleInTree() ? GetGlobalRect() : null;
    private static string Text(string es, string en) => Localization.Current == Language.English ? en : es;

    public override void _Ready()
    {
        Name = "FlightPilot";
        MouseFilter = MouseFilterEnum.Stop;
        MouseForcePassScrollEvents = false;
        ProcessMode = ProcessModeEnum.Always;
        AddThemeStyleboxOverride("panel", Surface());
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 2);
        AddChild(column);
        _strip = new GridContainer { Columns = 3, MouseFilter = MouseFilterEnum.Ignore };
        _strip.AddThemeConstantOverride("h_separation", 8);
        _strip.AddThemeConstantOverride("v_separation", 4);
        column.AddChild(_strip);
        _turnGroup = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _turnGroup.AddThemeConstantOverride("separation", 4);
        _strip.AddChild(_turnGroup);
        _heading = TextLine(_turnGroup, "FlightPilotHeading");
        _heading.CustomMinimumSize = new Vector2(76, 0);
        _heading.VerticalAlignment = VerticalAlignment.Center;
        HoldButton(_turnGroup, FlightPilotCommand.Left, "FlightPilotLeft", "↶");
        HoldButton(_turnGroup, FlightPilotCommand.Right, "FlightPilotRight", "↷");

        _powerGroup = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _powerGroup.AddThemeConstantOverride("separation", 4);
        _strip.AddChild(_powerGroup);
        HoldButton(_powerGroup, FlightPilotCommand.Less, "FlightPilotLess", "−");
        var readout = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        readout.AddThemeConstantOverride("separation", 2);
        _powerGroup.AddChild(readout);
        _throttleText = TextLine(readout, "FlightPilotThrottle");
        _throttleText.CustomMinimumSize = new Vector2(112, 0);
        _throttleText.HorizontalAlignment = HorizontalAlignment.Center;
        _throttle = new ProgressBar
        {
            Name = "FlightPilotPowerBar", ShowPercentage = false, MouseFilter = MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(0, 3), SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        _throttle.AddThemeStyleboxOverride("background", Gauge(new Color(.15f, .22f, .31f)));
        _throttle.AddThemeStyleboxOverride("fill", Gauge(new Color(.52f, .76f, .95f)));
        readout.AddChild(_throttle);
        HoldButton(_powerGroup, FlightPilotCommand.More, "FlightPilotMore", "+");

        _motor = ButtonFor(_strip, "FlightPilotMotor");
        _motor.CustomMinimumSize = new Vector2(108, 36);
        _motor.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mouse)
            {
                var state = Read();
                bool valid = Plain(mouse) && !mouse.DoubleClick;
                _pressedMotor = valid && Enabled(state) && state.EngineBlock.Length == 0
                    ? (state.Flight, state.EngineOn, state.Stage, state.Launching, state.Throttle) : null;
                if (!valid) _motor.AcceptEvent();
            }
            else if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } release
                && (!Plain(release) || release.DoubleClick))
            {
                _pressedMotor = null;
            }
        };
        _motor.MouseExited += () => _pressedMotor = null;
        _motor.Pressed += () =>
        {
            var armed = _pressedMotor;
            _pressedMotor = null;
            var state = Read();
            if (armed is { } a && Enabled(state) && state.EngineBlock.Length == 0
                && ReferenceEquals(a.Flight, state.Flight) && a.WasOn == state.EngineOn
                && a.Stage == state.Stage && a.Launching == state.Launching
                && Math.Abs(a.Throttle - state.Throttle) < .0001)
                ChangeEngine(a.Flight, !a.WasOn);
        };
        _status = TextLine(column, "FlightPilotStatus");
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

    internal FlightPilotCommand? CommandFor(FlightSimulator flight)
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

    private bool Enabled(Presentation state) => _focused && state.Shown && state.Block.Length == 0;

    private void Refresh()
    {
        var state = Read();
        if (!Enabled(state))
            Cancel();
        Visible = state.Shown;
        if (!Visible)
        {
            foreach (var button in _buttons.Values) button.Disabled = true;
            _motor.Disabled = true;
            return;
        }


        int percent = (int)Math.Round(Math.Clamp(state.Throttle, 0, 1) * 100);
        _throttleText.Text = Text($"Acelerador {percent} %", $"Throttle {percent}%");
        _status.Visible = !_focused || state.Block.Length > 0;
        _status.Text = !_focused ? Text("Sin foco · mandos bloqueados", "No focus · controls locked") : state.Block;
        _throttle.Value = percent;
        // El morro usa el eje local +Y del juego, no la flecha de velocidad.
        string angle = double.IsFinite(state.Angle)
            ? (((state.Angle * 180 / Math.PI + 90) % 360 + 360) % 360).ToString("0.#", CultureInfo.CurrentCulture)
            : "—";
        _heading.Text = Text($"Morro {angle}°", $"Nose {angle}°");
        string course = double.IsFinite(state.Course)
            ? (((state.Course * 180 / Math.PI) % 360 + 360) % 360).ToString("0.#", CultureInfo.CurrentCulture)
            : "—";
        _heading.MouseFilter = MouseFilterEnum.Pass;
        _heading.TooltipText = Text($"Hacia dónde apunta: {angle}°. Hacia dónde va: {course}°.",
            $"Where it points: {angle}°. Where it moves: {course}°.");
        _buttons[FlightPilotCommand.Left].TooltipText = Text("Mantén para girar a la izquierda", "Hold to turn left");
        _buttons[FlightPilotCommand.Right].TooltipText = Text("Mantén para girar a la derecha", "Hold to turn right");
        _buttons[FlightPilotCommand.More].TooltipText = Text("Mantén para subir el acelerador del motor", "Hold to increase engine throttle");
        _buttons[FlightPilotCommand.Less].TooltipText = Text("Mantén para bajar el acelerador del motor", "Hold to decrease engine throttle");
        foreach (var button in _buttons.Values)
            button.Disabled = !Enabled(state);
        _motor.Text = state.Launching
            ? (percent == 0 ? Text("Despegar", "Launch") : Text($"Despegar {percent} %", $"Launch {percent}%"))
            : state.EngineOn ? Text("Apagar motor", "Switch engine off") : Text("Encender motor", "Switch engine on");
        _motor.Disabled = !Enabled(state) || state.EngineBlock.Length > 0;
        _motor.TooltipText = state.EngineBlock.Length > 0 ? state.EngineBlock
            : state.Launching ? Text("Confirmar el despegue con la potencia indicada. Los sólidos no se pueden apagar.",
                "Confirm launch at the indicated throttle. Solid motors cannot be stopped.")
            : state.EngineOn ? Text("Motor encendido. Pulsa para apagar.", "Engine on. Select to switch it off.")
                : Text("Motor apagado. Pulsa para encender con acelerador a cero.", "Engine off. Select to switch it on at zero throttle.");
        Vector2 v = GetViewportRect().Size;
        float singleRow = _turnGroup.GetCombinedMinimumSize().X + _powerGroup.GetCombinedMinimumSize().X
            + _motor.GetCombinedMinimumSize().X + 42;
        _strip.Columns = v.X >= singleRow ? 3 : v.X >= 404 ? 2 : 1;
        Size = GetCombinedMinimumSize();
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
        if (previous is { Action: FlightPilotCommand.Left or FlightPilotCommand.Right } held)
            CancelTurn(held.Flight);
    }

    private static bool Plain(InputEventMouseButton input)
        => !input.AltPressed && !input.ShiftPressed && !input.CtrlPressed && !input.MetaPressed;

    private void HoldButton(Container parent, FlightPilotCommand command, string name, string text)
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
        label.AddThemeColorOverride("font_color", new Color(.73f, .8f, .89f));
        parent.AddChild(label);
        return label;
    }

    private static Button ButtonFor(Container parent, string name)
    {
        var button = new Button
        {
            Name = name, CustomMinimumSize = new Vector2(0, 36), ActionMode = BaseButton.ActionModeEnum.Release,
            FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
        };
        button.AddThemeFontSizeOverride("font_size", 14);
        foreach (var (key, color) in new[]
        {
            ("normal", new Color(.077f, .13f, .22f)),
            ("hover", new Color(.12f, .23f, .36f)),
            ("pressed", new Color(.15f, .29f, .42f)),
            ("disabled", new Color(.058f, .095f, .155f)),
        })
            button.AddThemeStyleboxOverride(key, Plate(color, new Color(.29f, .49f, .69f, key == "disabled" ? .40f : .68f), 7, 0));
        parent.AddChild(button);
        return button;
    }

    // Misma escala y paleta que el resto de la cabina; no cambia el reloj.
    private static StyleBoxFlat Surface()
        => Plate(new Color(.058f, .095f, .155f, .88f), new Color(.29f, .49f, .69f, .71f), 5, 3);

    private static StyleBoxFlat Gauge(Color color)
    {
        var box = new StyleBoxFlat { BgColor = color };
        box.SetCornerRadiusAll(2);
        return box;
    }

    private static StyleBoxFlat Plate(Color fill, Color border, int horizontal, int vertical)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        box.ContentMarginLeft = box.ContentMarginRight = horizontal;
        box.ContentMarginTop = box.ContentMarginBottom = vertical;
        return box;
    }
}
