using System;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>Controles de presentación del reloj ya utilizado por la partida.</summary>
internal partial class FlightTimeControls : PanelContainer
{
    internal Func<(bool Visible, TimeWarpController Selected, TimeWarpController Applied, bool Pilot)> Read { get; set; } = null!;
    internal Action<KeyAction> Request { get; set; } = null!;
    internal Label Heading { get; private set; } = null!;
    internal Label Details { get; private set; } = null!;
    internal Button Down { get; private set; } = null!;
    internal Button Up { get; private set; } = null!;
    internal Button RealTime { get; private set; } = null!;
    private const float Width = 205;
    private Vector2 _viewport;
    private double _nextLayout;
    private bool _fits;

    private static string Text(string es, string en) => Localization.Current == Language.Spanish ? es : en;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        var skin = new StyleBoxFlat { BgColor = new Color("#10202c"), BorderColor = new Color("#375a66"),
            BorderWidthBottom = 1, BorderWidthTop = 1, BorderWidthLeft = 1, BorderWidthRight = 1,
            CornerRadiusTopLeft = 7, CornerRadiusTopRight = 7, CornerRadiusBottomLeft = 7, CornerRadiusBottomRight = 7,
            ContentMarginLeft = 9, ContentMarginRight = 9, ContentMarginTop = 7, ContentMarginBottom = 7 };
        AddThemeStyleboxOverride("panel", skin);
        CustomMinimumSize = new Vector2(Width, 0);
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(col);
        Heading = Line(col, 14, new Color("#83e0df"));
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        col.AddChild(row);
        Down = AddButton(row, KeyAction.TimeWarpDown);
        Up = AddButton(row, KeyAction.TimeWarpUp);
        RealTime = AddButton(row, KeyAction.TimeWarpReset);
        Details = Line(col, 12, new Color("#e3edf0"));
        Refresh(0.15);
    }

    private static Label Line(Container parent, int size, Color color)
    {
        var label = new Label { MouseFilter = MouseFilterEnum.Ignore, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        parent.AddChild(label);
        return label;
    }

    private Button AddButton(Container parent, KeyAction action)
    {
        var button = new Button
        {
            FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(44, 44)
        };
        button.AddThemeFontSizeOverride("font_size", 13);
        button.Pressed += () =>
        {
            if (IsVisibleInTree() && !button.Disabled)
                Request(action);
        };
        parent.AddChild(button);
        return button;
    }

    public override void _Process(double delta) => Refresh(delta);

    private static string Rate(TimeWarpController warp) => "×" + warp.Speed.ToString("0.###")
        + (warp.IsPhysicsMode ? Text(" física", " physics") : Text(" rieles", " rails"));

    private void Refresh(double delta)
    {
        var (visible, selected, applied, pilot) = Read();
        if (!visible)
        {
            Hide();
            _nextLayout = 0;
            return;
        }

        string title = Text("TIEMPO  ", "TIME  ") + Rate(selected);
        Heading.Text = title;
        Down.Text = "−";
        Up.Text = "+";
        RealTime.Text = "×1";
        Down.TooltipText = Text("Reducir tiempo", "Slow time");
        Up.TooltipText = Text("Acelerar tiempo", "Speed up time");
        RealTime.TooltipText = Text("Volver a tiempo real", "Return to real time");
        Down.Disabled = pilot || selected.Index == 0;
        RealTime.Disabled = Down.Disabled;
        Up.Disabled = pilot || selected.Index >= selected.MaxIndex;
        // Compare the native tiers, not only speeds: two tiers can display ×5.
        bool differs = selected.Index != applied.Index || selected.IsPhysicsMode != applied.IsPhysicsMode;
        if (differs)
            Details.Text = Text("Nave: ", "Ship: ") + Rate(applied) + Text(" · ritmo limitado", " · rate limited");
        else if (pilot)
            Details.Text = Text("Piloto activo: ritmo automático.", "Autopilot active: automatic rate.");
        else if (selected.Index == 0)
            Details.Text = Text("Tiempo real: mínimo de la escala.", "Real time: lowest rate.");
        else if (Up.Disabled)
            Details.Text = Text("Máximo de la escala.", "Highest rate.");
        else
            Details.Text = Text("Ritmo aplicado a la nave.", "Rate applied to the ship.");

        _nextLayout -= delta;
        Vector2 viewport = GetViewportRect().Size;
        if (_viewport != viewport || _nextLayout <= 0)
        {
            _viewport = viewport;
            _nextLayout = 0.12;
            float h = Mathf.Max(91, GetCombinedMinimumSize().Y);
            var rect = new Rect2(viewport.X / 2 + 164, viewport.Y - 132, Width, h);
            Position = rect.Position;
            Size = rect.Size;
            _fits = viewport.X >= 960 && viewport.Y >= 550;
        }
        Visible = _fits;
    }
}
