using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que la flota resuelva el choque entre sus naves: el impulso
/// inelastico conserva el momento total, el contacto se resuelve aunque ninguna
/// nave tenga puerto de atraque y las naves que estan atracando no se empujan.
/// </summary>
public class FleetCollisionTests
{
    private const double Radius = 100_000.0;

    /// <summary>
    /// Cuerpo sin gravedad ni atmosfera: el unico cambio de velocidad posible en
    /// estas pruebas es el del contacto, asi que el momento se puede comparar
    /// antes y despues del avance sin descontar la caida libre.
    /// </summary>
    private static SolarSystem WeightlessWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Suelo", Radius, 0.0);
        system.Seal();
        return system;
    }

    private static Vessel SinglePart(string name, string partId)
    {
        var vessel = new Vessel(name);
        vessel.AddPart(PartCatalog.Require(partId), 0, 0);
        return vessel;
    }

    /// <summary>Nave con un puerto de atraque sobre el nucleo de sonda.</summary>
    private static Vessel WithPort(string name)
    {
        var vessel = new Vessel(name);
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("docking_port_1x1"), 0, 1);
        return vessel;
    }

    /// <summary>
    /// Posicion que deja el puerto de la nave invitada sobre una celda concreta
    /// de la nave anfitriona. La celda se convierte a mundo antes de restar el
    /// desfase del puerto.
    /// </summary>
    private static Vec2d PositionForPortCell(
        Vessel guest,
        RigidBody2D hostBody,
        double angle,
        double cellX,
        double cellY)
    {
        Vec2d portOffset = guest.Parts.First(p => p.Definition.Category == PartCategory.Docking).LocalCenter
                           - guest.CenterOfMass;

        var cellCenter = new Vec2d(cellX + 0.5, cellY + 0.5);
        Vec2d desiredWorld = hostBody.Position + (cellCenter - hostBody.LocalCenterOfMass).Rotate(hostBody.Angle);

        return desiredWorld - portOffset.Rotate(angle);
    }

    [Fact]
    public void DosNavesQueSeCruzan_IntercambianMomento()
    {
        var system = WeightlessWorld();
        var body = system.Require("Suelo");
        var fleet = new VesselFleet(system);

        var firstVelocity = new Vec2d(5, 0);
        var secondVelocity = new Vec2d(-3, 0);

        var first = fleet.Add(
            SinglePart("Primera", "capsule_small"),
            body,
            new OrbitalState(0, new Vec2d(Radius + 1000, 0), firstVelocity));

        var second = fleet.Add(
            SinglePart("Segunda", "capsule_small"),
            body,
            new OrbitalState(0, new Vec2d(Radius + 1001, 0), secondVelocity));

        // Mismas masas: el impulso inelastico tiene que repartir el momento.
        double massFirst = first.RigidBody.Mass;
        double massSecond = second.RigidBody.Mass;
        Assert.Equal(massFirst, massSecond, 6);

        Vec2d momentumBefore = massFirst * firstVelocity + massSecond * secondVelocity;

        Assert.True(VesselCollision.Overlaps(first, second), "las capsulas arrancan encimadas");

        fleet.Advance(0.001);

        Vec2d momentumAfter = massFirst * first.RigidBody.Velocity + massSecond * second.RigidBody.Velocity;

        Assert.Equal(momentumBefore.X, momentumAfter.X, 6);
        Assert.Equal(momentumBefore.Y, momentumAfter.Y, 6);

        // Ninguna de las dos conserva su velocidad de entrada.
        Assert.NotEqual(firstVelocity, first.RigidBody.Velocity);
        Assert.NotEqual(secondVelocity, second.RigidBody.Velocity);
    }

    [Fact]
    public void NavesSinPuertosDeAtraque_ChocanIgual()
    {
        var system = WeightlessWorld();
        var body = system.Require("Suelo");
        var fleet = new VesselFleet(system);

        var first = fleet.Add(
            SinglePart("Primera", "capsule_small"),
            body,
            new OrbitalState(0, new Vec2d(Radius + 1000, 0), new Vec2d(5, 0)));

        var second = fleet.Add(
            SinglePart("Segunda", "capsule_small"),
            body,
            new OrbitalState(0, new Vec2d(Radius + 1001, 0), new Vec2d(-3, 0)));

        // Sin puerto en ninguna de las dos no hay atraque posible.
        Assert.False(
            DockingRules.CanDock(first.Vessel, first.RigidBody, second.Vessel, second.RigidBody, out string reason));
        Assert.Contains("puerto", reason);

        fleet.Advance(0.001);

        // El contacto se resuelve: cambian las velocidades y quedan separadas.
        Assert.NotEqual(new Vec2d(5, 0), first.RigidBody.Velocity);
        Assert.NotEqual(new Vec2d(-3, 0), second.RigidBody.Velocity);
        Assert.False(VesselCollision.Overlaps(first, second), "el choque tiene que separarlas");
    }

    [Fact]
    public void NavesAtracando_NoSeEmpujan()
    {
        var system = WeightlessWorld();
        var body = system.Require("Suelo");
        var fleet = new VesselFleet(system);

        var hostVessel = WithPort("Anfitrion");
        var guestVessel = WithPort("Invitado");

        // Desfase hacia adentro de media celda: los puertos quedan a 0.5 m y las
        // piezas se solapan, asi que sin la exclusion habria impulso de contacto.
        const double overlapShift = 0.5;
        var hostPosition = new Vec2d(0, Radius + 2000);

        var host = fleet.Add(hostVessel, body, new OrbitalState(0, hostPosition, Vec2d.Zero));

        var guestAngle = System.Math.PI;
        var guestVelocity = new Vec2d(0, -0.5);

        Vec2d guestPosition = PositionForPortCell(guestVessel, host.RigidBody, guestAngle, 0, 2)
                              + new Vec2d(0, -overlapShift);

        var guest = fleet.Add(guestVessel, body, new OrbitalState(0, guestPosition, guestVelocity));
        guest.RigidBody.Angle = guestAngle;

        // Premisa: cumplen las condiciones de atraque y ademas se tocan.
        Assert.True(
            DockingRules.CanDock(host.Vessel, host.RigidBody, guest.Vessel, guest.RigidBody, out string reason),
            reason);
        Assert.True(VesselCollision.Overlaps(host, guest), "las piezas se solapan: hay contacto");

        fleet.Advance(0.001);

        // Atracar es tocarse a proposito: el contacto no cambia las velocidades.
        Assert.Equal(Vec2d.Zero, host.RigidBody.Velocity);
        Assert.Equal(guestVelocity, guest.RigidBody.Velocity);
    }
}
