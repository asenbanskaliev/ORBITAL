using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Ors.Core.Text;
using Ors.Core.Settings;

namespace Ors.Game;

// Sólo presenta el plan ya calculado y la traza ya dibujada; no crea ninguno.
internal partial class LunarPracticeMapCard : PanelContainer
{
    internal Label Proposal { get; private set; } = null!;
    internal Label Forecast { get; private set; } = null!;
    internal Func<ManoeuvreNode?> ReadPreviewNode { get; set; } = null!;
    internal Func<bool> CanBeginLunarPreview { get; set; } = () => true;
    internal Action<KeyAction> EditPreview { get; set; } = null!;
    internal Action PreviewNear { get; set; } = null!;
    internal Action<bool> EditFinePreview { get; set; } = null!;
    internal Button PreviewBegin { get; private set; } = null!;
    internal Button PreviewLess { get; private set; } = null!;
    internal Button PreviewMore { get; private set; } = null!;
    internal Button PreviewClear { get; private set; } = null!;
    internal Button PreviewNearby { get; private set; } = null!;
    internal Button PreviewFine { get; private set; } = null!;
    internal Button PreviewFly { get; private set; } = null!;
    internal Button PreviewConfirm { get; private set; } = null!;
    internal Action<FlightSimulator, ManoeuvreNode> FlyLunarPreview { get; set; } = null!;
    internal Action<bool> MoveLunarMoment { get; set; } = static _ => { };
    internal Button PreviewLater { get; private set; } = null!;
    internal Button PreviewSooner { get; private set; } = null!;
    private bool _canShiftMoment;
    private HBoxContainer _departureRow = null!;
    private ManoeuvreNode? _entryPreview;
    private ManoeuvreNode? _confirmedPreview;
    private bool _finePreview;
    private HBoxContainer _previewRow = null!;
    private FlightSimulator? _previewFlight;
    private ManoeuvreNode? _lunarForecastNode;
    private IReadOnlyList<PredictedSegment>? _lunarForecast;
    internal Func<FlightSimulator?> ReadFlight { get; set; } = null!;
    internal Action IncreaseTime { get; set; } = null!;
    internal Label Clock { get; private set; } = null!;
    internal Button AdvanceTime { get; private set; } = null!;
    private FlightSimulator? _pressClockFlight;
    internal Button RealTime { get; private set; } = null!;
    private Label _header = null!;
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
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4,
            ContentMarginLeft = 9,
            ContentMarginRight = 9,
            ContentMarginTop = 7,
            ContentMarginBottom = 8,
        };
        AddThemeStyleboxOverride("panel", style);
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 4);
        AddChild(col);
        _header = Line(col, new Color(0.72f, 0.87f, 1));
        Proposal = Line(col, new Color(1, 0.84f, 0.59f));
        Forecast = Line(col, new Color(0.71f, 0.97f, 1));
        Forecast.AddThemeConstantOverride("line_spacing", 0);
        Clock = Line(col, new Color(0.82f, 0.91f, 1));
        Clock.AutowrapMode = TextServer.AutowrapMode.Off;
        var clockActions = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore };
        col.AddChild(clockActions);
        AdvanceTime = ClockButton("PracticeAdvanceTime");
        AdvanceTime.ButtonDown += () => _pressClockFlight = ReadFlight();
        AdvanceTime.Pressed += () =>
        {
            var flight = ReadFlight();
            if (flight is not null && ReferenceEquals(flight, _pressClockFlight))
                IncreaseTime();
            _pressClockFlight = null;
        };
        clockActions.AddChild(AdvanceTime);
        RealTime = ClockButton("PracticeRealTime");
        clockActions.AddChild(RealTime);
        _previewRow = new HBoxContainer { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        col.AddChild(_previewRow);
        PreviewBegin = PreviewButton("PreviewBegin", () => EditPreview(KeyAction.NodeCreate));
        PreviewLess = PreviewButton("PreviewLess", () => Dial(false));
        PreviewMore = PreviewButton("PreviewMore", () => Dial(true));
        PreviewFine = PreviewButton("PreviewFine", () => _finePreview = !_finePreview);
        PreviewFine.ToggleMode = true;
        PreviewNearby = PreviewButton("PreviewNearby", () =>
        {
            _finePreview = false;
            PreviewNear();
        });
        PreviewClear = PreviewButton("PreviewClear", () =>
        {
            EditPreview(KeyAction.NodeClear);
            _previewFlight = null;
            _finePreview = false;
        });
        _departureRow = new HBoxContainer { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        col.AddChild(_departureRow);
        PreviewSooner = ClockButton("PreviewSooner");
        PreviewLater = ClockButton("PreviewLater");
        PreviewSooner.Pressed += () => MoveLunarMoment(false);
        PreviewLater.Pressed += () => MoveLunarMoment(true);
        _departureRow.AddChild(PreviewSooner);
        _departureRow.AddChild(PreviewLater);
        PreviewFly = ClockButton("PreviewFly");
        PreviewConfirm = ClockButton("PreviewConfirm");
        _departureRow.AddChild(PreviewFly);
        _departureRow.AddChild(PreviewConfirm);
        PreviewFly.Pressed += () =>
        {
            if (ReadFlight() is { } flight && ReferenceEquals(flight, _previewFlight)
                && _entryPreview is { } candidate && ReferenceEquals(candidate, ReadPreviewNode()))
                _confirmedPreview = ReferenceEquals(candidate, _confirmedPreview) ? null : candidate;
        };
        (FlightSimulator Flight, ManoeuvreNode Node)? pressed = null;
        PreviewConfirm.ButtonDown += () =>
            pressed = ReadFlight() is { } flight && _confirmedPreview is { } node ? (flight, node) : null;
        PreviewConfirm.Pressed += () =>
        {
            if (pressed is { } selected && ReferenceEquals(selected.Flight, _previewFlight)
                && ReferenceEquals(selected.Node, _confirmedPreview) && ReferenceEquals(selected.Node, _entryPreview)
                && ReferenceEquals(selected.Node, ReadPreviewNode()))
            {
                _confirmedPreview = null;
                FlyLunarPreview(selected.Flight, selected.Node);
            }
            pressed = null;
        };
    }

    internal bool IsLunarEntryPreview(FlightSimulator flight, ManoeuvreNode node)
        => ReferenceEquals(flight, _previewFlight) && ReferenceEquals(node, _entryPreview)
            && ReferenceEquals(node, ReadPreviewNode()) && node.Time > flight.Time;

    private void RefreshDepartureButtons()
    {
        if (!ReferenceEquals(_confirmedPreview, _entryPreview))
            _confirmedPreview = null;
        _departureRow.Visible = _canShiftMoment || _entryPreview is not null;
        PreviewFly.Visible = _entryPreview is not null;
        PreviewSooner.Visible = PreviewLater.Visible = _canShiftMoment && _confirmedPreview is null;
        PreviewSooner.Text = Text("Nodo −", "Node −");
        PreviewLater.Text = Text("Nodo +", "Node +");
        PreviewSooner.TooltipText = Text("Adelantar el momento del nodo; no aplica empuje.", "Move the node earlier; does not apply thrust.");
        PreviewLater.TooltipText = Text("Retrasar el momento del nodo; no aplica empuje.", "Move the node later; does not apply thrust.");
        PreviewFly.Text = _confirmedPreview is null ? Text("Preparar", "Prepare") : Text("Cancelar", "Cancel");
        PreviewFly.TooltipText = Text("Preparar la maniobra de esta vista previa.", "Prepare the manoeuvre in this preview.");
        PreviewConfirm.Visible = _confirmedPreview is not null;
        PreviewConfirm.Text = Text("Ejecutar maniobra", "Execute manoeuvre");
        PreviewConfirm.TooltipText = Text("Activa el piloto para este nodo; el pronóstico no garantiza la reentrada.",
            "Starts the pilot for this node; the forecast does not guarantee re-entry.");
    }

    private void Dial(bool increase)
    {
        if (_finePreview)
            EditFinePreview(increase);
        else
            EditPreview(increase ? KeyAction.NodeProgradeUp : KeyAction.NodeProgradeDown);
    }

    private Button PreviewButton(string name, Action action)
    {
        Button button = ClockButton(name);
        FlightSimulator? pressed = null;
        button.ButtonDown += () => pressed = ReadFlight();
        button.Pressed += () =>
        {
            if (ReadFlight() is { } flight && ReferenceEquals(flight, pressed))
            {
                _previewFlight = flight;
                action();
            }
            pressed = null;
        };
        _previewRow.AddChild(button);
        return button;
    }

    internal static bool CanPreview(FlightSimulator flight, bool orbitalMap)
        => orbitalMap && (flight.Mode is FlightMode.Physics or FlightMode.OnRails)
           && flight.AltitudeAboveSeaLevel > flight.CurrentBody.AtmosphereHeight
           && (flight.CurrentBody.CodeName == "Earth" && flight.CurrentOrbit is not null
               || flight.CurrentBody.CodeName == "Moon" && flight.CurrentOrbit is { IsClosed: true });

    private bool RefreshPreview(FlightSimulator flight, bool orbitalMap, IReadOnlyList<PredictedSegment>? actualPath)
    {
        _entryPreview = null;
        _canShiftMoment = false;
        _previewRow.Visible = CanPreview(flight, orbitalMap);
        if (!_previewRow.Visible)
        {
            _previewFlight = null;
            _finePreview = false;
            _lunarForecastNode = null;
            _lunarForecast = null;
            RefreshDepartureButtons();
            return false;
        }

        bool editing = ReferenceEquals(flight, _previewFlight);
        ManoeuvreNode? node = editing ? ReadPreviewNode() : null;
        if (node is null)
        {
            _previewFlight = null;
            _finePreview = false;
            editing = false;
            _lunarForecastNode = null;
            _lunarForecast = null;
        }
        bool lunar = flight.CurrentBody.CodeName == "Moon";
        PreviewBegin.Visible = !editing;
        PreviewBegin.Disabled = lunar && !CanBeginLunarPreview();
        PreviewBegin.TooltipText = PreviewBegin.Disabled
            ? Text("Ya hay un nodo. Bórralo antes de abrir la vista previa.", "A node already exists. Clear it before opening the preview.")
            : "";
        PreviewLess.Visible = PreviewMore.Visible = PreviewClear.Visible = PreviewFine.Visible = editing;
        PreviewFine.Text = Text("Fino", "Fine");
        PreviewFine.SetPressedNoSignal(_finePreview);
        PreviewNearby.Visible = false;
        PreviewNearby.Text = Text("Vista previa próxima", "Near-term preview");
        PreviewBegin.Text = lunar ? Text("Vista previa de regreso", "Preview return")
            : Text("Vista previa del nodo", "Preview manoeuvre");
        PreviewLess.Text = _finePreview ? Text("− Fino", "− Fine") : Text("− Ajuste", "− Adjust");
        PreviewMore.Text = _finePreview ? Text("+ Fino", "+ Fine") : Text("+ Ajuste", "+ Adjust");
        PreviewClear.Text = Text("Borrar", "Clear");
        if (!editing || node is null || flight.CurrentOrbit is not { } current)
        {
            RefreshDepartureButtons();
            return false;
        }

        if (lunar)
        {
            _canShiftMoment = node.ReferenceOrbit.IsClosed;
            RefreshLunarPreview(flight, node, actualPath);
            RefreshDepartureButtons();
            return true;
        }
        RefreshDepartureButtons();

        double radius = flight.CurrentBody.Radius;
        double band = flight.CurrentBody.AtmosphereHeight;
        string actual = Classify(current.Periapsis - radius, band);
        string proposed = node.ResultingOrbit is { } result
            ? Classify(result.Periapsis - radius, band)
            : Text("sin traza válida", "no valid path");
        Proposal.Text = Text($"ACTUAL · {actual}\nPROPUESTA · {proposed}",
            $"CURRENT · {actual}\nPROPOSED · {proposed}");

        double next = current.NextTimeAtTrueAnomaly(flight.Time, 0);
        bool late = double.IsFinite(next) && node.Time >= next;
        bool expired = node.Time <= flight.Time;
        PreviewNearby.Visible = (late || expired) && flight.Time + Main.NodePreviewLead < next;
        if (PreviewNearby.Visible)
            PreviewLess.Visible = PreviewMore.Visible = PreviewFine.Visible = false;
        Forecast.Text = expired
            ? Text("Nodo vencido. Es sólo una vista previa.", "Node expired. Preview only.")
            : !double.IsFinite(next)
                ? Text("Vista previa · momento del paso sin verificar.", "Preview · time of pass unverified.")
                : late
                    ? Text("Nodo después de este paso; no lo cambia.", "Node is after this pass; it won't change it.")
                    : node.ResultingOrbit is { } preview
                        ? preview.Periapsis <= radius
                            ? Text("Vista previa · pasa por debajo.", "Preview · passes below reference.")
                            : Trend(current.Periapsis - radius, preview.Periapsis - radius, band)
                        : Text("Vista previa · sin traza válida.", "Preview · no valid path.");
        return true;
    }

    private void RefreshLunarPreview(FlightSimulator flight, ManoeuvreNode node, IReadOnlyList<PredictedSegment>? actualPath)
    {
        var moon = flight.CurrentBody;
        bool expired = node.Time <= flight.Time;
        // The ordinary map predictor reads only the edited node's hypothetical orbit.
        // Cache by immutable node: this displays a result, never a search or a flight command.
        if (!ReferenceEquals(node, _lunarForecastNode))
        {
            _lunarForecastNode = node;
            _lunarForecast = node.ResultingOrbit is { } result && !expired
                ? TrajectoryPredictor.Predict(flight.World, moon, result.Origin, maxSegments: 2)
                : null;
        }

        string actual = NextBody(actualPath, moon, flight.Time, current: true);
        string proposed = expired
            ? Text("nodo vencido", "node expired")
            : NextBody(_lunarForecast, moon, node.Time, current: false);
        Proposal.Text = Text($"ACTUAL · {actual}\nPROPUESTA · {proposed}",
            $"CURRENT · {actual}\nPROPOSED · {proposed}");
        Forecast.Text = Text("Sólo vista previa. No cambia el vuelo.", "Preview only. Does not change the flight.");
        if (!expired && ValidPath(_lunarForecast, moon, node.Time, current: false)
            && NextTransition(_lunarForecast!) is { CodeName: "Earth" } earth && ReferenceEquals(earth, moon.Parent))
        {
            // Cruzar a la región terrestre no significa entrar en su atmósfera.
            // Es un dato del tramo previsto, nunca una orden ni una garantía de contacto.
            var approach = _lunarForecast![1];
            double periTime = approach.Orbit.NextTimeAtTrueAnomaly(approach.StartTime, 0);
            double clearance = approach.Orbit.Periapsis - earth.Radius;
            bool known = double.IsFinite(periTime) && double.IsFinite(clearance)
                && periTime >= approach.StartTime && periTime <= approach.EndTime
                && double.IsFinite(earth.AtmosphereHeight) && earth.AtmosphereHeight > 0;
            string periapsis = known
                ? $"{(clearance / 1000).ToString("0.#", CultureInfo.CurrentCulture)} km"
                : Text("sin lectura", "no reading");
            string status = known ? Classify(clearance, earth.AtmosphereHeight) : "";
            Forecast.Text += "\n" + Text($"Periapsis en Tierra: {periapsis}", $"Earth periapsis: {periapsis}");
            if (known)
            {
                Forecast.Text += " · " + status;
                if (clearance > 0 && clearance < earth.AtmosphereHeight)
                    _entryPreview = node;
            }
        }
    }

    internal ManoeuvreNode? ReadLunarFlightReference(FlightSimulator flight)
    {
        if (!ReferenceEquals(flight, _previewFlight) || flight.CurrentBody.CodeName != "Moon"
            || ReadPreviewNode() is not { } node || !ReferenceEquals(node, _lunarForecastNode)
            || !double.IsFinite(node.Time))
            return null;

        var moon = flight.CurrentBody;
        var next = ValidPath(_lunarForecast, moon, node.Time, current: false) ? NextTransition(_lunarForecast!) : null;
        return next?.CodeName == "Earth" && ReferenceEquals(next, moon.Parent) ? node : null;
    }

    private static string NextBody(IReadOnlyList<PredictedSegment>? path, CelestialBody from, double time, bool current)
    {
        if (!ValidPath(path, from, time, current))
            return Text("sin traza válida", "no valid path");
        return NextTransition(path!) is { } next
            ? Text($"Sigue hacia {BodyName(next)}", $"Continues to {BodyName(next)}")
            : Text("sin cruce previsto", "no crossing predicted");
    }

    private static bool ValidPath(IReadOnlyList<PredictedSegment>? path, CelestialBody from, double time, bool current)
        => path is { Count: > 0 } && ReferenceEquals(path[0].Body, from)
            && double.IsFinite(path[0].StartTime) && Math.Abs(path[0].StartTime - time) <= 2.5
            && (!current || path[0].EndTime > time);

    private static CelestialBody? NextTransition(IReadOnlyList<PredictedSegment> path)
    {
        var first = path[0];
        return path.Count >= 2 && first.NextBody is { } next && ReferenceEquals(next, path[1].Body)
            && double.IsFinite(first.EndTime) && Math.Abs(first.EndTime - path[1].StartTime) < 0.1
            ? next : null;
    }

    private static string Trend(double actual, double proposed, double band)
    {
        if (!double.IsFinite(actual) || !double.IsFinite(proposed))
            return Text("Vista previa · sin comparación.", "Preview · no comparison.");
        static double Distance(double height, double limit) => Math.Max(0, Math.Max(-height, height - limit));
        double change = Distance(proposed, band) - Distance(actual, band);
        return change < -100 ? Text("Vista previa · más cerca de la banda.", "Preview · closer to the band.")
            : change > 100 ? Text("Vista previa · más lejos de la banda.", "Preview · farther from the band.")
            : Text("Vista previa · sin cambio visible.", "Preview · no visible difference.");
    }

    private static string Classify(double periapsis, double band) => !double.IsFinite(periapsis)
        ? Text("sin lectura", "no reading")
        : periapsis <= 0 ? Text("bajo el nivel de referencia", "below reference level")
        : periapsis >= band ? Text("fuera de la atmósfera", "outside the atmosphere")
        : Text("dentro de la atmósfera", "within the atmosphere");

    internal void CancelAdvancePress()
    {
        _pressClockFlight = null;
        _confirmedPreview = null;
    }

    private static Button ClockButton(string name) => new Button
        {
            Name = name,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            FocusMode = FocusModeEnum.None,
            MouseFilter = MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
            CustomMinimumSize = new Vector2(0, 30),
        };

    private static Label Line(Container parent, Color ink)
    {
        var label = new Label
        {
            MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        label.AddThemeColorOverride("font_color", ink);
        label.AddThemeFontSizeOverride("font_size", 14);
        parent.AddChild(label);
        return label;
    }

    private static string RateText(TimeWarpController clock)
    {
        string rate = clock.Speed.ToString("0.###", CultureInfo.CurrentCulture);
        return "×" + rate + (clock.IsPhysicsMode ? string.Empty : Text(" (rieles)", " (rails)"));
    }

    private static string BodyName(CelestialBody body) => body.CodeName switch
    {
        "Earth" => Text("Tierra", "Earth"),
        "Moon" => Text("Luna", "Moon"),
        _ => body.DisplayName,
    };

    internal void Refresh(FlightSimulator flight, CelestialBody? target, TransferPlan? plan,
        IReadOnlyList<PredictedSegment>? path, bool pathShown, TimeWarpController requested)
    {
        _header.Text = Text("PRÁCTICA LUNAR · MAPA", "LUNAR PRACTICE · MAP");
        RealTime.Text = Text("Tiempo real  ×1", "Real time  ×1");
        AdvanceTime.Text = Text("Avanzar tiempo", "Speed up time");
        AdvanceTime.Disabled = requested.Index >= requested.MaxIndex;
        if (AdvanceTime.Disabled)
            _pressClockFlight = null;
        string selected = RateText(requested);
        string applied = RateText(flight.Warp);
        string limit = AdvanceTime.Disabled ? Text(" · límite", " · limit") : string.Empty;
        Clock.Text = Text($"Ritmo elegido: {selected}{limit}\nRitmo aplicado: {applied}",
            $"Selected rate: {selected}{limit}\nApplied rate: {applied}");

        if (RefreshPreview(flight, pathShown, path))
            return;

        var current = flight.CurrentBody;
        var moving = flight.Mode is FlightMode.Physics or FlightMode.OnRails;
        bool orbit = moving && flight.CurrentOrbit is { IsClosed: true } conic
            && conic.Periapsis > current.Radius + Math.Max(0, current.AtmosphereHeight);
        if (target is not null && ReferenceEquals(target.Parent, current) && plan is not null && orbit)
            Proposal.Text = Text($"PROPUESTA · {BodyName(target)}\nDisponible. No es el rumbo actual.",
                $"PROPOSAL · {BodyName(target)}\nAvailable. Not the current path.");
        else if (current.CodeName == "Moon")
            Proposal.Text = Text("SIN PROPUESTA A TIERRA", "NO EARTH PROPOSAL");
        else if (!orbit)
            Proposal.Text = LunarPracticeGuide.HelpVisible
                ? Text("SIN PROPUESTA\nPrimero alcanza una órbita segura.", "NO PROPOSAL\nReach a safe orbit first.")
                : Text("SIN PROPUESTA", "NO PROPOSAL");
        else if (target is null)
            Proposal.Text = LunarPracticeGuide.HelpVisible
                ? Text("SIN PROPUESTA\nElige Luna y pulsa Fijar destino.", "NO PROPOSAL\nPick the Moon and select Set target.")
                : Text("SIN PROPUESTA", "NO PROPOSAL");
        else
            Proposal.Text = Text("SIN PROPUESTA\nEl planificador no ofrece una ruta.",
                "NO PROPOSAL\nThe planner has no route.");

        if (!pathShown)
        {
            Forecast.Text = Text("PRONÓSTICO · Vista orbital no mostrada.", "FORECAST · Orbital view not shown.");
            return;
        }
        if (!moving)
        {
            Forecast.Text = Text("PRONÓSTICO · No disponible en superficie.",
                "FORECAST · Unavailable on the surface.");
            return;
        }
        if (path is not { Count: > 0 } || !ReferenceEquals(path[0].Body, current)
            || !double.IsFinite(path[0].StartTime) || Math.Abs(path[0].StartTime - flight.Time) > 2.5)
        {
            Forecast.Text = Text("PRONÓSTICO · Esperando la traza actual.",
                "FORECAST · Waiting for current path.");
            return;
        }
        var routeBody = current.CodeName == "Moon" ? current.Parent : target
            ?? flight.World.Bodies.FirstOrDefault(body => body.Parent == current && body.CodeName == "Moon");
        if (routeBody is not null)
        {
            for (int i = 1; i < path.Count; i++)
            {
                var before = path[i - 1];
                var next = path[i];
                double eta = next.StartTime - flight.Time;
                if (!ReferenceEquals(next.Body, routeBody) || !ReferenceEquals(before.NextBody, next.Body)
                    || !double.IsFinite(before.EndTime) || Math.Abs(before.EndTime - next.StartTime) > 0.1
                    || !double.IsFinite(eta) || eta <= 0 || eta > 1e7)
                    continue;
                int minutes = (int)Math.Ceiling(eta / 60);
                string time = minutes < 60 ? $"{minutes} min" : $"{minutes / 60} h {minutes % 60:00} min";
                bool escape = ReferenceEquals(current.Parent, routeBody);
                if (escape && current.CodeName == "Moon")
                {
                    bool shield = flight.Vessel.Parts.Any(part => part.Attached
                        && part.Definition.Id.StartsWith("heat_shield_", StringComparison.Ordinal));
                    bool parachutes = flight.Vessel.Parts.Any(part => part.Attached && part.Definition.HasParachute);
                    string equipment = shield && parachutes
                        ? Text("Escudo y paracaídas unidos.", "Shield and chutes attached.")
                        : !shield && !parachutes
                            ? Text("Faltan escudo y paracaídas.", "Missing shield and chutes.")
                            : !shield
                                ? Text("Falta escudo unido.", "No shield attached.")
                                : Text("Faltan paracaídas unidos.", "No chutes attached.");
                    Proposal.Text = Text("SIN PROPUESTA A TIERRA", "NO EARTH PROPOSAL") + "\n" + equipment;
                }
                Forecast.Text = escape
                    ? Text($"PRONÓSTICO · Escape a {BodyName(next.Body)}\nEn {time} (reloj de vuelo).",
                        $"FORECAST · Escape to {BodyName(next.Body)}\nIn {time} (flight time).")
                    : Text($"PRONÓSTICO · Encuentro con {BodyName(next.Body)}\nEn {time} (reloj de vuelo).",
                        $"FORECAST · Encounter with {BodyName(next.Body)}\nIn {time} (flight time).");
                return;
            }
        }
        if (current.CodeName == "Moon" && routeBody?.CodeName == "Earth")
        {
            // Reusa la segunda fila de propuesta: la tarjeta ya comparte el
            // lateral con el selector de destinos en 720p.
            if (LunarPracticeGuide.HelpVisible)
                Proposal.Text += orbit
                    ? Text("\nAbre la vista previa de regreso.", "\nOpen the return preview.")
                    : Text("\nVuelve al vuelo a tiempo real.", "\nReturn to flight at real time.");
            Forecast.Text = Text("PRONÓSTICO · Sin cruce.", "FORECAST · No crossing.");
        }
        else if (target is not null)
        {
            // La explicación ocupa el espacio de la segunda línea de propuesta
            // en pantallas pequeñas; mantiene claro que el plan no se aplica.
            if (ReferenceEquals(target.Parent, current) && plan is not null && orbit)
                Proposal.Text = Text($"PROPUESTA · {BodyName(target)} (no aplicada)",
                    $"PROPOSAL · {BodyName(target)} (not applied)");
            Forecast.Text = Text($"No se prevé un encuentro con {BodyName(target)} en el tramo mostrado.\nLíneas cruzadas ≠ encuentro.",
                $"No encounter with {BodyName(target)} is predicted on the shown segment.\nCrossed lines ≠ encounter.");
        }
        else
            Forecast.Text = Text("PRONÓSTICO · Sin cruce en la traza actual.",
                "FORECAST · No crossing on current path.");
    }
}
