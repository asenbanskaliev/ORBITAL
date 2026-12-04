using System.Linq;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Orbital;
using Ors.Core.Text;
using Ors.Core.Settings;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    private MapBrowser _mapBrowser = null!;
    private MapTrajectoryMarks _mapTrajectoryMarks = null!;
    private FlightSimulator? _previewNodeFlight;
    private CelestialBody? _previewNodeBody;
    private ConicOrbit? _previewNodeOrbit;
    private bool _previewOnly;
    private FlightSimulator? _lunarAscentFlight;
    private AscentGuidance? _lunarAscentGuide;

    // Una sola selección elegible para Tab y para el panel. Inspeccionar no
    // llama a esta puerta y no cambia la cámara, la nave ni la transferencia.
    internal static System.Collections.Generic.List<CelestialBody> MapTransferDestinations(FlightSimulator sim)
        => sim.World.Bodies.Where(body => body.Parent == sim.CurrentBody).ToList();

    private bool CanUseMapBrowser => !_paused && _sim.Mode != FlightMode.Destroyed;

    private bool CanUsePracticeLiftoff => LunarPracticeGuide.Enabled && CanUseMapBrowser
        && !_renderer.MapMode && !_renderer.SystemView && !_pause.IsOpen && !_sandboxPanel.IsOpen
        && !_hud.LogOpen && _sim.Mode == FlightMode.Landed && _sim.CurrentBody.CodeName == "Moon";

    private string? ReadLunarAscentAction()
    {
        if (!LunarPracticeGuide.Enabled || !CanUseMapBrowser || _renderer.MapMode || _renderer.SystemView
            || _pause.IsOpen || _sandboxPanel.IsOpen || _hud.LogOpen || _sim.CurrentBody.CodeName != "Moon")
            return null;
        if (_lunarAscentGuide is not null && ReferenceEquals(_guidance, _lunarAscentGuide)
            && ReferenceEquals(_sim, _lunarAscentFlight))
            return LunarPracticeGuide.Text("Cancelar ascenso asistido", "Cancel assisted ascent");
        if (!CanUsePracticeLiftoff || Piloting || !_vessel.HasFuelInActiveStage)
            return null;
        return LunarPracticeGuide.Text("Despegar a órbita (asistido)", "Lift off to orbit (assisted)");
    }

    private void UseLunarAscentAction()
    {
        if (ReadLunarAscentAction() is null)
            return;
        if (_lunarAscentGuide is not null && ReferenceEquals(_guidance, _lunarAscentGuide)
            && ReferenceEquals(_sim, _lunarAscentFlight))
        {
            StopLunarAscentAssistance();
            return;
        }
        // El mando manual conserva su acción histórica. La opción de esta
        // práctica usa el mismo lanzamiento y el guiado normal, ajustado a Luna.
        LaunchCurrentFlight();
        _lunarAscentFlight = _sim;
        _lunarAscentGuide = new AscentGuidance
        {
            TargetAltitude = 30_000,
            TurnStartAltitude = 250,
            TurnEndAltitude = 7_500,
            OrbitTolerance = 0.995,
        };
        _guidance = _lunarAscentGuide;
        _hud.Guidance = _guidance;
    }

    private void StopLunarAscentAssistance()
    {
        _guidance = null;
        _hud.Guidance = null;
        _lunarAscentGuide = null;
        _lunarAscentFlight = null;
        _throttle = _sim.Throttle = 0;
    }

    private bool CanShowPracticeChutes => LunarPracticeGuide.Enabled && CanUseMapBrowser
        && !_renderer.MapMode && !_renderer.SystemView && !_pause.IsOpen && !_sandboxPanel.IsOpen
        && !_hud.LogOpen && _vessel.Parts.Any(part => part.Attached && part.Definition.HasParachute);

    private void InstallMapBrowser()
    {
        _hud.IsPracticeMapOpen = () => _renderer.MapMode || _renderer.SystemView;
        _hud.CanOfferPracticeSeparation = () => ReadPracticeStage() is not null;
        _hud.HasPracticePanelAction = () => _mapBrowser is not null && _mapBrowser.EarthApproach.HasFlowAction;
        _mapBrowser = new MapBrowser
        {
            ReadState = () => (_sim, _renderer.MapMode || _renderer.SystemView, _renderer.SystemView, CanUseMapBrowser, _target),
            ReadPractice = () => (_plan, _renderer.Prediction),
            ReadRequestedClock = () => Warp,
            IncreaseTime = () => Warp.Increase(),
            ResetTime = () => Warp.Reset(),
            ReadPreviewNode = () => ReferenceEquals(_sim, _previewNodeFlight)
                && ReferenceEquals(_sim.CurrentBody, _previewNodeBody) ? _node : null,
            EditPreview = EditPracticePreview,
            PreviewNear = PlacePracticePreviewNearby,
            ReadPracticeStage = ReadPracticeStage,
            PracticeSeparate = offer =>
            {
                if (ReadPracticeStage() is { } current && current == offer)
                    SeparateCurrentStage();
            },
            ReadPracticeParachutes = () => CanShowPracticeChutes ? _sim : null,
            PracticeDeployParachutes = flight =>
            {
                if (ReferenceEquals(_sim, flight) && CanShowPracticeChutes && ParachuteRules.CanDeploy(flight).CanDeploy)
                    DeployCurrentParachutes();
            },
            CanPracticeManual = () => CanUsePracticeManual,
            ReadPracticeAscent = ReadLunarAscentAction,
            PracticeAscent = UseLunarAscentAction,
            ShowGuideSaveFailure = () => _hud.ShowMessage(LunarPracticeGuide.Text(
                "No se pudo guardar la preferencia de guía.", "Could not save guide preference.")),
            CanPracticeLiftoff = () => CanUsePracticeLiftoff,
            PracticeLiftoff = () =>
            {
                if (CanUsePracticeLiftoff)
                    LaunchCurrentFlight();
            },
            ToggleMap = () =>
            {
                if (CanUseMapBrowser)
                    ChangeMapView(_renderer.SystemView ? FixedKeyRole.SystemView : FixedKeyRole.Map);
            },
            ToggleSystemView = () =>
            {
                if (CanUseMapBrowser)
                    ChangeMapView(_renderer.SystemView ? FixedKeyRole.Map : FixedKeyRole.SystemView);
            },
            SetTarget = SelectMapBrowserTarget,
        };
        AddChild(_mapBrowser);
        _mapBrowser.PracticeCard.EditFinePreview = EditPracticePreviewFine;
        _mapBrowser.PracticeCard.FlyLunarPreview = StartLunarPracticeManoeuvre;
        _mapBrowser.PracticeCard.MoveLunarMoment = MoveLunarPracticeMoment;
        _mapBrowser.PracticeCard.CanBeginLunarPreview = () => _node is null;
        _mapBrowser.EarthApproach.ReadBearingNode = ReadPracticeBearingNode;
        AddChild(new MapBodyClickInput
        {
            Pick = point => CanUseMapBrowser && !_mapBrowser.ContainsControlsAt(point)
                ? _renderer.HitBodyMarker(point) : null,
            Inspect = _mapBrowser.TryInspect,
        });
        _mapTrajectoryMarks = new MapTrajectoryMarks
        {
            Renderer = () => _renderer,
            Allowed = () => CanUseMapBrowser,
            Occupied = MapTrajectoryUiBounds,
            Inspect = mark => _hud.ShowMessage(MapTrajectoryMarks.InspectionText(mark, _sim.Time)),
        };
        AddChild(_mapTrajectoryMarks);
        InstallAtlasFlightDial();
    }

    private bool CanEditPracticePreview => LunarPracticeGuide.Enabled && CanUseMapBrowser && _burnPilot is null
        && LunarPracticeMapCard.CanPreview(_sim, _renderer.MapMode && !_renderer.SystemView);

    // La vista previa nunca activa el piloto por sí sola. Sólo admite la
    // confirmación del nodo exacto, en el mapa y sin otro mando de vuelo.
    private void StartLunarPracticeManoeuvre(FlightSimulator flight, ManoeuvreNode node)
    {
        if (!CanEditPracticePreview || !ReferenceEquals(_sim, flight) || !_previewOnly
            || Piloting || _sim.CurrentBody.CodeName != "Moon"
            || !_mapBrowser.PracticeCard.IsLunarEntryPreview(flight, node)
            || node.Time <= flight.Time + 1 || flight.Throttle != 0 || _throttle != 0)
            return;

        if (ApplyManoeuvreKey(KeyMap.KeyFor(KeyAction.Manoeuvre), flight, _vessel, node,
                out var pilot, out string message))
        {
            if (pilot is not null)
                _previewOnly = false;
            HandleManoeuvreOutcome(pilot, message);
        }
    }

    private void MoveLunarPracticeMoment(bool later)
    {
        if (!CanEditPracticePreview || !_previewOnly || !ReferenceEquals(_sim, _previewNodeFlight)
            || !ReferenceEquals(_sim.CurrentBody, _previewNodeBody) || _sim.CurrentBody.CodeName != "Moon"
            || _nodeOrbit is not { IsClosed: true } orbit || !double.IsFinite(orbit.Period))
            return;

        double minimum = _sim.Time + NodePreviewLead;
        double period = orbit.Period;
        if (period <= 0)
            return;
        double offset = (_nodeTime - minimum + (later ? period : -period) / 16) % period;
        if (offset < 0)
            offset += period;
        HandleNodeOutcome(new NodePlan(orbit, minimum + offset, _nodePrograde, _nodeRadial), false, string.Empty);
        _previewOnly = _node is not null;
    }

    private void EditPracticePreview(KeyAction action)
    {
        if (!CanEditPracticePreview
            || action is not (KeyAction.NodeCreate or KeyAction.NodeClear or KeyAction.NodeProgradeDown or KeyAction.NodeProgradeUp))
            return;

        if (action == KeyAction.NodeCreate && _sim.CurrentBody.CodeName == "Moon" && _node is not null)
            return; // A practice preview must not replace a player's ordinary node.

        bool current = ReferenceEquals(_sim, _previewNodeFlight) && ReferenceEquals(_sim.CurrentBody, _previewNodeBody);
        if (!current && action != KeyAction.NodeCreate)
            return;

        Key binding = KeyMap.KeyFor(action);
        if (ApplyNodeKey(binding, _sim, new NodePlan(_nodeOrbit, _nodeTime, _nodePrograde, _nodeRadial),
            out NodePlan plan, out bool cancelled, out string message))
        {
            HandleNodeOutcome(plan, cancelled, message);
            _previewOnly = _node is not null;
        }
    }

    private void EditPracticePreviewFine(bool increase)
    {
        if (!CanEditPracticePreview || !_previewOnly || !ReferenceEquals(_sim, _previewNodeFlight)
            || !ReferenceEquals(_sim.CurrentBody, _previewNodeBody) || _nodeOrbit is null)
            return;

        // El corredor terrestre del regreso lunar puede quedar entre dos
        // clics de 2 m/s. La vista previa terrestre conserva su paso anterior.
        double fineStep = _sim.CurrentBody.CodeName == "Moon" ? 1.0 : 2.0;
        TryAdjustNodePlan(_sim, new NodePlan(_nodeOrbit, _nodeTime, _nodePrograde, _nodeRadial),
            increase ? fineStep : -fineStep, 0, out NodePlan plan, out string message);
        HandleNodeOutcome(plan, false, message);
    }

    private void PlacePracticePreviewNearby()
    {
        if (!CanEditPracticePreview || _node is not { } previous || !_previewOnly
            || !ReferenceEquals(_sim, _previewNodeFlight) || !ReferenceEquals(_sim.CurrentBody, _previewNodeBody)
            || _sim.CurrentOrbit is not { } path)
            return;

        double time = _sim.Time + NodePreviewLead;
        double pass = path.NextTimeAtTrueAnomaly(_sim.Time, 0);
        if (!double.IsFinite(pass) || time >= pass || (previous.Time < pass && previous.Time > _sim.Time))
            return;

        HandleNodeOutcome(new NodePlan(path, time, 0, 0), false, string.Empty);
        _previewOnly = _node is not null;
    }

    private ManoeuvreNode? ReadPracticeBearingNode()
    {
        if (!_previewOnly || !ReferenceEquals(_sim, _previewNodeFlight)
            || !ReferenceEquals(_sim.CurrentBody, _previewNodeBody) || _burnPilot is not null
            || _node is not { ResultingOrbit: { } proposal } node || node.Time <= _sim.Time
            || _sim.CurrentOrbit is not { } current)
            return null;

        var body = _sim.CurrentBody;
        double next = current.NextTimeAtTrueAnomaly(_sim.Time, 0);
        double height = proposal.Periapsis - body.Radius;
        return double.IsFinite(next) && node.Time < next && height > 0 && height < body.AtmosphereHeight
            ? node : null;
    }

    private void TrackPracticePreviewSource(ManoeuvreNode? node)
    {
        if (node is null || !ReferenceEquals(_previewNodeOrbit, node.ReferenceOrbit))
        {
            _previewOnly = false;
            _previewNodeOrbit = node?.ReferenceOrbit;
            _previewNodeFlight = node is null ? null : _sim;
            _previewNodeBody = node is null ? null : _sim.CurrentBody;
        }
    }

    private System.Collections.Generic.IEnumerable<Rect2> MapTrajectoryUiBounds()
    {
        foreach (Rect2 rect in _hud.MapTrajectoryHudBounds())
            yield return rect;
        foreach (Control control in new Control[] { _mapBrowser.ToggleButton, _mapBrowser.GuideButton, _mapBrowser.SystemButton, _mapBrowser.Surface })
            if (control.IsVisibleInTree())
                yield return control.GetGlobalRect();
    }

    private void ChangeMapView(FixedKeyRole role)
        => HandleViewKey(FixedKeys.First(entry => entry.Role == role).Key);

    private void SelectMapBrowserTarget(CelestialBody? body)
    {
        if (!CanUseMapBrowser || !(_renderer.MapMode || _renderer.SystemView))
            return;

        if (body is not null && !MapTransferDestinations(_sim).Contains(body))
            return;

        HandleTargetOutcome(body, Localization.Get("map.browser.none"));
    }
}
