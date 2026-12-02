using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el booster de combustible sólido: mientras no enciende no empuja,
/// encendido entrega su empuje completo sin importar el acelerador, no hay forma
/// de apagarlo y al agotar la carga deja de empujar para siempre.
///
/// Se mira a través de la interfaz pública de la nave y de
/// <see cref="BoosterRules"/>; el estado del booster no se toca por dentro.
/// </summary>
public class BoosterTests
{
    private const string BoosterId = "booster_solid_1x2";

    /// <summary>
    /// Nave de prueba: booster abajo, separador y cápsula arriba. El separador
    /// deja la cápsula en otra etapa, así que la etapa activa es la del booster;
    /// y como el separador no hace de tapa, el booster puede encender.
    /// </summary>
    private static Vessel BoosterVessel()
    {
        var vessel = new Vessel("Cohete con booster");
        vessel.AddPart(PartCatalog.Require(BoosterId), 0, 0);
        vessel.AddPart(PartCatalog.Require("decoupler_2x1"), 0, 2);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 3);
        return vessel;
    }

    private static PartInstance Booster(Vessel vessel)
        => vessel.Parts.First(p => p.Definition.Id == BoosterId);

    /// <summary>
    /// Empuje del booster declarado en el catálogo, en toneladas-fuerza. Sale
    /// del catálogo y no de una constante para que el balance viva en un solo
    /// lugar.
    /// </summary>
    private static double BoosterThrust => PartCatalog.Require(BoosterId).Thrust;

    [Fact]
    public void UnBoosterIgnorado_NoEmpuja()
    {
        var vessel = BoosterVessel();
        PartInstance booster = Booster(vessel);
        var body = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia);

        Assert.False(BoosterRules.Ignited(booster));
        Assert.Equal(0.0, BoosterRules.Burned(booster), 9);

        // Ni en la interfaz de empuje de la nave ni al aplicar la fuerza: un
        // booster que nadie encendió es masa muerta.
        Assert.Equal(0.0, vessel.ActiveThrust, 9);
        Assert.Equal(0.0, vessel.CurrentThrust(1.0), 9);
        Assert.Equal(0.0, vessel.MassFlow, 9);

        vessel.ApplyThrust(body, 1.0);

        Assert.Equal(0.0, body.AccumulatedForce.Magnitude, 9);

        // Tampoco se consume su carga si nadie lo encendió.
        Assert.Equal(0.0, vessel.ConsumeFuel(1.0, 10.0), 9);
        Assert.Equal(PartCatalog.Require(BoosterId).FuelCapacity, booster.Fuel, 9);
    }

    [Fact]
    public void UnBoosterEncendido_EmpujaAlMaximoSinImportarElAcelerador()
    {
        var vessel = BoosterVessel();
        PartInstance booster = Booster(vessel);

        vessel.SetEngines(true);

        // Con la carga entera y sin motor líquido en la etapa, el empuje es el
        // del booster a cualquier acelerador, incluido el cero.
        Assert.True(BoosterRules.Ignited(booster));
        Assert.Equal(BoosterThrust, vessel.ActiveThrust, 9);
        Assert.Equal(BoosterThrust, vessel.CurrentThrust(0.0), 9);
        Assert.Equal(BoosterThrust, vessel.CurrentThrust(0.25), 9);
        Assert.Equal(BoosterThrust, vessel.CurrentThrust(1.0), 9);

        // La fuerza aplicada al cuerpo también es la completa con el acelerador
        // en cero: 60 tf son 60 × 9,8 unidades de fuerza.
        var body = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia);
        vessel.ApplyThrust(body, 0.0);

        Assert.Equal(BoosterThrust * MathUtil.G0, body.AccumulatedForce.Magnitude, 6);

        // El acelerador sí modula al motor líquido que comparte la etapa: el
        // booster aporta su parte fija y el Kolibri la suya.
        var mixta = new Vessel("Mixta");
        mixta.AddPart(PartCatalog.Require(BoosterId), 0, 0);
        mixta.AddPart(PartCatalog.Require("engine_kolibri"), 1, 0);
        mixta.AddPart(PartCatalog.Require("tank_1x2"), 1, 1);
        mixta.SetEngines(true);

        double kolibri = PartCatalog.Require("engine_kolibri").Thrust;

        Assert.Equal(BoosterThrust, mixta.CurrentThrust(0.0), 9);
        Assert.Equal(BoosterThrust + kolibri / 2.0, mixta.CurrentThrust(0.5), 9);
        Assert.Equal(BoosterThrust + kolibri, mixta.CurrentThrust(1.0), 9);
    }

    [Fact]
    public void UnBoosterEncendido_NoSeApaga()
    {
        var vessel = BoosterVessel();
        PartInstance booster = Booster(vessel);

        vessel.SetEngines(true);
        double cargaInicial = booster.Fuel;

        // Pedir "motores apagados" no lo apaga: la ignición es única.
        vessel.SetEngines(false);

        Assert.True(BoosterRules.Ignited(booster));
        Assert.True(BoosterRules.IsBurning(booster));
        Assert.Equal(BoosterThrust, vessel.ActiveThrust, 9);
        Assert.Equal(BoosterThrust, vessel.CurrentThrust(0.0), 9);

        // Y sigue quemando aunque el acelerador esté en cero.
        Assert.True(vessel.ConsumeFuel(0.0, 5.0) > 0);
        Assert.True(booster.Fuel < cargaInicial);
        Assert.True(BoosterRules.IsBurning(booster));
        Assert.Equal(BoosterThrust, vessel.ActiveThrust, 9);

        // Apagar otra vez tampoco hace nada.
        vessel.SetEngines(false);

        Assert.True(BoosterRules.IsBurning(booster));
        Assert.Equal(BoosterThrust, vessel.ActiveThrust, 9);
    }

    [Fact]
    public void AgotadoElCombustible_DejaDeEmpujarYNoVuelveAEncender()
    {
        var vessel = BoosterVessel();
        PartInstance booster = Booster(vessel);
        double massBefore = vessel.TotalMass;

        vessel.SetEngines(true);

        // Casi toda la combustión: todavía empuja.
        vessel.ConsumeFuel(0.0, 29.0);

        Assert.True(BoosterRules.IsBurning(booster));
        Assert.Equal(BoosterThrust, vessel.ActiveThrust, 9);

        // Pasada la duración declarada la carga se agota y el empuje se corta.
        vessel.ConsumeFuel(0.0, 2.0);

        Assert.False(BoosterRules.IsBurning(booster));
        Assert.Equal(0.0, booster.Fuel, 9);
        Assert.Equal(PartCatalog.Require(BoosterId).BurnSeconds, BoosterRules.Burned(booster), 9);
        Assert.Equal(0.0, vessel.ActiveThrust, 9);
        Assert.Equal(0.0, vessel.CurrentThrust(1.0), 9);
        Assert.Equal(0.0, vessel.MassFlow, 9);
        Assert.True(vessel.TotalMass < massBefore, "el grano quemado tiene que dejar de pesar");

        // La ignición no se repite: encender otra vez no lo vuelve a prender.
        Assert.False(BoosterRules.CanIgnite(booster, out string reason));
        Assert.NotEmpty(reason);

        vessel.SetEngines(true);

        Assert.False(BoosterRules.IsBurning(booster));
        Assert.Equal(0.0, vessel.ActiveThrust, 9);

        // Y un paso más tampoco lo revive.
        Assert.Equal(0.0, vessel.ConsumeFuel(1.0, 10.0), 9);
        Assert.Equal(0.0, vessel.ActiveThrust, 9);
    }

    [Fact]
    public void ElBooster_SobreviveLaIdaYVueltaDelArchivoDePiezas()
    {
        // Una biblioteca guardada y releída tiene que devolver la misma pieza: si
        // el archivo se olvida de la condición de sólido o de la duración, el
        // booster volvería como un motor líquido que no se apaga nunca.
        PartDefinition original = PartCatalog.Require(BoosterId);
        var library = new PartLibrary(new[] { original });

        PartLibrary loaded = PartLibraryLoader.FromJson(PartLibraryLoader.ToJson(library));
        PartDefinition copy = loaded.Require(BoosterId);

        Assert.True(copy.SolidFuel);
        Assert.Equal(original.BurnSeconds, copy.BurnSeconds, 9);
        Assert.Equal(original.FuelCapacity, copy.FuelCapacity, 9);
        Assert.Equal(original, copy);
    }

    [Fact]
    public void UnBoosterSinDuracionEnElArchivo_SeRechaza()
    {
        const string json = """
            { "Version": 1, "Parts": [
              { "Id": "booster_roto", "DisplayName": "Booster roto", "Thrust": 60, "Isp": 225,
                "FuelCapacity": 8, "SolidFuel": true }
            ] }
            """;

        // Un booster sin duración empujaría para siempre: se corta al cargar.
        var error = Assert.Throws<PartLibraryException>(() => PartLibraryLoader.FromJson(json));

        Assert.Contains("booster_roto", error.Message);
        Assert.Contains("duración", error.Message);

        // Con la duración declarada la misma pieza se carga sin problema.
        const string valido = """
            { "Version": 1, "Parts": [
              { "Id": "booster_roto", "DisplayName": "Booster roto", "Thrust": 60, "Isp": 225,
                "FuelCapacity": 8, "SolidFuel": true, "BurnSeconds": 30 }
            ] }
            """;

        Assert.Equal(30.0, PartLibraryLoader.FromJson(valido).Require("booster_roto").BurnSeconds, 9);
    }
}
