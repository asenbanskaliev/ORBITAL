using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la planificacion de captura: que la quema de apuntado suba el
/// periapsis al radio pedido y que la de circularizacion cierre la orbita.
/// </summary>
public class CapturePlannerTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    private static CelestialBody Moon => World.Require("Moon");

    private const double PeriapsisAltitude = 200_000.0;

    /// <summary>Aproximación hiperbólica apuntando al centro de la Luna.</summary>
    private static ConicOrbit ImpactCourse()
    {
        // Casi radial, con solo 16 m/s transversales: el periapsis queda bajo
        // la superficie, como en un Hohmann apuntado al centro.
        return ConicOrbit.TryCreate(
            new OrbitalState(0, new Vec2d(2_000_000, 0), new Vec2d(-300, 16.3)),
            Moon.Mass)!;
    }

    [Fact]
    public void LaAproximacionDirecta_ImpactaContraLaLuna()
    {
        var orbit = ImpactCourse();

        Assert.True(orbit.IsEscaping);
        Assert.True(orbit.Periapsis < Moon.Radius,
            $"periapsis {orbit.Periapsis:0} deberia quedar bajo la superficie {Moon.Radius:0}");
    }

    [Fact]
    public void ElApuntado_SubeElPeriapsisAlRadioPedido()
    {
        var orbit = ImpactCourse();
        double desired = Moon.Radius + PeriapsisAltitude;

        var node = CapturePlanner.PlanPeriapsisTargeting(orbit, now: 0, desiredPeriapsis: desired);

        Assert.NotNull(node);
        Assert.True(node!.ProgradeDeltaV > 0, "hay que acelerar para subir el periapsis");
        Assert.Equal(desired, node.ResultingOrbit!.Periapsis, 0);
    }

    [Fact]
    public void ElApuntado_NoNecesitaMasDeMilMetrosPorSegundo()
    {
        var orbit = ImpactCourse();
        var node = CapturePlanner.PlanPeriapsisTargeting(orbit, 0, Moon.Radius + PeriapsisAltitude);

        Assert.NotNull(node);
        Assert.True(node!.TotalDeltaV < 1000.0, $"delta-v {node.TotalDeltaV:0} m/s");
    }

    [Fact]
    public void SiElPeriapsisYaEsAlto_NoHaceFaltaApuntar()
    {
        var orbit = ImpactCourse();

        // Pedir un periapsis menor que el actual no requiere ninguna maniobra.
        var node = CapturePlanner.PlanPeriapsisTargeting(orbit, 0, orbit.Periapsis * 0.5);

        Assert.Null(node);
    }

    [Fact]
    public void SinDeltaVSuficiente_NoHayPlan()
    {
        var orbit = ImpactCourse();

        var node = CapturePlanner.PlanPeriapsisTargeting(
            orbit,
            0,
            Moon.Radius + PeriapsisAltitude,
            maxDeltaV: 1.0);

        Assert.Null(node);
    }

    [Fact]
    public void LaCircularizacion_CierraLaOrbita()
    {
        var orbit = ImpactCourse();
        var targeting = CapturePlanner.PlanPeriapsisTargeting(orbit, 0, Moon.Radius + PeriapsisAltitude);
        ConicOrbit aimed = targeting!.ResultingOrbit!;

        // La quema de captura se hace en el periapsis, en el futuro.
        var capture = CapturePlanner.PlanCircularization(aimed, now: 0);

        Assert.NotNull(capture);
        Assert.True(capture!.ProgradeDeltaV < 0, "capturar es frenar");
        Assert.NotNull(capture.ResultingOrbit);
        Assert.True(capture.ResultingOrbit!.IsClosed);
    }

    [Fact]
    public void LaOrbitaCircularizada_QuedaEnElPeriapsis()
    {
        var orbit = ImpactCourse();
        var targeting = CapturePlanner.PlanPeriapsisTargeting(orbit, 0, Moon.Radius + PeriapsisAltitude);
        ConicOrbit aimed = targeting!.ResultingOrbit!;
        double periapsis = aimed.Periapsis;

        var capture = CapturePlanner.PlanCircularization(aimed, 0);

        ConicOrbit result = capture!.ResultingOrbit!;
        Assert.Equal(periapsis, result.Periapsis, 0);
        Assert.Equal(periapsis, result.Apoapsis, 0);
        Assert.Equal(0.0, result.Eccentricity, 6);
    }

    [Fact]
    public void UnaOrbitaYaCerrada_NoSeCirculariza()
    {
        var closed = ConicOrbit.Circular(Moon.Radius + 200_000, Moon.Mass);

        Assert.Null(CapturePlanner.PlanCircularization(closed, 0));
    }

    [Fact]
    public void SiElPeriapsisYaPaso_NoHayCaptura()
    {
        var orbit = ImpactCourse();

        // Mucho despues del paso por el periapsis de una hiperbolica.
        var capture = CapturePlanner.PlanCircularization(orbit, orbit.PeriapsisPassageTime + 100_000);

        Assert.Null(capture);
    }
}
