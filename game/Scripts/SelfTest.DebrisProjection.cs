using System;
using System.Linq;
using Godot;
using Ors.Core.Numerics;

namespace Ors.Game;

public static partial class SelfTest
{
    private static bool RunDebrisProjectionAudit()
    {
        var viewport = new Vector2(1280, 720);
        var center = viewport / 2;
        const double angle = .98;
        const double scale = 5;
        bool hasFalsePass = false, farCulled = false;
        // A la escala del píxel las conversiones pueden perder distintos
        // vértices según el centro y giro representables. Usa un barrido
        // acotado y pide el fracaso al triangulador del motor, no a una copia.
        for (int exponent = 12; exponent <= 31 && !hasFalsePass; exponent++)
        for (int slot = 0; slot < 256 && !hasFalsePass; slot++)
        {
            double px = Math.ScaleB(1, exponent);
            double trialScale = slot % 3 == 0 ? 5 : slot % 3 == 1 ? 2.1 : 21.6;
            double trialAngle = .09 + slot * .071;
            double w = (slot % 3) + 1, h = ((slot / 3) % 4) + 1;
            var far = new Vec2d(-(px + 22 + slot * .413) / trialScale, (px + slot * .418) / trialScale);
            Vector2[] legacy = WorldRenderer.LegacyDebrisProjection(far, trialAngle, w, h, Vec2d.Zero, 0, center, trialScale);
            if (WorldRenderer.ShortSideOf(legacy) < WorldRenderer.MinPartSidePixels
                || Geometry2D.TriangulatePolygon(legacy).Length == 6)
                continue;
            hasFalsePass = true;
            farCulled = !WorldRenderer.TryDebrisProjection(far, trialAngle, w, h,
                Vec2d.Zero, 0, center, trialScale, viewport, out _);
            GD.Print(FormattableString.Invariant($"ESCOMBROS FOCO giro={trialAngle:F3} distintos={legacy.Distinct().Count()} distancia={far.Magnitude:R} puntos={string.Join("|", legacy.Select(q => $"{q.X:R},{q.Y:R}"))}"));
        }
        var nearby = new Vec2d(5, 6);
        var expected = WorldRenderer.LegacyDebrisProjection(nearby, angle, 2, 3, Vec2d.Zero, 0, center, scale);
        bool closeUnchanged = WorldRenderer.TryDebrisProjection(nearby, angle, 2, 3,
            Vec2d.Zero, 0, center, scale, viewport, out Vector2[]? close)
            && close is not null && Geometry2D.TriangulatePolygon(close).Length == 6
            && close.Zip(expected).All(pair => pair.First.DistanceTo(pair.Second) < .01f);
        var edge = new Vec2d(0, -center.X / scale);
        bool cutEdgeVisible = WorldRenderer.TryDebrisProjection(edge, angle, 2, 3,
            Vec2d.Zero, 0, center, scale, viewport, out Vector2[]? partial)
            && partial is not null && partial.Any(p => p.X < 0) && partial.Any(p => p.X > 0)
            && Geometry2D.TriangulatePolygon(partial).Length == 6;
        bool subpixelGone = !WorldRenderer.TryDebrisProjection(nearby, angle, 2, 3,
            Vec2d.Zero, 0, center, .3, viewport, out _);
        bool invalidGone = !WorldRenderer.TryDebrisProjection(new Vec2d(double.NaN, 0), angle, 2, 3,
            Vec2d.Zero, 0, center, scale, viewport, out _);
        bool ok = hasFalsePass && farCulled && closeUnchanged && cutEdgeVisible && subpixelGone && invalidGone;
        GD.Print($"ESCOMBROS {(ok ? "OK" : "FALLO")} degeneradoAnterior={hasFalsePass} fuera={farCulled} cercaIgual={closeUnchanged} borde={cutEdgeVisible} subpixel={subpixelGone} invalido={invalidGone}");
        return ok;
    }
}
