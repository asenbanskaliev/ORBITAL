using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «propagacion kepleriana» de C14 (item 582): la ecuacion de Kepler por
/// residuo (P-09) y el momento angular especifico constante (P-06).
///
/// Los dos oraculos son independientes del propagador:
/// <list type="bullet">
/// <item>el residuo de Kepler no lee la anomalia que devuelve el solucionador:
/// la deduce del estado (posicion y velocidad) con las relaciones de libro
/// r = a(1 - e cos E), r.v = e sqrt(mu a) sin E, la vis-viva para a y
/// e^2 = 1 + 2 eps h^2 / mu^2 para e, y despues exige que la anomalia media
/// avance exactamente a n = sqrt(mu / a^3) por segundo;</item>
/// <item>el momento angular se calcula con el producto vectorial del estado
/// propagado, no se lee de ningun campo.</item>
/// </list>
/// Si el propagador reutilizara sus propias formulas para producir la entrada,
/// un error entraria por los dos lados y la propiedad lo heredaria. Por eso el
/// estado de origen sale de <see cref="OrbitalPropertyTests.FromElements"/>, que
/// reescribe la conica, y no de <see cref="KeplerSolver"/>.
///
/// Dominio (mu de la Tierra del juego, g = 9,8 y R = 314970 m):
/// <list type="bullet">
/// <item>radio de periapsis rp = R (1,1 + 2u) con u uniforme en [0, 1), o sea
/// entre 346.467 m y 976.407 m: por encima del terreno y lejos de la banda
/// parabolica;</item>
/// <item>excentricidad en dos familias: eliptica e = 0,02 + 0,86u en
/// [0,02, 0,88) —la cota superior deja margen al termino 1 - e^2 de la
/// vis-viva— e hiperbolica e = 1,05 + 1,95u en [1,05, 3).</item>
/// </list>
/// </summary>
public class PropertyOrbitTests
{
    /// <summary>Radio de la Tierra del juego, en metros: literal del catalogo.</summary>
    private const double EarthR = 314_970.0;

    /// <summary>Parametro gravitacional de la Tierra del juego, en m^3/s^2: mu = g0 R^2 con g0 = 9,8.</summary>
    private const double EarthMu = 9.8 * EarthR * EarthR;

    /// <summary>Semilla literal del generador del residuo: cambia el orden de las muestras, no la regla.</summary>
    private const int ResidualSeed = 20261201;

    /// <summary>Semilla literal del generador del momento angular.</summary>
    private const int MomentumSeed = 20261202;

    /// <summary>Muestras por propiedad. Cien por familia, como pide el plan de C14.</summary>
    private const int Samples = 100;

    /// <summary>
    /// Instantes medidos por muestra. Ocho, repartidos en el tramo declarado de
    /// cada familia, para que el residuo se mida lejos del origen y no solo en
    /// el punto de partida.
    /// </summary>
    private const int Instants = 8;

    /// <summary>
    /// Tolerancia del residuo de Kepler, en radianes.
    ///
    /// Cuenta de la cota. El residuo es una diferencia de anomalias medias y cada
    /// una se obtiene de dM = (1 - e cos E) dE = (r/a) dE. Los tres errores que
    /// entran son:
    /// <list type="number">
    /// <item>el redondeo de la posicion y la velocidad del estado propagado, de
    /// ~2,2e-16 relativo; al pasar por sin E = (r.v)/(e sqrt(mu a)) el error
    /// absoluto se amplifica por 1/e, que en el dominio vale a lo sumo 50 (con
    /// e = 0,02), y queda en 1,1e-14;</item>
    /// <item>la condicion de la vis-viva: eps = v^2/2 - mu/r sufre una
    /// cancelacion de (v^2/2)/|eps| = (1 + e)/(1 - e), que con e = 0,88 vale
    /// 15,7, asi que el error relativo de a es 3,5e-15 y el de r/a queda del
    /// mismo orden;</item>
    /// <item>la amplitud de la anomalia media misma: en las hiperbolicas del
    /// dominio M crece hasta ~1e4 rad, y una diferencia de dos M hereda el
    /// redondeo del orden de 2,2e-16 · |M| = 2,2e-12. Es el termino que manda.
    /// </item>
    /// </list>
    /// La cota de la suma queda en ~2,3e-12 y el peor residuo medido sobre las 800
    /// evaluaciones es 8,4e-13. La tolerancia de 1e-11 deja un orden de margen
    /// sobre la cota y sigue estando cuatro ordenes por debajo de la tolerancia de
    /// convergencia del propio solucionador (<c>KeplerSolver.Tolerance</c> = 1e-7):
    /// un solucionador que devolviera una E que no satisface M = E - e sin E se
    /// desvia mucho mas que eso.
    /// </summary>
    private const double ResidualTolerance = 1e-11;

    /// <summary>
    /// Tolerancia del momento angular especifico, relativa a |h| del origen.
    ///
    /// La propagacion de una conica es algebraica: posicion y velocidad salen de
    /// senos y cosenos del mismo angulo, asi que h = r x v reproduce
    /// sqrt(mu p) con dos productos y una suma. El error es el del redondeo,
    /// ~4,4e-16 relativo por operacion, amplificado por la condicion de la
    /// geometria cerca del apoapsis. Medido sobre las 800 evaluaciones del dominio
    /// el peor error es 2,3e-14; el piso de 1e-12 es el de la resenada de
    /// <c>propiedades.md</c> §6 para los rieles y deja cuarenta veces de margen.
    /// </summary>
    private const double MomentumTolerance = 1e-12;

    /// <summary>
    /// P-09: para toda orbita del dominio y todo instante medido, la anomalia
    /// media deducida del estado propagado avanza exactamente
    /// n = sqrt(mu/a^3) por segundo, o sea que el estado satisface la ecuacion de
    /// Kepler M = E - e sin E (eliptica) o M = e sinh H - H (hiperbolica) con el
    /// tiempo.
    ///
    /// Es el oraculo que el inventario pide (R02): la energia solo dice que la
    /// orbita es plausible, no que la ecuacion que el solucionador resuelve este
    /// bien resuelta.
    /// </summary>
    [Fact]
    public void OrbitaPropagada_SatisfaceLaEcuacionDeKeplerEnTodoInstante()
    {
        var rng = new Random(ResidualSeed);
        double worst = 0.0;
        string worstWhere = "sin muestras";
        int elliptical = 0;
        int hyperbolic = 0;

        for (int i = 0; i < Samples; i++)
        {
            OrbitalState origin = Sample(rng, out string family, out bool isClosed);
            ConicOrbit? orbit = ConicOrbit.TryCreate(origin, EarthMu);

            Assert.NotNull(orbit);
            Assert.Equal(isClosed, orbit!.IsClosed);

            if (isClosed)
            {
                elliptical++;
            }
            else
            {
                hyperbolic++;
            }

            double semiMajorAxis = System.Math.Abs(SemiMajorAxis(origin));
            double meanMotion = System.Math.Sqrt(EarthMu / (semiMajorAxis * semiMajorAxis * semiMajorAxis));
            double span = isClosed
                ? 2.0 * System.Math.PI * System.Math.Sqrt(semiMajorAxis * semiMajorAxis * semiMajorAxis / EarthMu)
                : 5.0 * System.Math.Sqrt(origin.Radius * origin.Radius * origin.Radius / EarthMu);

            double motionSign = Sign(Vec2d.Cross(origin.Position, origin.Velocity));
            double meanAnomaly0 = MeanAnomalyFromState(origin.Position, origin.Velocity, motionSign, out double eccentricity);

            for (int k = 1; k <= Instants; k++)
            {
                // Reparto determinista del tramo: asi el residuo se mide en todo
                // el recorrido y la muestra 0 siempre cae en el mismo instante.
                double elapsed = span * (k / (double)Instants);
                OrbitalState state = orbit.StateAt(origin.Time + elapsed);
                double meanAnomaly = MeanAnomalyFromState(
                    state.Position,
                    state.Velocity,
                    motionSign,
                    out double eccentricityAt);

                string where =
                    $"muestra {i} ({family}) instante {k} t={elapsed:E3} s r={state.Radius:E3} m " +
                    $"e={eccentricity:0.######} e_prop={eccentricityAt:0.######} " +
                    $"M0={meanAnomaly0:E6} M={meanAnomaly:E6}";

                // La excentricidad deducida del estado propagado tiene que ser la
                // misma: si cambia, el estado se salio de la conica y el residuo
                // de abajo no estaria midiendo la ecuacion de Kepler.
                Assert.True(
                    System.Math.Abs(eccentricityAt - eccentricity) <= 1e-9 * eccentricity,
                    $"la excentricidad cambio de {eccentricity:0.############} a {eccentricityAt:0.############} en la {where}");

                double expected = motionSign * meanMotion * elapsed;
                double residual = isClosed
                    ? MathUtil.NormalizeAngle(meanAnomaly - meanAnomaly0 - expected)
                    : meanAnomaly - meanAnomaly0 - expected;

                if (System.Math.Abs(residual) > System.Math.Abs(worst))
                {
                    worst = residual;
                    worstWhere = $"{where} n={meanMotion:E6} rad/s esperado={expected:E6}";
                }

                Assert.True(
                    System.Math.Abs(residual) <= ResidualTolerance,
                    $"residuo de Kepler {residual:E3} rad (tolerancia {ResidualTolerance:E1}) en la {where}");
            }
        }

        // El dominio tiene que ejercitar las dos formulas: si solo saliera una,
        // la mitad del solucionador quedaria sin vigilar.
        Assert.True(elliptical > Samples / 4, $"solo {elliptical} muestras elipticas de {Samples}");
        Assert.True(hyperbolic > Samples / 4, $"solo {hyperbolic} muestras hiperbolicas de {Samples}");
        Assert.True(
            System.Math.Abs(worst) <= ResidualTolerance,
            $"el peor residuo medido fue {worst:E3} rad en la {worstWhere} (semilla {ResidualSeed})");
    }

    /// <summary>
    /// P-06: el momento angular especifico h = r x v es constante a lo largo de
    /// la propagacion, con la tolerancia relativa de <see cref="MomentumTolerance"/>.
    /// Se mide tambien sobre orbitas abiertas: la cantidad se conserva igual y
    /// ninguna prueba del repositorio la afirmaba (R03).
    /// </summary>
    [Fact]
    public void OrbitaPropagada_ConservaElMomentoAngularEspecifico()
    {
        var rng = new Random(MomentumSeed);
        double worst = 0.0;

        for (int i = 0; i < Samples; i++)
        {
            OrbitalState origin = Sample(rng, out string family, out bool isClosed);
            ConicOrbit? orbit = ConicOrbit.TryCreate(origin, EarthMu);

            Assert.NotNull(orbit);

            double semiMajorAxis = System.Math.Abs(SemiMajorAxis(origin));
            double period = 2.0 * System.Math.PI * System.Math.Sqrt(semiMajorAxis * semiMajorAxis * semiMajorAxis / EarthMu);
            double span = isClosed ? 3.0 * period : 5.0 * System.Math.Sqrt(origin.Radius * origin.Radius * origin.Radius / EarthMu);

            double momentum0 = Vec2d.Cross(origin.Position, origin.Velocity);
            Assert.True(System.Math.Abs(momentum0) > 0.0, $"muestra {i} ({family}) con momento angular nulo");

            for (int k = 1; k <= Instants; k++)
            {
                OrbitalState state = orbit!.StateAt(origin.Time + span * (k / (double)Instants));
                double momentum = Vec2d.Cross(state.Position, state.Velocity);
                double error = System.Math.Abs(momentum - momentum0) / System.Math.Abs(momentum0);

                worst = System.Math.Max(worst, error);
                Assert.True(
                    error <= MomentumTolerance,
                    $"muestra {i} ({family}) instante {k}: h={momentum:E6} contra {momentum0:E6} " +
                    $"({error:E3} relativo, tolerancia {MomentumTolerance:E1})");
            }
        }

        Assert.True(worst <= MomentumTolerance, $"el peor error relativo medido fue {worst:E3}");
    }

    /// <summary>
    /// Conjunto de dos muestras del dominio declarado en el comentario de la
    /// clase, que cubre el residuo y el momento angular. La familia y si es
    /// cerrada se devuelven para el mensaje del rojo.
    /// </summary>
    private static OrbitalState Sample(Random rng, out string family, out bool isClosed)
    {
        double periapsisRadius = EarthR * (1.1 + 2.0 * rng.NextDouble());
        bool closed = rng.Next(2) == 0;
        double eccentricity = closed
            ? 0.02 + 0.86 * rng.NextDouble()
            : 1.05 + 1.95 * rng.NextDouble();

        isClosed = closed;
        family = $"e={eccentricity:0.######} rp={periapsisRadius:E3} m";

        return OrbitalPropertyTests.FromElements(EarthMu, periapsisRadius, eccentricity, rng);
    }

    /// <summary>
    /// Semieje mayor deducido del estado con la vis-viva: a = 1/(2/r - v^2/mu).
    /// Es algebra de libro: no lee ningun campo de la conica.
    /// </summary>
    private static double SemiMajorAxis(OrbitalState state)
    {
        double ratio = 2.0 / state.Radius - state.Velocity.SqrMagnitude / EarthMu;

        // Un estado de la conica generada nunca cae en la parabola: el dominio
        // mantiene |e - 1| >= 0,05.
        Assert.True(System.Math.Abs(ratio) > 0.0, $"la vis-viva se anulo en {state}");
        return 1.0 / ratio;
    }

    /// <summary>
    /// Anomalia media deducida del estado, con la ecuacion de Kepler y las
    /// relaciones de la conica escritas aca:
    /// <list type="bullet">
    /// <item>eliptica: cos E = (1 - r/a)/e y sin E = (r.v)/(e sqrt(mu a)), asi
    /// que M = E - e sin E;</item>
    /// <item>hiperbolica: cosh H = (r/|a| + 1)/e y sinh H = (r.v)/(e sqrt(mu |a|)),
    /// asi que M = e sinh H - H.</item>
    /// </list>
    /// La excentricidad sale de e^2 = 1 + 2 eps h^2 / mu^2 con
    /// eps = v^2/2 - mu/r, no del objeto propagado.
    ///
    /// <paramref name="motionSign"/> corrige el sentido de giro. Las relaciones de
    /// arriba suponen avance directo (h &gt; 0): en una orbita retrograda el
    /// producto r.v cambia de signo con el mismo punto geometrico, asi que la
    /// anomalia medida en el sentido del movimiento es la geometrica multiplicada
    /// por el signo de h. Sin esa correccion la propiedad compara dos anomalias
    /// medidas en sentidos opuestos y el residuo vale 2 n dt, que es justo el
    /// rojo que se observo al escribirla.
    /// </summary>
    private static double MeanAnomalyFromState(
        Vec2d position,
        Vec2d velocity,
        double motionSign,
        out double eccentricity)
    {
        double radius = position.Magnitude;
        double speedSqr = velocity.SqrMagnitude;
        double energy = speedSqr / 2.0 - EarthMu / radius;
        double momentum = Vec2d.Cross(position, velocity);
        double radial = motionSign * Vec2d.Dot(position, velocity);

        eccentricity = System.Math.Sqrt(System.Math.Max(
            1.0 + 2.0 * energy * momentum * momentum / (EarthMu * EarthMu),
            0.0));

        if (eccentricity < 1.0)
        {
            double semiMajorAxis = -EarthMu / (2.0 * energy);
            double cosine = (1.0 - radius / semiMajorAxis) / eccentricity;
            double sine = radial / (eccentricity * System.Math.Sqrt(EarthMu * semiMajorAxis));
            double eccentricAnomaly = System.Math.Atan2(sine, cosine);
            return eccentricAnomaly - eccentricity * System.Math.Sin(eccentricAnomaly);
        }

        double absoluteAxis = EarthMu / (2.0 * energy);
        double hyperbolicSine = radial / (eccentricity * System.Math.Sqrt(EarthMu * absoluteAxis));
        double anomaly = System.Math.Asinh(hyperbolicSine);

        // La geometria radial tiene que coincidir con la del seno hiperbolico: es
        // la otra mitad de las relaciones de la conica y, si no coincide, la
        // muestra no esta sobre una hiperbola y el residuo no dice nada.
        double expectedCosh = (radius / absoluteAxis + 1.0) / eccentricity;
        Assert.True(
            System.Math.Abs(System.Math.Cosh(anomaly) - expectedCosh) <= 1e-9 * expectedCosh,
            $"cosh H={System.Math.Cosh(anomaly):0.############} contra cosh H del radio {expectedCosh:0.############}");

        return eccentricity * System.Math.Sinh(anomaly) - anomaly;
    }

    /// <summary>Signo de un escalar, con 0 para el cero. El momento angular nunca vale cero en el dominio.</summary>
    private static double Sign(double value) => value < 0.0 ? -1.0 : 1.0;
}
