using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    private Vector2? _placementCursor;
    private Vector2 PlacementCursor => _placementCursor ?? GetViewport().GetMousePosition();

    private DesignPlacementMode _placementMode = DesignPlacementMode.Grid;
    private Button _placementModeButton = null!;

    private void BuildPlacementMode(HBoxContainer row)
    {
        _placementModeButton = DeckButton(row, "EditorPlacementMode", "", CyclePlacementMode);
        _placementModeButton.CustomMinimumSize = new Vector2(70, 24);
        _placementModeButton.AddThemeFontSizeOverride("font_size", 12);
        RefreshPlacementMode();
    }

    private void CyclePlacementMode()
    {
        _placementMode = (DesignPlacementMode)(((int)_placementMode + 1) % 3);
        RefreshPlacementMode();
        QueueRedraw();
    }

    private void RefreshPlacementMode()
    {
        if (_placementModeButton is null) return;
        _placementModeButton.Text = _placementMode switch
        {
            DesignPlacementMode.Magnet => DeckText("Imán", "Snap"),
            DesignPlacementMode.Free => DeckText("Libre", "Free"),
            _ => DeckText("Rejilla", "Grid"),
        };
        string description = _placementMode switch
        {
            DesignPlacementMode.Magnet => DeckText("Encaje a contactos cercanos", "Snap to nearby contacts"),
            DesignPlacementMode.Free => DeckText("Colocación sin redondeo", "Placement without rounding"),
            _ => DeckText("Colocación en la rejilla", "Grid placement"),
        };
        _placementModeButton.AccessibilityName = _placementModeButton.TooltipText =
            description + DeckText(" · Cambiar modo (M)", " · Change mode (M)");
    }

    private Vec2d? PlacementPosition(Vec2d pointer)
    {
        if (_placementMode == DesignPlacementMode.Magnet) _geometryPreview.Refresh(_vessel);
        double width = _rotation % 2 == 0 ? _selected.Width : _selected.Height;
        double height = _rotation % 2 == 0 ? _selected.Height : _selected.Width;
        return DesignSnap.Resolve(pointer, width, height, _geometryPreview.Occupied, _placementMode,
            _symmetry && _selected.Id != CentralRecoveryModule.Id);
    }

    private static bool InsideBuildArea(Vec2d p) => p.X >= -GridHalfWidth && p.X < GridHalfWidth
        && p.Y >= GridBottom && p.Y < GridTop;
}
