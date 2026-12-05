using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la pieza de anillo de gravedad.
///
/// La mecánica de <see cref="ArtificialGravity"/> ya existía, pero sin una pieza
/// que la ofrezca no hay forma de que el jugador la use: una mecánica sin pieza
/// es una mecánica que no existe. Estas pruebas fijan las tres mitades de la
/// regla: la pieza está en el catálogo, una pieza unida ofrece su zona en vuelo
/// y activar la zona pone el anillo a girar.
/// </summary>
public class GravityRingTests
{
    /// <summary>Identificador de la pieza de anillo en el catálogo.</summary>
    private const string RingId = "gravity_ring_4x2";

    /// <summary>Gravedad artificial que pide la zona del anillo, en m/s2.</summary>
    private const double ZoneGravity = 9.8;

    /// <summary>Radio interior del anillo de la zona, en metros.</summary>
    private const double ZoneRadius = 2.0;

    /// <summary>
    /// Cohete de prueba con una batería cargada y el anillo montado arriba,
    /// que es el escenario donde el anillo puede girar: sin energía no hay giro.
    /// </summary>
    private static Vessel ConAnillo()
    {
        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 2, 0);
        vessel.AddPart(PartCatalog.Require(RingId), 0, 8);
        return vessel;
    }

    /// <summary>Simulador en órbita circular, sin atmósfera de por medio.</summary>
    private static FlightSimulator EnOrbita(Vessel vessel)
        => EnOrbita(vessel, out _);

    /// <summary>Igual, pero devolviendo el sistema para armar una flota.</summary>
    private static FlightSimulator EnOrbita(Vessel vessel, out SolarSystem system)
    {
        system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        return new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));
    }

    /// <summary>Gravedad que siente el borde interior del anillo ahora mismo.</summary>
    private static double GravedadEnElBorde(FlightSimulator simulator, PartInstance ring)
    {
        double radius = ActivationZones.GravityRingRadius(ring.Definition);

        return ArtificialGravity
            .AccelerationAt(
                ArtificialGravity.AngularVelocity(simulator),
                Vec2d.Zero,
                new Vec2d(radius, 0.0),
                radius)
            .Magnitude;
    }

    /// <summary>Anillo y su simulador, que es lo que comparten las pruebas de giro.</summary>
    private static (Vessel Vessel, PartInstance Ring, FlightSimulator Simulator) AnilloEnOrbita()
    {
        var vessel = ConAnillo();
        PartInstance ring = vessel.Parts.Single(p => p.Definition.Id == RingId);

        return (vessel, ring, EnOrbita(vessel));
    }


    [Fact]
    public void LaPiezaDeAnillo_ExisteEnElCatalogo()
    {
        PartDefinition ring = PartCatalog.Require(RingId);

        Assert.Equal("Anillo de gravedad 4×2", ring.DisplayName);
        Assert.Equal(PartCategory.Structural, ring.Category);
        Assert.Equal(4.0, ring.Width);
        Assert.Equal(2.0, ring.Height);
        Assert.Equal(1.2, ring.DryMass, 9);
        Assert.Equal(6.0, ring.CrashTolerance, 9);
        Assert.Equal(800.0, ring.HeatTolerance, 9);

        // Se ofrece junto a las estructurales, no al final del catálogo.
        int index = PartCatalog.All.Select(p => p.Id).ToList().IndexOf(RingId);

        Assert.True(index > 0, "el anillo tiene que estar en el catálogo");
        Assert.Equal("strut_1x4", PartCatalog.All[index - 1].Id);
        Assert.Contains(ring, PartCatalog.ByCategory(PartCategory.Structural));
    }

    [Fact]
    public void UnAnilloUnido_OfreceSuZona()
    {
        var vessel = ConAnillo();
        PartInstance ring = vessel.Parts.Single(p => p.Definition.Id == RingId);

        ActivationZone zone = Assert.Single(ActivationZones.Zones(vessel), z => z.Part == ring);

        Assert.Equal(ActivationAction.SpinGravityRing, zone.Action);
        Assert.Equal("Hacer girar el anillo", zone.Name);

        // El nombre dice lo que va a pasar con este toque: encendido, la misma
        // zona ofrece detenerlo. Sin el vuelo a la vista no hay giro que
        // consultar, así que la variante sin flota conserva el nombre neutro.
        var simulator = EnOrbita(vessel, out SolarSystem system);
        var fleet = new VesselFleet(system);
        fleet.Adopt(simulator);

        Assert.True(
            ActivationZones.TryActivate(vessel, ring, simulator, out string reason),
            reason);
        Assert.True(ArtificialGravity.IsEnabled(simulator));

        Assert.Equal(
            "Detener el anillo",
            Assert.Single(ActivationZones.Zones(vessel, simulator, fleet), z => z.Part == ring).Name);

        // La zona es de la pieza unida: una vez desprendida deja de ofrecerse.
        vessel.TryDetach(ring, DetachCause.Impact);

        Assert.False(ring.Attached);
        Assert.DoesNotContain(ActivationZones.Zones(vessel), z => z.Part == ring);
    }

    [Fact]
    public void LaRampa_AvanzaConElTiempoSimulado_NoConToques()
    {
        (Vessel vessel, PartInstance ring, FlightSimulator simulator) = AnilloEnOrbita();
        double target = ArtificialGravity.SpinRate(ZoneGravity, ZoneRadius);
        double powerBefore = simulator.Vessel.PowerStored;

        // Un toque enciende el anillo, pero no adelanta la rampa: el giro es
        // una magnitud del vuelo y quien la mueve es el paso, no el clic.
        Assert.True(ActivationZones.TryActivate(vessel, ring, simulator, out string reason), reason);
        Assert.Equal(0.0, ArtificialGravity.AngularVelocity(simulator));

        // El toque tampoco cobra nada: la bateria se paga por paso de vuelo.
        Assert.Equal(powerBefore, simulator.Vessel.PowerStored, 9);

        // Media rampa de vuelo, sin volver a tocar la zona.
        simulator.AdvancePhysics(ArtificialGravity.SpinUpSeconds / 2.0);

        double halfWay = ArtificialGravity.AngularVelocity(simulator);

        Assert.True(halfWay > 0.0, "la rampa tiene que avanzar con el tiempo de vuelo");
        Assert.True(halfWay < target, "media rampa no puede saltar al objetivo");

        // La pendiente es la declarada, no cualquiera: media rampa de 2 s deja
        // medio objetivo. Sin este valor exacto, duplicar la pendiente pasa las
        // dos aserciones de arriba por poco.
        Assert.Equal(target / 2.0, halfWay, 9);

        // El resto de la rampa llega a régimen sin un solo clic más.
        simulator.AdvancePhysics(ArtificialGravity.SpinUpSeconds);

        Assert.Equal(target, ArtificialGravity.AngularVelocity(simulator), 9);
        Assert.Equal(ZoneGravity, GravedadEnElBorde(simulator, ring), 9);
    }

    [Fact]
    public void ElInterruptor_ApagaElAnillo_ConSuRampa()
    {
        (Vessel vessel, PartInstance ring, FlightSimulator simulator) = AnilloEnOrbita();
        double target = ArtificialGravity.SpinRate(ZoneGravity, ZoneRadius);

        Assert.True(ActivationZones.TryActivate(vessel, ring, simulator, out string onReason), onReason);
        simulator.AdvancePhysics(ArtificialGravity.SpinUpSeconds);

        Assert.Equal(target, ArtificialGravity.AngularVelocity(simulator), 9);

        // El segundo toque frena el anillo: es un interruptor, no un pedido de
        // más giro. Sin pasos de por medio la rampa todavía no bajó.
        Assert.True(ActivationZones.TryActivate(vessel, ring, simulator, out string offReason), offReason);

        Assert.False(ArtificialGravity.IsEnabled(simulator));
        Assert.True(ArtificialGravity.IsStopping(simulator));
        Assert.Equal(target, ArtificialGravity.AngularVelocity(simulator), 9);

        // Mientras frena, otro toque no lo vuelve a encender: la referencia pide
        // no estar girando ni frenando para arrancar.
        Assert.False(ActivationZones.TryActivate(vessel, ring, simulator, out string busyReason));

        Assert.False(string.IsNullOrWhiteSpace(busyReason));
        Assert.False(ArtificialGravity.IsEnabled(simulator));

        // Media rampa para abajo y el resto hasta cero.
        simulator.AdvancePhysics(ArtificialGravity.SpinUpSeconds / 2.0);

        double falling = ArtificialGravity.AngularVelocity(simulator);

        Assert.True(falling > 0.0 && falling < target, "frenar también es una rampa");

        simulator.AdvancePhysics(ArtificialGravity.SpinUpSeconds);

        Assert.Equal(0.0, ArtificialGravity.AngularVelocity(simulator));
        Assert.Equal(0.0, GravedadEnElBorde(simulator, ring));
        Assert.False(ArtificialGravity.IsStopping(simulator));

        // Un anillo que se apaga antes de girar no deja el interruptor trabado:
        // sin giro que frenar, el toque siguiente lo vuelve a encender.
        var fresh = ConAnillo();
        PartInstance freshRing = fresh.Parts.Single(p => p.Definition.Id == RingId);
        var freshSimulator = EnOrbita(fresh);

        Assert.True(ActivationZones.TryActivate(fresh, freshRing, freshSimulator, out string firstReason), firstReason);
        Assert.True(ActivationZones.TryActivate(fresh, freshRing, freshSimulator, out string stopReason), stopReason);
        Assert.True(ActivationZones.TryActivate(fresh, freshRing, freshSimulator, out string againReason), againReason);
        Assert.True(ArtificialGravity.IsEnabled(freshSimulator));
    }

    [Fact]
    public void ActivarElAnillo_LoPoneAGirar()
    {
        var vessel = ConAnillo();
        PartInstance ring = vessel.Parts.Single(p => p.Definition.Id == RingId);
        var simulator = EnOrbita(vessel);

        Assert.Equal(0.0, ArtificialGravity.AngularVelocity(simulator));

        bool activated = ActivationZones.TryActivate(vessel, ring, simulator, out string reason);

        Assert.True(activated, reason);
        Assert.Empty(reason);

        // El toque cambia el pedido; el giro aparece con el primer paso de vuelo.
        Assert.True(ArtificialGravity.IsEnabled(simulator));

        simulator.AdvancePhysics(ArtificialGravity.SpinUpSeconds / 4.0);

        Assert.True(
            ArtificialGravity.AngularVelocity(simulator) > 0.0,
            "activar el anillo tiene que ponerlo a girar");

        // Sin batería la regla de giro rechaza y se devuelve su motivo: el anillo
        // no gira y no se toca nada más.
        var empty = ConAnillo();
        PartInstance emptyRing = empty.Parts.Single(p => p.Definition.Id == RingId);
        empty.DrainPower(empty.PowerStored);
        var emptySimulator = EnOrbita(empty);

        bool rejected = ActivationZones.TryActivate(empty, emptyRing, emptySimulator, out string blocked);

        Assert.False(rejected);
        Assert.False(string.IsNullOrWhiteSpace(blocked));
        Assert.Equal(0.0, ArtificialGravity.AngularVelocity(emptySimulator));
    }

    [Fact]
    public void ElGiroUsaElRadioDeLaPieza_NoUnRadioFijo()
    {
        // Una variante de anillo más ancha que la del catálogo. La regla del
        // giro tiene que tomar el radio de esa pieza: con el radio fijo de 2 m
        // de la 4×2, un anillo de 6 m giraría a la velocidad de uno más chico y
        // la gravedad en su borde no sería la que la zona pide.
        var definition = PartCatalog.Require(RingId) with
        {
            Id = "gravity_ring_6x2",
            DisplayName = "Anillo de prueba 6×2",
            Width = 6.0,
        };

        var vessel = TestVessels.SingleStage();
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 2, 0);
        PartInstance ring = vessel.AddPart(definition, 0, 8);
        var simulator = EnOrbita(vessel);

        Assert.True(ActivationZones.TryActivate(vessel, ring, simulator, out string reason), reason);

        simulator.AdvancePhysics(ArtificialGravity.SpinUpSeconds);

        double radius = definition.Width / 2.0;
        double omega = ArtificialGravity.AngularVelocity(simulator);

        Assert.Equal(ArtificialGravity.SpinRate(ZoneGravity, radius), omega, 9);

        // El borde interior de esa pieza siente la gravedad pedida.
        Assert.Equal(ZoneGravity, GravedadEnElBorde(simulator, ring), 9);
    }

    [Fact]
    public void ElRadioDelAnillo_SaleDeLaPrimitivaDelNucleo()
    {
        // El radio del anillo que el catálogo declara sale de la primitiva del
        // núcleo y vale los 2 m que ya usaba el giro: la fuente es una sola.
        PartDefinition catalogRing = PartCatalog.Require(RingId);

        Assert.Equal(ZoneRadius, ActivationZones.GravityRingRadius(catalogRing), 9);
        Assert.Equal(catalogRing.Width / 2.0, ActivationZones.GravityRingRadius(catalogRing), 9);

        // Y es el radio que usa la simulación: en régimen, el borde interior
        // siente la gravedad que pide la zona. Si el giro usara otra cuenta, la
        // aceleración en ese borde no daría 9,8 m/s2.
        (Vessel vessel, PartInstance ring, FlightSimulator simulator) = AnilloEnOrbita();

        Assert.True(ActivationZones.TryActivate(vessel, ring, simulator, out string reason), reason);

        simulator.AdvancePhysics(ArtificialGravity.SpinUpSeconds);

        Assert.Equal(ZoneGravity, GravedadEnElBorde(simulator, ring), 9);
    }

    /// <summary>
    /// El giro del anillo viaja con la partida: viva en una tabla por simulador,
    /// el guardado no la veía y una nave que se guardaba con el anillo girando
    /// volvía con el anillo detenido, porque el simulador cargado es otro.
    /// </summary>
    [Fact]
    public void ElGiroDelAnillo_SobreviveAlGuardado()
    {
        var vessel = ConAnillo();
        PartInstance ring = vessel.Parts.Single(p => p.Definition.Id == RingId);
        FlightSimulator simulator = EnOrbita(vessel, out SolarSystem system);

        Assert.True(ActivationZones.TryActivate(vessel, ring, simulator, out string reason), reason);
        simulator.AdvancePhysics(ArtificialGravity.SpinUpSeconds);

        double omega = ArtificialGravity.AngularVelocity(simulator);

        // En régimen: el valor que tiene que volver no es cualquier número.
        Assert.Equal(ArtificialGravity.SpinRate(ZoneGravity, ZoneRadius), omega, 9);

        string json = SaveGameService.ToJson(SaveGameService.Capture(simulator));

        // El archivo declara la versión del formato que esta compilación escribe
        // y el bloque del anillo viaja con el giro.
        Assert.Contains($"\"Version\": {SaveGameService.CurrentVersion}", json, System.StringComparison.Ordinal);
        Assert.Contains("\"GravityRing\"", json, System.StringComparison.Ordinal);

        FlightSimulator loaded = SaveGameService.Load(json, system);

        // El giro y el pedido llegan intactos: el anillo cargado no arranca de
        // cero ni aparece frenado.
        Assert.Equal(omega, ArtificialGravity.AngularVelocity(loaded), 9);
        Assert.True(ArtificialGravity.IsEnabled(loaded));
        Assert.False(ArtificialGravity.IsStopping(loaded));

        // Y la gravedad en el borde interior de la pieza cargada es la que la
        // zona pedía, medida sobre la nave que volvió del archivo.
        PartInstance loadedRing = loaded.Vessel.Parts.Single(p => p.Definition.Id == RingId);
        Assert.Equal(ZoneGravity, GravedadEnElBorde(loaded, loadedRing), 9);
    }

    /// <summary>
    /// Así se escribía una partida versión 2 antes de que el giro viajara al
    /// archivo: sin el bloque. Al abrirla el anillo queda quieto y sin pedido,
    /// que es el estado de fábrica de la tabla.
    /// </summary>
    [Fact]
    public void UnaPartidaSinElGiroDelAnillo_AbreConElAnilloQuieto()
    {
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "PositionX": 7000000,
              "PositionY": 0,
              "VelocityX": 0,
              "VelocityY": 0,
              "Mode": "Physics",
              "Vessel": {
                "Name": "Vieja",
                "Parts": [
                  { "DefinitionId": "capsule_small" },
                  { "DefinitionId": "gravity_ring_4x2", "GridY": 2 }
                ]
              }
            }
            """;

        FlightSimulator loaded = SaveGameService.Load(json, DefaultSolarSystem.Create());

        Assert.Equal(0.0, ArtificialGravity.AngularVelocity(loaded));
        Assert.False(ArtificialGravity.IsEnabled(loaded));
        Assert.False(ArtificialGravity.IsStopping(loaded));

        // Un anillo que nunca se tocó tampoco escribe el bloque: no hay estado
        // que conservar y el archivo queda igual que antes de esta unidad.
        FlightSimulator quiet = EnOrbita(ConAnillo());

        Assert.DoesNotContain(
            "GravityRing",
            SaveGameService.ToJson(SaveGameService.Capture(quiet)),
            System.StringComparison.Ordinal);
    }
}
