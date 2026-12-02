using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la transferencia de recurso entre dos naves acopladas: sólo con
/// atraque válido, sin superar el hueco del destino y conservando la masa total
/// de las dos naves juntas.
/// </summary>
public class DockedTransferTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    /// <summary>Nave con puerto, batería y un tanque vacío para recibir.</summary>
    private static Vessel Tanker()
    {
        var vessel = new Vessel("Tanquero");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("docking_port_1x1"), 0, 1);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 1.5, 2);
        return vessel;
    }

    /// <summary>Coloca los puertos en celdas adyacentes, como en las pruebas de atraque.</summary>
    private static (FlightSimulator Source, FlightSimulator Target) DockedPair(bool docked)
    {
        var earth = World.Require("Earth");

        var source = new FlightSimulator(
            World,
            Tanker(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 300_000, 0), new Vec2d(0, 1_200)));

        var targetVessel = Tanker();
        Vec2d sourcePort = source.RigidBody.LocalPointToWorld(
            source.Vessel.Parts.First(p => p.Definition.Category == PartCategory.Docking).LocalCenter
            - source.RigidBody.LocalCenterOfMass);

        Vec2d targetPortOffset = targetVessel.Parts
            .First(p => p.Definition.Category == PartCategory.Docking).LocalCenter - targetVessel.CenterOfMass;

        Vec2d desiredPort = sourcePort + new Vec2d(0, docked ? 1.0 : 50.0);
        Vec2d targetPosition = desiredPort - targetPortOffset.Rotate(System.Math.PI);

        var target = new FlightSimulator(
            World,
            targetVessel,
            earth,
            new OrbitalState(0, targetPosition, source.RigidBody.Velocity));

        target.RigidBody.Angle = System.Math.PI;

        return (source, target);
    }

    private static void EmptyTarget(FlightSimulator target)
    {
        foreach (var part in target.Vessel.Parts.Where(p => p.Amount(ResourceId.Fuel) > 0))
        {
            part.SetAmount(ResourceId.Fuel, 0);
        }

        target.Vessel.RecalculateMassProperties();
    }

    [Fact]
    public void Acopladas_MueveElCombustible()
    {
        var (source, target) = DockedPair(docked: true);
        EmptyTarget(target);

        double sourceBefore = source.Vessel.FuelMass;
        double targetBefore = target.Vessel.FuelMass;

        var result = DockedTransfer.TryTransfer(source, target, ResourceId.Fuel, 0.5);

        Assert.True(result.Moved > 0, result.Rejection);
        Assert.Equal(sourceBefore - result.Moved, source.Vessel.FuelMass, 9);
        Assert.Equal(targetBefore + result.Moved, target.Vessel.FuelMass, 9);
    }

    [Fact]
    public void Acopladas_ConservaLaMasaDeLasDosNavesJuntas()
    {
        var (source, target) = DockedPair(docked: true);
        EmptyTarget(target);

        double totalBefore = source.Vessel.TotalMass + target.Vessel.TotalMass;

        DockedTransfer.TryTransfer(source, target, ResourceId.Fuel, 0.4);

        double totalAfter = source.Vessel.TotalMass + target.Vessel.TotalMass;
        Assert.Equal(totalBefore, totalAfter, 6);
    }

    [Fact]
    public void NoAcopladas_SeRechaza()
    {
        var (source, target) = DockedPair(docked: false);

        var result = DockedTransfer.TryTransfer(source, target, ResourceId.Fuel, 0.5);

        Assert.Equal(0.0, result.Moved, 9);
        Assert.False(string.IsNullOrWhiteSpace(result.Rejection));
    }

    [Fact]
    public void SinEspacioEnElDestino_NoSeMueveNada()
    {
        var (source, target) = DockedPair(docked: true);

        // El destino arranca lleno: su único tanque está a capacidad.
        double sourceBefore = source.Vessel.FuelMass;
        double targetBefore = target.Vessel.FuelMass;

        var result = DockedTransfer.TryTransfer(source, target, ResourceId.Fuel, 0.5);

        Assert.Equal(0.0, result.Moved, 9);
        Assert.Equal(sourceBefore, source.Vessel.FuelMass, 9);
        Assert.Equal(targetBefore, target.Vessel.FuelMass, 9);

        // Un solo motivo, el del destino. Si la regla vuelve a escribirse en dos
        // lugares, el texto del rechazo deja de ser este.
        Assert.Equal("la nave de destino no tiene espacio para ese recurso", result.Rejection);
    }

    [Fact]
    public void UnaNaveNoSeTransfiereASiMisma()
    {
        var (source, _) = DockedPair(docked: true);

        var result = DockedTransfer.TryTransfer(source, source, ResourceId.Fuel, 0.5);

        Assert.Equal(0.0, result.Moved, 9);
        Assert.False(string.IsNullOrWhiteSpace(result.Rejection));
    }

    /// <summary>Deja el único tanque de la nave en la cantidad indicada, en toneladas.</summary>
    private static void FillTank(Vessel vessel, double fuel)
    {
        foreach (var part in vessel.Parts.Where(p => p.Definition.FuelCapacity > 0))
        {
            part.SetAmount(ResourceId.Fuel, fuel);
        }

        vessel.RecalculateMassProperties();
    }

    [Fact]
    public void Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino()
    {
        // Exacto: se pide 0.5 y se mueven 0.5, sin importar el atraque.
        var source = Tanker();
        var target = Tanker();
        FillTank(target, 0);

        var exact = DockedTransfer.Move(source, target, ResourceId.Fuel, 0.5);

        Assert.True(exact.Moved > 0, exact.Rejection);
        Assert.Equal(0.5, exact.Moved, 9);
        Assert.Equal(4.0, source.FuelMass, 9);
        Assert.Equal(0.5, target.FuelMass, 9);

        // Tope: el destino arranca con 4.0 de 4.5 y el origen tiene 4.5, así que
        // pedir 100 mueve sólo el hueco y deja el tanque en capacidad exacta.
        var giver = Tanker();
        var receiver = Tanker();
        FillTank(receiver, 4.0);

        var capped = DockedTransfer.Move(giver, receiver, ResourceId.Fuel, 100.0);

        Assert.True(capped.Moved > 0, capped.Rejection);
        Assert.Equal(0.5, capped.Moved, 9);
        Assert.Equal(4.5, receiver.FuelMass, 9);
        Assert.Equal(4.0, giver.FuelMass, 9);
    }

    [Fact]
    public void Move_RecalculaLaMasaDeLasDosNaves()
    {
        var source = Tanker();
        var target = Tanker();
        FillTank(target, 0);

        var result = DockedTransfer.Move(source, target, ResourceId.Fuel, 0.5);

        Assert.True(result.Moved > 0, result.Rejection);

        // Una copia recalcula el centro de masa desde las piezas. Si la
        // primitiva se olvida del recálculo en una de las dos naves, el valor
        // cacheado queda viejo y no coincide con la copia.
        Vessel freshSource = source.Clone();
        Vessel freshTarget = target.Clone();

        Assert.Equal(freshSource.CenterOfMass.X, source.CenterOfMass.X, 12);
        Assert.Equal(freshSource.CenterOfMass.Y, source.CenterOfMass.Y, 12);
        Assert.Equal(freshSource.Inertia, source.Inertia, 12);
        Assert.Equal(freshTarget.CenterOfMass.X, target.CenterOfMass.X, 12);
        Assert.Equal(freshTarget.CenterOfMass.Y, target.CenterOfMass.Y, 12);
        Assert.Equal(freshTarget.Inertia, target.Inertia, 12);
    }
}
