using System;
using Godot;

namespace Ors.Game;

internal partial class PracticeStageControls : PanelContainer
{
    internal Func<PracticeStageOffer?> ReadOffer { get; set; } = null!;
    internal Action<PracticeStageOffer> Separate { get; set; } = null!;
    internal Button SeparateButton { get; private set; } = null!;
    internal Label Status { get; private set; } = null!;
    private PracticeStageOffer? _pressed;
    private PracticeStageOffer? _displayed;
    private Vector2 _down;
    private bool _gesture;
    private const float DragSquared = 36;
    private static string Text(string es, string en) => LunarPracticeGuide.Text(es, en);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseForcePassScrollEvents = false;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.10f, 0.15f),
            BorderColor = new Color(0.63f, 0.49f, 0.32f),
            BorderWidthLeft = 2,
            ContentMarginLeft = 9,
            ContentMarginRight = 9,
            ContentMarginTop = 6,
            ContentMarginBottom = 7,
        });
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 4);
        AddChild(col);
        SeparateButton = new Button
        {
            Name = "PracticeSeparateStage",
            FocusMode = FocusModeEnum.None,
            MouseFilter = MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
            CustomMinimumSize = new Vector2(0, 34),
        };
        SeparateButton.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
            {
                _gesture = true;
                _down = SeparateButton.GetGlobalTransformWithCanvas() * click.Position;
                var current = ReadOffer();
                _pressed = !click.DoubleClick && Plain(click) && current == _displayed ? current : null;
            }
        };
        SeparateButton.Pressed += () =>
        {
            var pressed = _pressed;
            _pressed = null;
            if (pressed is { } valid && ReadOffer() == valid)
                Separate(valid);
        };
        col.AddChild(SeparateButton);
        Status = new Label { MouseFilter = MouseFilterEnum.Ignore };
        Status.AddThemeColorOverride("font_color", new Color(1, 0.84f, 0.59f));
        Status.AddThemeFontSizeOverride("font_size", 14);
        col.AddChild(Status);
    }

    private static bool Plain(InputEventWithModifiers input)
        => !input.AltPressed && !input.ShiftPressed && !input.CtrlPressed && !input.MetaPressed;

    internal void Refresh()
    {
        var current = ReadOffer();
        if (current != _displayed)
            _pressed = null;
        _displayed = current;
        Visible = current is not null;
        if (current is not { } valid)
            return;

        int stage = valid.Current.Index + 1;
        int next = valid.Next.Index + 1;
        SeparateButton.Text = Text($"Separar etapa {stage}", $"Separate stage {stage}");
        Status.Text = Text($"Activa la etapa {next}.\nPuede encender motores.",
            $"Activates stage {next}.\nMay start its engines.");
    }

    internal bool ObservePointer(InputEvent input)
    {
        if (!_gesture)
            return false;
        if (input is InputEventMouseMotion move
            && (!Plain(move) || _down.DistanceSquaredTo(move.Position) > DragSquared
                || !SeparateButton.GetGlobalRect().HasPoint(move.Position)))
            _pressed = null;
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } released)
        {
            _gesture = false;
            bool outside = !IsVisibleInTree() || !SeparateButton.GetGlobalRect().HasPoint(released.Position);
            if (outside || !Plain(released) || _down.DistanceSquaredTo(released.Position) > DragSquared)
                _pressed = null;
            return outside;
        }
        return false;
    }

    internal void CancelGesture()
    {
        _pressed = null;
        _gesture = false;
    }
}
