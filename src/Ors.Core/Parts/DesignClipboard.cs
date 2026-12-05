namespace Ors.Core.Parts;

public enum GroupPasteResult { Ready, Locked, OutOfBounds, Overlap, InvalidRecovery, InvalidGeometry }

/// <summary>Grupo de diseño, sin identificadores de vuelo ni reservas usadas.</summary>
public sealed class DesignClipboard
{
    public const int MaxParts = 256;
    private readonly record struct Piece(PartDefinition Definition, double X, double Y, int Rotation, PartColor? Color);
    private readonly Piece[] _pieces;
    private DesignClipboard(Piece[] pieces) => _pieces = pieces;
    public int Count => _pieces.Length;

    public static DesignClipboard? Capture(Vessel vessel, IEnumerable<int> selected)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        ArgumentNullException.ThrowIfNull(selected);
        var ids = selected.Distinct().Take(MaxParts + 1).ToHashSet();
        if (ids.Count == 0 || ids.Count > MaxParts) return null;
        var parts = vessel.Parts.Where(p => p.Attached && ids.Contains(p.Id)).ToArray();
        if (parts.Length != ids.Count) return null;
        double x = parts.Min(p => p.GridX), y = parts.Min(p => p.GridY);
        if (!double.IsFinite(x) || !double.IsFinite(y)) return null;
        var pieces = parts.Select(p => new Piece(p.Definition, p.GridX - x, p.GridY - y, p.Rotation, p.CustomColor)).ToArray();
        if (pieces.Any(p => !double.IsFinite(p.X) || !double.IsFinite(p.Y))) return null;
        return new DesignClipboard(pieces);
    }

    /// <summary>
    /// Prepara el borrador completo antes de publicarlo. No cambia la nave
    /// recibida en ningún camino, ni duplica el grupo por simetría automática.
    /// No exige que el borrador existente sea lanzable.
    /// </summary>
    public GroupPasteResult Paste(Vessel vessel, double x, double y, Func<string, bool> allowed,
        GridRect? workArea, out Vessel? result, out IReadOnlyList<int> inserted)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        ArgumentNullException.ThrowIfNull(allowed);
        result = null;
        inserted = Array.Empty<int>();
        if (!double.IsFinite(x) || !double.IsFinite(y)) return GroupPasteResult.InvalidGeometry;
        var occupied = vessel.Parts.Where(p => p.Attached).Select(GridRect.Of).ToList();
        foreach (var piece in _pieces)
        {
            if (!allowed(piece.Definition.Id)) return GroupPasteResult.Locked;
            var preview = new PartInstance(0, piece.Definition, x + piece.X, y + piece.Y, piece.Rotation);
            if (PartCell.ErrorOf(preview.GridX, preview.GridY, preview.CurrentMass).Length != 0)
                return GroupPasteResult.InvalidGeometry;
            GridRect rect = GridRect.Of(preview);
            if (workArea is GridRect bounds && (rect.MinX < bounds.MinX || rect.MinY < bounds.MinY
                || rect.MaxX > bounds.MaxX || rect.MaxY > bounds.MaxY))
                return GroupPasteResult.OutOfBounds;
            if (occupied.Any(r => r.Overlaps(rect))) return GroupPasteResult.Overlap;
            occupied.Add(rect);
        }
        var copy = vessel.Clone();
        var newParts = new List<PartInstance>(_pieces.Length);
        foreach (var piece in _pieces)
        {
            var part = copy.AddPart(piece.Definition, x + piece.X, y + piece.Y, piece.Rotation);
            part.CustomColor = piece.Color;
            newParts.Add(part);
        }
        if (newParts.Any(p => p.Definition.Id == CentralRecoveryModule.Id
            && !copy.Parts.Any(capsule => CentralRecoveryModule.Fits(p, capsule))))
            return GroupPasteResult.InvalidRecovery;
        if (copy.InertiaError().Length != 0) return GroupPasteResult.InvalidGeometry;
        result = copy;
        inserted = newParts.Select(p => p.Id).ToArray();
        return GroupPasteResult.Ready;
    }
}
