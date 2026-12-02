using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Ancla los tres puntos de la curva <c>drag</c> del paracaídas contra los
/// literales de la referencia original, no contra las constantes de producción.
///
/// Volcado: <c>
/// original (487, 488 y 853) declaran la misma curva: estado 0 = 0, estado 1
/// = 25 y estado 2 = 250. La prueba anterior
/// (<c>ParachuteTests.AlDesplegar_ElParacaidasQuedaAParcial</c>) comparaba
/// contra <see cref="ParachuteRules.PartialAreaFraction"/>, así que cambiar el
/// valor no hacía fallar nada: el número no estaba anclado.
/// </summary>
public class ParachuteCurveTests
{
    /// <summary>Área de la pieza <c>parachute_2x1</c> del catálogo, en m².</summary>
    private const double AreaDeLaPieza = 6.0;

    /// <summary>Altura de prueba dentro de la atmósfera terrestre, en metros.</summary>
    private const double AlturaEnAtmosfera = 5_000.0;

    /// <summary>Altura de prueba por debajo del umbral de apertura total, en metros.</summary>
    private const double AlturaDeAperturaTotal = 400.0;

    /// <summary>Cohete de una etapa con un paracaídas encima de la cápsula.</summary>
    private static Vessel ConParacaidas()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 8);
        vessel.SetEngines(true);
        return vessel;
    }

    /// <summary>
    /// Crea el simulador de una nave en vuelo a una altura sobre la superficie y
    /// con una velocidad dadas.
    /// </summary>
    private static FlightSimulator EnVuelo(
        SolarSystem system,
        CelestialBody body,
        Vessel vessel,
        double alturaSobreLaSuperficie,
        Vec2d velocity)
    {
        double alturaSobreElRadio = system.SurfaceRadiusAt(body, 0.0) - body.Radius + alturaSobreLaSuperficie;
        var position = new Vec2d(body.Radius + alturaSobreElRadio, 0);

        return new FlightSimulator(system, vessel, body, new OrbitalState(0, position, velocity));
    }

    /// <summary>
    /// Estado 0 de la curva: el paracaídas cerrado no aporta área de arrastre.
    /// Volcado <c>
    /// </summary>
    [Fact]
    public void CurvaDeArrastre_Estado0Cerrado_NoAportaArea()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        FlightSimulator sim = EnVuelo(
            system, earth, ConParacaidas(), AlturaEnAtmosfera, new Vec2d(0, -60));

        Assert.True(sim.Vessel.HasUndeployedParachute);

        // Literal de la referencia: el estado 0 vale 0, no una fracción.
        Assert.Equal(0.0, sim.Vessel.DeployedParachuteArea, 12);
        Assert.Equal(0.0, ParachuteRules.EffectiveDeployedArea(sim), 12);
    }

    /// <summary>
    /// Estado 1 de la curva: la media apertura aporta 25 sobre el 250 de la
    /// apertura total. Volcado <c>
    /// punto: 25. Las piezas 487, 488 y 853 comparten este valor.
    /// </summary>
    [Fact]
    public void CurvaDeArrastre_Estado1MediaApertura_Aporta25Sobre250()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        FlightSimulator sim = EnVuelo(
            system, earth, ConParacaidas(), AlturaEnAtmosfera, new Vec2d(0, -60));

        Assert.True(sim.Vessel.TryDeployParachutes(sim, out string reason), reason);
        Assert.Equal(ParachutePhase.Partial, ParachuteRules.PhaseOf(sim));

        // La fracción es el literal de la referencia, no la constante del código.
        Assert.Equal(25.0 / 250.0, ParachuteRules.PartialAreaFraction, 12);
        Assert.Equal(25.0 / 250.0, ParachuteRules.AreaFraction(ParachutePhase.Partial), 12);
        Assert.Equal(AreaDeLaPieza * 25.0 / 250.0, ParachuteRules.EffectiveDeployedArea(sim), 12);
    }

    /// <summary>
    /// Estado 2 de la curva: la apertura total aporta 250 sobre 250, es decir
    /// el área completa de la pieza. Volcado
    /// <c>
    /// </summary>
    [Fact]
    public void CurvaDeArrastre_Estado2AperturaTotal_Aporta250Sobre250()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        FlightSimulator sim = EnVuelo(
            system, earth, ConParacaidas(), AlturaDeAperturaTotal, new Vec2d(0, -60));

        Assert.True(sim.Vessel.TryDeployParachutes(sim, out string reason), reason);
        Assert.Equal(ParachutePhase.Full, ParachuteRules.PhaseOf(sim));

        Assert.Equal(250.0 / 250.0, ParachuteRules.AreaFraction(ParachutePhase.Full), 12);
        Assert.Equal(AreaDeLaPieza * 250.0 / 250.0, ParachuteRules.EffectiveDeployedArea(sim), 12);
    }
}
