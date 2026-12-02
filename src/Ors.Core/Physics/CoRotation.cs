using Ors.Core.Numerics;
using Ors.Core.World;

namespace Ors.Core.Physics;

/// <summary>
/// Velocidad con la que la rotación del cuerpo arrastra a su superficie y a su
/// atmósfera en un punto: la co-rotación.
///
/// Es una sola cuenta para todos los lectores. El aire se mueve con el suelo, así
/// que el mismo vector sirve para el arrastre relativo, para la regla del
/// paracaídas, para medir un impacto contra el terreno, para colocar una nave
/// apoyada y para el estado inicial del juego. Antes cada lector repetía la
/// fórmula y una corrección en uno dejaba a los otros midiendo otro marco
/// (item 568: la unidad 562 arregló el impacto y el paracaídas siguió con su
/// propia copia hasta esta unidad).
/// </summary>
public static class CoRotation
{
    /// <summary>
    /// Velocidad del suelo —y del aire que lo acompaña— en
    /// <paramref name="position"/>, en las coordenadas del cuerpo.
    ///
    /// Es cero en un cuerpo que no gira. Un periodo negativo es rotación
    /// retrógrada: el signo lleva el sentido y el vector gira al revés, igual
    /// que <see cref="CelestialBody.RotationAt"/>.
    /// </summary>
    public static Vec2d VelocityAt(CelestialBody body, Vec2d position)
    {
        if (body.RotationPeriod == 0)
        {
            return Vec2d.Zero;
        }

        double angularSpeed = System.Math.Tau / body.RotationPeriod;
        return new Vec2d(-angularSpeed * position.Y, angularSpeed * position.X);
    }

    /// <summary>
    /// Velocidad de la nave relativa al aire: la del cuerpo rígido menos la
    /// co-rotación. Una nave quieta sobre un cuerpo que gira ya tiene velocidad
    /// relativa, y el aire es el marco en el que se mide el arrastre y el
    /// despliegue del paracaídas.
    /// </summary>
    public static Vec2d AirRelativeVelocity(CelestialBody body, Vec2d position, Vec2d velocity)
        => velocity - VelocityAt(body, position);
}
