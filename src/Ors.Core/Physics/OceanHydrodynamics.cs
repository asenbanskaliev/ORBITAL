using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.World;

namespace Ors.Core.Physics;

/// <summary>Fuerzas del océano cerca del casco, con dos muestras por pieza.</summary>
internal static class OceanHydrodynamics
{
    private const double MaxBuoyantWeight = 4;
    private const double MaxDragAcceleration = 24;
    private const double HullDrag = 2.15;

    internal static (double HullReach, double SubmergedVolume) Apply(SolarSystem world, CelestialBody body, Vessel vessel,
        RigidBody2D rigid, double seaRadius, double gravity, double time, bool waves = true)
    {
        double volume = Buoyancy.DisplacedVolume(vessel);
        if (volume <= 0 || !double.IsFinite(volume) || rigid.Mass <= 0) return default;

        Vec2d up = rigid.Position.Normalized;
        if (up == Vec2d.Zero) return default;
        Vec2d across = Vec2d.FromAngle(rigid.Angle);
        Vec2d along = across.Perpendicular;
        double outerReach = 0, submergedVolume = 0;
        foreach (var part in vessel.Parts)
        {
            if (!part.Attached || part.Definition.Volume <= 0) continue;
            bool turned = part.Rotation % 2 == 1;
            double width = turned ? part.Definition.Height : part.Definition.Width;
            double height = turned ? part.Definition.Width : part.Definition.Height;
            Vec2d offset = (part.LocalCenter - rigid.LocalCenterOfMass).Rotate(rigid.Angle);
            outerReach = Math.Max(outerReach, offset.Magnitude + Math.Sqrt(width * width + height * height) * .5);
            // Dos bandas por pieza; se recortan por separado contra el agua local.
            if (!(width > 0 && height > 0)) continue;
            double stripVolume = part.Definition.Volume * Buoyancy.HullDepth * .5;
            double stripMass = rigid.Mass * (stripVolume / volume);
            for (int side = -1; side <= 1; side += 2)
            {
                Vec2d lever = offset + across * (side * width * .25);
                Vec2d point = rigid.Position + lever;
                double angle = point.AngleRadians;
                if (!world.IsWaterAt(body, angle)) continue;
                double water = seaRadius + (waves ? OceanSurface.HeightOffset(body, seaRadius, angle, time) : 0);
                var immersed = SubmergedStrip(across * (width * .25), along * (height * .5),
                    point.Normalized, water - point.Magnitude);
                double wet = immersed.Fraction;
                if (wet <= 0) continue;
                submergedVolume += wet * stripVolume;
                double lift = Math.Min(stripVolume * Buoyancy.SeaWaterDensity, stripMass * MaxBuoyantWeight)
                    * wet * gravity;
                Vec2d center = point + immersed.Center;
                Vec2d relative = rigid.VelocityAtPoint(center) - CoRotation.VelocityAt(body, center);
                Vec2d force = point.Normalized * lift + WaterDrag(relative, stripMass, wet);
                if (MathUtil.IsFinite(force)) rigid.AddForceAtPosition(force, center);
            }
        }

        return (outerReach, submergedVolume);
    }

    // Recorta el rectángulo de la banda con el plano local del agua.
    // Se usan coordenadas relativas para evitar pérdida de precisión a escala planetaria.
    // El empuje se aplica en el centroide de la región realmente sumergida.
    internal static (double Fraction, Vec2d Center) SubmergedStrip(
        Vec2d halfWidth, Vec2d halfHeight, Vec2d up, double depth)
    {
        if (!MathUtil.IsFinite(depth)) return default;
        double totalArea = 4 * Vec2d.Cross(halfWidth, halfHeight);
        if (!(totalArea > 0) || !MathUtil.IsFinite(totalArea)) return default;
        Span<Vec2d> corners = stackalloc Vec2d[4];
        corners[0] = -halfWidth - halfHeight;
        corners[1] = halfWidth - halfHeight;
        corners[2] = halfWidth + halfHeight;
        corners[3] = -halfWidth + halfHeight;
        Span<Vec2d> clipped = stackalloc Vec2d[6];
        int count = 0;
        Vec2d previous = corners[3];
        double before = depth - Vec2d.Dot(previous, up);
        for (int i = 0; i < corners.Length; i++)
        {
            Vec2d next = corners[i];
            double after = depth - Vec2d.Dot(next, up);
            if ((before >= 0) != (after >= 0))
                clipped[count++] = previous + (next - previous) * (before / (before - after));
            if (after >= 0) clipped[count++] = next;
            previous = next;
            before = after;
        }
        if (count < 3) return default;
        double twiceArea = 0;
        Vec2d moment = Vec2d.Zero;
        for (int i = 0; i < count; i++)
        {
            Vec2d a = clipped[i], b = clipped[(i + 1) % count];
            double cross = Vec2d.Cross(a, b);
            twiceArea += cross;
            moment += (a + b) * cross;
        }
        if (!(twiceArea > totalArea * 2e-12)) return default;
        return (MathUtil.Clamp01(twiceArea / (2 * totalArea)), moment / (3 * twiceArea));
    }

    // Con el agua como marco el producto fuerza·velocidad es no positivo:
    // el arrastre sólo disipa, incluso si el juego acumula varios subpasos.
    internal static Vec2d WaterDrag(Vec2d relative, double massShare, double wet)
    {
        double speed = relative.Magnitude;
        if (speed <= 0 || !double.IsFinite(speed)) return Vec2d.Zero;
        double magnitude = massShare * wet * Math.Min(HullDrag * speed, MaxDragAcceleration);
        return relative * (-magnitude / speed);
    }
}
