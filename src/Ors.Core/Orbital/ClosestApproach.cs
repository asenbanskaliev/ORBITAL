using Ors.Core.Numerics;
using Ors.Core.World;

namespace Ors.Core.Orbital;

/// <summary>Estimación geométrica, sin propulsión, arrastre ni terreno.</summary>
public readonly record struct ApproachEstimate(
    PredictedSegment Segment, double Time, double Distance, double RelativeSpeed, bool ResolutionLimited);

/// <summary>
/// Mínimo muestreado de la distancia al centro del destino en los tramos
/// disponibles. Refina los mínimos locales; no garantiza el mínimo global.
/// No se extrapola más allá de la predicción ni se inventa una captura.
/// </summary>
public static class ClosestApproach
{
    public const int MinSamples = 64;
    public const int MaxSamples = 512;
    public const int RefineIterations = 24;

    public static ApproachEstimate? Estimate(IReadOnlyList<PredictedSegment> segments,
        CelestialBody target, double now)
    {
        ArgumentNullException.ThrowIfNull(segments);
        ArgumentNullException.ThrowIfNull(target);
        if (!double.IsFinite(now)) return null;
        ApproachEstimate? best = null;
        bool limited = false;

        foreach (var segment in segments)
        {
            if (!SystemFlightPath.TrySlice(segment, now, out var slice)) continue;
            double period = segment.Orbit.IsClosed ? segment.Orbit.Period : double.PositiveInfinity;
            if (target != segment.Body && target.Orbit is { IsClosed: true } targetOrbit)
                period = Math.Min(period, targetOrbit.Period);
            double span = slice.End - slice.Start;
            double desired = double.IsFinite(period) && period > 0
                ? Math.Max(MinSamples, 64 * span / period) : MinSamples;
            int samples = (int)Math.Clamp(desired, MinSamples, MaxSamples);
            limited |= desired > MaxSamples;
            double step = span / samples;
            if (!(step > 0) || !double.IsFinite(step)) continue;

            double Distance(double t)
            {
                var offset = segment.Body.PositionRelativeTo(target, t) + segment.Orbit.PositionAt(t);
                return MathUtil.IsFinite(offset) ? offset.Magnitude : double.PositiveInfinity;
            }

            void Consider(double t, double d)
            {
                if (!double.IsFinite(d) || best is { } old && d >= old.Distance) return;
                var velocity = segment.Body.VelocityRelativeTo(target, t) + segment.Orbit.VelocityAt(t);
                if (!MathUtil.IsFinite(velocity)) return;
                best = new(segment, t, d, velocity.Magnitude, false);
            }

            double prevTime = slice.Start;
            double prev = Distance(prevTime);
            Consider(prevTime, prev);
            double midTime = slice.Start + step;
            double mid = Distance(midTime);
            Consider(midTime, mid);
            for (int i = 2; i <= samples; i++)
            {
                double nextTime = i == samples ? slice.End : slice.Start + step * i;
                double next = Distance(nextTime);
                Consider(nextTime, next);
                if (double.IsFinite(mid) && mid <= prev && mid <= next && (mid < prev || mid < next))
                {
                    double low = prevTime, high = nextTime;
                    // La búsqueda queda dentro del mínimo local muestreado.
                    for (int j = 0; j < RefineIterations; j++)
                    {
                        double a = low + (high - low) / 3;
                        double b = high - (high - low) / 3;
                        double da = Distance(a), db = Distance(b);
                        Consider(a, da);
                        Consider(b, db);
                        if (da <= db) high = b; else low = a;
                    }
                }
                prevTime = midTime; prev = mid;
                midTime = nextTime; mid = next;
            }
        }

        return best is { } value ? value with { ResolutionLimited = limited } : null;
    }
}
