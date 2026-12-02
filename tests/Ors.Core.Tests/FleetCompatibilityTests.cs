using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que un archivo suelto del formato anterior se pueda abrir por la
/// ruta de flota. Al subir el formato a la version 2, la comprobacion de
/// version por igualdad dejaba afuera las partidas viejas.
/// </summary>
public class FleetCompatibilityTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    [Fact]
    public void UnArchivoV1Suelto_SeAbreComoFlotaDeUnaNave()
    {
        var earth = World.Require("Earth");
        var sim = new FlightSimulator(
            World,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 20_000, 0), new Vec2d(0, 500)));

        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));

        // Se simula el formato anterior: version 1 y sin mapa de recursos.
        string viejo = System.Text.RegularExpressions.Regex.Replace(
            json,
            "\"Version\":\\s*\\d+",
            "\"Version\": 1");
        viejo = System.Text.RegularExpressions.Regex.Replace(
            viejo,
            ",\\s*\"Resources\":\\s*\\{[^}]*\\}",
            string.Empty);

        FleetSaveFile file = FleetSaveService.FromJson(viejo);

        Assert.Single(file.Vessels);
        Assert.Equal(1, file.Vessels[0].Version);
    }

    /// <summary>
    /// Una partida version 1 guardaba el combustible como escalar
    /// <c>Fuel</c> por pieza, sin mapa de recursos. Abierta por la puerta de
    /// flota tiene que llegar al vuelo con ese combustible: la nave se
    /// reconstruye reescribiendo cada pieza a JSON, asi que el escalar tiene que
    /// sobrevivir a esa reescritura (item 510).
    /// </summary>
    [Fact]
    public void UnaPartidaV1ConElEscalarFuel_SeAbrePorLaPuertaDeFlotaSinPerderCombustible()
    {
        // Asi se veia una partida antes de que existiera el mapa de recursos.
        const string viejo = """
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

        FleetSaveFile file = FleetSaveService.FromJson(viejo);
        List<FlightSimulator> loaded = FleetSaveService.Restore(file, World);

        // La puerta no sube la version del contenido que leyo.
        Assert.Equal(1, file.Vessels[0].Version);

        PartInstance tank = loaded.Single().Vessel.Parts
            .Single(part => part.Definition.Id == "tank_2x4");

        Assert.Equal(2.25, tank.Amount(ResourceId.Fuel), 9);
    }
}
