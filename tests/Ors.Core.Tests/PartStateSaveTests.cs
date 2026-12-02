using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que el estado de la pieza que no es masa ni recurso sobreviva a
/// guardar y cargar: la carga eléctrica de una batería, la vectorización de un
/// motor con cardán, la bolsa plegada de un globo, el paracaídas desplegado, la
/// apertura de una partida escrita antes de que esos campos viajaran al archivo
/// y el recorte de una carga fuera de rango.
/// </summary>
public class PartStateSaveTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    private const string BatteryId = "battery_1x1";

    private const string GimbalEngineId = "engine_kolibri";

    private const string ParachuteId = "parachute_2x1";

    /// <summary>Altura de prueba dentro de la atmósfera terrestre, en metros.</summary>
    private const double AlturaEnAtmosfera = 5_000.0;

    private static FlightSimulator Launched(Vessel vessel)
    {
        var earth = World.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), new Vec2d(0, 1_500));
        return new FlightSimulator(World, vessel, earth, state);
    }

    private static Vessel VesselWithBattery()
    {
        var vessel = new Vessel("Batería");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require(BatteryId), 0, 2);
        return vessel;
    }

    private static PartInstance BatteryOf(Vessel vessel)
        => vessel.Parts.Single(part => part.Definition.Id == BatteryId);

    [Fact]
    public void UnaBateriaDrenada_SeGuardaDrenadaYNoReviveAlCargar()
    {
        Vessel vessel = VesselWithBattery();
        PartInstance battery = BatteryOf(vessel);

        // La batería arranca llena: se le sacan 95 de sus 120 unidades.
        double capacity = battery.Definition.PowerStorage;
        Assert.Equal(capacity, battery.Power, 9);
        Assert.Equal(95.0, vessel.DrainPower(95.0), 9);
        Assert.Equal(capacity - 95.0, battery.Power, 9);

        string json = SaveGameService.ToJson(SaveGameService.Capture(Launched(vessel)));
        Assert.Contains("\"Power\"", json, System.StringComparison.Ordinal);

        PartInstance reloaded = BatteryOf(SaveGameService.Load(json, World).Vessel);

        Assert.Equal(capacity - 95.0, reloaded.Power, 9);
        Assert.NotEqual(capacity, reloaded.Power, 9);
    }

    [Fact]
    public void LaVectorizacionSobreviveElGuardado()
    {
        var vessel = new Vessel("Motor con cardán");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        PartInstance engine = vessel.AddPart(PartCatalog.Require(GimbalEngineId), 0, 1);

        // El piloto apaga la vectorización y deja el cardán inclinado: el estado
        // del cardán viaja con la pieza y no se reconstruye al cargar.
        engine.GimbalOn = false;
        double angle = engine.Definition.GimbalRange * 0.75;
        engine.GimbalAngle = angle;

        string json = SaveGameService.ToJson(SaveGameService.Capture(Launched(vessel)));
        Assert.Contains("\"GimbalOn\": false", json, System.StringComparison.Ordinal);
        Assert.Contains("\"GimbalAngle\"", json, System.StringComparison.Ordinal);

        PartInstance reloaded = SaveGameService.Load(json, World).Vessel.Parts
            .Single(part => part.Definition.Id == GimbalEngineId);

        Assert.False(reloaded.GimbalOn);
        Assert.Equal(angle, reloaded.GimbalAngle, 12);
    }

    [Fact]
    public void UnParacaidasDesplegado_SeGuardaDesplegadoYVuelveDesplegado()
    {
        // Nave completa en descenso dentro de la atmósfera. El modo de vuelo es
        // el coherente con un paracaídas abierto —física, ni apoyada ni
        // destruida— y el área desplegada es la que la pieza aporta, así que el
        // estado no es un dato suelto: cambia el arrastre del vuelo.
        Vessel vessel = TestVessels.SingleStage();
        PartInstance parachute = vessel.AddPart(PartCatalog.Require(ParachuteId), 0, 8);
        Assert.False(parachute.ParachuteDeployed);
        Assert.False(vessel.DeployedParachuteArea > 0.0);

        vessel.DeployParachutes();
        Assert.True(parachute.ParachuteDeployed);
        Assert.Equal(parachute.Definition.ParachuteArea, vessel.DeployedParachuteArea, 9);
        Assert.False(vessel.HasUndeployedParachute);

        CelestialBody earth = World.Require("Earth");
        var position = new Vec2d(earth.Radius + AlturaEnAtmosfera, 0);
        var simulator = new FlightSimulator(
            World, vessel, earth, new OrbitalState(0, position, new Vec2d(0, -80)));
        Assert.Equal(FlightMode.Physics, simulator.Mode);

        string json = SaveGameService.ToJson(SaveGameService.Capture(simulator));
        Assert.Contains("\"ParachuteDeployed\": true", json, System.StringComparison.Ordinal);

        FlightSimulator loaded = SaveGameService.Load(json, World);

        Assert.Equal(FlightMode.Physics, loaded.Mode);
        PartInstance reloaded = loaded.Vessel.Parts.Single(part => part.Definition.HasParachute);
        Assert.True(reloaded.ParachuteDeployed);
        Assert.False(loaded.Vessel.HasUndeployedParachute);
        Assert.Equal(
            parachute.Definition.ParachuteArea,
            loaded.Vessel.DeployedParachuteArea,
            9);
    }

    [Fact]
    public void UnaPartidaSinLosCamposNuevos_AbreConLosValoresPorDefecto()
    {
        // Así se escribía una partida versión 2 antes de que la carga y la
        // vectorización viajaran al archivo: sin Power, sin GimbalOn y sin
        // GimbalAngle. Al abrirla cada pieza queda con el valor de su
        // constructor: la batería llena y el cardán encendido en cero.
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "PositionX": 414970,
              "VelocityY": 1500,
              "Vessel": {
                "Name": "Vieja",
                "Parts": [
                  { "DefinitionId": "battery_1x1" },
                  { "DefinitionId": "engine_kolibri" }
                ]
              }
            }
            """;

        Vessel loaded = SaveGameService.Load(json, World).Vessel;

        PartInstance battery = BatteryOf(loaded);
        Assert.Equal(120.0, battery.Definition.PowerStorage, 9);
        Assert.Equal(battery.Definition.PowerStorage, battery.Power, 9);

        PartInstance engine = loaded.Parts.Single(part => part.Definition.Id == GimbalEngineId);
        Assert.True(engine.GimbalOn);
        Assert.Equal(0.0, engine.GimbalAngle, 9);
    }

    [Fact]
    public void UnGloboPlegado_SeGuardaPlegadoYNoSeInflaSolo()
    {
        var vessel = new Vessel("Globo");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        PartInstance balloon = vessel.AddPart(PartCatalog.Require("balloon_2x2"), 0, 2);

        // El piloto pliega la bolsa: se purga el globo pero la reserva queda
        // entera, así que el gas no es lo que distingue la bolsa llena de la
        // plegada y el estado tiene que viajar aparte.
        Assert.True(BalloonRules.TryDeflate(balloon, out string reason), reason);
        Assert.False(BalloonRules.IsInflated(balloon));
        double gas = BalloonRules.RemainingGas(balloon);
        Assert.Equal(BalloonRules.InflationSeconds, gas, 9);

        string json = SaveGameService.ToJson(SaveGameService.Capture(Launched(vessel)));
        Assert.Contains("\"BalloonVented\": true", json, System.StringComparison.Ordinal);

        PartInstance reloaded = SaveGameService.Load(json, World).Vessel.Parts
            .Single(part => BalloonRules.IsBalloon(part.Definition));

        Assert.False(BalloonRules.IsInflated(reloaded));
        Assert.Equal(gas, BalloonRules.RemainingGas(reloaded), 9);
    }

    [Fact]
    public void UnaCargaFueraDeRango_SeRecortaAlCargar()
    {
        Vessel vessel = VesselWithBattery();
        PartInstance battery = BatteryOf(vessel);
        double capacity = battery.Definition.PowerStorage;
        vessel.DrainPower(95.0);

        string json = SaveGameService.ToJson(SaveGameService.Capture(Launched(vessel)));
        Assert.Contains("\"Power\"", json, System.StringComparison.Ordinal);

        // Por encima de la capacidad: la pieza no puede guardar más energía de
        // la que entra, así que la carga se recorta a la capacidad.
        string porEncima = System.Text.RegularExpressions.Regex.Replace(
            json, "\"Power\":\\s*[0-9.eE+-]+", "\"Power\": 999");
        Assert.Equal(
            capacity,
            BatteryOf(SaveGameService.Load(porEncima, World).Vessel).Power,
            9);

        // Negativa: una batería no puede deber energía, así que la carga se
        // recorta a cero.
        string negativa = System.Text.RegularExpressions.Regex.Replace(
            json, "\"Power\":\\s*[0-9.eE+-]+", "\"Power\": -40");
        Assert.Equal(
            0.0,
            BatteryOf(SaveGameService.Load(negativa, World).Vessel).Power,
            9);
    }
}
