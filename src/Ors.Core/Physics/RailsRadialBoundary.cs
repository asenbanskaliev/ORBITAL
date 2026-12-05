using Ors.Core.Orbital;

namespace Ors.Core.Physics;

/// <summary>Corte geométrico del descenso, independiente de la frecuencia de muestreo.</summary>
public static class RailsRadialBoundary
{
    /// <summary>
    /// Primer cruce entrante del radio durante el intervalo. Una órbita
    /// cerrada puede cruzarlo en una vuelta posterior; en una abierta sólo
    /// interesa el periapsis futuro. Devuelve infinito si no se cruza.
    /// No modifica el estado de vuelo ni resuelve encuentros con otros cuerpos.
    /// </summary>
    public static double FirstDescendingCrossing(ConicOrbit orbit, double radius, double from, double to)
    {
        ArgumentNullException.ThrowIfNull(orbit);
        if (!double.IsFinite(radius) || !(radius > 0) || !double.IsFinite(from)
            || !double.IsFinite(to) || !(to > from) || orbit.Periapsis >= radius)
            return double.PositiveInfinity;

        if (orbit.IsClosed)
        {
            if (!(orbit.Apoapsis > radius) || !(orbit.Eccentricity > 0))
                return double.PositiveInfinity;
            double cosine = (orbit.SemiLatusRectum / radius - 1) / orbit.Eccentricity;
            if (!double.IsFinite(cosine) || cosine is < -1 or > 1)
                return double.PositiveInfinity;
            double anomaly = -orbit.Direction * Math.Acos(cosine);
            double crossing = orbit.NextTimeAtTrueAnomaly(from, anomaly);
            return crossing > from && crossing <= to ? crossing : double.PositiveInfinity;
        }

        // Para hipérbolas no hay vuelta siguiente; el radio decrece
        // monótonamente hasta el periapsis. Acotamos el primer cruce.
        double periTime = orbit.PeriapsisPassageTime;
        if (!(periTime > from) || !double.IsFinite(periTime)) return double.PositiveInfinity;
        double low = from, high = Math.Min(to, periTime);
        if (orbit.PositionAt(low).Magnitude <= radius || orbit.PositionAt(high).Magnitude > radius)
            return double.PositiveInfinity;
        for (int i = 0; i < 48; i++)
        {
            double mid = low + (high - low) / 2;
            if (!(mid > low && mid < high)) break;
            if (orbit.PositionAt(mid).Magnitude <= radius) high = mid;
            else low = mid;
        }
        return high > from && high <= to ? high : double.PositiveInfinity;
    }

    /// <summary>Primer cruce saliente de un radio, aunque dure menos de una muestra.</summary>
    public static double FirstAscendingCrossing(ConicOrbit orbit, double radius, double from, double to)
    {
        ArgumentNullException.ThrowIfNull(orbit);
        if (!double.IsFinite(radius) || !(radius > 0) || !double.IsFinite(from)
            || !double.IsFinite(to) || !(to > from) || orbit.Periapsis >= radius)
            return double.PositiveInfinity;

        if (orbit.IsClosed)
        {
            if (!(orbit.Apoapsis > radius) || !(orbit.Eccentricity > 0))
                return double.PositiveInfinity;
            double cosine = (orbit.SemiLatusRectum / radius - 1) / orbit.Eccentricity;
            if (!double.IsFinite(cosine) || cosine is < -1 or > 1)
                return double.PositiveInfinity;
            double anomaly = orbit.Direction * Math.Acos(cosine);
            double crossing = orbit.NextTimeAtTrueAnomaly(from, anomaly);
            return crossing > from && crossing <= to ? crossing : double.PositiveInfinity;
        }

        double low = Math.Max(from, orbit.PeriapsisPassageTime), high = to;
        if (!(high > low) || !double.IsFinite(low)
            || orbit.PositionAt(low).Magnitude > radius || orbit.PositionAt(high).Magnitude < radius)
            return double.PositiveInfinity;
        for (int i = 0; i < 48; i++)
        {
            double mid = low + (high - low) / 2;
            if (!(mid > low && mid < high)) break;
            if (orbit.PositionAt(mid).Magnitude >= radius) high = mid;
            else low = mid;
        }
        return high > from && high <= to ? high : double.PositiveInfinity;
    }
}
