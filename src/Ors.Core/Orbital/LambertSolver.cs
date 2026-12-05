using Ors.Core.Numerics;

namespace Ors.Core.Orbital;

public enum LambertRejection
{
    InvalidInput, CollinearGeometry, OutsideSearch, NumericalFailure
}

public readonly record struct LambertSolution(Vec2d DepartureVelocity, Vec2d ArrivalVelocity);
public readonly record struct LambertResult(LambertSolution? Solution, LambertRejection? Rejection);

/// <summary>
/// Lambert plano de cero revoluciones mediante variables universales.
/// No resuelve geometría colineal ni ramas de múltiples revoluciones.
/// Las unidades se normalizan antes de resolver y se restituyen al terminar.
/// </summary>
public static class LambertSolver
{
    public static LambertResult Solve(Vec2d from, Vec2d to, double seconds, double mu, int direction)
    {
        if (!MathUtil.IsFinite(from) || !MathUtil.IsFinite(to)
            || !double.IsFinite(seconds) || seconds <= 0
            || !double.IsFinite(mu) || mu <= 0 || direction is not (1 or -1))
            return Fail(LambertRejection.InvalidInput);

        double scale = Math.Max(from.Magnitude, to.Magnitude);
        if (!double.IsFinite(scale) || scale <= 0) return Fail(LambertRejection.InvalidInput);
        double speedScale = Math.Sqrt(mu / scale);
        double timeScale = scale / speedScale;
        double target = seconds / timeScale;
        if (!double.IsFinite(target) || target <= 0 || !double.IsFinite(speedScale) || speedScale <= 0)
            return Fail(LambertRejection.InvalidInput);

        Vec2d p = from / scale, q = to / scale;
        double r1 = p.Magnitude, r2 = q.Magnitude;
        if (r1 <= 1e-12 || r2 <= 1e-12) return Fail(LambertRejection.InvalidInput);
        Vec2d u = p / r1, v = q / r2;
        double cos = Math.Clamp(Vec2d.Dot(u, v), -1, 1);
        double sin = Vec2d.Cross(u, v);
        if (Math.Abs(sin) <= 1e-8) return Fail(LambertRejection.CollinearGeometry);
        // El signo selecciona arco corto o largo en el sentido indicado.
        double a = Math.Sign(sin) * direction * Math.Sqrt(r1 * r2 * (1 + cos));
        if (Math.Abs(a) <= 1e-12) return Fail(LambertRejection.CollinearGeometry);

        // Rama de cero vueltas: z por debajo de (2*pi)^2. Para y <= 0
        // el tiempo físico aún no es alcanzable en la rama hiperbólica.
        double lo = -1, hi = 4 * Math.PI * Math.PI - 1e-5;
        double highTime = TimeAt(hi, r1, r2, a, out _);
        if (!double.IsFinite(highTime) || highTime < target)
            return Fail(LambertRejection.OutsideSearch);
        double lowTime = TimeAt(lo, r1, r2, a, out _);
        while (lowTime > target && lo > -4096)
        {
            lo *= 2;
            lowTime = TimeAt(lo, r1, r2, a, out _);
        }
        if (!double.IsFinite(lowTime) || lowTime > target)
            return Fail(LambertRejection.OutsideSearch);

        double z = 0, y = 0, flight = 0;
        for (int i = 0; i < 100; i++)
        {
            z = (lo + hi) / 2;
            flight = TimeAt(z, r1, r2, a, out y);
            if (!double.IsFinite(flight)) return Fail(LambertRejection.NumericalFailure);
            if (Math.Abs(flight - target) <= 1e-12 * target && y > 0) break;
            if (flight < target) lo = z;
            else hi = z;
        }
        if (!(y > 0) || Math.Abs(flight - target) > 1e-9 * target)
            return Fail(LambertRejection.NumericalFailure);

        double f = 1 - y / r1, g = a * Math.Sqrt(y), gdot = 1 - y / r2;
        if (!double.IsFinite(g) || Math.Abs(g) < 1e-14)
            return Fail(LambertRejection.NumericalFailure);
        Vec2d departure = (q - p * f) * (speedScale / g);
        Vec2d arrival = (q * gdot - p) * (speedScale / g);
        if (!MathUtil.IsFinite(departure) || !MathUtil.IsFinite(arrival))
            return Fail(LambertRejection.NumericalFailure);
        return new LambertResult(new LambertSolution(departure, arrival), null);
    }

    private static double TimeAt(double z, double r1, double r2, double a, out double y)
    {
        (double c, double s) = Stumpff(z);
        if (!(c > 0)) { y = double.NaN; return double.NaN; }
        y = r1 + r2 + a * (z * s - 1) / Math.Sqrt(c);
        if (y <= 0) return 0;
        double x = Math.Sqrt(y / c);
        return x * x * x * s + a * Math.Sqrt(y);
    }

    private static (double C, double S) Stumpff(double z)
    {
        // Serie alrededor de cero: evita restar dos números casi iguales.
        if (Math.Abs(z) < 1e-4)
            return (.5 - z / 24 + z * z / 720 - z * z * z / 40320,
                1d / 6 - z / 120 + z * z / 5040 - z * z * z / 362880);
        if (z > 0)
        {
            double r = Math.Sqrt(z);
            return ((1 - Math.Cos(r)) / z, (r - Math.Sin(r)) / (r * r * r));
        }
        double h = Math.Sqrt(-z);
        return ((Math.Cosh(h) - 1) / (-z), (Math.Sinh(h) - h) / (h * h * h));
    }

    private static LambertResult Fail(LambertRejection reason) => new(null, reason);
}
