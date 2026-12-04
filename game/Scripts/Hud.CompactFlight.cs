using System;
using System.Globalization;
using System.Linq;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

// Sólo presentación del vuelo local. El mapa y las puertas de mando se conservan.
public partial class Hud
{
    private PanelContainer? _flightReadings;
    private Label _flightKinematics = null!, _flightPropulsion = null!, _flightPriority = null!, _flightClock = null!;
    private Button _flightData = null!, _flightKeys = null!;
    private Panel? _flightInfo;
    private ScrollContainer _flightScroll = null!;
    private Label _flightInfoText = null!;
    private enum FlightReadout { Closed, Data, Keys }
    private FlightReadout _flightReadout;

    internal void InstallCompactFlight()
    {
        if (_flightReadings is not null) return;
        _flightReadings = new PanelContainer { Name = "FlightReadings", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _flightReadings.AddThemeStyleboxOverride("panel", MapSurface(new Color(.058f, .095f, .155f, .94f)));
        AddChild(_flightReadings);
        var rows = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _flightReadings.AddChild(rows);
        rows.AddThemeConstantOverride("separation", 3);
        _flightKinematics = FlightReadoutLabel(rows, "FlightKinematics", 16);
        _flightPropulsion = FlightReadoutLabel(rows, "FlightPropulsion", 14);
        var buttons = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        rows.AddChild(buttons);
        buttons.AddThemeConstantOverride("separation", 5);
        _flightData = FlightReadoutButton(buttons, "FlightData", FlightReadout.Data);
        _flightKeys = FlightReadoutButton(buttons, "FlightKeys", FlightReadout.Keys);
        _flightClock = FlightReadoutLabel(buttons, "FlightClock", 13);
        _flightClock.VerticalAlignment = VerticalAlignment.Center;

        _flightPriority = FlightReadoutLabel(this, "FlightPriority", 14);
        _flightPriority.Visible = false;
        _flightPriority.AddThemeColorOverride("font_color", new Color(1f, .84f, .53f));
        _flightPriority.AutowrapMode = TextServer.AutowrapMode.WordSmart;

        _flightInfo = new Panel { Name = "FlightReadoutInfo", Visible = false };
        _flightInfo.AddThemeStyleboxOverride("panel", MapSurface(new Color(.076f, .119f, .19f, .98f)));
        AddChild(_flightInfo);
        _flightScroll = new ScrollContainer
        {
            Name = "FlightReadoutScroll",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true,
        };
        _flightInfo.AddChild(_flightScroll);
        _flightScroll.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _flightScroll.OffsetLeft = _flightScroll.OffsetTop = 7;
        _flightScroll.OffsetRight = _flightScroll.OffsetBottom = -7;
        _flightInfoText = FlightReadoutLabel(_flightScroll, "FlightReadoutText", 14);
        _flightInfoText.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _flightInfoText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
    }

    private Button FlightReadoutButton(Container parent, string name, FlightReadout mode)
    {
        var control = MapButton(parent, name, () =>
        {
            _flightReadout = _flightReadout == mode ? FlightReadout.Closed : mode;
            _flightScroll.ScrollVertical = 0;
        });
        control.CustomMinimumSize = new Vector2(70, 34);
        return control;
    }

    private static Label FlightReadoutLabel(Node parent, string name, int font)
    {
        var label = new Label { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", font);
        label.AddThemeColorOverride("font_color", new Color(.86f, .92f, .99f));
        label.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, .85f));
        label.AddThemeConstantOverride("outline_size", 3);
        parent.AddChild(label);
        return label;
    }

    private void RefreshCompactFlight(Vector2 viewport)
    {
        if (_flightReadings is null || _flightInfo is null) return;
        bool active = !_mapHudActive;
        _flightReadings.Visible = active;
        _flightInfo.Visible = active && _flightReadout != FlightReadout.Closed;
        if (!active)
        {
            _flightReadout = FlightReadout.Closed;
            _flightPriority.Visible = false;
            return;
        }

        _telemetry.Visible = _strip.Visible = _controls.Visible = false;
        bool spanish = Localization.Current != Language.English;
        string T(string es, string en) => spanish ? es : en;
        var culture = CultureInfo.GetCultureInfo(T("es-ES", "en-US"));
        string N(double n, string pattern = "0") => double.IsFinite(n) ? n.ToString(pattern, culture) : "—";

        double height = Sim.Altitude;
        string alt = Math.Abs(height) < 1_000 ? $"{N(height)} m" : $"{N(height / 1_000, "0.#")} km";
        _flightKinematics.Text = T($"Altura {alt}     Velocidad {N(Sim.Speed)} m/s",
            $"Height {alt}     Speed {N(Sim.Speed)} m/s");
        double degrees = ((Sim.RigidBody.Angle * 180 / Math.PI + 90) % 360 + 360) % 360;
        string fuel = Vessel.FuelMass >= .1 ? $"{N(Vessel.FuelMass, "0.#")} t" : $"{N(Vessel.FuelMass * 1000)} kg";
        _flightPropulsion.Text = T($"Morro {N(degrees)}°     Etapa {Vessel.ActiveStageIndex + 1}/{Vessel.Stages.Count}     {fuel} comb.",
            $"Nose {N(degrees)}°     Stage {Vessel.ActiveStageIndex + 1}/{Vessel.Stages.Count}     {fuel} fuel");
        _flightPropulsion.TooltipText = T("Morro: hacia dónde apunta la nave, no hacia dónde se mueve.", "Nose: where the vessel points, not where it moves.");
        _flightData.Text = _flightReadout == FlightReadout.Data ? T("Ocultar datos", "Hide data") : T("Datos", "Data");
        _flightKeys.Text = _flightReadout == FlightReadout.Keys ? T("Ocultar atajos", "Hide controls") : T("Atajos", "Controls");
        _flightClock.Text = Math.Abs(Sim.Warp.Speed - 1) < .001
            ? T("Tiempo real", "Real time") : T($"Tiempo ×{N(Sim.Warp.Speed, "0.#")}", $"Time ×{N(Sim.Warp.Speed, "0.#")}");
        _flightReadings.Position = new Vector2(12, 12);
        _flightReadings.Size = _flightReadings.GetCombinedMinimumSize();

        var priority = new System.Collections.Generic.List<string>();
        string damage = DamageMark(Vessel).Trim();
        if (damage.Length > 0) priority.Add(damage);
        double heat = Sim.PeakTemperature;
        if (Sim.Mode == FlightMode.Destroyed)
            priority.Add(Sim.OverheatedPart is { } part
                ? TelemetryLine("hud.telemetry.overheat", part.Definition.DisplayName)
                : TelemetryLine("hud.telemetry.impact", Sim.LastImpactSpeed));
        else if (heat > 1)
        {
            double limit = Vessel.Parts.Where(p => p.Attached).Select(p => p.Definition.HeatTolerance).DefaultIfEmpty(400).Min();
            if (heat > limit * .7)
                priority.Add(TelemetryLine("hud.telemetry.thermal", heat, limit) + Localized("hud.telemetry.thermal.alarm"));
        }
        if (Sim.Mode is FlightMode.OnRails or FlightMode.Splashed)
            priority.Add(Sim.Mode == FlightMode.OnRails ? Localized("hud.telemetry.mode.rails") : Localized("hud.telemetry.mode.splashed"));
        string pilot = AutopilotMark(Guidance).Trim();
        if (pilot.Length > 0) priority.Add(pilot);
        if (Burn is not null)
            priority.Add(TelemetryLine("hud.telemetry.pilot", BurnPhaseText(Burn.Phase), Burn.ExecutedDeltaV,
                Burn.ExecutedDeltaV + Burn.RemainingDeltaV, Burn.AlignmentError * 180 / Math.PI));
        if (TransferPilot is not null)
            priority.Add(TelemetryLine("hud.telemetry.transferPilot", TransferPilot.Target.DisplayName,
                TransferPhaseText(TransferPilot.Phase)));
        string tutorial = TutorialText.Trim();
        if (tutorial.Length > 0) priority.Add(tutorial);
        _flightPriority.Text = string.Join("\n", priority);
        _flightPriority.Visible = priority.Count > 0;
        _flightPriority.Position = new Vector2(18, _flightReadings.GetGlobalRect().End.Y + 6);
        _flightPriority.Size = new Vector2(Mathf.Clamp(viewport.X * .42f, 130, 400), 0);
        if (_flightInfo.Visible)
            _flightInfoText.Text = _flightReadout == FlightReadout.Data ? TelemetryText().Trim() : ControlsText();
    }

    private float CompactFlightBottom()
    {
        if (_flightReadings is null || !_flightReadings.Visible) return 0;
        return _flightPriority.Visible
            ? _flightPriority.Position.Y + _flightPriority.GetMinimumSize().Y
            : _flightReadings.GetGlobalRect().End.Y;
    }

    private void LayoutCompactFlightDetails(Vector2 viewport)
    {
        if (_flightInfo is not { Visible: true }) return;
        float y = CompactFlightBottom() + 8;
        if (_message.Text.Length > 0)
            y = _message.Position.Y + _message.GetMinimumSize().Y + 8;
        _flightInfo.Position = new Vector2(12, y);
        float width = Mathf.Clamp(viewport.X * .5f - 45, 122, 400);
        float height = Mathf.Clamp(viewport.Y - y - 16, 0, viewport.Y * .48f);
        _flightInfo.Size = new Vector2(width, height);
    }
}
