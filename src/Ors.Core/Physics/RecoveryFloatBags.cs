using Ors.Core.Parts;
using Ors.Core.Numerics;

namespace Ors.Core.Physics;

/// <summary>Geometría, despliegue y empuje de recuperación compartidos por física y dibujo.</summary>
public static class RecoveryFloatBags
{
    public const int Count = 5;
    public const double DelaySeconds = .35;
    public const double InflationSeconds = 2.0;
    public const double StaggerSeconds = .12;

    // Coordenadas del perfil: derecha y morro, en metros. Las bolsas son
    // elipsoides de espesor estimado (modelo bidimensional, no CFD).
    public readonly record struct BagShape(double AnchorX, double AnchorY, double X, double Y,
        double RadiusX, double RadiusY, double Slope)
    {
        public double Volume => 4 * Math.PI / 3 * RadiusX * RadiusY * Math.Sqrt(RadiusX * RadiusY);
    }

    private static readonly double[] Sides = { -.70, -.34, 0, .34, .70 };

    // Si hay un paquete central sobre la cápsula, los inflables salen de
    // su tapa, no del interior de la pieza. La geometría física y visual
    // usa el mismo desplazamiento; una pieza separada no lo aporta.
    public static double MountLift(Vessel vessel, PartInstance capsule)
    {
        foreach (var module in vessel.Parts)
            if (CentralRecoveryModule.Fits(module, capsule))
                return module.Definition.Height + capsule.Definition.Height * .07;
        return 0;
    }

    public static BagShape Shape(PartInstance capsule, int index, double inflation, double mountLift = 0)
    {
        if (index < 0 || index >= Count || !double.IsFinite(inflation)) return default;
        double f = MathUtil.Clamp01(inflation);
        double width = capsule.Definition.Width, height = capsule.Definition.Height;
        double side = Sides[index];
        bool rear = index is 1 or 3;
        double ax = side * width * .27, ay = height * .43 + mountLift;
        return new(ax, ay, ax + side * width * .52 * f,
            ay + width * (.12 + (rear ? .60 : .45) * f),
            width * (rear ? .23 : .25) * f, width * (rear ? .31 : .27) * f, side * .25);
    }

    // Fracción de un elipsoide bajo un plano, sin saltos al tocar el agua.
    internal static double WetFraction(double depth, double radius)
    {
        if (!(radius > 0) || !double.IsFinite(depth)) return 0;
        double t = Math.Clamp(depth / radius, -1, 1);
        return (2 + 3 * t - t * t * t) * .25;
    }

    internal static (double Reach, double Volume) Apply(FlightSimulator sim, double sea, double gravity)
    {
        if (sim.Mode != FlightMode.Splashed || !OceanSurface.HasWaves(sim.CurrentBody)
            || !(gravity > 0) || !double.IsFinite(gravity)) return default;
        var rigid = sim.RigidBody;
        double reach = 0, volume = 0;
        foreach (var capsule in sim.Vessel.Parts)
        {
            if (!capsule.Attached || capsule.Definition.Id != "capsule_small") continue;
            // El perfil se mira desde la derecha de pantalla, opuesta al eje
            // X local; el morro coincide con +Y antes de girar la pieza.
            double angle = rigid.Angle + capsule.Rotation * Math.PI / 2;
            Vec2d right = -Vec2d.FromAngle(angle), nose = Vec2d.FromAngle(angle + Math.PI / 2);
            Vec2d center = rigid.LocalPointToWorld(capsule.LocalCenter - rigid.LocalCenterOfMass);
            double massShare = Math.Min(capsule.CurrentMass, rigid.Mass) / Count;
            double mountLift = MountLift(sim.Vessel, capsule);
            for (int i = 0; i < Count; i++)
            {
                double f = Inflation(sim, capsule, i);
                if (f <= 0) continue;
                var shape = Shape(capsule, i, f, mountLift);
                Vec2d point = center + right * shape.X + nose * shape.Y;
                Vec2d radial = point.Normalized;
                reach = Math.Max(reach, (point - rigid.Position).Magnitude + Math.Max(shape.RadiusX, shape.RadiusY));
                if (!sim.World.IsWaterAt(sim.CurrentBody, point.AngleRadians)) continue;
                // La inclinación del perfil está invertida al proyectar a pantalla.
                Vec2d xAxis = right.Rotate(-shape.Slope), yAxis = nose.Rotate(-shape.Slope);
                double x = Vec2d.Dot(xAxis, radial) * shape.RadiusX;
                double y = Vec2d.Dot(yAxis, radial) * shape.RadiusY;
                double radius = Math.Sqrt(x * x + y * y);
                double water = sea + OceanSurface.HeightOffset(sim.CurrentBody, sea, point.AngleRadians, sim.Time);
                double wet = WetFraction(water - point.Magnitude, radius);
                if (wet <= 0) continue;
                double displaced = shape.Volume * wet;
                volume += displaced;
                // Empuje de Arquímedes acotado por el mismo criterio de
                // estabilidad que el casco; el arrastre sólo quita energía.
                double lift = Math.Min(shape.Volume * Buoyancy.SeaWaterDensity, massShare * 4) * wet * gravity;
                Vec2d relative = rigid.VelocityAtPoint(point) - CoRotation.VelocityAt(sim.CurrentBody, point);
                Vec2d force = radial * lift + OceanHydrodynamics.WaterDrag(relative, massShare, wet);
                if (MathUtil.IsFinite(force)) rigid.AddForceAtPosition(force, point);
            }
        }
        return (reach, volume);
    }

    public static double Inflation(FlightSimulator sim, PartInstance capsule, int index)
    {
        if (index < 0 || index >= Count || !capsule.Attached || capsule.Definition.Id != "capsule_small"
            || sim.Mode != FlightMode.Splashed || !OceanSurface.HasWaves(sim.CurrentBody)
            || !sim.World.IsWaterAt(sim.CurrentBody, sim.RigidBody.Position.AngleRadians))
            return 0;
        // Una partida cargada en el agua recupera el estado final sin repetir
        // la entrada ni la animación. El reloj de simulación gobierna el avance.
        if (sim.OceanContactTime is not double contact) return 1;
        double age = sim.Time - contact;
        if (!double.IsFinite(age)) return 0;
        double t = Math.Clamp((age - DelaySeconds - index * StaggerSeconds) / InflationSeconds, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
