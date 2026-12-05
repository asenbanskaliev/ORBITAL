using Ors.Core.Numerics;
using Ors.Core.Orbital;

namespace Ors.Core.World;

/// <summary>Lectura de la predicción del juego para Vista Sistema, no efemérides ni integración física.</summary>
public static class SystemFlightPath
{
    public readonly record struct Slice(PredictedSegment Segment, double Start, double End);

    public static bool TrySlice(PredictedSegment segment, double now, out Slice slice)
    {
        slice = default;
        if (!double.IsFinite(now) || !double.IsFinite(segment.StartTime) || !double.IsFinite(segment.EndTime))
            return false;
        double start = Math.Max(now, segment.StartTime);
        if (segment.EndTime <= start)
            return false;
        slice = new(segment, start, segment.EndTime);
        return true;
    }

    /// <summary>Nave y foco se evalúan al mismo instante, incluso después de un encuentro.</summary>
    public static Vec2d PositionInFocus(Slice slice, CelestialBody focus, double time)
        => slice.Segment.Body.SolarSystemPosition(time) - focus.SolarSystemPosition(time)
           + slice.Segment.Orbit.PositionAt(time);

    public static Vec2d VelocityInFocus(CelestialBody body, CelestialBody focus, Vec2d localVelocity, double time)
        => body.SolarSystemVelocity(time) - focus.SolarSystemVelocity(time) + localVelocity;

    /// <summary>Una intersección gráfica no proporciona un evento. Sólo NextBody del predictor.</summary>
    public static (CelestialBody Body, double Time)? NextInfluence(Slice slice)
        => slice.Segment.NextBody is { } next ? (next, slice.End) : null;
}
