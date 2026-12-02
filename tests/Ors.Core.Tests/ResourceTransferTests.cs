using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la transferencia de recurso entre dos piezas de la misma nave.
///
/// La regla central es que la cantidad se calcula antes de mutar: el movimiento
/// nunca supera lo que hay en origen ni el espacio libre del destino, y la masa
/// total no cambia porque solo cambia la distribucion.
/// </summary>
public class ResourceTransferTests
{
    /// <summary>Nave de dos tanques apilados: origen abajo, destino arriba.</summary>
    private static (Vessel Vessel, PartInstance Source, PartInstance Target) TwoTanks(
        string sourceId = "tank_2x8",
        string targetId = "tank_2x4")
    {
        var vessel = new Vessel("Dos tanques");
        var source = vessel.AddPart(PartCatalog.Require(sourceId), 0, 0);
        var target = vessel.AddPart(PartCatalog.Require(targetId), 0, 8);
        return (vessel, source, target);
    }

    [Fact]
    public void TransferirMasDeLoQueCabe_LlenaElDestino_YSobraEnOrigen()
    {
        var (vessel, source, target) = TwoTanks();

        // El origen arranca lleno (45 t, capacidad del tanque 2x8 desde el ítem
        // 400: 50 t húmedas de la fila #904 menos 5 t secas) y el destino se
        // vacía para que haya lugar justo para su capacidad (18 t). Se piden
        // 20 t: más de lo que cabe en el destino.
        target.Fuel = 0;

        TransferResult result = vessel.TransferBetweenTanks(
            source.Id, target.Id, ResourceId.Fuel, 20.0);

        Assert.Equal(18.0, result.Moved, 9);
        Assert.Null(result.Rejection);
        Assert.Equal(18.0, target.Fuel, 9);
        Assert.Equal(45.0 - 18.0, source.Fuel, 9);
    }

    [Fact]
    public void Transferir_ConservaLaMasaYElCombustibleTotales()
    {
        var (vessel, source, target) = TwoTanks();
        target.Fuel = 0;

        double massBefore = vessel.TotalMass;
        double fuelBefore = vessel.FuelMass;
        double sourceFuelBefore = source.Fuel;

        TransferResult result = vessel.TransferBetweenTanks(
            source.Id, target.Id, ResourceId.Fuel, 1.0);

        Assert.Equal(1.0, result.Moved, 9);
        Assert.Null(result.Rejection);

        // Solo cambio la distribucion.
        Assert.Equal(fuelBefore, vessel.FuelMass, 9);
        Assert.Equal(massBefore, vessel.TotalMass, 9);
        Assert.Equal(1.0, target.Fuel, 9);
        Assert.Equal(sourceFuelBefore - 1.0, source.Fuel, 9);
    }

    [Fact]
    public void TransferirAUnaPiezaSinCapacidad_SeRechazaSinTocarNada()
    {
        var vessel = new Vessel("Tanque y puntal");
        var source = vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        var strut = vessel.AddPart(PartCatalog.Require("strut_1x1"), 0, 4);

        double sourceFuelBefore = source.Fuel;
        double massBefore = vessel.TotalMass;

        TransferResult result = vessel.TransferBetweenTanks(
            source.Id, strut.Id, ResourceId.Fuel, 1.0);

        Assert.Equal(0.0, result.Moved, 9);
        Assert.False(string.IsNullOrWhiteSpace(result.Rejection));

        // El rechazo no deja rastro: ni cantidades ni masa.
        Assert.Equal(sourceFuelBefore, source.Fuel, 9);
        Assert.Equal(0.0, strut.Amount(ResourceId.Fuel), 9);
        Assert.Equal(massBefore, vessel.TotalMass, 9);
    }

    [Fact]
    public void TransferirASiMisma_SeRechaza()
    {
        var vessel = new Vessel("Un tanque");
        var tank = vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);

        double fuelBefore = tank.Fuel;

        TransferResult result = vessel.TransferBetweenTanks(
            tank.Id, tank.Id, ResourceId.Fuel, 1.0);

        Assert.Equal(0.0, result.Moved, 9);
        Assert.False(string.IsNullOrWhiteSpace(result.Rejection));
        Assert.Equal(fuelBefore, tank.Fuel, 9);
    }

    /// <summary>
    /// El destino nace lleno y nadie lo vacia: lo almacenado iguala su capacidad,
    /// el espacio libre es exactamente cero y el trasvase se rechaza antes de
    /// calcular cuanto mover.
    /// </summary>
    [Fact]
    public void TransferirAUnDestinoExactamenteLleno_SeRechazaSinTocarNada()
    {
        var (vessel, source, target) = TwoTanks();
        double capacity = target.Definition.ResourceCapacity(ResourceId.Fuel);

        // Las piezas arrancan llenas (PartInstance asigna la capacidad de la
        // definicion), asi que el destino esta lleno sin preparar nada.
        Assert.Equal(capacity, target.Fuel, 9);
        Assert.Equal(18.0, capacity, 9);

        double sourceFuelBefore = source.Fuel;
        double massBefore = vessel.TotalMass;

        TransferResult result = vessel.TransferBetweenTanks(
            source.Id, target.Id, ResourceId.Fuel, 1.0);

        Assert.Equal(0.0, result.Moved, 9);
        Assert.Equal("El destino ya está lleno.", result.Rejection);

        // El rechazo no deja rastro: ni cantidades ni masa.
        Assert.Equal(sourceFuelBefore, source.Fuel, 9);
        Assert.Equal(18.0, target.Fuel, 9);
        Assert.Equal(massBefore, vessel.TotalMass, 9);
    }

    [Fact]
    public void TransferirMasDeLoQueHay_MueveSoloLoDisponible()
    {
        var (vessel, source, target) = TwoTanks();
        source.Fuel = 0.5;
        target.Fuel = 0;

        TransferResult result = vessel.TransferBetweenTanks(
            source.Id, target.Id, ResourceId.Fuel, 10.0);

        Assert.Equal(0.5, result.Moved, 9);
        Assert.Null(result.Rejection);
        Assert.Equal(0.0, source.Fuel, 9);
        Assert.Equal(0.5, target.Fuel, 9);
    }
}
