using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la acción de vuelo del globo: la zona de activación que lo desinfla
/// y lo vuelve a inflar, con sus rechazos.
///
/// El globo del núcleo nace inflado y la reserva de gas no cambia al plegarlo:
/// desinflar purga la bolsa y deja el gas para volver a inflarla. Las pruebas
/// fijan las cuatro esquinas de esa regla: sin aire no se infla, en aire sí,
/// un globo inflado se desinfla y un globo agotado no revive.
/// </summary>
public class BalloonActionTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Altura de la prueba: dentro de la atmósfera y lejos del suelo.</summary>
    private const double Height = 500.0;

    /// <summary>Motivo que ve el jugador al intentar inflar en el vacío.</summary>
    private const string VacuumReason = "no se puede inflar el globo en el vacío";

    /// <summary>Motivo que ve el jugador al intentar inflar un globo sin reserva.</summary>
    private const string NoGasReason = "el globo no tiene gas para inflarse";

    /// <summary>Sistema de un cuerpo con atmósfera densa en la superficie.</summary>
    private static SolarSystem SystemWithAir()
    {
        var system = new SolarSystem { Name = "Aire" };
        CelestialBody body = system.Add("Aire", Radius, Gravity);
        body.Atmosphere = new AtmosphereModel
        {
            Height = 30_000.0,
            SurfaceDensity = 0.005,
            Curve = 10.0,
        };
        system.Seal();
        return system;
    }

    /// <summary>Sistema de un cuerpo sin atmósfera, como una luna sin aire.</summary>
    private static SolarSystem SystemWithoutAir()
    {
        var system = new SolarSystem { Name = "Vacio" };
        system.Add("Vacio", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>Nave mínima con globo: un núcleo de sonda y el globo del catálogo.</summary>
    private static Vessel BalloonVessel()
    {
        var vessel = new Vessel("Globo");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("balloon_2x2"), 0, 2);
        return vessel;
    }

    private static PartInstance BalloonOf(Vessel vessel)
        => vessel.Parts.First(part => BalloonRules.IsBalloon(part.Definition));

    /// <summary>Vuelo quieto a una altura dada sobre la superficie del cuerpo.</summary>
    private static FlightSimulator InFlight(SolarSystem system, CelestialBody body, Vessel vessel)
    {
        double surface = system.SurfaceRadiusAt(body, 0.0);
        return new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(surface + Height, 0), Vec2d.Zero));
    }

    /// <summary>Empuje que aporta el globo en el aire del vuelo, en kN.</summary>
    private static double LiftOf(FlightSimulator simulator, PartInstance balloon)
        => BalloonRules.Lift(balloon, simulator.AirDensity, Gravity);

    [Fact]
    public void SinAtmosfera_NoSePuedeInflarElGlobo()
    {
        var system = SystemWithoutAir();
        var body = system.Require("Vacio");
        Vessel vessel = BalloonVessel();
        PartInstance balloon = BalloonOf(vessel);
        var simulator = InFlight(system, body, vessel);

        // El globo nace inflado, así que el camino real es desinflarlo primero:
        // plegado y con la reserva intacta, el jugador intenta volver a inflarlo.
        bool deflated = ActivationZones.TryActivate(vessel, balloon, simulator, out string deflateReason);

        Assert.True(deflated, deflateReason);
        Assert.Empty(deflateReason);
        Assert.False(BalloonRules.IsInflated(balloon));

        bool inflated = ActivationZones.TryActivate(vessel, balloon, simulator, out string reason);

        Assert.False(inflated);
        Assert.Equal(VacuumReason, reason);
        Assert.False(BalloonRules.IsInflated(balloon));
        Assert.True(balloon.Attached);
        Assert.Equal(BalloonRules.InflationSeconds, BalloonRules.RemainingGas(balloon), 9);
    }

    [Fact]
    public void ConAtmosfera_ElGloboSeInflaDesdeLaZonaDeAccion()
    {
        var system = SystemWithAir();
        var body = system.Require("Aire");
        Vessel vessel = BalloonVessel();
        PartInstance balloon = BalloonOf(vessel);
        var simulator = InFlight(system, body, vessel);

        // Se desinfla por la zona, como haría el jugador con el Alt+clic.
        bool deflated = ActivationZones.TryActivate(vessel, balloon, simulator, out string deflateReason);
        Assert.True(deflated, deflateReason);

        double gas = BalloonRules.RemainingGas(balloon);
        Assert.False(BalloonRules.IsInflated(balloon));

        // La zona que ofrece el globo plegado es la de inflar, con su nombre.
        ActivationZone zone = Assert.Single(ActivationZones.Zones(vessel));
        Assert.Same(balloon, zone.Part);
        Assert.Equal(ActivationAction.InflateBalloon, zone.Action);
        Assert.Equal("Inflar globo", zone.Name);

        bool inflated = ActivationZones.TryActivate(vessel, balloon, simulator, out string reason);

        Assert.True(inflated, reason);
        Assert.Empty(reason);
        Assert.True(BalloonRules.IsInflated(balloon));
        Assert.False(balloon.BalloonVented);

        // Inflar no gasta ni repone gas: reabre la misma reserva.
        Assert.Equal(gas, BalloonRules.RemainingGas(balloon), 9);

        // Y vuelve a sustentar en el aire del vuelo.
        Assert.True(LiftOf(simulator, balloon) > 0.0, "el globo reinflado tiene que volver a empujar");
    }

    [Fact]
    public void UnGloboInflado_SePuedeDesinflar()
    {
        var system = SystemWithAir();
        var body = system.Require("Aire");
        Vessel vessel = BalloonVessel();
        PartInstance balloon = BalloonOf(vessel);
        var simulator = InFlight(system, body, vessel);

        Assert.True(BalloonRules.IsInflated(balloon));
        double gas = BalloonRules.RemainingGas(balloon);
        Assert.True(LiftOf(simulator, balloon) > 0.0, "el globo recién construido tiene que sustentar");

        // La zona del globo inflado es la de desinflar, con su nombre.
        ActivationZone zone = Assert.Single(ActivationZones.Zones(vessel));
        Assert.Same(balloon, zone.Part);
        Assert.Equal(ActivationAction.DeflateBalloon, zone.Action);
        Assert.Equal("Desinflar globo", zone.Name);

        bool deflated = ActivationZones.TryActivate(vessel, balloon, simulator, out string reason);

        Assert.True(deflated, reason);
        Assert.Empty(reason);
        Assert.False(BalloonRules.IsInflated(balloon));
        Assert.True(balloon.BalloonVented);

        // Purgar la bolsa no quema el gas y el globo deja de empujar.
        Assert.Equal(gas, BalloonRules.RemainingGas(balloon), 9);
        Assert.Equal(0.0, LiftOf(simulator, balloon), 9);

        // La zona ahora ofrece volver a inflarlo.
        Assert.Equal(ActivationAction.InflateBalloon, Assert.Single(ActivationZones.Zones(vessel)).Action);
    }

    [Fact]
    public void ElGloboAgotado_NoSePuedeInflar()
    {
        var system = SystemWithAir();
        var body = system.Require("Aire");
        Vessel vessel = BalloonVessel();
        PartInstance balloon = BalloonOf(vessel);
        var simulator = InFlight(system, body, vessel);

        // La reserva completa se gastó sustentando: el globo queda plegado y sin gas.
        BalloonRules.Consume(vessel, simulator.AirDensity, Gravity, BalloonRules.InflationSeconds);

        Assert.Equal(0.0, BalloonRules.RemainingGas(balloon), 9);
        Assert.False(BalloonRules.IsInflated(balloon));
        Assert.Equal(ActivationAction.InflateBalloon, Assert.Single(ActivationZones.Zones(vessel)).Action);

        bool inflated = ActivationZones.TryActivate(vessel, balloon, simulator, out string reason);

        Assert.False(inflated);
        Assert.Equal(NoGasReason, reason);

        // El rechazo no toca nada: sigue plegado, sin gas y sin empuje.
        Assert.False(BalloonRules.IsInflated(balloon));
        Assert.Equal(0.0, BalloonRules.RemainingGas(balloon), 9);
        Assert.Equal(0.0, LiftOf(simulator, balloon), 9);
    }
}
