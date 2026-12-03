using System.Linq;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    private MapBrowser _mapBrowser = null!;

    // Una sola selección elegible para Tab y para el panel. Inspeccionar no
    // llama a esta puerta y no cambia la cámara, la nave ni la transferencia.
    internal static System.Collections.Generic.List<CelestialBody> MapTransferDestinations(FlightSimulator sim)
        => sim.World.Bodies.Where(body => body.Parent == sim.CurrentBody).ToList();

    private bool CanUseMapBrowser => !_paused && _sim.Mode != FlightMode.Destroyed;

    private void InstallMapBrowser()
    {
        _mapBrowser = new MapBrowser
        {
            ReadState = () => (_sim, _renderer.MapMode && !_renderer.SystemView, CanUseMapBrowser, _target),
            ToggleMap = () =>
            {
                if (CanUseMapBrowser)
                    HandleViewKey(FixedKeys.First(entry => entry.Role == FixedKeyRole.Map).Key);
            },
            SetTarget = SelectMapBrowserTarget,
        };
        AddChild(_mapBrowser);
    }

    private void SelectMapBrowserTarget(CelestialBody? body)
    {
        if (!CanUseMapBrowser || !_renderer.MapMode || _renderer.SystemView)
            return;

        if (body is not null && !MapTransferDestinations(_sim).Contains(body))
            return;

        HandleTargetOutcome(body, Localization.Get("map.browser.none"));
    }
}
