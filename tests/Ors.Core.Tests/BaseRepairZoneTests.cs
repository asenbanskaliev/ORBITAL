using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la acción de vuelo de reparación de base (unidad 6 del diseño de
/// bases): la zona que ofrece el módulo de base dispara
/// <see cref="BaseRules.Repair"/> sobre la nave cliente de la flota, y la
/// reparación compite con el reabastecimiento por el mismo toque.
///
/// La regla de convivencia que se fija acá: con una visitante al lado, el
/// módulo ofrece reparar cuando la cliente tiene piezas unidas dañadas y
/// reabastecer cuando no las tiene. Sin visitante sigue ofreciendo el anclaje
/// o el suelte, como antes.
/// </summary>
public class BaseRepairZoneTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Sistema de un cuerpo seco, sin nivel del mar ni relieve.</summary>
    private static SolarSystem DryWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Tierra", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Base de descenso: módulo de base, mando, un tanque lleno y una batería
    /// llena (120 unidades). Es la nave que paga la reparación y la que entrega
    /// el combustible.
    /// </summary>
    private static Vessel BaseVessel()
    {
        var vessel = new Vessel("Base");
        vessel.AddPart(PartCatalog.Require("base_core_2x2"), 0, 0);
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 2);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 2, 0);
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 2, 2);
        return vessel;
    }

    /// <summary>Nave visitante: mando y un tanque, que la prueba daña o vacía.</summary>
    private static Vessel ClientVessel()
    {
        var vessel = new Vessel("Visitante");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 1);
        return vessel;
    }

    /// <summary>
    /// Nave apoyada sobre la superficie del cuerpo en el ángulo pedido. El modo
    /// es un dato del vuelo, no de la regla: así se deja una nave apoyada sin
    /// simular la caída.
    /// </summary>
    private static FlightSimulator LandedAt(
        Vessel vessel,
        SolarSystem system,
        CelestialBody body,
        double angle)
    {
        Vec2d position = Vec2d.FromAngle(angle, system.SurfaceRadiusAt(body, angle));
        var simulator = new FlightSimulator(system, vessel, body, new OrbitalState(0, position, Vec2d.Zero));
        simulator.RestoreState(0, position, Vec2d.Zero, angle, FlightMode.Landed, 0);
        return simulator;
    }

    /// <summary>
    /// Ángulo que deja el centro de masa a <paramref name="meters"/> metros del
    /// centro de la base.
    /// </summary>
    private static double AngleFor(double meters) => meters / Radius;

    /// <summary>Deja el tanque de la nave en la cantidad indicada, en toneladas.</summary>
    private static void FillTank(Vessel vessel, double fuel)
    {
        foreach (var part in vessel.Parts.Where(p => p.Definition.FuelCapacity > 0))
        {
            part.SetAmount(ResourceId.Fuel, fuel);
        }

        vessel.RecalculateMassProperties();
    }

    /// <summary>
    /// Flota de prueba con los vuelos indicados, en el orden dado: es el dato
    /// que la acción usa para elegir a la nave cliente.
    /// </summary>
    private static VesselFleet Fleet(SolarSystem system, params FlightSimulator[] simulators)
    {
        var fleet = new VesselFleet(system);
        foreach (FlightSimulator simulator in simulators)
        {
            fleet.Adopt(simulator);
        }

        return fleet;
    }

    /// <summary>Pieza de la nave con el identificador pedido.</summary>
    private static PartInstance PartOf(Vessel vessel, string id)
        => vessel.Parts.Single(part => part.Definition.Id == id);

    /// <summary>Módulo de base unido de la nave.</summary>
    private static PartInstance BaseModule(Vessel vessel)
        => vessel.Parts.Single(part => BaseRules.IsBaseModule(part.Definition));

    /// <summary>
    /// Base anclada en el ángulo 0 y visitante apoyada a la distancia pedida,
    /// con el tanque lleno y las piezas intactas. Devuelve los dos vuelos.
    /// </summary>
    private static (FlightSimulator Base, FlightSimulator Client) Served(double meters)
    {
        SolarSystem system = DryWorld();
        CelestialBody body = system.Require("Tierra");

        FlightSimulator baseSimulator = LandedAt(BaseVessel(), system, body, 0.0);
        Assert.True(BaseRules.Anchor(baseSimulator).Anchored, "la base de la prueba tiene que anclarse");

        Vessel client = ClientVessel();
        FillTank(client, client.Parts.Sum(part => part.Definition.FuelCapacity));
        FlightSimulator clientSimulator = LandedAt(client, system, body, AngleFor(meters));

        return (baseSimulator, clientSimulator);
    }

    [Fact]
    public void ConUnClienteDanado_LaZonaOfreceReparar()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);
        Vessel baseVessel = baseSimulator.Vessel;
        Vessel client = clientSimulator.Vessel;
        PartInstance module = BaseModule(baseVessel);
        VesselFleet fleet = Fleet(baseSimulator.World, baseSimulator, clientSimulator);

        PartOf(client, "tank_1x2").Integrity = 0.4;

        // Con una pieza unida dañada en la visitante, el servicio que gana el
        // toque es la reparación, no el reabastecimiento.
        ActivationZone zone = ActivationZones.Zones(baseVessel, baseSimulator, fleet)
            .Single(candidate => ReferenceEquals(candidate.Part, module));

        Assert.Equal(ActivationAction.RepairFromBase, zone.Action);
        Assert.Equal("Reparar desde base", zone.Name);

        // El reabastecimiento sigue siendo alcanzable: con el cliente sano, la
        // misma zona ofrece reabastecer.
        PartOf(client, "tank_1x2").Integrity = 1.0;
        Assert.Equal(
            ActivationAction.RefuelFromBase,
            ActivationZones.Zones(baseVessel, baseSimulator, fleet)
                .Single(candidate => ReferenceEquals(candidate.Part, module))
                .Action);
    }

    [Fact]
    public void AlRepararPorLaZona_LaIntegridadSubeYLaBaseGastaBateria()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);
        Vessel baseVessel = baseSimulator.Vessel;
        Vessel client = clientSimulator.Vessel;
        PartInstance module = BaseModule(baseVessel);
        VesselFleet fleet = Fleet(baseSimulator.World, baseSimulator, clientSimulator);

        PartInstance tank = PartOf(client, "tank_1x2");
        tank.Integrity = 0.4;

        double integrityBefore = tank.Integrity;
        Assert.Equal(120.0, baseVessel.PowerStored, 9);

        Assert.True(
            ActivationZones.TryActivate(baseVessel, module, baseSimulator, fleet, out string reason),
            reason);
        Assert.Empty(reason);

        // Un toque es un tramo de servicio de la base: sube la integridad y
        // paga con batería. Números del criterio 4 (10 s = 0.2 y 2 unidades).
        Assert.True(tank.Integrity > integrityBefore);
        Assert.Equal(0.6, tank.Integrity, 9);
        Assert.Equal(118.0, baseVessel.PowerStored, 9);

        // Servir no saca a la base del anclaje ni mueve a la visitante.
        Assert.True(baseVessel.IsAnchored);
        Assert.Equal(FlightMode.Landed, clientSimulator.Mode);

        // El motivo del rechazo de la regla llega tal cual: sin batería, el
        // toque no repara nada y el jugador lee el texto de BaseRules.Repair.
        Assert.Equal(118.0, baseVessel.DrainPower(118.0), 9);

        Assert.False(
            ActivationZones.TryActivate(baseVessel, module, baseSimulator, fleet, out string empty));
        Assert.Equal("la base no tiene energía", empty);
        Assert.Equal(0.6, tank.Integrity, 9);
        Assert.Equal(0.0, baseVessel.PowerStored, 9);
    }

    [Fact]
    public void ConUnClienteSanoYConCombustibleBajo_LaZonaOfreceReabastecer()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);
        Vessel baseVessel = baseSimulator.Vessel;
        Vessel client = clientSimulator.Vessel;
        PartInstance module = BaseModule(baseVessel);
        VesselFleet fleet = Fleet(baseSimulator.World, baseSimulator, clientSimulator);

        FillTank(client, 0.0);
        double capacity = client.Parts.Sum(part => part.Definition.FuelCapacity);

        // Sin piezas dañadas, la zona vuelve a ofrecer el reabastecimiento: la
        // reparación no le roba el toque al servicio que el jugador necesita.
        ActivationZone zone = ActivationZones.Zones(baseVessel, baseSimulator, fleet)
            .Single(candidate => ReferenceEquals(candidate.Part, module));

        Assert.Equal(ActivationAction.RefuelFromBase, zone.Action);
        Assert.Equal("Reabastecer desde base", zone.Name);

        Assert.True(
            ActivationZones.TryActivate(baseVessel, module, baseSimulator, fleet, out string reason),
            reason);
        Assert.Empty(reason);
        Assert.Equal(capacity, client.FuelMass, 9);
    }
}
