using Ors.Core.Numerics;

namespace Ors.Core.Physics;

/// <summary>
/// Cuerpo rigido bidimensional con integracion de Euler semi-implicito.
///
/// Se eligio Euler semi-implicito (actualizar velocidad y despues posicion con
/// la velocidad nueva) porque es lo que hace la obra de referencia y porque,
/// a diferencia del Euler explicito, conserva la energia en orbitas circulares
/// de forma estable con pasos fijos razonables.
/// </summary>
public sealed class RigidBody2D
{
    /// <summary>Posicion relativa al cuerpo central, en metros.</summary>
    public Vec2d Position;

    /// <summary>Velocidad relativa al cuerpo central, en m/s.</summary>
    public Vec2d Velocity;

    /// <summary>Angulo de giro del cuerpo, en radianes.</summary>
    public double Angle;

    /// <summary>Velocidad angular, en rad/s.</summary>
    public double AngularVelocity;

    /// <summary>Masa total, en toneladas.</summary>
    public double Mass = 1.0;

    /// <summary>Momento de inercia alrededor del centro de masa, en t*m^2.</summary>
    public double Inertia = 1.0;

    /// <summary>
    /// Centro de masa en coordenadas locales de la nave. Se usa para convertir
    /// un punto local a un desplazamiento respecto del centro de masa, que es
    /// el punto que sigue la trayectoria.
    /// </summary>
    public Vec2d LocalCenterOfMass;

    /// <summary>Aceleracion acumulada de fuerzas externas (gravedad) en el ultimo paso.</summary>
    public Vec2d ExternalAcceleration;

    private Vec2d _accumulatedForce;
    private double _accumulatedTorque;

    public RigidBody2D(Vec2d position, Vec2d velocity, double mass, double inertia)
    {
        Position = position;
        Velocity = velocity;
        Mass = mass;
        Inertia = inertia;
    }

    /// <summary>Limpia los acumuladores de fuerza y torque del paso.</summary>
    public void ClearForces()
    {
        _accumulatedForce = Vec2d.Zero;
        _accumulatedTorque = 0.0;
    }

    /// <summary>Aplica una fuerza en el centro de masa.</summary>
    public void AddForce(Vec2d force) => _accumulatedForce += force;

    /// <summary>
    /// Aplica una fuerza en un punto del mundo, generando tambien torque.
    /// Es lo que permite que los motores descentrados giren la nave.
    /// </summary>
    public void AddForceAtPosition(Vec2d force, Vec2d worldPosition)
    {
        _accumulatedForce += force;
        _accumulatedTorque += Vec2d.Cross(worldPosition - Position, force);
    }

    /// <summary>Aplica un torque puro.</summary>
    public void AddTorque(double torque) => _accumulatedTorque += torque;

    /// <summary>
    /// Integra un paso de simulacion.
    /// <paramref name="gravityAcceleration"/> ya viene en m/s^2 y se aplica como
    /// aceleracion directa (no como fuerza) para no perder precision cuando la
    /// masa cambia por consumo de combustible.
    /// </summary>
    public void Step(double deltaTime, Vec2d gravityAcceleration)
    {
        if (deltaTime <= 0 || Mass <= 0)
        {
            return;
        }

        ExternalAcceleration = gravityAcceleration;

        // a = g + F/m
        Vec2d acceleration = gravityAcceleration + _accumulatedForce / Mass;
        Velocity += acceleration * deltaTime;
        Position += Velocity * deltaTime;

        if (Inertia > 0)
        {
            double angularAcceleration = _accumulatedTorque / Inertia;
            AngularVelocity += angularAcceleration * deltaTime;
            Angle = MathUtil.NormalizeAngle(Angle + AngularVelocity * deltaTime);
        }

        ClearForces();
    }

    /// <summary>Fuerza total acumulada. Solo para diagnostico y pruebas.</summary>
    /// <remarks>Se queda como sonda de diagnostico; la consultan las pruebas de fuerzas y un panel de depuracion la mostraria.</remarks>
    public Vec2d AccumulatedForce => _accumulatedForce;

    /// <summary>Torque total acumulado. Solo para diagnostico y pruebas.</summary>
    /// <remarks>Se queda como sonda de diagnostico; la consultan las pruebas de giro y un panel de depuracion lo mostraria.</remarks>
    public double AccumulatedTorque => _accumulatedTorque;

    /// <summary>
    /// Posicion del centro de masa en coordenadas del mundo.
    /// La posicion del cuerpo ES el centro de masa: asi la trayectoria no salta
    /// cuando el centro de masa cambia al consumir combustible o girar la nave.
    /// </summary>
    public Vec2d WorldCenterOfMass => Position;

    /// <summary>
    /// Posicion en el mundo de un punto expresado en coordenadas locales del
    /// cuerpo, medidas desde su centro de masa.
    /// </summary>
    public Vec2d LocalPointToWorld(Vec2d localFromCenterOfMass)
        => Position + localFromCenterOfMass.Rotate(Angle);

    /// <summary>Velocidad de un punto del cuerpo en coordenadas del mundo.</summary>
    public Vec2d VelocityAtPoint(Vec2d worldPosition)
    {
        Vec2d r = worldPosition - WorldCenterOfMass;
        return Velocity + new Vec2d(-AngularVelocity * r.Y, AngularVelocity * r.X);
    }
}
