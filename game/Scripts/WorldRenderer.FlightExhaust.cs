using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Efecto del juego: no estima temperatura ni representa un motor concreto.
    // La llama sigue el estado que usa el núcleo y se dibuja antes del fuselaje.
    internal static double VisiblePower(FlightSimulator sim, PartInstance part, bool hasReachableFuel)
    {
        if (sim.Mode != FlightMode.Physics || !sim.Vessel.HasControl || !part.Attached
            || !part.IsEngine || !part.EngineOn || part.StageIndex != sim.Vessel.ActiveStageIndex)
            return 0;
        return part.Definition.SolidFuel
            ? BoosterRules.Thrust(part)
            : hasReachableFuel ? part.EffectiveThrust(sim.Throttle) : 0;
    }

    private void DrawFlightExhaust(FlightSimulator sim, Vec2d reference, Vector2 center,
        double scale, double referenceAngle)
    {
        if (scale < 3 || sim.Mode != FlightMode.Physics || !sim.Vessel.HasControl)
            return;

        Ors.Core.Physics.RigidBody2D body = sim.RigidBody;
        double cos = System.Math.Cos(body.Angle), sin = System.Math.Sin(body.Angle);
        bool hasReachableFuel = sim.Vessel.HasReachableFuel;

        foreach (PartInstance part in sim.Vessel.Parts)
        {
            double power = VisiblePower(sim, part, hasReachableFuel);
            if (!(power > 0) || !(part.Definition.Thrust > 0)) continue;
            // El núcleo actual aplica empuje axial a piezas rotadas; no se
            // inventa aquí una salida visual que contradiga esa simulación.
            double width = part.Rotation % 2 == 0 ? part.Definition.Width : part.Definition.Height;
            Vec2d mouth = new(part.GridX + width * .5, part.GridY);
            Vec2d tail = Vec2d.FromAngle(-System.Math.PI / 2 - part.GimbalAngle);
            Vector2 origin = Project(mouth);
            Vector2 axis = (Project(mouth + tail) - origin).Normalized();
            if (axis == Vector2.Zero) continue;
            Vector2 side = new(-axis.Y, axis.X);
            float strength = (float)System.Math.Clamp(power / part.Definition.Thrust, 0, 1);
            float radius = Mathf.Clamp((float)(width * scale) * .22f, 1, 25);
            float length = Mathf.Clamp(radius * (2.1f + 3.2f * strength), 4, 117);
            DrawLayer(radius, length, .40f, new Color(.56f, .29f, .15f, .42f));
            DrawLayer(radius * .66f, length * .82f, .30f, new Color(.98f, .65f, .34f, .77f));
            DrawLayer(radius * .37f, length * .56f, .15f, new Color(1f, .93f, .75f, .94f));

            void DrawLayer(float r, float l, float spread, Color color) =>
                DrawColoredPolygon(new[]
                {
                    origin + side * r,
                    origin + axis * (l * .36f) + side * (r * (1 + spread)),
                    origin + axis * l,
                    origin + axis * (l * .36f) - side * (r * (1 + spread)),
                    origin - side * r,
                }, color);
        }

        Vector2 Project(Vec2d local)
        {
            Vec2d d = local - body.LocalCenterOfMass;
            var rotated = new Vec2d(d.X * cos - d.Y * sin, d.X * sin + d.Y * cos);
            return ToScreen(body.Position + rotated, reference, center, scale, referenceAngle);
        }
    }
}
