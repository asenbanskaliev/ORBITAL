using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica flota, condiciones de atraque y fusion de naves.
///
/// Atracar exige puertos, poca velocidad relativa y ejes alineados: sin eso, dos
/// naves que pasan cerca se fusionarian y el jugador perderia una.
/// </summary>
public class DockingTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    private static Vessel WithPort(string name, double x = 0, double y = 0)
    {
        var vessel = new Vessel(name);
        vessel.AddPart(PartCatalog.Require("probe_core"), x, y);
        vessel.AddPart(PartCatalog.Require("docking_port_1x1"), x, y + 1);
        return vessel;
    }

    /// <summary>
    /// Posicion que deja el puerto del invitado sobre una celda concreta del
    /// anfitrion. La celda se convierte a mundo antes de restar el desfase del
    /// puerto: mezclar ambos marcos fue el error que hizo fallar el primer intento.
    /// </summary>
    private static Vec2d PositionForPortCell(Vessel guest, RigidBody2D hostBody, double angle, double cellX, double cellY)
    {
        Vec2d portOffset = guest.Parts.First(p => p.Definition.Category == PartCategory.Docking).LocalCenter
                            - guest.CenterOfMass;

        var cellCenter = new Vec2d(cellX + 0.5, cellY + 0.5);
        Vec2d desiredWorld = hostBody.Position + (cellCenter - hostBody.LocalCenterOfMass).Rotate(hostBody.Angle);

        return desiredWorld - portOffset.Rotate(angle);
    }

    private static RigidBody2D Body(Vessel vessel, Vec2d position, double angle = 0)
        => new(position, Vec2d.Zero, vessel.TotalMass, vessel.Inertia)
        {
            LocalCenterOfMass = vessel.CenterOfMass,
            Angle = angle,
        };

    [Fact]
    public void PuertosRotados_UsanSuEjeYNoElDeLaNave()
    {
        var first = WithPort("A");
        var second = WithPort("B");
        var port = second.Parts.Single(p => p.Definition.Category == PartCategory.Docking);
        port.Rotation = 2;
        var a = Body(first, Vec2d.Zero);
        var b = Body(second, PositionForPortCell(second, a, 0, 0, 2));
        Assert.True(DockingRules.Evaluate(first, a, second, b).AngleOk);
        port.Rotation = 0;
        Assert.False(DockingRules.Evaluate(first, a, second, b).AngleOk);
    }

    [Fact]
    public void GiroDelPuerto_PuedeImpedirElAcoplamientoAunqueElCentroEsteQuieto()
    {
        var first = WithPort("A");
        var second = WithPort("B");
        var a = Body(first, Vec2d.Zero);
        var b = Body(second, PositionForPortCell(second, a, Math.PI, 0, 2), Math.PI);
        Vec2d port = DockingRules.Ports(second, b).Single();
        double lever = (port - b.Position).Magnitude;
        Assert.True(lever > 0);
        b.AngularVelocity = 3 / lever;
        var check = DockingRules.Evaluate(first, a, second, b);
        Assert.Equal(Vec2d.Zero, b.Velocity - a.Velocity);
        Assert.Equal(3d, check.RelativeSpeed, 9);
        Assert.False(check.SpeedOk);
        Assert.False(DockingRules.CanDock(first, a, second, b, out _));
    }

    [Theory]
    [InlineData(-.5, .5, 10, 0)]
    [InlineData(.5, -.5, 0, 5)]
    [InlineData(0, 0, 0, 5)]
    public void AproximacionLineal_DistingueAcercamientoYAlejamiento(double relative,
        double closing, double closestTime, double closestDistance)
    {
        var first = WithPort("A");
        var second = WithPort("B");
        var a = Body(first, Vec2d.Zero);
        var b = Body(second, PositionForPortCell(second, a, Math.PI, 0, 6), Math.PI);
        b.Velocity = new Vec2d(0, relative);
        var check = DockingRules.Evaluate(first, a, second, b);
        Assert.Equal(5d, check.Distance, 9);
        Assert.Equal(closing, check.ClosingSpeed, 9);
        Assert.Equal(closestTime, check.LinearClosestTime, 9);
        Assert.Equal(closestDistance, check.LinearClosestDistance, 9);
        var reversed = DockingRules.Evaluate(second, b, first, a);
        Assert.Equal(check.ClosingSpeed, reversed.ClosingSpeed, 9);
        Assert.Equal(check.LinearClosestDistance, reversed.LinearClosestDistance, 9);
    }

    [Fact]
    public void LaFlota_MantieneLasNavesSincronizadas()
    {
        var earth = World.Require("Earth");
        var fleet = new VesselFleet(World);

        fleet.Add(TestVessels.SingleStage(), earth, new OrbitalState(0, new Vec2d(earth.Radius + 200_000, 0), new Vec2d(0, 1500)));
        fleet.Add(TestVessels.SingleStage(), earth, new OrbitalState(0, new Vec2d(earth.Radius + 300_000, 0), new Vec2d(0, 1400)));

        fleet.Advance(1.0);
        fleet.Advance(1.0);

        Assert.Equal(2, fleet.Vessels.Count);
        Assert.True(fleet.IsSynchronized, "las naves deberian compartir el instante de mision");
        Assert.NotNull(fleet.Active);
    }

    [Fact]
    public void LaFlota_PropagaLaAceleracionTemporalATodas()
    {
        var earth = World.Require("Earth");
        var fleet = new VesselFleet(World);

        fleet.Add(TestVessels.SingleStage(), earth, new OrbitalState(0, new Vec2d(earth.Radius + 300_000, 0), new Vec2d(0, 1400)));
        fleet.Add(TestVessels.SingleStage(), earth, new OrbitalState(0, new Vec2d(earth.Radius + 300_000, 0), new Vec2d(0, 1400)));

        fleet.Warp.SetIndex(2);
        fleet.Advance(0.5);

        Assert.All(fleet.Vessels, s => Assert.Equal(fleet.Warp.Index, s.Warp.Index));
    }

    [Fact]
    public void QuitarUnaNave_DejaLaFlotaConsistente()
    {
        var earth = World.Require("Earth");
        var fleet = new VesselFleet(World);

        var first = fleet.Add(TestVessels.SingleStage(), earth, new OrbitalState(0, new Vec2d(earth.Radius + 200_000, 0), new Vec2d(0, 1500)));
        fleet.Add(TestVessels.SingleStage(), earth, new OrbitalState(0, new Vec2d(earth.Radius + 300_000, 0), new Vec2d(0, 1400)));

        Assert.True(fleet.Remove(first));
        Assert.Single(fleet.Vessels);
        Assert.NotSame(first, fleet.Active);
    }

    [Fact]
    public void DosNavesPegadasYAlineadas_SeAcoplan()
    {
        var first = WithPort("A");
        var second = WithPort("B");

        // Puertos enfrentados: B girada media vuelta, con su puerto justo encima.
        var bodyFirst = Body(first, Vec2d.Zero, 0);
        var bodySecond = Body(second, PositionForPortCell(second, bodyFirst, System.Math.PI, 0, 2), System.Math.PI);

        bool canDock = DockingRules.CanDock(first, bodyFirst, second, bodySecond, out string reason);

        Assert.True(canDock, reason);
    }

    [Fact]
    public void AVelocidadAlta_NoSeAcoplan()
    {
        var first = WithPort("A");
        var second = WithPort("B");

        var bodyFirst = Body(first, Vec2d.Zero, 0);
        Vec2d near = PositionForPortCell(second, bodyFirst, System.Math.PI, 0, 2);
        var bodySecond = new RigidBody2D(near, new Vec2d(0, -50), second.TotalMass, second.Inertia)
        {
            LocalCenterOfMass = second.CenterOfMass,
            Angle = System.Math.PI,
        };

        Assert.False(DockingRules.CanDock(first, bodyFirst, second, bodySecond, out string reason));
        Assert.Contains("velocidad", reason);
    }

    [Fact]
    public void SinPuertoDeAtraque_NoSeAcoplan()
    {
        var first = TestVessels.SingleStage();
        var second = TestVessels.SingleStage();

        var bodyFirst = Body(first, Vec2d.Zero, 0);
        var bodySecond = Body(second, new Vec2d(0, 2), System.Math.PI);

        Assert.False(DockingRules.CanDock(first, bodyFirst, second, bodySecond, out string reason));
        Assert.Contains("puerto", reason);
    }

    [Fact]
    public void Desalineadas_NoSeAcoplan()
    {
        var first = WithPort("A");
        var second = WithPort("B");

        var bodyFirst = Body(first, Vec2d.Zero, 0);
        var bodySecond = Body(second, PositionForPortCell(second, bodyFirst, 0, 0, 2), 0);

        Assert.False(DockingRules.CanDock(first, bodyFirst, second, bodySecond, out string reason));
        Assert.Contains("desalineados", reason);
    }

    [Fact]
    public void FusionarNaves_SumaLaMasa()
    {
        var host = WithPort("Estacion");
        var guest = WithPort("Modulo");

        var hostBody = Body(host, Vec2d.Zero, 0);
        var guestBody = Body(guest, PositionForPortCell(guest, hostBody, System.Math.PI, 0, 2), System.Math.PI);

        int partsBefore = host.Parts.Count + guest.Parts.Count;
        double expected = host.TotalMass + guest.TotalMass;

        bool merged = VesselMerge.TryMerge(host, hostBody, guest, guestBody, out string reason);

        Assert.True(merged, reason);
        Assert.Equal(expected, host.TotalMass, 6);
        Assert.Equal(partsBefore, host.Parts.Count);
    }

    [Fact]
    public void FusionarNaves_SinSolapamientos()
    {
        var host = WithPort("Estacion");
        var guest = WithPort("Modulo");

        var hostBody = Body(host, Vec2d.Zero, 0);
        // El invitado se coloca justo encima del anfitrion: las piezas se pisarian.
        var guestBody = Body(guest, Vec2d.Zero, System.Math.PI);

        bool merged = VesselMerge.TryMerge(host, hostBody, guest, guestBody, out string reason);

        Assert.False(merged);
        Assert.Contains("solaparian", reason);
    }

    /// <summary>Nave de atraque con una pieza extra que aporta estado por pieza.</summary>
    private static Vessel WithExtraPart(string name, string definitionId, double x = 1, double y = 0)
    {
        Vessel vessel = WithPort(name);
        vessel.AddPart(PartCatalog.Require(definitionId), x, y);
        return vessel;
    }

    private static PartInstance PartOf(Vessel vessel, string definitionId)
        => vessel.Parts.Single(p => p.Definition.Id == definitionId);

    /// <summary>
    /// La pieza que aporto el invitado: misma definicion, otra instancia. La
    /// copia del anfitrion es una pieza nueva, asi que la referencia la distingue.
    /// </summary>
    private static PartInstance MergedCopyOf(Vessel host, PartInstance original)
        => host.Parts.Single(p => p.Definition.Id == original.Definition.Id && !ReferenceEquals(p, original));

    /// <summary>Acopla el invitado con su puerto sobre la celda (0, 2) del anfitrion.</summary>
    private static void MergeAtPortCell(Vessel host, Vessel guest)
    {
        RigidBody2D hostBody = Body(host, Vec2d.Zero, 0);
        RigidBody2D guestBody = Body(guest, PositionForPortCell(guest, hostBody, System.Math.PI, 0, 2), System.Math.PI);

        Assert.True(VesselMerge.TryMerge(host, hostBody, guest, guestBody, out string reason), reason);
    }

    [Fact]
    public void AlFusionar_LaBateriaSeSumaConTope()
    {
        var host = WithExtraPart("Estacion", "battery_1x1");
        var guest = WithExtraPart("Modulo", "battery_1x1");

        PartInstance hostBattery = PartOf(host, "battery_1x1");
        PartInstance guestBattery = PartOf(guest, "battery_1x1");

        double capacity = hostBattery.Definition.PowerStorage;
        hostBattery.Power = capacity / 2.0;
        guestBattery.Power = capacity / 2.0;

        MergeAtPortCell(host, guest);

        // Media bateria mas media bateria dan una llena: la energia del invitado
        // se suma a la de la nave, pero ninguna pieza pasa de su capacidad.
        Assert.Equal(capacity, host.PowerStored, 6);
        Assert.Equal(2.0 * capacity, host.PowerCapacity, 6);
        Assert.All(host.Parts, p => Assert.True(p.Power <= p.Definition.PowerStorage));
    }

    [Fact]
    public void AlFusionar_LaIntegridadDelInvitadoSobrevive()
    {
        var host = WithExtraPart("Estacion", "battery_1x1");
        var guest = WithExtraPart("Modulo", "battery_1x1");

        PartInstance hostBattery = PartOf(host, "battery_1x1");
        PartInstance guestBattery = PartOf(guest, "battery_1x1");
        hostBattery.Integrity = 0.4;
        guestBattery.Integrity = 0.7;

        MergeAtPortCell(host, guest);

        // El dano viaja con la pieza: la copia de la bateria del invitado llega
        // con su 0.7 intacto, ni reparada ni empeorada. La bateria original del
        // anfitrion no participa de la fusion y sigue con su 0.4.
        PartInstance merged = MergedCopyOf(host, hostBattery);
        Assert.Equal(0.7, merged.Integrity, 6);
        Assert.Equal(0.4, hostBattery.Integrity, 6);
    }

    [Fact]
    public void AlFusionar_LaTemperaturaEsLaMayor()
    {
        var host = WithExtraPart("Estacion", "battery_1x1");
        var guest = WithExtraPart("Modulo", "battery_1x1");

        PartInstance hostBattery = PartOf(host, "battery_1x1");
        PartInstance guestBattery = PartOf(guest, "battery_1x1");
        hostBattery.Temperature = 250.0;
        guestBattery.Temperature = 900.0;

        MergeAtPortCell(host, guest);

        // El calor del invitado no se pierde al acoplar, y no se enfría el
        // anfitrion: la fusion se queda con la mayor.
        PartInstance merged = MergedCopyOf(host, hostBattery);
        Assert.Equal(900.0, merged.Temperature, 6);
        Assert.Equal(900.0, host.Parts.Max(p => p.Temperature), 6);
    }

    [Fact]
    public void AlFusionar_LaTemperaturaDelInvitadoLlegaRepartidaPorPieza()
    {
        var host = WithExtraPart("Estacion", "battery_1x1");
        var guest = WithExtraPart("Modulo", "battery_1x1");

        // El anfitrion ya viene caliente y el invitado trae otra temperatura.
        // Cada pieza conserva la suya: la que aporta el invitado nace a cero y
        // se queda con la mayor de las dos temperaturas que conoce, la de
        // fabrica y la del invitado. No hereda la del anfitrion, que es otra
        // pieza.
        PartInstance hostBattery = PartOf(host, "battery_1x1");
        PartInstance guestBattery = PartOf(guest, "battery_1x1");
        hostBattery.Temperature = 900.0;
        guestBattery.Temperature = 250.0;

        MergeAtPortCell(host, guest);

        PartInstance merged = MergedCopyOf(host, hostBattery);
        Assert.Equal(250.0, merged.Temperature, 6);

        // Y el calor que ya tenia el anfitrion no se pierde al acoplar: la
        // temperatura de la nave fusionada es la mayor de las dos, 900.
        Assert.Equal(900.0, hostBattery.Temperature, 6);
        Assert.Equal(900.0, host.Parts.Max(p => p.Temperature), 6);
    }

    [Fact]
    public void AlFusionar_ElGasSeSumaYElPlegadoSeConserva()
    {
        var host = WithExtraPart("Estacion", "balloon_2x2");
        var guest = WithExtraPart("Modulo", "balloon_2x2");

        PartInstance hostBalloon = PartOf(host, "balloon_2x2");
        PartInstance guestBalloon = PartOf(guest, "balloon_2x2");

        hostBalloon.GasRemaining = 45.0;
        guestBalloon.GasRemaining = 45.0;
        guestBalloon.BalloonVented = true;

        MergeAtPortCell(host, guest);

        // Media reserva mas media reserva dan una reserva completa, sin pasar
        // del maximo; la bolsa plegada del invitado sigue plegada.
        Assert.Equal(90.0, host.Parts.Sum(BalloonRules.RemainingGas), 6);
        Assert.All(host.Parts, p => Assert.True(p.GasRemaining <= BalloonRules.InflationSeconds));

        PartInstance merged = MergedCopyOf(host, hostBalloon);
        Assert.Equal(45.0, merged.GasRemaining, 6);
        Assert.True(merged.BalloonVented);
        Assert.False(hostBalloon.BalloonVented);
    }

    [Fact]
    public void AlFusionar_SeConservaElEstadoQueYaSeCopiaba()
    {
        var host = WithExtraPart("Estacion", "tank_1x2");
        var guest = WithExtraPart("Modulo", "tank_1x2");
        guest.AddPart(PartCatalog.Require("engine_kolibri"), 0, -1);
        guest.AddPart(PartCatalog.Require("parachute_2x1"), 1, -1);

        PartInstance hostTank = PartOf(host, "tank_1x2");
        PartInstance guestTank = PartOf(guest, "tank_1x2");
        hostTank.Fuel = 3.0;
        guestTank.Fuel = 1.5;

        PartInstance guestEngine = PartOf(guest, "engine_kolibri");
        guestEngine.EngineOn = true;

        PartInstance guestParachute = PartOf(guest, "parachute_2x1");
        guestParachute.ParachuteDeployed = true;

        MergeAtPortCell(host, guest);

        // Lo que ya se copiaba antes de esta correccion sigue copiandose y no se
        // mezcla entre piezas.
        Assert.Equal(3.0, hostTank.Fuel, 6);
        Assert.Equal(1.5, MergedCopyOf(host, hostTank).Fuel, 6);
        Assert.True(MergedCopyOf(host, guestEngine).EngineOn);
        Assert.True(MergedCopyOf(host, guestParachute).ParachuteDeployed);
    }

    [Fact]
    public void LaNaveFusionada_EsEstructuralmenteValida()
    {
        var host = WithPort("Estacion");
        var guest = WithPort("Modulo");

        var hostBody = Body(host, Vec2d.Zero, 0);
        var guestBody = Body(guest, PositionForPortCell(guest, hostBody, System.Math.PI, 0, 2), System.Math.PI);

        Assert.True(VesselMerge.TryMerge(host, hostBody, guest, guestBody, out string reason), reason);

        StructureReport report = host.Validate();
        Assert.True(report.IsValid, report.ToString());
    }
}
