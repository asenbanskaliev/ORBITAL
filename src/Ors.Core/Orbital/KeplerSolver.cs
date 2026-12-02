using Ors.Core.Numerics;

namespace Ors.Core.Orbital;

/// <summary>
/// Solver de la ecuacion de Kepler y utilidades de geometria conica.
/// Toda la propagacion orbital del simulador pasa por aca.
/// </summary>
public static class KeplerSolver
{
    /// <summary>Tolerancia de convergencia del solver iterativo.</summary>
    public const double Tolerance = 1e-7;

    private const int MaxIterations = 50;

    public static double Periapsis(double semiMajorAxis, double eccentricity)
        => semiMajorAxis * (1.0 - eccentricity);

    /// <summary>Apoapsis. Es infinito en orbitas parabolicas e hiperbolicas.</summary>
    public static double Apoapsis(double semiMajorAxis, double eccentricity)
        => eccentricity < 1.0 ? semiMajorAxis * (1.0 + eccentricity) : double.PositiveInfinity;

    /// <summary>Semi-latus rectum a partir del periapsis. Es la forma que usa el motor para propagar.</summary>
    public static double SemiLatusRectum(double periapsis, double eccentricity)
        => periapsis * (1.0 + eccentricity);

    /// <summary>
    /// Radio de la conica para una anomalia verdadera.
    /// r = p / (1 + e*cos(v))
    /// </summary>
    public static double RadiusAtTrueAnomaly(double semiLatusRectum, double eccentricity, double trueAnomaly)
        => semiLatusRectum / (1.0 + eccentricity * System.Math.Cos(trueAnomaly));

    /// <summary>Periodo orbital. Solo tiene sentido en orbitas cerradas.</summary>
    public static double Period(double semiMajorAxis, double gravitationalParameter)
        => System.Math.Sqrt(System.Math.Pow(semiMajorAxis, 3.0) / gravitationalParameter) * System.Math.Tau;

    /// <summary>Movimiento medio n = sqrt(mu / |a|^3).</summary>
    public static double MeanMotion(double semiMajorAxis, double gravitationalParameter)
    {
        double a = System.Math.Abs(semiMajorAxis);
        return System.Math.Sqrt(gravitationalParameter / (a * a * a));
    }

    /// <summary>Velocidad de escape a una distancia dada.</summary>
    /// <remarks>Se queda: magnitud de catalogo; la pantalla de datos orbitales debe mostrarla.</remarks>
    public static double EscapeVelocity(double gravitationalParameter, double radius)
        => System.Math.Sqrt(2.0 * gravitationalParameter / radius);

    /// <summary>Velocidad orbital circular.</summary>
    public static double CircularVelocity(double gravitationalParameter, double radius)
        => System.Math.Sqrt(gravitationalParameter / radius);

    /// <summary>
    /// Radio de la esfera de influencia (aproximacion de patched conics).
    /// r_soi = a * (m_cuerpo / m_padre)^0.4 * multiplicador
    /// </summary>
    public static double SphereOfInfluence(double semiMajorAxis, double bodyMass, double parentMass, double multiplier)
        => semiMajorAxis * System.Math.Pow(bodyMass / parentMass, 0.4) * multiplier;

    /// <summary>Convierte anomalia excentrica a anomalia verdadera.</summary>
    public static double TrueAnomalyFromEccentric(double eccentricAnomaly, double eccentricity)
    {
        if (eccentricity < 1.0)
        {
            return 2.0 * System.Math.Atan2(
                System.Math.Sqrt(1.0 + eccentricity) * System.Math.Sin(eccentricAnomaly / 2.0),
                System.Math.Sqrt(1.0 - eccentricity) * System.Math.Cos(eccentricAnomaly / 2.0));
        }

        if (eccentricity > 1.0)
        {
            return 2.0 * System.Math.Atan2(
                System.Math.Sqrt(eccentricity + 1.0) * System.Math.Sinh(eccentricAnomaly / 2.0),
                System.Math.Sqrt(eccentricity - 1.0) * System.Math.Cosh(eccentricAnomaly / 2.0));
        }

        return 2.0 * System.Math.Atan(eccentricAnomaly);
    }

    /// <summary>Convierte anomalia verdadera a anomalia excentrica.</summary>
    public static double EccentricAnomalyFromTrue(double trueAnomaly, double eccentricity)
    {
        if (eccentricity < 1.0)
        {
            return System.Math.Atan(
                System.Math.Tan(trueAnomaly / 2.0) / System.Math.Sqrt((1.0 + eccentricity) / (1.0 - eccentricity))) * 2.0;
        }

        double k = (eccentricity + System.Math.Cos(trueAnomaly)) / (1.0 + eccentricity * System.Math.Cos(trueAnomaly));
        double acosh = System.Math.Log(k + System.Math.Sqrt(k * k - 1.0));
        return acosh * System.Math.Sign(MathUtil.NormalizeAngle(trueAnomaly));
    }

    /// <summary>Anomalia media a partir de la anomalia verdadera.</summary>
    public static double MeanAnomaly(double eccentricity, double trueAnomaly)
    {
        if (eccentricity < 1.0)
        {
            double eccentricAnomaly = EccentricAnomalyFromTrue(trueAnomaly, eccentricity);
            return eccentricAnomaly - eccentricity * System.Math.Sin(eccentricAnomaly);
        }

        if (eccentricity > 1.0)
        {
            double k = (eccentricity + System.Math.Cos(trueAnomaly)) / (1.0 + eccentricity * System.Math.Cos(trueAnomaly));
            double h = System.Math.Log(k + System.Math.Sqrt(k * k - 1.0));
            return (eccentricity * System.Math.Sinh(h) - h) * System.Math.Sign(MathUtil.NormalizeAngle(trueAnomaly));
        }

        return 0.0;
    }

    /// <summary>
    /// Resuelve la ecuacion de Kepler M = E - e*sin(E) para la anomalia excentrica.
    /// Se elige el metodo segun la excentricidad porque Newton puro diverge cerca
    /// de e = 1 y el metodo de punto fijo converge lento con excentricidades altas.
    /// </summary>
    public static double EccentricAnomaly(double meanAnomaly, double eccentricity)
    {
        if (eccentricity >= 1.0)
        {
            return EccentricAnomalyHyperbolic(meanAnomaly, eccentricity);
        }

        if (eccentricity > 0.8)
        {
            return EccentricAnomalyHighEccentricity(meanAnomaly, eccentricity);
        }

        return EccentricAnomalyElliptical(meanAnomaly, eccentricity);
    }

    /// <summary>
    /// Iteracion de punto fijo con semilla de tercer orden. Converge rapido para
    /// excentricidades bajas, que es el caso de casi todas las orbitas del juego.
    /// </summary>
    private static double EccentricAnomalyElliptical(double meanAnomaly, double eccentricity)
    {
        double delta = 1.0;
        double eccentricAnomaly = meanAnomaly
                                  + eccentricity * System.Math.Sin(meanAnomaly)
                                  + 0.5 * eccentricity * eccentricity * System.Math.Sin(2.0 * meanAnomaly);

        int guard = 0;
        while (System.Math.Abs(delta) > Tolerance && guard++ < MaxIterations)
        {
            double residual = eccentricAnomaly - eccentricity * System.Math.Sin(eccentricAnomaly);
            delta = (meanAnomaly - residual) / (1.0 - eccentricity * System.Math.Cos(eccentricAnomaly));
            eccentricAnomaly += delta;
        }

        return eccentricAnomaly;
    }

    /// <summary>
    /// Metodo de Danby para excentricidades altas: mucho mas estable que Newton
    /// cuando la orbita roza el limite parabolico.
    /// </summary>
    private static double EccentricAnomalyHighEccentricity(double meanAnomaly, double eccentricity)
    {
        double eccentricAnomaly = meanAnomaly + 0.85 * eccentricity * System.Math.Sign(System.Math.Sin(meanAnomaly));
        for (int i = 0; i < MaxIterations; i++)
        {
            double esin = eccentricity * System.Math.Sin(eccentricAnomaly);
            double ecos = eccentricity * System.Math.Cos(eccentricAnomaly);
            double f = eccentricAnomaly - esin - meanAnomaly;
            double fp = 1.0 - ecos;
            double denom = fp + System.Math.Sign(fp) *
                System.Math.Sqrt(System.Math.Abs(16.0 * fp * fp - 20.0 * f * esin));
            if (System.Math.Abs(denom) < 1e-300)
            {
                break;
            }

            eccentricAnomaly += -5.0 * f / denom;
        }

        return eccentricAnomaly;
    }

    /// <summary>Newton-Raphson sobre la forma hiperbolica M = e*sinh(H) - H.</summary>
    private static double EccentricAnomalyHyperbolic(double meanAnomaly, double eccentricity)
    {
        if (double.IsInfinity(meanAnomaly))
        {
            return meanAnomaly;
        }

        double delta = 1.0;
        double seed = 2.0 * meanAnomaly / eccentricity;
        double h = System.Math.Log(System.Math.Sqrt(seed * seed + 1.0) + seed);

        int guard = 0;
        while (System.Math.Abs(delta) > Tolerance && guard++ < MaxIterations)
        {
            delta = (eccentricity * System.Math.Sinh(h) - h - meanAnomaly) / (eccentricity * System.Math.Cosh(h) - 1.0);
            h -= delta;
        }

        return h;
    }

    /// <summary>
    /// Vector velocidad normalizado de la conica, en el sistema rotado por el
    /// argumento del periapsis. Se multiplica luego por a^2*n*direction/r.
    /// </summary>
    public static Vec2d VelocityDirection(double eccentricAnomaly, double eccentricity, double argumentOfPeriapsis)
    {
        Vec2d normal = eccentricity < 1.0
            ? new Vec2d(-System.Math.Sin(eccentricAnomaly), System.Math.Cos(eccentricAnomaly) * System.Math.Sqrt(1.0 - eccentricity * eccentricity))
            : new Vec2d(-System.Math.Sinh(eccentricAnomaly), System.Math.Cosh(eccentricAnomaly) * System.Math.Sqrt(eccentricity * eccentricity - 1.0));

        return normal.Rotate(argumentOfPeriapsis);
    }

    /// <summary>Posicion sobre la conica para una anomalia verdadera.</summary>
    public static Vec2d PositionAtTrueAnomaly(double radius, double trueAnomaly, double argumentOfPeriapsis)
        => new(
            System.Math.Cos(trueAnomaly + argumentOfPeriapsis) * radius,
            System.Math.Sin(trueAnomaly + argumentOfPeriapsis) * radius);

}
