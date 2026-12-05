using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private async Task AuditSystemFlightOverlay(
        Func<Button, Task> click, Func<string, Button> find, Func<Task> frames,
        Func<string, Task> capture, string mode)
    {
        static void Need(bool ok, string error) { if (!ok) throw new InvalidOperationException(error); }
        var body = _sim.CurrentBody;
        var moon = _sim.World.Require("Moon");
        const double time = 0;
        var position = moon.SolarSystemPosition(time) - body.SolarSystemPosition(time)
            + new Vec2d(moon.SphereOfInfluence * 1.05, 0);
        var velocity = moon.SolarSystemVelocity(time) - body.SolarSystemVelocity(time) - new Vec2d(2000, 0);
        int warp = Math.Min(1, _sim.Warp.MaxIndex);
        _sim.RestoreState(time, position, velocity, 0, FlightMode.OnRails, warp);
        _prediction = null;
        UpdatePrediction();
        _renderer.QueueRedraw();
        await frames();
        var reference = find("SystemReference");
        await click(reference);
        await click(find("ExploreEarth"));
        await click(find("SystemCenter"));
        await click(find("ExploreMoon"));
        Need(_renderer.SystemReferenceChartActive && _renderer.SystemFocus == body
            && _systemSelection == moon && _renderer.LastSystemFlightOverlay == default
            && !_renderer.LastSystemFlightDirections.HasValue, "Una ruta jugable contaminó la carta JPL");
        await capture("vuelo-jpl-sin-ruta");
        await click(reference);
        Need(!_renderer.SystemReferenceChartActive && _renderer.SystemFocus == body && _systemSelection == moon
            && _sim.Time == time && _target is null, "Volver al vuelo perdió foco, selección o estado");
        var overlay = _renderer.LastSystemFlightOverlay;
        Need(overlay.Routes > 0 && overlay.MarkedEncounter && overlay.Arrows
            && _renderer.LastSystemFlightDirections is { } directions && directions.Motion.LengthSquared() > .5f
            && Math.Abs(directions.Motion.Dot(directions.Nose)) < .98, "Falta ruta, encuentro o diferencia morro/movimiento");
        await capture("vuelo-encuentro-luna");
        Vector2 start = ActivePoint();
        double speed = _sim.Warp.Speed;
        Need(speed > 1, "El reloj no está acelerado");
        _sim.Advance(5 / speed);
        _prediction = null;
        UpdatePrediction();
        _renderer.QueueRedraw();
        await frames();
        Need(_sim.Time > time + 4.9 && ActivePoint().DistanceTo(start) > .05f
            && _renderer.LastSystemFlightOverlay.Routes > 0, "La nave y su trayectoria no siguen el tiempo acelerado");
        await capture("vuelo-encuentro-avanza");
        GD.Print($"SYSTEMFLIGHT OK {mode} click=True focus=True selection=True jplSeparate=True nose=True motion=True influence=True warp=True");

        Vector2 ActivePoint() => _renderer.MapMarkers.Single(m => m.Active).Position;
    }
}
