using Ors.Core.Numerics;

namespace Ors.Core.Orbital;

/// <summary>Coloca un nodo en el siguiente paso de una órbita cerrada por una dirección.</summary>
public static class ManoeuvrePlacement
{
    public static double? NextTime(ConicOrbit orbit, Vec2d direction, double now)
    {
        ArgumentNullException.ThrowIfNull(orbit);
        if (!orbit.IsClosed || !double.IsFinite(now) || !MathUtil.IsFinite(direction)
            || !(direction.Magnitude > 1e-9) || !double.IsFinite(orbit.Period)
            || !(orbit.Period > 0)) return null;
        double anomaly = MathUtil.NormalizeAngle(direction.AngleRadians - orbit.ArgumentOfPeriapsis);
        double earliest = now + Math.Min(1, orbit.Period * .01);
        double time = orbit.NextTimeAtTrueAnomaly(earliest, anomaly);
        return double.IsFinite(time) && time > now && time <= earliest + orbit.Period * 1.000000001
            ? time : null;
    }
}
