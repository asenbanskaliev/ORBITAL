using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la reparación por servicio de una base (unidad 6 del diseño de
/// bases): <see cref="BaseRules.Repair"/> devuelve integridad a las piezas
/// unidas de la nave visitante, a ritmo fijo y pagando con la batería de la
/// base.
///
/// Los números son los del criterio 4 del diseño: con una pieza a 0.4 y 10 s de
/// servicio queda en 0.6 y la batería baja exactamente 2 unidades
/// (<see cref="BaseRules.RepairIntegrityPerSecond"/> = 0.02 y
/// <see cref="BaseRules.RepairPowerPerIntegrity"/> = 10). Una pieza desprendida
/// no está en la nave y no se repara, y una nave entera no gasta nada.
/// </summary>
public class BaseRepairTests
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
    /// Base de descenso: módulo de base, mando y una batería. Es la nave que
    /// paga la reparación.
    /// </summary>
    private static Vessel BaseVessel()
    {
        var vessel = new Vessel("Base");
        vessel.AddPart(PartCatalog.Require("base_core_2x2"), 0, 0);
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 2);
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 2, 2);
        return vessel;
    }

    /// <summary>Nave visitante: mando y un tanque, que la prueba daña.</summary>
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
    /// separación es puramente horizontal.
    /// </summary>
    private static double AngleFor(double meters) => meters / Radius;

    /// <summary>
    /// Base anclada en el ángulo 0 con la batería llena y visitante apoyada a la
    /// distancia pedida.
    /// </summary>
    private static (FlightSimulator Base, FlightSimulator Client) Served(double meters)
    {
        SolarSystem system = DryWorld();
        CelestialBody body = system.Require("Tierra");

        FlightSimulator baseSimulator = LandedAt(BaseVessel(), system, body, 0.0);
        Assert.True(BaseRules.Anchor(baseSimulator).Anchored, "la base de la prueba tiene que anclarse");

        FlightSimulator clientSimulator = LandedAt(ClientVessel(), system, body, AngleFor(meters));

        return (baseSimulator, clientSimulator);
    }

    /// <summary>Pieza de la nave con el identificador pedido.</summary>
    private static PartInstance PartOf(Vessel vessel, string id)
        => vessel.Parts.Single(part => part.Definition.Id == id);

    [Fact]
    public void ConBaseAncladaYEnergia_LaPiezaDanadaSeRepara()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);

        Assert.True(BaseRules.CanServe(baseSimulator, clientSimulator, out string service), service);

        Vessel client = clientSimulator.Vessel;
        PartInstance tank = PartOf(client, "tank_1x2");
        PartInstance core = PartOf(client, "probe_core");
        tank.Integrity = 0.4;

        // La batería de la base arranca llena (battery_1x1 = 120 unidades).
        Assert.Equal(120.0, baseSimulator.Vessel.PowerStored, 9);

        RepairResult result = BaseRules.Repair(baseSimulator, clientSimulator, 10.0);

        // Criterio 4: 10 s de servicio suben 0.2 de integridad y cuestan 2
        // unidades de batería.
        Assert.Null(result.Rejection);
        Assert.Equal(0.2, result.IntegrityRepaired, 9);
        Assert.Equal(0.6, tank.Integrity, 9);
        Assert.Equal(2.0, result.PowerSpent, 9);
        Assert.Equal(118.0, baseSimulator.Vessel.PowerStored, 9);

        // La pieza intacta de la misma nave no se toca.
        Assert.Equal(1.0, core.Integrity, 9);

        // Reparar no mueve la nave ni la saca del anclaje: la base sigue siendo
        // base.
        Assert.True(baseSimulator.Vessel.IsAnchored);
        Assert.Equal(FlightMode.Landed, clientSimulator.Mode);
    }

    [Fact]
    public void SinEnergiaEnLaBase_NoSeRepara()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);

        // El servicio existe: la base está anclada, cerca y en el mismo cuerpo.
        // Lo que falta es energía del lado de la base.
        Assert.True(BaseRules.CanServe(baseSimulator, clientSimulator, out string service), service);

        PartInstance tank = PartOf(clientSimulator.Vessel, "tank_1x2");
        tank.Integrity = 0.4;

        Assert.Equal(120.0, baseSimulator.Vessel.DrainPower(120.0), 9);
        Assert.Equal(0.0, baseSimulator.Vessel.PowerStored, 9);

        RepairResult result = BaseRules.Repair(baseSimulator, clientSimulator, 10.0);

        Assert.Equal(0.0, result.IntegrityRepaired, 9);
        Assert.Equal(0.0, result.PowerSpent, 9);
        Assert.Equal("la base no tiene energía", result.Rejection);
        Assert.Equal(0.4, tank.Integrity, 9);
        Assert.Equal(0.0, baseSimulator.Vessel.PowerStored, 9);
    }

    [Fact]
    public void UnaNaveIntacta_NoConsumeEnergia()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);

        Assert.All(clientSimulator.Vessel.Parts, part => Assert.Equal(1.0, part.Integrity, 9));

        RepairResult result = BaseRules.Repair(baseSimulator, clientSimulator, 10.0);

        // Sin nada que reparar no hay servicio: ni integridad ni batería se
        // mueven, y el motivo lo dice.
        Assert.Equal(0.0, result.IntegrityRepaired, 9);
        Assert.Equal(0.0, result.PowerSpent, 9);
        Assert.Equal("la nave no tiene piezas unidas dañadas", result.Rejection);
        Assert.Equal(120.0, baseSimulator.Vessel.PowerStored, 9);
        Assert.All(clientSimulator.Vessel.Parts, part => Assert.Equal(1.0, part.Integrity, 9));
    }

    [Fact]
    public void DosPiezasDanadas_SeReparaPrimeroLaMasDanada()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);

        Vessel client = clientSimulator.Vessel;

        // Dos piezas unidas con daño distinto y un presupuesto que alcanza para
        // una sola: 10 s devuelven 0.2 de integridad total. La más dañada es el
        // tanque (falta 0.2); el mando está casi entero (falta 0.05).
        PartInstance masDanada = PartOf(client, "tank_1x2");
        masDanada.Integrity = 0.8;

        PartInstance menosDanada = PartOf(client, "probe_core");
        menosDanada.Integrity = 0.95;

        RepairResult result = BaseRules.Repair(baseSimulator, clientSimulator, 10.0);

        Assert.Null(result.Rejection);
        Assert.Equal(0.2, result.IntegrityRepaired, 9);

        // El presupuesto se gastó en la más dañada: el tanque queda entero y el
        // mando sigue exactamente como estaba.
        Assert.Equal(1.0, masDanada.Integrity, 9);
        Assert.Equal(0.95, menosDanada.Integrity, 9);

        // Se cobra lo reparado: 0.2 de integridad cuestan 2 unidades.
        Assert.Equal(2.0, result.PowerSpent, 9);
        Assert.Equal(118.0, baseSimulator.Vessel.PowerStored, 9);
    }

    [Fact]
    public void DosPiezasConLaMismaIntegridad_SeReparaLaDelIdMenor()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);

        Vessel client = clientSimulator.Vessel;

        // El escenario se fija por Id, no por orden de construcción: se leen los
        // ids reales de la nave y se nombran por ese orden. Dos piezas con
        // exactamente la misma integridad no se distinguen por daño, así que el
        // único desempate posible es el Id.
        PartInstance[] porId = client.Parts.OrderBy(part => part.Id).ToArray();
        Assert.Equal(2, porId.Length);

        PartInstance menorId = porId[0];
        PartInstance mayorId = porId[1];
        Assert.True(menorId.Id < mayorId.Id, "el escenario tiene que quedar ordenado por Id");

        menorId.Integrity = 0.7;
        mayorId.Integrity = 0.7;

        // 15 s de servicio devuelven 0.3 de integridad total: alcanza para una
        // pieza de 0.7 a 1.0 y no para las dos.
        RepairResult result = BaseRules.Repair(baseSimulator, clientSimulator, 15.0);

        Assert.Null(result.Rejection);
        Assert.Equal(0.3, result.IntegrityRepaired, 9);

        // El presupuesto se gastó en la pieza del Id menor; la otra no se tocó.
        Assert.Equal(1.0, menorId.Integrity, 9);
        Assert.Equal(0.7, mayorId.Integrity, 9);

        // Se cobra sólo lo reparado: 0.3 de integridad cuestan 3 unidades.
        Assert.Equal(3.0, result.PowerSpent, 9);
        Assert.Equal(117.0, baseSimulator.Vessel.PowerStored, 9);
    }

    [Fact]
    public void NoSeReparaUnaPiezaDesprendida()
    {
        var (baseSimulator, clientSimulator) = Served(3.0);

        Vessel client = clientSimulator.Vessel;

        // Dos piezas dañadas: una sigue en la nave y la otra se desprendió. La
        // batería alcanza para reparar las dos, así que si la desprendida
        // cambiara sería porque la regla la está tocando.
        PartInstance unida = PartOf(client, "tank_1x2");
        unida.Integrity = 0.4;

        PartInstance desprendida = PartOf(client, "probe_core");
        desprendida.Integrity = 0.2;
        desprendida.Attached = false;

        RepairResult result = BaseRules.Repair(baseSimulator, clientSimulator, 10.0);

        Assert.Null(result.Rejection);
        Assert.Equal(0.2, result.IntegrityRepaired, 9);

        // La unida sube a 0.6; la desprendida no es parte de la nave y sigue
        // rota.
        Assert.Equal(0.6, unida.Integrity, 9);
        Assert.Equal(0.2, desprendida.Integrity, 9);
        Assert.Equal(118.0, baseSimulator.Vessel.PowerStored, 9);
    }
}
