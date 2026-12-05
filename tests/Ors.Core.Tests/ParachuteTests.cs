using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica las reglas de despliegue de paracaídas.
///
/// Antes el despliegue no tenía condiciones: se podía abrir el paracaídas en el
/// vacío, a velocidad supersónica o con la nave ya destruida. Cada caso fija una
/// de las cuatro reglas del modelo.
/// </summary>
public class ParachuteTests
{
    /// <summary>Altura de prueba dentro de la atmósfera terrestre, en metros.</summary>
    private const double AlturaEnAtmosfera = 5_000.0;

    /// <summary>Cohete de una etapa con un paracaídas encima de la cápsula.</summary>
    private static Vessel ConParacaidas()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 8);
        vessel.SetEngines(true);
        return vessel;
    }

    /// <summary>
    /// Crea el simulador de una nave en vuelo a una altura y con una velocidad
    /// dadas sobre el cuerpo indicado.
    /// </summary>
    private static FlightSimulator EnVuelo(
        SolarSystem system,
        CelestialBody body,
        Vessel vessel,
        double altitude,
        Vec2d velocity,
        FlightMode mode = FlightMode.Physics)
    {
        var position = new Vec2d(body.Radius + altitude, 0);
        var sim = new FlightSimulator(system, vessel, body, new OrbitalState(0, position, velocity));

        if (mode != FlightMode.Physics)
        {
            sim.RestoreState(0, position, velocity, 0, mode, 0);
        }

        return sim;
    }

    /// <summary>
    /// Convierte una altura sobre la superficie en la altura sobre el radio
    /// nominal que recibe <see cref="EnVuelo"/>. El simulador mide la altura
    /// contra el terreno (o el mar, si lo hay), no contra el radio del cuerpo.
    /// </summary>
    private static double AlturaSobreElRadio(SolarSystem system, CelestialBody body, double altura)
        => system.SurfaceRadiusAt(body, 0.0) - body.Radius + altura;

    /// <summary>
    /// Crea el mismo vuelo que el resto de la prueba —misma nave, mismo cuerpo,
    /// misma altitud y misma dirección de descenso— a la velocidad relativa al
    /// aire indicada.
    ///
    /// La atmósfera gira con el cuerpo, así que la velocidad del cuerpo rígido
    /// no es la que evalúa la regla: se le descuenta el viento para que la
    /// velocidad relativa sea exactamente la pedida y el borde quede medido en
    /// la unidad de la regla.
    /// </summary>
    private static FlightSimulator DescendiendoARelativa(
        SolarSystem system,
        CelestialBody body,
        double alturaSobreElRadio,
        double relativa)
    {
        var position = new Vec2d(body.Radius + alturaSobreElRadio, 0);
        double angular = System.Math.Tau / body.RotationPeriod;
        var viento = new Vec2d(-angular * position.Y, angular * position.X);

        return EnVuelo(system, body, ConParacaidas(), alturaSobreElRadio, new Vec2d(0, viento.Y - relativa));
    }

    [Fact]
    public void NaveAmerizada_NoAbreParacaidasAunqueSeMuevaRespectoAlAire()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var sim = EnVuelo(system, earth, ConParacaidas(), AlturaEnAtmosfera,
            new Vec2d(0, -60), FlightMode.Splashed);
        Assert.False(ParachuteRules.CanDeploy(sim).CanDeploy);
        Assert.Contains("amerizado", ParachuteRules.CanDeploy(sim).Reason);
        Assert.False(sim.Vessel.TryDeployParachutes(sim, out _));
        Assert.Equal(0d, sim.Vessel.DeployedParachuteArea);
    }

    [Fact]
    public void SinAtmosfera_NoDespliega()
    {
        var system = DefaultSolarSystem.Create();
        var moon = system.Require("Moon");
        var sim = EnVuelo(system, moon, ConParacaidas(), AlturaEnAtmosfera, new Vec2d(0, -60));

        ParachuteCheck check = ParachuteRules.CanDeploy(sim);

        Assert.False(check.CanDeploy);
        Assert.Contains("atmósfera", check.Reason);
        Assert.False(sim.Vessel.TryDeployParachutes(sim, out _));
        Assert.Equal(0.0, sim.Vessel.DeployedParachuteArea);
    }

    [Fact]
    public void FueraDeLaAtmosfera_NoDespliega()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var sim = EnVuelo(system, earth, ConParacaidas(), 40_000, new Vec2d(0, -60));

        Assert.False(ParachuteRules.CanDeploy(sim).CanDeploy);
        Assert.False(sim.Vessel.TryDeployParachutes(sim, out string reason));
        Assert.NotEmpty(reason);
        Assert.Equal(0.0, sim.Vessel.DeployedParachuteArea);
    }

    [Fact]
    public void DescendiendoDentroDeLaAtmosfera_Despliega()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var sim = EnVuelo(system, earth, ConParacaidas(), AlturaEnAtmosfera, new Vec2d(0, -60));

        Assert.True(ParachuteRules.CanDeploy(sim).CanDeploy);
        Assert.True(sim.Vessel.TryDeployParachutes(sim, out string reason));
        Assert.Empty(reason);
        Assert.True(sim.Vessel.DeployedParachuteArea > 0);
    }

    [Fact]
    public void AVelocidadExcesiva_NoDespliega()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var sim = EnVuelo(system, earth, ConParacaidas(), AlturaEnAtmosfera, new Vec2d(0, -900));

        ParachuteCheck check = ParachuteRules.CanDeploy(sim);

        Assert.False(check.CanDeploy);
        Assert.Contains("velocidad", check.Reason);
        Assert.False(sim.Vessel.TryDeployParachutes(sim, out _));
        Assert.Equal(0.0, sim.Vessel.DeployedParachuteArea);
    }

    /// <summary>
    /// El umbral de velocidad de despliegue tiene el borde cerca de 250 m/s
    /// relativos al aire (ParachuteRules.MaxDeploySpeed): el mismo escenario
    /// —misma nave, mismo cuerpo, misma altitud y mismo descenso— despliega a
    /// 240 m/s y rechaza a 260 m/s.
    ///
    /// 240 y 260 solos no alcanzan: subir el umbral a 251 mantendría las dos
    /// mitades verdes. Por eso la prueba también muerde el borde fino: a 249,9
    /// m/s despliega y a 250,1 m/s no, lo que fija el umbral con una tolerancia
    /// de 0,1 m/s sin repetir el literal del código.
    /// </summary>
    [Fact]
    public void VelocidadMaximaDeDespliegue_EstaEnElBordeDeDoscientosCincuenta()
    {
        var system = DefaultSolarSystem.Create();
        var mars = system.Require("Mars");
        const double altitud = 1_000.0;
        double altura = AlturaSobreElRadio(system, mars, altitud);

        // Por debajo del umbral despliega y el despliegue sí toca la nave.
        var lenta = DescendiendoARelativa(system, mars, altura, 240.0);
        Assert.True(
            ParachuteRules.CanDeploy(lenta).CanDeploy,
            "a 240 m/s relativos al aire el paracaídas tiene que desplegar");
        Assert.True(lenta.Vessel.TryDeployParachutes(lenta, out string reason), reason);
        Assert.True(lenta.Vessel.DeployedParachuteArea > 0);

        // Por encima del umbral rechaza, y el rechazo no toca el estado: la
        // pieza sigue disponible y cerrada.
        var rapida = DescendiendoARelativa(system, mars, altura, 260.0);
        ParachuteCheck check = ParachuteRules.CanDeploy(rapida);
        Assert.False(check.CanDeploy, "a 260 m/s relativos al aire el paracaídas no puede desplegar");
        Assert.Contains("velocidad", check.Reason);
        Assert.False(rapida.Vessel.TryDeployParachutes(rapida, out _));
        Assert.True(rapida.Vessel.HasUndeployedParachute);
        Assert.Equal(0.0, rapida.Vessel.DeployedParachuteArea);

        // El borde fino, en el mismo escenario: 249,9 m/s todavía es válido y
        // 250,1 m/s ya no. Sin estas dos mitades, correr el umbral uno o dos
        // m/s hacia arriba no rompe la prueba.
        var justo = DescendiendoARelativa(system, mars, altura, 249.9);
        Assert.True(
            ParachuteRules.CanDeploy(justo).CanDeploy,
            "a 249,9 m/s relativos al aire el borde todavía permite desplegar");

        var pasado = DescendiendoARelativa(system, mars, altura, 250.1);
        Assert.False(
            ParachuteRules.CanDeploy(pasado).CanDeploy,
            "a 250,1 m/s relativos al aire el borde ya rechaza");
    }

    [Fact]
    public void SinParacaidasABordo_NoDespliega()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var sim = EnVuelo(system, earth, TestVessels.SingleStage(), AlturaEnAtmosfera, new Vec2d(0, -60));

        ParachuteCheck check = ParachuteRules.CanDeploy(sim);

        Assert.False(check.CanDeploy);
        Assert.Contains("paracaídas", check.Reason);
        Assert.False(sim.Vessel.HasUndeployedParachute);
        Assert.False(sim.Vessel.TryDeployParachutes(sim, out _));
    }

    [Fact]
    public void NaveDestruida_NoDespliegaNiCambiaElEstado()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var sim = EnVuelo(
            system, earth, ConParacaidas(), AlturaEnAtmosfera, new Vec2d(0, -60), FlightMode.Destroyed);

        ParachuteCheck check = ParachuteRules.CanDeploy(sim);

        Assert.False(check.CanDeploy);
        Assert.Contains("destruida", check.Reason);
        Assert.False(sim.Vessel.TryDeployParachutes(sim, out _));

        // El rechazo no toca la nave: el paracaídas sigue disponible y cerrado.
        Assert.True(sim.Vessel.HasUndeployedParachute);
        Assert.Equal(0.0, sim.Vessel.DeployedParachuteArea);
    }

    [Fact]
    public void NaveApoyadaEnElSuelo_NoDespliega()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var sim = EnVuelo(
            system, earth, ConParacaidas(), 0.0, Vec2d.Zero, FlightMode.Landed);

        ParachuteCheck check = ParachuteRules.CanDeploy(sim);

        Assert.False(check.CanDeploy);
        Assert.Contains("suelo", check.Reason);
        Assert.False(sim.Vessel.TryDeployParachutes(sim, out _));
        Assert.Equal(0.0, sim.Vessel.DeployedParachuteArea);
    }

    [Fact]
    public void TrasDesplegar_ElAreaYAumentaElArrastre()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var sim = EnVuelo(system, earth, ConParacaidas(), AlturaEnAtmosfera, new Vec2d(0, -60));

        Assert.True(sim.Vessel.TryDeployParachutes(sim, out _));
        Assert.True(sim.Vessel.DeployedParachuteArea > 0);

        var airVelocity = new Vec2d(0, -60);
        double density = sim.AirDensity;
        double multiplier = earth.Atmosphere!.ParachuteMultiplier;

        double conParacaidas = DragModel
            .Compute(airVelocity, density, sim.Vessel.DragArea, sim.Vessel.DeployedParachuteArea, multiplier)
            .Force.Magnitude;
        double sinParacaidas = DragModel
            .Compute(airVelocity, density, sim.Vessel.DragArea, 0, multiplier)
            .Force.Magnitude;

        Assert.True(density > ParachuteRules.MinDensity);
        Assert.True(
            conParacaidas > sinParacaidas,
            $"con paracaídas {conParacaidas:0} N no supera a sin paracaídas {sinParacaidas:0} N");
    }

    [Fact]
    public void ParacaidasYaDesplegado_NoQuedaPendiente()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var sim = EnVuelo(system, earth, ConParacaidas(), AlturaEnAtmosfera, new Vec2d(0, -60));

        Assert.True(sim.Vessel.HasUndeployedParachute);
        Assert.True(sim.Vessel.TryDeployParachutes(sim, out _));
        Assert.False(sim.Vessel.HasUndeployedParachute);

        ParachuteCheck check = ParachuteRules.CanDeploy(sim);

        Assert.False(check.CanDeploy);
        Assert.Contains("paracaídas", check.Reason);
        Assert.False(sim.Vessel.TryDeployParachutes(sim, out _));
    }

    /// <summary>
    /// Al desplegar por encima del umbral el paracaídas queda a media apertura:
    /// la fase parcial aporta sólo una fracción del área de la pieza.
    /// </summary>
    [Fact]
    public void AlDesplegar_ElParacaidasQuedaAParcial()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var sim = EnVuelo(system, earth, ConParacaidas(), AlturaEnAtmosfera, new Vec2d(0, -60));

        double umbral = ParachuteRules.FullOpenAltitude(
            ParachuteRules.MaxDeployHeight, earth.Atmosphere!.ParachuteMultiplier);

        Assert.True(
            sim.Altitude > umbral,
            $"la altura {sim.Altitude:0} m debería superar el umbral de apertura total {umbral:0} m");

        Assert.True(sim.Vessel.TryDeployParachutes(sim, out string reason), reason);

        Assert.Equal(ParachutePhase.Partial, ParachuteRules.PhaseOf(sim));

        // El área efectiva es la de la pieza multiplicada por la fracción de la
        // media apertura, no el área completa.
        double areaCompleta = sim.Vessel.DeployedParachuteArea;
        Assert.True(areaCompleta > 0);
        Assert.Equal(
            areaCompleta * ParachuteRules.PartialAreaFraction,
            ParachuteRules.EffectiveDeployedArea(sim),
            6);
        Assert.True(ParachuteRules.EffectiveDeployedArea(sim) < areaCompleta);
    }

    /// <summary>
    /// Por debajo del 20 % de la altura máxima de despliegue el paracaídas pasa
    /// a apertura total y aporta el área completa. El límite es estricto: justo
    /// en el 20 % todavía es media apertura.
    /// </summary>
    [Fact]
    public void PorDebajoDelVeintePorCiento_PasaATotal()
    {
        var system = DefaultSolarSystem.Create();
        var mars = system.Require("Mars");

        double umbral = ParachuteRules.FullOpenAltitude(
            ParachuteRules.MaxDeployHeight, mars.Atmosphere!.ParachuteMultiplier);
        Assert.Equal(
            ParachuteRules.MaxDeployHeight * ParachuteRules.FullOpenHeightFraction
                * mars.Atmosphere!.ParachuteMultiplier,
            umbral,
            9);

        var debajo = EnVuelo(
            system, mars, ConParacaidas(), AlturaSobreElRadio(system, mars, umbral - 1), new Vec2d(0, -30));
        Assert.True(debajo.Vessel.TryDeployParachutes(debajo, out string reason), reason);
        Assert.True(debajo.Altitude < umbral, $"altura {debajo.Altitude:0} m, umbral {umbral:0} m");
        Assert.Equal(ParachutePhase.Full, ParachuteRules.PhaseOf(debajo));
        Assert.Equal(
            debajo.Vessel.DeployedParachuteArea,
            ParachuteRules.EffectiveDeployedArea(debajo),
            6);

        // El límite es estricto: justo en el 20 % todavía queda a media apertura.
        // Las dos llamadas llevan el multiplicador del cuerpo: sin él se mide la
        // regla de un cuerpo con atmósfera normal, que no es la de Marte.
        Assert.Equal(
            ParachutePhase.Partial,
            ParachuteRules.PhaseAt(umbral, ParachuteRules.MaxDeployHeight, mars.Atmosphere!.ParachuteMultiplier));
        Assert.Equal(
            ParachutePhase.Full,
            ParachuteRules.PhaseAt(umbral - 1e-9, ParachuteRules.MaxDeployHeight, mars.Atmosphere!.ParachuteMultiplier));

        // Y por encima del umbral la nave, ya desplegada, sigue a media apertura.
        var encima = EnVuelo(
            system, mars, ConParacaidas(), AlturaSobreElRadio(system, mars, umbral + 1), new Vec2d(0, -30));
        Assert.True(encima.Vessel.TryDeployParachutes(encima, out reason), reason);
        Assert.True(encima.Altitude > umbral, $"altura {encima.Altitude:0} m, umbral {umbral:0} m");
        Assert.Equal(ParachutePhase.Partial, ParachuteRules.PhaseOf(encima));
    }

    /// <summary>
    /// La velocidad mínima de despliegue relativa al aire es 3 m/s: una nave
    /// casi quieta no abre el paracaídas y el rechazo no toca el estado.
    /// </summary>
    [Fact]
    public void PorDebajoDeLaVelocidadMinima_NoSeDespliega()
    {
        var system = DefaultSolarSystem.Create();
        var mars = system.Require("Mars");
        const double altitud = 1_000.0;

        // Una nave quieta sobre la superficie ya tiene la velocidad del viento
        // porque la atmósfera gira con el cuerpo; se parte de esa velocidad y
        // se le resta 2 m/s para quedar por debajo del mínimo.
        double radio = AlturaSobreElRadio(system, mars, altitud);
        double angular = System.Math.Tau / mars.RotationPeriod;
        var viento = new Vec2d(0, angular * (mars.Radius + radio));
        var casiQuieta = new Vec2d(viento.X, viento.Y - 2);
        var sim = EnVuelo(system, mars, ConParacaidas(), radio, casiQuieta);

        ParachuteCheck check = ParachuteRules.CanDeploy(sim);

        Assert.False(check.CanDeploy);
        Assert.Contains("mínimo", check.Reason);
        Assert.False(sim.Vessel.TryDeployParachutes(sim, out _));

        // El rechazo no toca la nave: el paracaídas sigue disponible y cerrado.
        Assert.True(sim.Vessel.HasUndeployedParachute);
        Assert.Equal(0.0, sim.Vessel.DeployedParachuteArea);

        // El mismo escenario a 30 m/s relativos al aire sí despliega: el rechazo
        // de arriba viene del mínimo de velocidad y no de otra condición.
        var descendiendo = new Vec2d(viento.X, viento.Y - 30);
        var ligero = EnVuelo(system, mars, ConParacaidas(), radio, descendiendo);
        Assert.True(ParachuteRules.CanDeploy(ligero).CanDeploy);
    }

    /// <summary>
    /// El despliegue directo no valida nada y tiene que seguir funcionando: es
    /// el camino que usan las pruebas y las herramientas que ya lo llamaban.
    /// </summary>
    [Fact]
    public void DeployParachutes_SinReglas_DespliegaIgual()
    {
        var system = DefaultSolarSystem.Create();
        var moon = system.Require("Moon");
        var sim = EnVuelo(system, moon, ConParacaidas(), AlturaEnAtmosfera, new Vec2d(0, -60));

        Assert.False(ParachuteRules.CanDeploy(sim).CanDeploy);

        sim.Vessel.DeployParachutes();

        Assert.True(sim.Vessel.DeployedParachuteArea > 0);
    }
}
