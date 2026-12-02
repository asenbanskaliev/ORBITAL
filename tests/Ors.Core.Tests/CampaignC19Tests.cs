using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// C19-C (tarea T-C19, «comparar aceleración temporal y subsistemas aplicables»).
/// La campaña <c>C-14</c> ya mide energía, tiempo e invariante a warp máximo y a
/// diez períodos; esta campaña cubre las tres mitades que la auditoría dejó
/// abiertas (<c>analisis/AUDITORIA-29-TAREAS.md</c>, «Respuesta verificada a la
/// pregunta de <c>C19-C</c>»):
///
/// <list type="number">
/// <item><b>Escalones.</b> <c>C-14</c> usa sólo <c>MaxIndex</c>. Acá se recorren
/// <b>los catorce</b> escalones que declara <see cref="TimeWarpController"/>: los
/// cuatro de física (1×, 2×, 3×, 5×) y los diez de rieles (5×, 25×, 100×, 500×,
/// 2 500×, 10 000×, 50 000×, 250 000×, 1 000 000×, 5 000 000×).</item>
/// <item><b>Continuidad de modo.</b> El paso física→rieles y rieles→física no
/// puede saltar el estado: misma posición, misma velocidad, mismo tiempo.</item>
/// <item><b>Subsistemas.</b> Los que dependen del paso: consumo de combustible,
/// disipación de calor y rampa del anillo de gravedad. Los tres avanzan con el
/// <b>tiempo simulado</b> —igual en cada escalón de física— y los tres quedan
/// congelados en rieles, que es lo que declara <c>FlightSimulator.AdvanceOnRails</c>
/// (<c>FlightSimulator.cs:1441-1453</c>: «en rieles no se consultan las ruedas…
/// un salto de tiempo no alabea»).</item>
/// </list>
///
/// <b>Oraculo independiente.</b> La ley con sus constantes, escrita en la prueba:
///
/// <code>
/// eps = v²/2 − mu/r                    energía (cota de §0.2 para el integrador)
/// a   = 1 / (2/r − v²/mu)              vis-viva invertida
/// r   = a·(1 − e·cos E)                conica en función de la anomalía excéntrica
/// M   = M0 + n·(t − t0),  n = √(mu/a³) ecuación de Kepler, resuelta acá por Newton
/// omega(t) = omega_objetivo · t / 2 s  rampa del anillo (SpinUpSeconds = 2)
/// T(t+dt)  = T − (10 + 0,01·T)·dt      disipación en el vacío (10 + 1 % por segundo)
/// mdot     = F / ISP                   consumo másico (120 tf / 240 s = 0,5 t/s)
/// </code>
///
/// No se llama a <c>ConicOrbit.StateAt</c>, <c>KeplerSolver</c>,
/// <c>ArtificialGravity.SpinRate</c>, <c>ThermalModel.CoolInVacuum</c> ni a
/// <c>Vessel.MassFlow</c> para el valor esperado, igual que <c>C-14</c> no lee
/// <c>CelestialBody.Mass</c> ni <c>OrbitalState.SpecificEnergy</c>.
///
/// <b>Por qué la ruta de física no se compara punto a punto contra la conica.</b>
/// El error de fase del integrador no lo acota la cota de energía de §0.2: un
/// apartamiento relativo de energía <c>δ</c> mueve el período en <c>1,5·δ</c> y,
/// tras una vuelta, la posición en <c>≈ 2π·1,5·δ</c> radianes —miles de metros a
/// <c>δ = 3,5 %</c>—, así que una tolerancia de posición contra la conica para la
/// ruta de física sería una tolerancia inventada. Lo que sí es exacto para el
/// integrador es (a) la energía contra los elementos, con la cota de §0.2, (b) el
/// anillo radial <c>[rp, ra]</c> de la órbita que esa energía define y (c) que
/// <b>los cuatro escalones produzcan la misma secuencia de pasos</b>: el subpaso
/// se corta por tiempo simulado (<c>FlightSimulator.cs:530-534</c>), no por
/// tiempo real, y por eso el estado a igual <c>t</c> tiene que coincidir escalón a
/// escalón. Ese tercer punto es el contenido de «comparar aceleración temporal» y
/// es el que muerde si alguien hace depender el paso de la velocidad.
/// </summary>
public class CampaignC19Tests
{
    /// <summary>Radio de la Luna, literal de <c>DefaultSolarSystem.cs:237</c>.</summary>
    private const double MoonRadius = 86_500.0;

    /// <summary>Gravedad de superficie de la Luna, literal de <c>DefaultSolarSystem.cs:237</c>.</summary>
    private const double MoonGravity = 1.42;

    /// <summary>Periapsis del dominio, <c>1.2 R</c> (<c>C19-CAMPANAS.md</c> §0.5-1).</summary>
    private const double PeriapsisRadius = 1.2 * MoonRadius;

    /// <summary>Excentricidad del fixture de <c>C-14</c>.</summary>
    private const double Eccentricity = 0.4;

    /// <summary>Semilla del estado inicial, distinta de la de <c>C-14</c> para no clonar su fixture.</summary>
    private const int Seed = 0x0C19_0001;

    /// <summary>Paso de física: el tope del simulador (<c>FlightSimulator.cs:82</c>).</summary>
    private const double PhysicsStep = 0.05;

    /// <summary>Factor de la cota de energía del integrador (<c>C19-CAMPANAS.md</c> §0.2).</summary>
    private const double PhysicsBoundFactor = 5.0;

    /// <summary>Redondeo de álgebra sobre literales (<c>C19-CAMPANAS.md</c> §0.3, primera fila).</summary>
    private const double AlgebraTolerance = 1e-12;

    /// <summary>
    /// Tolerancia del solver de Kepler del producto (<c>KeplerSolver.cs:12</c>), en
    /// radianes de anomalía excéntrica. Es el único error de la ruta de rieles que
    /// no es redondeo de senos y cosenos.
    /// </summary>
    private const double KeplerTolerance = 1e-7;

    /// <summary>
    /// Redondeo acumulado de la suma de tiempos del integrador: <c>N·u·T</c> con
    /// <c>N = T/dt = 87 724</c> y <c>u = 1,1e-16</c> → 4,2e-8 s (9,7e-12 relativo).
    /// </summary>
    private const double PhysicsTimeTolerance = 1e-9;

    /// <summary>Escalones de física declarados (<c>TimeWarpController.cs:16</c>).</summary>
    private static readonly double[] PhysicsLadder = { 1.0, 2.0, 3.0, 5.0 };

    /// <summary>
    /// Escalones de rieles declarados: 1×, 5×, 25× y múltiplos de 100
    /// (<c>TimeWarpController.cs:98-110</c>), del primero al décimo.
    /// </summary>
    private static readonly double[] RailsLadder =
    {
        5.0, 25.0, 100.0, 500.0, 2_500.0, 10_000.0, 50_000.0, 250_000.0, 1_000_000.0, 5_000_000.0,
    };

    /// <summary>Escalón de física de 5×: índice 3 con la dificultad normal.</summary>
    private const int TopPhysicsIndex = 3;

    /// <summary>Primer escalón de rieles: índice 4, <c>RailsSpeed(1) = 5×</c>.</summary>
    private const int FirstRailsIndex = 4;

    /// <summary>Escalón de rieles del anillo: 100×, para que el salto sea visible.</summary>
    private const int RailsIndex100 = 6;

    /// <summary>Anillo <c>gravity_ring_4x2</c>: 4 m de ancho, radio interior 2 m.</summary>
    private const double RingRadius = 2.0;

    /// <summary>Gravedad artificial que pide la zona del anillo (<c>ActivationZone.cs:531</c>, 9,8 m/s²).</summary>
    private const double RingGravity = 9.8;

    /// <summary>Duración de la rampa del anillo (<c>ArtificialGravity.cs:44</c>).</summary>
    private const double SpinUpSeconds = 2.0;

    // ----------------------------------------------------------------------
    // 1. Escalones de física
    // ----------------------------------------------------------------------

    /// <summary>
    /// Los cuatro escalones de física recorren el <b>mismo tiempo simulado</b> y
    /// dejan el <b>mismo estado</b>, y ese estado respeta la energía de los
    /// elementos dentro de la cota de §0.2 y el anillo radial de su órbita.
    /// </summary>
    [Fact]
    public void LosEscalonesDeFisica_AvanzaElMismoTiempoSimuladoYConservanElEstado()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");
        double mu = MoonGravity * MoonRadius * MoonRadius;
        AfirmarFixture(moon, mu);

        double semiMajorAxis = SemiMajorAxis();
        double period = Period(mu);
        double expected = -mu / (2.0 * semiMajorAxis);
        double apoapsis = semiMajorAxis * (1.0 + Eccentricity);
        OrbitalState state = FixtureState(mu);

        var warp = new TimeWarpController();
        AfirmarEscalera(warp);

        double physicsBound = PhysicsBoundFactor * period * PhysicsStep * mu * mu
                              / (PeriapsisRadius * PeriapsisRadius * PeriapsisRadius * PeriapsisRadius);
        double energySpread = physicsBound / System.Math.Abs(expected);

        var reached = new List<(int Index, Vec2d Position, Vec2d Velocity)>();

        for (int index = 0; index <= warp.MaxPhysicsIndex; index++)
        {
            var vessel = TestVessels.SingleStage();
            var sim = new FlightSimulator(system, vessel, moon, state);
            sim.Warp.SetIndex(index);

            double speed = sim.Warp.Speed;
            Assert.Equal(PhysicsLadder[index], speed);

            sim.Advance(period / speed);

            Assert.Equal(FlightMode.Physics, sim.Mode);
            Assert.True(sim.Warp.IsPhysicsMode, $"escalón {index}: {speed}× tiene que quedar en física");

            Assert.True(
                Relativo(sim.Time, period) <= PhysicsTimeTolerance,
                $"escalón {speed}×: {period / speed:0.####} s reales tienen que sumar {period:0.###} s simulados " +
                $"y sumaron {sim.Time:0.###} s");

            double energy = Energy(sim.RigidBody.Position, sim.RigidBody.Velocity, mu);

            Assert.True(
                System.Math.Abs(energy - expected) <= physicsBound,
                $"escalón {speed}×: la energía {energy:0.######E+0} J/kg se aparta de la de los elementos " +
                $"{expected:0.######E+0} J/kg más de la cota {physicsBound:0.###E+0} J/kg (§0.2 con T {period:0.###} s, " +
                $"dt {PhysicsStep} s, rp {PeriapsisRadius:0.###} m)");

            double radius = sim.RigidBody.Position.Magnitude;

            Assert.True(
                radius >= PeriapsisRadius * (1.0 - energySpread) && radius <= apoapsis * (1.0 + energySpread),
                $"escalón {speed}×: el radio {radius:0.###} m salió del anillo de la órbita que la propia energía " +
                $"admite [{PeriapsisRadius * (1.0 - energySpread):0.###}, {apoapsis * (1.0 + energySpread):0.###}] m " +
                $"(rp {PeriapsisRadius:0.###}, ra {apoapsis:0.###}, holgura {energySpread:0.####})");

            reached.Add((index, sim.RigidBody.Position, sim.RigidBody.Velocity));
        }

        // El contenido de «comparar aceleración temporal»: a igual tiempo simulado,
        // el escalón no puede cambiar el estado. La secuencia de pasos es la misma
        // porque el subpaso se corta por tiempo simulado; lo único que puede diferir
        // es el último resto, por el redondeo de period/speed·speed (una ulpa).
        for (int k = 1; k < reached.Count; k++)
        {
            var uno = reached[0];
            var otro = reached[k];

            Assert.True(
                Desvio(otro.Position, uno.Position) <= AlgebraTolerance,
                $"escalón {PhysicsLadder[otro.Index]}× contra {PhysicsLadder[uno.Index]}×: la posición " +
                $"{otro.Position} se aparta de {uno.Position} en {(otro.Position - uno.Position).Magnitude:0.###E+0} m " +
                $"tras {period:0.###} s simulados (relativo {Desvio(otro.Position, uno.Position):0.###E+0} contra " +
                $"{AlgebraTolerance:0.###E+0})");

            Assert.True(
                Desvio(otro.Velocity, uno.Velocity) <= AlgebraTolerance,
                $"escalón {PhysicsLadder[otro.Index]}× contra {PhysicsLadder[uno.Index]}×: la velocidad " +
                $"{otro.Velocity} se aparta de {uno.Velocity} en {(otro.Velocity - uno.Velocity).Magnitude:0.###E+0} m/s " +
                $"tras {period:0.###} s simulados (relativo {Desvio(otro.Velocity, uno.Velocity):0.###E+0} contra " +
                $"{AlgebraTolerance:0.###E+0})");
        }
    }

    // ----------------------------------------------------------------------
    // 2. Escalones de rieles
    // ----------------------------------------------------------------------

    /// <summary>
    /// Los diez escalones de rieles llegan al mismo tiempo simulado y, en cada uno,
    /// el estado es el de la conica de los elementos, dentro del error del solver
    /// de Kepler; los diez coinciden entre sí al redondeo.
    /// </summary>
    [Fact]
    public void LosEscalonesDeRieles_ReproducenElMismoEstadoDeLaConica()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");
        double mu = MoonGravity * MoonRadius * MoonRadius;
        AfirmarFixture(moon, mu);

        double semiMajorAxis = SemiMajorAxis();
        double period = Period(mu);
        double expected = -mu / (2.0 * semiMajorAxis);
        OrbitalState state = FixtureState(mu);

        var warp = new TimeWarpController();
        AfirmarEscalera(warp);

        // Guardas del oráculo: la conica reconstruida desde el estado tiene que ser
        // la de los elementos, y una vuelta entera tiene que cerrar.
        ConicSample atZero = LawOfKepler(state, mu, 0.0);
        Assert.True(
            Desvio(atZero.Position, state.Position) <= AlgebraTolerance,
            $"oráculo C19-C: en t = 0 la ley tiene que devolver el estado del fixture; devolvió {atZero.Position} " +
            $"contra {state.Position} (diferencia {(atZero.Position - state.Position).Magnitude:0.###E+0} m, relativo " +
            $"{Desvio(atZero.Position, state.Position):0.###E+0} contra {AlgebraTolerance:0.###E+0})");
        Assert.True(
            Desvio(atZero.Velocity, state.Velocity) <= AlgebraTolerance,
            $"oráculo C19-C: en t = 0 la ley tiene que devolver la velocidad del fixture; devolvió {atZero.Velocity} " +
            $"contra {state.Velocity} (diferencia {(atZero.Velocity - state.Velocity).Magnitude:0.###E+0} m/s, relativo " +
            $"{Desvio(atZero.Velocity, state.Velocity):0.###E+0} contra {AlgebraTolerance:0.###E+0})");

        ConicSample afterOnePeriod = LawOfKepler(state, mu, period);
        Assert.True(
            Desvio(afterOnePeriod.Position, state.Position) <= AlgebraTolerance,
            $"oráculo C19-C: una vuelta de {period:0.###} s tiene que volver al mismo punto; la ley llegó a " +
            $"{afterOnePeriod.Position} desde {state.Position} (relativo " +
            $"{Desvio(afterOnePeriod.Position, state.Position):0.###E+0} contra {AlgebraTolerance:0.###E+0})");

        // Cotas del contraste: el error del solver se propaga a la posición como
        // a·dE y a la velocidad como √(mu·a)/rp·dE (el paso de Newton que la deja
        // es de primer orden, así que dE ≤ KeplerSolver.Tolerance).
        double positionBound = semiMajorAxis * KeplerTolerance;
        double velocityBound = System.Math.Sqrt(mu * semiMajorAxis) / PeriapsisRadius * KeplerTolerance;

        // Dos instantes: uno cualquiera (T/3, fase no trivial) y la vuelta entera.
        double[] instants = { period / 3.0, period };

        foreach (double target in instants)
        {
            ConicSample oracle = LawOfKepler(state, mu, target);
            var reached = new List<(double Speed, Vec2d Position, Vec2d Velocity)>();

            for (int step = 1; step <= RailsLadder.Length; step++)
            {
                int index = warp.MaxPhysicsIndex + step;
                var vessel = TestVessels.SingleStage();
                var sim = new FlightSimulator(system, vessel, moon, state);
                sim.Warp.SetIndex(index);

                double speed = sim.Warp.Speed;
                Assert.Equal(RailsLadder[step - 1], speed);

                sim.Advance(target / speed);

                Assert.Equal(FlightMode.OnRails, sim.Mode);
                Assert.NotNull(sim.RailsOrbit);
                Assert.True(
                    Relativo(sim.Time, target) <= AlgebraTolerance,
                    $"rieles {speed:0.###E+0}×: {target / speed:0.######} s reales tienen que sumar {target:0.###} s " +
                    $"simulados y sumaron {sim.Time:0.###} s");

                Assert.True(
                    (sim.RigidBody.Position - oracle.Position).Magnitude <= positionBound,
                    $"rieles {speed:0.###E+0}× a {target:0.###} s: la posición {sim.RigidBody.Position} se aparta de la " +
                    $"ley {oracle.Position} en {(sim.RigidBody.Position - oracle.Position).Magnitude:0.###E+0} m más de " +
                    $"la cota {positionBound:0.###E+0} m (a·dE con a {semiMajorAxis:0.###} m, dE {KeplerTolerance:0.###E+0})");

                Assert.True(
                    (sim.RigidBody.Velocity - oracle.Velocity).Magnitude <= velocityBound,
                    $"rieles {speed:0.###E+0}× a {target:0.###} s: la velocidad {sim.RigidBody.Velocity} se aparta de la " +
                    $"ley {oracle.Velocity} en {(sim.RigidBody.Velocity - oracle.Velocity).Magnitude:0.###E+0} m/s más " +
                    $"de la cota {velocityBound:0.###E+0} m/s");

                double energy = Energy(sim.RigidBody.Position, sim.RigidBody.Velocity, mu);

                Assert.True(
                    System.Math.Abs(energy - expected) <= AlgebraTolerance * System.Math.Abs(expected),
                    $"rieles {speed:0.###E+0}× a {target:0.###} s: la energía {energy:0.######E+0} J/kg se aparta de la " +
                    $"de los elementos {expected:0.######E+0} J/kg más de {AlgebraTolerance:0.###E+0} relativo");

                reached.Add((speed, sim.RigidBody.Position, sim.RigidBody.Velocity));
            }

            for (int k = 1; k < reached.Count; k++)
            {
                Assert.True(
                    Desvio(reached[k].Position, reached[0].Position) <= AlgebraTolerance,
                    $"rieles a {target:0.###} s: el escalón {reached[k].Speed:0.###E+0}× llega a {reached[k].Position} " +
                    $"y el {reached[0].Speed:0.###E+0}× a {reached[0].Position} (relativo " +
                    $"{Desvio(reached[k].Position, reached[0].Position):0.###E+0} contra {AlgebraTolerance:0.###E+0})");

                Assert.True(
                    Desvio(reached[k].Velocity, reached[0].Velocity) <= AlgebraTolerance,
                    $"rieles a {target:0.###} s: el escalón {reached[k].Speed:0.###E+0}× llega con {reached[k].Velocity} " +
                    $"y el {reached[0].Speed:0.###E+0}× con {reached[0].Velocity} (relativo " +
                    $"{Desvio(reached[k].Velocity, reached[0].Velocity):0.###E+0} contra {AlgebraTolerance:0.###E+0})");
            }
        }
    }

    // ----------------------------------------------------------------------
    // 3. Continuidad de modo
    // ----------------------------------------------------------------------

    /// <summary>
    /// El primer salto de rieles, desde el estado que dejó la física, cae en la
    /// conica de <b>ese</b> estado —no en una vieja— y no cambia la energía: el
    /// cambio de modo no mueve la nave.
    /// </summary>
    [Fact]
    public void ElPasoDeFisicaARieles_NoSaltaElEstado()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");
        double mu = MoonGravity * MoonRadius * MoonRadius;
        AfirmarFixture(moon, mu);

        double semiMajorAxis = SemiMajorAxis();
        double period = Period(mu);
        OrbitalState state = FixtureState(mu);

        var sim = new FlightSimulator(system, TestVessels.SingleStage(), moon, state);
        double before = period / 4.0;
        sim.Advance(before);

        Assert.Equal(FlightMode.Physics, sim.Mode);
        Assert.Equal(0, sim.Warp.Index);

        Vec2d positionBefore = sim.RigidBody.Position;
        Vec2d velocityBefore = sim.RigidBody.Velocity;
        double timeBefore = sim.Time;
        double energyBefore = Energy(positionBefore, velocityBefore, mu);

        // Primer escalón de rieles: 5×. Un paso real de 2e-6 s son 1e-5 s simulados,
        // así que la nave se mueve milímetros: cualquier salto de estado se ve.
        sim.Warp.SetIndex(FirstRailsIndex);
        Assert.Equal(RailsLadder[0], sim.Warp.Speed);

        const double realDelta = 2e-6;
        double simulatedDelta = realDelta * sim.Warp.Speed;
        sim.Advance(realDelta);

        Assert.Equal(FlightMode.OnRails, sim.Mode);
        Assert.NotNull(sim.RailsOrbit);
        Assert.True(
            Relativo(sim.Time, timeBefore + simulatedDelta) <= AlgebraTolerance,
            $"salto a rieles: el tiempo tenía que quedar en {timeBefore + simulatedDelta:0.######} s y quedó en " +
            $"{sim.Time:0.######} s");

        // La ley, desde el estado anterior al cambio de modo: si el salto hubiera
        // congelado una órbita vieja o hubiera movido la nave, esto no cierra.
        ConicSample oracle = LawOfKepler(
            new OrbitalState(timeBefore, positionBefore, velocityBefore),
            mu,
            timeBefore + simulatedDelta);

        double positionBound = semiMajorAxis * KeplerTolerance;
        double velocityBound = System.Math.Sqrt(mu * semiMajorAxis) / PeriapsisRadius * KeplerTolerance;

        Assert.True(
            (sim.RigidBody.Position - oracle.Position).Magnitude <= positionBound,
            $"salto a rieles: la posición {sim.RigidBody.Position} no sigue a la ley desde el estado anterior " +
            $"{oracle.Position} (diferencia {(sim.RigidBody.Position - oracle.Position).Magnitude:0.###E+0} m contra " +
            $"{positionBound:0.###E+0} m): el modo cambió y la nave saltó");

        Assert.True(
            (sim.RigidBody.Velocity - oracle.Velocity).Magnitude <= velocityBound,
            $"salto a rieles: la velocidad {sim.RigidBody.Velocity} no sigue a la ley {oracle.Velocity} " +
            $"(diferencia {(sim.RigidBody.Velocity - oracle.Velocity).Magnitude:0.###E+0} m/s contra " +
            $"{velocityBound:0.###E+0} m/s)");

        double energyAfter = Energy(sim.RigidBody.Position, sim.RigidBody.Velocity, mu);

        Assert.True(
            System.Math.Abs(energyAfter - energyBefore) <= AlgebraTolerance * System.Math.Abs(energyBefore),
            $"salto a rieles: la energía pasó de {energyBefore:0.######E+0} a {energyAfter:0.######E+0} J/kg; " +
            $"el cambio de modo no puede cambiar la energía de la nave");
    }

    /// <summary>
    /// Volver de rieles a física arranca desde el estado congelado, sin salto: el
    /// primer paso es el de Euler semiimplícito de ese estado, con la gravedad de
    /// la posición vieja.
    /// </summary>
    [Fact]
    public void ElPasoDeRielesAFisica_ArrancaDesdeElEstadoCongeladoSinSalto()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");
        double mu = MoonGravity * MoonRadius * MoonRadius;
        AfirmarFixture(moon, mu);

        double period = Period(mu);
        OrbitalState state = FixtureState(mu);

        var sim = new FlightSimulator(system, TestVessels.SingleStage(), moon, state);
        double target = period / 4.0;
        sim.Warp.SetIndex(sim.Warp.MaxIndex);
        sim.Advance(target / sim.Warp.Speed);

        Assert.Equal(FlightMode.OnRails, sim.Mode);
        Assert.True(
            Relativo(sim.Time, target) <= AlgebraTolerance,
            $"rieles a warp máximo: el tiempo tenía que quedar en {target:0.###} s y quedó en {sim.Time:0.###} s");

        Vec2d positionBefore = sim.RigidBody.Position;
        Vec2d velocityBefore = sim.RigidBody.Velocity;
        double timeBefore = sim.Time;

        sim.Warp.SetIndex(0);

        // Un solo paso de física: AdvancePhysics(1e-4) no parte nada (el tope es
        // 0,05 s), así que el resultado es exactamente un paso de Euler.
        const double delta = 1e-4;
        sim.Advance(delta);

        Assert.Equal(FlightMode.Physics, sim.Mode);
        Assert.Null(sim.RailsOrbit);
        Assert.True(
            Relativo(sim.Time, timeBefore + delta) <= AlgebraTolerance,
            $"vuelta a física: el tiempo tenía que quedar en {timeBefore + delta:0.######} s y quedó en {sim.Time:0.######} s");

        // Euler semiimplícito con la gravedad de la posición vieja (RigidBody2D.cs:93-95):
        //   v' = v + g·dt        p' = p + v'·dt = p + v·dt + g·dt²
        Vec2d direction = positionBefore.Normalized;
        Vec2d gravity = direction * (-mu / positionBefore.SqrMagnitude);
        Vec2d expectedPosition = positionBefore + velocityBefore * delta + gravity * (delta * delta);
        Vec2d expectedVelocity = velocityBefore + gravity * delta;

        // Piso de redondeo: u·|p| = 1,1e-16·2,4e5 = 2,6e-11 m, y 1e-9 m deja 38×.
        double positionFloor = 1e-9;
        double velocityFloor = 1e-12;

        Assert.True(
            (sim.RigidBody.Position - expectedPosition).Magnitude <= positionFloor,
            $"vuelta a física: la posición {sim.RigidBody.Position} no es el paso de Euler desde el estado de rieles " +
            $"{expectedPosition} (diferencia {(sim.RigidBody.Position - expectedPosition).Magnitude:0.###E+0} m): " +
            $"el primer paso integrado saltó");

        Assert.True(
            (sim.RigidBody.Velocity - expectedVelocity).Magnitude <= velocityFloor,
            $"vuelta a física: la velocidad {sim.RigidBody.Velocity} no es v + g·dt desde el estado de rieles " +
            $"{expectedVelocity} (diferencia {(sim.RigidBody.Velocity - expectedVelocity).Magnitude:0.###E+0} m/s)");
    }

    // ----------------------------------------------------------------------
    // 4. Subsistemas que dependen del tiempo
    // ----------------------------------------------------------------------

    /// <summary>
    /// El consumo de combustible suma el mismo tiempo simulado en los cuatro
    /// escalones de física y coincide con la ley <c>F/ISP·t</c>; bajo rieles no
    /// avanza, porque el salto no calcula fuerzas.
    /// </summary>
    [Fact]
    public void ElConsumoDeCombustible_SumaElTiempoSimuladoEnCadaEscalonYNoBajoRieles()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");
        double mu = MoonGravity * MoonRadius * MoonRadius;
        OrbitalState state = FixtureState(mu);

        // Ley del cohete en las unidades del dominio: empuje en toneladas-fuerza e
        // ISP en segundos dan el gasto en t/s como F/ISP (120/240 = 0,5 t/s).
        PartDefinition hawk = PartCatalog.Require("engine_hawk");
        double massFlow = hawk.Thrust / hawk.Isp;
        const double burned = 10.0;

        Assert.Equal(120.0, hawk.Thrust);
        Assert.Equal(240.0, hawk.Isp);

        var warp = new TimeWarpController();
        AfirmarEscalera(warp);

        for (int index = 0; index <= warp.MaxPhysicsIndex; index++)
        {
            var vessel = TestVessels.SingleStage();
            var sim = new FlightSimulator(system, vessel, moon, state);
            sim.Throttle = 1.0;
            sim.Warp.SetIndex(index);

            double fuelBefore = vessel.FuelMass;
            sim.Advance(burned / sim.Warp.Speed);
            double consumed = fuelBefore - vessel.FuelMass;
            double expected = massFlow * burned;

            Assert.True(
                Relativo(consumed, expected) <= 1e-9,
                $"escalón {sim.Warp.Speed}×: en {burned} s simulados el motor Hawk tiene que gastar " +
                $"{expected:0.####} t (F/ISP) y gastó {consumed:0.####} t");
        }

        // Bajo rieles el paso no llama a ConsumeFuel (FlightSimulator.cs:1441-1519).
        var railsVessel = TestVessels.SingleStage();
        var railsSim = new FlightSimulator(system, railsVessel, moon, state);
        railsSim.Throttle = 1.0;
        railsSim.Warp.SetIndex(RailsIndex100);

        double railsFuel = railsVessel.FuelMass;
        railsSim.Advance(1.0);

        Assert.Equal(FlightMode.OnRails, railsSim.Mode);
        Assert.Equal(railsFuel, railsVessel.FuelMass);
    }

    /// <summary>
    /// La disipación en el vacío avanza con el tiempo simulado, cumple la ley
    /// <c>T − (10 + 0,01·T)·dt</c> compuesta paso a paso, y no avanza bajo rieles.
    /// </summary>
    [Fact]
    public void ElCalorEnElVacio_SeDisipaConElTiempoSimuladoYNoBajoRieles()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");
        double mu = MoonGravity * MoonRadius * MoonRadius;
        OrbitalState state = FixtureState(mu);

        Assert.False(moon.HasAtmosphere, "la Luna no tiene atmósfera: el paso de calor es el del vacío");

        const double initial = 300.0;
        const double seconds = 10.0;
        const int steps = (int)(seconds / PhysicsStep);

        // La regla es una recta por paso: T' = T − (10 + 0,01·T)·dt. Compuesta n
        // veces con T + 1000 = X: X_n = X_0·(1 − 0,01·dt)^n, o sea
        // T_n = (T_0 + 1000)·(1 − 0,01·dt)^n − 1000.
        double expected = (initial + 1000.0) * System.Math.Pow(1.0 - 0.01 * PhysicsStep, steps) - 1000.0;

        var warp = new TimeWarpController();
        AfirmarEscalera(warp);

        for (int index = 0; index <= warp.MaxPhysicsIndex; index++)
        {
            var vessel = TestVessels.SingleStage();
            PartInstance capsule = vessel.Parts.Single(p => p.Definition.Id == "capsule_small");
            capsule.Temperature = initial;

            var sim = new FlightSimulator(system, vessel, moon, state);
            sim.Warp.SetIndex(index);
            sim.Advance(seconds / sim.Warp.Speed);

            Assert.True(
                Relativo(capsule.Temperature, expected) <= 1e-9,
                $"escalón {sim.Warp.Speed}×: tras {seconds} s simulados la cápsula tiene que estar en " +
                $"{expected:0.####} grados y está en {capsule.Temperature:0.####}");
        }

        // Bajo rieles no se llama a CoolInVacuum (FlightSimulator.cs:715-724, dentro
        // del paso de física).
        var railsVessel = TestVessels.SingleStage();
        PartInstance railsCapsule = railsVessel.Parts.Single(p => p.Definition.Id == "capsule_small");
        railsCapsule.Temperature = initial;

        var railsSim = new FlightSimulator(system, railsVessel, moon, state);
        railsSim.Warp.SetIndex(RailsIndex100);
        railsSim.Advance(1.0);

        Assert.Equal(FlightMode.OnRails, railsSim.Mode);
        Assert.Equal(initial, railsCapsule.Temperature);
    }

    /// <summary>
    /// La rampa del anillo de gravedad avanza con el tiempo simulado —medio giro a
    /// un segundo, en cualquier escalón de física— y no avanza bajo rieles.
    /// </summary>
    [Fact]
    public void LaRampaDelAnillo_SubeConElTiempoSimuladoYNoBajoRieles()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody moon = system.Require("Moon");
        double mu = MoonGravity * MoonRadius * MoonRadius;
        OrbitalState state = FixtureState(mu);

        // La ley: omega = √(g/r), y la rampa llega al objetivo en SpinUpSeconds.
        double target = System.Math.Sqrt(RingGravity / RingRadius);

        var warp = new TimeWarpController();
        AfirmarEscalera(warp);

        const double half = SpinUpSeconds / 2.0;

        for (int index = 0; index <= warp.MaxPhysicsIndex; index++)
        {
            var vessel = TestVessels.SingleStage();
            vessel.AddPart(PartCatalog.Require("battery_1x1"), 2, 0);
            PartInstance ring = vessel.AddPart(PartCatalog.Require("gravity_ring_4x2"), 0, 8);

            // Guarda del fixture: el radio que usa la simulación es el del catálogo.
            Assert.Equal(RingRadius, ActivationZones.GravityRingRadius(ring.Definition), 9);

            var sim = new FlightSimulator(system, vessel, moon, state);
            sim.Warp.SetIndex(index);

            Assert.Equal(SpinSwitch.Started, ArtificialGravity.Toggle(sim, RingGravity, RingRadius));
            Assert.Equal(0.0, ArtificialGravity.AngularVelocity(sim));

            sim.Advance(half / sim.Warp.Speed);

            Assert.True(
                Relativo(ArtificialGravity.AngularVelocity(sim), target / 2.0) <= 1e-9,
                $"escalón {sim.Warp.Speed}×: media rampa es {half} s simulados y tiene que dejar la mitad de " +
                $"{target:0.####} rad/s; quedó en {ArtificialGravity.AngularVelocity(sim):0.####}");
        }

        // Bajo rieles el paso no llama a ArtificialGravity.Advance (FlightSimulator.cs:623,
        // dentro de StepOnce), así que el anillo no gira con el tiempo acelerado.
        var railsVessel = TestVessels.SingleStage();
        railsVessel.AddPart(PartCatalog.Require("battery_1x1"), 2, 0);
        railsVessel.AddPart(PartCatalog.Require("gravity_ring_4x2"), 0, 8);

        var railsSim = new FlightSimulator(system, railsVessel, moon, state);
        railsSim.Warp.SetIndex(RailsIndex100);
        ArtificialGravity.Toggle(railsSim, RingGravity, RingRadius);
        railsSim.Advance(1.0);

        Assert.Equal(FlightMode.OnRails, railsSim.Mode);
        Assert.Equal(0.0, ArtificialGravity.AngularVelocity(railsSim));
    }

    // ----------------------------------------------------------------------
    // Fixture, escalera y oráculo
    // ----------------------------------------------------------------------

    /// <summary>Estado inicial de la conica del fixture, el mismo de <c>C-14</c>.</summary>
    private static OrbitalState FixtureState(double mu)
        => OrbitalPropertyTests.FromElements(mu, PeriapsisRadius, Eccentricity, new Random(Seed));

    /// <summary><c>a = rp/(1 − e)</c>, la del fixture.</summary>
    private static double SemiMajorAxis() => PeriapsisRadius / (1.0 - Eccentricity);

    /// <summary><c>T = 2π·√(a³/mu)</c>.</summary>
    private static double Period(double mu)
    {
        double semiMajorAxis = SemiMajorAxis();
        return System.Math.Tau * System.Math.Sqrt(
            semiMajorAxis * semiMajorAxis * semiMajorAxis / mu);
    }

    /// <summary>
    /// Contrasta el fixture con los literales congelados: si el catálogo cambia, el
    /// rojo tiene que decir «fixture» y no «física».
    /// </summary>
    private static void AfirmarFixture(CelestialBody moon, double mu)
    {
        Assert.Equal(MoonRadius, moon.Radius);
        Assert.Equal(MoonGravity, moon.SurfaceGravity);
        Assert.False(moon.HasAtmosphere, "la Luna del catálogo no declara atmósfera");

        Assert.True(
            Relativo(mu, moon.Mass) <= 1e-15,
            $"fixture C19-C: la Luna tiene mu = g·R² = {mu:0.#######E+0} m³/s² por los literales y el catálogo da " +
            $"{moon.Mass:0.#######E+0} m³/s²");
    }

    /// <summary>
    /// Los catorce escalones que la prueba recorre son los que el árbol declara, y
    /// no otros: la escalera de física (1, 2, 3, 5) y la de rieles (1, 5, 25 y
    /// múltiplos de 100). Sin esta guarda, «todas las velocidades» mediría el
    /// conjunto equivocado.
    /// </summary>
    private static void AfirmarEscalera(TimeWarpController warp)
    {
        Assert.Equal(TopPhysicsIndex, warp.MaxPhysicsIndex);
        Assert.Equal(TopPhysicsIndex + RailsLadder.Length, warp.MaxIndex);

        for (int index = 0; index < PhysicsLadder.Length; index++)
        {
            Assert.True(
                warp.SpeedAt(index) == PhysicsLadder[index],
                $"escalera C19-C: el escalón {index} de física es {PhysicsLadder[index]}× según el árbol y " +
                $"{warp.SpeedAt(index)}× según el controlador");
        }

        for (int step = 1; step <= RailsLadder.Length; step++)
        {
            int index = warp.MaxPhysicsIndex + step;
            Assert.True(
                warp.SpeedAt(index) == RailsLadder[step - 1],
                $"escalera C19-C: el escalón de rieles {step} es {RailsLadder[step - 1]:0.###E+0}× según el árbol y " +
                $"{warp.SpeedAt(index):0.###E+0}× según el controlador");
        }
    }

    /// <summary>
    /// La conica de un estado, evaluada en un instante, escrita en la prueba: los
    /// elementos salen de la energía, del momento angular y del vector
    /// excentricidad, y la ecuación de Kepler se resuelve acá por Newton. No usa
    /// <see cref="ConicOrbit"/> ni <c>KeplerSolver</c>.
    /// </summary>
    private static ConicSample LawOfKepler(OrbitalState origin, double mu, double instant)
    {
        Vec2d position = origin.Position;
        Vec2d velocity = origin.Velocity;
        double radius = position.Magnitude;
        double speedSquared = velocity.SqrMagnitude;

        // 1/a = 2/r − v²/mu, que es la vis-viva despejada.
        double semiMajorAxis = 1.0 / (2.0 / radius - speedSquared / mu);

        // Vector excentricidad: e = ((v² − mu/r)·r − (r·v)·v)/mu.
        Vec2d eccentricityVector =
            ((speedSquared - mu / radius) * position - Vec2d.Dot(position, velocity) * velocity) / mu;
        double eccentricity = eccentricityVector.Magnitude;
        Vec2d periapsisAxis = eccentricityVector / eccentricity;

        // Eje transversal en el sentido del movimiento: +90° si h > 0, −90° si h < 0.
        double angularMomentum = Vec2d.Cross(position, velocity);
        Vec2d transverseAxis = periapsisAxis.Perpendicular * System.Math.Sign(angularMomentum);

        // Anomalía verdadera del origen, desde el periapsis en el sentido del movimiento.
        double trueAnomaly0 = System.Math.Atan2(
            Vec2d.Dot(position, transverseAxis),
            Vec2d.Dot(position, periapsisAxis));

        // Anomalía excéntrica y media del origen; después, la de Kepler.
        double eccentricAnomaly0 = 2.0 * System.Math.Atan2(
            System.Math.Sqrt(1.0 - eccentricity) * System.Math.Sin(trueAnomaly0 / 2.0),
            System.Math.Sqrt(1.0 + eccentricity) * System.Math.Cos(trueAnomaly0 / 2.0));

        double meanMotion = System.Math.Sqrt(mu / (semiMajorAxis * semiMajorAxis * semiMajorAxis));
        double meanAnomaly = eccentricAnomaly0 - eccentricity * System.Math.Sin(eccentricAnomaly0)
                             + meanMotion * (instant - origin.Time);

        // Newton sobre M = E − e·sin E, con la anomalía media reducida a (−π, π].
        meanAnomaly = System.Math.IEEERemainder(meanAnomaly, System.Math.Tau);
        double eccentricAnomaly = meanAnomaly + eccentricity * System.Math.Sin(meanAnomaly);

        for (int iteration = 0; iteration < 60; iteration++)
        {
            double step = (eccentricAnomaly - eccentricity * System.Math.Sin(eccentricAnomaly) - meanAnomaly)
                          / (1.0 - eccentricity * System.Math.Cos(eccentricAnomaly));
            eccentricAnomaly -= step;

            if (System.Math.Abs(step) < 1e-15)
            {
                break;
            }
        }

        double trueAnomaly = 2.0 * System.Math.Atan2(
            System.Math.Sqrt(1.0 + eccentricity) * System.Math.Sin(eccentricAnomaly / 2.0),
            System.Math.Sqrt(1.0 - eccentricity) * System.Math.Cos(eccentricAnomaly / 2.0));

        double conicRadius = semiMajorAxis * (1.0 - eccentricity * System.Math.Cos(eccentricAnomaly));

        Vec2d direction = periapsisAxis * System.Math.Cos(trueAnomaly)
                          + transverseAxis * System.Math.Sin(trueAnomaly);

        // v = √(mu·a)/r · (−sin E·P̂ + √(1 − e²)·cos E·Q̂).
        double scale = System.Math.Sqrt(mu * semiMajorAxis) / conicRadius;
        Vec2d conicVelocity = periapsisAxis * (-System.Math.Sin(eccentricAnomaly) * scale)
                              + transverseAxis * (System.Math.Sqrt(1.0 - eccentricity * eccentricity)
                                                  * System.Math.Cos(eccentricAnomaly) * scale);

        return new ConicSample(direction * conicRadius, conicVelocity);
    }

    /// <summary>La fórmula de la energía, escrita en la prueba.</summary>
    private static double Energy(Vec2d position, Vec2d velocity, double mu)
        => velocity.SqrMagnitude / 2.0 - mu / position.Magnitude;

    /// <summary>Error relativo entre dos magnitudes del mismo orden.</summary>
    private static double Relativo(double medido, double esperado)
        => System.Math.Abs(medido - esperado) / System.Math.Abs(esperado);

    /// <summary>
    /// Desvío relativo entre dos vectores: el módulo de la diferencia contra el
    /// módulo del esperado. No sirve <see cref="Relativo"/> acá: recibe la
    /// diferencia ya tomada y la restaría otra vez.
    /// </summary>
    private static double Desvio(Vec2d medido, Vec2d esperado)
        => (medido - esperado).Magnitude / esperado.Magnitude;

    /// <summary>Estado de la conica en un instante, tal como lo devuelve la ley.</summary>
    private readonly struct ConicSample
    {
        public ConicSample(Vec2d position, Vec2d velocity)
        {
            Position = position;
            Velocity = velocity;
        }

        public Vec2d Position { get; }

        public Vec2d Velocity { get; }
    }
}
