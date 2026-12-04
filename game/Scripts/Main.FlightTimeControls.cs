using Godot;
using Ors.Core.Settings;

namespace Ors.Game;

public partial class Main
{
    private FlightTimeControls _flightClock = null!;

    private bool ShowFlightClock => !_paused && !_pause.IsOpen && !_sandboxPanel.IsOpen
        && !_renderer.MapMode && !_renderer.SystemView && !_hud.LogOpen
        && _sim.Mode != Ors.Core.Physics.FlightMode.Destroyed;

    private bool FlightPilotOwnsClock => _transferPilot is not null || _burnPilot is not null;

    private void InstallFlightTimeControls()
    {
        _flightClock = new FlightTimeControls
        {
            Name = "FlightTimeControls",
            Read = () => (ShowFlightClock, Warp, _sim.Warp, FlightPilotOwnsClock),
            Fits = rect => !rect.Intersects(_hud.MeasureControls().Bounds)
                && !Intersects(_mapBrowser.ManualControls, rect) && !Intersects(_mapBrowser.StageControls, rect)
                && !Intersects(_mapBrowser.Parachutes, rect) && !Intersects(_mapBrowser.EarthApproach, rect)
                && !Intersects(_mapBrowser.LunarDeparture, rect),
            Request = action =>
            {
                if (ShowFlightClock && !FlightPilotOwnsClock)
                    ApplyTimeWarpAction(Warp, action);
            }
        };
        _hud.AddChild(_flightClock);
    }

    private static bool Intersects(Control control, Rect2 rect)
        => control.IsVisibleInTree() && rect.Intersects(control.GetGlobalRect());
}
