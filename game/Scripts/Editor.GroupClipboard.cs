using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    private readonly HashSet<int> _groupSelection = new();
    private Vessel? _groupSelectionVessel;
    private DesignClipboard? _groupClipboard;

    private void RefreshGroupSelection()
    {
        if (!ReferenceEquals(_vessel, _groupSelectionVessel))
        {
            _groupSelection.Clear();
            _groupSelectionVessel = _vessel;
        }
        if (_groupSelection.Count != 0)
            _groupSelection.RemoveWhere(id => !_vessel.Parts.Any(p => p.Id == id && p.Attached));
    }

    private bool HandleGroupInput(InputEventKey key)
    {
        RefreshGroupSelection();
        if (key.Keycode == Key.Escape && _groupSelection.Count != 0
            && !_editorUtility.Visible && !_editorDetails.Visible && !_editorReview.Visible)
        {
            _groupSelection.Clear();
            _notice = string.Empty;
            UpdateStatus(allowTutorialRecord: false);
            return true;
        }
        if (!key.CtrlPressed || key.Keycode is not (Key.C or Key.V)) return false;
        if (key.Echo || _editorUtility.Visible || _editorDetails.Visible || _editorReview.Visible) return true;
        var point = ToGrid(_syntheticPointer ?? GetViewport().GetMousePosition());
        if (key.Keycode == Key.C)
        {
            var single = PartAt(point);
            IEnumerable<int> ids = _groupSelection.Count > 0 ? _groupSelection
                : single is null ? System.Array.Empty<int>() : new[] { single.Id };
            var captured = DesignClipboard.Capture(_vessel, ids);
            if (captured is not null) _groupClipboard = captured;
            _notice = captured is null
                ? DeckText("Selecciona piezas con Ctrl + clic.", "Select parts with Ctrl + click.")
                : DeckText($"Grupo copiado: {captured.Count}.", $"Group copied: {captured.Count}.");
        }
        else if (_groupClipboard is null)
            _notice = DeckText("No hay grupo copiado.", "No copied group.");
        else
        {
            var result = _groupClipboard.Paste(_vessel, System.Math.Floor(point.X), System.Math.Floor(point.Y),
                id => CareerRules.IsUnlocked(_career, id), new GridRect(-GridHalfWidth, GridBottom, GridHalfWidth, GridTop),
                out var draft, out var ids);
            if (result == GroupPasteResult.Ready && draft is not null)
            {
                RecordEditorEdit();
                _vessel = draft;
                _groupSelectionVessel = draft;
                _groupSelection.Clear();
                _groupSelection.UnionWith(ids);
                _notice = DeckText($"Grupo colocado: {ids.Count}.", $"Group placed: {ids.Count}.");
            }
            else _notice = result switch
            {
                GroupPasteResult.Locked => DeckText("Grupo con pieza bloqueada.", "Group contains locked part."),
                GroupPasteResult.OutOfBounds => DeckText("Grupo fuera de la zona.", "Group outside build area."),
                GroupPasteResult.Overlap => DeckText("Grupo superpuesto.", "Group overlaps parts."),
                GroupPasteResult.InvalidRecovery => DeckText("Módulo sin morro válido.", "Recovery module needs nose."),
                _ => DeckText("Geometría de grupo no válida.", "Invalid group geometry."),
            };
        }
        UpdateStatus(allowTutorialRecord: false);
        QueueRedraw();
        return true;
    }

    private void ToggleGroupPiece(Vector2 pointer)
    {
        RefreshGroupSelection();
        var part = PartAt(ToGrid(pointer));
        if (part is null)
            _groupSelection.Clear();
        else if (!_groupSelection.Remove(part.Id))
            _groupSelection.Add(part.Id);
        _notice = _groupSelection.Count == 0 ? string.Empty
            : DeckText($"Selección: {_groupSelection.Count} · Ctrl+C", $"Selected: {_groupSelection.Count} · Ctrl+C");
        UpdateStatus(allowTutorialRecord: false);
        QueueRedraw();
    }

    private void DrawGroupSelection()
    {
        RefreshGroupSelection();
        if (_groupSelection.Count == 0) return;
        foreach (var part in _vessel.Parts)
        {
            if (!part.Attached || !_groupSelection.Contains(part.Id)) continue;
            var bounds = GridRect.Of(part);
            var top = ToScreen(bounds.MinX, bounds.MaxY);
            var bottom = ToScreen(bounds.MaxX, bounds.MinY);
            var rect = new Rect2(top, bottom - top).Grow(2);
            DrawRect(rect, new Color("#12262d"), false, 4);
            DrawRect(rect, new Color("#95e4e6"), false, 2);
            DrawRect(new Rect2(rect.Position, new Vector2(6, 6)), new Color("#95e4e6"));
        }
    }
}
