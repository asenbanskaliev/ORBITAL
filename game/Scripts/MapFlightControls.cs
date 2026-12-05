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
    private VBoxContainer? _motorGroup;
    private Label? _motorReading;
    private TextureRect? _motorStatusIcon;
    private Texture2D? _motorIdleIcon, _motorLiveIcon, _motorIgniteIcon, _motorCutIcon;
    private GridContainer _strip = null!;
    private HBoxContainer _turnGroup = null!;
    private HBoxContainer _powerGroup = null!;
    private Label _throttleText = null!;
    private Label _heading = null!;
    private Label _status = null!;
    internal static readonly bool ConsoleSkin = OS.GetEnvironment("ORS_DIAG_MAP_PILOT_CLASSIC") != "1";
    internal static readonly bool LeverSkin = ConsoleSkin && OS.GetEnvironment("ORS_DIAG_MAP_PILOT_RAIL") != "1";
    internal static readonly bool AtlasSkin = LeverSkin && OS.GetEnvironment("ORS_DIAG_MAP_PILOT_ORBITAL_DIAL") != "1";
    internal static readonly bool DeckSkin = AtlasSkin && OS.GetEnvironment("ORS_DIAG_MAP_PILOT_ATLAS_BOXES") != "1";
    internal Action<FlightSimulator, double> ChangeThrottle { get; set; } = null!;
    private ProgressBar? _throttle;
    private MapPilotDialPlate? _dial;
    private MapPilotThrottleTrack? _track;
    private (FlightSimulator Owner, float Offset)? _drag;
    private bool? _motorThemeOn;
    private (MapPilotCommand Action, FlightSimulator Flight)? _held;
    private (FlightSimulator Flight, bool WasOn)? _pressedMotor;
    private bool _gesture;
    private bool _pointerHold;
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
        _strip = new GridContainer { Columns = 4, MouseFilter = MouseFilterEnum.Ignore };
        _strip.AddThemeConstantOverride("h_separation", AtlasSkin ? 14 : 8);
        _strip.AddThemeConstantOverride("v_separation", AtlasSkin ? 8 : 4);
        column.AddChild(_strip);
        _fold = ButtonFor(_strip, "MapPilotFold");
        if (DeckSkin) StyleDeckFold(_fold);
        _fold.Pressed += () =>
        {
            if (!_focused || !Read().Shown) return;
            _open = !_open;
            Cancel();
            Refresh();
        };

        _turnGroup = ConsoleSkin ? _dial = new MapPilotDialPlate() : new HBoxContainer();
        _turnGroup.MouseFilter = MouseFilterEnum.Ignore;
        _turnGroup.AddThemeConstantOverride("separation", AtlasSkin ? 3 : ConsoleSkin ? 0 : 4);
        _strip.AddChild(_turnGroup);
        if (ConsoleSkin && !AtlasSkin) HoldButton(_turnGroup, MapPilotCommand.Left, "MapPilotLeft", "↶");
        _heading = TextLine(_turnGroup, "MapPilotHeading");
        _heading.CustomMinimumSize = new Vector2(AtlasSkin ? 112 : 76, AtlasSkin ? 63 : ConsoleSkin ? 56 : 0);
        _heading.VerticalAlignment = ConsoleSkin ? VerticalAlignment.Bottom : VerticalAlignment.Center;
        _heading.HorizontalAlignment = ConsoleSkin ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        if (!ConsoleSkin || AtlasSkin) HoldButton(_turnGroup, MapPilotCommand.Left, "MapPilotLeft", "↶");
        HoldButton(_turnGroup, MapPilotCommand.Right, "MapPilotRight", "↷");
        if (_dial is not null)
        {
            _dial.Left = _buttons[MapPilotCommand.Left];
            _dial.Right = _buttons[MapPilotCommand.Right];
            foreach (var b in new[] { _dial.Left, _dial.Right })
            {
                b.CustomMinimumSize = new Vector2(AtlasSkin ? 46 : 45, 54);
                if (AtlasSkin) b.Text = ""; // flecha vectorial; conserva el nombre accesible
                foreach (string key in new[] { "normal", "hover", "pressed", "disabled" })
                    b.AddThemeStyleboxOverride(key, new StyleBoxEmpty());
                b.AddThemeFontSizeOverride("font_size", 22);
            }
        }

        _powerGroup = AtlasSkin ? new MapPilotModulePlate() : new HBoxContainer();
        _powerGroup.MouseFilter = MouseFilterEnum.Ignore;
        _powerGroup.AddThemeConstantOverride("separation", 4);
        _strip.AddChild(_powerGroup);
        HoldButton(_powerGroup, MapPilotCommand.Less, "MapPilotLess", LeverSkin && !AtlasSkin ? "‹" : "−");
        if (LeverSkin) StylePrecisionGrip(_buttons[MapPilotCommand.Less]);
        var readout = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        readout.AddThemeConstantOverride("separation", 2);
        _powerGroup.AddChild(readout);
        _throttleText = TextLine(readout, "MapPilotThrottle");
        _throttleText.CustomMinimumSize = new Vector2(112, 0);
        _throttleText.HorizontalAlignment = HorizontalAlignment.Center;
        if (ConsoleSkin)
        {
            _track = new MapPilotThrottleTrack
            {
                Name = "MapPilotThrottleTrack", CustomMinimumSize = new Vector2(LeverSkin ? 122 : 112, LeverSkin ? 39 : 25),
                MouseFilter = MouseFilterEnum.Stop, MouseForcePassScrollEvents = false,
            };
            _track.GuiInput += input =>
            {
                if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mouse) return;
                _track.AcceptEvent();
                _gesture = true;
                var state = Read();
                if (Enabled(state) && Plain(mouse) && !mouse.DoubleClick && _track.HitThumb(mouse.Position))
                {
                    Cancel();
                    _drag = (state.Flight, mouse.Position.X - _track.PointX(state.Throttle));
                }
            };
            readout.AddChild(_track);
        }
        else
        {
            _throttle = new ProgressBar
            {
                Name = "MapPilotPowerBar", ShowPercentage = false, MouseFilter = MouseFilterEnum.Ignore,
                CustomMinimumSize = new Vector2(0, 3), SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            _throttle.AddThemeStyleboxOverride("background", Gauge(new Color(.15f, .22f, .31f)));
            _throttle.AddThemeStyleboxOverride("fill", Gauge(new Color(.52f, .76f, .95f)));
            readout.AddChild(_throttle);
        }
        HoldButton(_powerGroup, MapPilotCommand.More, "MapPilotMore", LeverSkin && !AtlasSkin ? "›" : "+");
        if (LeverSkin) StylePrecisionGrip(_buttons[MapPilotCommand.More]);

        if (LeverSkin)
        {
            _motorGroup = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
            _motorGroup.AddThemeConstantOverride("separation", 3);
            _strip.AddChild(_motorGroup);
            var reading = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
            reading.AddThemeConstantOverride("separation", 4);
            _motorGroup.AddChild(reading);
            _motorStatusIcon = new TextureRect { Name = "MapPilotMotorStatusIcon", MouseFilter = MouseFilterEnum.Ignore };
            reading.AddChild(_motorStatusIcon);
            _motorReading = TextLine(reading, "MapPilotMotorReading");
            _motorReading.AddThemeFontSizeOverride("font_size", 12);
            _motorIdleIcon = GD.Load<Texture2D>("res://Assets/UI/map-engine-idle.svg");
            _motorLiveIcon = GD.Load<Texture2D>("res://Assets/UI/map-engine-live.svg");
            _motorIgniteIcon = GD.Load<Texture2D>("res://Assets/UI/map-engine-ignite.svg");
            _motorCutIcon = GD.Load<Texture2D>("res://Assets/UI/map-engine-cut.svg");
        }
        _motor = ButtonFor((Container?)_motorGroup ?? _strip, "MapPilotMotor");
        _motor.CustomMinimumSize = new Vector2(LeverSkin ? 144 : ConsoleSkin ? 122 : 108, ConsoleSkin && !LeverSkin ? 42 : 36);
        if (LeverSkin) _motor.AddThemeConstantOverride("h_separation", 6);
        _motor.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mouse)
            {
                var state = Read();
                bool valid = Plain(mouse) && !mouse.DoubleClick;
                _pressedMotor = valid && Enabled(state) && state.EngineBlock.Length == 0 ? (state.Flight, state.EngineOn) : null;
                if (!valid) _motor.AcceptEvent();
            }
            else if (ConsoleSkin && input is InputEventKey { Keycode: Key.Enter, Echo: false } key)
            {
                _motor.AcceptEvent();
                if (!key.Pressed) { CommitMotor(); return; }
                var state = Read();
                _pressedMotor = Enabled(state) && state.EngineBlock.Length == 0 ? (state.Flight, state.EngineOn) : null;
            }
        };
        _motor.MouseExited += () => _pressedMotor = null;
        _motor.FocusExited += () => _pressedMotor = null;
        _motor.Pressed += CommitMotor;
        void CommitMotor()
        {
            var armed = _pressedMotor;
            _pressedMotor = null;
            var state = Read();
            if (armed is { } a && Enabled(state) && state.EngineBlock.Length == 0
                && ReferenceEquals(a.Flight, state.Flight) && a.WasOn == state.EngineOn)
                ChangeEngine(a.Flight, !a.WasOn);
        }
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
        if (AtlasSkin && _pointerHold && _held is { } held && input is InputEventMouseMotion pointerMotion
            && !_buttons[held.Action].GetGlobalRect().HasPoint(pointerMotion.Position))
        {
            Cancel();
            GetViewport().SetInputAsHandled();
        }
        if (_drag is { } drag && _track is { } track && input is InputEventMouseMotion motion)
        {
            var state = Read();
            var point = track.GetGlobalTransformWithCanvas().AffineInverse() * motion.Position;
            if (!ReferenceEquals(drag.Owner, state.Flight) || !Enabled(state)
                || point.Y < -14 || point.Y > track.Size.Y + 14
                || (AtlasSkin && (point.X < -8 || point.X > track.Size.X + 8)))
                Cancel();
            else
                ChangeThrottle(drag.Owner, track.LevelAt(point.X - drag.Offset));
            GetViewport().SetInputAsHandled();
        }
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
        if (!Visible)
        {
            foreach (var button in _buttons.Values) button.Disabled = true;
            _motor.Disabled = true;
            return;
        }

        _fold.Text = _open ? Text("⌄ Pilotar", "⌄ Pilot") : Text("⌃ Pilotar", "⌃ Pilot");
        _fold.TooltipText = Text("Mandos de vuelo por ratón. No cambia el reloj.", "Mouse flight controls. Does not change time.");
        int percent = (int)Math.Round(Math.Clamp(state.Throttle, 0, 1) * 100);
        _throttleText.Text = Text($"Acelerador {percent} %", $"Throttle {percent}%");
        _turnGroup.Visible = _powerGroup.Visible = _motor.Visible = _open;
        if (_motorGroup is not null) _motorGroup.Visible = _open;
        _status.Visible = _open && (!_focused || state.Block.Length > 0);
        _status.Text = !_focused ? Text("Sin foco · mandos bloqueados", "No focus · controls locked") : state.Block;
        if (_throttle is not null) _throttle.Value = percent;
        if (_track is not null)
        {
            _track.Present(state.Throttle, Enabled(state), _drag.HasValue);
            _track.TooltipText = Text("Arrastra la empuñadura; el motor se enciende por separado.", "Drag the handle; ignition is separate.");
            _track.AccessibilityName = _throttleText.Text;
        }
        double nose = state.Angle + Math.PI / 2;
        var velocity = state.Flight.RigidBody.Velocity;
        double? motionRelative = AtlasSkin && double.IsFinite(velocity.SqrMagnitude)
            && velocity.SqrMagnitude > .000001 && double.IsFinite(nose)
            ? velocity.AngleRadians - nose : null;
        _dial?.Present(nose, Enabled(state), _held?.Action == MapPilotCommand.Left,
            _held?.Action == MapPilotCommand.Right, motionRelative, Text("Movimiento", "Motion"));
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
        {
            button.Disabled = !Enabled(state);
            if (ConsoleSkin) button.AccessibilityName = button.TooltipText;
        }
        _motor.Text = state.EngineOn ? Text("Apagar motor", "Switch engine off") : Text("Encender motor", "Switch engine on");
        _motor.Disabled = !Enabled(state) || state.EngineBlock.Length > 0;
        if (ConsoleSkin && _motorThemeOn != state.EngineOn)
        {
            _motorThemeOn = state.EngineOn;
            ApplyConsoleMotorTheme(_motor, state.EngineOn);
            if (_motorStatusIcon is not null)
            {
                _motorStatusIcon.Texture = state.EngineOn ? _motorLiveIcon : _motorIdleIcon;
                _motor.Icon = state.EngineOn ? _motorCutIcon : _motorIgniteIcon;
            }
        }
        if (_motorReading is not null)
        {
            _motorReading.Text = state.EngineOn ? Text("Motor encendido", "Engine on") : Text("Motor apagado", "Engine off");
            _motorReading.Modulate = state.EngineOn ? new Color(.70f, .95f, .85f) : new Color(.77f, .86f, .92f);
        }
        if (ConsoleSkin)
        {
            _motor.AccessibilityName = _motorReading is null ? _motor.Text : _motorReading.Text + ". " + _motor.Text;
            _fold.AccessibilityName = _fold.Text;
        }
        _motor.TooltipText = state.EngineBlock.Length > 0 ? state.EngineBlock
            : state.EngineOn ? Text("Motor encendido. Pulsa para apagar.", "Engine on. Select to switch it off.")
                : Text("Motor apagado. Pulsa para encender con acelerador a cero.", "Engine off. Select to switch it on at zero throttle.");
        Vector2 v = GetViewportRect().Size;
        float singleRow = _fold.GetCombinedMinimumSize().X + _turnGroup.GetCombinedMinimumSize().X
            + _powerGroup.GetCombinedMinimumSize().X + ((Control?)_motorGroup ?? _motor).GetCombinedMinimumSize().X + 52;
        _strip.Columns = v.X >= singleRow ? 4 : v.X >= 404 ? 2 : 1;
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
        _pointerHold = false;
        _drag = null;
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
            if (ConsoleSkin && input is InputEventKey { Keycode: Key.Enter, Echo: false } key)
            {
                button.AcceptEvent();
                var current = Read();
                if (key.Pressed && Enabled(current))
                {
                    _held = (command, current.Flight);
                    _pointerHold = false;
                }
                else if (_held?.Action == command) Cancel();
                return;
            }
            if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mouse)
                return;
            button.AcceptEvent();
            var state = Read();
            if (!Enabled(state) || !Plain(mouse) || mouse.DoubleClick)
                return;
            _held = (command, state.Flight);
            _pointerHold = true;
            _gesture = true;
        };
        button.MouseExited += () =>
        {
            if (_held?.Action == command)
                Cancel();
        };
        button.FocusExited += () => { if (_held?.Action == command) Cancel(); };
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
            Name = name, CustomMinimumSize = new Vector2(0, 36),
            FocusMode = ConsoleSkin ? FocusModeEnum.All : FocusModeEnum.None, MouseFilter = MouseFilterEnum.Stop,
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
        if (ConsoleSkin)
        {
            var focus = Plate(Colors.Transparent, new Color(.86f, .94f, 1f), 3, 0);
            focus.SetBorderWidthAll(2);
            button.AddThemeStyleboxOverride("focus", focus);
        }
        parent.AddChild(button);
        return button;
    }

    // Misma escala y paleta local que las acciones del mapa; no sustituye el tema del juego.
    private static StyleBoxFlat Surface()
    {
        if (!ConsoleSkin)
            return Plate(new Color(.058f, .095f, .155f, .88f), new Color(.29f, .49f, .69f, .71f), 5, 3);
        var shell = DeckSkin
            ? Plate(new Color(.034f, .065f, .095f, .98f), new Color(.30f, .44f, .52f, .93f), 9, 3)
            : Plate(new Color(.025f, .063f, .11f, .97f), new Color(.32f, .59f, .68f, .87f), 9, 3);
        if (DeckSkin) shell.SetCornerRadiusAll(11);
        shell.BorderWidthTop = 2;
        shell.ShadowColor = new Color(0, .018f, .04f, .68f);
        shell.ShadowSize = 3;
        return shell;
    }

    private static void StyleDeckFold(Button b)
    {
        b.AddThemeStyleboxOverride("normal", DeckInset(new Color(.044f, .083f, .116f), 7, 0));
        b.AddThemeStyleboxOverride("hover", DeckInset(new Color(.078f, .153f, .189f), 7, 0));
        b.AddThemeStyleboxOverride("pressed", DeckInset(new Color(.094f, .224f, .261f), 7, 0));
    }

    private static void StylePrecisionGrip(Button b)
    {
        b.AddThemeFontSizeOverride("font_size", 23);
        if (DeckSkin)
        {
            b.AddThemeStyleboxOverride("normal", DeckInset(new Color(.067f, .125f, .163f), 5, 0));
            b.AddThemeStyleboxOverride("hover", DeckInset(new Color(.13f, .25f, .30f), 5, 0));
            b.AddThemeStyleboxOverride("pressed", DeckInset(new Color(.14f, .33f, .37f), 5, 0));
            b.AddThemeStyleboxOverride("disabled", DeckInset(new Color(.044f, .075f, .10f), 5, 0));
            return;
        }
        b.AddThemeStyleboxOverride("normal", Plate(new Color(.047f, .100f, .14f), new Color(.18f, .31f, .40f), 5, 0));
        b.AddThemeStyleboxOverride("hover", Plate(new Color(.091f, .197f, .26f), new Color(.39f, .67f, .74f), 5, 0));
        b.AddThemeStyleboxOverride("pressed", Plate(new Color(.16f, .34f, .41f), new Color(.55f, .82f, .84f), 5, 0));
    }

    private static void ApplyConsoleMotorTheme(Button b, bool running)
    {
        Color edge = running ? new Color(.9f, .46f, .40f) : LeverSkin ? new Color(.38f, .65f, .74f) : new Color(.75f, .61f, .31f);
        Color fill = running ? new Color(.28f, .10f, .12f) : LeverSkin ? new Color(.07f, .18f, .24f) : new Color(.22f, .16f, .07f);
        if (DeckSkin)
        {
            foreach (var (key, amount) in new[] { ("normal", 0f), ("hover", .087f), ("pressed", .14f) })
            {
                var actuator = DeckInset(fill.Lightened(amount), 9, 3);
                actuator.BorderWidthBottom = 2;
                actuator.BorderColor = edge.Darkened(.22f);
                actuator.SetCornerRadiusAll(9);
                b.AddThemeStyleboxOverride(key, actuator);
            }
            b.AddThemeStyleboxOverride("disabled", DeckInset(new Color(.046f, .074f, .105f), 9, 3));
            return;
        }
        b.AddThemeStyleboxOverride("normal", Plate(fill, edge, 9, 3));
        b.AddThemeStyleboxOverride("hover", Plate(fill.Lightened(.11f), edge.Lightened(.07f), 9, 3));
        b.AddThemeStyleboxOverride("pressed", Plate(fill.Lightened(.18f), edge, 9, 3));
    }

    private static StyleBoxFlat DeckInset(Color fill, int horizontal, int vertical)
    {
        var style = Plate(fill, Colors.Transparent, horizontal, vertical);
        style.SetBorderWidthAll(0);
        return style;
    }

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
