using Ors.Core.Numerics;
using Ors.Core.World;

namespace Ors.Core.Physics;

public enum AtmosphericPassOutcome
{
    Active, Exited, Landed, Splashed, Impact, Overheat, BodyChanged
}

/// <summary>Mediciones del modelo de juego, no una certificación de reentrada real.</summary>
public readonly record struct AtmosphericPassReport(
    string BodyCode, bool StartedInside, double StartTime, double EndTime,
    double StartAngleDegrees, double MinimumAltitude, double PeakDynamicPressureKPa,
    double PeakDragAcceleration, double PeakThermalLoad, double DragDissipationKJ,
    AtmosphericPassOutcome Outcome)
{
    public AtmosphericOrbitSnapshot? EntryOrbit { get; init; }
    public AtmosphericOrbitSnapshot? ExitOrbit { get; init; }

    /// <summary>Tipo de cambio observado sólo al salir por el límite atmosférico.</summary>
    public AtmosphericExitKind ExitKind => Outcome == AtmosphericPassOutcome.Exited
        ? AtmosphericOrbitSnapshot.Compare(EntryOrbit, ExitOrbit, StartedInside)
        : AtmosphericExitKind.Unknown;
}

/// <summary>Una pasada activa y la última terminada; sin listas ni historial ilimitado.</summary>
internal sealed class AtmosphericPassTracker
{
    public AtmosphericPassReport? Active { get; private set; }
    public AtmosphericPassReport? Last { get; private set; }

    private static bool Inside(FlightSimulator sim)
        => sim.CurrentBody.IsInsideAtmosphere(sim.RigidBody.Position);

    public void Begin(FlightSimulator sim, bool startedInside)
    {
        if (Active.HasValue || !Inside(sim)) return;
        var rigid = sim.RigidBody;
        Vec2d air = CoRotation.AirRelativeVelocity(sim.CurrentBody, rigid.Position, rigid.Velocity);
        double speed = air.Magnitude;
        double angle = speed > 1e-9
            ? Math.Asin(Math.Clamp(Vec2d.Dot(air, rigid.Position.Normalized) / speed, -1, 1)) * MathUtil.Rad2Deg
            : 0;
        if (!double.IsFinite(angle)) angle = 0;
        Active = new AtmosphericPassReport(sim.CurrentBody.CodeName, startedInside,
            sim.Time, sim.Time, angle, sim.AltitudeAboveSeaLevel,
            0, 0, Math.Max(0, sim.PeakTemperature), 0, AtmosphericPassOutcome.Active)
        {
            EntryOrbit = AtmosphericOrbitSnapshot.Capture(sim)
        };
    }

    public void ObserveDrag(DragResult drag, Vec2d airVelocity, double mass, double dt, bool applied)
    {
        if (Active is not { } pass) return;
        // DragResult conserva el valor histórico rho*v². La presión física
        // convencional es la mitad. Fuerza en kN, trabajo en kJ.
        double pressure = .5 * drag.DynamicPressure;
        double acceleration = applied && mass > 0 ? drag.Force.Magnitude / mass : 0;
        double dissipated = applied ? Math.Max(0, -Vec2d.Dot(drag.Force, airVelocity) * dt) : 0;
        if (!double.IsFinite(pressure) || !double.IsFinite(acceleration)
            || !double.IsFinite(dissipated) || !double.IsFinite(pass.DragDissipationKJ + dissipated))
            return;
        Active = pass with
        {
            PeakDynamicPressureKPa = Math.Max(pass.PeakDynamicPressureKPa, pressure),
            PeakDragAcceleration = Math.Max(pass.PeakDragAcceleration, acceleration),
            DragDissipationKJ = pass.DragDissipationKJ + dissipated,
        };
    }

    public void ObserveThermal(double load)
    {
        if (Active is { } pass && double.IsFinite(load))
            Active = pass with { PeakThermalLoad = Math.Max(pass.PeakThermalLoad, load) };
    }

    public void EndStep(FlightSimulator sim, CelestialBody previousBody)
    {
        if (Active is not { } pass)
        {
            // Si el paso cruza el límite, la primera muestra interior
            // pertenece a una entrada observada, no a una carga o lanzamiento.
            if (sim.Mode == FlightMode.Physics && previousBody == sim.CurrentBody)
                Begin(sim, false);
            return;
        }

        AtmosphericPassOutcome outcome = sim.Mode switch
        {
            FlightMode.Destroyed => sim.LastDestruction == DestructionCause.Overheat
                ? AtmosphericPassOutcome.Overheat : AtmosphericPassOutcome.Impact,
            FlightMode.Landed => AtmosphericPassOutcome.Landed,
            FlightMode.Splashed => AtmosphericPassOutcome.Splashed,
            _ => previousBody != sim.CurrentBody ? AtmosphericPassOutcome.BodyChanged
                : !Inside(sim) ? AtmosphericPassOutcome.Exited : AtmosphericPassOutcome.Active,
        };
        pass = pass with
        {
            EndTime = sim.Time,
            MinimumAltitude = previousBody == sim.CurrentBody
                ? Math.Min(pass.MinimumAltitude, sim.AltitudeAboveSeaLevel) : pass.MinimumAltitude,
            Outcome = outcome,
            ExitOrbit = outcome == AtmosphericPassOutcome.Exited
                ? AtmosphericOrbitSnapshot.Capture(sim) : null,
        };
        if (outcome == AtmosphericPassOutcome.Active) Active = pass;
        else { Last = pass; Active = null; }
    }

    public void Reset() { Active = null; Last = null; }
}
