using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Pruebas de propiedades orbitales (regla 8 del ciclo): en lugar de un caso
/// cocinado por regla, se recorre un dominio declarado y acotado de estados y se
/// exige que la invariante valga en todas las muestras. La semilla es un literal,
/// asi que un rojo se reproduce con el numero de muestra que aparece en el
/// mensaje.
///
/// Dominio de <see cref="ConicOrbit.TryCreate"/> (mu = 9,8 * 314970^2 = 9,72462e11
/// m^3/s^2, el de la Tierra del juego):
/// <list type="bullet">
/// <item>radio de periapsis rp = 314970 * (1 + 4u) con u uniforme en [0, 1), o sea
/// entre 314970 m y 1.574.850 m.</item>
/// <item>excentricidad en tres familias: eliptica e en [0, 0,9); hiperbolica
/// e en [1,01, 3,01]; casi parabolica e = 1 +- 10^-w con w uniforme en [0, 16).
/// Esta ultima familia es la unica forma de caer con densidad no nula dentro de
/// la banda |e - 1| &lt; 1e-9 que rechaza <c>TryCreate</c>.</item>
/// <item>argumento del periapsis en (-pi, pi]; anomalia verdadera en
/// (-vmax, vmax) con vmax = pi en las cerradas y 0,9 * acos(-1/e) en las abiertas,
/// para no pisar la asintota; sentido directo o retrogrado.</item>
/// <item>una de cada diez muestras es una sonda no finita: un NaN o un infinito
/// en una componente de la posicion o de la velocidad. Es el unico insumo con el
/// que la guarda de finitud de <c>TryCreate</c> se puede probar.</item>
/// </list>
/// Los estados se construyen con las formulas de libro de la conica, escritas
/// aca mismo: si el generador reutilizara <see cref="KeplerSolver"/>, un error de
/// propagacion entraria tambien por la entrada y la propiedad lo heredaria en
/// lugar de detectarlo.
/// </summary>
public class OrbitalPropertyTests
{
    /// <summary>Parametro gravitacional de la Tierra del juego (g = 9,8, R = 314970 m).</summary>
    private const double EarthMu = 9.8 * 314_970.0 * 314_970.0;

    /// <summary>Radio del cuerpo central, en metros.</summary>
    private const double EarthR = 314_970.0;

    /// <summary>Semilla literal del generador: cambia el orden de las muestras, no la regla.</summary>
    private const int Seed = 20261129;

    /// <summary>Cantidad de muestras por prueba. El dominio esta acotado por construccion.</summary>
    private const int Samples = 200;

    /// <summary>
    /// Tolerancia de la energia especifica, en J/kg. Sale de la cuenta que esta en
    /// el comentario de la prueba que la usa: cota analitica del peor caso del
    /// dominio 2,3e-8 y error medido sobre las 200 muestras 1,4e-9.
    /// </summary>
    private const double EnergyTolerance = 1e-8;

    /// <summary>
    /// Sondas no finitas del dominio. Se ciclan de a una: la guarda de finitud de
    /// <c>TryCreate</c> existe para que ninguna llegue a la conica.
    /// </summary>
    private static readonly OrbitalState[] Probes =
    {
        new(0.0, new Vec2d(double.PositiveInfinity, 0.0), new Vec2d(0.0, 1000.0)),
        new(0.0, new Vec2d(0.0, double.NegativeInfinity), new Vec2d(1000.0, 0.0)),
        new(0.0, new Vec2d(EarthR, 0.0), new Vec2d(double.PositiveInfinity, 0.0)),
        new(0.0, new Vec2d(EarthR, 0.0), new Vec2d(0.0, double.NaN)),
        new(0.0, new Vec2d(double.NaN, EarthR), new Vec2d(0.0, 1000.0)),
    };

    /// <summary>
    /// Propiedad 1: sobre las 200 muestras del dominio, <c>TryCreate</c> devuelve
    /// null o una conica evaluable en su propio origen sin NaN. Apoapsis y
    /// periapsis se miran con <c>IsNaN</c> y no con <c>IsFinite</c> porque el
    /// apoapsis de una orbita abierta es +infinito por definicion; la posicion y la
    /// velocidad se miran con <c>IsFinite</c> porque un infinito ahi tambien es una
    /// conica rota.
    /// </summary>
    [Fact]
    public void EstadosAleatorios_TryCreateNoProduceOrbitaConNaN()
    {
        var rng = new Random(Seed);
        int created = 0;
        int rejected = 0;

        for (int i = 0; i < Samples; i++)
        {
            if (i % 10 == 9)
            {
                OrbitalState probe = Probes[i / 10 % Probes.Length];

                Assert.Null(ConicOrbit.TryCreate(probe, EarthMu));
                rejected++;
                continue;
            }

            OrbitalState state = RandomState(rng, out string family);
            ConicOrbit? orbit = ConicOrbit.TryCreate(state, EarthMu);

            if (orbit is null)
            {
                rejected++;
                continue;
            }

            created++;
            string where = $"muestra {i} ({family}) r={state.Radius:E3} m v={state.Speed:E3} m/s";

            Assert.False(double.IsNaN(orbit.Apoapsis), $"apoapsis NaN en la {where}");
            Assert.False(double.IsNaN(orbit.Periapsis), $"periapsis NaN en la {where}");
            Assert.True(MathUtil.IsFinite(orbit.PositionAt(0)), $"posicion {orbit.PositionAt(0)} no finita en la {where}");
            Assert.True(MathUtil.IsFinite(orbit.VelocityAt(0)), $"velocidad {orbit.VelocityAt(0)} no finita en la {where}");
        }

        // El dominio tiene que ejercitar los dos lados: si todo se rechaza o todo se
        // acepta, la propiedad no dice nada y lo que esta roto es el generador.
        Assert.True(created > Samples / 2, $"solo se crearon {created} de {Samples} orbitas: el dominio no llega al camino feliz");
        Assert.True(rejected > 0, "el dominio no ejercita ningun rechazo: la guarda no queda probada");
    }

    /// <summary>
    /// Propiedad 2: una orbita cerrada conserva la energia especifica entre
    /// <c>StateAt(0)</c> y <c>StateAt(t)</c> con t uniforme en [0, Period).
    ///
    /// Cuenta de la tolerancia. eps = v^2/2 - mu/r y vale mu/(2a) en magnitud. El
    /// error de la diferencia tiene dos sumandos y los dos escalan con mu/a:
    /// <list type="number">
    /// <item>la resta de dos terminos de orden mu/p = mu/(a(1-e^2)) deja un error
    /// absoluto de ~2,2e-16 * mu/(a(1-e^2));</item>
    /// <item>la propagacion arrastra un error relativo en r y en v de ~2,2e-16
    /// amplificado por la condicion de 1 + e*cos(v), que vale 1/(1-e) en el
    /// periapsis; como d(eps) = v*dv + (mu/r^2)*dr = (v^2 + mu/r)*error_rel y
    /// (v^2 + mu/r) = mu*(2/r - 1/a) &lt;= (mu/a)*(2 + e)/(1 - e), el termino queda
    /// en ~2,2e-16 * (mu/a) * (2 + e)/(1 - e).</item>
    /// </list>
    /// Con e &lt;= 0,9 el factor (2 + e)/(1 - e) vale 29 y 1/(1 - e^2) vale 5,3, y el
    /// mu/a mas grande del dominio es mu/EarthR = 3,09e6, asi que el peor caso de
    /// la suma es 2,2e-16 * 3,09e6 * 34 = 2,3e-8. La tolerancia de 1e-8 queda entre
    /// la cota y el error medido (1,4e-9 sobre las 200 muestras): si el error
    /// medido fuera mayor, la conica estaria perdiendo mas que redondeo. Como
    /// referencia, <c>OrbitalTests.Propagacion_ConservaEnergiaYMomentoAngular</c>
    /// exige 5e-4 (precision 3 de xunit) sobre una sola orbita de e = 0,4.
    /// </summary>
    [Fact]
    public void OrbitaCerrada_PreservaLaEnergiaEspecificaEntreElOrigenYOtroInstante()
    {
        var rng = new Random(Seed + 1);
        double worst = 0.0;

        for (int i = 0; i < Samples; i++)
        {
            OrbitalState state = RandomClosedState(rng, out string family);
            ConicOrbit? orbit = ConicOrbit.TryCreate(state, EarthMu);

            Assert.NotNull(orbit);
            Assert.True(orbit!.IsClosed, $"la muestra {i} ({family}) salio abierta con e={orbit.Eccentricity}");

            double time = rng.NextDouble() * orbit.Period;
            double energy0 = orbit.StateAt(0).SpecificEnergy(EarthMu);
            double energy = orbit.StateAt(time).SpecificEnergy(EarthMu);
            double error = System.Math.Abs(energy - energy0);

            worst = System.Math.Max(worst, error);
            Assert.True(
                error <= EnergyTolerance,
                $"muestra {i} ({family}) e={orbit.Eccentricity:0.######} a={orbit.SemiMajorAxis:E3} m " +
                $"t={time:E3} s pierde {error:E3} J/kg de energia (tolerancia {EnergyTolerance:E1})");
        }

        // Se fija aparte el peor error de la corrida para que un cambio de
        // tolerancia no pueda pasar inadvertido por el mensaje de una sola muestra.
        Assert.True(worst <= EnergyTolerance, $"el peor error medido fue {worst:E3} J/kg");
    }

    /// <summary>
    /// Estado del dominio con las tres familias de excentricidad. La familia
    /// elegida se devuelve para el mensaje del rojo.
    /// </summary>
    private static OrbitalState RandomState(Random rng, out string family)
    {
        double periapsisRadius = EarthR * (1.0 + 4.0 * rng.NextDouble());
        int kind = rng.Next(3);

        double eccentricity;
        if (kind == 0)
        {
            family = "eliptica";
            eccentricity = 0.9 * rng.NextDouble();
        }
        else if (kind == 1)
        {
            family = "hiperbolica";
            eccentricity = 1.01 + 2.0 * rng.NextDouble();
        }
        else
        {
            family = "casi parabolica";
            double delta = System.Math.Pow(10.0, -16.0 * rng.NextDouble());
            eccentricity = rng.Next(2) == 0 ? 1.0 + delta : 1.0 - delta;
        }

        return FromElements(EarthMu, periapsisRadius, eccentricity, rng);
    }

    /// <summary>Estado del dominio restringido a orbitas cerradas.</summary>
    private static OrbitalState RandomClosedState(Random rng, out string family)
    {
        double eccentricity = 0.9 * rng.NextDouble();
        double periapsisRadius = EarthR * (1.0 + 4.0 * rng.NextDouble());
        family = $"eliptica e_obj={eccentricity:0.######} rp={periapsisRadius:E3} m";
        return FromElements(EarthMu, periapsisRadius, eccentricity, rng);
    }

    /// <summary>
    /// Estado inicial de una conica a partir del parametro gravitacional, el
    /// radio de periapsis, la excentricidad y dos angulos aleatorios. Formulas de
    /// libro, sin pasar por <see cref="KeplerSolver"/>: r = p/(1 + e*cos v) y, en
    /// el sistema del periapsis (x hacia el periapsis, y a 90 grados en el sentido
    /// de giro), vel = sqrt(mu/p) * (-sin v * x + (e + cos v) * y).
    ///
    /// Lo comparte <see cref="FlightPropertyTests"/>: la formula de la conica se
    /// escribe una sola vez para que el dominio del vuelo y el del propagador no
    /// puedan divergir.
    /// </summary>
    internal static OrbitalState FromElements(double mu, double periapsisRadius, double eccentricity, Random rng)
    {
        double argument = (2.0 * rng.NextDouble() - 1.0) * System.Math.PI;
        double maxAnomaly = eccentricity < 1.0
            ? System.Math.PI
            : 0.9 * System.Math.Acos(-1.0 / eccentricity);
        double anomaly = (2.0 * rng.NextDouble() - 1.0) * maxAnomaly;

        double semiLatusRectum = periapsisRadius * (1.0 + eccentricity);
        double cosine = System.Math.Cos(anomaly);
        double radius = semiLatusRectum / (1.0 + eccentricity * cosine);

        Vec2d periapsisAxis = Vec2d.FromAngle(argument);
        Vec2d transverseAxis = Vec2d.FromAngle(argument + System.Math.PI / 2.0);
        Vec2d position = radius * (cosine * periapsisAxis + System.Math.Sin(anomaly) * transverseAxis);

        double scale = System.Math.Sqrt(mu / semiLatusRectum);
        Vec2d velocity = scale * (-System.Math.Sin(anomaly) * periapsisAxis
                                  + (eccentricity + cosine) * transverseAxis);

        if (rng.Next(2) == 0)
        {
            velocity = -velocity;
        }

        return new OrbitalState(0.0, position, velocity);
    }
}
