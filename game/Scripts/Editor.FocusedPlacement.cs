using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    private enum PlacementHint { Fits, Review, Locked }
    private static readonly Color GuideInk = new("#f0eee3");
    private static readonly Color GuideShadow = new("#152128");
    private static readonly Color GuideWarning = new("#ffd18b");

    private PlacementHint _drawnPlacementHint;
    private Vector2 _drawnMarkerCenter;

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
        DrawFootprint(primary, hint, primaryMark: true);
        if (paired)
            DrawFootprint(mirror, hint, primaryMark: false);
    }

    private PlacementHint PredictPlacement(GridRect primary, GridRect? mirror)
    {
        // La carrera sí impide colocar. Un borrador solapado o sin unión puede
        // construirse como antes, pero la guía avisa de que aún se debe revisar.
        if (!CareerRules.IsUnlocked(_career, _selected.Id))
            return PlacementHint.Locked;
        if (_selected.Id == CentralRecoveryModule.Id)
            return CentralRecoveryPlacement(primary.MinX, primary.MinY, _rotation, _symmetry)
                ? PlacementHint.Fits : PlacementHint.Locked;
        var occupied = _vessel.Parts.Where(part => part.Attached).Select(GridRect.Of).ToArray();
        if (occupied.Any(rect => rect.Overlaps(primary) || mirror is GridRect m && rect.Overlaps(m))
            || mirror is GridRect overlaps && primary.Overlaps(overlaps))
            return PlacementHint.Review;
        bool primaryTouches = occupied.Any(rect => rect.Touches(primary));
        if (mirror is GridRect other)
        {
            bool mirrorTouches = occupied.Any(rect => rect.Touches(other));
            bool joined = primary.Touches(other);
            return occupied.Length == 0
                ? joined ? PlacementHint.Fits : PlacementHint.Review
                : ((primaryTouches && mirrorTouches) || (joined && (primaryTouches || mirrorTouches)))
                    ? PlacementHint.Fits : PlacementHint.Review;
        }
        return occupied.Length == 0 || primaryTouches ? PlacementHint.Fits : PlacementHint.Review;
    }

    private void DrawFootprint(GridRect footprint, PlacementHint hint, bool primaryMark)
    {
        Vector2 top = ToScreen(footprint.MinX, footprint.MaxY);
        Vector2 bottom = ToScreen(footprint.MaxX, footprint.MinY);
        var area = new Rect2(top, bottom - top);
        Vector2 center = area.GetCenter();
        Color ink = hint == PlacementHint.Fits ? GuideInk : GuideWarning;
        DrawRect(area, new Color(ink, primaryMark ? .13f : .07f));
        Vector2[] corners = [top, new(bottom.X, top.Y), bottom, new(top.X, bottom.Y)];
        float corner = Mathf.Min(9f, Mathf.Min(area.Size.X, area.Size.Y) * .28f);
        for (int i = 0; i < 4; i++)
        {
            Vector2 point = corners[i];
            Mark(point + (corners[(i + 1) % 4] - point).Normalized() * corner, point);
            Mark(point, point + (corners[(i + 3) % 4] - point).Normalized() * corner);
        }
        if (!primaryMark)
            return;
        _drawnMarkerCenter = center;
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
