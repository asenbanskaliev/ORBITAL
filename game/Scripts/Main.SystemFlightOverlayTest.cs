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
            + new Vec2d(0, -moon.SphereOfInfluence * 1.65);
        var velocity = moon.SolarSystemVelocity(time) - body.SolarSystemVelocity(time) + new Vec2d(650, 2000);
        _sim.RestoreState(time, position, velocity, -Math.PI / 2, FlightMode.Physics, 0);
        _prediction = null;
        UpdatePrediction();
        _renderer.QueueRedraw();
        await frames();
        var reference = find("SystemReference");
        bool spanish = mode != "1080en";
        CheckViewAction(toPlanets: true);
        await click(reference);
        CheckViewAction(toPlanets: false);
        await click(find("ExploreEarth"));
        await click(find("SystemCenter"));
        await click(find("ExploreMoon"));
        Need(_renderer.SystemReferenceChartActive && _renderer.SystemFocus == body
            && _systemSelection == moon && _renderer.LastSystemFlightOverlay == default
            && !_renderer.LastSystemFlightDirections.HasValue, "Una ruta jugable contaminó la carta JPL");
        await capture("vuelo-jpl-sin-ruta");
        await click(reference);
        CheckViewAction(toPlanets: true);
        Need(!_renderer.SystemReferenceChartActive && _renderer.SystemFocus == body && _systemSelection == moon
            && _sim.Time == time && _target is null, "Volver al vuelo perdió foco, selección o estado");
        var overlay = _renderer.LastSystemFlightOverlay;
        Need(overlay.Routes > 0 && overlay.MarkedEncounter && overlay.Arrows
            && _renderer.LastSystemFlightDirections is { } directions && directions.Motion.LengthSquared() > .5f
            && Math.Abs(directions.Motion.Dot(directions.Nose)) < .98, "Falta ruta, encuentro o diferencia morro/movimiento");
        await capture("vuelo-encuentro-luna");
        var prediction = _prediction;
        Need(prediction is { Count: > 1 } && prediction[0].NextBody == moon,
            "El predictor no anunció una entrada lunar en el primer tramo");
        double encounterTime = prediction![0].EndTime;
        double previewTime = (encounterTime - time) * .55;
        Vector2 start = ActivePoint();
        var options = find("MapOptions");
        if (!options.ButtonPressed) await click(options);
        await click(find("MapWarp25"));
        if (options.ButtonPressed) await click(options);
        double speed = Warp.Speed;
        Need(speed == 25 && !Warp.IsPhysicsMode, "El ratón no puso el reloj en ×25 sobre rieles");
        AdvanceFlight(previewTime / speed);
        _prediction = null;
        UpdatePrediction();
        _renderer.QueueRedraw();
        await frames();
        float moved = ActivePoint().DistanceTo(start);
        Need(Math.Abs(_sim.Time - time - previewTime) < .1 && moved > .05f
            && _sim.CurrentBody == body && _renderer.LastSystemFlightOverlay.Routes > 0,
            "La nave y su trayectoria no siguen el tiempo acelerado");
        await capture("vuelo-encuentro-avanza");

        AdvanceFlight((encounterTime - _sim.Time + 60) / speed);
        _prediction = null;
        UpdatePrediction();
        _renderer.QueueRedraw();
        await frames();
        Need(_sim.Mode != FlightMode.Destroyed && _sim.CurrentBody == moon
            && _renderer.SystemFocus == body && _systemSelection == moon,
            "Se anunció una influencia lunar sin entrada efectiva o se cambió el encuadre");
        await capture("vuelo-dentro-influencia-lunar");
        GD.Print($"SYSTEMFLIGHT OK {mode} click=True focus=True selection=True jplSeparate=True nose=True motion=True influence=True warp=True lunaReal=True desplazaPx={moved:F3}");

        // El reloj de la interfaz gobierna la flota. Un paso de flota copia
        // su índice a la nave antes de avanzar, incluso con _Process congelado.
        void AdvanceFlight(double seconds)
        {
            if (_fleet is { } fleet) fleet.Advance(seconds);
            else _sim.Advance(seconds);
        }

        void CheckViewAction(bool toPlanets)
        {
            string label = toPlanets ? (spanish ? "Vista de planetas" : "Planet view") : (spanish ? "Mapa de vuelo" : "Flight map");
            Need(reference.Text == label && reference.AccessibilityName == label
                && reference.IsVisibleInTree() && !reference.Disabled
                && GetViewport().GetVisibleRect().Encloses(reference.GetGlobalRect())
                && reference.Size.X >= reference.GetCombinedMinimumSize().X,
                "La acción entre vistas no se entiende o no cabe: " + label);
        }

        Vector2 ActivePoint() => _renderer.MapMarkers.Single(m => m.Active).Position;
    }
}
