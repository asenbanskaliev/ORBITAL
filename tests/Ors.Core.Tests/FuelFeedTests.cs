using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que el combustible se alimente por conectividad y no solo por
/// etapa.
///
/// Antes, un motor solo podia tomar de los tanques de su propia etapa: un
/// tanque unido mas arriba no alimentaba nada y un motor central quedaba
/// bloqueado. Ahora una pieza alimenta si sigue unida a la nave, y la etapa
/// activa funciona como preferencia de orden, no como candado.
/// </summary>
public class FuelFeedTests
{
    [Fact]
    public void UnMotorTomaCombustibleDeUnTanqueDeOtraEtapa()
    {
        var vessel = new Vessel("Alimentada por la estructura");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        var tanqueInferior = vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 6);
        var tanqueSuperior = vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 7);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 11);
        vessel.SetEngines(true);

        // La etapa activa queda seca a proposito: solo el tanque de arriba
        // tiene combustible, y sigue unido a la nave.
        tanqueInferior.Fuel = 0;

        Assert.Equal(0, vessel.ActiveStageIndex);
        Assert.Equal(1, tanqueSuperior.StageIndex);
        Assert.True(tanqueSuperior.Fuel > 0);
        Assert.False(vessel.HasFuelInActiveStage);

        double antes = tanqueSuperior.Fuel;
        double flujo = vessel.MassFlow;
        double consumido = vessel.ConsumeFuel(1.0, 1.0);

        // El motor de la etapa 0 consume igual: el tanque alcanzable de la
        // etapa 1 lo alimenta.
        Assert.True(flujo > 0, "el motor tiene que poder tomar de un tanque de otra etapa");
        Assert.Equal(flujo, consumido, 9);
        Assert.Equal(antes - flujo, tanqueSuperior.Fuel, 9);
        Assert.Equal(antes - flujo, vessel.FuelMass, 9);
        Assert.True(vessel.ActiveThrust > 0, "el motor tiene que empujar con ese combustible");
        Assert.True(vessel.CurrentThrust(1.0) > 0);
    }

    [Fact]
    public void LaEtapaActivaSeConsumePrimero()
    {
        var vessel = TestVessels.TwoStage();

        var etapaActiva = vessel.Parts
            .Where(p => p.StageIndex == vessel.ActiveStageIndex && p.Fuel > 0)
            .ToList();
        var otrasEtapas = vessel.Parts
            .Where(p => p.StageIndex != vessel.ActiveStageIndex && p.Fuel > 0)
            .ToList();

        double activaAntes = etapaActiva.Sum(p => p.Fuel);
        double otrasAntes = otrasEtapas.Sum(p => p.Fuel);

        Assert.True(activaAntes > 0);
        Assert.True(otrasAntes > 0);

        double consumido = vessel.ConsumeFuel(1.0, 10.0);

        // La etapa activa se vacia antes de tocar los tanques de arriba: la
        // preferencia ordena el drenaje, no lo restringe.
        Assert.True(consumido > 0);
        Assert.Equal(activaAntes - consumido, etapaActiva.Sum(p => p.Fuel), 9);
        Assert.Equal(otrasAntes, otrasEtapas.Sum(p => p.Fuel), 9);
    }

    [Fact]
    public void UnTanqueDesprendidoNoAlimentaNada()
    {
        var vessel = TestVessels.SingleStage();
        var tanque = vessel.Parts.First(p => p.Definition.Id == "tank_2x4");

        // Una pieza desprendida pierde la conectividad: ya no forma parte de
        // la nave y su combustible deja de estar disponible.
        tanque.Attached = false;
        vessel.RecalculateMassProperties();

        double combustibleAntes = tanque.Fuel;

        Assert.Equal(0.0, vessel.FuelMass, 9);
        Assert.Equal(0.0, vessel.ActiveThrust, 9);
        Assert.Equal(0.0, vessel.CurrentThrust(1.0), 9);

        var body = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia);
        vessel.ApplyThrust(body, 1.0);

        Assert.Equal(0.0, body.AccumulatedForce.Magnitude, 9);
        Assert.Equal(0.0, vessel.ConsumeFuel(1.0, 1.0), 9);
        Assert.Equal(combustibleAntes, tanque.Fuel, 9);
    }

    [Fact]
    public void SinCombustibleAlcanzableElMotorSeApaga()
    {
        var vessel = TestVessels.SingleStage();
        var motor = vessel.Parts.First(p => p.Definition.Id == "engine_hawk");
        double combustible = vessel.FuelMass;

        Assert.True(combustible > 0);

        // Un paso largo agota todo lo que la nave puede entregar: el motor se
        // queda sin combustible y se apaga solo, como antes.
        double consumido = vessel.ConsumeFuel(1.0, 1_000.0);

        Assert.Equal(combustible, consumido, 9);
        Assert.Equal(0.0, vessel.FuelMass, 9);
        Assert.False(motor.EngineOn);
        Assert.False(vessel.HasFuelInActiveStage);
        Assert.Equal(0.0, vessel.ActiveThrust, 9);
        Assert.Equal(0.0, vessel.ConsumeFuel(1.0, 1.0), 9);
    }
}
