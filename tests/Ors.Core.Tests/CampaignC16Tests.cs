using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// C-16 (R16): el cruce de una esfera de influencia no se puede saltear a warp
/// maximo, en las dos direcciones.
///
/// El salto en rieles corta atmosfera y terreno en una rejilla de 64 muestras,
/// pero la esfera de influencia se consulta una sola vez, en el extremo del
/// salto. A 5e6 s simulados por segundo real, un salto entra y sale de la esfera
/// de una luna, y la nave pasa de largo sin que su gravedad haga nada. La
/// campana mide el cruce con el oraculo geometrico de la tarjeta C-16: cuerda,
/// t_entrada, un paso de rejilla como cota del instante y continuidad del estado
/// absoluto.
///
/// Las dos mitades viven en dos <c>[Fact]</c> separados: con un solo caso, el rojo
/// de la salida (que corre primero) absorbe el de la entrada, y la mitad que
/// nombra el defecto del item 663 quedaba sin diente propio.
///
/// Fixture sintetico de tres cuerpos: Estrella (1e7 m, 100 m/s2), Planeta
/// (1e6 m, 10 m/s2, a = 1e10 m) y Luna (1e5 m, 5 m/s2, a = 2e8 m). Los numeros
/// estan elegidos para que el cruce entero quepa en un salto de 12 500 s.
/// </summary>
public class CampaignC16Tests
{
    // Literales del fixture de la tarjeta C-16.
    private const double StarRadius = 1e7;
    private const double StarGravity = 100.0;
    private const double PlanetRadius = 1e6;
    private const double PlanetGravity = 10.0;
    private const double PlanetAxis = 1e10;
    private const double MoonRadius = 1e5;
    private const double MoonGravity = 5.0;
    private const double MoonAxis = 2e8;

    /// <summary>Esfera de influencia que declara la tarjeta para el Planeta: a·(m/M)^0.4.</summary>
    private const double PlanetSphereOfInfluence = 6.30957e8;

    /// <summary>
    /// Esfera de influencia de la Luna que sale de la formula con los literales
    /// de la misma fila de la tabla de C-16: mu = g·R² = 5·(1e5)² = 5e10, o sea
    /// a·(5e10/1e13)^0.4 = 2e8·(5e-3)^0.4 = 2.40225e7 m.
    ///
    /// La tabla publica 5e11 en la columna de mu y 6.03410e7 en la de la esfera:
    /// los dos numeros corresponden a g = 50 m/s², no a los 5 m/s² de la misma
    /// fila. Se conservan los literales de entrada (R = 1e5 m, g = 5 m/s²,
    /// a = 2e8 m) y el oraculo se deriva de ellos; el cruce y su cota no cambian.
    /// </summary>
    private const double MoonSphereOfInfluence = 2.40225e7;

    /// <summary>Velocidad relativa con la que la nave cruza la esfera de la Luna.</summary>
    private const double CrossingSpeed = 30_000.0;

    /// <summary>Arranque del cruce: 1.5 esferas antes del centro, 0.5 de parametro de impacto.</summary>
    private const double StartFactor = 1.5;
    private const double ImpactFactor = 0.5;

    /// <summary>Un salto de warp maximo de 12 500 s simulados: 3.75e8 m a 30 km/s.</summary>
    private const double JumpSeconds = 12_500.0;

    /// <summary>Muestras de la rejilla de cortes del salto (FlightSimulator.cs:1317).</summary>
    private const int GridSamples = 64;

    /// <summary>Tope de saltos, para que un rojo no cuelgue la suite.</summary>
    private const int MaxJumps = 100;

    /// <summary>
    /// Mitad de salida, en su propio <c>[Fact]</c>: el defecto del item 663 se
    /// midio primero por aca, y la mutacion de la muestra de la esfera cae en la
    /// asercion de esta mitad (<c>PRUEBAS-DIENTES-C16.md:348</c>).
    /// </summary>
    [Fact]
    public void ElCruceDeLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo()
    {
        SolarSystem system = Fixture();
        CelestialBody planet = system.Require("Planeta");
        CelestialBody moon = system.Require("Luna");

        GuardasDelFixture(system, planet, moon);

        SalidaDeLaEsferaDeLaLuna(system, planet, moon);
    }

    /// <summary>
    /// Mitad de entrada, en su propio <c>[Fact]</c>: el defecto del item 663 era
    /// de entrada, y con las dos mitades en el mismo caso el rojo de la salida
    /// (que corre primero) lo absorbia. Separada, esta mitad tiene su propio rojo.
    /// </summary>
    [Fact]
    public void LaEntradaEnLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo()
    {
        SolarSystem system = Fixture();
        CelestialBody planet = system.Require("Planeta");
        CelestialBody moon = system.Require("Luna");

        GuardasDelFixture(system, planet, moon);

        EntradaEnLaEsferaDeLaLuna(system, planet, moon);
    }

    /// <summary>
    /// Diente de la pieza de la esfera, sola: el salto tiene que cortarse en el
    /// borde de la esfera de influencia. No se afirma el cambio de cuerpo, que
    /// es la otra pieza de produccion del corte, para que este caso caiga solo
    /// cuando falta la muestra de la esfera en la rejilla
    /// (<c>FlightSimulator.cs:1375</c>, item 689).
    /// </summary>
    [Fact]
    public void ElSaltoSeCortaEnElBordeDeLaEsfera_SinDependerDelCambioDeCuerpo()
    {
        SolarSystem system = Fixture();
        CelestialBody planet = system.Require("Planeta");
        CelestialBody moon = system.Require("Luna");

        GuardasDelFixture(system, planet, moon);

        FlightSimulator sim = SalidaEnUnSalto(system, moon);
        double soi = moon.SphereOfInfluence;

        sim.Advance(JumpSeconds / sim.Warp.Speed);

        Assert.True(
            sim.Time < JumpSeconds,
            $"corte por esfera C-16: el salto de {JumpSeconds:0} s a warp maximo salio de la esfera de la "
            + $"Luna (SOI {soi:0.###E+0} m) sin cortarse; termino en {sim.Time:0.0} s");

        // El corte de la rejilla cae donde la muestra ve el borde: la distancia a
        // la Luna pasa el 0.99 de la esfera (SphereOfInfluenceSampleMargin). Si
        // el salto termina en el extremo, la nave queda muy por fuera y el caso
        // lo delata igual. La distancia se arma con el estado absoluto para no
        // depender de que el cuerpo central ya haya cambiado: es la otra pieza.
        Vec2d absolute = sim.CurrentBody.SolarSystemPosition(sim.Time) + sim.RigidBody.Position;
        double distanceToMoon = (absolute - moon.SolarSystemPosition(sim.Time)).Magnitude;

        Assert.True(
            distanceToMoon >= soi && distanceToMoon <= 1.02 * soi,
            $"corte por esfera C-16: el corte tiene que quedar pegado al borde de la esfera de la Luna "
            + $"(SOI {soi:0.###E+0} m, margen de la muestra 0,99); distancia a la Luna "
            + $"{distanceToMoon:0.###E+0} m a los {sim.Time:0.0} s");
    }

    /// <summary>
    /// Diente de la pieza del cambio de cuerpo, sola: el salto que sale de la
    /// esfera tiene que publicar el cambio y dejar el cuerpo nuevo. No se afirma
    /// el instante del corte, que es la otra pieza, para que este caso caiga solo
    /// cuando falta el cambio de cuerpo del corte (<c>FlightSimulator.cs:1483</c>,
    /// item 689).
    /// </summary>
    [Fact]
    public void ElCambioDeCuerpo_SePublicaAlCruzarLaEsfera()
    {
        SolarSystem system = Fixture();
        CelestialBody planet = system.Require("Planeta");
        CelestialBody moon = system.Require("Luna");

        GuardasDelFixture(system, planet, moon);

        FlightSimulator sim = SalidaEnUnSalto(system, moon);

        StepResult step = sim.Advance(JumpSeconds / sim.Warp.Speed);

        Assert.True(
            step.SphereOfInfluenceChanged,
            $"cambio de cuerpo C-16: el salto de {JumpSeconds:0} s a warp maximo salio de la esfera de la "
            + $"Luna (SOI {moon.SphereOfInfluence:0.###E+0} m) y no publico el cambio de cuerpo; cuerpo "
            + $"actual '{sim.CurrentBody.CodeName}' a {sim.RigidBody.Position.Magnitude:0.###E+0} m del centro");

        Assert.Equal("Planeta", sim.CurrentBody.CodeName);
    }

    /// <summary>
    /// Montaje de la salida en un solo salto: la nave arranca dentro de la esfera
    /// de la Luna a 0.95 esferas y el salto de warp maximo la deja fuera. Es el
    /// mismo montaje de la mitad de salida, aislado para las dos piezas de
    /// produccion del corte (item 689).
    /// </summary>
    private static FlightSimulator SalidaEnUnSalto(SolarSystem system, CelestialBody moon)
    {
        double soi = moon.SphereOfInfluence;
        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            moon,
            new OrbitalState(0.0, new Vec2d(0.95 * soi, 0.0), new Vec2d(1_000.0, 200.0)));

        Assert.Equal("Luna", sim.CurrentBody.CodeName);
        Assert.False(
            moon.IsOutsideSphereOfInfluence(sim.RigidBody.Position),
            $"salida C-16: la nave tiene que arrancar dentro de la esfera de la Luna: "
            + $"|r| = {sim.RigidBody.Position.Magnitude:0.###E+0} m contra {soi:0.###E+0} m");

        // La escalera de warp se fija en el maximo: el salto tiene que ser el de
        // warp maximo, que es el que la campana mide.
        sim.Warp.SetIndex(sim.Warp.MaxIndex);
        return sim;
    }

    /// <summary>
    /// Sistema de tres cuerpos armado con el mismo constructor que usa la suite:
    /// <see cref="SolarSystem.Add"/> y <see cref="SolarSystem.Seal"/>. Sin
    /// atmosferas, para que ningun otro corte del salto pueda confundirse con el
    /// cruce de la esfera.
    /// </summary>
    private static SolarSystem Fixture()
    {
        var system = new SolarSystem { Name = "C16" };

        CelestialBody star = system.Add("Estrella", StarRadius, StarGravity);
        CelestialBody planet = system.Add("Planeta", PlanetRadius, PlanetGravity);
        CelestialBody moon = system.Add("Luna", MoonRadius, MoonGravity);

        planet.Parent = star;
        planet.Orbit = ConicOrbit.Circular(PlanetAxis, star.Mass);

        moon.Parent = planet;
        moon.Orbit = ConicOrbit.Circular(MoonAxis, planet.Mass);

        system.Seal();
        return system;
    }

    /// <summary>
    /// El fixture tiene que ser el de la tarjeta: si las esferas no son las que
    /// declara la tabla, el cruce medido no significa nada.
    /// </summary>
    private static void GuardasDelFixture(
        SolarSystem system,
        CelestialBody planet,
        CelestialBody moon)
    {
        Assert.True(
            Relativo(moon.SphereOfInfluence, MoonSphereOfInfluence) < 1e-5,
            $"fixture C-16: la esfera de la Luna tiene que ser {MoonSphereOfInfluence:0.#####E+0} m y dio "
            + $"{moon.SphereOfInfluence:0.#####E+0} m (a = {MoonAxis:0.###E+0} m, mu = {moon.Mass:0.###E+0})");

        Assert.True(
            Relativo(planet.SphereOfInfluence, PlanetSphereOfInfluence) < 1e-5,
            $"fixture C-16: la esfera del Planeta tiene que ser {PlanetSphereOfInfluence:0.#####E+0} m y dio "
            + $"{planet.SphereOfInfluence:0.#####E+0} m (a = {PlanetAxis:0.###E+0} m, mu = {planet.Mass:0.###E+0})");

        Assert.True(
            planet.TimewarpRadiusDescend < 0.2 * moon.SphereOfInfluence,
            $"fixture C-16: el radio de timewarp del Planeta ({planet.TimewarpRadiusDescend:0} m) tiene que "
            + $"quedar muy por debajo de la esfera de la Luna ({moon.SphereOfInfluence:0.###E+0} m)");
    }

    /// <summary>
    /// Mitad de entrada: la nave viene de afuera, atraviesa la esfera de la Luna
    /// de punta a punta y el salto de warp maximo que la contiene no puede
    /// terminar sin que el cuerpo central haya cambiado a la Luna.
    /// </summary>
    private static void EntradaEnLaEsferaDeLaLuna(
        SolarSystem system,
        CelestialBody planet,
        CelestialBody moon)
    {
        double soi = moon.SphereOfInfluence;
        double x0 = StartFactor * soi;
        double impact = ImpactFactor * soi;

        // Oraculo geometrico de la tarjeta: la recta relativa a la Luna pasa a
        // "impact" del centro y corta la esfera en una cuerda de 2*sqrt(soi^2-b^2).
        double sinAlpha = impact / x0;
        double cosAlpha = System.Math.Sqrt(1.0 - sinAlpha * sinAlpha);
        double halfChord = System.Math.Sqrt(soi * soi - impact * impact);
        double chord = 2.0 * halfChord;
        double entryTime = (x0 * cosAlpha - halfChord) / CrossingSpeed;
        double exitTime = (x0 * cosAlpha + halfChord) / CrossingSpeed;

        // Estado inicial: la Luna en el marco del Planeta, y la nave 1.5 esferas
        // atras con el parametro de impacto a un costado. La recta va en el
        // sentido -X para que el salto termine cerca del Planeta (1.42e8 m) y no
        // salga de su esfera, que es lo que declara la tarjeta.
        Vec2d moonPosition = moon.Orbit!.PositionAt(0.0);
        Vec2d moonVelocity = moon.Orbit!.VelocityAt(0.0);
        Vec2d startRelativeToMoon = new(x0 * cosAlpha, impact);
        Vec2d startRelativeToPlanet = moonPosition + startRelativeToMoon;
        Vec2d velocityRelativeToMoon = new(-CrossingSpeed, 0.0);

        // Guardas del montaje: el cruce entero tiene que caber en un salto y el
        // salto no puede cortarse por terreno, atmosfera ni radio de timewarp.
        Assert.True(
            exitTime < JumpSeconds,
            $"entrada C-16: el cruce completo ({exitTime:0.0} s, cuerda {chord:0.###E+0} m) tiene que caber "
            + $"en un salto de {JumpSeconds:0} s");

        foreach (CelestialBody body in system.Bodies)
        {
            Assert.True(
                body.Atmosphere is null,
                $"entrada C-16: '{body.CodeName}' no puede declarar atmosfera: el corte del salto se "
                + "confundiria con el cruce de la esfera");
        }

        double planetDistance = System.Math.Abs(Vec2d.Cross(startRelativeToPlanet, velocityRelativeToMoon))
                                / velocityRelativeToMoon.Magnitude;

        Assert.True(
            planetDistance > planet.TimewarpRadiusDescend,
            $"entrada C-16: la recta pasa a {planetDistance:0.###E+0} m del centro del Planeta y el radio de "
            + $"timewarp es {planet.TimewarpRadiusDescend:0} m: el salto se cortaria antes del cruce");

        Vec2d straightEnd = startRelativeToPlanet
                            + velocityRelativeToMoon.Normalized * (CrossingSpeed * JumpSeconds);

        Assert.True(
            straightEnd.Magnitude < 0.9 * planet.SphereOfInfluence,
            $"entrada C-16: el salto termina a {straightEnd.Magnitude:0.###E+0} m del Planeta y su esfera es "
            + $"{planet.SphereOfInfluence:0.###E+0} m: una salida del Planeta se confundiria con el cruce");

        Assert.True(
            moon.IsOutsideSphereOfInfluence(startRelativeToMoon),
            $"entrada C-16: la nave tiene que arrancar fuera de la esfera de la Luna: "
            + $"|r| = {startRelativeToMoon.Magnitude:0.###E+0} m contra {soi:0.###E+0} m");

        Assert.False(
            planet.IsOutsideSphereOfInfluence(startRelativeToPlanet),
            $"entrada C-16: la nave tiene que arrancar dentro de la esfera del Planeta: "
            + $"|r| = {startRelativeToPlanet.Magnitude:0.###E+0} m contra {planet.SphereOfInfluence:0.###E+0} m");

        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            planet,
            new OrbitalState(0.0, startRelativeToPlanet, moonVelocity + velocityRelativeToMoon));

        Assert.Equal("Planeta", sim.CurrentBody.CodeName);

        // Un paso de rejilla: la resolucion con la que el corte puede ver un
        // borde antes de bisectar (FlightSimulator.cs:1317-1318).
        double gridStep = JumpSeconds / GridSamples;
        string last = sim.CurrentBody.CodeName;
        string sequence = last;
        bool reported = false;
        bool changedToMoon = false;
        double crossingTime = double.NaN;

        for (int jump = 0; jump < MaxJumps && !changedToMoon; jump++)
        {
            // La escalera se vuelve a fijar antes de cada salto: un corte
            // anterior la devuelve a fisica y el salto siguiente tiene que
            // volver a ser de warp maximo.
            sim.Warp.SetIndex(sim.Warp.MaxIndex);

            StepResult step = sim.Advance(JumpSeconds / sim.Warp.Speed);
            reported |= step.SphereOfInfluenceChanged;

            if (!string.Equals(sim.CurrentBody.CodeName, last, System.StringComparison.Ordinal))
            {
                sequence += " -> " + sim.CurrentBody.CodeName;
                last = sim.CurrentBody.CodeName;
            }

            if (sim.CurrentBody == moon)
            {
                changedToMoon = true;
                crossingTime = sim.Time;
            }
        }

        Assert.True(
            changedToMoon,
            $"entrada C-16: el salto de {JumpSeconds:0} s a warp maximo paso por la esfera de la Luna "
            + $"(SOI {soi:0.###E+0} m, parametro de impacto {impact:0.###E+0} m, t_entrada {entryTime:0.0} s, "
            + $"t_salida {exitTime:0.0} s) sin que el cuerpo central cambiara; secuencia de cuerpos: "
            + $"{sequence}; tiempo final {sim.Time:0.0} s");

        Assert.True(
            reported,
            $"entrada C-16: el salto que cruzo la esfera de la Luna no publico SphereOfInfluenceChanged; "
            + $"secuencia de cuerpos: {sequence}");

        Assert.True(
            System.Math.Abs(crossingTime - entryTime) <= gridStep,
            $"entrada C-16: el cambio de cuerpo tiene que caer en el cruce de entrada: t_entrada del oraculo "
            + $"{entryTime:0.0} s, medido {crossingTime:0.0} s, diferencia "
            + $"{System.Math.Abs(crossingTime - entryTime):0.0} s contra un paso de rejilla de {gridStep:0.0} s");
    }

    /// <summary>
    /// Mitad de salida: la nave arranca dentro de la esfera de la Luna y sale.
    /// El cuerpo central tiene que pasar al Planeta y el estado absoluto no puede
    /// saltar: el cambio de marco solo mueve el origen.
    /// </summary>
    private static void SalidaDeLaEsferaDeLaLuna(
        SolarSystem system,
        CelestialBody planet,
        CelestialBody moon)
    {
        double soi = moon.SphereOfInfluence;
        Vec2d position = new(0.95 * soi, 0.0);
        Vec2d velocity = new(1_000.0, 200.0);

        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            moon,
            new OrbitalState(0.0, position, velocity));

        Assert.Equal("Luna", sim.CurrentBody.CodeName);
        Assert.False(
            moon.IsOutsideSphereOfInfluence(position),
            $"salida C-16: la nave tiene que arrancar dentro de la esfera de la Luna: "
            + $"|r| = {position.Magnitude:0.###E+0} m contra {soi:0.###E+0} m");

        // La orbita de rieles del salto, congelada en el estado inicial: es el
        // lado "antes" del cambio de marco. Es la misma conica que el salto
        // propaga hasta el corte.
        ConicOrbit railsBefore = sim.RailsOrbit!;

        sim.Warp.SetIndex(sim.Warp.MaxIndex);
        StepResult step = sim.Advance(JumpSeconds / sim.Warp.Speed);

        Assert.True(
            step.SphereOfInfluenceChanged,
            $"salida C-16: el salto de {JumpSeconds:0} s a warp maximo salio de la esfera de la Luna "
            + $"(SOI {soi:0.###E+0} m) y no publico el cambio de cuerpo; cuerpo actual "
            + $"'{sim.CurrentBody.CodeName}' a {sim.RigidBody.Position.Magnitude:0.###E+0} m del centro");

        Assert.Equal("Planeta", sim.CurrentBody.CodeName);

        // El salto tiene que cortarse en el cruce, no en el extremo: la nave ya
        // esta fuera de la esfera de la Luna cuando el cuerpo cambia.
        Assert.True(
            sim.Time < JumpSeconds,
            $"salida C-16: el salto tiene que cortarse al cruzar la esfera y no en el extremo de "
            + $"{JumpSeconds:0} s; termino en {sim.Time:0.0} s");

        OrbitalState before = railsBefore.StateAt(sim.Time);
        Vec2d absolutePositionBefore = moon.SolarSystemPosition(sim.Time) + before.Position;
        Vec2d absoluteVelocityBefore = moon.SolarSystemVelocity(sim.Time) + before.Velocity;

        Assert.True(
            before.Position.Magnitude >= soi,
            $"salida C-16: al cambiar el cuerpo la nave tiene que estar fuera de la esfera de la Luna: "
            + $"|r| = {before.Position.Magnitude:0.###E+0} m contra {soi:0.###E+0} m");

        Vec2d absolutePositionAfter = planet.SolarSystemPosition(sim.Time) + sim.RigidBody.Position;
        Vec2d absoluteVelocityAfter = planet.SolarSystemVelocity(sim.Time) + sim.RigidBody.Velocity;

        double positionJump = (absolutePositionAfter - absolutePositionBefore).Magnitude;
        double velocityJump = (absoluteVelocityAfter - absoluteVelocityBefore).Magnitude;
        double positionLimit = 1e-12 * sim.RigidBody.Position.Magnitude;
        double velocityLimit = 1e-12 * sim.RigidBody.Velocity.Magnitude;

        Assert.True(
            positionJump <= positionLimit,
            $"salida C-16: el cambio de marco movio la posicion absoluta {positionJump:0.###E+0} m; cota "
            + $"{positionLimit:0.###E+0} m (1e-12 sobre |p_rel| = {sim.RigidBody.Position.Magnitude:0.###E+0} m)");

        Assert.True(
            velocityJump <= velocityLimit,
            $"salida C-16: el cambio de marco movio la velocidad absoluta {velocityJump:0.###E+0} m/s; cota "
            + $"{velocityLimit:0.###E+0} m/s (1e-12 sobre |v_rel| = {sim.RigidBody.Velocity.Magnitude:0.###E+0} m/s)");
    }

    /// <summary>Error relativo entre dos magnitudes del mismo orden.</summary>
    private static double Relativo(double medido, double esperado)
        => System.Math.Abs(medido - esperado) / System.Math.Abs(esperado);
}
