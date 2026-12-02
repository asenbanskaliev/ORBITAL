using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// C-14 (tarea T-C19, tarjeta <c>C19-CAMPANAS.md:974-1017</c>): la energia que
/// conserva la propagacion analitica y la que conserva el integrador, partiendo
/// del mismo estado y a igual <c>T</c>, coinciden con el mismo numero externo.
///
/// <b>Riesgo al que sirve.</b> No es una fila de <c>pre19-matriz.csv</c>: hoy
/// <c>RailDriftTests.cs:49</c> mide deriva en rieles sobre 1e6 s, pero no compara
/// las dos rutas desde el mismo estado ni la energia de los elementos. La tarjeta
/// lo declara en su ultima linea (<c>C19-CAMPANAS.md:1017</c>): no depende de
/// ninguna decision del propietario.
///
/// <b>Oraculo independiente.</b> La energia de los elementos, que no depende de
/// ningun estado:
///
/// <code>
/// eps_elementos = -mu / (2 a)   con a = rp / (1 - e)
/// </code>
///
/// escrita en la prueba con los literales de la Luna y con
/// <c>mu = g * R^2</c>, sin leer <c>CelestialBody.Mass</c> para el valor
/// esperado.
///
/// <b>Tolerancia derivada.</b> Cada ruta usa la suya, y el contraste entre las
/// dos es la evidencia de que la de rieles no esta integrando:
/// <list type="bullet">
/// <item>fisica: <c>5 * T * dt * mu^2 / rp^4</c> con <c>dt = 0.05</c>, o sea
/// 1 066 J/kg (3,5 % de <c>|eps|</c>), la cota de <c>C19-CAMPANAS.md</c> 0.2;</item>
/// <item>rieles: <c>1e-12</c> relativa (algebra de senos y cosenos,
/// <c>C19-CAMPANAS.md</c> 0.3), o sea 3,07e-8 J/kg.</item>
/// </list>
///
/// <b>Fixture.</b> <c>OrbitalPropertyTests.FromElements</c> alrededor de la Luna,
/// <c>rp = 1.2 R = 103 800 m</c>, <c>e = 0.4</c> (<c>a = 173 000 m</c>,
/// <c>T = 4386.20 s</c>). Dos simuladores gemelos con el mismo estado inicial.
/// </summary>
public class CampaignC14Tests
{
    /// <summary>Radio de la Luna, literal de <c>DefaultSolarSystem.cs:237</c>.</summary>
    private const double MoonRadius = 86_500.0;

    /// <summary>Gravedad de superficie de la Luna, literal de <c>DefaultSolarSystem.cs:237</c>.</summary>
    private const double MoonGravity = 1.42;

    /// <summary>Periapsis del dominio, <c>1.2 R</c> (<c>C19-CAMPANAS.md</c> 0.5-1).</summary>
    private const double PeriapsisRadius = 1.2 * MoonRadius;

    /// <summary>Excentricidad del fixture de la tarjeta.</summary>
    private const double Eccentricity = 0.4;

    /// <summary>Semilla fija del estado inicial.</summary>
    private const int Seed = 0x0C14_0001;

    /// <summary>Paso de fisica: el tope del simulador (<c>FlightSimulator.cs:82</c>).</summary>
    private const double PhysicsStep = 0.05;

    /// <summary>Trozo con el que se pide la ruta de fisica, para que el tope elija el dt.</summary>
    private const double PhysicsChunk = 0.5;

    /// <summary>Velocidad del ultimo escalon de rieles: <c>RailsSpeed(10) = 5 * 100^3</c>.</summary>
    private const double RailsSpeed = 5e6;

    /// <summary>Indice del ultimo escalon con <c>MaxPhysicsIndex = 3</c>: <c>3 + 10</c>.</summary>
    private const int MaxIndex = 13;

    /// <summary>Factor de la cota de energia del integrador (<c>C19-CAMPANAS.md</c> 0.2).</summary>
    private const double PhysicsBoundFactor = 5.0;

    /// <summary>Tolerancia relativa de la ruta de rieles (<c>C19-CAMPANAS.md</c> 0.3).</summary>
    private const double RailsTolerance = 1e-12;

    /// <summary>Periodos que pide la segunda mitad de la tarjeta.</summary>
    private const int RailsPeriods = 10;

    /// <summary>
    /// La regla: la ruta de fisica y la de rieles, desde el mismo estado, dan la
    /// energia de los elementos dentro de su propia cota; y diez periodos en
    /// rieles se resuelven en una sola llamada sin integrar.
    /// </summary>
    [Fact]
    public void RielesYFisica_DesdeElMismoEstado_DanLaEnergiaDeLosElementos()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");

        double mu = MoonGravity * MoonRadius * MoonRadius;

        AfirmarFixture(moon, mu);

        double semiMajorAxis = PeriapsisRadius / (1.0 - Eccentricity);
        double period = System.Math.Tau * System.Math.Sqrt(
            semiMajorAxis * semiMajorAxis * semiMajorAxis / mu);
        double expected = -mu / (2.0 * semiMajorAxis);

        OrbitalState state = OrbitalPropertyTests.FromElements(
            mu,
            PeriapsisRadius,
            Eccentricity,
            new Random(Seed));

        // --- Ruta de fisica: AdvancePhysics en tramos de 0,5 s, para que el tope
        // de paso decida el dt real (FlightSimulator.cs:533). ---
        var physics = new FlightSimulator(system, TestVessels.SingleStage(), moon, state);
        double remaining = period;

        while (remaining > 1e-9)
        {
            double chunk = System.Math.Min(PhysicsChunk, remaining);
            physics.AdvancePhysics(chunk);
            remaining -= chunk;
        }

        Assert.Same(moon, physics.CurrentBody);
        Assert.Equal(FlightMode.Physics, physics.Mode);

        double physicsEnergy = Energy(physics.RigidBody.Position, physics.RigidBody.Velocity, mu);
        double physicsBound = PhysicsBoundFactor * period * PhysicsStep * mu * mu
                              / (PeriapsisRadius * PeriapsisRadius * PeriapsisRadius * PeriapsisRadius);

        Assert.True(
            System.Math.Abs(physicsEnergy - expected) <= physicsBound,
            $"fisica C-14: la energia medida {physicsEnergy:0.######E+0} J/kg se aparta de la de los elementos " +
            $"{expected:0.######E+0} J/kg mas de la cota {physicsBound:0.###E+0} J/kg (T {period:0.###} s, " +
            $"dt {PhysicsStep} s, rp {PeriapsisRadius:0.###} m)");

        // --- Ruta de rieles: un salto a warp maximo. El estado tiene que quedar
        // en rieles y la energia no puede apartarse mas que el redondeo. ---
        var rails = new FlightSimulator(system, TestVessels.SingleStage(), moon, state);
        rails.Warp.SetIndex(rails.Warp.MaxIndex);

        Assert.Equal(MaxIndex, rails.Warp.MaxIndex);
        Assert.Equal(RailsSpeed, rails.Warp.Speed);

        rails.Advance(period / rails.Warp.Speed);

        Assert.Equal(FlightMode.OnRails, rails.Mode);
        Assert.NotNull(rails.RailsOrbit);
        Assert.True(
            Relativo(rails.Time, period) <= RailsTolerance,
            $"rieles C-14: el salto tiene que llegar a {period:0.###} s y llego a {rails.Time:0.###} s");

        double railsEnergy = Energy(rails.RigidBody.Position, rails.RigidBody.Velocity, mu);
        double railsBound = RailsTolerance * System.Math.Abs(expected);

        Assert.True(
            System.Math.Abs(railsEnergy - expected) <= railsBound,
            $"rieles C-14: la energia medida {railsEnergy:0.######E+0} J/kg se aparta de la de los elementos " +
            $"{expected:0.######E+0} J/kg mas de la cota {railsBound:0.######E+0} J/kg (T {period:0.###} s, " +
            $"velocidad {rails.Warp.Speed:0.###E+0}, modo {rails.Mode})");

        // --- Diez periodos de una sola llamada: si la ruta integrara, serian
        // 10 * T / 0.05 = 877 240 pasos y el tiempo simulado no seria exacto. ---
        var manyPeriods = new FlightSimulator(system, TestVessels.SingleStage(), moon, state);
        manyPeriods.Warp.SetIndex(manyPeriods.Warp.MaxIndex);
        manyPeriods.Advance(RailsPeriods * period / manyPeriods.Warp.Speed);

        Assert.Equal(FlightMode.OnRails, manyPeriods.Mode);
        Assert.NotNull(manyPeriods.RailsOrbit);
        Assert.True(
            Relativo(manyPeriods.Time, RailsPeriods * period) <= RailsTolerance,
            $"rieles C-14: {RailsPeriods} periodos tienen que durar {RailsPeriods * period:0.###} s y duraron " +
            $"{manyPeriods.Time:0.###} s");

        double longEnergy = Energy(manyPeriods.RigidBody.Position, manyPeriods.RigidBody.Velocity, mu);

        Assert.True(
            System.Math.Abs(longEnergy - expected) <= railsBound,
            $"rieles C-14: tras {RailsPeriods} periodos la energia {longEnergy:0.######E+0} J/kg se aparta de la de " +
            $"los elementos {expected:0.######E+0} J/kg mas de la cota {railsBound:0.######E+0} J/kg");

        // El contraste de las dos cotas es lo que hace fuerte la campana: la de
        // fisica admite 3,5 % y la de rieles 1e-12. Si los rieles cayeran a
        // fisica, la energia seguiria siendo plausible y la que lo delata es Mode.
        Assert.True(
            physicsBound > 1e9 * railsBound,
            $"C-14: la cota de fisica ({physicsBound:0.###E+0} J/kg) tiene que ser ordenes mas gruesa que la de " +
            $"rieles ({railsBound:0.###E+0} J/kg): el contraste es lo que distingue las dos rutas");
    }

    /// <summary>
    /// Contrasta el fixture con los literales congelados: si el catalogo cambia,
    /// el rojo tiene que decir "fixture" y no "fisica".
    /// </summary>
    private static void AfirmarFixture(CelestialBody moon, double mu)
    {
        Assert.Equal(MoonRadius, moon.Radius);
        Assert.Equal(MoonGravity, moon.SurfaceGravity);
        Assert.False(moon.HasAtmosphere, "la Luna del catalogo no declara atmosfera: la ruta de fisica seria caida con aire");

        Assert.True(
            Relativo(mu, moon.Mass) <= 1e-15,
            $"fixture C-14: la Luna tiene mu = g*R^2 = {mu:0.#######E+0} m^3/s^2 por los literales y el catalogo da " +
            $"{moon.Mass:0.#######E+0} m^3/s^2");
    }

    /// <summary>La formula de la energia, escrita en la prueba.</summary>
    private static double Energy(Vec2d position, Vec2d velocity, double mu)
        => velocity.SqrMagnitude / 2.0 - mu / position.Magnitude;

    /// <summary>Error relativo entre dos magnitudes del mismo orden.</summary>
    private static double Relativo(double medido, double esperado)
        => System.Math.Abs(medido - esperado) / System.Math.Abs(esperado);
}
