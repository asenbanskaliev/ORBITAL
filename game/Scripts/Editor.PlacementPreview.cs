using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private enum PlacementKind { First, Attached, Unattached, Outside, Overlap, PairOverlap, Locked }
    private readonly record struct PlacementPreview(PlacementKind Kind, GridRect Piece, GridRect? Mirror)
    {
        internal bool CanPlace => Kind is PlacementKind.First or PlacementKind.Attached or PlacementKind.Unattached;
    }

    private static readonly Color PlacementFit = new("#7ce5cd");
    private static readonly Color PlacementLoose = new("#ffd48b");
    private static readonly Color PlacementBlocked = new("#ff9da7");
    private readonly StyleBoxFlat _placementCardSkin = new()
    {
        BgColor = new Color("#0e1926"),
        CornerRadiusTopLeft = 9, CornerRadiusTopRight = 9,
        CornerRadiusBottomLeft = 9, CornerRadiusBottomRight = 9,
        BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
        BorderColor = new Color("#486379"),
    };
    private PlacementKind? _drawnPlacement;
    private Rect2 _drawnPlacementCard;

    private Vector2? _placementPointer;
    private Vector2 _placementViewport;

    private bool PlacementMode => !_selectMounted && AtlasCatalogAvailable && !AtlasFilterPopupVisible;

    public override void _Input(InputEvent input)
    {
        if (input is InputEventMouse { Position: var position } && position.IsFinite())
        {
            // El mismo espacio de coordenadas que el clic de _UnhandledInput.
            // Consultar el cursor global puede devolver otra posición cuando
            // el contenedor reescala o redirige eventos de entrada.
            _placementPointer = position;
            _placementViewport = GetViewportRect().Size;
        }
        if (_stageDraftFlight is not null)
            return;
        if (HandleStageSequenceKeys(input) || HandleStageSequencePointer(input))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        HandleBuildPopoverInput(input);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMMouseExit || what == NotificationWMWindowFocusOut || what == NotificationApplicationFocusOut)
        {
            _placementPointer = null;
            if (_sequenceDragId is not null)
            {
                ClearSequenceDrag();
                RefreshStageSequence(_vessel.Validate());
            }
        }
    }

    private static bool InsideGrid(Vec2d grid) => double.IsFinite(grid.X) && double.IsFinite(grid.Y)
        && grid.X >= -GridHalfWidth && grid.X < GridHalfWidth && grid.Y >= GridBottom && grid.Y < GridTop;

    private PlacementPreview PlanPlacement(Vec2d grid, StructureReport structure)
    {
        double x = Math.Floor(grid.X), y = Math.Floor(grid.Y);
        double width = _rotation % 2 == 0 ? _selected.Width : _selected.Height;
        double height = _rotation % 2 == 0 ? _selected.Height : _selected.Width;
        var piece = new GridRect(x, y, x + width, y + height);
        // Coincide con Vessel.AddMirrored, incluida la pieza única sobre el eje.
        double mirroredX = -x - width;
        GridRect? mirror = _symmetry && Math.Abs(mirroredX - x) >= 1e-9
            ? new GridRect(mirroredX, y, mirroredX + width, y + height)
            : null;

        var kind = !WorkshopActive && !CareerRules.IsUnlocked(_career, _selected.Id)
            ? PlacementKind.Locked
            : !FitsGrid(piece) || (mirror is GridRect other && !FitsGrid(other))
                ? PlacementKind.Outside
                : mirror is GridRect pair && piece.Overlaps(pair)
                    ? PlacementKind.PairOverlap
                    : PlacementKind.First;
        if (kind != PlacementKind.First)
            return new(kind, piece, mirror);

        bool any = false, firstTouches = false, mirrorTouches = false;
        // La misma conectividad que la validación del editor: una unión a un
        // grupo que ya flota no se anuncia como unión al resto de la nave.
        var disconnected = structure.DisconnectedPartIds.Count == 0
            ? null : structure.DisconnectedPartIds.ToHashSet();
        foreach (PartInstance placed in _vessel.Parts)
        {
            if (!placed.Attached) continue;
            any = true;
            GridRect bounds = GridRect.Of(placed);
            if (piece.Overlaps(bounds) || (mirror is GridRect mirrored && mirrored.Overlaps(bounds)))
                return new(PlacementKind.Overlap, piece, mirror);
            if (disconnected?.Contains(placed.Id) == true) continue;
            firstTouches |= piece.Touches(bounds);
            mirrorTouches |= mirror is GridRect candidate && candidate.Touches(bounds);
        }

        if (!any)
            return new(PlacementKind.First, piece, mirror);
        bool attaches = mirror is not GridRect reflected ? firstTouches
            : (firstTouches && mirrorTouches) || ((firstTouches || mirrorTouches) && piece.Touches(reflected));
        if (!attaches && mirror is GridRect separated && firstTouches != mirrorTouches && disconnected is not null)
        {
            // Si el plano ya tenía grupos sueltos, la pareja puede comunicar
            // una mitad con la otra a través de uno de esos grupos.
            GridRect goal = firstTouches ? separated : piece;
            var open = new Stack<GridRect>();
            open.Push(firstTouches ? piece : separated);
            var unused = _vessel.Parts.Where(p => p.Attached && disconnected.Contains(p.Id))
                .Select(GridRect.Of).ToList();
            while (!attaches && open.TryPop(out GridRect current))
            {
                attaches = current.Touches(goal);
                for (int i = unused.Count - 1; i >= 0; i--)
                    if (current.Touches(unused[i]))
                    {
                        open.Push(unused[i]);
                        unused.RemoveAt(i);
                    }
            }
        }
        return new(attaches ? PlacementKind.Attached : PlacementKind.Unattached, piece, mirror);
    }

    private static bool FitsGrid(GridRect piece) => piece.MinX >= -GridHalfWidth && piece.MaxX <= GridHalfWidth
        && piece.MinY >= GridBottom && piece.MaxY <= GridTop;

    private void PlaceFromPointer(Vec2d grid)
    {
        if (!PlacementMode || !InsideGrid(grid) || !PlanPlacement(grid, _vessel.Validate()).CanPlace)
            return; // No historia, compras, avisos persistentes, guardados ni cambios de modelo.
        Place(grid);
    }

    private void DrawPlacementPreview(StructureReport structure)
    {
        DrawSequenceDragCue();
        _drawnPlacement = null;
        _drawnPlacementCard = default;
        if (!PlacementMode)
            return;
        if (_placementPointer is not Vector2 cursor || _placementViewport != GetViewportRect().Size ||
            !GetViewportRect().HasPoint(cursor)
            || GetViewport().GuiGetHoveredControl() is Control { MouseFilter: not Control.MouseFilterEnum.Ignore })
            return;
        Vec2d grid = ToGrid(cursor);
        if (!InsideGrid(grid))
            return;

        PlacementPreview plan = PlanPlacement(grid, structure);
        _drawnPlacement = plan.Kind;
        Color ink = !plan.CanPlace ? PlacementBlocked : plan.Kind == PlacementKind.Unattached
            ? PlacementLoose : PlacementFit;
        DrawTarget(plan.Piece, plan, ink);
        if (plan.Mirror is GridRect mirrored)
            DrawTarget(mirrored, plan, ink);

        if (FindEditorContextRect(72, 200) is not Rect2 card)
            return; // En ventanas estrechas el símbolo permanece en la huella.
        _drawnPlacementCard = card;
        DrawStyleBox(_placementCardSkin, card);
        DrawRect(new Rect2(card.Position + new Vector2(0, 9), new Vector2(2, 54)), ink);
        var font = ThemeDB.FallbackFont;
        DrawString(font, card.Position + new Vector2(14, 23), Localization.Get("editor.place.title"),
            HorizontalAlignment.Left, card.Size.X - 28, 12, new Color("#b3c4d4"));
        var (headline, detail) = plan.Kind switch
        {
            PlacementKind.First => ("first", "accept"),
            PlacementKind.Attached => ("attached", "accept"),
            PlacementKind.Unattached => ("unattached", "loose"),
            PlacementKind.Outside => ("outside", "reject"),
            PlacementKind.Overlap => ("overlap", "reject"),
            PlacementKind.PairOverlap => ("pairOverlap", "reject"),
            _ => ("locked", "reject"),
        };
        DrawString(font, card.Position + new Vector2(14, 44), Localization.Get("editor.place." + headline),
            HorizontalAlignment.Left, card.Size.X - 28, 16, ink);
        DrawString(font, card.Position + new Vector2(14, 63), Localization.Get("editor.place." + detail),
            HorizontalAlignment.Left, card.Size.X - 28, 12, new Color("#e8f1f8"));
    }

    private Rect2? FindEditorContextRect(float height, float minimumWidth)
    {
        Rect2 view = GetViewportRect();
        // La ficha no ocupa la rejilla, ni la explicación, ni las etapas.
        float x = Math.Max(Origin.X + (float)(GridHalfWidth * PixelsPerUnit) + 18, view.Size.X - 310);
        float y = Math.Max(152, _buildDeck.GetGlobalRect().End.Y + 12);
        var card = new Rect2(x, y, view.Size.X - x - 12, height);
        if (card.Size.X < minimumWidth || !view.Encloses(card)
            || (_stageDraftPanel.IsVisibleInTree() && card.Intersects(_stageDraftPanel.GetGlobalRect()))
            || (_stagePreviewPanel.IsVisibleInTree() && card.Intersects(_stagePreviewPanel.GetGlobalRect()))
            || (_constructionUndoButton.IsVisibleInTree() && card.Intersects(_constructionUndoButton.GetGlobalRect())))
            return null;
        return card;
    }

    private void DrawTarget(GridRect footprint, PlacementPreview plan, Color ink)
    {
        Vector2 top = ToScreen(footprint.MinX, footprint.MaxY);
        Vector2 end = ToScreen(footprint.MaxX, footprint.MinY);
        Rect2 area = new(top, end - top);
        DrawRect(area, new Color(ink, .20f));
        Vector2 center = area.GetCenter();
        float glyph = Math.Clamp(Math.Min(area.Size.X, area.Size.Y) * .28f, 4f, 11f);

        if (!plan.CanPlace)
        {
            DrawRect(area, ink, false, 2f);
            DrawLine(center + new Vector2(-glyph, -glyph), center + new Vector2(glyph, glyph), ink, 2.5f, true);
            DrawLine(center + new Vector2(-glyph, glyph), center + new Vector2(glyph, -glyph), ink, 2.5f, true);
        }
        else if (plan.Kind == PlacementKind.Unattached)
        {
            var upperRight = new Vector2(end.X, top.Y);
            var lowerLeft = new Vector2(top.X, end.Y);
            DrawDashedLine(top, upperRight, ink, 2f, 5f);
            DrawDashedLine(upperRight, end, ink, 2f, 5f);
            DrawDashedLine(end, lowerLeft, ink, 2f, 5f);
            DrawDashedLine(lowerLeft, top, ink, 2f, 5f);
            DrawLine(center + new Vector2(0, -glyph), center + new Vector2(0, glyph * .25f), ink, 2.5f, true);
            DrawCircle(center + new Vector2(0, glyph * .75f), 1.8f, ink);
        }
        else
        {
            DrawRect(area, ink, false, 2f);
            DrawPolyline(new[] { center + new Vector2(-glyph, 0), center + new Vector2(-glyph * .3f, glyph * .65f),
                center + new Vector2(glyph, -glyph * .65f) }, ink, 2.5f, true);
        }
    }
}
