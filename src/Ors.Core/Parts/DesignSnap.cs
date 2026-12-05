using Ors.Core.Numerics;

namespace Ors.Core.Parts;

public enum DesignPlacementMode { Grid, Magnet, Free }

/// <summary>Una sola posición para la guía y la colocación definitiva.</summary>
public static class DesignSnap
{
    public const double Reach = .45;
    public const double AlignReach = .18;

    public static Vec2d? Resolve(Vec2d pointer, double width, double height,
        IReadOnlyList<GridRect> occupied, DesignPlacementMode mode, bool mirror)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        if (!MathUtil.IsFinite(pointer) || !double.IsFinite(width) || !double.IsFinite(height)
            || width <= 0 || height <= 0) return null;
        if (mode == DesignPlacementMode.Free) return pointer;
        var grid = new Vec2d(Math.Floor(pointer.X), Math.Floor(pointer.Y));
        if (mode != DesignPlacementMode.Magnet || occupied.Count == 0) return grid;
        // Sólo se comprueban los 16 candidatos más cercanos, con orden estable
        // y radio acotado: el imán no desplaza una pieza lejos del cursor.
        var candidates = new List<(Vec2d Point, double Distance)>(16);
        foreach (var r in occupied)
        {
            double y = Align(pointer.Y, r.MinY, r.MaxY, height);
            double x = Align(pointer.X, r.MinX, r.MaxX, width);
            Add(new Vec2d(r.MinX - width, y));
            Add(new Vec2d(r.MaxX, y));
            Add(new Vec2d(x, r.MinY - height));
            Add(new Vec2d(x, r.MaxY));
        }
        foreach (var candidate in candidates)
        {
            var p = candidate.Point;
            var primary = new GridRect(p.X, p.Y, p.X + width, p.Y + height);
            double mx = -p.X - width;
            GridRect? other = mirror && Math.Abs(mx - p.X) >= 1e-9
                ? new GridRect(mx, p.Y, mx + width, p.Y + height) : null;
            if (DesignPlacement.Assess(occupied, primary, other) == DesignPlacementReason.Fits)
                return p;
        }
        return grid;

        void Add(Vec2d p)
        {
            double distance = (p - pointer).Magnitude;
            if (!double.IsFinite(distance) || distance > Reach) return;
            int index = candidates.FindIndex(c => distance < c.Distance);
            if (index < 0) index = candidates.Count;
            if (index >= 16) return;
            candidates.Insert(index, (p, distance));
            if (candidates.Count > 16) candidates.RemoveAt(16);
        }
    }

    private static double Align(double cursor, double min, double max, double size)
    {
        double value = Math.Clamp(cursor, min - size, max);
        double best = AlignReach;
        foreach (double aligned in new[] { min, max - size, (min + max - size) * .5 })
        {
            double distance = Math.Abs(aligned - cursor);
            if (distance <= best)
            {
                value = aligned;
                best = distance;
            }
        }
        return value;
    }
}
