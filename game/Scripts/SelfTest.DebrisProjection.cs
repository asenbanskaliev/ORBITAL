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
        var far = new Vec2d(-26843551.652, 26843547.272);
        const double angle = .98;
        const double scale = 5;
        var legacy = WorldRenderer.LegacyDebrisProjection(far, angle, 2, 3, Vec2d.Zero, 0, center, scale);
        bool hasFalsePass = WorldRenderer.ShortSideOf(legacy) >= WorldRenderer.MinPartSidePixels
            && legacy.Distinct().Count() < 4 && Geometry2D.TriangulatePolygon(legacy).Length != 6;
        bool farCulled = !WorldRenderer.TryDebrisProjection(far, angle, 2, 3,
            Vec2d.Zero, 0, center, scale, viewport, out _);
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
