using Godot;
using Ors.Core.Settings;

namespace Ors.Game;

public partial class Main
{
    private FlightTimeControls _flightClock = null!;

    private bool ShowFlightClock => CanShowAtlasFlightDial && !_paused && !_pause.IsOpen && !_sandboxPanel.IsOpen
        && !_renderer.MapMode && !_renderer.SystemView && !_hud.LogOpen
        && _sim.Mode != Ors.Core.Physics.FlightMode.Destroyed;

    private bool FlightPilotOwnsClock => _transferPilot is not null || _burnPilot is not null;

    private void InstallFlightTimeControls()
    {
        _flightClock = new FlightTimeControls
        {
            Name = "FlightTimeControls",
            Read = () => (ShowFlightClock, Warp, _sim.Warp, FlightPilotOwnsClock),
            Request = action =>
            {
                if (ShowFlightClock && !FlightPilotOwnsClock)
                    ApplyTimeWarpAction(Warp, action);
            }
        };
        _hud.AddChild(_flightClock);
    }

}
