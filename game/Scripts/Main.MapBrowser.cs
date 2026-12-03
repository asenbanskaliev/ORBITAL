using System.Linq;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    private MapBrowser _mapBrowser = null!;
    private MapTrajectoryMarks _mapTrajectoryMarks = null!;

    // Una sola selección elegible para Tab y para el panel. Inspeccionar no
    // llama a esta puerta y no cambia la cámara, la nave ni la transferencia.
    internal static System.Collections.Generic.List<CelestialBody> MapTransferDestinations(FlightSimulator sim)
        => sim.World.Bodies.Where(body => body.Parent == sim.CurrentBody).ToList();

    private bool CanUseMapBrowser => !_paused && _sim.Mode != FlightMode.Destroyed;

    private bool CanUsePracticeLiftoff => LunarPracticeGuide.Enabled && CanUseMapBrowser
        && !_renderer.MapMode && !_renderer.SystemView && !_pause.IsOpen && !_sandboxPanel.IsOpen
        && !_hud.LogOpen && _sim.Mode == FlightMode.Landed && _sim.CurrentBody.CodeName == "Moon";

    private bool CanShowPracticeChutes => LunarPracticeGuide.Enabled && CanUseMapBrowser
        && !_renderer.MapMode && !_renderer.SystemView && !_pause.IsOpen && !_sandboxPanel.IsOpen
        && !_hud.LogOpen && _vessel.Parts.Any(part => part.Attached && part.Definition.HasParachute);

    private void InstallMapBrowser()
    {
        _mapBrowser = new MapBrowser
        {
            ReadState = () => (_sim, _renderer.MapMode || _renderer.SystemView, _renderer.SystemView, CanUseMapBrowser, _target),
            ReadPractice = () => (_plan, _renderer.Prediction),
            ReadRequestedClock = () => Warp,
            IncreaseTime = () => Warp.Increase(),
            ResetTime = () => Warp.Reset(),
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
    }

    private System.Collections.Generic.IEnumerable<Rect2> MapTrajectoryUiBounds()
    {
        foreach (Rect2 rect in _hud.MapTrajectoryHudBounds())
            yield return rect;
        foreach (Control control in new Control[] { _mapBrowser.ToggleButton, _mapBrowser.SystemButton, _mapBrowser.Surface })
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
