using System.Linq;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private TransferPlan? _mapWindowForecastPlan;
    private double? _mapWindowEncounter;
    private bool _mapWindowArrived;
    private Ors.Core.World.CelestialBody? _mapWindowArrivalTarget;
    private Ors.Core.World.CelestialBody? _mapWindowArrivalBody;
    private FlightSimulator? _mapWindowArrivalFlight;
    private double _mapWindowArrivalEpoch;
    private TransferPlan? _mapWindowArrivalPlan;
    private double? _mapWindowArrivalEncounter;
    private WorldRenderer.MapDepartureRoute? _mapWindowArrivalRoute;

    // Da tiempo para leer la llegada y elegir el piloto. Después se anuncia
    // la próxima ventana, nunca se mezcla su hora con la que ya alcanzamos.
    private bool IsCurrentMapWindowArrival => _mapWindowArrived
        && ReferenceEquals(_sim, _mapWindowArrivalFlight)
        && _target == _mapWindowArrivalTarget && _sim.CurrentBody == _mapWindowArrivalBody
        && _sim.Time - _mapWindowArrivalEpoch is >= 0 and <= 4;

    private void InstallMapTransferWindow()
        => _hud.InstallMapTransferWindow(ReadMapTransferWindow, JumpToMapTransferWindow, StartMapAssistedTransfer);

    private Hud.MapTransferWindowData? ReadMapTransferWindow(Vector2 viewport, bool detail)
    {
        if (_target is null || !_renderer.MapMode || _paused) return null;
        bool es = Localization.Current != Language.English;
        var orbit = _sim.CurrentOrbit;
        bool arrived = IsCurrentMapWindowArrival;
        var plan = arrived ? _mapWindowArrivalPlan : _plan;
        bool unstableApproach = orbit is not null
            && orbit.Periapsis <= _sim.CurrentBody.Radius + _sim.CurrentBody.AtmosphereHeight;
        Vec2d position = _sim.RigidBody.Position;
        double? wait = null;
        Vector2? marker = null;
        var ship = _renderer.MapPointFor(viewport, position);
        if (_target.Parent == _sim.CurrentBody && plan is { HasWindow: true } && orbit is { IsClosed: true } && !arrived)
        {
            double remaining = plan.WaitTime(_sim.Time);
            if (remaining >= 0 && _mapDepartureState is { } state)
            {
                var projected = _renderer.MapPointFor(viewport, state.Position);
                if (projected.IsFinite())
                {
                    wait = remaining;
                    marker = projected;
                    if (detail && !unstableApproach && !ReferenceEquals(_mapWindowForecastPlan, plan))
                    {
                        _mapWindowForecastPlan = plan;
                        _mapWindowEncounter = null;
                        if (_renderer.MapWindowRoute is { } route)
                        {
                            // El horizonte del predictor es local. Se recorre la
                            // misma cónica que empieza en el marcador, sin tocar el vuelo.
                            for (int step = 0; step < 16; step++)
                            {
                                double epoch = state.Time + plan.TransferTime * step / 16;
                                var leg = TrajectoryPredictor.Predict(_sim.World, _sim.CurrentBody,
                                    route.Orbit.StateAt(epoch), 1).FirstOrDefault();
                                if (leg?.NextBody is null) continue;
                                if (leg.NextBody == _target && leg.EndTime > epoch + 0.01 && leg.EndTime <= state.Time + plan.TransferTime)
                                    _mapWindowEncounter = leg.EndTime - state.Time;
                                break;
                            }
                        }
                    }
                }
            }
        }

        string why = string.Empty;
        if (wait is null && !arrived)
        {
            why = (_target.Parent != _sim.CurrentBody, TransferPlanner.NoPlanReason(
                orbit, _target.Orbit, _sim.CurrentBody.Mass, _sim.Time)) switch
            {
                (true, _) => es ? "El destino no orbita este cuerpo." : "Target does not orbit this body.",
                (_, TransferBlock.ShipNotInOrbit) => es ? "Primero alcanza una órbita estable." : "Reach a stable orbit first.",
                (_, TransferBlock.SameOrbit) => es ? "El destino está en el mismo radio orbital." : "Target is at the same orbital radius.",
                (_, TransferBlock.TargetWithoutOrbit or TransferBlock.OpenTargetOrbit) =>
                    es ? "El destino no tiene una órbita cerrada." : "Target has no closed orbit.",
                _ => es ? "Todavía no hay una salida calculada." : "No departure calculated yet.",
            };
        }

        var rule = WindowJump.TryPlan(plan, _sim.Time, WindowJump.MaxJumpSeconds);
        string? blocked = MapWindowBlocked(es);
        string? assistBlocked = StageAssistanceBlock();
        if (why.Length == 0 && wait is not null && !rule.CanJump && !arrived)
            why = es ? "La ventana está fuera del alcance del salto." : "Window is beyond jump range.";
        if (why.Length == 0 && wait is not null && unstableApproach)
            why = es ? "La trayectoria puede cortar el avance." : "The trajectory may interrupt the advance.";
        return new(_target.DisplayName, marker, ship, wait,
            plan?.TransferTime, plan?.TotalDeltaV,
            arrived ? _mapWindowArrivalEncounter : !unstableApproach && ReferenceEquals(_mapWindowForecastPlan, plan)
                ? _mapWindowEncounter : null,
            wait is not null && rule.CanJump && blocked is null,
            (wait is not null || arrived) && blocked is null && assistBlocked is null && !unstableApproach, arrived,
            wait is null && !arrived && why.Length > 0 ? why : blocked ?? assistBlocked ?? why);
    }

    private OrbitalState? _mapDepartureState;

    private void ApplyMapWindowRoute()
    {
        _mapDepartureState = null;
        _renderer.MapWindowRoute = null;
        if (IsCurrentMapWindowArrival)
        {
            _renderer.MapWindowRoute = _mapWindowArrivalRoute;
            return;
        }
        if (_target?.Parent != _sim.CurrentBody || _plan is not { HasWindow: true } plan
            || !double.IsFinite(plan.TransferTime) || plan.TransferTime <= 0
            || _sim.CurrentOrbit is not { IsClosed: true } current)
            return;

        var departure = current.StateAt(plan.NextWindowTime);
        if (!double.IsFinite(departure.Position.Magnitude)
            || departure.Position.Magnitude <= _sim.CurrentBody.Radius)
            return;
        _mapDepartureState = departure;

        // El marcador anuncia la geometría aunque la aproximación pueda cortar.
        // No se dibuja un viaje ideal sobre una órbita de partida que vuelve al aire/suelo.
        if (current.Periapsis <= _sim.CurrentBody.Radius + _sim.CurrentBody.AtmosphereHeight)
            return;

        double speed = departure.Velocity.Magnitude;
        if (!double.IsFinite(speed) || speed <= 0) return;
        var state = new OrbitalState(departure.Time, departure.Position,
            departure.Velocity * (1 + plan.DepartureDeltaV / speed));
        if (ConicOrbit.TryCreate(state, _sim.CurrentBody.Mass) is { } coast)
            _renderer.MapWindowRoute = new(_sim.CurrentBody, state, coast, plan.TransferTime);
    }

    private string? MapWindowBlocked(bool es)
    {
        if (_paused) return es ? "Vuelo en pausa." : "Flight paused.";
        if (Piloting) return es ? "Cancela el piloto activo antes de avanzar." : "Cancel the active pilot before advancing.";
        if (_sim.Throttle > 0) return es ? "Pon el empuje a cero." : "Set throttle to zero.";
        if (_sim.CurrentBody.IsInsideAtmosphere(_sim.RigidBody.Position))
            return es ? "No puedes avanzar dentro de la atmósfera." : "Cannot advance in the atmosphere.";
        if (_sim.Mode == FlightMode.Destroyed) return es ? "La nave está destruida." : "The vessel is destroyed.";
        return null;
    }

    private void JumpToMapTransferWindow()
    {
        if (ReadMapTransferWindow(GetViewport().GetVisibleRect().Size, false)?.CanJump == true)
            HandleMapTransferJump(KeyMap.KeyFor(KeyAction.Transfer), true);
    }

    private bool HandleMapTransferJump(Key key, bool shifted)
    {
        if (KeyMap.ActionFor(key) != KeyAction.Transfer || !shifted) return false;
        bool es = Localization.Current != Language.English;
        if (IsCurrentMapWindowArrival)
        {
            _hud.ShowMessage(es ? "Ya estás en la ventana." : "You are already at the window.");
            return true;
        }
        var jump = WindowJump.TryPlan(_plan, _sim.Time, WindowJump.MaxJumpSeconds);
        if (jump.CanJump && MapWindowBlocked(es) is { } block)
        {
            _hud.ShowMessage(block);
            return true;
        }

        double planned = jump.Time - _sim.Time;
        var previousBody = _sim.CurrentBody;
        var previousRoute = _renderer.MapWindowRoute;
        var previousPlan = _plan;
        var previousEncounter = ReferenceEquals(previousPlan, _mapWindowForecastPlan) ? _mapWindowEncounter : null;
        ApplyWindowKey(key, shifted, _sim, _plan, out double elapsed, out string message);
        if (jump.CanJump)
        {
            Warp.Reset();
            _sim.Warp.Reset();
            _mapWindowArrived = elapsed > 0 && System.Math.Abs(planned - elapsed) <= 0.001
                && previousBody == _sim.CurrentBody;
            _mapWindowArrivalEpoch = _sim.Time;
            _mapWindowArrivalPlan = _mapWindowArrived ? previousPlan : null;
            _mapWindowArrivalEncounter = _mapWindowArrived ? previousEncounter : null;
            _mapWindowArrivalRoute = _mapWindowArrived && previousRoute is not null
                ? previousRoute with { VisibleThrough = _mapWindowArrivalEpoch + 4 } : null;
            _mapWindowArrivalTarget = _target;
            _mapWindowArrivalBody = _sim.CurrentBody;
            _mapWindowArrivalFlight = _sim;
            ApplyMapWindowRoute();
            _hud.ShowMapTransferResult(_mapWindowArrived, elapsed);
            message = es
                ? $"{(_mapWindowArrived ? "En la ventana" : "Avance interrumpido")} · {elapsed:0.#} s · ×1"
                : $"{(_mapWindowArrived ? "At the window" : "Advance interrupted")} · {elapsed:0.#} s · ×1";
        }
        else if (!es)
        {
            message = "No reachable departure window.";
        }
        _hud.ShowMessage(message);
        return true;
    }

    private void StartMapAssistedTransfer()
    {
        if (StageAssistanceBlock() is { } stageBlock)
        {
            _hud.ShowMessage(stageBlock);
            return;
        }
        if (ReadMapTransferWindow(GetViewport().GetVisibleRect().Size, false)?.CanAssist != true) return;
        var plan = IsCurrentMapWindowArrival ? _mapWindowArrivalPlan : _plan;
        if (ApplyTransferKey(KeyMap.KeyFor(KeyAction.Transfer), _sim, _vessel, _target, plan, out var pilot, out string message))
            HandleTransferOutcome(pilot, message);
    }
}
