using Ors.Core.Parts;

namespace Ors.Core.Persistence;

/// <summary>Historial de borradores del editor, no de partidas de vuelo.</summary>
public sealed class DesignHistory
{
    public const int MaxEntries = 32;
    public const int MaxPartsPerStack = 8192;
    private readonly List<Vessel> _undo = new();
    private readonly List<Vessel> _redo = new();

    public int UndoCount => _undo.Count;
    public int RedoCount => _redo.Count;
    public bool CanUndo => UndoCount > 0;
    public bool CanRedo => RedoCount > 0;

    // La copia preserva identificadores, rotaciones, colores y definiciones
    // escaladas; no se usa el lector de planos que rechaza borradores vacíos.
    public void RecordBefore(Vessel current)
    {
        ArgumentNullException.ThrowIfNull(current);
        _redo.Clear();
        Push(_undo, current);
    }

    public Vessel? Undo(Vessel current) => Move(_undo, _redo, current);
    public Vessel? Redo(Vessel current) => Move(_redo, _undo, current);
    public void Clear() { _undo.Clear(); _redo.Clear(); }

    private static Vessel? Move(List<Vessel> source, List<Vessel> destination, Vessel current)
    {
        ArgumentNullException.ThrowIfNull(current);
        if (source.Count == 0) return null;
        Vessel result = source[^1];
        source.RemoveAt(source.Count - 1);
        Push(destination, current);
        return result;
    }

    private static void Push(List<Vessel> stack, Vessel current)
    {
        if (current.Parts.Count > MaxPartsPerStack)
        {
            // No saltar por encima de una edición que no pudo conservarse.
            stack.Clear();
            return;
        }
        stack.Add(current.Clone());
        while (stack.Count > MaxEntries || stack.Sum(v => v.Parts.Count) > MaxPartsPerStack)
            stack.RemoveAt(0);
    }
}
