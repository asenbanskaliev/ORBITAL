namespace Ors.Core.Parts;

/// <summary>Datos de dibujo derivados exclusivamente de la geometría del borrador.</summary>
public sealed class DesignGeometryPreview
{
    private readonly record struct GeometryKey(int Id, PartDefinition Definition, double X, double Y,
        int Rotation, bool Attached)
    {
        public static GeometryKey From(PartInstance p) =>
            new(p.Id, p.Definition, p.GridX, p.GridY, p.Rotation, p.Attached);
    }

    private Vessel? _vessel;
    private GeometryKey[] _keys = [];
    private readonly Dictionary<int, double> _widths = new();
    private readonly HashSet<int> _disconnected = new();
    public IReadOnlyList<GridRect> Occupied { get; private set; } = Array.Empty<GridRect>();
    public int RebuildCount { get; private set; }

    /// <summary>
    /// Comprobación lineal sin asignaciones en el caso estable. Detecta incluso
    /// ediciones directas, cambios de definición y sustitución del borrador.
    /// No conserva informes localizados ni magnitudes de combustible.
    /// </summary>
    public bool Refresh(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        var parts = vessel.Parts;
        bool same = ReferenceEquals(vessel, _vessel) && parts.Count == _keys.Length;
        if (same)
            for (int i = 0; i < parts.Count; i++)
                if (_keys[i] != GeometryKey.From(parts[i]))
                {
                    same = false;
                    break;
                }
        if (same) return false;

        var report = vessel.Validate();
        _disconnected.Clear();
        _disconnected.UnionWith(report.DisconnectedPartIds);
        _widths.Clear();
        foreach (var part in AdaptationRules.AdaptablePieces(vessel))
            _widths[part.Id] = AdaptationRules.AdaptedWidth(vessel, part);

        Occupied = Array.AsReadOnly(parts.Where(p => p.Attached).Select(GridRect.Of).ToArray());
        _keys = parts.Select(GeometryKey.From).ToArray();
        _vessel = vessel;
        RebuildCount++;
        return true;
    }

    public bool IsDisconnected(int id) => _disconnected.Contains(id);
    public bool TryAdaptedWidth(int id, out double width) => _widths.TryGetValue(id, out width);
}
