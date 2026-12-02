namespace Ors.Core.Numerics;

/// <summary>
/// Utilidades angulares y numericas compartidas por el resto del nucleo.
/// </summary>
public static class MathUtil
{
    public const double Tau = System.Math.PI * 2.0;
    public const double Deg2Rad = System.Math.PI / 180.0;
    public const double Rad2Deg = 180.0 / System.Math.PI;

    /// <summary>Aceleracion estandar usada por el juego para convertir masa a fuerza.</summary>
    public const double G0 = 9.8;

    public static double Clamp(double value, double min, double max)
        => value < min ? min : value > max ? max : value;

    public static double Clamp01(double value) => Clamp(value, 0.0, 1.0);

    public static double InverseLerp(double a, double b, double value)
        => System.Math.Abs(b - a) < 1e-300 ? 0.0 : Clamp01((value - a) / (b - a));

    /// <summary>Normaliza un angulo al rango (-pi, pi].</summary>
    public static double NormalizeAngle(double angle)
    {
        if (angle > -System.Math.PI && angle <= System.Math.PI)
        {
            return angle;
        }

        angle %= Tau;
        if (angle > System.Math.PI)
        {
            angle -= Tau;
        }
        else if (angle <= -System.Math.PI)
        {
            angle += Tau;
        }

        return angle;
    }

    /// <summary>Normaliza un angulo al rango [0, 2*pi).</summary>
    public static double PositiveAngle(double angle)
    {
        angle %= Tau;
        // Un negativo diminuto (-1e-16) suma Tau y redondea a Tau; el borde
        // superior del rango es abierto, asi que ese caso vuelve a cero.
        double wrapped = angle < 0 ? angle + Tau : angle;
        return wrapped >= Tau ? 0.0 : wrapped;
    }

    /// <summary>
    /// Diferencia angular con signo entre dos angulos, en el rango (-pi, pi].
    /// Es la operacion que usa el piloto para saber cuanto le falta girar.
    /// </summary>
    public static double AngleDifference(double from, double to) => NormalizeAngle(to - from);

    /// <summary>
    /// Interpolacion angular por el camino corto. Utilidad del nucleo, fijada
    /// por <c>MathTests</c>; no hay camara que la llame.
    /// </summary>
    /// <remarks>Se queda: la fija <c>MathTests</c>; la camara y el HUD la usaran cuando suavicen giros.</remarks>
    public static double LerpAngle(double from, double to, double t)
        => NormalizeAngle(from + AngleDifference(from, to) * t);

    /// <summary>Redondea al multiplo indicado, con desempate hacia arriba.</summary>
    /// <remarks>Se queda: la fija <c>MathTests</c>; su unico llamador previsto son las pruebas.</remarks>
    public static double RoundToMultiple(double value, double multiple)
        => multiple <= 0 ? value : System.Math.Round(value / multiple, System.MidpointRounding.AwayFromZero) * multiple;

    /// <summary>
    /// Interpolacion suave (smoothstep). Utilidad del nucleo, fijada por
    /// <c>MathTests</c>; no hay camara ni desvanecido de atmosfera que la usen.
    /// </summary>
    /// <remarks>Se queda: la fija <c>MathTests</c>; la camara y el desvanecido de atmosfera la usaran.</remarks>
    public static double SmoothStep(double edge0, double edge1, double value)
    {
        double t = InverseLerp(edge0, edge1, value);
        return t * t * (3.0 - 2.0 * t);
    }

    public static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

    public static bool IsFinite(Vec2d value) => IsFinite(value.X) && IsFinite(value.Y);
}
