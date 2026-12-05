using Ors.Core.Numerics;

namespace Ors.Core.Parts;

public enum DesignPlacementReason
{
    Fits, OverlapExisting, OverlapMirror, Unjoined
}

/// <summary>Evalúa la colocación local; no garantiza que todo el borrador sea lanzable.</summary>
public static class DesignPlacement
{
    public static DesignPlacementReason Assess(IReadOnlyList<GridRect> occupied, GridRect primary, GridRect? mirror)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        if (mirror is GridRect other && primary.Overlaps(other))
            return DesignPlacementReason.OverlapMirror;
        bool firstTouches = false, secondTouches = false;
        foreach (var rect in occupied)
        {
            if (rect.Overlaps(primary) || mirror is GridRect paired && rect.Overlaps(paired))
                return DesignPlacementReason.OverlapExisting;
            firstTouches |= rect.Touches(primary);
            secondTouches |= mirror is GridRect second && rect.Touches(second);
        }
        if (mirror is GridRect m)
        {
            bool joined = primary.Touches(m);
            if (occupied.Count == 0 ? joined : (firstTouches && secondTouches) || (joined && (firstTouches || secondTouches)))
                return DesignPlacementReason.Fits;
            return DesignPlacementReason.Unjoined;
        }
        return occupied.Count == 0 || firstTouches ? DesignPlacementReason.Fits : DesignPlacementReason.Unjoined;
    }

    /// <summary>Centro del contacto geométrico, incluidas esquinas que acepta PartStructure.</summary>
    public static Vec2d? Contact(GridRect a, GridRect b)
    {
        if (!a.Touches(b) || a.Overlaps(b)) return null;
        return new Vec2d((Math.Max(a.MinX, b.MinX) + Math.Min(a.MaxX, b.MaxX)) * .5,
            (Math.Max(a.MinY, b.MinY) + Math.Min(a.MaxY, b.MaxY)) * .5);
    }
}
