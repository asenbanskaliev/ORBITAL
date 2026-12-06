using Ors.Core.Numerics;
using Ors.Core.Parts;

namespace Ors.Core.Physics;

/// <summary>Intervalo tangencial de la geometría 2D del juego.</summary>
public readonly record struct PadInterval(double Min, double Max);

/// <summary>
/// Proyección de los rectángulos lógicos unidos al montaje sobre un marco local
/// de rampa 2D. No mueve la nave, no resuelve impactos y no mide efectos visuales.
/// </summary>
public sealed class LaunchPadFootprint
{
    // Tolera el redondeo de giros de cuarto de vuelta y la resta de posiciones
    // del mundo. Rozar o tocar por una esquina no cuenta como penetración.
    private const double Epsilon = 1e-7;
    private readonly List<Vec2d[]> _colliders;

    private LaunchPadFootprint(List<Vec2d[]> colliders)
    {
        _colliders = colliders;
        if (colliders.Count == 0) return;
        var points = colliders.SelectMany(corners => corners);
        Bounds = new GridRect(points.Min(p => p.X), points.Min(p => p.Y),
            points.Max(p => p.X), points.Max(p => p.Y));
    }

    /// <summary>Envolvente para holgura; eje X a lo largo de la rampa, Y hacia fuera.</summary>
    public GridRect? Bounds { get; }

    /// <param name="parts">Piezas del plano; sólo se proyectan las unidas.</param>
    /// <param name="padAnchor">Punto fijo de la rampa en el mundo del juego.</param>
    /// <param name="localCenterOfMass">Centro de masa en coordenadas locales del plano.</param>
    /// <param name="worldCenterOfMass">Centro de masa en el marco del cuerpo actual.</param>
    /// <param name="outwardAngle">Ángulo absoluto del eje Y local de la rampa.</param>
    /// <param name="shipAngle">Ángulo absoluto del eje X local de la nave.</param>
    public static LaunchPadFootprint Project(IEnumerable<PartInstance> parts, Vec2d padAnchor,
        Vec2d localCenterOfMass, Vec2d worldCenterOfMass, double outwardAngle, double shipAngle = 0)
    {
        ArgumentNullException.ThrowIfNull(parts);

        // Marco local de mano derecha: +X gira 90° en sentido horario desde
        // fuera. La proyección a pantalla puede invertir el eje horizontal.
        double frameAngle = outwardAngle - Math.PI / 2;
        Vec2d center = (worldCenterOfMass - padAnchor).Rotate(-frameAngle);
        double relativeAngle = shipAngle - frameAngle;
        Vec2d Map(double x, double y) => center + (new Vec2d(x, y) - localCenterOfMass).Rotate(relativeAngle);

        var colliders = new List<Vec2d[]>();
        foreach (var part in parts)
        {
            if (!part.Attached) continue;
            var rect = GridRect.Of(part);
            if (!(rect.Area > 0)) continue;
            colliders.Add([Map(rect.MinX, rect.MinY), Map(rect.MaxX, rect.MinY),
                Map(rect.MaxX, rect.MaxY), Map(rect.MinX, rect.MaxY)]);
        }
        return new LaunchPadFootprint(colliders);
    }

    /// <summary>
    /// Proyección tangencial de la banda que empieza en el punto más bajo.
    /// No une apoyos separados por un hueco. Cero representa el borde inferior.
    /// </summary>
    public IReadOnlyList<PadInterval> LowProjection(double depth)
    {
        if (!double.IsFinite(depth) || depth < 0)
            throw new ArgumentOutOfRangeException(nameof(depth));
        if (Bounds is not { } bounds) return Array.Empty<PadInterval>();
        var spans = new List<PadInterval>();
        double ceiling = bounds.MinY + depth;

        // Se recortan las aristas antes de medir sus X. Tomar toda la anchura
        // de un rectángulo inclinado tocaría una zona que no tiene apoyo.
        foreach (var corners in _colliders)
        {
            double left = double.PositiveInfinity, right = double.NegativeInfinity;
            void Include(double x) { left = Math.Min(left, x); right = Math.Max(right, x); }
            for (int i = 0; i < corners.Length; i++)
            {
                Vec2d p = corners[i], q = corners[(i + 1) % corners.Length];
                bool below = p.Y <= ceiling + Epsilon, nextBelow = q.Y <= ceiling + Epsilon;
                if (below) Include(p.X);
                if (below != nextBelow)
                {
                    double t = Math.Clamp((ceiling - p.Y) / (q.Y - p.Y), 0, 1);
                    Include(p.X + (q.X - p.X) * t);
                }
            }
            if (left <= right) spans.Add(new PadInterval(left, right));
        }

        var merged = new List<PadInterval>();
        foreach (var item in spans.OrderBy(i => i.Min))
        {
            if (merged.Count == 0 || item.Min > merged[^1].Max + Epsilon)
                merged.Add(item);
            else
                merged[^1] = merged[^1] with { Max = Math.Max(merged[^1].Max, item.Max) };
        }
        return merged.AsReadOnly();
    }

    /// <summary>Penetración de área positiva contra una caja alineada en la rampa.</summary>
    public bool Overlaps(GridRect box)
    {
        if (!(box.Area > 0) || Bounds is not { } bounds || !bounds.Overlaps(box, Epsilon))
            return false;
        Vec2d[] barrier = [new(box.MinX, box.MinY), new(box.MaxX, box.MinY),
            new(box.MaxX, box.MaxY), new(box.MinX, box.MaxY)];
        foreach (var corners in _colliders)
        {
            if (IntersectsOnAxis(corners, barrier, Vec2d.Right)
                && IntersectsOnAxis(corners, barrier, Vec2d.Up)
                && IntersectsOnAxis(corners, barrier, (corners[1] - corners[0]).Normalized)
                && IntersectsOnAxis(corners, barrier, (corners[3] - corners[0]).Normalized))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Penetración durante una traslación lineal de una caja sin girar,
    /// con el montaje inmóvil en el marco de la rampa. Un roce se permite.
    /// No aproxima ni comprueba el arco de un brazo que cambia de orientación.
    /// </summary>
    public bool SweepOverlaps(GridRect box, Vec2d displacement)
    {
        if (!IsFiniteBox(box))
            throw new ArgumentOutOfRangeException(nameof(box), "La caja debe ser finita.");
        if (!IsFiniteBox(new GridRect(box.MinX + displacement.X, box.MinY + displacement.Y,
            box.MaxX + displacement.X, box.MaxY + displacement.Y)))
            throw new ArgumentOutOfRangeException(nameof(displacement), "El recorrido debe ser finito.");
        if (!(box.Area > 0) || _colliders.Count == 0) return false;

        Vec2d[] moving = [new(box.MinX, box.MinY), new(box.MaxX, box.MinY),
            new(box.MaxX, box.MaxY), new(box.MinX, box.MaxY)];
        foreach (var corners in _colliders)
        {
            double enter = 0, exit = 1;
            if (ClipTime(corners, moving, displacement, Vec2d.Right, ref enter, ref exit)
                && ClipTime(corners, moving, displacement, Vec2d.Up, ref enter, ref exit)
                && ClipTime(corners, moving, displacement, (corners[1] - corners[0]).Normalized, ref enter, ref exit)
                && ClipTime(corners, moving, displacement, (corners[3] - corners[0]).Normalized, ref enter, ref exit))
                return true;
        }

        return false;
    }

    private static bool IsFiniteBox(GridRect box)
        => double.IsFinite(box.MinX) && double.IsFinite(box.MaxX)
        && double.IsFinite(box.MinY) && double.IsFinite(box.MaxY);

    private static bool ClipTime(Vec2d[] fixedShape, Vec2d[] moving, Vec2d displacement,
        Vec2d axis, ref double enter, ref double exit)
    {
        var anchor = Span(fixedShape, axis);
        var slide = Span(moving, axis);
        if (anchor.Max - anchor.Min <= Epsilon || slide.Max - slide.Min <= Epsilon)
            return false;

        // Solapamiento estricto: los intervalos proyectados se tienen que
        // cruzar a la vez en todos los ejes, no sólo en puntos distintos
        // de un recorrido. t=0 es el inicio y t=1 es el final.
        double speed = Vec2d.Dot(displacement, axis);
        if (speed == 0) return Penetration(anchor, slide) > Epsilon;
        double first = (anchor.Min + Epsilon - slide.Max) / speed;
        double last = (anchor.Max - Epsilon - slide.Min) / speed;
        enter = Math.Max(enter, Math.Min(first, last));
        exit = Math.Min(exit, Math.Max(first, last));
        return enter < exit;
    }

    private static PadInterval Span(Vec2d[] points, Vec2d direction)
    {
        double min = Vec2d.Dot(points[0], direction), max = min;
        for (int i = 1; i < points.Length; i++)
        {
            double d = Vec2d.Dot(points[i], direction);
            min = Math.Min(min, d);
            max = Math.Max(max, d);
        }
        return new PadInterval(min, max);
    }

    private static double Penetration(PadInterval a, PadInterval b)
        => Math.Min(a.Max, b.Max) - Math.Max(a.Min, b.Min);

    private static bool IntersectsOnAxis(Vec2d[] a, Vec2d[] b, Vec2d axis)
        => Penetration(Span(a, axis), Span(b, axis)) > Epsilon;
}
