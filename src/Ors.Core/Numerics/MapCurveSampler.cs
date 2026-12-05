namespace Ors.Core.Numerics;

/// <summary>Subdivisión de una curva proyectada en píxeles, con presupuesto fijo.</summary>
public static class MapCurveSampler
{
    public const int SeedSegments = 16;
    public const int MaxDepth = 4;
    public const int MaxSamples = SeedSegments * (1 << (MaxDepth + 1)) + 1;
    public const double MaxChordPixels = 48;
    public const double ChordTolerancePixels = .75;

    public readonly record struct Report(int Samples, int Segments, bool Limited);

    /// <summary>
    /// Muestreo adaptativo en el espacio de pantalla. Un punto nulo separa
    /// partes de la curva no representables. El error se estima en el punto
    /// medio, no es una garantía matemática para funciones arbitrarias.
    /// </summary>
    public static Report Draw(double start, double end, Func<double, Vec2d?> project,
        Vec2d min, Vec2d max, Action<Vec2d, Vec2d> emit)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(emit);
        if (!double.IsFinite(start) || !double.IsFinite(end) || end <= start
            || !MathUtil.IsFinite(min) || !MathUtil.IsFinite(max)
            || min.X >= max.X || min.Y >= max.Y)
            return default;

        int samples = 0, segments = 0;
        bool limited = false;
        Vec2d? Sample(double time)
        {
            samples++;
            var p = project(time);
            return p is { } point && MathUtil.IsFinite(point) ? point : null;
        }

        double previousTime = start;
        Vec2d? previous = Sample(start);
        for (int i = 1; i <= SeedSegments; i++)
        {
            double nextTime = i == SeedSegments ? end : start + (end - start) * i / SeedSegments;
            Vec2d? next = Sample(nextTime);
            Split(previousTime, previous, nextTime, next, 0);
            previousTime = nextTime;
            previous = next;
        }
        return new(samples, segments, limited);

        void Split(double t0, Vec2d? a, double t1, Vec2d? b, int depth)
        {
            double tm = t0 + (t1 - t0) * .5;
            if (!(tm > t0 && tm < t1)) return;
            Vec2d? middle = Sample(tm);
            if (a is null && b is null && middle is null) return;

            bool subdivide;
            if (a is { } p && b is { } q && middle is { } m)
            {
                Vec2d chord = q - p;
                double length = chord.Magnitude;
                double deviation = length > 0
                    ? (m - (p + chord * Math.Clamp(Vec2d.Dot(m - p, chord) / chord.SqrMagnitude, 0, 1))).Magnitude
                    : (m - p).Magnitude;

                // Un tramo fuera de pantalla y casi recto no necesita
                // refinamiento por longitud; los que cruzan sí lo necesitan.
                bool intersects = TryClip(p, q, min, max, out _, out _);
                subdivide = deviation > ChordTolerancePixels || intersects && length > MaxChordPixels;
            }
            else subdivide = true;

            if (subdivide && depth < MaxDepth)
            {
                Split(t0, a, tm, middle, depth + 1);
                Split(tm, middle, t1, b, depth + 1);
                return;
            }
            if (subdivide) limited = true;
            if (a is { } from && b is { } to && middle.HasValue
                && TryClip(from, to, min, max, out var clippedFrom, out var clippedTo)
                && (clippedTo - clippedFrom).SqrMagnitude > 1e-8)
            {
                emit(clippedFrom, clippedTo);
                segments++;
            }
        }
    }

    /// <summary>Recorta una cuerda sin descartar cruces cuyos extremos quedan fuera.</summary>
    public static bool TryClip(Vec2d a, Vec2d b, Vec2d min, Vec2d max, out Vec2d from, out Vec2d to)
    {
        from = to = Vec2d.Zero;
        if (!MathUtil.IsFinite(a) || !MathUtil.IsFinite(b)
            || !MathUtil.IsFinite(min) || !MathUtil.IsFinite(max) || min.X > max.X || min.Y > max.Y)
            return false;
        Vec2d delta = b - a;
        if (!MathUtil.IsFinite(delta)) return false;
        double enter = 0, exit = 1;
        if (!Bound(a.X, delta.X, min.X, max.X) || !Bound(a.Y, delta.Y, min.Y, max.Y))
            return false;
        from = a + delta * enter;
        to = a + delta * exit;
        return MathUtil.IsFinite(from) && MathUtil.IsFinite(to);

        bool Bound(double origin, double direction, double lo, double hi)
        {
            if (direction == 0) return origin >= lo && origin <= hi;
            double first = (lo - origin) / direction;
            double last = (hi - origin) / direction;
            if (first > last) (first, last) = (last, first);
            enter = Math.Max(enter, first);
            exit = Math.Min(exit, last);
            return enter <= exit;
        }
    }
}
