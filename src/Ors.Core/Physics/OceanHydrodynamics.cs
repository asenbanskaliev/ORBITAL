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
            // Cada banda tiene mitad del ancho, altura y volumen proporcionales.
            // Se proyecta su alto sobre la radial para funcionar con naves giradas.
            double thickness = Math.Abs(Vec2d.Dot(across, up)) * width * .5
                + Math.Abs(Vec2d.Dot(along, up)) * height;
            if (thickness <= 0) continue;
            double stripVolume = part.Definition.Volume * Buoyancy.HullDepth * .5;
            double stripMass = rigid.Mass * (stripVolume / volume);
            for (int side = -1; side <= 1; side += 2)
            {
                Vec2d lever = offset + across * (side * width * .25);
                Vec2d point = rigid.Position + lever;
                double angle = point.AngleRadians;
                if (!world.IsWaterAt(body, angle)) continue;
                double water = seaRadius + (waves ? OceanSurface.HeightOffset(body, seaRadius, angle, time) : 0);
                double wet = MathUtil.Clamp01(.5 + (water - point.Magnitude) / thickness);
                if (wet <= 0) continue;
                submergedVolume += wet * stripVolume;
                double lift = Math.Min(stripVolume * Buoyancy.SeaWaterDensity, stripMass * MaxBuoyantWeight)
                    * wet * gravity;
                Vec2d relative = rigid.Velocity + lever.Perpendicular * rigid.AngularVelocity
                    - CoRotation.VelocityAt(body, point);
                Vec2d force = point.Normalized * lift + WaterDrag(relative, stripMass, wet);
                if (MathUtil.IsFinite(force)) rigid.AddForceAtPosition(force, point);
            }
        }

        return (outerReach, submergedVolume);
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
