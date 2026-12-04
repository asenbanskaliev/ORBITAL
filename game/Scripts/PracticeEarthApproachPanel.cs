using System;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;

namespace Ors.Game;

// Sólo presenta estado del simulador activo; no toca su predicción ni control.
internal partial class PracticeEarthApproachPanel : PanelContainer
{
    internal Label Heading { get; private set; } = null!;
    internal Label Approach { get; private set; } = null!;
    internal Label Flow { get; private set; } = null!;
    internal Label Shield { get; private set; } = null!;
    internal Label ShieldHeading { get; private set; } = null!;
    internal bool HasFlowAction { get; private set; }
    internal Func<ManoeuvreNode?> ReadBearingNode { get; set; } = () => null;
    internal PracticePreviewBearing Bearing { get; private set; } = null!;
    internal Label PreviewProgress { get; private set; } = null!;
    private FlightSimulator? _comparisonFlight;
    private ManoeuvreNode? _comparisonNode;
    private double _initialGap;
    private bool _comparisonHasThrust;
    private Label _bearingCaption = null!;
    private FlightSimulator? _sampleFlight;
    private double _sampleAge;
    private int? _shieldExposure;
    private static string Text(string es, string en) => LunarPracticeGuide.Text(es, en);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseForcePassScrollEvents = false;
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
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 3);
        AddChild(col);
        Heading = Line(col);
        Approach = Line(col);
        Flow = Line(col);
        Shield = Line(col);
        ShieldHeading = Line(col);
        ShieldHeading.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        ShieldHeading.Hide();
        _bearingCaption = Line(col);
        _bearingCaption.Hide();
        Bearing = new PracticePreviewBearing();
        col.AddChild(Bearing);
        Bearing.Hide();
        PreviewProgress = Line(col);
        // Keep the 720p flight column anchored: long status copy wraps instead of growing its minimum width.
        PreviewProgress.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        PreviewProgress.Hide();
    }

    private static Label Line(Container parent)
    {
        var label = new Label { MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", new Color(0.72f, 0.87f, 1));
        label.AddThemeFontSizeOverride("font_size", 14);
        parent.AddChild(label);
        return label;
    }

    internal void Refresh(FlightSimulator? flight, double delta, bool show = true)
    {
        HasFlowAction = false;
        var data = flight is null ? null : LunarPracticeMapCue.EarthApproachFor(flight);
        ObserveAdjustment(flight, data);
        Visible = show && data is not null;
        if (!Visible || flight is null || data is not { } approach)
        {
            ClearSample();
            return;
        }

        Heading.Text = approach.InAtmosphere ? Text("TIERRA · EN ATMÓSFERA", "EARTH · IN ATMOSPHERE")
            : Text("TIERRA · APROXIMACIÓN ACTUAL", "EARTH · CURRENT APPROACH");
        Approach.Text = approach.Periapsis is double periapsis
            ? LunarPracticeMapCue.PeriapsisNumbers(periapsis, approach.Atmosphere)
                + "\n" + (periapsis <= 0 ? Text("Por debajo del nivel de referencia.", "Below reference level.")
                    : periapsis >= approach.Atmosphere ? Text("Periapsis fuera de la atmósfera.", "Periapsis outside the atmosphere.")
                    : Text("Periapsis dentro de la atmósfera.", "Periapsis within the atmosphere."))
            : Text("Periapsis actual: sin dato.", "Current periapsis unavailable.");

        RefreshBearing(flight, approach.InAtmosphere, approach.Periapsis, approach.Atmosphere);

        var parts = flight.Vessel.Parts;
        int shieldIndex = -1;
        for (int i = 0; i < parts.Count; i++)
            if (parts[i].Attached && parts[i].Definition.Id.StartsWith("heat_shield_", StringComparison.Ordinal))
            {
                shieldIndex = i;
                break;
            }

        var rigid = flight.RigidBody;
        RefreshShieldHeading(flight, shieldIndex, approach.InAtmosphere);
        var air = approach.InAtmosphere && flight.AirDensity > 0
            ? CoRotation.AirRelativeVelocity(flight.CurrentBody, rigid.Position, rigid.Velocity)
            : Vec2d.Zero;
        if (!double.IsFinite(air.SqrMagnitude) || air.SqrMagnitude <= 1e-12 || !double.IsFinite(rigid.Angle))
        {
            ClearSample();
            bool outside = !approach.InAtmosphere && approach.Periapsis is double value && value >= approach.Atmosphere;
            string? trend = AdjustmentText();
            HasFlowAction = outside && trend is null && LunarPracticeGuide.HelpVisible;
            Flow.Text = trend ?? (HasFlowAction
                ? Text("×1: ajusta y vuelve a comprobar.", "×1: adjust, then check again.")
                : Text("Flujo relativo: sin lectura.", "Relative airflow unavailable."));
            Shield.Text = shieldIndex >= 0 ? Text("Escudo unido; exposición sin dato.", "Shield attached; exposure unavailable.")
                : Text("No hay escudo unido.", "No shield attached.");
            return;
        }

        var local = air.Normalized.Rotate(-rigid.Angle);
        string face = Math.Abs(local.Y) >= Math.Abs(local.X)
            ? local.Y >= 0 ? Text("proa", "nose") : Text("popa", "tail")
            : local.X >= 0 ? Text("lado derecho", "right side") : Text("lado izquierdo", "left side");
        Flow.Text = Text($"Flujo relativo: {face}.", $"Relative airflow: {face}.");
        if (shieldIndex < 0)
        {
            ClearSample();
            Shield.Text = Text("No hay escudo unido.", "No shield attached.");
            return;
        }

        _sampleAge += delta;
        var shield = parts[shieldIndex];
        if (!ReferenceEquals(flight, _sampleFlight) || !ReferenceEquals(shield, _sampleShield) || _sampleAge >= 0.25)
        {
            _sampleFlight = flight;
            _sampleShield = shield;
            _sampleAge = 0;
            double fraction = ThermalModel.ExposureFractions(flight.Vessel, local)[shieldIndex];
            _shieldExposure = double.IsFinite(fraction) ? (int)Math.Round(fraction * 100) : null;
        }
        Shield.Text = _shieldExposure is int percent ? Text($"Exposición del escudo: {percent} %.", $"Shield exposure: {percent}%.")
            : Text("Exposición del escudo: sin dato.", "Shield exposure unavailable.");
    }

    private void RefreshShieldHeading(FlightSimulator flight, int shieldIndex, bool inAtmosphere)
    {
        ShieldHeading.Hide();
        if (shieldIndex < 0 || Bearing.Visible || flight.Mode != FlightMode.Physics
            || (!inAtmosphere && (flight.AltitudeAboveSeaLevel > 150_000 || flight.VerticalSpeed >= 0)))
            return;

        var rigid = flight.RigidBody;
        var axis = flight.Vessel.Parts[shieldIndex].LocalCenter - rigid.LocalCenterOfMass;
        var relative = CoRotation.AirRelativeVelocity(flight.CurrentBody, rigid.Position, rigid.Velocity);
        if (!double.IsFinite(axis.SqrMagnitude) || axis.SqrMagnitude < 0.01
            || !double.IsFinite(relative.SqrMagnitude) || relative.SqrMagnitude < 1
            || !double.IsFinite(rigid.Angle) || !double.IsFinite(rigid.AngularVelocity))
            return;

        // Referencia del juego, no un mando automático ni una garantía de
        // cobertura. Usa el lado donde está montado el escudo, no el morro.
        var bearing = relative.AngleRadians - axis.AngleRadians;
        var degrees = MathUtil.AngleDifference(rigid.Angle, bearing) * 180 / Math.PI;
        var spin = rigid.AngularVelocity * 180 / Math.PI;
        string angle = degrees.ToString("+0.0;-0.0;0.0", System.Globalization.CultureInfo.CurrentCulture);
        string rotation = spin.ToString("+0.0;-0.0;0.0", System.Globalization.CultureInfo.CurrentCulture);
        string direction = Math.Abs(degrees) <= 2 ? Text("alineado", "aligned") : degrees > 0 ? "←" : "→";
        ShieldHeading.Text = Text($"Orientar escudo {direction} · {angle}° · giro {rotation}°/s",
            $"Align shield {direction} · {angle}° · turn {rotation}°/s");
        ShieldHeading.Show();
    }

    private void RefreshBearing(FlightSimulator flight, bool inAtmosphere, double? periapsis, double atmosphere)
    {
        ManoeuvreNode? node = inAtmosphere ? null : ReadBearingNode();
        bool show = node is not null && double.IsFinite(node.BurnDirection.SqrMagnitude)
            && node.BurnDirection.SqrMagnitude > 0 && double.IsFinite(flight.RigidBody.Angle)
            && double.IsFinite(flight.RigidBody.Position.AngleRadians);
        _bearingCaption.Visible = Bearing.Visible = show;
        PreviewProgress.Visible = show && periapsis is double valid && double.IsFinite(valid) && atmosphere > 0;
        if (!show || node is null)
        {
            _comparisonFlight = null;
            _comparisonNode = null;
            return;
        }

        if (periapsis is double value && double.IsFinite(value) && atmosphere > 0)
        {
            double gap = Math.Max(0, Math.Max(-value, value - atmosphere));
            if (!ReferenceEquals(flight, _comparisonFlight) || !ReferenceEquals(node, _comparisonNode))
            {
                _comparisonFlight = flight;
                _comparisonNode = node;
                _initialGap = gap;
                _comparisonHasThrust = false;
            }
            if (!_comparisonHasThrust && _adjustStartedAt is double atStart)
            {
                _initialGap = atStart;
                _comparisonHasThrust = true;
            }
            PreviewProgress.Text = value <= 0
                ? Text("ACTUAL bajo referencia · corta y revisa.", "ACTUAL below reference · cut thrust and reassess.")
                : value < atmosphere
                    ? Text("ACTUAL dentro · corta el empuje y revisa.", "ACTUAL in band · cut thrust and reassess.")
                    : _comparisonHasThrust && gap > _initialGap + 100
                        ? Text("ACTUAL se aleja · corta y revisa.", "ACTUAL farther away · cut thrust and reassess.")
                        : Text($"Brecha cerrada: {Progress()}% · propuesta no aplicada.",
                            $"Gap closed: {Progress()}% · preview not applied.");
            int Progress() => _comparisonHasThrust && _initialGap > 0
                ? (int)Math.Clamp(Math.Floor((1 - gap / _initialGap) * 100), 0, 99)
                : 0;
        }

        double frame = flight.RigidBody.Position.AngleRadians;
        double nose = flight.RigidBody.Angle + Math.PI / 2 - frame;
        double proposal = node.BurnDirection.AngleRadians - frame;
        Bearing.SetDirections(nose, proposal);
        _bearingCaption.Text = Text("Morro sólido · propuesta discontinua", "Solid nose · dashed proposal");
    }

    private FlightSimulator? _adjustFlight;
    private double? _lastBandDistance;
    private double? _adjustStartedAt;
    private BandChange? _bandChange;

    private enum BandChange { Closer, Farther, NoChange }

    // Compara sólo la marca actual del juego antes/después de un tramo con
    // empuje aplicado a ×1. No infiere rumbo, éxito futuro ni una maniobra.
    private void ObserveAdjustment(FlightSimulator? flight, LunarPracticeMapCue.EarthApproach? read)
    {
        if (!ReferenceEquals(flight, _adjustFlight))
        {
            _adjustFlight = flight;
            _lastBandDistance = null;
            _adjustStartedAt = null;
            _bandChange = null;
        }

        if (flight is null || read is not { InAtmosphere: false, Periapsis: double peri } present
            || flight.Warp.Speed != 1)
        {
            _lastBandDistance = null;
            _adjustStartedAt = null;
            _bandChange = null;
            return;
        }

        double distance = Math.Max(0, Math.Max(-peri, peri - present.Atmosphere));
        bool thrust = flight.Throttle > 0 && flight.Vessel.ActiveThrust > 0;
        if (thrust && _adjustStartedAt is null)
        {
            _bandChange = null;
            _adjustStartedAt = _lastBandDistance ?? distance;
        }
        else if (!thrust && _adjustStartedAt is double initial)
        {
            const double tolerance = 100; // resolución visible de PeriapsisNumbers
            double change = distance - initial;
            _bandChange = change < -tolerance ? BandChange.Closer
                : change > tolerance ? BandChange.Farther : BandChange.NoChange;
            _adjustStartedAt = null;
        }

        _lastBandDistance = distance;
    }

    private string? AdjustmentText()
    {
        if (_adjustStartedAt is not null)
            return Text("Ajuste en curso.", "Adjustment in progress.");
        return _bandChange switch
        {
            BandChange.Closer => Text("Ajuste: más cerca de la banda.", "Adjustment: closer to the band."),
            BandChange.Farther => Text("Ajuste: más lejos de la banda.", "Adjustment: farther from the band."),
            BandChange.NoChange => Text("Ajuste: sin cambio visible.", "Adjustment: no visible change."),
            _ => null
        };
    }

    private Ors.Core.Parts.PartInstance? _sampleShield;

    private void ClearSample()
    {
        _sampleFlight = null;
        _sampleShield = null;
        _shieldExposure = null;
        _sampleAge = 0;
    }
}
