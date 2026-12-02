using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la tubería de combustible: la pieza que une dos tanques de forma
/// explícita y cuyo recorrido sí alcanza un tanque separado por un hueco.
///
/// Ojo con el alcance de lo que se mide: el drenaje real arma la lista con todo
/// tanque unido, así que la pieza <b>no</b> agrega combustible alcanzable; sólo
/// manda esos tanques al final del orden. Estas pruebas fijan la consulta y el
/// orden, no una vía de alimentación nueva (ver <c>TODO.md</c>, ítem 52).
/// </summary>
public class FuelPipeTests
{
    /// <summary>
    /// Nave con el motor en la etapa 0 y un tanque en la etapa 1 separado del
    /// separador por un hueco de una unidad de rejilla. La tubería es lo único
    /// que puede cruzar ese hueco, y se coloca justo ahí.
    ///
    /// Rejilla de abajo hacia arriba: motor 2×2 en y 0..2, tanque 2×4 en
    /// y 2..6, separador 2×1 en y 6..7, hueco en y 7..8, tanque 2×4 en y 8..12.
    /// </summary>
    private static (Vessel Vessel, PartInstance Engine, PartInstance TankInActiveStage, PartInstance TankInOtherStage)
        Build(bool withPipe)
    {
        var vessel = new Vessel("Tubería");

        var motor = vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        var tanqueActivo = vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 6);

        if (withPipe)
        {
            vessel.AddPart(PartCatalog.Require("fuel_pipe_1x1"), 0, 7);
        }

        var tanqueLejano = vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 8);
        vessel.SetEngines(true);

        return (vessel, motor, tanqueActivo, tanqueLejano);
    }

    [Fact]
    public void UnaTuberia_EsReconocidaComoTal()
    {
        PartDefinition tuberia = PartCatalog.Require("fuel_pipe_1x1");

        Assert.True(FuelPipeRules.IsPipe(tuberia));
        Assert.Equal(PartCategory.Structural, tuberia.Category);

        // Es una pieza de estructura: pesa poco y no aporta empuje ni carga.
        Assert.True(tuberia.DryMass > 0);
        Assert.Equal(0.0, tuberia.Thrust);
        Assert.Equal(0.0, tuberia.FuelCapacity);

        // Ni una estructura común ni un tanque se confunden con una tubería.
        Assert.False(FuelPipeRules.IsPipe(PartCatalog.Require("strut_1x1")));
        Assert.False(FuelPipeRules.IsPipe(PartCatalog.Require("tank_2x4")));
    }

    [Fact]
    /// <summary>
    /// Sin tubería no hay tanques alcanzables *por tubería*. Ojo con el alcance:
    /// la alimentación sigue siendo por conectividad, así que un tanque de otra
    /// etapa unido a la nave sí alimenta; lo que esta prueba fija es que la
    /// tubería no aporta nada cuando no está. El nombre anterior prometía de más.
    /// </summary>
    public void SinTuberia_LaTuberiaNoAportaNingunTanque()
    {
        var (vessel, motor, _, tanqueLejano) = Build(withPipe: false);

        Assert.Equal(0, vessel.ActiveStageIndex);
        Assert.Equal(1, tanqueLejano.StageIndex);
        Assert.DoesNotContain(vessel.Parts, p => FuelPipeRules.IsPipe(p.Definition));

        // Sin pieza de tubería no hay camino nuevo: la consulta no inventa
        // alcance por el solo hecho de que las dos piezas sean de la nave.
        Assert.Empty(FuelPipeRules.ReachableThroughPipes(vessel, motor));

        // Y la regla de conectividad sigue como estaba: el tanque unido a la
        // nave alimenta por la unión aunque esté en otra etapa. Lo que la
        // tubería no hace, sin pieza, es abrir el camino alternativo.
        Assert.True(vessel.HasReachableFuel);
    }

    [Fact]
    public void ConTuberia_ElRecorridoAlcanzaElTanqueDelOtroLadoDelHueco()
    {
        var (vessel, motor, tanqueActivo, tanqueLejano) = Build(withPipe: true);

        Assert.Equal(0, vessel.ActiveStageIndex);
        Assert.Equal(1, tanqueLejano.StageIndex);

        var alcanzados = FuelPipeRules.ReachableThroughPipes(vessel, motor);

        Assert.Single(alcanzados);
        Assert.Equal(tanqueLejano.Id, alcanzados[0].Id);

        // Y el combustible llega de verdad: se seca la etapa activa y el motor
        // sigue consumiendo del tanque que cuelga de la tubería.
        tanqueActivo.Fuel = 0;
        double antes = tanqueLejano.Fuel;
        double flujo = vessel.MassFlow;

        Assert.True(flujo > 0);
        Assert.False(vessel.HasFuelInActiveStage);

        double consumido = vessel.ConsumeFuel(1.0, 1.0);

        Assert.Equal(flujo, consumido, 9);
        Assert.Equal(antes - flujo, tanqueLejano.Fuel, 9);
    }

    [Fact]
    public void LaEtapaActivaSigueTeniendoPrioridad()
    {
        var (vessel, motor, tanqueActivo, tanqueLejano) = Build(withPipe: true);

        // El tanque lejano es alcanzable con la tubería puesta: lo que se mide
        // acá es el orden de consumo, no la existencia del camino.
        Assert.Equal(tanqueLejano.Id, Assert.Single(FuelPipeRules.ReachableThroughPipes(vessel, motor)).Id);

        double activoAntes = tanqueActivo.Fuel;
        double lejanoAntes = tanqueLejano.Fuel;

        double consumido = vessel.ConsumeFuel(1.0, 1.0);

        Assert.True(consumido > 0);

        // La etapa activa se vacía antes de tocar lo que llega por la tubería.
        Assert.Equal(activoAntes - consumido, tanqueActivo.Fuel, 9);
        Assert.Equal(lejanoAntes, tanqueLejano.Fuel, 9);
    }
}
