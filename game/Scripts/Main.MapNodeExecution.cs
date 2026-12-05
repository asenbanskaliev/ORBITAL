using System;
using Godot;
using Ors.Core.Crew;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Settings;

namespace Ors.Game;

public partial class Main
{
    private enum ManeuverGuard
    {
        Ready, Missing, Empty, Invalid, Expired, NoEngine, Covered, Solid, NoFuel
    }

    private static ManeuverGuard CheckManeuverPreflight(FlightSimulator flight, Vessel vessel,
        ManoeuvreNode? node, out double duration)
    {
        duration = 0;
        if (node is null) return ManeuverGuard.Missing;
        if (!double.IsFinite(node.TotalDeltaV) || !double.IsFinite(node.Time) || node.ResultingOrbit is null)
            return ManeuverGuard.Invalid;
        if (node.TotalDeltaV <= BurnAutopilot.CutoffDeltaV)
            return ManeuverGuard.Empty;
        if (node.Time <= flight.Time)
            return ManeuverGuard.Expired;

        double usableThrust = 0;
        double usableFlow = 0;
        bool covered = false;
        foreach (var part in vessel.Parts)
        {
            if (!part.Attached || !part.IsEngine || part.StageIndex != vessel.ActiveStageIndex)
                continue;
            if (CoverageRules.IsCovered(vessel, part))
            {
                if (!part.Definition.SolidFuel) covered = true;
                continue;
            }
            // SetEngines(true) enciende también sólidos expuestos. El piloto
            // de nodo no puede regularlos ni apagarlos: rechazar antes.
            if (part.Definition.SolidFuel)
            {
                if (part.EngineOn || BoosterRules.CanIgnite(part, out _))
                    return ManeuverGuard.Solid;
                continue;
            }
            usableThrust += part.Definition.Thrust;
            usableFlow += part.Definition.MaxMassFlow;
        }

        if (usableFlow <= 0 || usableThrust <= 0)
            return covered ? ManeuverGuard.Covered : ManeuverGuard.NoEngine;
        if (!vessel.HasReachableFuel || !vessel.HasFuelInActiveStage)
            return ManeuverGuard.NoFuel;

        // Igual ponderación que Vessel.EffectiveIsp y Vessel.MassFlow con los
        // motores líquidos utilizables encendidos. El núcleo sigue calculando
        // la duración, ahora sin mutar el estado de la nave antes de validar.
        duration = node.BurnDuration(usableThrust / usableFlow, usableFlow, vessel.TotalMass);
        if (!double.IsFinite(duration) || duration <= 0)
            return ManeuverGuard.Invalid;
        return node.Time - duration * .5 <= flight.Time
            ? ManeuverGuard.Expired : ManeuverGuard.Ready;
    }

    private static string ManeuverPreflightMessage(ManeuverGuard guard) => guard switch
    {
        ManeuverGuard.Missing => StageText("No hay ningun nodo planificado (N para crear uno).", "No maneuver node is planned."),
        ManeuverGuard.Empty => StageText("Ajusta el Δv antes de ejecutar.", "Set the Δv before executing."),
        ManeuverGuard.Invalid => StageText("El plan no calcula una quema válida.", "The plan does not produce a valid burn."),
        ManeuverGuard.Expired => StageText("El momento de la quema pasó. Crea otro nodo.", "The burn time passed. Create another node."),
        ManeuverGuard.NoEngine => StageText("Sin motor en la etapa activa no hay quema posible.", "No usable engine in the active stage."),
        ManeuverGuard.Covered => StageText("Motor tapado en la etapa activa.", "Engine obstructed in the active stage."),
        ManeuverGuard.Solid => StageText("La maniobra asistida no controla motores sólidos.", "Assisted maneuvers cannot control solid motors."),
        ManeuverGuard.NoFuel => StageText("No hay combustible utilizable en la etapa activa.", "No usable fuel in the active stage."),
        _ => "",
    };

    private string? ManeuverContextBlock()
    {
        if (_paused || (_sandboxPanel?.IsOpen ?? false) || _hud.MapNamedPlansVisible)
            return StageText("Cierra el panel para ejecutar la maniobra.", "Close the panel to execute the maneuver.");
        if (_sim.Mode is not (FlightMode.Physics or FlightMode.OnRails)
            || CrewRoster.Of(_vessel).Outside is not null)
            return StageText("La nave no está disponible para maniobrar.", "The vessel is not available to maneuver.");
        if (StageAssistanceBlock() is { } blocked) return blocked;
        if (Piloting)
            return StageText("Ya hay un piloto asistido al mando.", "Another autopilot is already in control.");
        return null;
    }

    private string? ReadMapManeuverExecution()
    {
        if (ManeuverContextBlock() is { } blocked) return blocked;
        var guard = CheckManeuverPreflight(_sim, _vessel, _node, out _);
        return guard == ManeuverGuard.Ready ? null : ManeuverPreflightMessage(guard);
    }

    private bool UseMapManeuverExecution()
    {
        if (!_renderer.MapMode || _renderer.SystemView || ReadMapManeuverExecution() is not null)
            return false;
        return HandleManeuverInput(KeyMap.KeyFor(KeyAction.Manoeuvre)) && _burnPilot is not null;
    }

    private bool CancelMapManeuver()
    {
        if (!_renderer.MapMode || _renderer.SystemView || _paused || _burnPilot is null)
            return false;
        if (!ApplyNodeKey(KeyMap.KeyFor(KeyAction.NodeClear), _sim,
                new NodePlan(_nodeOrbit, _nodeTime, _nodePrograde, _nodeRadial),
                out var plan, out bool clear, out string message))
            return false;
        HandleNodeOutcome(plan, clear, message);
        return _burnPilot is null;
    }

    private bool HandleManeuverInput(Key key)
    {
        if (KeyMap.ActionFor(key) != KeyAction.Manoeuvre) return false;
        if (ManeuverContextBlock() is { } blocked)
        {
            _hud.ShowMessage(blocked);
            return true;
        }

        if (ApplyManoeuvreKey(key, _sim, _vessel, _node, out var pilot, out string message))
            HandleManoeuvreOutcome(pilot, message);
        return true;
    }
}
