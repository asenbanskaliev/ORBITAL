using System;
using System.Linq;
using Godot;
using Ors.Core.Numerics;

namespace Ors.Game;

public partial class WorldRenderer
{
    // El test pide un solo testigo de la proyección anterior; desactivado en juego.
    private static readonly bool DebrisWitnessEnabled =
        System.Environment.GetEnvironmentVariable("ORS_MISSION_DEBRIS_WITNESS") == "1";
    private static bool _debrisWitnessSeen;

    internal static bool TryDebrisProjection(Vec2d position, double angle, double width, double height,
        Vec2d reference, double referenceAngle, Vector2 center, double scale, Vector2 viewport,
        out Vector2[]? quad)
    {
        quad = null;
        if (!(scale > 0) || !(width > 0) || !(height > 0)
            || Math.Min(width, height) * scale < MinPartSidePixels)
            return false;

        // Círculo que encierra todas las orientaciones del rectángulo. Descarta
        // solo lo enteramente fuera del cuadro, antes de estrechar a float.
        Vec2d centerOffset = (position - reference).Rotate(-referenceAngle);
        double x = centerOffset.Y * scale + center.X;
        double y = -centerOffset.X * scale + center.Y;
        double radial = Math.Sqrt(width * width + height * height) * scale * 0.5;
        if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(radial)
            || x + radial < 0 || y + radial < 0 || x - radial > viewport.X || y - radial > viewport.Y)
            return false;

        double rotation = angle - referenceAngle;
        var points = DebrisLocalCorners(width, height)
            .Select(corner =>
            {
                var offset = corner.Rotate(rotation) * scale;
                return new Vector2((float)(x + offset.Y), (float)(y - offset.X));
            }).ToArray();
        if (!points.All(p => p.IsFinite()) || ShortSideOf(points) < MinPartSidePixels
            || !HasSimpleDebrisWinding(points))
            return false;

        // Un modelo extremo que corta los bordes puede seguir teniendo
        // coordenadas lejanas. En ese caso prueba el triangulador antes de dibujar.
        if (points.Any(p => Math.Abs(p.X) > 32768 || Math.Abs(p.Y) > 32768)
            && Geometry2D.TriangulatePolygon(points).Length != 6)
            return false;
        quad = points;
        return true;
    }

    private static bool HasSimpleDebrisWinding(Vector2[] p)
    {
        static double Turn(Vector2 a, Vector2 b, Vector2 c)
            => ((double)b.X - a.X) * ((double)c.Y - b.Y)
                - ((double)b.Y - a.Y) * ((double)c.X - b.X);
        double first = Turn(p[0], p[1], p[2]);
        return first != 0 && double.IsFinite(first)
            && Math.Sign(first) == Math.Sign(Turn(p[1], p[2], p[3]))
            && Math.Sign(first) == Math.Sign(Turn(p[2], p[3], p[0]))
            && Math.Sign(first) == Math.Sign(Turn(p[3], p[0], p[1]));
    }

    private static Vec2d[] DebrisLocalCorners(double width, double height)
        => new Vec2d[]
        {
            new(-width / 2.0, -height / 2.0), new(width / 2.0, -height / 2.0),
            new(width / 2.0, height / 2.0), new(-width / 2.0, height / 2.0),
        };

    // Solo reproduce el cálculo retirado para observar un caso exacto del vuelo.
    internal static Vector2[] LegacyDebrisProjection(Vec2d position, double angle, double width, double height,
        Vec2d reference, double referenceAngle, Vector2 center, double scale)
        => DebrisLocalCorners(width, height)
            .Select(corner => ToScreen(position + corner.Rotate(angle), reference, center, scale, referenceAngle)).ToArray();

    private static void ObserveDebrisPrecisionWitness(Vec2d position, double angle, double width, double height,
        Vec2d reference, double referenceAngle, Vector2 center, double scale, Vector2 viewport)
    {
        if (!DebrisWitnessEnabled || _debrisWitnessSeen)
            return;
        var legacy = LegacyDebrisProjection(position, angle, width, height, reference, referenceAngle, center, scale);
        if (!legacy.All(p => p.IsFinite()) || ShortSideOf(legacy) < MinPartSidePixels
            || Geometry2D.TriangulatePolygon(legacy).Length == 6)
            return;
        _debrisWitnessSeen = true;
        bool outside = legacy.All(p => p.X < 0) || legacy.All(p => p.Y < 0)
            || legacy.All(p => p.X > viewport.X) || legacy.All(p => p.Y > viewport.Y);
        GD.Print(FormattableString.Invariant(
            $"ESCOMBROS TESTIGO lados={width:F2}/{height:F2} escala={scale:R} distancia={(position - reference).Magnitude:R} fuera={outside} distintos={legacy.Distinct().Count()} simple={HasSimpleDebrisWinding(legacy)} minimoPx={ShortSideOf(legacy):R} angulo={angle:R} puntos={string.Join("|", legacy.Select(p => $"{p.X:R},{p.Y:R}"))}"));
    }
}
