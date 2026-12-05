using System;
using System.Globalization;
using System.Linq;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Hud
{
    internal enum MapHudView { Flight, Orbital, System }

    internal readonly record struct MapWarpChoice(bool Available, string Reason);
    private static readonly int[] MapWarpRates = { 1, 5, 25, 100 };
    private readonly Button[] _compactWarpButtons = new Button[MapWarpRates.Length];
    private Func<int, MapWarpChoice>? _readMapWarpChoice;
    private Label _compactWarpReason = null!;
    private Func<double?>? _readMapAlarm;
    private Button _mapAlarmButton = null!;
    private OptionButton _mapAlarmDelay = null!;
    private static readonly int[] MapAlarmMinutes = { 1, 5, 15, 60, 360 };


    private Func<(MapHudView View, double Clock, bool Physics)>? _mapPresentation;
    private Func<int, MapWarpChoice>? _readMapWarpStep;
    private Button _compactWarpDecrease = null!;
    private Button _compactWarpIncrease = null!;
    private Label _compactApsidesPlain = null!;
    private Control _compactMapControls = null!;
    private PanelContainer _compactMapReadout = null!;
    private PanelContainer _compactMapMenu = null!;
    private Label _compactMapAltitude = null!;
    private Label _compactMapFuel = null!;
    private Label _compactMapClock = null!;
    private Label _compactWarpMode = null!;
    private Label _compactMapStatus = null!;
    private Label _compactMapTarget = null!;
    private Label _compactMapApproach = null!;
    private Button _compactMapClose = null!;
    private Button _compactMapRealTime = null!;
    private Button _compactMapOptions = null!;
    private Button _compactMapSwitchView = null!;
    private Button _compactMapNextTarget = null!;
    private Button _compactMapClearTarget = null!;
    private Button _compactMapMore = null!;
    private Button _compactMapApsides = null!;
    private Func<bool>? _apsidesVisible;
    private bool _mapMenuOpen;
    private bool _mapDetailsOpen;
    private bool _mapHudActive;
    private HBoxContainer _flightMapEntry = null!;
    private Button _flightMapButton = null!;
    private Func<bool>? _canOpenFlightMap;

    internal void ConnectCompactMap(
        Func<(MapHudView View, double Clock, bool Physics)> readPresentation, Action close,
        Action realTime, Action switchView, Action nextTarget, Action clearTarget,
        Func<bool> apsidesVisible, Action toggleApsides, Func<int, MapWarpChoice> readWarpChoice,
        Action<int> selectWarp, Func<bool> hasProjectedTrace, Func<int, MapWarpChoice> readWarpStep,
        Action<int> selectWarpStep, Action openMap, Func<bool> canOpenMap,
        Func<double?> readAlarm, Action<double> setAlarm)
    {
        _hasProjectedTrace = hasProjectedTrace;
        _readMapWarpStep = readWarpStep;
        _mapPresentation = readPresentation;
        _apsidesVisible = apsidesVisible;
        _readMapWarpChoice = readWarpChoice;
        _readMapAlarm = readAlarm;
        _canOpenFlightMap = canOpenMap;
        _flightMapEntry = new HBoxContainer { Name = "FlightMapEntry", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_flightMapEntry);
        _flightMapButton = MapButton(_flightMapEntry, "FlightOpenMap", () =>
        {
            if (_canOpenFlightMap?.Invoke() == true) openMap();
        });
        _compactMapControls = new Control
        {
            Name = "CompactMapHud",
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        AddChild(_compactMapControls);

        _compactMapReadout = new PanelContainer
        {
            Name = "MapReadout", MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new Vector2(16, 12),
        };
        _compactMapReadout.AddThemeStyleboxOverride("panel", MapSurface(new Color(0.058f, 0.095f, 0.155f, 0.96f)));
        _compactMapControls.AddChild(_compactMapReadout);
        var readings = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        readings.AddThemeConstantOverride("separation", 6);
        _compactMapReadout.AddChild(readings);
        _compactMapAltitude = AddMapReading(readings, "MapAltitude", "map-altitude");
        _compactMapFuel = AddMapReading(readings, "MapFuel", "map-fuel");
        _compactWarpDecrease = MapStepButton(readings, "MapWarpDecrease", "−", () => selectWarpStep(-1));
        _compactMapClock = MapLabel("MapClock");
        _compactMapClock.AddThemeColorOverride("font_color", new Color(0.68f, 0.85f, 1f));
        _compactMapClock.HorizontalAlignment = HorizontalAlignment.Center;
        _compactMapClock.MouseFilter = Control.MouseFilterEnum.Pass;
        _compactMapClock.CustomMinimumSize = new Vector2(30, 0);
        readings.AddChild(_compactMapClock);
        _compactWarpIncrease = MapStepButton(readings, "MapWarpIncrease", "+", () => selectWarpStep(1));
        _compactWarpMode = MapLabel("MapWarpMode");
        _compactWarpMode.AddThemeFontSizeOverride("font_size", 11);
        readings.AddChild(_compactWarpMode);

        var actions = new VBoxContainer { Name = "MapActions", MouseFilter = Control.MouseFilterEnum.Ignore };
        actions.AddThemeConstantOverride("separation", 5);
        _compactMapControls.AddChild(actions);
        var bar = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.End, MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        bar.AddThemeConstantOverride("separation", 5);
        actions.AddChild(bar);
        _compactMapClose = MapButton(bar, "MapClose", close);
        _compactMapRealTime = MapButton(bar, "MapRealTime", realTime);
        _compactMapOptions = MapButton(bar, "MapOptions", () =>
        {
            _mapMenuOpen = !_mapMenuOpen;
            if (!_mapMenuOpen)
            {
                _mapDetailsOpen = false;
                CloseMapObjectives(keepMenu: false);
            }
        });
        _compactMapOptions.ToggleMode = true;

        _compactMapMenu = new PanelContainer { Name = "MapMenu" };
        _compactMapMenu.AddThemeStyleboxOverride("panel", MapSurface(new Color(0.076f, 0.119f, 0.19f, 0.98f)));
        actions.AddChild(_compactMapMenu);
        var detail = new VBoxContainer();
        detail.AddThemeConstantOverride("separation", 6);
        _compactMapMenu.AddChild(detail);
        var warp = new HBoxContainer { Name = "MapWarpRates" };
        warp.AddThemeConstantOverride("separation", 4);
        detail.AddChild(warp);
        for (int i = 0; i < MapWarpRates.Length; i++)
        {
            int rate = MapWarpRates[i];
            var button = MapButton(warp, "MapWarp" + rate, () => selectWarp(rate));
            button.Text = "×" + rate.ToString(CultureInfo.InvariantCulture);
            button.ToggleMode = true;
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _compactWarpButtons[i] = button;
        }
        _compactWarpReason = MapLabel("MapWarpReason");
        _compactWarpReason.AddThemeFontSizeOverride("font_size", 12);
        _compactWarpReason.AddThemeColorOverride("font_color", new Color(.73f, .8f, .89f));
        detail.AddChild(_compactWarpReason);
        var alarms = new HBoxContainer { Name = "MapAlarmControls" };
        detail.AddChild(alarms);
        _mapAlarmDelay = new OptionButton { Name = "MapAlarmDelay", FocusMode = Control.FocusModeEnum.Click };
        foreach (int minutes in MapAlarmMinutes) _mapAlarmDelay.AddItem(minutes + " min");
        _mapAlarmDelay.Select(1);
        alarms.AddChild(_mapAlarmDelay);
        _mapAlarmButton = MapButton(alarms, "MapAlarm", () =>
        {
            if (_readMapAlarm?.Invoke() is not null) setAlarm(0);
            else setAlarm(MapAlarmMinutes[_mapAlarmDelay.Selected] * 60.0);
        });
        _mapAlarmButton.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _compactMapTarget = MapLabel("MapTarget");
        detail.AddChild(_compactMapTarget);
        _compactMapApproach = MapLabel("MapApproach");
        _compactMapApproach.AddThemeFontSizeOverride("font_size", 12);
        _compactMapApproach.MouseFilter = Control.MouseFilterEnum.Pass;
        detail.AddChild(_compactMapApproach);
        InstallMapManeuverCard(detail);
        _compactMapSwitchView = MapButton(detail, "MapSwitchView", switchView);
        _compactMapNextTarget = MapButton(detail, "MapNextTarget", nextTarget);
        _compactMapClearTarget = MapButton(detail, "MapClearTarget", clearTarget);
        _compactMapApsides = MapButton(detail, "MapApsides", toggleApsides);
        _compactMapApsides.ToggleMode = true;
        _compactApsidesPlain = MapLabel("MapApsidesExplanation");
        _compactApsidesPlain.AddThemeFontSizeOverride("font_size", 12);
        _compactApsidesPlain.AddThemeColorOverride("font_color", new Color(.73f, .8f, .89f));
        detail.AddChild(_compactApsidesPlain);
        _compactMapMore = MapButton(detail, "MapMore", () => _mapDetailsOpen = !_mapDetailsOpen);
        _compactMapMore.ToggleMode = true;
        InstallMapObjectives(actions, detail);
        InstallMapWindows(actions, detail);

        _compactMapStatus = MapLabel("MapAlert");
        _compactMapStatus.AddThemeColorOverride("font_color", new Color(1f, 0.80f, 0.43f));
        _compactMapStatus.AddThemeColorOverride("font_outline_color", Colors.Black);
        _compactMapStatus.AddThemeConstantOverride("outline_size", 4);
        _compactMapControls.AddChild(_compactMapStatus);

        // Se coloca al final en una etapa diferida para medir los mínimos del tema
        // y no solaparlo con el área de los avisos o la bitácora.
        actions.Resized += () => PlaceCompactMapActions(actions);
        PlaceCompactMapActions(actions);
    }

    private void PlaceCompactMapActions(Control actions)
    {
        if (!IsInstanceValid(actions)) return;
        actions.Position = new Vector2(GetViewport().GetVisibleRect().Size.X - actions.Size.X - 12, 12);
    }

    private void RefreshCompactMap(Vector2 viewport)
    {
        if (_mapPresentation is null) return;
        var (view, clock, physics) = _mapPresentation();
        RefreshSystemExplorer(viewport, view == MapHudView.System, Localization.Current != Language.English);
        _mapHudActive = view != MapHudView.Flight;
        _compactMapControls.Visible = _mapHudActive;
        _flightMapEntry.Visible = !_mapHudActive && _canOpenFlightMap?.Invoke() == true;
        if (_flightMapEntry.Visible)
        {
            bool spanish = Localization.Current != Language.English;
            _flightMapButton.Text = spanish ? "Mapa" : "Map";
            _flightMapButton.TooltipText = spanish ? "Abrir el mapa orbital" : "Open the orbital map";
            _flightMapEntry.Position = new Vector2(viewport.X - _flightMapEntry.GetCombinedMinimumSize().X - 12, 12);
        }

        if (!_mapHudActive)
        {
            _mapMenuOpen = false;
            _mapDetailsOpen = false;
            CloseMapObjectives(keepMenu: false);
            CloseMapWindows();
        }

        bool full = !_mapHudActive || _mapDetailsOpen;
        _telemetry.Visible = _strip.Visible = _controls.Visible = full;
        if (!_mapHudActive) return;

        _compactMapMenu.Visible = _mapMenuOpen && !_objectivesOpen;
        PlaceCompactMapActions((Control)_compactMapClose.GetParent().GetParent());
        _compactMapOptions.SetPressedNoSignal(_mapMenuOpen);
        _compactMapMore.SetPressedNoSignal(_mapDetailsOpen);
        bool es = Localization.Current != Language.English;
        var culture = CultureInfo.GetCultureInfo(es ? "es-ES" : "en-US");
        static string Number(double value, CultureInfo format)
            => double.IsFinite(value) ? value.ToString("0.#", format) : "—";

        double alt = Sim.Altitude;
        double fuel = Vessel.FuelMass;
        _compactMapAltitude.Text = Math.Abs(alt) >= 1_000
            ? Number(alt / 1_000, culture) + " km"
            : Number(alt, culture) + " m";
        _compactMapAltitude.TooltipText = es ? "Altura sobre la superficie" : "Height above surface";
        _compactMapFuel.Text = fuel >= 0.1
            ? Number(fuel, culture) + " t" : Number(fuel * 1_000, culture) + " kg";
        _compactMapFuel.TooltipText = es ? "Masa de combustible" : "Fuel mass";
        _compactMapClock.Text = "×" + Number(clock, culture);
        _compactMapClock.TooltipText = es
            ? "Tiempo efectivo · " + (physics ? "Física" : "Rieles")
            : "Effective time · " + (physics ? "Physics" : "On rails");
        _compactWarpMode.Text = es ? (physics ? "Física" : "Rieles") : (physics ? "Physics" : "Rails");
        _compactWarpMode.AddThemeColorOverride("font_color", physics
            ? new Color(.73f, .8f, .89f) : new Color(.68f, .85f, 1f));
        RefreshWarpStep(_compactWarpDecrease, -1, es ? "Reducir velocidad del tiempo" : "Decrease time speed");
        RefreshWarpStep(_compactWarpIncrease, 1, es ? "Aumentar velocidad del tiempo" : "Increase time speed");

        _compactMapClose.Text = es ? "Cerrar mapa" : "Close map";
        _compactMapRealTime.Text = es ? "Tiempo real" : "Real time";
        _compactMapRealTime.TooltipText = es ? "Volver a ×1 sin reiniciar el vuelo" : "Return to ×1 without resetting the flight";
        _compactMapOptions.Text = es ? "⋯ Mapa" : "⋯ Map";
        _compactMapOptions.TooltipText = es ? "Mostrar las opciones del mapa" : "Show map options";

        if (_mapMenuOpen)
        {
            string reason = string.Empty;
            for (int i = 0; i < MapWarpRates.Length; i++)
            {
                var choice = _readMapWarpChoice!(MapWarpRates[i]);
                var button = _compactWarpButtons[i];
                button.Disabled = !choice.Available;
                button.SetPressedNoSignal(clock == MapWarpRates[i]);
                button.TooltipText = choice.Available
                    ? (es ? "Aceleración temporal " : "Time acceleration ") + button.Text
                    : choice.Reason;
                if (!choice.Available && reason.Length == 0) reason = choice.Reason;
            }
            _compactWarpReason.Text = reason;
            _compactWarpReason.Visible = reason.Length > 0;
            double? remainingAlarm = _readMapAlarm?.Invoke();
            _mapAlarmDelay.Disabled = remainingAlarm.HasValue;
            _mapAlarmDelay.TooltipText = es ? "Minutos de misión hasta la alarma" : "Mission minutes until alarm";
            _mapAlarmButton.Text = remainingAlarm is double remaining
                ? (es ? "Cancelar · " : "Cancel · ") + Number(Math.Max(0, remaining) / 60, culture) + " min"
                : es ? "Fijar alarma" : "Set alarm";
            _mapAlarmButton.TooltipText = es ? "La alarma vuelve a tiempo real. Sólo durante esta sesión."
                : "Alarm returns to real time. Current session only.";
            bool reference = view == MapHudView.System && _systemRenderer?.SystemReferenceChartActive == true;
            _compactMapTarget.Visible = !reference;
            _compactMapTarget.Text = Target is null ? (es ? "Sin destino" : "No destination")
                : FitText(_compactMapTarget, (es ? "Destino: " : "Destination: ") + Target.DisplayName, 225);
            var approach = view == MapHudView.Orbital && Target is not null ? _systemRenderer?.MapApproach() : null;
            _compactMapApproach.Visible = approach.HasValue;
            if (approach is { } estimate)
            {
                string distance = (estimate.Distance / 1000).ToString("0.#", culture);
                string wait = Math.Max(0, estimate.Time - Sim.Time).ToString("0", culture);
                _compactMapApproach.Text = es ? $"Mín. previsto ≈ {distance} km\nEn {wait} s · al centro"
                    : $"Predicted min ≈ {distance} km\nIn {wait} s · to center";
                _compactMapApproach.TooltipText = es
                    ? "Estimación muestreada hasta el final de la predicción, sin empuje, aire ni terreno. No garantiza encuentro seguro."
                    : "Sampled estimate through the prediction, without thrust, air or terrain. No safe encounter guaranteed.";
                if (estimate.ResolutionLimited)
                    _compactMapApproach.TooltipText += es ? " Resolución limitada." : " Resolution limited.";
                _compactMapApproach.AccessibilityName = _compactMapApproach.Text;
            }
            RefreshMapManeuverCard(view, es, culture);
            _compactMapSwitchView.Text = view == MapHudView.Orbital
                ? (es ? "Vista del sistema" : "System view")
                : (es ? "Mapa orbital" : "Orbital map");
            _compactMapNextTarget.Text = es ? "Siguiente destino" : "Next destination";
            _compactMapNextTarget.Visible = view == MapHudView.Orbital && Sim.World.Bodies.Any(body => body.Parent == Sim.CurrentBody);
            _compactMapClearTarget.Text = es ? "Quitar destino" : "Clear destination";
            _compactMapClearTarget.Visible = !reference && Target is not null;
            bool showApsides = _apsidesVisible?.Invoke() == true;
            _compactMapApsides.Visible = view == MapHudView.Orbital;
            _compactMapApsides.SetPressedNoSignal(showApsides);
            _compactMapApsides.Text = showApsides
                ? (es ? "Ocultar puntos orbitales" : "Hide orbital points")
                : (es ? "Mostrar puntos orbitales" : "Show orbital points");
            _compactMapApsides.TooltipText = es
                ? "Ap: punto más alto · Pe: punto más bajo"
                : "Ap: highest point · Pe: lowest point";
            var apsides = showApsides && view == MapHudView.Orbital
                ? WorldRenderer.MapApsides(Sim.CurrentOrbit, Sim.CurrentBody.Radius) : null;
            _compactApsidesPlain.Visible = apsides is not null;
            if (apsides is { } points)
                _compactApsidesPlain.Text = PlainMapApsides(points, es, culture);
            _compactMapMore.Text = _mapDetailsOpen
                ? (es ? "Ocultar datos y atajos" : "Hide data and shortcuts")
                : (es ? "Datos y atajos" : "Data and shortcuts");
        }

        string alert = string.Empty;
        if (!full)
        {
            if (Sim.Mode == FlightMode.Destroyed)
                alert = es ? "Nave destruida" : "Vessel destroyed";
            else if (Sim.PeakTemperature > 1)
            {
                double tolerance = Vessel.Parts.Where(p => p.Attached)
                    .Select(p => p.Definition.HeatTolerance).DefaultIfEmpty(400).Min();
                if (Sim.PeakTemperature > tolerance * 0.7)
                    alert = es ? "Temperatura crítica" : "Critical temperature";
            }
        }
        SetText(_compactMapStatus, alert, CameraColumnCap(viewport));
        _compactMapStatus.Visible = alert.Length > 0;
        _compactMapStatus.Position = new Vector2(18, _compactMapReadout.Position.Y + _compactMapReadout.GetMinimumSize().Y + 5);
        _telemetry.Position = new Vector2(18, _compactMapReadout.Position.Y + _compactMapReadout.GetMinimumSize().Y + StripPadding + 5);
        RefreshMapObjectives(view, viewport, es, full);
        RefreshMapWindows(view, viewport, es);
    }

    private static string PlainMapApsides(WorldRenderer.ApsisPair pair, bool es, CultureInfo culture)
    {
        string high = (pair.Ap.Altitude / 1_000.0).ToString("0.#", culture);
        string low = (pair.Pe.Altitude / 1_000.0).ToString("0.#", culture);
        return es
            ? $"Punto más alto (Ap): {high} km\nPunto más bajo (Pe): {low} km"
            : $"Highest point (Ap): {high} km\nLowest point (Pe): {low} km";
    }

    private void RefreshWarpStep(Button button, int direction, string action)
    {
        var choice = _readMapWarpStep!(direction);
        button.Disabled = !choice.Available;
        button.TooltipText = choice.Available ? action : choice.Reason;
    }

    private static Button MapStepButton(Container parent, string name, string text, Action handler)
    {
        var button = MapButton(parent, name, handler);
        button.Text = text;
        button.CustomMinimumSize = new Vector2(25, 24);
        button.AddThemeFontSizeOverride("font_size", 15);
        foreach (var (key, color) in new[]
        {
            ("normal", new Color(.077f, .13f, .22f)),
            ("hover", new Color(.12f, .23f, .36f)),
            ("pressed", new Color(.15f, .29f, .42f)),
            ("disabled", new Color(.058f, .095f, .155f)),
        })
        {
            var surface = MapSurface(color);
            surface.ContentMarginTop = surface.ContentMarginBottom = 2;
            surface.ContentMarginLeft = surface.ContentMarginRight = 5;
            button.AddThemeStyleboxOverride(key, surface);
        }
        return button;
    }

    internal void CopyMapLabelReservations(System.Collections.Generic.List<Rect2> destination)
    {
        if (!_mapHudActive) return;
        Add(_compactMapReadout);
        Add(_compactMapClose);
        Add(_compactMapRealTime);
        Add(_compactMapOptions);
        Add(_compactMapMenu);
        Add(_objectivesCard);
        Add(_mapWindowsCard);
        Add(_objectiveNotice);
        Add(_compactMapStatus);
        Add(_strip);
        if (_controls.Visible) destination.Add(new Rect2(_controls.Position, _controls.GetMinimumSize()));
        if (_message.Text.Length > 0) destination.Add(new Rect2(_message.Position, _message.GetMinimumSize()));
        if (LogOpen) destination.Add(new Rect2(_log.Position, _log.GetMinimumSize()));

        void Add(Control control)
        {
            if (control.IsVisibleInTree())
                destination.Add(control.GetGlobalRect());
        }
    }

    private static Label AddMapReading(Container row, string name, string icon)
    {
        var image = new TextureRect
        {
            Texture = GD.Load<Texture2D>($"res://Assets/UI/{icon}.svg"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(16, 16),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(image);
        var reading = MapLabel(name);
        reading.MouseFilter = Control.MouseFilterEnum.Pass;
        row.AddChild(reading);
        return reading;
    }

    private static Label MapLabel(string name)
    {
        var label = new Label { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 14);
        return label;
    }

    private static Button MapButton(Container parent, string name, Action handler)
    {
        var button = new Button
        {
            Name = name, CustomMinimumSize = new Vector2(0, 34),
            // Tab conserva la selección de destino de la vista original.
            FocusMode = Control.FocusModeEnum.None,
        };
        button.AddThemeFontSizeOverride("font_size", 14);
        button.AddThemeStyleboxOverride("normal", MapSurface(new Color(0.077f, 0.13f, 0.22f, 0.97f)));
        button.AddThemeStyleboxOverride("hover", MapSurface(new Color(0.12f, 0.23f, 0.36f)));
        button.AddThemeStyleboxOverride("pressed", MapSurface(new Color(0.15f, 0.29f, 0.42f)));
        button.Pressed += handler;
        parent.AddChild(button);
        return button;
    }

    private static StyleBoxFlat MapSurface(Color color)
    {
        var box = new StyleBoxFlat { BgColor = color, BorderColor = new Color(0.29f, 0.49f, 0.69f, 0.87f) };
        box.SetCornerRadiusAll(6);
        box.SetBorderWidthAll(1);
        box.ContentMarginLeft = box.ContentMarginRight = 9;
        box.ContentMarginTop = box.ContentMarginBottom = 5;
        return box;
    }
}
