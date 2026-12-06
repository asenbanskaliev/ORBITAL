using System;
using System.Globalization;
using System.Linq;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

// Sólo presentación del vuelo local. El mapa y las puertas de mando se conservan.
public partial class Hud
{
    private PanelContainer? _flightReadings;
    private Label _flightKinematics = null!, _flightPropulsion = null!, _flightThermals = null!, _flightPriority = null!;
    private Button _flightData = null!, _flightKeys = null!, _flightClock = null!;
    private PanelContainer _flightClockPanel = null!;
    private Button _flightClockBack = null!, _flightClockMore = null!;
    private Func<bool>? _canUseFlightCockpit;
    private Func<int, MapWarpChoice>? _readFlightClockStep;
    private Panel? _flightInfo;
    private ScrollContainer _flightScroll = null!;
    private HBoxContainer _flightDataGroups = null!;
    private readonly Button[] _flightGroupButtons = new Button[4];
    private enum DataGroup { Flight, Vessel, Mission, Detail }
    private DataGroup _flightGroup;
    private Label _flightInfoText = null!;
    internal bool FlightLegacyHidden => !_telemetry.Visible && !_strip.Visible && !_controls.Visible;
    private enum FlightReadout { Closed, Data, Keys }
    private FlightReadout _flightReadout;

    internal void InstallCompactFlight(Func<bool> canInteract, Func<int, MapWarpChoice> readClockStep,
        Action<int> changeClockStep, Action resetClock)
    {
        if (_flightReadings is not null) return;
        _canUseFlightCockpit = canInteract;
        _readFlightClockStep = readClockStep;
        _flightReadings = new PanelContainer { Name = "FlightReadings", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _flightReadings.AddThemeStyleboxOverride("panel", MapSurface(new Color(.058f, .095f, .155f, .94f)));
        AddChild(_flightReadings);
        var rows = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _flightReadings.AddChild(rows);
        rows.AddThemeConstantOverride("separation", 3);
        _flightKinematics = FlightReadoutLabel(rows, "FlightKinematics", 16);
        _flightPropulsion = FlightReadoutLabel(rows, "FlightPropulsion", 14);
        _flightThermals = FlightReadoutLabel(rows, "FlightFuelUseAndHeat", 13);
        _flightThermals.MouseFilter = Control.MouseFilterEnum.Pass;
        var buttons = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        rows.AddChild(buttons);
        buttons.AddThemeConstantOverride("separation", 5);
        _flightData = FlightReadoutButton(buttons, "FlightData", FlightReadout.Data);
        _flightKeys = FlightReadoutButton(buttons, "FlightKeys", FlightReadout.Keys);
        _flightClockPanel = new PanelContainer { Name = "FlightClockPanel", Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        _flightClockPanel.AddThemeStyleboxOverride("panel", MapSurface(new Color(.058f, .095f, .155f, .87f)));
        AddChild(_flightClockPanel);
        var clockRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _flightClockPanel.AddChild(clockRow);
        clockRow.AddThemeConstantOverride("separation", 4);
        _flightClockBack = MapButton(clockRow, "FlightClockBack", () => { if (canInteract()) changeClockStep(-1); });
        _flightClock = MapButton(clockRow, "FlightClock", () => { if (canInteract()) resetClock(); });
        _flightClockMore = MapButton(clockRow, "FlightClockMore", () => { if (canInteract()) changeClockStep(1); });
        _flightClockBack.Text = "−";
        _flightClockMore.Text = "+";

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
            if (_canUseFlightCockpit?.Invoke() != true || _mapHudActive) return;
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
        bool local = !_mapHudActive;
        bool active = local && _canUseFlightCockpit?.Invoke() == true;
        _flightReadings.Visible = _flightClockPanel.Visible = active;
        _flightInfo.Visible = active && _flightReadout != FlightReadout.Closed;
        if (local) _telemetry.Visible = _strip.Visible = _controls.Visible = false;
        if (!active)
        {
            _flightReadout = FlightReadout.Closed;
            _flightPriority.Visible = false;
            return;
        }
        bool spanish = Localization.Current != Language.English;
        string T(string es, string en) => spanish ? es : en;
        var culture = CultureInfo.GetCultureInfo(T("es-ES", "en-US"));
        string N(double n, string pattern = "0") => double.IsFinite(n) ? n.ToString(pattern, culture) : "—";

        double height = Sim.Altitude;
        string alt = Math.Abs(height) < 1_000 ? $"{N(height)} m" : $"{N(height / 1_000, "0.#")} km";
        bool onWater = Sim.Mode == FlightMode.Splashed;
        string speed = N(onWater ? Sim.SpeedRelativeToSurface : Sim.Speed);
        string speedLabel = onWater ? T("Vel. superficie", "Surface speed") : T("Velocidad", "Speed");
        _flightKinematics.Text = T($"Altura {alt}     {speedLabel} {speed} m/s",
            $"Height {alt}     {speedLabel} {speed} m/s");
        _flightKinematics.TooltipText = onWater
            ? T("Velocidad actual respecto al mar en rotación; no es la del impacto.",
                "Current speed relative to the rotating sea surface; not impact speed.")
            : "";
        string fuel = Vessel.FuelMass >= .1 ? $"{N(Vessel.FuelMass, "0.#")} t" : $"{N(Vessel.FuelMass * 1000)} kg";
        _flightPropulsion.Text = T($"Comb. {fuel}  ·  Etapa {Vessel.ActiveStageIndex + 1}/{Vessel.Stages.Count}",
            $"Fuel {fuel}  ·  Stage {Vessel.ActiveStageIndex + 1}/{Vessel.Stages.Count}");
        double motorRate = Sim.MotorFuelRate * 1000.0;
        double heat = Sim.PeakTemperature;
        _flightThermals.Text = T($"Consumo {N(motorRate, "0.#")} kg/s  ·  Calor {N(heat)}",
            $"Fuel use {N(motorRate, "0.#")} kg/s  ·  Heat {N(heat)}");
        _flightThermals.TooltipText = T("Consumo de los motores por segundo simulado. Calor: carga térmica del modelo, no temperatura absoluta.",
            "Engine fuel use per simulation second. Heat: simulated load, not absolute temperature.");
        _flightData.Text = _flightReadout == FlightReadout.Data ? T("Ocultar datos", "Hide data") : T("Datos", "Data");
        _flightKeys.Text = _flightReadout == FlightReadout.Keys ? T("Cerrar ayuda", "Close help") : T("Ayuda", "Help");
        bool realTime = Math.Abs(Sim.Warp.Speed - 1) < .001;
        _flightClock.Text = realTime ? T("Tiempo real", "Real time")
            : T($"×{N(Sim.Warp.Speed, "0.#")} · {(!Sim.Warp.IsPhysicsMode ? "Rieles" : "Física")}",
                $"×{N(Sim.Warp.Speed, "0.#")} · {(!Sim.Warp.IsPhysicsMode ? "Rails" : "Physics")}");
        _flightClock.TooltipText = T("Volver a ×1 sin reiniciar el vuelo", "Return to ×1 without resetting the flight");
        _flightClock.Disabled = realTime;
        var back = _readFlightClockStep!(-1);
        var more = _readFlightClockStep!(1);
        _flightClockBack.Disabled = !back.Available;
        _flightClockMore.Disabled = !more.Available;
        _flightClockBack.TooltipText = back.Available ? T("Reducir la velocidad del tiempo", "Slow down time") : back.Reason;
        _flightClockMore.TooltipText = more.Available ? T("Acelerar el tiempo", "Speed up time") : more.Reason;
        _flightClockPanel.Size = _flightClockPanel.GetCombinedMinimumSize();
        _flightClockPanel.Position = new Vector2(Mathf.Max(12f, viewport.X - _flightClockPanel.Size.X - 12f), 60f);
        _flightReadings.Position = new Vector2(12, 12);
        _flightReadings.Size = _flightReadings.GetCombinedMinimumSize();

        var priority = new System.Collections.Generic.List<string>();
        string damage = DamageMark(Vessel).Trim();
        bool contactVisible = Sim.LastContact is FlightContactReport contact && contact.Outcome == Sim.Mode
            && contact.BodyCode == Sim.CurrentBody.CodeName
            && (Sim.Mode is FlightMode.Landed or FlightMode.Splashed || Sim.LastDestruction == DestructionCause.Impact);
        if (contactVisible && Sim.LastContact is FlightContactReport measured)
            priority.Add(TelemetryLine(measured.IsWater ? "hud.telemetry.contact.water" : "hud.telemetry.contact.ground",
                measured.ImpactSpeed, measured.NominalTolerance)
                + (measured.DamageDisabled ? Localized("hud.telemetry.contact.noDamage") : ""));
        else if (Sim.Mode == FlightMode.Destroyed)
            priority.Add(Sim.OverheatedPart is { } part
                ? TelemetryLine("hud.telemetry.overheat", PartDisplayNames.InCurrentLanguage(part.Definition, compact: true))
                : TelemetryLine("hud.telemetry.impact", Sim.LastImpactSpeed));
        else if (heat > 1)
        {
            double limit = Vessel.Parts.Where(p => p.Attached).Select(p => p.Definition.HeatTolerance).DefaultIfEmpty(400).Min();
            if (heat > limit * .7)
                priority.Add(T("⚠ Sobrecarga térmica", "⚠ Heat overload"));
        }
        if (damage.Length > 0) priority.Add(damage);
        if (Sim.Mode == FlightMode.Splashed && !contactVisible) priority.Add(T("Amerizaje", "Splashdown"));
        if (AutopilotMark(Guidance).Length > 0 || Burn is not null || TransferPilot is not null)
            priority.Add(T("Piloto automático", "Autopilot"));
        // La guía debe poder seguirse sin conocer el panel Datos → Misión.
        if (Sim.Mode != FlightMode.Destroyed && !string.IsNullOrWhiteSpace(TutorialText))
            priority.Add(TutorialText.Trim());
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
                _flightGroupButtons[3].Text = T("Detalle", "Details");
                for (int i = 0; i < _flightGroupButtons.Length; i++)
                    _flightGroupButtons[i].SetPressedNoSignal(i == (int)_flightGroup);
                _flightInfoText.Text = FlightGroupText(_flightGroup, spanish, culture);
            }
            else
                _flightInfoText.Text = T("Mandos por ratón: mantén giro o acelerador. El motor y el despegue son acciones separadas.", "Mouse controls: hold to turn or adjust throttle. Engine and launch are separate actions.")
                    + "\n\n" + ControlsText();
        }
    }

    private string FlightGroupText(DataGroup group, bool spanish, CultureInfo culture)
    {
        string T(string es, string en) => spanish ? es : en;
        string N(double n, string pattern = "0") => double.IsFinite(n) ? n.ToString(pattern, culture) : "—";
        string Join(params string[] rows) => string.Join("\n", rows.Select(row => row.Trim()).Where(row => row.Length > 0));
        return group switch
        {
            DataGroup.Detail => TelemetryText(),
            DataGroup.Flight => Join(
                T($"Vertical {N(Sim.VerticalSpeed)} m/s   ·   Horizontal {N(Sim.HorizontalSpeed)} m/s",
                    $"Vertical {N(Sim.VerticalSpeed)} m/s   ·   Horizontal {N(Sim.HorizontalSpeed)} m/s"),
                OrbitLine(Sim.CurrentOrbit, Sim.CurrentBody.Radius),
                DescentText(), DockingText(),
                Sim.ActiveAtmosphericPass is { } pass && FlightEnvelope.DynamicPressureKPa(Sim) is double q
                    ? TelemetryLine("hud.telemetry.atmosphere", q, pass.PeakDragAcceleration / MathUtil.G0) : "",
                Node is { } node ? NodeLine(node.TimeUntil(Sim.Time), node.ProgradeDeltaV, node.RadialDeltaV,
                    node.TotalDeltaV, node.BurnDuration(Vessel.EffectiveIsp, Vessel.MassFlow, Vessel.TotalMass)) : ""),
            DataGroup.Vessel => Join(
                T($"Masa {N(Vessel.TotalMass, "0.#")} t   ·   Δv {N(Vessel.DeltaV)} m/s",
                    $"Mass {N(Vessel.TotalMass, "0.#")} t   ·   Δv {N(Vessel.DeltaV)} m/s"),
                T($"Empuje máx. {N(Vessel.ActiveThrust, "0.#")} tf   ·   Empuje/peso {N(Vessel.ThrustToWeight(Sim.CurrentBody.SurfaceGravity), "0.00")}",
                    $"Max thrust {N(Vessel.ActiveThrust, "0.#")} tf   ·   Thrust/weight {N(Vessel.ThrustToWeight(Sim.CurrentBody.SurfaceGravity), "0.00")}"),
                TelemetryLine("hud.telemetry.motorFuelRate", Sim.MotorFuelRate * 1000.0),
                TelemetryLine("hud.telemetry.thermal", Sim.PeakTemperature),
                CrewText, AnchorMark(Vessel), PartSystemsText()),
            _ => Join(
                TutorialText, ChallengeText, CareerText,
                Sim.LastAtmosphericPass is { } last && last.Outcome == AtmosphericPassOutcome.Exited
                    ? T($"Pasada anterior: pico {N(last.PeakDynamicPressureKPa, "0.#")} kPa · {N(last.PeakDragAcceleration / MathUtil.G0, "0.##")} g",
                        $"Previous pass: peak {N(last.PeakDynamicPressureKPa, "0.#")} kPa · {N(last.PeakDragAcceleration / MathUtil.G0, "0.##")} g") : "",
                Burn is not null
                    ? TelemetryLine("hud.telemetry.pilot", BurnPhaseText(Burn.Phase), Burn.ExecutedDeltaV,
                        Burn.ExecutedDeltaV + Burn.RemainingDeltaV, Burn.AlignmentError * 180 / Math.PI) : "",
                TransferPilot is not null
                    ? TelemetryLine("hud.telemetry.transferPilot", TransferPilot.Target.DisplayName,
                        TransferPhaseText(TransferPilot.Phase)) : "",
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
        // Datos y Ayuda deben terminar antes del mando real, que puede ocupar
        // más de una fila en una ventana estrecha o con texto más largo.
        float bottom = GetNodeOrNull<FlightPilotControls>("FlightPilot")?.VisibleSpace?.Position.Y
            ?? viewport.Y;
        float height = Math.Min(content, Math.Max(0, Math.Min(bottom - y - 8, viewport.Y * .55f)));
        _flightInfo.Size = new Vector2(width, height);
    }
}
