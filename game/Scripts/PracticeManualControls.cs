using System;
using System.Collections.Generic;
using Godot;

namespace Ors.Game;

internal enum PracticeManualCommand { Left, Right, More, Less }

internal partial class PracticeManualControls : PanelContainer
{
    internal Func<bool> Allowed { get; set; } = null!;
    internal Func<double> ReadThrust { get; set; } = null!;
    internal Func<(double Command, double Motion)> ReadTurn { get; set; } = null!;
    internal string TurnReadout => _turnText;
    internal bool ShowLunarFineTurn { get; set; }
    internal Func<object?> ReadOwner { get; set; } = () => null;
    internal Button FineTurnButton { get; private set; } = null!;
    private object? _gestureOwner;
    private object? _fineOwner;
    // Scale only the existing held pointer action. Never generate an input.
    internal double PointerTurnStrength => ShowLunarFineTurn && _fineOwner is not null
        && ReferenceEquals(ReadOwner(), _fineOwner) ? 0.25 : 1;
    internal string ActiveMotionReadout { get; private set; } = string.Empty;
    private string _turnText = string.Empty;
    internal string ThrustReadout => _note.Text;
    private readonly Dictionary<PracticeManualCommand, Button> _buttons = new();
    private PracticeManualCommand? _held;
    private Control? _gestureButton;
    internal bool HeldOnAtlas { get; private set; }
    internal void UseAtlasPresentation(bool active)
    {
        ButtonFor(PracticeManualCommand.Left).Visible = !active;
        ButtonFor(PracticeManualCommand.Right).Visible = !active;
    }
    private Label _header = null!;
    private Label _note = null!;
    private static string Text(string es, string en) => LunarPracticeGuide.Text(es, en);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseForcePassScrollEvents = false;
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.10f, 0.15f),
            BorderColor = new Color(0.31f, 0.52f, 0.67f),
            BorderWidthLeft = 2,
            ContentMarginLeft = 9,
            ContentMarginRight = 9,
            ContentMarginTop = 7,
            ContentMarginBottom = 8,
        };
        AddThemeStyleboxOverride("panel", style);
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 4);
        AddChild(col);
        _header = Readout(col);
        var grid = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore };
        col.AddChild(grid);
        AddButton(grid, PracticeManualCommand.Left);
        AddButton(grid, PracticeManualCommand.Right);
        AddButton(grid, PracticeManualCommand.More);
        AddButton(grid, PracticeManualCommand.Less);
        FineTurnButton = new Button
        {
            Name = "PracticeFineTurn", Visible = false, FocusMode = FocusModeEnum.None,
            MouseFilter = MouseFilterEnum.Stop, MouseForcePassScrollEvents = false,
            CustomMinimumSize = new Vector2(0, 30),
        };
        FineTurnButton.Pressed += () =>
        {
            if (!ShowLunarFineTurn || !Allowed() || _held is not null || ReadOwner() is not { } owner)
                return;
            _fineOwner = ReferenceEquals(_fineOwner, owner) ? null : owner;
            UpdateText();
        };
        col.AddChild(FineTurnButton);
        _note = Readout(col);
        UpdateText();
    }

    private static Label Readout(Container parent)
    {
        var label = new Label
        {
            MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.Off,
        };
        label.AddThemeColorOverride("font_color", new Color(0.72f, 0.87f, 1));
        label.AddThemeFontSizeOverride("font_size", 14);
        parent.AddChild(label);
        return label;
    }

    private void AddButton(Container parent, PracticeManualCommand command)
    {
        var button = new Button
        {
            Name = "Practice" + command,
            FocusMode = FocusModeEnum.None,
            MouseFilter = MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
            CustomMinimumSize = new Vector2(0, 34),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        button.GuiInput += input =>
        {
            TryHoldPointer(input, command, button, atlas: false);
        };
        button.MouseExited += () =>
        {
            if (_held == command)
                Cancel();
        };
        _buttons.Add(command, button);
        parent.AddChild(button);
    }

    internal void TryHoldPointer(InputEvent input, PracticeManualCommand command, Control target, bool atlas)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, DoubleClick: false } click
            || click.AltPressed || click.CtrlPressed || click.ShiftPressed || click.MetaPressed
            || _gestureButton is not null || !target.IsVisibleInTree() || !Allowed() || ReadOwner() is not { } owner)
            return;
        _held = command;
        _gestureOwner = owner;
        _gestureButton = target;
        HeldOnAtlas = atlas;
    }

    private void UpdateText()
    {
        _header.Text = Text("MANDO MANUAL · MANTÉN PULSADO", "MANUAL CONTROLS · HOLD");
        ButtonFor(PracticeManualCommand.Left).Text = Text("← Gira", "← Turn");
        ButtonFor(PracticeManualCommand.Right).Text = Text("Gira →", "Turn →");
        ButtonFor(PracticeManualCommand.More).Text = Text("＋ Empuje", "＋ Thrust");
        ButtonFor(PracticeManualCommand.Less).Text = Text("− Empuje", "− Thrust");
        FineTurnButton.Visible = ShowLunarFineTurn;
        FineTurnButton.Text = PointerTurnStrength < 1 ? Text("Giro fino: sí", "Fine turn: on")
            : Text("Giro fino: no", "Fine turn: off");
        double thrust = ReadThrust();
        int percent = thrust <= 0 ? 0 : thrust >= 1 ? 100
            : Math.Clamp((int)Math.Round(thrust * 100), 1, 99);
        (double command, double motion) = ReadTurn();
        // El mando puede volver a cero mientras la nave conserva su giro.
        // La tolerancia sólo afecta al rótulo, jamás al simulador.
        ActiveMotionReadout = string.Empty;
        if (Math.Abs(command) > 0.001)
        {
            _turnText = Text("Mando de giro activo.", "Turn input held.");
            if (!double.IsFinite(motion))
                ActiveMotionReadout = Text("sin lectura", "no reading");
            else if (Math.Abs(motion) <= 0.08)
                ActiveMotionReadout = ShowLunarFineTurn ? FineMotion(motion, held: true)
                    : Text("giro casi quieto", "turn nearly stopped");
            else
                ActiveMotionReadout = motion > 0 ? Text("sigue ↻", "still ↻") : Text("sigue ↺", "still ↺");
        }
        else if (!double.IsFinite(motion))
            _turnText = Text("Mando suelto · giro sin lectura.", "Input released · turn unavailable.");
        else if (Math.Abs(motion) <= 0.08)
            _turnText = ShowLunarFineTurn ? FineMotion(motion, held: false)
                : Text("Mando suelto · nave estable.", "Input released · steady.");
        else
            _turnText = motion > 0
                ? Text("Suelto · giro residual. Frena →", "Released · still turning. Brake →")
                : Text("Suelto · giro residual. Frena ←", "Released · still turning. Brake ←");
        _note.Text = _turnText
            + (ActiveMotionReadout.Length == 0 ? string.Empty : " " + ActiveMotionReadout)
            + "\n" + Text($"Empuje: {percent}% (se mantiene).", $"Thrust: {percent}% (stays set).");
    }

    // Use the existing low-motion category but do not call a nonzero sample stopped.
    // This is a label, not a new physics threshold or an action.
    private static string FineMotion(double motion, bool held)
    {
        if (held)
            return motion == 0 ? Text("giro detenido", "turn stopped")
                : motion > 0 ? Text("giro lento ↻", "slow turn ↻") : Text("giro lento ↺", "slow turn ↺");
        return motion == 0 ? Text("Mando suelto · giro detenido.", "Input released · turn stopped.")
            : motion > 0 ? Text("Mando suelto · giro lento ↻.", "Input released · slow turn ↻.")
            : Text("Mando suelto · giro lento ↺.", "Input released · slow turn ↺.");
    }

    internal Button ButtonFor(PracticeManualCommand command) => _buttons[command];

    internal void UpdateAvailability(bool available)
    {
        if (!available)
            Cancel();
        if (!available || !ShowLunarFineTurn || !ReferenceEquals(ReadOwner(), _fineOwner))
            _fineOwner = null;
        Visible = available;
        if (available)
            UpdateText();
    }

    internal PracticeManualCommand? ReadHeld()
    {
        if (_held is not null && (!IsVisibleInTree() || !Allowed() || !ReferenceEquals(ReadOwner(), _gestureOwner)))
            Cancel();
        return _held;
    }

    internal void Cancel()
    {
        _held = null;
        _gestureOwner = null;
        HeldOnAtlas = false;
    }

    internal bool ObservePointer(InputEvent input)
    {
        if (_gestureButton is not Control button)
            return false;
        if (input is InputEventMouseMotion move && !button.GetGlobalRect().HasPoint(move.Position))
            Cancel();
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } released)
        {
            _gestureButton = null;
            Cancel();
            // Una pulsación que empezó aquí no se entrega al mapa ni a una
            // pieza si el jugador suelta tras salir, pausar o cambiar de vista.
            return !button.IsVisibleInTree() || !button.GetGlobalRect().HasPoint(released.Position);
        }
        return false;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut)
        {
            _gestureButton = null;
            _fineOwner = null;
            Cancel();
        }
    }
}
