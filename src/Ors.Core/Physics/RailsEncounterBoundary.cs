using Ors.Core.Orbital;

namespace Ors.Core.Physics;

/// <summary>Primer corte seguro al aproximarse a una esfera en movimiento.</summary>
internal static class RailsEncounterBoundary
{
    // El presupuesto limita el coste de un cuadro. Si se agota, se devuelve
    // el último instante comprobado: nunca se declara libre lo no examinado.
    private const int MaxSteps = 2048;

    internal static double FirstEntryOrSafeLimit(
        ConicOrbit vessel, ConicOrbit target, double limit, double from, double to)
    {
        if (!(to > from) || !(limit > 0) || !double.IsFinite(limit))
            return double.PositiveInfinity;

        // Cónicas con bandas radiales separadas no pueden encontrarse.
        if (vessel.Periapsis > target.Apoapsis + limit
            || target.Periapsis > vessel.Apoapsis + limit)
            return double.PositiveInfinity;

        static double MaxSpeed(ConicOrbit orbit)
            => Math.Sqrt(orbit.GravitationalParameter * (1 + orbit.Eccentricity) / orbit.Periapsis);
        double speed = (MaxSpeed(vessel) + MaxSpeed(target)) * 1.00001;
        if (!(speed > 0) || !double.IsFinite(speed)) return from;

        // El margen de entrada del simulador es más amplio que este radio.
        // Se corta ligeramente antes de alcanzarlo para evitar pasos asintóticos.
        double tolerance = Math.Max(1e-6, Math.Min(limit * 1e-6, 1));
        double time = from;
        for (int i = 0; i < MaxSteps; i++)
        {
            double distance = (vessel.PositionAt(time) - target.PositionAt(time)).Magnitude;
            if (!double.IsFinite(distance) || distance - limit <= tolerance) return time;

            // En este intervalo ni siquiera la mayor velocidad relativa
            // posible alcanza la esfera. No depende del ángulo de muestreo.
            double safeStep = .8 * (distance - limit) / speed;
            if (safeStep >= to - time) return double.PositiveInfinity;
            double next = time + safeStep;
            if (!(next > time)) return time;
            time = next;
        }
        return time;
    }
}
