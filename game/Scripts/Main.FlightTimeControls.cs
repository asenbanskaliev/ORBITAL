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

    private void RequestAtlasClock(KeyAction action)
    {
        if (ShowFlightClock && !FlightPilotOwnsClock)
            ApplyTimeWarpAction(Warp, action);
    }

    private void InstallFlightTimeControls()
    {
        _flightClock = new FlightTimeControls
        {
            Name = "FlightTimeControls",
            Read = () => (ShowFlightClock && !(_atlasFlightDial?.ShowModernDeck ?? false), Warp, _sim.Warp, FlightPilotOwnsClock),
            Request = RequestAtlasClock
        };
        _hud.AddChild(_flightClock);
    }

}
