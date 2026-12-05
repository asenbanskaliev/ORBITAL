using System;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool SystemChartOrbitStyleEnabled { get; set; } = true;
    private bool UseSystemChartOrbitStyle => SystemChartCameraActive && SystemChartOrbitStyleEnabled;
    internal const float SystemChartSecondaryStroke = 1.05f;
    internal const float SystemChartSelectedStroke = 1.95f;

    private void PaintSystemChartOrbit(ReadOnlySpan<Vector2> points, CelestialBody body, bool selected,
        ReadOnlySpan<Rect2> labels)
    {
        float farSide = float.PositiveInfinity, nearSide = float.NegativeInfinity;
        foreach (var point in points)
        {
            farSide = Mathf.Min(farSide, point.Y);
            nearSide = Mathf.Max(nearSide, point.Y);
        }

        // La mitad inferior del plano inclinado está más cerca de la cámara.
        // Es una convención de dibujo, no un dato de altitud, tiempo o rumbo.
        float span = Mathf.Max(1f, nearSide - farSide);
        var ink = selected
            ? new Color(.56f, .77f, .94f)
            : new Color(.34f, .455f, .61f).Lerp(Color(body.MapColor), .14f);
        Span<Color> stops = stackalloc Color[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            Vector2 point = points[i];
            float depth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((point.Y - farSide) / span, 0f, 1f));
            float alpha = selected ? Mathf.Lerp(.68f, .94f, depth) : Mathf.Lerp(.24f, .43f, depth);
            foreach (var label in labels)
            {
                if (!label.HasPoint(point)) continue;
                // La traza sigue presente debajo del rótulo y reaparece
                // suavemente, sin huecos ni cambios en su trayectoria.
                alpha *= selected ? .58f : .32f;
                break;
            }
            stops[i] = new Color(ink.R, ink.G, ink.B, alpha);
        }

        // La selección conserva una diferencia de grosor y la guía de su
        // marcador; sigue siendo identificable sin distinguir los colores.
        DrawPolylineColors(points, stops, selected ? SystemChartSelectedStroke : SystemChartSecondaryStroke, true);
    }
}
