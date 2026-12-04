using System;
using System.Collections.Generic;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Orbital;
using Ors.Core.Text;
using Ors.Core.Settings;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>Lista accesible del mapa local; seleccionar una fila sólo inspecciona el cuerpo.</summary>
public partial class MapBrowser : CanvasLayer
{
    internal Func<(FlightSimulator Sim, bool MapOpen, bool SystemView, bool Allowed, CelestialBody? Target)> ReadState { get; set; } = null!;
    internal Func<(TransferPlan? Plan, IReadOnlyList<PredictedSegment>? Forecast)> ReadPractice { get; set; } = null!;
    internal Func<TimeWarpController> ReadRequestedClock { get; set; } = null!;
    internal Action IncreaseTime { get; set; } = null!;
    internal Action ResetTime { get; set; } = null!;
    internal Func<ManoeuvreNode?> ReadPreviewNode { get; set; } = null!;
    internal Action<KeyAction> EditPreview { get; set; } = null!;
    internal Action PreviewNear { get; set; } = null!;
    internal LunarPracticeMapCard PracticeCard { get; private set; } = null!;
    internal Func<PracticeStageOffer?> ReadPracticeStage { get; set; } = null!;
    internal Action<PracticeStageOffer> PracticeSeparate { get; set; } = null!;
    internal PracticeEarthApproachPanel EarthApproach { get; private set; } = null!;
    internal PracticeLunarDeparturePanel LunarDeparture { get; private set; } = null!;
    internal PracticeStageControls StageControls { get; private set; } = null!;
    internal Func<FlightSimulator?> ReadPracticeParachutes { get; set; } = null!;
    internal Action<FlightSimulator> PracticeDeployParachutes { get; set; } = null!;
    internal PracticeParachuteControls Parachutes { get; private set; } = null!;
    internal Func<bool> CanPracticeManual { get; set; } = null!;
    internal PracticeManualControls ManualControls { get; private set; } = null!;
    internal Func<bool> CanPracticeLiftoff { get; set; } = null!;
    internal Action PracticeLiftoff { get; set; } = null!;
    internal Action ShowGuideSaveFailure { get; set; } = static () => { };
    internal Button GuideButton { get; private set; } = null!;
    internal Func<string?> ReadPracticeAscent { get; set; } = () => null;
    internal Action PracticeAscent { get; set; } = static () => { };
    internal Button PracticeAscentButton { get; private set; } = null!;
    internal Button LiftoffButton { get; private set; } = null!;
    internal Action ToggleMap { get; set; } = null!;
    internal Action ToggleSystemView { get; set; } = null!;
    internal Action<CelestialBody?> SetTarget { get; set; } = null!;

    private Control _root = null!;
    private PanelContainer _panel = null!;
    private VBoxContainer _rows = null!;
    private MapStrokeLegend _routeLegend = null!;
    internal MapStrokeLegend RouteLegend => _routeLegend;
    private Label _header = null!;
    private Label _details = null!;
    private Label _target = null!;
    private Label _reason = null!;
    private CelestialBody? _inspected;
    private CelestialBody? _current;
    private CelestialBody? _shownTarget;
    private Language? _language;
    private bool _systemView;
    private bool _visibleMap;
    private readonly Dictionary<CelestialBody, Button> _buttons = new();

    internal Button ToggleButton { get; private set; } = null!;
    internal Button SystemButton { get; private set; } = null!;
    internal Button SetButton { get; private set; } = null!;
    internal Button ClearButton { get; private set; } = null!;
    internal Control Surface => _panel;
    internal CelestialBody? Inspected => _inspected;
    internal string ReasonText => _reason.Text;
    internal Button BodyButton(CelestialBody body) => _buttons[body];

    internal bool ContainsControlsAt(Vector2 point)
        => (ToggleButton.IsVisibleInTree() && ToggleButton.GetGlobalRect().HasPoint(point))
        || (GuideButton.IsVisibleInTree() && GuideButton.GetGlobalRect().HasPoint(point))
        || (_panel.IsVisibleInTree() && _panel.GetGlobalRect().HasPoint(point));

    internal void TryInspect(CelestialBody body)
    {
        var state = ReadState();
        if (!state.Allowed || !state.MapOpen || !_buttons.ContainsKey(body))
            return;

        _inspected = body;
        UpdateText(state.Target);
    }

    public override void _Ready()
    {
        Layer = 4;
        _root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_root);
        _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(column);
        column.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        column.OffsetLeft = -312;
        column.OffsetRight = -12;
        column.OffsetTop = 12;

        var top = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(top);
        ToggleButton = ButtonFor(ToggleMap);
        ToggleButton.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        top.AddChild(ToggleButton);
        GuideButton = ButtonFor(() =>
        {
            if (ReadState().Allowed && !LunarPracticeGuide.ToggleHelp())
                ShowGuideSaveFailure();
        });
        GuideButton.Name = "FlightGuideToggle";
        top.AddChild(GuideButton);
        LiftoffButton = ButtonFor(PracticeLiftoff);
        LiftoffButton.Name = "LunarPracticeLiftoff";
        LiftoffButton.Visible = false;
        LiftoffButton.CustomMinimumSize = new Vector2(0, 34);
        LiftoffButton.AddThemeColorOverride("font_color", new Color(0.73f, 0.96f, 1));
        column.AddChild(LiftoffButton);
        PracticeAscentButton = ButtonFor(PracticeAscent);
        PracticeAscentButton.Name = "LunarPracticeAscent";
        PracticeAscentButton.Visible = false;
        column.AddChild(PracticeAscentButton);
        ManualControls = new PracticeManualControls
        {
            Visible = false,
            Allowed = CanPracticeManual,
            ReadThrust = () => ReadState().Sim.Throttle,
            ReadTurn = () =>
            {
                FlightSimulator flight = ReadState().Sim;
                return (flight.TurnAxis, flight.RigidBody.AngularVelocity);
            },
        };
        column.AddChild(ManualControls);
        Parachutes = new PracticeParachuteControls
        {
            Visible = false,
            ReadFlight = ReadPracticeParachutes,
            Deploy = PracticeDeployParachutes,
        };
        column.AddChild(Parachutes);
        StageControls = new PracticeStageControls { Visible = false, ReadOffer = ReadPracticeStage, Separate = PracticeSeparate };
        column.AddChild(StageControls);
        EarthApproach = new PracticeEarthApproachPanel { Visible = false };
        column.AddChild(EarthApproach);
        LunarDeparture = new PracticeLunarDeparturePanel { Visible = false };
        column.AddChild(LunarDeparture);
        _panel = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
        };
        column.AddChild(_panel);
        var margin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        margin.AddThemeConstantOverride("margin_left", 9);
        margin.AddThemeConstantOverride("margin_right", 9);
        margin.AddThemeConstantOverride("margin_top", 6);
        margin.AddThemeConstantOverride("margin_bottom", 8);
        _panel.AddChild(margin);
        var content = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        margin.AddChild(content);

        _header = Readout(content);
        _routeLegend = new MapStrokeLegend();
        content.AddChild(_routeLegend);
        var mapViews = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        content.AddChild(mapViews);
        SystemButton = ButtonFor(ToggleSystemView);
        SystemButton.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        mapViews.AddChild(SystemButton);
        InstallDestinationCatalog(mapViews);
        var scroller = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            CustomMinimumSize = new Vector2(0, 108),
            MouseFilter = Control.MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
        };
        ContentScroll = scroller;
        content.AddChild(scroller);
        _rows = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        scroller.AddChild(_rows);
        _details = Readout(content);
        _target = Readout(content);
        _reason = Readout(content);

        SetButton = ButtonFor(() =>
        {
            if (!CatalogOpen && _inspected is CelestialBody body)
                SetTarget(body);
        });
        ClearButton = ButtonFor(() => { if (!CatalogOpen) SetTarget(null); });
        content.AddChild(SetButton);
        content.AddChild(ClearButton);
        PracticeCard = new LunarPracticeMapCard { Visible = false };
        content.AddChild(PracticeCard);
        PracticeCard.ReadFlight = () =>
        {
            var state = ReadState();
            return state.Allowed && state.MapOpen && LunarPracticeGuide.Enabled ? state.Sim : null;
        };
        PracticeCard.IncreaseTime = IncreaseTime;
        PracticeCard.ReadPreviewNode = ReadPreviewNode;
        PracticeCard.EditPreview = EditPreview;
        PracticeCard.PreviewNear = PreviewNear;
        PracticeCard.RealTime.Pressed += () =>
        {
            var state = ReadState();
            if (state.MapOpen && state.Allowed && LunarPracticeGuide.Enabled)
                ResetTime();
        };
        Refresh();
    }

    public override void _Process(double delta) => Refresh(delta);

    private void Refresh(double delta = 0)
    {
        var (sim, mapOpen, systemView, allowed, target) = ReadState();
        _root.Visible = allowed;
        ManualControls.UpdateAvailability(allowed && CanPracticeManual());
        Parachutes.Refresh();
        StageControls.Refresh();
        EarthApproach.Refresh(allowed && LunarPracticeGuide.Enabled ? sim : null, delta, !mapOpen);
        LunarDeparture.Refresh(sim, allowed && !mapOpen && CanPracticeManual(),
            allowed && LunarPracticeGuide.Enabled ? PracticeCard.ReadLunarFlightReference(sim) : null);
        if (!allowed || !mapOpen)
            PracticeCard.CancelAdvancePress();
        if (!allowed)
            return;

        GuideButton.Text = LunarPracticeGuide.HelpVisible
            ? LunarPracticeGuide.Text("Guía: sí", "Guide: on")
            : LunarPracticeGuide.Text("Guía: no", "Guide: off");
        GuideButton.TooltipText = LunarPracticeGuide.Text(
            "Muestra u oculta las indicaciones. No activa pilotos ni cambia el vuelo.",
            "Shows or hides hints. It does not activate autopilots or change the flight.");
        _panel.Visible = mapOpen;
        _routeLegend.Visible = mapOpen && !systemView;
        string? practiceAscentText = ReadPracticeAscent();
        PracticeAscentButton.Visible = practiceAscentText is not null;
        PracticeAscentButton.Text = practiceAscentText ?? "";
        LiftoffButton.Visible = CanPracticeLiftoff();
        if (LiftoffButton.Visible)
            LiftoffButton.Text = LunarPracticeGuide.Text("Despegar de la Luna", "Lift off from the Moon");
        bool languageChanged = _language != Localization.Current;
        if (languageChanged || _visibleMap != mapOpen)
        {
            ToggleButton.Text = Text(mapOpen ? "close" : "open");
            _visibleMap = mapOpen;
        }
        if (!mapOpen)
        {
            if (CatalogOpen)
            {
                CatalogOpen = false;
                _inspected = null;
                _current = null; // reconstruir destinos al volver a abrir
            }
            return;
        }
        RefreshCatalogLabel();

        PracticeCard.Visible = LunarPracticeGuide.Enabled;
        if (PracticeCard.Visible)
        {
            var (plan, forecast) = ReadPractice();
            PracticeCard.Refresh(sim, target, plan, forecast, !systemView, ReadRequestedClock());
        }
        if (languageChanged || systemView != _systemView)
        {
            _systemView = systemView;
            SystemButton.Text = Text(systemView ? "orbit" : "system");
        }

        bool bodyChanged = !ReferenceEquals(_current, sim.CurrentBody);
        if (bodyChanged || languageChanged)
        {
            _current = sim.CurrentBody;
            _language = Localization.Current;
            if (bodyChanged)
                _inspected = null;
            FillBodies(sim);
            UpdateText(target);
        }
        else if (!ReferenceEquals(target, _shownTarget))
            UpdateText(target);

        // Al preparar un regreso lunar, las acciones sin destino válido no
        // deben gastar altura de la tarjeta ni ocultar la fila de maniobra.
        bool lunarPractice = PracticeCard.Visible && !systemView && sim.CurrentBody.CodeName == "Moon";
        SetButton.Visible = !lunarPractice || !SetButton.Disabled;
        ClearButton.Visible = !lunarPractice || !ClearButton.Disabled;
    }

    private void FillBodies(FlightSimulator sim)
    {
        foreach (Node child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }
        _buttons.Clear();
        if (CatalogOpen)
        {
            foreach (var body in CatalogueBodies(sim))
                AddBody(body, CatalogueName(body));
            return;
        }
        AddBody(sim.CurrentBody, Format("rowCurrent", sim.CurrentBody.DisplayName));
        foreach (CelestialBody body in Main.MapTransferDestinations(sim))
            AddBody(body, body.DisplayName);
    }

    private void AddBody(CelestialBody body, string label)
    {
        Button button = ButtonFor(() => TryInspect(body));
        button.ToggleMode = true;
        // La rueda del catálogo debe llegar al scroll, no atravesar el panel.
        button.MouseForcePassScrollEvents = CatalogOpen;
        button.Text = label;
        _buttons.Add(body, button);
        _rows.AddChild(button);
    }

    private void UpdateText(CelestialBody? target)
    {
        _shownTarget = target;
        foreach ((CelestialBody body, Button button) in _buttons)
            button.SetPressedNoSignal(ReferenceEquals(body, _inspected));

        _header.Text = Text("title") + "\n" + Format("current", _current!.DisplayName);
        _details.Text = _inspected is null
            ? Text("pick")
            : Format("info", CatalogOpen ? CatalogueName(_inspected) : _inspected.DisplayName, _inspected.Radius / 1000.0);
        _target.Text = target is null ? Text("none") : Format("target", target.DisplayName);
        bool inList = _inspected is not null && !ReferenceEquals(_current, _inspected) && _buttons.ContainsKey(_inspected);
        bool alreadyTarget = inList && ReferenceEquals(_inspected, target);
        SetButton.Text = Text("set");
        SetButton.Disabled = CatalogOpen || !inList || alreadyTarget;
        ClearButton.Text = Text("clear");
        ClearButton.Disabled = CatalogOpen || target is null;
        _reason.Text = CatalogOpen ? CatalogReason() : _inspected is null ? string.Empty
            : !inList ? Text("outside")
            : alreadyTarget ? Text("same") : string.Empty;
        _reason.Visible = _reason.Text.Length > 0;
    }

    private static Label Readout(VBoxContainer parent)
    {
        var label = new Label
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        parent.AddChild(label);
        return label;
    }

    private static Button ButtonFor(Action action)
    {
        var button = new Button
        {
            CustomMinimumSize = new Vector2(0, 28),
            // Tab ya elige destino en vuelo: un clic no entrega el foco a
            // un botón que capture después ese atajo de la escena.
            FocusMode = Control.FocusModeEnum.None,
            MouseFilter = Control.MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
        };
        button.Pressed += action;
        return button;
    }

    private static string Text(string key) => Localization.Get("map.browser." + key);
    private static string Format(string key, params object[] values) => string.Format(Text(key), values);
}
