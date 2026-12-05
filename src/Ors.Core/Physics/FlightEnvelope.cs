using Ors.Core.Numerics;

namespace Ors.Core.Physics;

/// <summary>Estimaciones de vuelo de solo lectura; no alteran las fuerzas.</summary>
public static class FlightEnvelope
{
    /// <summary>Presión dinámica en kPa: la densidad del núcleo está en t/m³.</summary>
    public static double? DynamicPressureKPa(FlightSimulator sim)
    {
        ArgumentNullException.ThrowIfNull(sim);
        var body = sim.RigidBody;
        double density = sim.AirDensity;
        if (!double.IsFinite(density) || density < 0) return null;
        if (density == 0) return 0;
        var relative = CoRotation.AirRelativeVelocity(sim.CurrentBody, body.Position, body.Velocity);
        double value = .5 * density * relative.SqrMagnitude;
        return double.IsFinite(value) ? value : null;
    }

    /// <summary>
    /// Distancia ideal para anular la caída con empuje vertical máximo y masa
    /// y gravedad constantes. No incluye giro, arrastre, pendiente ni combustible
    /// que se agote: no es una predicción de contacto ni promete aterrizar.
    /// Nulo significa que no hay estimación válida de frenado propulsivo.
    /// </summary>
    public static double? IdealBrakingDistance(double downwardSpeed, double thrustAcceleration, double gravity)
    {
        if (!double.IsFinite(downwardSpeed) || downwardSpeed < 0
            || !double.IsFinite(thrustAcceleration) || thrustAcceleration < 0
            || !double.IsFinite(gravity) || gravity < 0)
            return null;
        if (downwardSpeed == 0) return 0;
        double net = thrustAcceleration - gravity;
        if (!(net > 0)) return null;
        double distance = downwardSpeed * downwardSpeed / (2 * net);
        return double.IsFinite(distance) ? distance : null;
    }

    /// <summary>Estimación con el empuje disponible de la etapa activa.</summary>
    public static double? IdealBrakingDistance(FlightSimulator sim)
    {
        ArgumentNullException.ThrowIfNull(sim);
        if (sim.Mode != FlightMode.Physics || sim.VerticalSpeed >= 0
            || !(sim.RigidBody.Mass > 0) || sim.Sandbox.NoGravity)
            return null;
        double acceleration = sim.Vessel.ActiveThrust * MathUtil.G0 / sim.RigidBody.Mass;
        double gravity = sim.ContactGravityMagnitudeAt(sim.RigidBody.Position);
        return IdealBrakingDistance(-sim.VerticalSpeed, acceleration, gravity);
    }
}
