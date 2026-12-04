using System;
using System.Linq;
using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

// Geometría ilustrada compartida por el editor y la consulta desde el mapa.
internal static class PlanPreview
{
    internal static Piece[] Load(Vessel copy)
    {
        var widths = AdaptationRules.AdaptablePieces(copy).ToDictionary(
            part => part.Id, part => AdaptationRules.AdaptedWidth(copy, part));
        return copy.Parts.Take(160).Select(part =>
        {
            GridRect box = GridRect.Of(part);
            if (widths.TryGetValue(part.Id, out double width))
            {
                double center = (box.MinX + box.MaxX) * .5;
                box = new GridRect(center - width * .5, box.MinY, center + width * .5, box.MaxY);
            }
            return new Piece(box, part.Definition.Category, part.Rotation, PartColors.Of(part));
        }).ToArray();
    }

    internal readonly record struct Piece(GridRect Box, PartCategory Category, int Rotation, Color Color);

    internal static void Draw(Control canvas, Piece[] pieces)
    {
        Vector2 space = canvas.Size;
        var gridInk = new Color(.26f, .42f, .50f, .24f);
        var outline = new Color(.03f, .06f, .09f, .96f);
        for (float x = space.X / 2 % 16; x < space.X; x += 16)
            canvas.DrawLine(new Vector2(x, 0), new Vector2(x, space.Y), gridInk);
        for (float y = space.Y / 2 % 16; y < space.Y; y += 16)
            canvas.DrawLine(new Vector2(0, y), new Vector2(space.X, y), gridInk);
        canvas.DrawLine(new Vector2(space.X / 2, 0), new Vector2(space.X / 2, space.Y), gridInk.Lightened(.2f));
        if (pieces.Length == 0 || space.X < 36 || space.Y < 36)
            return;
        double left = pieces.Min(p => p.Box.MinX), right = pieces.Max(p => p.Box.MaxX);
        double low = pieces.Min(p => p.Box.MinY), high = pieces.Max(p => p.Box.MaxY);
        if (right <= left || high <= low)
            return;
        double scale = Math.Min(30, Math.Min((space.X - 30) / (right - left), (space.Y - 30) / (high - low)));
        double x0 = (space.X - (right - left) * scale) * .5;
        double y0 = (space.Y - (high - low) * scale) * .5;
        foreach (var part in pieces)
        {
            GridRect b = part.Box;
            Vector2 origin = new((float)(x0 + (b.MinX - left) * scale), (float)(y0 + (high - b.MaxY) * scale));
            Vector2 size = new((float)((b.MaxX - b.MinX) * scale), (float)((b.MaxY - b.MinY) * scale));
            if (size.X < 1 || size.Y < 1)
                continue;
            Vector2 Point(Vector2 point)
            {
                for (int turn = 0; turn < part.Rotation; turn++)
                    point = new Vector2(point.Y, 1 - point.X);
                return origin + point * size;
            }
            Vector2[] polygon = ShapeOfPlanPiece(part.Category).Select(Point).ToArray();
            Color color = part.Category == PartCategory.Engine ? part.Color.Lightened(.26f) : part.Color;
            canvas.DrawColoredPolygon(polygon, color);
            canvas.DrawPolyline(polygon.Append(polygon[0]).ToArray(), outline, 1.15f, true);
            if (size.X < 8 || size.Y < 8)
                continue;
            Color highlight = color.Lightened(.30f);
            switch (part.Category)
            {
                case PartCategory.Command:
                    canvas.DrawLine(Point(new Vector2(.31f, .53f)), Point(new Vector2(.69f, .53f)),
                        new Color(.10f, .31f, .42f), Math.Clamp(size.X * .095f, 1.2f, 3f), true);
                    break;
                case PartCategory.FuelTank:
                    canvas.DrawLine(Point(new Vector2(.21f, .16f)), Point(new Vector2(.21f, .84f)), highlight, 2, true);
                    canvas.DrawLine(Point(new Vector2(.09f, .78f)), Point(new Vector2(.91f, .78f)), color.Darkened(.23f), 1.4f, true);
                    break;
                case PartCategory.Engine:
                    canvas.DrawLine(Point(new Vector2(.18f, .84f)), Point(new Vector2(.82f, .84f)), outline, 1.6f, true);
                    break;
            }
        }
    }

    private static Vector2[] ShapeOfPlanPiece(PartCategory category) => category switch
    {
        PartCategory.Command => [new(.40f, 0), new(.60f, 0), new(.93f, .70f), new(.93f, .96f), new(.07f, .96f), new(.07f, .70f)],
        PartCategory.Engine => [new(.17f, .03f), new(.83f, .03f), new(.70f, .36f), new(.94f, .89f), new(.94f, .98f), new(.06f, .98f), new(.06f, .89f), new(.30f, .36f)],
        PartCategory.Aerodynamic => [new(.25f, .03f), new(.75f, .03f), new(.96f, .36f), new(.96f, .96f), new(.04f, .96f), new(.04f, .36f)],
        PartCategory.Separator or PartCategory.Docking => [new(.12f, .12f), new(.88f, .12f), new(.97f, .37f), new(.97f, .63f), new(.88f, .88f), new(.12f, .88f), new(.03f, .63f), new(.03f, .37f)],
        _ => [new(.12f, .02f), new(.88f, .02f), new(.98f, .12f), new(.98f, .88f), new(.88f, .98f), new(.12f, .98f), new(.02f, .88f), new(.02f, .12f)]
    };
}
