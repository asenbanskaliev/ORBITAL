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

    private void InstallMapTransferWindow()
        => _hud.InstallMapTransferWindow(ReadMapTransferWindow, JumpToMapTransferWindow, StartMapAssistedTransfer);

    private Hud.MapTransferWindowData? ReadMapTransferWindow(Vector2 viewport, bool detail)
    {
        if (_target is null || !_renderer.MapMode || _paused) return null;
        bool es = Localization.Current != Language.English;
        var orbit = _sim.CurrentOrbit;
        var plan = _plan;
        bool unstableApproach = orbit is not null
            && orbit.Periapsis <= _sim.CurrentBody.Radius + _sim.CurrentBody.AtmosphereHeight;
        Vec2d position = _sim.RigidBody.Position;
        double? wait = null;
        Vector2? marker = null;
        var ship = _renderer.MapPointFor(viewport, position);
        bool arrived = _mapWindowArrived && ReferenceEquals(_sim, _mapWindowArrivalFlight)
            && _target == _mapWindowArrivalTarget && _sim.CurrentBody == _mapWindowArrivalBody
            && plan?.WaitTime(_sim.Time) is >= -2 and <= 2;
        if (_target.Parent == _sim.CurrentBody && plan is { HasWindow: true } && orbit is { IsClosed: true })
        {
            double remaining = plan.WaitTime(_sim.Time);
            if (remaining >= 0)
            {
                var state = orbit.StateAt(plan.NextWindowTime);
                var projected = _renderer.MapPointFor(viewport, state.Position);
                if (projected.IsFinite() && state.Position.Magnitude > _sim.CurrentBody.Radius)
                {
                    wait = remaining;
                    marker = projected;
                    if (detail && !unstableApproach && !ReferenceEquals(_mapWindowForecastPlan, plan))
                    {
                        _mapWindowForecastPlan = plan;
                        _mapWindowEncounter = null;
                        // La elipse histórica parte de la posición ACTUAL, no de la
                        // ventana. Para esta previsión se aplica únicamente el impulso
                        // ideal, en la posición y fecha calculadas. No se toca la nave.
                        var speed = state.Velocity.Magnitude;
                        if (speed > 0 && double.IsFinite(speed))
                        {
                            var departure = new OrbitalState(state.Time, state.Position,
                                state.Velocity * (1 + plan.DepartureDeltaV / speed));
                            var coast = ConicOrbit.TryCreate(departure, _sim.CurrentBody.Mass);
                            if (coast is not null)
                            {
                                // El predictor limita su horizonte según la distancia y
                                // velocidad locales. Repetir al costear por la MISMA
                                // cónica permite cubrir también una Luna aún lejana.
                                for (int step = 0; step < 16; step++)
                                {
                                    double epoch = state.Time + plan.TransferTime * step / 16;
                                    var leg = TrajectoryPredictor.Predict(_sim.World, _sim.CurrentBody,
                                        coast.StateAt(epoch), 1).FirstOrDefault();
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
        if (why.Length == 0 && wait is not null && !rule.CanJump && !arrived)
            why = es ? "La ventana está fuera del alcance del salto." : "Window is beyond jump range.";
        if (why.Length == 0 && wait is not null && unstableApproach)
            why = es ? "La trayectoria puede cortar el avance." : "The trajectory may interrupt the advance.";
        return new(_target.DisplayName, marker, ship, wait,
            plan?.TransferTime, plan?.TotalDeltaV,
            !unstableApproach && ReferenceEquals(_mapWindowForecastPlan, plan) ? _mapWindowEncounter : null,
            wait is not null && rule.CanJump && blocked is null,
            (wait is not null || arrived) && blocked is null && !unstableApproach, arrived, blocked ?? why);
    }

    private string? MapWindowBlocked(bool es)
    {
        if (_paused) return es ? "Vuelo en pausa." : "Flight paused.";
        if (Piloting) return es ? "Cancela el piloto activo antes de avanzar." : "Cancel the active pilot before advancing.";
        if (_sim.Throttle > 0) return es ? "Pon el empuje a cero." : "Set throttle to zero.";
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
        if (MapWindowBlocked(es) is { } block)
        {
            _hud.ShowMessage(block);
            return true;
        }

        var jump = WindowJump.TryPlan(_plan, _sim.Time, WindowJump.MaxJumpSeconds);
        double planned = jump.Time - _sim.Time;
        ApplyWindowKey(key, shifted, _sim, _plan, out double elapsed, out string message);
        if (jump.CanJump)
        {
            Warp.Reset();
            _sim.Warp.Reset();
            _mapWindowArrived = elapsed > 0 && System.Math.Abs(planned - elapsed) <= 0.001;
            _mapWindowArrivalTarget = _target;
            _mapWindowArrivalBody = _sim.CurrentBody;
            _mapWindowArrivalFlight = _sim;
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
        if (ReadMapTransferWindow(GetViewport().GetVisibleRect().Size, false)?.CanAssist != true) return;
        if (ApplyTransferKey(KeyMap.KeyFor(KeyAction.Transfer), _sim, _vessel, _target, _plan, out var pilot, out string message))
            HandleTransferOutcome(pilot, message);
    }
}
