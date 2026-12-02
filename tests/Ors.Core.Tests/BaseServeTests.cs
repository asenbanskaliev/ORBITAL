using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el servicio por cercanía de una base (unidad 5 del diseño de
/// bases): <see cref="BaseRules.CanServe"/> exige una base anclada, la misma
/// nave visitante apoyada en el mismo cuerpo y a menos de
/// <see cref="BaseRules.MaxServiceDistance"/> metros, y
/// <see cref="BaseRules.Refuel"/> mueve combustible de la base al cliente con
/// la primitiva <see cref="DockedTransfer.Move"/>.
///
/// El servicio no es un atraque: dos naves apoyadas y derechas nunca cumplen
/// las condiciones de <see cref="DockingRules"/>, así que la cercanía tiene su
/// propia regla y su propio motivo.
/// </summary>
public class BaseServeTests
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
    /// Base de descenso: módulo de base, mando y un tanque lleno (las piezas
    /// arrancan a capacidad). Es la nave que da servicio.
    /// </summary>
    private static Vessel BaseVessel()
    {
        var vessel = new Vessel("Base");
        vessel.AddPart(PartCatalog.Require("base_core_2x2"), 0, 0);
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 2);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 2, 0);
        return vessel;
    }

    /// <summary>Nave visitante: mando y un tanque, que la prueba deja vacío.</summary>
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
    /// centro de la base. Con las dos naves apoyadas al mismo radio, la
    /// separación es puramente horizontal y la cuerda coincide con la distancia
    /// sobre el suelo.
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
    /// Flota de prueba con los vuelos indicados, en el orden dado. La flota es
    /// el único sitio del núcleo que conoce a la base y a la visitante a la vez,
    /// así que es el dato que la acción de reabastecer necesita para elegir al
    /// cliente.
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

    /// <summary>Módulo de base unido de la nave.</summary>
    private static PartInstance BaseModule(Vessel vessel)
        => vessel.Parts.Single(part => BaseRules.IsBaseModule(part.Definition));

    /// <summary>
    /// Base anclada en el ángulo 0 y visitante apoyada a la distancia pedida,
    /// con el tanque vacío. Devuelve los dos vuelos y el cuerpo compartido.
    /// </summary>
    private static (FlightSimulator Base, FlightSimulator Client) Served(double meters)
    {
        SolarSystem system = DryWorld();
        CelestialBody body = system.Require("Tierra");

        FlightSimulator baseSimulator = LandedAt(BaseVessel(), system, body, 0.0);
        Assert.True(BaseRules.Anchor(baseSimulator).Anchored, "la base de la prueba tiene que anclarse");

        Vessel client = ClientVessel();
        FillTank(client, 0.0);
        FlightSimulator clientSimulator = LandedAt(client, system, body, AngleFor(meters));

        return (baseSimulator, clientSimulator);
    }

    [Fact]
    public void SinAnclar_LaBaseNoDaServicio()
    {
        SolarSystem system = DryWorld();
        CelestialBody body = system.Require("Tierra");

        // Base apoyada con todo lo que hace falta para anclarse, pero sin anclar.
        FlightSimulator baseSimulator = LandedAt(BaseVessel(), system, body, 0.0);
        Vessel client = ClientVessel();
        FillTank(client, 0.0);
        FlightSimulator clientSimulator = LandedAt(client, system, body, AngleFor(3.0));

        Assert.False(BaseRules.CanServe(baseSimulator, clientSimulator, out string reason));
        Assert.Equal("la base no está anclada", reason);

        double baseFuelBefore = baseSimulator.Vessel.FuelMass;

        TransferResult result = BaseRules.Refuel(baseSimulator, clientSimulator, 1.0);

        Assert.Equal(0.0, result.Moved, 9);
        Assert.Equal("la base no está anclada", result.Rejection);
        Assert.Equal(baseFuelBefore, baseSimulator.Vessel.FuelMass, 9);
        Assert.Equal(0.0, client.FuelMass, 9);
    }

    [Fact]
    public void ConBaseAncladaYCercana_SeReabasteceElCliente()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);

        Assert.True(BaseRules.CanServe(baseSimulator, clientSimulator, out string reason), reason);
        Assert.Empty(reason);

        Vessel baseVessel = baseSimulator.Vessel;
        Vessel client = clientSimulator.Vessel;

        double baseFuelBefore = baseVessel.FuelMass;
        double baseMassBefore = baseVessel.TotalMass;
        double clientMassBefore = client.TotalMass;

        TransferResult result = BaseRules.Refuel(baseSimulator, clientSimulator, 1.0);

        Assert.True(result.Moved > 0, result.Rejection);
        Assert.Equal(1.0, result.Moved, 9);
        Assert.Null(result.Rejection);

        // Conservación exacta: lo que pierde la base lo gana la visitante.
        Assert.Equal(baseFuelBefore - result.Moved, baseVessel.FuelMass, 9);
        Assert.Equal(result.Moved, client.FuelMass, 9);
        Assert.Equal(baseMassBefore - result.Moved, baseVessel.TotalMass, 9);
        Assert.Equal(clientMassBefore + result.Moved, client.TotalMass, 9);
        Assert.Equal(
            baseMassBefore + clientMassBefore,
            baseVessel.TotalMass + client.TotalMass,
            9);

        // La masa cacheada de las dos naves se recalcula: una copia la rehace
        // desde las piezas y tiene que coincidir con el valor que quedó.
        Vessel freshBase = baseVessel.Clone("Base copia");
        Vessel freshClient = client.Clone("Visitante copia");

        Assert.Equal(freshBase.CenterOfMass.X, baseVessel.CenterOfMass.X, 12);
        Assert.Equal(freshBase.CenterOfMass.Y, baseVessel.CenterOfMass.Y, 12);
        Assert.Equal(freshBase.Inertia, baseVessel.Inertia, 12);
        Assert.Equal(freshClient.CenterOfMass.X, client.CenterOfMass.X, 12);
        Assert.Equal(freshClient.CenterOfMass.Y, client.CenterOfMass.Y, 12);
        Assert.Equal(freshClient.Inertia, client.Inertia, 12);

        // Servir no toca el anclaje: la base sigue siendo base.
        Assert.True(baseVessel.IsAnchored);
    }

    [Fact]
    public void ConElTanqueCasiLleno_ElReabastecimientoSeRecortaAlHueco()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);

        Assert.True(BaseRules.CanServe(baseSimulator, clientSimulator, out string service), service);

        Vessel baseVessel = baseSimulator.Vessel;
        Vessel client = clientSimulator.Vessel;

        // La visitante llega con el tanque casi lleno: en un tanque de 4.5 t
        // queda un hueco de 0.1 t. La base, en cambio, tiene combustible de
        // sobra.
        PartInstance clientTank = client.Parts.Single(part => part.Definition.Id == "tank_1x2");
        double capacity = clientTank.Definition.FuelCapacity;
        const double Hole = 0.1;
        FillTank(client, capacity - Hole);

        double baseFuelBefore = baseVessel.FuelMass;
        Assert.Equal(capacity - Hole, client.FuelMass, 9);

        // Se piden 1 t, más de lo que cabe en el destino.
        TransferResult result = BaseRules.Refuel(baseSimulator, clientSimulator, 1.0);

        // El servicio se recorta al hueco: no se mueve lo pedido, se mueve lo
        // que entra.
        Assert.Null(result.Rejection);
        Assert.Equal(Hole, result.Moved, 9);
        Assert.Equal(capacity, client.FuelMass, 9);
        Assert.Equal(baseFuelBefore - Hole, baseVessel.FuelMass, 9);

        // Ningún tanque queda por encima de su capacidad ni con combustible
        // negativo, y la base conserva lo que no se transfirió.
        Assert.All(
            client.Parts,
            part => Assert.True(part.Fuel <= part.Definition.FuelCapacity + 1e-9));
        Assert.All(client.Parts, part => Assert.True(part.Fuel >= 0.0));
        Assert.All(baseVessel.Parts, part => Assert.True(part.Fuel >= 0.0));
        Assert.True(baseVessel.FuelMass > result.Moved);
    }

    [Fact]
    public void FueraDeAlcance_NoSeReabastece()
    {
        var (baseSimulator, clientSimulator) = Served(6.0);

        Assert.False(BaseRules.CanServe(baseSimulator, clientSimulator, out string reason));
        Assert.Equal("está a 6.0 m y el máximo es 5 m", reason);

        double baseFuelBefore = baseSimulator.Vessel.FuelMass;

        TransferResult result = BaseRules.Refuel(baseSimulator, clientSimulator, 1.0);

        Assert.Equal(0.0, result.Moved, 9);
        Assert.Equal("está a 6.0 m y el máximo es 5 m", result.Rejection);
        Assert.Equal(baseFuelBefore, baseSimulator.Vessel.FuelMass, 9);
        Assert.Equal(0.0, clientSimulator.Vessel.FuelMass, 9);
    }

    [Fact]
    public void LaZonaOfreceReabastecerConBaseAncladaYCercana()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);
        Vessel baseVessel = baseSimulator.Vessel;
        Vessel client = clientSimulator.Vessel;
        PartInstance module = BaseModule(baseVessel);
        VesselFleet fleet = Fleet(baseSimulator.World, baseSimulator, clientSimulator);

        // La zona del módulo de base, con la flota a la vista, ofrece el
        // servicio en lugar del suelte: es lo que el jugador viene a hacer con
        // una base que tiene una visitante al lado.
        ActivationZone zone = ActivationZones.Zones(baseVessel, baseSimulator, fleet)
            .Single(candidate => ReferenceEquals(candidate.Part, module));

        Assert.Equal(ActivationAction.RefuelFromBase, zone.Action);
        Assert.Equal("Reabastecer desde base", zone.Name);

        double capacity = client.Parts.Sum(part => part.Definition.FuelCapacity);
        double baseFuelBefore = baseVessel.FuelMass;

        Assert.True(
            ActivationZones.TryActivate(baseVessel, module, baseSimulator, fleet, out string reason),
            reason);
        Assert.Empty(reason);

        // La acción pide toda la capacidad de la visitante: el tanque queda
        // lleno y lo que pierde la base es exactamente lo que gana la visitante.
        Assert.Equal(capacity, client.FuelMass, 9);
        Assert.Equal(baseFuelBefore - capacity, baseVessel.FuelMass, 9);
        Assert.Equal(baseFuelBefore, baseVessel.FuelMass + client.FuelMass, 9);

        // Servir no toca el anclaje: la base sigue siendo base y sigue
        // ofreciendo el servicio mientras haya una visitante apoyada al lado.
        Assert.True(baseVessel.IsAnchored);
        Assert.Equal(
            ActivationAction.RefuelFromBase,
            ActivationZones.Zones(baseVessel, baseSimulator, fleet)
                .Single(candidate => ReferenceEquals(candidate.Part, module))
                .Action);

        // Con la base vacía, el siguiente toque devuelve el motivo de la
        // primitiva en lugar de un silencio, y no mueve nada.
        Assert.False(
            ActivationZones.TryActivate(baseVessel, module, baseSimulator, fleet, out string empty));
        Assert.Equal("la nave de origen no tiene ese recurso", empty);
        Assert.Equal(capacity, client.FuelMass, 9);
        Assert.Equal(baseFuelBefore - capacity, baseVessel.FuelMass, 9);
    }

    [Fact]
    public void ConLaVisitanteFueraDeAlcance_LaZonaVuelveAOfrecerSoltar()
    {
        var (baseSimulator, clientSimulator) = Served(6.0);
        Vessel baseVessel = baseSimulator.Vessel;
        Vessel client = clientSimulator.Vessel;
        PartInstance module = BaseModule(baseVessel);
        VesselFleet fleet = Fleet(baseSimulator.World, baseSimulator, clientSimulator);

        // La visitante existe y está en el mismo cuerpo, pero a 6 m: CanServe la
        // rechaza. El módulo no puede secuestrar el toque con un servicio que no
        // va a ocurrir, así que vuelve a ofrecer la salida del anclaje.
        Assert.False(BaseRules.CanServe(baseSimulator, clientSimulator, out string serviceReason));
        Assert.Equal("está a 6.0 m y el máximo es 5 m", serviceReason);

        ActivationZone zone = ActivationZones.Zones(baseVessel, baseSimulator, fleet)
            .Single(candidate => ReferenceEquals(candidate.Part, module));

        Assert.Equal(ActivationAction.ReleaseBase, zone.Action);
        Assert.Equal("Soltar base", zone.Name);

        double baseFuelBefore = baseVessel.FuelMass;

        Assert.True(
            ActivationZones.TryActivate(baseVessel, module, baseSimulator, fleet, out string reason),
            reason);
        Assert.Empty(reason);

        // Soltar es la acción ofrecida: la base deja de serlo y ningún tanque se
        // movió, ni el de la base ni el de la visitante fuera de alcance.
        Assert.False(baseVessel.IsAnchored);
        Assert.Equal(baseFuelBefore, baseVessel.FuelMass, 9);
        Assert.Equal(0.0, client.FuelMass, 9);
    }

    [Fact]
    public void ConLaVisitanteEnOtroCuerpo_LaZonaVuelveAOfrecerSoltar()
    {
        var system = new SolarSystem { Name = "Prueba" };
        CelestialBody tierra = system.Add("Tierra", Radius, Gravity);
        CelestialBody luna = system.Add("Luna", Radius, Gravity);
        luna.Parent = tierra;
        system.Seal();

        FlightSimulator baseSimulator = LandedAt(BaseVessel(), system, tierra, 0.0);
        Assert.True(BaseRules.Anchor(baseSimulator).Anchored, "la base de la prueba tiene que anclarse");

        Vessel client = ClientVessel();
        FillTank(client, 0.0);
        FlightSimulator clientSimulator = LandedAt(client, system, luna, 0.0);

        Vessel baseVessel = baseSimulator.Vessel;
        PartInstance module = BaseModule(baseVessel);
        VesselFleet fleet = Fleet(system, baseSimulator, clientSimulator);

        Assert.False(BaseRules.CanServe(baseSimulator, clientSimulator, out string serviceReason));
        Assert.Equal("la nave visitante está en otro cuerpo", serviceReason);

        ActivationZone zone = ActivationZones.Zones(baseVessel, baseSimulator, fleet)
            .Single(candidate => ReferenceEquals(candidate.Part, module));

        Assert.Equal(ActivationAction.ReleaseBase, zone.Action);
        Assert.Equal("Soltar base", zone.Name);

        double baseFuelBefore = baseVessel.FuelMass;

        Assert.True(
            ActivationZones.TryActivate(baseVessel, module, baseSimulator, fleet, out string reason),
            reason);
        Assert.Empty(reason);
        Assert.False(baseVessel.IsAnchored);
        Assert.Equal(baseFuelBefore, baseVessel.FuelMass, 9);
        Assert.Equal(0.0, client.FuelMass, 9);
    }

    [Fact]
    public void ConLaVisitanteEnAlcance_LaZonaOfreceServicio()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);
        Vessel baseVessel = baseSimulator.Vessel;
        Vessel client = clientSimulator.Vessel;
        PartInstance module = BaseModule(baseVessel);
        VesselFleet fleet = Fleet(baseSimulator.World, baseSimulator, clientSimulator);

        Assert.True(BaseRules.CanServe(baseSimulator, clientSimulator, out string reason), reason);

        ActivationZone zone = ActivationZones.Zones(baseVessel, baseSimulator, fleet)
            .Single(candidate => ReferenceEquals(candidate.Part, module));

        Assert.Equal(ActivationAction.RefuelFromBase, zone.Action);
        Assert.Equal("Reabastecer desde base", zone.Name);

        // La prioridad sigue igual: una visitante con piezas dañadas recibe la
        // reparación en el mismo toque; sana, la zona vuelve a ofrecer el
        // reabastecimiento.
        PartInstance tank = client.Parts.Single(part => part.Definition.Id == "tank_1x2");
        tank.Integrity = 0.4;

        Assert.Equal(
            ActivationAction.RepairFromBase,
            ActivationZones.Zones(baseVessel, baseSimulator, fleet)
                .Single(candidate => ReferenceEquals(candidate.Part, module))
                .Action);

        tank.Integrity = 1.0;

        double capacity = client.Parts.Sum(part => part.Definition.FuelCapacity);
        double baseFuelBefore = baseVessel.FuelMass;

        Assert.True(
            ActivationZones.TryActivate(baseVessel, module, baseSimulator, fleet, out string activation),
            activation);
        Assert.Empty(activation);
        Assert.Equal(capacity, client.FuelMass, 9);
        Assert.Equal(baseFuelBefore - capacity, baseVessel.FuelMass, 9);
        Assert.True(baseVessel.IsAnchored);
    }

    /// <summary>
    /// Con dos candidatas la zona tiene que elegir, y elige la servible.
    ///
    /// La visitante que compite en contra es la más cercana (2 m) pero no
    /// servible (en vuelo); la que recibe el servicio está más lejos (3 m) y sí
    /// es servible (apoyada, mismo cuerpo, dentro del alcance). Con una sola
    /// visitante las tres preferencias de <c>ServableVisitor</c> devuelven la
    /// misma nave, así que la preferencia no tiene con qué compararse: el
    /// competidor no servible es lo que le da dientes a la aserción.
    ///
    /// La otra mitad de la regla —anclada sin ninguna visitante servible, la
    /// zona vuelve a «Soltar base»— la fijan
    /// <see cref="ConLaVisitanteFueraDeAlcance_LaZonaVuelveAOfrecerSoltar"/> y
    /// <see cref="ConLaVisitanteEnOtroCuerpo_LaZonaVuelveAOfrecerSoltar"/>; acá
    /// sólo se comprueba que el escenario de dos candidatas no se la lleva
    /// puesta.
    /// </summary>
    [Fact]
    public void LaZonaEligeLaVisitanteServibleYNoLaMasCercana()
    {
        SolarSystem system = DryWorld();
        CelestialBody body = system.Require("Tierra");

        FlightSimulator baseSimulator = LandedAt(BaseVessel(), system, body, 0.0);
        Assert.True(BaseRules.Anchor(baseSimulator).Anchored, "la base de la prueba tiene que anclarse");

        // Cercana y no servible: en vuelo a 2 m del centro de masa de la base,
        // con el tanque vacío para que un servicio equivocado se note.
        double flyingAngle = AngleFor(2.0);
        Vessel flying = ClientVessel();
        FillTank(flying, 0.0);
        var flyingSimulator = new FlightSimulator(
            system,
            flying,
            body,
            new OrbitalState(0, Vec2d.FromAngle(flyingAngle, system.SurfaceRadiusAt(body, flyingAngle)), Vec2d.Zero));
        Assert.Equal(FlightMode.Physics, flyingSimulator.Mode);

        // Más lejos (3 m) pero servible: apoyada en el mismo cuerpo y dentro de
        // MaxServiceDistance.
        Vessel servable = ClientVessel();
        FillTank(servable, 0.0);
        FlightSimulator servableSimulator = LandedAt(servable, system, body, AngleFor(3.0));

        Assert.False(BaseRules.CanServe(baseSimulator, flyingSimulator, out string flyingReason));
        Assert.Equal("la nave visitante no está apoyada en el suelo", flyingReason);
        Assert.True(BaseRules.CanServe(baseSimulator, servableSimulator, out string servableReason), servableReason);

        Vessel baseVessel = baseSimulator.Vessel;
        PartInstance module = BaseModule(baseVessel);
        VesselFleet fleet = Fleet(system, baseSimulator, flyingSimulator, servableSimulator);

        ActivationZone zone = ActivationZones.Zones(baseVessel, baseSimulator, fleet)
            .Single(candidate => ReferenceEquals(candidate.Part, module));

        // La más cercana no se queda con el toque: la zona ofrece el servicio
        // que la visitante servible sí puede recibir.
        Assert.Equal(ActivationAction.RefuelFromBase, zone.Action);
        Assert.Equal("Reabastecer desde base", zone.Name);

        double capacity = servable.Parts.Sum(part => part.Definition.FuelCapacity);
        double baseFuelBefore = baseVessel.FuelMass;

        Assert.True(
            ActivationZones.TryActivate(baseVessel, module, baseSimulator, fleet, out string reason),
            reason);
        Assert.Empty(reason);

        // El tanque que se llena es el de la servible; la cercana en vuelo no se
        // toca y la base paga exactamente lo que entrega.
        Assert.Equal(capacity, servable.FuelMass, 9);
        Assert.Equal(0.0, flying.FuelMass, 9);
        Assert.Equal(baseFuelBefore - capacity, baseVessel.FuelMass, 9);
        Assert.True(baseVessel.IsAnchored);
    }

    [Fact]
    public void LaNaveVisitanteEnOtroCuerpo_EsRechazada()
    {
        var system = new SolarSystem { Name = "Prueba" };
        CelestialBody tierra = system.Add("Tierra", Radius, Gravity);
        CelestialBody luna = system.Add("Luna", Radius, Gravity);
        luna.Parent = tierra;
        system.Seal();

        FlightSimulator baseSimulator = LandedAt(BaseVessel(), system, tierra, 0.0);
        Assert.True(BaseRules.Anchor(baseSimulator).Anchored, "la base de la prueba tiene que anclarse");

        Vessel client = ClientVessel();
        FillTank(client, 0.0);
        FlightSimulator clientSimulator = LandedAt(client, system, luna, 0.0);

        Vessel baseVessel = baseSimulator.Vessel;

        // La regla del servicio rechaza a la visitante de otro cuerpo y la
        // primitiva devuelve su motivo sin mover un tanque. La zona del módulo,
        // en cambio, vuelve a ofrecer soltar: ese cambio lo fija la prueba de la
        // zona.
        Assert.False(BaseRules.CanServe(baseSimulator, clientSimulator, out string serviceReason));
        Assert.Equal("la nave visitante está en otro cuerpo", serviceReason);

        double baseFuelBefore = baseVessel.FuelMass;

        TransferResult result = BaseRules.Refuel(baseSimulator, clientSimulator, 1.0);

        Assert.Equal(0.0, result.Moved, 9);
        Assert.Equal("la nave visitante está en otro cuerpo", result.Rejection);
        Assert.Equal(baseFuelBefore, baseVessel.FuelMass, 9);
        Assert.Equal(0.0, client.FuelMass, 9);
    }

    [Fact]
    public void LaNaveVisitanteEnVuelo_EsRechazada()
    {
        SolarSystem system = DryWorld();
        CelestialBody body = system.Require("Tierra");

        FlightSimulator baseSimulator = LandedAt(BaseVessel(), system, body, 0.0);
        Assert.True(BaseRules.Anchor(baseSimulator).Anchored, "la base de la prueba tiene que anclarse");

        // Vuelo en física a tres metros del centro de masa de la base: misma
        // distancia que el caso servido, pero sin apoyo en el suelo.
        double angle = AngleFor(3.0);
        Vessel client = ClientVessel();
        FillTank(client, 0.0);
        var clientSimulator = new FlightSimulator(
            system,
            client,
            body,
            new OrbitalState(0, Vec2d.FromAngle(angle, system.SurfaceRadiusAt(body, angle)), Vec2d.Zero));
        Assert.Equal(FlightMode.Physics, clientSimulator.Mode);

        Vessel baseVessel = baseSimulator.Vessel;

        // La regla del servicio rechaza a la visitante en vuelo: la primitiva
        // devuelve su motivo y no mueve ningún tanque. La zona del módulo vuelve
        // a ofrecer soltar, como se fija en la prueba de la zona.
        Assert.False(BaseRules.CanServe(baseSimulator, clientSimulator, out string serviceReason));
        Assert.Equal("la nave visitante no está apoyada en el suelo", serviceReason);

        double baseFuelBefore = baseVessel.FuelMass;

        TransferResult result = BaseRules.Refuel(baseSimulator, clientSimulator, 1.0);

        Assert.Equal(0.0, result.Moved, 9);
        Assert.Equal("la nave visitante no está apoyada en el suelo", result.Rejection);
        Assert.Equal(baseFuelBefore, baseVessel.FuelMass, 9);
        Assert.Equal(0.0, client.FuelMass, 9);
    }

    [Fact]
    public void SinCombustibleEnLaBase_NoSeMueveNada()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);

        // El servicio existe: la base está anclada, cerca y en el mismo cuerpo.
        // Lo que falta es combustible del lado de la base.
        Assert.True(BaseRules.CanServe(baseSimulator, clientSimulator, out string service), service);

        FillTank(baseSimulator.Vessel, 0.0);

        double baseMassBefore = baseSimulator.Vessel.TotalMass;
        double clientMassBefore = clientSimulator.Vessel.TotalMass;

        TransferResult result = BaseRules.Refuel(baseSimulator, clientSimulator, 1.0);

        Assert.Equal(0.0, result.Moved, 9);
        Assert.Equal("la nave de origen no tiene ese recurso", result.Rejection);

        Assert.Equal(0.0, baseSimulator.Vessel.FuelMass, 9);
        Assert.Equal(0.0, clientSimulator.Vessel.FuelMass, 9);
        Assert.Equal(baseMassBefore, baseSimulator.Vessel.TotalMass, 9);
        Assert.Equal(clientMassBefore, clientSimulator.Vessel.TotalMass, 9);

        // Un origen vacío no deja un tanque negativo en ninguna de las dos naves.
        Assert.All(baseSimulator.Vessel.Parts, part => Assert.True(part.Fuel >= 0.0));
        Assert.All(clientSimulator.Vessel.Parts, part => Assert.True(part.Fuel >= 0.0));
    }
}
