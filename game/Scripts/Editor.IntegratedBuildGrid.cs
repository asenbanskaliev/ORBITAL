using System.Collections.Generic;
using Godot;

namespace Ors.Game;

public partial class Editor
{
    private Texture2D? _workSurfaceMask;
    private Rect2 _guideField;
    private GuideStroke[] _guideStrokes = [];

    private readonly record struct GuideStroke(Vector2[] Points, Color[] Colors, float Width);

    private void DrawIntegratedBuildGrid()
    {
        Rect2 viewport = GetViewportRect();
        Vector2 topLeft = ToScreen(-GridHalfWidth, GridTop);
        Vector2 bottomRight = ToScreen(GridHalfWidth, GridBottom);
        Rect2 field = viewport.Intersection(new Rect2(topLeft, bottomRight - topLeft));
        if (!field.HasArea())
            return;

        _workSurfaceMask ??= MakeWorkSurfaceMask();
        DrawTextureRect(_workSurfaceMask, field, false);
        if (_guideField != field)
        {
            _guideField = field;
            _guideStrokes = BuildGuideStrokes(field);
        }
        foreach (GuideStroke stroke in _guideStrokes)
            if (stroke.Points.Length > 0)
                DrawMultilineColors(stroke.Points, stroke.Colors, stroke.Width, true);
    }

    private GuideStroke[] BuildGuideStrokes(Rect2 field)
    {
        var points = new List<Vector2>(800);
        var colors = new List<Color>(400);
        var axisPoints = new List<Vector2>(18);
        var axisColors = new List<Color>(9);
        var upper = new Color(.71f, .73f, .73f, .30f);
        const float sideFade = 36f;
        const float topFade = 52f;
        for (double x = -GridHalfWidth; x <= GridHalfWidth; x += 1.0)
        {
            float px = ToScreen(x, 0).X;
            float weight = Mathf.SmoothStep(0f, sideFade, Mathf.Min(px - field.Position.X, field.End.X - px));
            Color line = x == 0 ? new Color(.82f, .80f, .73f, .57f) : upper;
            line.A *= weight;
            AppendFadedGuide(x == 0 ? axisPoints : points, x == 0 ? axisColors : colors,
                new Vector2(px, field.Position.Y), new Vector2(px, field.End.Y), topFade, line);
        }
        for (double y = GridBottom; y <= GridTop; y += 1.0)
        {
            if (y == 0)
                continue;
            float py = ToScreen(0, y).Y;
            if (py < field.Position.Y || py > field.End.Y)
                continue;
            float weight = Mathf.SmoothStep(0f, topFade, Mathf.Min(py - field.Position.Y, field.End.Y - py));
            var line = upper;
            line.A *= weight;
            AppendFadedGuide(points, colors, new Vector2(field.Position.X, py), new Vector2(field.End.X, py), sideFade, line);
        }

        // La referencia visual se apoya en el suelo de siempre. No cambia el origen ni el encaje.
        float ground = ToScreen(0, 0).Y;
        var left = new Vector2(field.Position.X, ground);
        var right = new Vector2(field.End.X, ground);
        return
        [
            new(points.ToArray(), colors.ToArray(), 1f),
            new(axisPoints.ToArray(), axisColors.ToArray(), 1.4f),
            GroundStroke(left + Vector2.Down, right + Vector2.Down, new Color(.05f, .05f, .06f, .72f), 3f),
            GroundStroke(left, right, new Color(.82f, .78f, .65f, .68f), 1.6f),
        ];

        GuideStroke GroundStroke(Vector2 from, Vector2 to, Color color, float width)
        {
            var ends = new List<Vector2>(18);
            var inks = new List<Color>(9);
            AppendFadedGuide(ends, inks, from, to, sideFade, color);
            return new(ends.ToArray(), inks.ToArray(), width);
        }
    }

    private static Texture2D MakeWorkSurfaceMask()
    {
        const int edge = 64;
        using Image mask = Image.CreateEmpty(edge, edge, false, Image.Format.Rgba8);
        for (int y = 0; y < edge; y++)
        {
            float v = Mathf.SmoothStep(0f, 9f, Mathf.Min(y, edge - 1 - y));
            for (int x = 0; x < edge; x++)
            {
                float u = Mathf.SmoothStep(0f, 10f, Mathf.Min(x, edge - 1 - x));
                mask.SetPixel(x, y, new Color(.16f, .17f, .18f, .35f * u * v));
            }
        }
        return ImageTexture.CreateFromImage(mask);
    }

    private static void AppendFadedGuide(List<Vector2> points, List<Color> colors,
        Vector2 from, Vector2 to, float edge, Color ink)
    {
        float length = from.DistanceTo(to);
        if (ink.A <= .002f || length < 1f)
            return;
        float portion = Mathf.Min(.45f, edge / length);
        const int bands = 4;
        for (int i = 0; i < bands; i++)
        {
            float a = portion * i / bands;
            float b = portion * (i + 1) / bands;
            Color faded = ink;
            faded.A *= Mathf.SmoothStep(0f, 1f, (i + .5f) / bands);
            Line(a, b, faded);
            Line(1f - b, 1f - a, faded);
        }
        Line(portion, 1f - portion, ink);

        void Line(float a, float b, Color color)
        {
            points.Add(from.Lerp(to, a));
            points.Add(from.Lerp(to, b));
            colors.Add(color);
        }
    }
}
