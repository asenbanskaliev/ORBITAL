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
    internal Label Alignment { get; private set; } = null!;
    private Label _legend = null!;
    private ManoeuvreNode? _lastReference;
    private FlightSimulator? _lastFlight;
    private bool _wasAligned;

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
        Alignment = Line(column);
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

    internal void Refresh(FlightSimulator flight, bool show, ManoeuvreNode? reference)
    {
        if (!ReferenceEquals(flight, _lastFlight) || !ReferenceEquals(reference, _lastReference))
        {
            _lastFlight = flight;
            _lastReference = reference;
            _wasAligned = false;
        }

        double frame = flight.RigidBody.Position.AngleRadians;
        double nose = flight.RigidBody.Angle + Math.PI / 2 - frame;
        bool expired = reference is not null && reference.Time <= flight.Time;
        Visible = show && reference is not null && (expired || double.IsFinite(nose)
            && double.IsFinite(reference.BurnDirection.SqrMagnitude) && reference.BurnDirection.SqrMagnitude > 0);
        if (!Visible || reference is null)
            return;

        Heading.Text = LunarPracticeGuide.Text("REGRESO · PROPUESTA SIN APLICAR", "RETURN · PREVIEW NOT APPLIED");
        Bearing.Visible = _legend.Visible = !expired;
        if (expired)
        {
            Alignment.Text = LunarPracticeGuide.HelpVisible
                ? LunarPracticeGuide.Text("Propuesta vencida. Revisa el mapa.", "Preview expired. Check the map.")
                : LunarPracticeGuide.Text("Propuesta vencida.", "Preview expired.");
            return;
        }

        _legend.Text = LunarPracticeGuide.Text("Morro sólido · propuesta discontinua", "Solid nose · dashed proposal");
        Bearing.SetDirections(nose, reference.BurnDirection.AngleRadians - frame);
        if (Bearing.ArrowsAligned)
        {
            _wasAligned = true;
            Alignment.Text = LunarPracticeGuide.Text("Morro alineado con la propuesta.", "Nose aligned with the preview.");
        }
        else
            Alignment.Text = _wasAligned
                ? LunarPracticeGuide.Text("Se perdió la alineación del morro.", "Nose alignment lost.")
                : LunarPracticeGuide.Text("Morro sin alinear con la propuesta.", "Nose not aligned with the preview.");
    }
}
