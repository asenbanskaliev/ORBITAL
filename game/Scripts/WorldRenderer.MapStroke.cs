using System;
using System.Collections.Generic;
using Godot;

namespace Ors.Game;

internal enum MapStrokeKind { Orbit, Forecast, Proposal }

internal static class MapRouteStroke
{
    private static readonly double[] ForecastPattern = { 11, 7 };
    private static readonly double[] ProposalPattern = { 12, 5, 3, 5 };

    // La longitud es de la polilínea ya proyectada, en píxeles de vista.
    // La parte recortada cuenta para la fase, pero no genera geometría.
    internal static Vector2[] Pairs(Vector2[] points, Rect2 window, MapStrokeKind kind)
    {
        if (kind == MapStrokeKind.Orbit)
            return Array.Empty<Vector2>();
        var pattern = kind == MapStrokeKind.Forecast ? ForecastPattern : ProposalPattern;
        double period = kind == MapStrokeKind.Forecast ? 18 : 25;
        var pairs = new List<Vector2>();
        double phase = 0;
        for (int i = 1; i < points.Length; i++)
        {
            Vector2 start = points[i - 1], end = points[i];
            if (!start.IsFinite() || !end.IsFinite())
            {
                phase = 0;
                continue;
            }

            double dx = (double)end.X - start.X, dy = (double)end.Y - start.Y;
            double length = Math.Sqrt(dx * dx + dy * dy);
            if (length <= 1e-6)
                continue;
            double lo = 0, hi = 1;
            if (Clip(start.X, dx, window.Position.X, window.End.X, ref lo, ref hi)
                && Clip(start.Y, dy, window.Position.Y, window.End.Y, ref lo, ref hi))
            {
                double offset = lo * length, limit = hi * length;
                double mark = (phase + offset) % period;
                int index = 0;
                while (index < pattern.Length - 1 && mark >= pattern[index])
                    mark -= pattern[index++];
                double left = pattern[index] - mark;
                while (offset + 1e-6 < limit)
                {
                    double next = Math.Min(offset + left, limit);
                    if (next - offset < 1e-7)
                        break;
                    if ((index & 1) == 0)
                    {
                        pairs.Add(PointAt(offset));
                        pairs.Add(PointAt(next));
                    }
                    offset = next;
                    index = (index + 1) % pattern.Length;
                    left = pattern[index];
                }
            }

            phase = (phase + length) % period;

            Vector2 PointAt(double at)
                => new((float)(start.X + dx * (at / length)), (float)(start.Y + dy * (at / length)));
        }

        return pairs.ToArray();
    }

    private static bool Clip(double origin, double speed, double min, double max, ref double lo, ref double hi)
    {
        if (speed == 0)
            return origin >= min && origin <= max;
        double a = (min - origin) / speed, b = (max - origin) / speed;
        lo = Math.Max(lo, Math.Min(a, b));
        hi = Math.Min(hi, Math.Max(a, b));
        return lo <= hi;
    }
}

public partial class WorldRenderer
{
    internal static Color ForecastStrokeColor => new(0.55f, 0.78f, 1f, 0.8f);
    internal bool TraceMapStrokes { get; set; }
    internal HashSet<MapStrokeKind> LastMapStrokes { get; } = new();

    private void DrawRouteStroke(Vector2[] points, Color color, MapStrokeKind kind)
    {
        if (kind == MapStrokeKind.Orbit)
        {
            if (TraceMapStrokes) LastMapStrokes.Add(kind);
            DrawPolyline(points, color, 1.5f, true);
            return;
        }

        var drawn = MapRouteStroke.Pairs(points, GetViewportRect().Grow(3), kind);
        if (drawn.Length > 0)
        {
            if (TraceMapStrokes) LastMapStrokes.Add(kind);
            DrawMultiline(drawn, color, 1.5f, true);
        }
    }
}
