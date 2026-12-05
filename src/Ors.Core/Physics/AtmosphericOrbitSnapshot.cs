using Ors.Core.Orbital;

namespace Ors.Core.Physics;

public enum AtmosphericExitKind
{
    Unknown,
    StartedInside,
    OpenToOpen,
    OpenToClosed,
    ClosedToOpen,
    ClosedLowerApoapsis,
    ClosedWithoutLowerApoapsis
}

/// <summary>Estado osculador medido: no supone que la siguiente vuelta sea segura.</summary>
public readonly record struct AtmosphericOrbitSnapshot(
    bool IsClosed, double SpecificEnergy, double Periapsis, double? Apoapsis)
{
    internal static AtmosphericOrbitSnapshot? Capture(FlightSimulator sim)
    {
        if (sim.CurrentOrbit is not { } orbit) return null;
        double energy = orbit.Origin.SpecificEnergy(orbit.GravitationalParameter);
        if (!double.IsFinite(energy) || !double.IsFinite(orbit.Periapsis)) return null;
        double? apoapsis = orbit.IsClosed && double.IsFinite(orbit.Apoapsis) ? orbit.Apoapsis : null;
        return new(orbit.IsClosed, energy, orbit.Periapsis, apoapsis);
    }

    /// <summary>
    /// Clasifica el cambio orbital observado, no su causa. Para declarar
    /// aerocaptura pura haría falta descartar también empuje, separación,
    /// RCS y otros cambios externos durante toda la pasada.
    /// </summary>
    public static AtmosphericExitKind Compare(AtmosphericOrbitSnapshot? entry,
        AtmosphericOrbitSnapshot? exit, bool startedInside)
    {
        if (startedInside) return AtmosphericExitKind.StartedInside;
        if (entry is not { } before || exit is not { } after) return AtmosphericExitKind.Unknown;
        if (!before.IsClosed) return after.IsClosed ? AtmosphericExitKind.OpenToClosed : AtmosphericExitKind.OpenToOpen;
        if (!after.IsClosed) return AtmosphericExitKind.ClosedToOpen;
        if (before.Apoapsis is not double a || after.Apoapsis is not double b)
            return AtmosphericExitKind.Unknown;
        double tolerance = Math.Max(1, Math.Abs(a) * 1e-8);
        return b < a - tolerance ? AtmosphericExitKind.ClosedLowerApoapsis
            : AtmosphericExitKind.ClosedWithoutLowerApoapsis;
    }
}
