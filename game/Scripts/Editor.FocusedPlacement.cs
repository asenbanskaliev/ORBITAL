using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    private enum PlacementHint { Fits, Review, Locked, Neutral }
    private static readonly Color GuideInk = new("#f0eee3");
    private static readonly Color GuideShadow = new("#152128");
    private static readonly Color GuideWarning = new("#ffd18b");

    private PlacementHint _drawnPlacementHint;
    private Vector2 _drawnMarkerCenter;
    private PlacementHint? _drawnMirrorHint;
    private PlacementHint _drawnPrimaryHint;

    private void DrawFocusedPlacement(double x, double y)
    {
        if (x < -GridHalfWidth || x >= GridHalfWidth || y < GridBottom || y >= GridTop
            || _shop.IsOpen || _editorUtility.Visible)
            return;
        double width = _rotation % 2 == 0 ? _selected.Width : _selected.Height;
        double height = _rotation % 2 == 0 ? _selected.Height : _selected.Width;
        var primary = new GridRect(x, y, x + width, y + height);
        var mirror = new GridRect(-x - width, y, -x, y + height);
        bool paired = _selected.Id != CentralRecoveryModule.Id && _symmetry && System.Math.Abs(mirror.MinX - primary.MinX) >= 1e-9;
        PlacementHint hint = PredictPlacement(primary, paired ? mirror : null);
        _drawnPlacementHint = hint;
        var primaryHint = hint;
        var mirrorHint = hint;
        GridRect reasonAt = primary;
        if (paired && hint != PlacementHint.Locked)
        {
            bool firstOutside = OutsideGrid(primary), secondOutside = OutsideGrid(mirror);
            bool firstBlocked = _geometryPreview.Occupied.Any(r => r.Overlaps(primary));
            bool secondBlocked = _geometryPreview.Occupied.Any(r => r.Overlaps(mirror));
            if (firstOutside || secondOutside)
            {
                _drawnPlacementReason = DeckText("Fuera de la rejilla", "Outside build grid");
                MarkSides(firstOutside, secondOutside);
            }
            else if (!primary.Overlaps(mirror) && firstBlocked != secondBlocked)
            {
                _drawnPlacementReason = secondBlocked
                    ? DeckText("El lado espejo está ocupado", "Mirrored side is occupied")
                    : DeckText("El lado del cursor está ocupado", "Cursor side is occupied");
                MarkSides(firstBlocked, secondBlocked);
            }
        }
        _drawnPrimaryHint = primaryHint;
        _drawnMirrorHint = paired ? mirrorHint : null;
        DrawFootprint(primary, primaryHint, primaryMark: true);
        if (paired)
            DrawFootprint(mirror, mirrorHint, primaryMark: false);
        if (_drawnPlacementHint == PlacementHint.Fits)
        {
            DrawPlacementContacts(primary, paired ? mirror : null);
            if (paired) DrawPlacementContacts(mirror, null);
        }
        else DrawPlacementReason(reasonAt);

        void MarkSides(bool first, bool second)
        {
            _drawnPlacementHint = PlacementHint.Review;
            primaryHint = first ? PlacementHint.Review : PlacementHint.Neutral;
            mirrorHint = second ? PlacementHint.Review : PlacementHint.Neutral;
            if (!first && second) reasonAt = mirror;
        }
    }

    private static bool OutsideGrid(GridRect rect) =>
        rect.MinX < -GridHalfWidth - 1e-9 || rect.MaxX > GridHalfWidth + 1e-9
        || rect.MinY < GridBottom - 1e-9 || rect.MaxY > GridTop + 1e-9;

    private string _drawnPlacementReason = string.Empty;

    private PlacementHint PredictPlacement(GridRect primary, GridRect? mirror)
    {
        _drawnPlacementReason = string.Empty;
        if (!CareerRules.IsUnlocked(_career, _selected.Id))
        {
            _drawnPlacementReason = DeckText("Pieza bloqueada", "Part locked");
            return PlacementHint.Locked;
        }
        if (_selected.Id == CentralRecoveryModule.Id)
        {
            if (CentralRecoveryPlacement(primary.MinX, primary.MinY, _rotation, _symmetry))
                return PlacementHint.Fits;
            _drawnPlacementReason = DeckText("Requiere morro libre", "Requires clear nose");
            return PlacementHint.Locked;
        }
        var result = DesignPlacement.Assess(_geometryPreview.Occupied, primary, mirror);
        _drawnPlacementReason = result switch
        {
            DesignPlacementReason.OverlapExisting => DeckText("Pieza superpuesta", "Part overlap"),
            DesignPlacementReason.OverlapMirror => DeckText("Espejo superpuesto", "Mirror overlap"),
            DesignPlacementReason.Unjoined => DeckText("Sin unión", "No connection"),
            _ => string.Empty,
        };
        return result == DesignPlacementReason.Fits ? PlacementHint.Fits : PlacementHint.Review;
    }

    private void DrawPlacementContacts(GridRect footprint, GridRect? mirror)
    {
        int count = 0;
        foreach (GridRect rect in _geometryPreview.Occupied)
        {
            if (count == 8) break;
            if (DesignPlacement.Contact(footprint, rect) is not { } point) continue;
            DrawAnchor(ToScreen(point.X, point.Y));
            count++;
        }
        if (mirror is GridRect other && DesignPlacement.Contact(footprint, other) is { } join)
            DrawAnchor(ToScreen(join.X, join.Y));
        void DrawAnchor(Vector2 point)
        {
            DrawCircle(point, 4, GuideShadow);
            DrawCircle(point, 2.2f, GuideInk);
        }
    }

    private void DrawPlacementReason(GridRect footprint)
    {
        if (_drawnPlacementReason.Length == 0) return;
        var font = ThemeDB.FallbackFont;
        const int fontSize = 12;
        float width = font.GetStringSize(_drawnPlacementReason, fontSize: fontSize).X + 12;
        float left = ToScreen(-GridHalfWidth, 0).X + 3;
        float right = ToScreen(GridHalfWidth, 0).X - 3;
        float top = ToScreen(0, GridTop).Y + 3;
        float bottom = ToScreen(0, GridBottom).Y - 3;
        if (right - left < width || bottom - top < 22) return;
        float x = Mathf.Clamp(ToScreen((footprint.MinX + footprint.MaxX) * .5, 0).X - width * .5f,
            left, right - width);
        float y = ToScreen(0, footprint.MinY).Y + 5;
        if (y + 22 > bottom) y = ToScreen(0, footprint.MaxY).Y - 24;
        y = Mathf.Clamp(y, top, bottom - 22);
        DrawRect(new Rect2(x, y, width, 22), GuideShadow);
        DrawString(font, new Vector2(x + 6, y + 15), _drawnPlacementReason, fontSize: fontSize, modulate: GuideWarning);
    }

    private void DrawFootprint(GridRect footprint, PlacementHint hint, bool primaryMark)
    {
        Vector2 top = ToScreen(footprint.MinX, footprint.MaxY);
        Vector2 bottom = ToScreen(footprint.MaxX, footprint.MinY);
        var area = new Rect2(top, bottom - top);
        Vector2 center = area.GetCenter();
        Color ink = hint is PlacementHint.Fits or PlacementHint.Neutral ? GuideInk : GuideWarning;
        DrawRect(area, new Color(ink, primaryMark ? .13f : .07f));
        Vector2[] corners = [top, new(bottom.X, top.Y), bottom, new(top.X, bottom.Y)];
        float corner = Mathf.Min(9f, Mathf.Min(area.Size.X, area.Size.Y) * .28f);
        for (int i = 0; i < 4; i++)
        {
            Vector2 point = corners[i];
            Mark(point + (corners[(i + 1) % 4] - point).Normalized() * corner, point);
            Mark(point, point + (corners[(i + 3) % 4] - point).Normalized() * corner);
        }
        if (primaryMark) _drawnMarkerCenter = center;
        if (hint == PlacementHint.Neutral || !primaryMark && hint == PlacementHint.Fits)
            return;
        if (hint == PlacementHint.Fits)
        {
            Mark(center + new Vector2(-5, 0), center + new Vector2(-1, 4));
            Mark(center + new Vector2(-1, 4), center + new Vector2(6, -4));
        }
        else if (hint == PlacementHint.Locked)
        {
            Mark(center + new Vector2(-5, -5), center + new Vector2(5, 5));
            Mark(center + new Vector2(5, -5), center + new Vector2(-5, 5));
        }
        else
        {
            Mark(center + new Vector2(0, -6), center + new Vector2(0, 0));
            DrawCircle(center + new Vector2(0, 4), 2f, GuideShadow);
            DrawCircle(center + new Vector2(0, 4), 1.25f, ink);
        }

        void Mark(Vector2 a, Vector2 b)
        {
            DrawLine(a, b, GuideShadow, primaryMark ? 3.6f : 2.8f, true);
            DrawLine(a, b, ink, primaryMark ? 1.65f : 1.25f, true);
        }
    }
}
