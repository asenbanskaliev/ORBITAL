using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que cada recurso de una pieza viaje al guardado y vuelva al cargar,
/// que las partidas version 1 sigan abriendo por el alias de combustible y que
/// un recurso o una cantidad invalidos se rechacen con un mensaje claro.
/// </summary>
public class ResourceSaveTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    private static FlightSimulator Launched(Vessel vessel)
    {
        var earth = World.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), new Vec2d(0, 1_500));
        return new FlightSimulator(World, vessel, earth, state);
    }

    [Fact]
    public void GuardarYCargar_ConservaElMapaDeRecursos()
    {
        var vessel = TestVessels.TwoStage();
        List<PartInstance> tanks = vessel.Parts.Where(part => part.Definition.Id == "tank_2x4").ToList();

        // Un tanque vacio, uno a medias y uno lleno: el mapa tiene que conservar
        // los tres, porque el constructor de la pieza la deja llena y un cero que
        // no viaja en el archivo volveria como capacidad completa.
        tanks[0].SetAmount(ResourceId.Fuel, 0.0);
        tanks[1].SetAmount(ResourceId.Fuel, 3.5);

        var sim = Launched(vessel);
        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));

        Assert.Contains("\"Resources\"", json, System.StringComparison.Ordinal);

        // En la version 2 el mapa es la unica copia: el escalar heredado ya no se
        // escribe, asi que un archivo nuevo no puede contradecirse.
        using (System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(json))
        {
            System.Text.Json.JsonElement firstPart = document.RootElement
                .GetProperty("Vessel")
                .GetProperty("Parts")[0];

            Assert.True(firstPart.TryGetProperty("Resources", out _));
            Assert.False(firstPart.TryGetProperty("Fuel", out _));
        }

        FlightSimulator loaded = SaveGameService.Load(json, World);
        List<PartInstance> loadedTanks = loaded.Vessel.Parts
            .Where(part => part.Definition.Id == "tank_2x4")
            .ToList();

        Assert.Equal(3, loadedTanks.Count);
        Assert.Equal(0.0, loadedTanks[0].Amount(ResourceId.Fuel), 9);
        Assert.Equal(3.5, loadedTanks[1].Amount(ResourceId.Fuel), 9);
        Assert.Equal(tanks[2].Definition.FuelCapacity, loadedTanks[2].Amount(ResourceId.Fuel), 9);
    }

    [Fact]
    public void UnaPartidaVersion1_SeLeePorElAliasDeCombustible()
    {
        // Asi se veia una partida antes de que existiera el mapa: solo el escalar.
        const string json = """
            {
              "Version": 1,
              "BodyCodeName": "Earth",
              "PositionX": 414970,
              "VelocityY": 1500,
              "Mode": "Physics",
              "Vessel": {
                "Name": "Vieja",
                "Parts": [
                  { "DefinitionId": "engine_hawk", "Fuel": 0.0 },
                  { "DefinitionId": "tank_2x4", "Fuel": 2.25 },
                  { "DefinitionId": "capsule_small", "Fuel": 0.0 }
                ]
              }
            }
            """;

        FlightSimulator loaded = SaveGameService.Load(json, World);

        PartInstance tank = loaded.Vessel.Parts.Single(part => part.Definition.Id == "tank_2x4");
        Assert.Equal(2.25, tank.Amount(ResourceId.Fuel), 9);
    }

    [Fact]
    public void UnRecursoDesconocido_SeRechazaConSuNombre()
    {
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "PositionX": 414970,
              "VelocityY": 1500,
              "Vessel": {
                "Name": "Rara",
                "Parts": [
                  { "DefinitionId": "tank_2x4", "Resources": { "Plutonio": 1.0 } }
                ]
              }
            }
            """;

        var error = Assert.Throws<SaveGameException>(() => SaveGameService.Load(json, World));

        Assert.Contains("Plutonio", error.Message, System.StringComparison.Ordinal);
    }

    [Fact]
    public void UnaCantidadNegativa_SeRechaza()
    {
        // Una cantidad infinita no se puede expresar en JSON: el lector la rechaza
        // como archivo invalido antes de llegar a esta validacion, que igual la
        // cubre para cualquier codigo que arme el objeto en memoria.
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "PositionX": 414970,
              "VelocityY": 1500,
              "Vessel": {
                "Name": "Rota",
                "Parts": [
                  { "DefinitionId": "tank_2x4", "Resources": { "Fuel": -1.0 } }
                ]
              }
            }
            """;

        var error = Assert.Throws<SaveGameException>(() => SaveGameService.Load(json, World));

        Assert.Contains("Fuel", error.Message, System.StringComparison.Ordinal);
        Assert.Contains("negativa", error.Message, System.StringComparison.Ordinal);
    }
}
