using Ors.Core.Numerics;

namespace Ors.Core.Orbital;

/// <summary>
/// Estado instantaneo de un objeto en orbita: posicion relativa al cuerpo,
/// velocidad relativa y tiempo.
/// </summary>
public readonly struct OrbitalState
{
    public readonly double Time;
    public readonly Vec2d Position;
    public readonly Vec2d Velocity;

    public OrbitalState(double time, Vec2d position, Vec2d velocity)
    {
        Time = time;
        Position = position;
        Velocity = velocity;
    }

    public double Radius => Position.Magnitude;
    public double Speed => Velocity.Magnitude;
    public double Altitude(double bodyRadius) => Radius - bodyRadius;

    public OrbitalState WithVelocity(Vec2d velocity) => new(Time, Position, velocity);

    /// <summary>
    /// Energia especifica orbital: eps = v^2/2 - mu/r.
    /// Negativa en orbitas cerradas, cero en parabolicas, positiva en hiperbolicas.
    /// </summary>
    public double SpecificEnergy(double gravitationalParameter)
        => Velocity.SqrMagnitude / 2.0 - gravitationalParameter / Radius;

    public override string ToString()
        => $"t={Time:0.##} r={Position} v={Velocity}";
}

/// <summary>
/// Conica orbital alrededor de un parametro gravitacional.
/// Propaga analiticamente con la ecuacion de Kepler, que es lo que permite
/// acelerar el tiempo sin integrar fisica paso a paso.
/// </summary>
public sealed class ConicOrbit
{
    /// <summary>
    /// Media anchura de la banda de la parabola. Con |e - 1| por debajo, el
    /// termino (1 - e) se cancela contra el semieje mayor y la anomalia
    /// verdadera no resuelve 1 + e*cos(v) cerca de la asintota, asi que la
    /// conica no pasa por el estado de origen y la propagacion sale NaN.
    /// </summary>
    private const double ParabolaBand = 1e-9;

    /// <summary>Parametro gravitacional del cuerpo central.</summary>
    public double GravitationalParameter { get; }

    /// <summary>Semieje mayor. Negativo en orbitas hiperbolicas.</summary>
    public double SemiMajorAxis { get; }

    /// <summary>Excentricidad.</summary>
    public double Eccentricity { get; }

    /// <summary>Argumento del periapsis, en radianes.</summary>
    public double ArgumentOfPeriapsis { get; }

    /// <summary>Semi-latus rectum.</summary>
    public double SemiLatusRectum { get; }

    /// <summary>Sentido de giro: +1 antihorario, -1 horario.</summary>
    public int Direction { get; }

    /// <summary>Movimiento medio.</summary>
    public double MeanMotion { get; }

    /// <summary>Periodo orbital. Cero si la orbita es abierta.</summary>
    public double Period { get; }

    /// <summary>Radio del periapsis.</summary>
    public double Periapsis { get; }

    /// <summary>Radio del apoapsis. Infinito si la orbita es abierta.</summary>
    public double Apoapsis { get; }

    /// <summary>Instante de paso por el periapsis que usa la propagacion.</summary>
    public double PeriapsisPassageTime { get; }

    /// <summary>Estado usado como origen de la orbita.</summary>
    public OrbitalState Origin { get; }

    /// <summary>Indica si la orbita se cierra sobre si misma.</summary>
    public bool IsClosed => Eccentricity < 1.0;

    /// <summary>Indica si la trayectoria escapa del cuerpo central.</summary>
    /// <remarks>Se queda como simetrica de <see cref="IsClosed"/>; la pantalla de trayectoria debe marcarlo.</remarks>
    public bool IsEscaping => Eccentricity >= 1.0;

    private ConicOrbit(
        OrbitalState origin,
        double gravitationalParameter,
        double semiMajorAxis,
        double eccentricity,
        double argumentOfPeriapsis,
        int direction)
    {
        Origin = origin;
        GravitationalParameter = gravitationalParameter;
        SemiMajorAxis = semiMajorAxis;
        Eccentricity = eccentricity;
        ArgumentOfPeriapsis = argumentOfPeriapsis;
        Direction = direction;

        Periapsis = KeplerSolver.Periapsis(semiMajorAxis, eccentricity);
        Apoapsis = KeplerSolver.Apoapsis(semiMajorAxis, eccentricity);
        SemiLatusRectum = KeplerSolver.SemiLatusRectum(Periapsis, eccentricity);
        MeanMotion = KeplerSolver.MeanMotion(semiMajorAxis, gravitationalParameter);
        Period = IsClosed ? KeplerSolver.Period(semiMajorAxis, gravitationalParameter) : 0.0;

        double trueAnomaly = MathUtil.NormalizeAngle(origin.Position.AngleRadians - argumentOfPeriapsis);
        double meanAnomaly = KeplerSolver.MeanAnomaly(eccentricity, trueAnomaly);
        PeriapsisPassageTime = origin.Time - meanAnomaly / MeanMotion * direction - Period * 10.0;
    }

    /// <summary>
    /// Crea la conica a partir de un estado de posicion y velocidad.
    /// Devuelve null si el estado no define una orbita valida (velocidad nula,
    /// geometria degenerada, energia no finita) o si la excentricidad cae en la
    /// banda de la parabola, donde la conica no es representable en coma flotante.
    /// </summary>
    public static ConicOrbit? TryCreate(OrbitalState state, double gravitationalParameter)
    {
        if (!MathUtil.IsFinite(state.Position) || !MathUtil.IsFinite(state.Velocity))
        {
            return null;
        }

        double radius = state.Radius;
        if (radius < 1e-9 || gravitationalParameter <= 0)
        {
            return null;
        }

        double h = Vec2d.Cross(state.Position, state.Velocity);
        if (double.IsNaN(h) || System.Math.Abs(h) < 1e-12)
        {
            // Sin momento angular no hay conica: caida radial pura.
            return null;
        }

        // Vector excentricidad: e = (v x h)/mu - r_hat
        Vec2d eVec = new Vec2d(state.Velocity.Y * h, -state.Velocity.X * h) / gravitationalParameter
                     - state.Position.Normalized;
        double eccentricity = eVec.Magnitude;

        // La parabola exacta no es un estado que el motor pueda propagar: es un
        // limite de medida cero y la banda a su alrededor pierde todos los
        // digitos de (1 - e). Medido con 100 km/s radiales y 1 mm/s
        // transversales, e = 1 + 8,9e-16 deja 1 + e*cos(v) = 0 en el propio
        // estado, la anomalia media sale infinita menos infinita y el nodo
        // dibuja NaN en el mapa.
        //
        // El error en el punto de encendido no decrece de forma monotona al
        // alejarse de la parabola: con e - 1 = 1e-12 la conica erra 23,3 m y
        // con 4e-12 erra 27,6 m. Lo que acota el borde aceptado es el lado de
        // afuera: con e - 1 = 1e-9, el primer valor fuera de la banda, el
        // error ya es de centimetros (0,03 a 0,05 m medidos). Dentro de la
        // banda el estado no se puede propagar, y por eso se rechaza entera.
        // Lo mide BandaParabolicaTests.PisoDeLaBanda_RechazaJustoPorDebajoYAceptaJustoPorEncima.
        if (System.Math.Abs(eccentricity - 1.0) < ParabolaBand)
        {
            return null;
        }

        // Semieje mayor por energia especifica: a = -mu / (2*eps)
        double specificEnergy = state.SpecificEnergy(gravitationalParameter);
        if (System.Math.Abs(specificEnergy) < 1e-300)
        {
            return null;
        }

        double semiMajorAxis = -gravitationalParameter / (2.0 * specificEnergy);
        if (!MathUtil.IsFinite(semiMajorAxis))
        {
            return null;
        }

        double argumentOfPeriapsis = eVec.AngleRadians;
        int direction = System.Math.Sign(h);
        if (direction == 0)
        {
            direction = 1;
        }

        return new ConicOrbit(state, gravitationalParameter, semiMajorAxis, eccentricity, argumentOfPeriapsis, direction);
    }

    /// <summary>Crea una orbita circular directa, util para cuerpos y pruebas.</summary>
    public static ConicOrbit Circular(double radius, double gravitationalParameter, double time = 0.0, double phase = 0.0)
    {
        Vec2d position = Vec2d.FromAngle(phase, radius);
        Vec2d velocity = Vec2d.FromAngle(phase + System.Math.PI / 2.0, KeplerSolver.CircularVelocity(gravitationalParameter, radius));
        return TryCreate(new OrbitalState(time, position, velocity), gravitationalParameter)
               ?? throw new InvalidOperationException("No se pudo crear una orbita circular valida.");
    }

    /// <summary>Crea una orbita a partir de elementos clasicos.</summary>
    public static ConicOrbit FromElements(
        double semiMajorAxis,
        double eccentricity,
        double argumentOfPeriapsis,
        double trueAnomaly,
        double gravitationalParameter,
        double time = 0.0,
        int direction = 1)
    {
        double periapsis = KeplerSolver.Periapsis(semiMajorAxis, eccentricity);
        double slr = KeplerSolver.SemiLatusRectum(periapsis, eccentricity);
        double radius = KeplerSolver.RadiusAtTrueAnomaly(slr, eccentricity, trueAnomaly);
        Vec2d position = KeplerSolver.PositionAtTrueAnomaly(radius, trueAnomaly, argumentOfPeriapsis);

        double meanMotion = KeplerSolver.MeanMotion(semiMajorAxis, gravitationalParameter);
        double eccentricAnomaly = KeplerSolver.EccentricAnomalyFromTrue(trueAnomaly, eccentricity);
        Vec2d velocity = KeplerSolver.VelocityDirection(eccentricAnomaly, eccentricity, argumentOfPeriapsis)
                         * (semiMajorAxis * semiMajorAxis * meanMotion * direction / radius);

        return TryCreate(new OrbitalState(time, position, velocity), gravitationalParameter)
               ?? throw new InvalidOperationException("Elementos orbitales invalidos.");
    }

    /// <summary>Anomalia verdadera en un instante dado, normalizada a (-pi, pi].</summary>
    public double TrueAnomalyAt(double time)
    {
        double meanAnomaly = (time - PeriapsisPassageTime) * MeanMotion * Direction;
        double eccentricAnomaly = KeplerSolver.EccentricAnomaly(meanAnomaly, Eccentricity);
        return MathUtil.NormalizeAngle(KeplerSolver.TrueAnomalyFromEccentric(eccentricAnomaly, Eccentricity));
    }

    /// <summary>Posicion relativa al cuerpo central en un instante dado.</summary>
    public Vec2d PositionAt(double time)
    {
        double trueAnomaly = TrueAnomalyAt(time);
        double radius = KeplerSolver.RadiusAtTrueAnomaly(SemiLatusRectum, Eccentricity, trueAnomaly);
        return KeplerSolver.PositionAtTrueAnomaly(radius, trueAnomaly, ArgumentOfPeriapsis);
    }

    /// <summary>Velocidad relativa al cuerpo central en un instante dado.</summary>
    public Vec2d VelocityAt(double time)
    {
        double meanAnomaly = (time - PeriapsisPassageTime) * MeanMotion * Direction;
        double eccentricAnomaly = KeplerSolver.EccentricAnomaly(meanAnomaly, Eccentricity);
        double trueAnomaly = KeplerSolver.TrueAnomalyFromEccentric(eccentricAnomaly, Eccentricity);
        double radius = KeplerSolver.RadiusAtTrueAnomaly(SemiLatusRectum, Eccentricity, trueAnomaly);
        if (radius <= 0)
        {
            return Vec2d.Zero;
        }

        return KeplerSolver.VelocityDirection(eccentricAnomaly, Eccentricity, ArgumentOfPeriapsis)
               * (SemiMajorAxis * SemiMajorAxis * MeanMotion * Direction / radius);
    }

    /// <summary>Estado completo en un instante dado.</summary>
    public OrbitalState StateAt(double time) => new(time, PositionAt(time), VelocityAt(time));

    /// <summary>
    /// Tiempo del proximo paso por un angulo orbital dado, buscando hacia adelante
    /// desde <paramref name="fromTime"/>. Devuelve +infinito si no ocurre.
    /// </summary>
    public double NextTimeAtTrueAnomaly(double fromTime, double targetTrueAnomaly)
    {
        if (!IsClosed)
        {
            return double.PositiveInfinity;
        }

        double current = TrueAnomalyAt(fromTime);
        double meanNow = KeplerSolver.MeanAnomaly(Eccentricity, current);
        double meanTarget = KeplerSolver.MeanAnomaly(Eccentricity, targetTrueAnomaly);

        // La anomalia media avanza siempre en el sentido de giro de la orbita.
        double advance = Direction > 0 ? meanTarget - meanNow : meanNow - meanTarget;
        while (advance <= 0)
        {
            advance += System.Math.Tau;
        }

        return fromTime + advance / MeanMotion;
    }

    public override string ToString()
        => $"a={SemiMajorAxis:0.###e3} e={Eccentricity:0.####} pe={Periapsis:0.###e3} ap={Apoapsis:0.###e3} T={Period:0.##}s";
}
