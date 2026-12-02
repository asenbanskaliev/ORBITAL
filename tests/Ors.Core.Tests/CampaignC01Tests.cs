using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// C-01 (tarea T-C19, tarjeta <c>C19-CAMPANAS.md:272-311</c>): la energia
/// especifica se conserva en vuelo libre sobre los <b>40 cuerpos</b> del
/// catalogo por defecto, dentro de la cota del integrador.
///
/// <b>Riesgo al que sirve.</b> No es una fila de <c>pre19-matriz.csv</c>: cierra
/// el hueco de <c>PRE19-F.md</c> 4 que hoy solo esta medido sobre la Luna
/// (<c>FlightPropertyTests.cs:189</c>). La tarjeta lo declara en su ultima linea
/// (<c>C19-CAMPANAS.md:311</c>): no depende de ninguna decision del propietario.
///
/// <b>Oraculo independiente.</b> La formula de la energia, escrita en la prueba
/// con los literales del catalogo y <c>mu = g * R^2</c>:
///
/// <code>
/// eps = v^2 / 2 - mu / r
/// </code>
///
/// No se llama a <c>OrbitalState.SpecificEnergy</c> ni se lee
/// <c>CelestialBody.Mass</c> para el valor esperado. La tabla de dominio de
/// abajo congela, por cuerpo, el radio, la gravedad, la altura de atmosfera y la
/// excentricidad maxima que admite la esfera de influencia
/// (<c>C19-CAMPANAS.md</c> 3.1): las <c>e_max</c> son literales, no se calculan
/// con <c>SphereOfInfluence</c>, para que un cambio del multiplicador de SOI se
/// lea como rojo y no pase inadvertido.
///
/// <b>Tolerancia derivada.</b> <c>5 * T * dt * mu^2 / rp^4</c> con
/// <c>T = 10 s</c> (200 pasos de <c>dt = 0.05</c>), evaluada por cuerpo con su
/// <c>rp_min</c> y su <c>mu</c> (<c>C19-CAMPANAS.md</c> 0.2). Es absoluta a
/// proposito: la cota varia 300x entre la Luna y el Sol y una relativa esconderia
/// que el Sol admite 7.4e4 J/kg. La guarda <c>|eps| >= 20 * cota</c> impide que
/// la asercion sea vacua.
///
/// <b>Fixture.</b> <c>DefaultSolarSystem.Create</c> sin preset (escala 1.0),
/// <c>TestVessels.SingleStage</c> y mando en cero. Los nueve cuerpos con aire
/// entran igual: el dominio arranca por encima de su atmosfera, donde la densidad
/// es cero, y la prueba lo afirma antes de medir.
/// </summary>
public class CampaignC01Tests
{
    /// <summary>Pasos de la medicion, igual que <c>FlightPropertyTests</c>.</summary>
    private const int Steps = 200;

    /// <summary>Paso de integracion, en segundos (<c>FlightSimulator.MaxPhysicsStep</c>).</summary>
    private const double StepSeconds = 0.05;

    /// <summary>Duracion del tramo: <c>T = Steps * dt = 10 s</c>.</summary>
    private const double FlightSeconds = Steps * StepSeconds;

    /// <summary>Factor de la cota de energia de <c>C19-CAMPANAS.md</c> 0.2.</summary>
    private const double BoundFactor = 5.0;

    /// <summary>Guarda de la campana: la propiedad solo vale si la energia no es chica.</summary>
    private const double NonVacuityFactor = 20.0;

    /// <summary>Semilla fija: la muestra es la misma en cada corrida y en cada maquina.</summary>
    private const int Seed = 0x0C19_0001;

    /// <summary>
    /// El dominio de un cuerpo: radio y gravedad de los literales del catalogo,
    /// altura de atmosfera (0 si no tiene) y la excentricidad maxima que deja el
    /// apoapsis dentro de 0.9 esferas de influencia.
    /// </summary>
    private readonly record struct Dominio(
        string Code,
        double Radius,
        double Gravity,
        double AtmosphereHeight,
        double MaxEccentricity);

    /// <summary>
    /// Los 40 cuerpos del catalogo con la tabla de <c>e_max</c> de
    /// <c>C19-CAMPANAS.md</c> 3.1. Los literales son los de
    /// <c>DefaultSolarSystem.cs:149-359</c>; los 39 que orbitan salen de
    /// <c>= a * (mu / M)^0.4 * multiplicador</c> y del piso
    /// <c>rp_min = max(1.2 R, R + 1.05 H, R + 1.05 max(20, 0.006 R))</c>. El Sol
    /// es la raiz y admite el dominio completo.
    /// </summary>
    private static readonly Dominio[] Dominios =
    {
        new("Sun", 34_817_000.0, 247.0, 300_000.0, 0.9),
        new("Earth", 314_970.0, 9.8, 30_000.0, 0.9),
        new("Venus", 300_000.0, 8.87, 40_000.0, 0.9),
        new("Mercury", 120_000.0, 3.27, 0.0, 0.9),
        new("Mars", 169_500.0, 3.61, 20_000.0, 0.9),
        new("Jupiter", 3_500_000.0, 24.8, 100_000.0, 0.9),
        new("Saturn", 2_911_600.0, 10.44, 100_000.0, 0.9),
        new("Uranus", 1_268_100.0, 8.69, 100_000.0, 0.9),
        new("Neptune", 1_238_200.0, 11.15, 100_000.0, 0.9),
        new("Pluto", 59_400.0, 0.62, 0.0, 0.9),
        new("Ceres", 23_475.0, 0.284, 0.0, 0.9),
        new("Moon", 86_500.0, 1.42, 0.0, 0.9),
        new("Near_Earth_Asteroid", 100.0, 0.034, 0.0, 0.9),
        new("Phobos", 1_000.0, 0.087, 0.0, 0.4460688289258249),
        new("Deimos", 600.0, 0.054, 0.0, 0.7132842557708192),
        new("Io", 91_000.0, 1.796, 0.0, 0.6799224365408443),
        new("Europa", 78_000.0, 1.314, 0.0, 0.7014805893208352),
        new("Ganymede", 132_000.0, 1.428, 0.0, 0.7516177382228137),
        new("Callisto", 120_000.0, 1.235, 0.0, 0.8451052817408944),
        new("Thebe", 2_465.0, 0.019, 0.0, 0.5731152976642813),
        new("Mimas", 9_910.0, 0.064, 0.0, 0.3991995540064976),
        new("Enceladus", 12_600.0, 0.113, 0.0, 0.5628278685415371),
        new("Tethys", 26_550.0, 0.146, 0.0, 0.6170960214512549),
        new("Dione", 28_070.0, 0.212, 0.0, 0.6109299369304633),
        new("Rhea", 38_175.0, 0.26, 0.0, 0.7101396647399361),
        new("Titan", 128_700.0, 1.35, 40_000.0, 0.8987637216469557),
        new("Iapetus", 36_750.0, 0.223, 0.0, 0.8994302948913288),
        new("Pan", 705.0, 0.031, 0.0, 0.6155845229195237),
        new("Miranda", 11_790.0, 0.076, 0.0, 0.5571193418980248),
        new("Ariel", 28_945.0, 0.246, 0.0, 0.644292328026188),
        new("Umbriel", 29_235.0, 0.195, 0.0, 0.6291735608978719),
        new("Titania", 39_400.0, 0.371, 0.0, 0.7953464364238669),
        new("Oberon", 38_070.0, 0.358, 0.0, 0.7719786272255952),
        new("Puck", 4_050.0, 0.054, 0.0, 0.5418510157903221),
        new("Triton", 67_670.0, 0.779, 0.0, 0.8276485821936577),
        new("Proteus", 10_450.0, 0.054, 0.0, 0.5568958649847439),
        new("Naiad", 1_650.0, 0.054, 0.0, 0.5695125175817328),
        new("Charon", 30_300.0, 0.288, 0.0, 0.7634952512095556),
        new("Nix", 2_490.0, 0.002, 0.0, 0.6475780203652588),
        new("Hydra", 1_900.0, 0.005, 0.0, 0.8088912884674596),
    };

    /// <summary>
    /// La regla: en caida libre sin fuerzas no gravitatorias la energia
    /// especifica se conserva dentro de la cota del integrador, en los cuarenta
    /// cuerpos del sistema.
    /// </summary>
    [Fact]
    public void EnergiaEspecifica_SeConservaEnVueloLibreSobreLosCuarentaCuerpos()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        var rng = new Random(Seed);
        int samples = 0;

        foreach (Dominio dominio in Dominios)
        {
            CelestialBody body = system.Require(dominio.Code);
            double mu = dominio.Gravity * dominio.Radius * dominio.Radius;

            AfirmarFixture(dominio, body, mu);

            double periapsis = MinPeriapsis(dominio);
            Assert.True(
                periapsis > dominio.Radius,
                $"dominio C-01: el periapsis de '{dominio.Code}' ({periapsis:0.###} m) tiene que quedar sobre el " +
                $"radio ({dominio.Radius:0.###} m)");

            double apoapsis = periapsis * (1.0 + dominio.MaxEccentricity) / (1.0 - dominio.MaxEccentricity);

            Assert.True(
                apoapsis <= 0.9 * body.SphereOfInfluence * (1.0 + 1e-12),
                $"dominio C-01: la tabla de e_max de '{dominio.Code}' lleva el apoapsis a {apoapsis:0.###E+0} m " +
                $"y 0.9 esferas de influencia son {0.9 * body.SphereOfInfluence:0.###E+0} m: la nave cambiaria de " +
                $"cuerpo a mitad de la medicion (e_max = {dominio.MaxEccentricity:0.#############})");

            OrbitalState state = OrbitalPropertyTests.FromElements(
                mu,
                periapsis,
                dominio.MaxEccentricity,
                rng);

            var simulator = new FlightSimulator(system, TestVessels.SingleStage(), body, state);

            Assert.Equal(0.0, simulator.Throttle);
            Assert.Equal(0.0, simulator.AirDensity);

            double bound = EnergyBound(mu, periapsis);
            double energy0 = Energy(state.Position, state.Velocity, mu);

            Assert.True(
                System.Math.Abs(energy0) >= NonVacuityFactor * bound,
                $"dominio C-01: la muestra de '{dominio.Code}' tiene |eps| = {System.Math.Abs(energy0):0.###E+0} J/kg " +
                $"y la guarda pide {NonVacuityFactor:0} veces la cota {bound:0.###E+0} J/kg: la asercion seria vacua");

            for (int step = 0; step < Steps; step++)
            {
                simulator.AdvancePhysics(StepSeconds);
            }

            // La propiedad solo dice algo si el tramo se midio en caida libre: un
            // cambio de cuerpo o de modo cambiaria la fuerza a mitad de camino.
            Assert.Same(body, simulator.CurrentBody);
            Assert.Equal(FlightMode.Physics, simulator.Mode);

            double energy = Energy(simulator.RigidBody.Position, simulator.RigidBody.Velocity, mu);
            double error = System.Math.Abs(energy - energy0);

            Assert.True(
                error <= bound,
                $"cuerpo {dominio.Code}, e = {dominio.MaxEccentricity:0.#################}, rp = {periapsis:0.###E+0} m: " +
                $"la energia se movio {error:0.###E+0} J/kg en {Steps} pasos de {StepSeconds} s contra una cota de " +
                $"{bound:0.###E+0} J/kg (eps inicial {energy0:0.###E+0} J/kg, mu = {mu:0.####E+0} m^3/s^2)");

            samples++;
        }

        Assert.Equal(Dominios.Length, samples);
        Assert.Equal(40, samples);
    }

    /// <summary>
    /// Contrasta el fixture con los literales congelados: si el catalogo cambia,
    /// el rojo tiene que decir "fixture" y no "fisica".
    /// </summary>
    private static void AfirmarFixture(Dominio dominio, CelestialBody body, double mu)
    {
        Assert.Equal(dominio.Radius, body.Radius);
        Assert.Equal(dominio.Gravity, body.SurfaceGravity);

        Assert.True(
            Relativo(mu, body.Mass) <= 1e-15,
            $"fixture C-01: '{dominio.Code}' tiene mu = g*R^2 = {mu:0.#######E+0} m^3/s^2 por los literales y el " +
            $"catalogo da {body.Mass:0.#######E+0} m^3/s^2 (g {dominio.Gravity}, R {dominio.Radius:0.###})");

        if (dominio.AtmosphereHeight > 0.0)
        {
            Assert.True(
                Relativo(dominio.AtmosphereHeight, body.AtmosphereHeight) <= 1e-15,
                $"fixture C-01: la atmosfera de '{dominio.Code}' tiene que ser {dominio.AtmosphereHeight:0.###} m y dio " +
                $"{body.AtmosphereHeight:0.###} m");
        }
        else
        {
            Assert.False(
                body.HasAtmosphere,
                $"fixture C-01: '{dominio.Code}' no declara atmosfera en la tabla y el catalogo le puso una de " +
                $"{body.AtmosphereHeight:0.###} m");
        }
    }

    /// <summary>
    /// Piso del dominio de <c>C19-CAMPANAS.md</c> 0.5-1:
    /// <c>max(1.2 R, R + 1.05 H, R + 1.05 max(20, 0.006 R))</c>.
    /// </summary>
    private static double MinPeriapsis(Dominio dominio)
    {
        double terrain = System.Math.Max(20.0, 0.006 * dominio.Radius);
        return System.Math.Max(
            1.2 * dominio.Radius,
            System.Math.Max(dominio.Radius + 1.05 * dominio.AtmosphereHeight, dominio.Radius + 1.05 * terrain));
    }

    /// <summary>
    /// Cota de energia de <c>C19-CAMPANAS.md</c> 0.2:
    /// <c>5 * T * dt * mu^2 / rp^4</c>.
    /// </summary>
    private static double EnergyBound(double mu, double periapsis)
        => BoundFactor * FlightSeconds * StepSeconds * mu * mu
           / (periapsis * periapsis * periapsis * periapsis);

    /// <summary>La formula de la energia, escrita en la prueba.</summary>
    private static double Energy(Vec2d position, Vec2d velocity, double mu)
        => velocity.SqrMagnitude / 2.0 - mu / position.Magnitude;

    /// <summary>Error relativo entre dos magnitudes del mismo orden.</summary>
    private static double Relativo(double medido, double esperado)
        => System.Math.Abs(medido - esperado) / System.Math.Abs(esperado);
}
