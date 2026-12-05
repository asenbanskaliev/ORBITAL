using System;
using System.Globalization;
using System.Linq;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

// Sólo presentación del vuelo local. El mapa y las puertas de mando se conservan.
public partial class Hud
{
    private PanelContainer? _flightReadings;
    private Label _flightKinematics = null!, _flightPropulsion = null!, _flightPriority = null!, _flightClock = null!;
    private Button _flightData = null!, _flightKeys = null!, _flightOpenMap = null!;
    private Func<bool>? _canOpenFlightMap;
    private Button _flightAscent = null!;
    private Func<FlightAscentChoice>? _readFlightAscent;
    private Button _flightParachutes = null!;
    private Label _flightParachuteStatus = null!;
    private Func<FlightParachuteChoice>? _readFlightParachute;
    internal readonly record struct FlightParachuteChoice(bool Visible, bool Deployed, string? BlockedReason);

    internal readonly record struct FlightAscentChoice(bool Visible, bool Active, string? BlockedReason);

    private Panel? _flightInfo;
    private ScrollContainer _flightScroll = null!;
    private HBoxContainer _flightDataGroups = null!;
    private readonly Button[] _flightGroupButtons = new Button[3];
    private enum DataGroup { Flight, Vessel, Mission }
    private DataGroup _flightGroup;
    private Label _flightInfoText = null!;
    private enum FlightReadout { Closed, Data, Keys }
    private FlightReadout _flightReadout;

    private FlightSimulator? _initialPadFlight;
    private bool _initialPadSettled;

    internal void InstallCompactFlight(bool startsOnPad, Action openMap, Func<bool> canOpenMap,
        Func<FlightAscentChoice> readAscent, Action toggleAscent,
        Func<FlightParachuteChoice> readParachute, Action deployParachute)
    {
        _initialPadFlight = startsOnPad ? Sim : null;
        _canOpenFlightMap = canOpenMap;
        _readFlightAscent = readAscent;
        _readFlightParachute = readParachute;
        _initialPadSettled = false;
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
        _flightOpenMap = MapButton(buttons, "FlightOpenMap", () =>
        {
            if (_canOpenFlightMap?.Invoke() == true)
                openMap();
        });
        _flightOpenMap.CustomMinimumSize = new Vector2(62, 34);
        _flightClock = FlightReadoutLabel(buttons, "FlightClock", 13);
        _flightClock.VerticalAlignment = VerticalAlignment.Center;
        _flightAscent = MapButton(rows, "FlightAscentAssist", toggleAscent);
        _flightAscent.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        _flightAscent.Visible = false;
        _flightParachutes = MapButton(rows, "FlightParachutes", deployParachute);
        _flightParachutes.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        _flightParachutes.Visible = false;
        _flightParachuteStatus = FlightReadoutLabel(rows, "FlightParachuteStatus", 13);
        _flightParachuteStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _flightParachuteStatus.Visible = false;

        _flightPriority = FlightReadoutLabel(this, "FlightPriority", 14);
        _flightPriority.Visible = false;
        _flightPriority.AddThemeColorOverride("font_color", new Color(1f, .84f, .53f));
        _flightPriority.AutowrapMode = TextServer.AutowrapMode.WordSmart;

        _flightInfo = new Panel { Name = "FlightReadoutInfo", Visible = false };
        _flightInfo.AddThemeStyleboxOverride("panel", MapSurface(new Color(.076f, .119f, .19f, .98f)));
        AddChild(_flightInfo);
        var infoRows = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _flightInfo.AddChild(infoRows);
        infoRows.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        infoRows.OffsetLeft = infoRows.OffsetTop = 7;
        infoRows.OffsetRight = infoRows.OffsetBottom = -7;
        infoRows.AddThemeConstantOverride("separation", 6);
        _flightDataGroups = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        infoRows.AddChild(_flightDataGroups);
        _flightDataGroups.AddThemeConstantOverride("separation", 4);
        for (int i = 0; i < _flightGroupButtons.Length; i++)
        {
            DataGroup group = (DataGroup)i;
            Button tab = MapButton(_flightDataGroups, "FlightGroup" + group, () =>
            {
                _flightGroup = group;
                _flightScroll.ScrollVertical = 0;
            });
            tab.ToggleMode = true;
            tab.CustomMinimumSize = new Vector2(62, 32);
            _flightGroupButtons[i] = tab;
        }
        _flightScroll = new ScrollContainer
        {
            Name = "FlightReadoutScroll",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        infoRows.AddChild(_flightScroll);
        _flightInfoText = FlightReadoutLabel(_flightScroll, "FlightReadoutText", 14);
        _flightInfoText.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _flightInfoText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
    }

    private Button FlightReadoutButton(Container parent, string name, FlightReadout mode)
    {
        var control = MapButton(parent, name, () =>
        {
            _flightReadout = _flightReadout == mode ? FlightReadout.Closed : mode;
            if (_flightReadout == FlightReadout.Data) _flightGroup = DataGroup.Flight;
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
        // El marcador de plataforma no altera la simulación. Se sigue incluso
        // mientras la cabina está oculta para no revivirlo al cerrar el mapa.
        if (ReferenceEquals(_initialPadFlight, Sim))
        {
            if (Sim.Mode == FlightMode.Landed)
                _initialPadSettled = true;
            else if (_initialPadSettled || Sim.Mode is FlightMode.OnRails or FlightMode.Splashed)
                _initialPadFlight = null;
        }
        bool active = !_mapHudActive;
        _flightReadings.Visible = active;
        _flightOpenMap.Visible = active && _canOpenFlightMap?.Invoke() == true;
        var ascent = _readFlightAscent?.Invoke() ?? default;
        _flightAscent.Visible = active && ascent.Visible;
        _flightAscent.Disabled = ascent.BlockedReason is not null;
        var parachute = _readFlightParachute?.Invoke() ?? default;
        _flightParachutes.Visible = active && parachute.Visible && !parachute.Deployed;
        _flightParachutes.Disabled = parachute.BlockedReason is not null;
        _flightParachuteStatus.Visible = active && parachute.Visible
            && (parachute.Deployed || parachute.BlockedReason is not null);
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
        var speed = ReadSpeedFrame(Sim);
        string frame = Sim.Mode == FlightMode.Splashed ? T("Vel. en agua", "Speed in water")
            : speed.Surface ? T("Vel. superficie", "Surface speed") : T("Vel. orbital", "Orbital speed");
        _flightKinematics.Text = T($"Altura {alt}     {frame} {N(speed.Speed)} m/s",
            $"Height {alt}     {frame} {N(speed.Speed)} m/s");
        _flightKinematics.TooltipText = speed.Surface
            ? T("Velocidad actual respecto al suelo o al agua, no velocidad de impacto.",
                "Current speed relative to the ground or water, not impact speed.")
            : T("Velocidad respecto al cuerpo central, sin descontar el giro del suelo.",
                "Speed relative to the central body, without subtracting surface rotation.");
        double degrees = ((Sim.RigidBody.Angle * 180 / Math.PI + 90) % 360 + 360) % 360;
        string fuel = Vessel.FuelMass >= .1 ? $"{N(Vessel.FuelMass, "0.#")} t" : $"{N(Vessel.FuelMass * 1000)} kg";
        _flightPropulsion.Text = T($"Morro {N(degrees)}°     Etapa {Vessel.ActiveStageIndex + 1}/{Vessel.Stages.Count}     {fuel} comb.",
            $"Nose {N(degrees)}°     Stage {Vessel.ActiveStageIndex + 1}/{Vessel.Stages.Count}     {fuel} fuel");
        _flightPropulsion.TooltipText = T("Morro: hacia dónde apunta la nave, no hacia dónde se mueve.", "Nose: where the vessel points, not where it moves.");
        _flightData.Text = _flightReadout == FlightReadout.Data ? T("Ocultar datos", "Hide data") : T("Datos", "Data");
        _flightKeys.Text = _flightReadout == FlightReadout.Keys ? T("Ocultar atajos", "Hide controls") : T("Atajos", "Controls");
        _flightOpenMap.Text = T("Mapa", "Map");
        _flightOpenMap.TooltipText = T("Abre el mapa orbital. El vuelo sigue.", "Open the orbital map. Flight continues.");
        _flightAscent.Text = ascent.Active ? T("Cancelar ascenso", "Cancel ascent") : T("Ascenso asistido", "Ascent assist");
        _flightAscent.TooltipText = ascent.BlockedReason ?? (ascent.Active
            ? T("Devuelve el mando y baja el acelerador a cero.", "Return control and lower the throttle to zero.")
            : T("Opcional. Cede el giro y el acelerador al piloto de ascenso.", "Optional. Give turn and throttle to the ascent pilot."));
        _flightParachutes.Text = parachute.BlockedReason is not null
            ? T("Paracaídas", "Parachutes")
            : T("Desplegar paracaídas", "Deploy parachutes");
        _flightParachutes.TooltipText = parachute.BlockedReason
            ?? T("Despliega los paracaídas unidos que sigan cerrados.", "Deploy attached parachutes that are still closed.");
        _flightParachuteStatus.Text = parachute.Deployed
            ? T("Paracaídas desplegados", "Parachutes deployed")
            : parachute.BlockedReason ?? string.Empty;
        _flightParachuteStatus.Modulate = parachute.Deployed ? new Color(.73f, .91f, .83f) : new Color(1f, .84f, .53f);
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
        string surface = Sim.Mode switch
        {
            FlightMode.Landed when ReferenceEquals(_initialPadFlight, Sim) => T("En plataforma", "On launch pad"),
            FlightMode.Landed when Sim.LastImpactSpeed > 0 => Localized("hud.telemetry.mode.landed"),
            FlightMode.Landed => T("En superficie", "On surface"),
            FlightMode.Splashed => Localized("hud.telemetry.mode.splashed"),
            FlightMode.OnRails => Localized("hud.telemetry.mode.rails"),
            _ => "",
        };
        if (surface.Length > 0)
            priority.Insert(0, T("Estado: ", "Status: ") + surface);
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
        {
            _flightDataGroups.Visible = _flightReadout == FlightReadout.Data;
            if (_flightDataGroups.Visible)
            {
                _flightGroupButtons[0].Text = T("Vuelo", "Flight");
                _flightGroupButtons[1].Text = T("Nave", "Vessel");
                _flightGroupButtons[2].Text = T("Misión", "Mission");
                for (int i = 0; i < _flightGroupButtons.Length; i++)
                    _flightGroupButtons[i].SetPressedNoSignal(i == (int)_flightGroup);
                _flightInfoText.Text = FlightGroupText(_flightGroup, spanish, culture);
            }
            else
                _flightInfoText.Text = ControlsText();
        }
    }

    private string FlightGroupText(DataGroup group, bool spanish, CultureInfo culture)
    {
        string T(string es, string en) => spanish ? es : en;
        string N(double n, string pattern = "0") => double.IsFinite(n) ? n.ToString(pattern, culture) : "—";
        string Join(params string[] rows) => string.Join("\n", rows.Select(row => row.Trim()).Where(row => row.Length > 0));
        var speed = ReadSpeedFrame(Sim);
        string frame = Sim.Mode == FlightMode.Splashed ? T("agua", "water")
            : speed.Surface ? T("superficie", "surface") : T("orbital", "orbital");
        return group switch
        {
            DataGroup.Flight => Join(
                $"Vertical {N(speed.Vertical)} m/s · Horizontal {N(speed.Horizontal)} m/s ({frame})",
                OrbitLine(Sim.CurrentOrbit, Sim.CurrentBody.Radius),
                Sim.Mode is FlightMode.Landed or FlightMode.Splashed && Sim.LastImpactSpeed > 0
                    ? T($"Impacto registrado: {N(Sim.LastImpactSpeed, "0.0")} m/s",
                        $"Recorded impact: {N(Sim.LastImpactSpeed, "0.0")} m/s") : "",
                DescentText(), DockingText(),
                Node is { } node ? NodeLine(node.TimeUntil(Sim.Time), node.ProgradeDeltaV, node.RadialDeltaV,
                    node.TotalDeltaV, node.BurnDuration(Vessel.EffectiveIsp, Vessel.MassFlow, Vessel.TotalMass)) : ""),
            DataGroup.Vessel => Join(
                T($"Masa {N(Vessel.TotalMass, "0.#")} t   ·   Δv {N(Vessel.DeltaV)} m/s",
                    $"Mass {N(Vessel.TotalMass, "0.#")} t   ·   Δv {N(Vessel.DeltaV)} m/s"),
                T($"Empuje máx. {N(Vessel.ActiveThrust, "0.#")} tf   ·   Empuje/peso {N(Vessel.ThrustToWeight(Sim.CurrentBody.SurfaceGravity), "0.00")}",
                    $"Max thrust {N(Vessel.ActiveThrust, "0.#")} tf   ·   Thrust/weight {N(Vessel.ThrustToWeight(Sim.CurrentBody.SurfaceGravity), "0.00")}"),
                CrewText, AnchorMark(Vessel), PartSystemsText()),
            _ => Join(
                ChallengeText, CareerText,
                Telemetry is { } recorder && recorder.Samples.Count > 1
                    ? MissionLine(recorder.PeakAltitude, recorder.PeakSpeed, recorder.PeakTemperature, recorder.InitialFuel, recorder.FinalFuel)
                    : T("Aún no hay historial de esta misión.", "No mission history yet."),
                Transfer is not null && Target is not null
                    ? TransferLine(Target.DisplayName, Transfer.TotalDeltaV, Transfer.DepartureDeltaV, Transfer.ArrivalDeltaV,
                        Transfer.TransferTime / 3600.0, WindowText(Transfer.HasWindow, Transfer.WaitTime(Sim.Time) / 3600.0))
                    : Target is not null ? NoPlanLine(Target.DisplayName,
                        TransferPlanner.NoPlanReason(Sim.CurrentOrbit, Target.Orbit, Sim.CurrentBody.Mass, Sim.Time)) : "",
                Sim.Sandbox.Any ? TelemetryLine("sandbox.line", SandboxFlags.ActiveNames(Sim.Sandbox)) : ""),
        };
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
        // A cada grupo se le da el alto que ocupa. Sólo los sistemas
        // extraordinariamente densos y los atajos pueden necesitar scroll.
        float tabs = _flightDataGroups.Visible ? _flightDataGroups.GetCombinedMinimumSize().Y + 6 : 0;
        float content = _flightInfoText.GetMinimumSize().Y + tabs + 20;
        float height = Math.Min(content, Math.Max(0, Math.Min(viewport.Y - y - 16, viewport.Y * .55f)));
        _flightInfo.Size = new Vector2(width, height);
    }
}
