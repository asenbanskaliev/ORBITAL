using System;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;

namespace Ors.Game;

// Sólo dibuja la referencia que el jugador dejó en el mapa, sin ejecutar nada.
internal partial class PracticeLunarDeparturePanel : PanelContainer
{
    internal PracticePreviewBearing Bearing { get; private set; } = null!;
    internal Label Heading { get; private set; } = null!;
    private Label _legend = null!;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.10f, 0.15f),
            BorderColor = new Color(0.31f, 0.52f, 0.67f),
            BorderWidthLeft = 2,
            ContentMarginLeft = 9,
            ContentMarginRight = 9,
            ContentMarginTop = 6,
            ContentMarginBottom = 7,
        });
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 3);
        AddChild(column);
        Heading = Line(column);
        _legend = Line(column);
        Bearing = new PracticePreviewBearing();
        column.AddChild(Bearing);
    }

    private static Label Line(Container parent)
    {
        var label = new Label
        {
            MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        label.AddThemeColorOverride("font_color", new Color(0.72f, 0.87f, 1));
        label.AddThemeFontSizeOverride("font_size", 14);
        parent.AddChild(label);
        return label;
    }

    internal void Refresh(FlightSimulator flight, ManoeuvreNode? reference)
    {
        double frame = flight.RigidBody.Position.AngleRadians;
        double nose = flight.RigidBody.Angle + Math.PI / 2 - frame;
        Visible = reference is not null && double.IsFinite(nose)
            && double.IsFinite(reference.BurnDirection.SqrMagnitude) && reference.BurnDirection.SqrMagnitude > 0;
        if (!Visible || reference is null)
            return;

        Heading.Text = LunarPracticeGuide.Text("REGRESO · PROPUESTA SIN APLICAR", "RETURN · PREVIEW NOT APPLIED");
        _legend.Text = LunarPracticeGuide.Text("Morro sólido · propuesta discontinua", "Solid nose · dashed proposal");
        Bearing.SetDirections(nose, reference.BurnDirection.AngleRadians - frame);
    }
}
