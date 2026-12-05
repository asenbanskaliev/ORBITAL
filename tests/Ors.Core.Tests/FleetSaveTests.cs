using System.Reflection;
using System.Text.Json;
using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el guardado y la carga de una flota completa: cantidad de naves,
/// tiempo, posicion, masa, cuerpo central y combustible deben sobrevivir al
/// viaje por JSON, y los archivos viejos de una sola nave deben seguir abriendo.
/// </summary>
public class FleetSaveTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    private static FlightSimulator InOrbit(Vessel vessel, CelestialBody body, double altitude)
    {
        var state = new OrbitalState(0, new Vec2d(body.Radius + altitude, 0), Vec2d.Zero);
        var simulator = new FlightSimulator(World, vessel, body, state);
        simulator.SetOrbit(altitude);
        return simulator;
    }

    private static VesselFleet FleetOf(params FlightSimulator[] simulators)
    {
        var fleet = new VesselFleet(World);

        foreach (var simulator in simulators)
        {
            fleet.Adopt(simulator);
        }

        return fleet;
    }

    [Fact]
    public void GuardarYCargar_ConservaCantidadTiempoPosicionYMasaDeDosNaves()
    {
        var earth = World.Require("Earth");
        var first = InOrbit(TestVessels.TwoStage(), earth, 100_000);
        first.AdvancePhysics(12.0);
        var second = InOrbit(TestVessels.SingleStage(), earth, 250_000);
        second.AdvancePhysics(7.5);

        var fleet = FleetOf(first, second);
        string json = FleetSaveService.ToJson(FleetSaveService.Capture(fleet));
        var loaded = FleetSaveService.Restore(FleetSaveService.FromJson(json), World);

        Assert.Equal(2, loaded.Count);

        var before = new[] { first, second };
        for (int i = 0; i < before.Length; i++)
        {
            Assert.Equal(before[i].Time, loaded[i].Time, 6);
            Assert.Equal(before[i].RigidBody.Position.X, loaded[i].RigidBody.Position.X, 3);
            Assert.Equal(before[i].RigidBody.Position.Y, loaded[i].RigidBody.Position.Y, 3);
            Assert.Equal(before[i].Vessel.TotalMass, loaded[i].Vessel.TotalMass, 6);
        }

        Assert.Contains("\"Vessels\"", json);

        // El sobre no declara version propia: la declara cada nave, que es el
        // unico duenio del formato de vuelo (item 473).
        using JsonDocument document = JsonDocument.Parse(json);
        Assert.False(
            document.RootElement.TryGetProperty("Version", out _),
            "la raiz del sobre no declara version");
        Assert.All(
            document.RootElement.GetProperty("Vessels").EnumerateArray(),
            vessel => Assert.Equal(
                SaveGameService.CurrentVersion,
                vessel.GetProperty("Version").GetInt32()));
    }

    [Fact]
    public void GuardarYCargar_UnaSolaNave()
    {
        var earth = World.Require("Earth");
        var simulator = InOrbit(TestVessels.TwoStage(), earth, 120_000);
        simulator.AdvancePhysics(5.0);

        string json = FleetSaveService.ToJson(FleetSaveService.Capture(FleetOf(simulator)));
        var loaded = FleetSaveService.Restore(FleetSaveService.FromJson(json), World);

        Assert.Single(loaded);
        Assert.Equal(simulator.Time, loaded[0].Time, 6);
        Assert.Equal(simulator.RigidBody.Position.X, loaded[0].RigidBody.Position.X, 3);
        Assert.Equal(simulator.RigidBody.Position.Y, loaded[0].RigidBody.Position.Y, 3);
    }

    [Fact]
    public void GuardarYCargar_ConservaElCuerpoCentralDeCadaNave()
    {
        var earth = World.Require("Earth");
        var moon = World.Require("Moon");
        var first = InOrbit(TestVessels.SingleStage(), earth, 150_000);
        first.AdvancePhysics(3.0);
        var second = InOrbit(TestVessels.SingleStage(), moon, 100_000);
        second.AdvancePhysics(4.0);

        string json = FleetSaveService.ToJson(FleetSaveService.Capture(FleetOf(first, second)));
        var loaded = FleetSaveService.Restore(FleetSaveService.FromJson(json), World);

        Assert.Equal(2, loaded.Count);
        Assert.Equal("Earth", loaded[0].CurrentBody.CodeName);
        Assert.Equal("Moon", loaded[1].CurrentBody.CodeName);
        Assert.Equal(second.RigidBody.Position.Magnitude, loaded[1].RigidBody.Position.Magnitude, 3);
    }

    [Fact]
    public void GuardarYCargar_ConservaElCombustibleDeCadaNave()
    {
        var earth = World.Require("Earth");
        var first = InOrbit(TestVessels.TwoStage(), earth, 100_000);
        double firstCapacity = first.Vessel.Parts.Sum(p => p.Definition.FuelCapacity);
        first.Throttle = 1.0;
        first.AdvancePhysics(3.0);
        var second = InOrbit(TestVessels.SingleStage(), earth, 200_000);
        double secondCapacity = second.Vessel.Parts.Sum(p => p.Definition.FuelCapacity);
        second.Throttle = 1.0;
        second.AdvancePhysics(2.0);

        double firstFuel = first.Vessel.FuelMass;
        double secondFuel = second.Vessel.FuelMass;
        Assert.True(firstFuel < firstCapacity, "el primer vuelo deberia haber consumido combustible");
        Assert.True(secondFuel < secondCapacity, "el segundo vuelo deberia haber consumido combustible");

        string json = FleetSaveService.ToJson(FleetSaveService.Capture(FleetOf(first, second)));
        var loaded = FleetSaveService.Restore(FleetSaveService.FromJson(json), World);

        Assert.Equal(firstFuel, loaded[0].Vessel.FuelMass, 6);
        Assert.Equal(secondFuel, loaded[1].Vessel.FuelMass, 6);
    }

    [Fact]
    public void UnArchivoV1DeUnaNave_SeCargaComoFlotaDeUna()
    {
        var earth = World.Require("Earth");
        var simulator = InOrbit(TestVessels.TwoStage(), earth, 180_000);
        simulator.AdvancePhysics(6.0);

        // Formato viejo: una sola nave guardada con SaveGameService, sin "Vessels".
        string legacyJson = SaveGameService.ToJson(SaveGameService.Capture(simulator));
        Assert.Contains("\"BodyCodeName\"", legacyJson);

        var file = FleetSaveService.FromJson(legacyJson);
        var loaded = FleetSaveService.Restore(file, World);

        Assert.Equal(SaveGameService.CurrentVersion, file.Vessels[0].Version);
        Assert.Single(file.Vessels);
        Assert.Single(loaded);
        Assert.Equal(simulator.Time, loaded[0].Time, 6);
        Assert.Equal("Earth", loaded[0].CurrentBody.CodeName);
    }

    [Fact]
    public void ErroresDeCarga_ProducenMensajeClaro()
    {
        var invalidJson = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.FromJson("{ esto no es json"));
        Assert.Contains("JSON", invalidJson.Message);

        var empty = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.FromJson("""{ "Version": 2, "Vessels": [] }"""));
        Assert.Contains("naves", empty.Message);

        var unknownVersion = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.FromJson(
                """{ "Version": 2, "Vessels": [ { "Version": 999, "BodyCodeName": "Earth" } ] }"""));
        Assert.Contains("999", unknownVersion.Message);

        var nullElement = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.FromJson("""{ "Version": 2, "Vessels": [ null ] }"""));
        Assert.Contains("nave", nullElement.Message);
    }

    [Fact]
    public void GuardarYCargar_ArchivoReal()
    {
        var earth = World.Require("Earth");
        var first = InOrbit(TestVessels.SingleStage(), earth, 100_000);
        first.AdvancePhysics(4.0);
        var second = InOrbit(TestVessels.SingleStage(), earth, 300_000);
        second.AdvancePhysics(8.0);

        var fleet = FleetOf(first, second);
        string path = Path.Combine(Path.GetTempPath(), $"ors-flota-{Guid.NewGuid():N}.json");

        try
        {
            FleetSaveService.Save(fleet, path);
            Assert.True(File.Exists(path));

            var loaded = FleetSaveService.LoadFile(path, World);

            Assert.Equal(2, loaded.Count);
            Assert.Equal(first.Time, loaded[0].Time, 6);
            Assert.Equal(second.Time, loaded[1].Time, 6);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void ElMundoDeLaFlota_ViajaEnElSobreYSeRelee()
    {
        // La dificultad y la semilla de la flota tienen que sobrevivir al
        // archivo: al reabrirla se reconstruye el sistema con ellas, y con otro
        // mundo la nave vuelve sobre otro suelo y a otra altura.
        var settings = new WorldSettings { Difficulty = Difficulty.Hard, TerrainSeed = 4242 };
        SolarSystem system = DefaultSolarSystem.Create(settings);
        CelestialBody earth = system.Require("Earth");

        var first = new FlightSimulator(
            system,
            TestVessels.TwoStage(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), Vec2d.Zero));
        var second = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 320_000, 0), Vec2d.Zero));

        var fleet = new VesselFleet(system);
        fleet.Adopt(first);
        fleet.Adopt(second);

        string json = FleetSaveService.ToJson(FleetSaveService.Capture(fleet));

        WorldSettings reread = SaveGameService.ReadWorld(json);

        Assert.Equal(Difficulty.Hard, reread.Difficulty);
        Assert.Equal(4242, reread.TerrainSeed);

        SolarSystem rebuilt = DefaultSolarSystem.Create(reread);
        Assert.Equal(system.Scaling.Length, rebuilt.Scaling.Length, 12);

        CelestialBody rebuiltEarth = rebuilt.Require("Earth");

        for (int i = 0; i < 8; i++)
        {
            double angle = i * System.Math.Tau / 8.0;
            Assert.Equal(
                system.TerrainHeightAt(earth, angle),
                rebuilt.TerrainHeightAt(rebuiltEarth, angle),
                12);
        }

        // Un solo dueño: el mundo va en el sobre y no se repite por nave.
        using JsonDocument document = JsonDocument.Parse(json);
        Assert.True(
            document.RootElement.TryGetProperty("World", out JsonElement world),
            "el sobre de la flota tiene que llevar el bloque World");
        Assert.Equal("Hard", world.GetProperty("Difficulty").GetString());
        Assert.Equal(4242, world.GetProperty("TerrainSeed").GetInt32());

        foreach (JsonElement vessel in document.RootElement.GetProperty("Vessels").EnumerateArray())
        {
            Assert.False(
                vessel.TryGetProperty("World", out _),
                "el mundo no se repite por nave: su dueño es el sobre");
        }
    }

    /// <summary>
    /// Flota con la forma que tenía en disco antes del 439, escrita a mano y no
    /// con el escritor de hoy. El texto vive en <see cref="FleetSaveService"/>
    /// —lo lee también la escena <c>--fleet-test</c>— para que los bytes viejos
    /// tengan un solo dueño.
    ///
    /// El sobre no lleva <c>World</c> en la raíz y cada nave guarda el suyo con
    /// la dificultad y la semilla del mundo: es lo que escribía el guardado
    /// anterior a que el dato subiera al sobre. La <c>Version: 2</c> de la raíz
    /// es la que tenía el archivo en disco; hoy el sobre no declara versión
    /// propia —la forma la decide la estructura (<c>FleetSave.cs:92-96</c>,
    /// <c>:185-196</c>)— y esa clave se ignora al leer. Cada nave declara la 3,
    /// la versión de partida que introdujo el bloque de mundo
    /// (<c>SaveGame.cs:403-417</c>) y que hoy fija
    /// <c>SaveGameService.CurrentVersion</c> (<c>SaveGame.cs:417</c>).
    ///
    /// Los valores no son los que produce hoy ningún escritor: ni el mundo de
    /// fábrica (Normal/0) ni el 4242 que usan las pruebas armadas. La dificultad
    /// y la semilla solo pueden salir de este texto.
    /// </summary>
    private static readonly string LegacyFleetJson = FleetSaveService.LegacyWorldPerVesselJson;

    [Fact]
    public void UnaFlotaViejaConElMundoPorNave_RecuperaElMundoAlLeerla()
    {
        // Formato anterior al 439, con el texto del archivo y no con una foto
        // del escritor de hoy: si el formato viejo hubiera tenido otro campo u
        // otra versión, un fixture armado con SaveGameService.Capture lo
        // escribiría igual y la prueba no vería nada.
        string oldJson = LegacyFleetJson;

        using (JsonDocument document = JsonDocument.Parse(oldJson))
        {
            Assert.False(
                document.RootElement.TryGetProperty("World", out _),
                "el archivo viejo no lleva el bloque en la raíz");

            JsonElement firstVessel = document.RootElement.GetProperty("Vessels")[0];
            Assert.Equal(3, firstVessel.GetProperty("Version").GetInt32());
            Assert.Equal("Easy", firstVessel.GetProperty("World").GetProperty("Difficulty").GetString());
            Assert.Equal(135791, firstVessel.GetProperty("World").GetProperty("TerrainSeed").GetInt32());
        }

        FleetSaveFile migrated = FleetSaveService.FromJson(oldJson);

        // La reescritura siguiente deja el sobre como único dueño en el archivo;
        // al archivo original no se lo toca hasta que eso ocurra.
        string rewritten = FleetSaveService.ToJson(migrated);
        WorldSettings reread = SaveGameService.ReadWorld(rewritten);

        Assert.Equal(Difficulty.Easy, reread.Difficulty);
        Assert.Equal(135791, reread.TerrainSeed);

        Assert.NotNull(migrated.World);
        Assert.Equal("Easy", migrated.World!.Difficulty);
        Assert.Equal(135791, migrated.World.TerrainSeed);
        Assert.All(migrated.Vessels, vessel => Assert.Null(vessel.World));

        using (JsonDocument document = JsonDocument.Parse(rewritten))
        {
            Assert.True(
                document.RootElement.TryGetProperty("World", out _),
                "el sobre reescrito lleva el bloque");
            foreach (JsonElement vessel in document.RootElement.GetProperty("Vessels").EnumerateArray())
            {
                Assert.False(
                    vessel.TryGetProperty("World", out _),
                    "el mundo no se repite por nave tras migrar");
            }
        }

        var loaded = FleetSaveService.Restore(migrated, DefaultSolarSystem.Create(reread));

        Assert.Equal(2, loaded.Count);
        Assert.All(loaded, simulator => Assert.NotEmpty(simulator.Vessel.Parts));

        // El texto literal es una flota completa, no solo un bloque de mundo:
        // las dos naves se reconstruyen con su nombre y su tiempo de vuelo.
        Assert.Equal("Flota vieja 1", loaded[0].Vessel.Name);
        Assert.Equal(12.5, loaded[0].Time, 6);
        Assert.Equal("Flota vieja 2", loaded[1].Vessel.Name);
        Assert.Equal(20.0, loaded[1].Time, 6);
    }

    [Fact]
    public void UnaFlotaSinMundoEnNingunaParte_LeeElMundoPorDefecto()
    {
        // Borde del formato viejo: sin bloque en la raíz y sin copia en ninguna
        // nave. No hay nada que migrar, así que abre con el mundo de fábrica y
        // se restaura sin romperse.
        CelestialBody earth = World.Require("Earth");
        var first = new FlightSimulator(
            World,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), Vec2d.Zero));
        var second = new FlightSimulator(
            World,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 260_000, 0), Vec2d.Zero));

        // Se arma con el escritor y se quita el bloque del sobre: SaveGame ya no
        // escribe el mundo por nave, así que no queda copia en ningún lado.
        FleetSaveFile withoutWorld = FleetSaveService.Capture(FleetOf(first, second));
        withoutWorld.World = null;
        string json = FleetSaveService.ToJson(withoutWorld);

        // El fixture no trae bloque en ningún lado: el sobre omite el nulo.
        using (JsonDocument document = JsonDocument.Parse(json))
        {
            Assert.False(document.RootElement.TryGetProperty("World", out _), "la raíz no lleva el bloque");
            Assert.False(
                document.RootElement.GetProperty("Vessels")[0].TryGetProperty("World", out _),
                "ninguna nave lleva el bloque");
        }

        FleetSaveFile file = FleetSaveService.FromJson(json);

        Assert.Null(file.World);

        WorldSettings reread = SaveGameService.ReadWorld(json);

        Assert.Equal(Difficulty.Normal, reread.Difficulty);
        Assert.Equal(0, reread.TerrainSeed);

        var loaded = FleetSaveService.Restore(file, DefaultSolarSystem.Create());

        Assert.Equal(2, loaded.Count);
        Assert.All(loaded, simulator => Assert.NotEmpty(simulator.Vessel.Parts));
    }

    /// <summary>
    /// Sobre con la forma actual, escrita a mano: el bloque <c>World</c> en la
    /// raíz —donde lo escribe <see cref="FleetSaveService.Capture"/> desde el
    /// 439— y copias por nave que quedaron de un archivo anterior.
    ///
    /// Las dos copias dicen otro mundo a propósito: si el lector tomara la
    /// primera nave en vez de la raíz, la dificultad y la semilla leídas serían
    /// Easy/7 y no Hard/4242. La raíz manda.
    /// </summary>
    private const string CurrentFleetJson = """
        {
          "Version": 2,
          "World": { "Difficulty": "Hard", "TerrainSeed": 4242 },
          "Vessels": [
            {
              "Version": 3,
              "Time": 30.0,
              "BodyCodeName": "Earth",
              "PositionX": 829940.0,
              "PositionY": 0.0,
              "VelocityX": 0.0,
              "VelocityY": 0.0,
              "Angle": 0.0,
              "Mode": "Physics",
              "WarpIndex": 0,
              "Vessel": {
                "Name": "Flota actual 1",
                "ActiveStageIndex": 0,
                "Parts": [
                  { "DefinitionId": "engine_hawk", "GridX": 0.0, "GridY": 0.0, "Rotation": 0, "Resources": {}, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 },
                  { "DefinitionId": "tank_2x4", "GridX": 0.0, "GridY": 2.0, "Rotation": 0, "Resources": { "Fuel": 15.0 }, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 },
                  { "DefinitionId": "capsule_small", "GridX": 0.0, "GridY": 6.0, "Rotation": 0, "Resources": {}, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 }
                ]
              },
              "World": { "Difficulty": "Easy", "TerrainSeed": 7 }
            },
            {
              "Version": 3,
              "Time": 45.0,
              "BodyCodeName": "Earth",
              "PositionX": 889940.0,
              "PositionY": 0.0,
              "VelocityX": 0.0,
              "VelocityY": 0.0,
              "Angle": 0.0,
              "Mode": "Physics",
              "WarpIndex": 0,
              "Vessel": {
                "Name": "Flota actual 2",
                "ActiveStageIndex": 0,
                "Parts": [
                  { "DefinitionId": "engine_hawk", "GridX": 0.0, "GridY": 0.0, "Rotation": 0, "Resources": {}, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 },
                  { "DefinitionId": "tank_2x4", "GridX": 0.0, "GridY": 2.0, "Rotation": 0, "Resources": { "Fuel": 9.5 }, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 },
                  { "DefinitionId": "capsule_small", "GridX": 0.0, "GridY": 6.0, "Rotation": 0, "Resources": {}, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 }
                ]
              },
              "World": { "Difficulty": "Easy", "TerrainSeed": 7 }
            }
          ]
        }
        """;

    [Fact]
    public void UnaFlotaConMundoEnLaRaizYEnLasNaves_LaRaizManda()
    {
        // Cuando el sobre lleva el bloque y alguna nave conserva el suyo, manda
        // la raíz: es el dueño que dejó el formato actual. La copia por nave se
        // descarta en memoria para que el siguiente guardado no la repita.
        string json = CurrentFleetJson;

        using (JsonDocument document = JsonDocument.Parse(json))
        {
            JsonElement root = document.RootElement.GetProperty("World");
            Assert.Equal("Hard", root.GetProperty("Difficulty").GetString());
            Assert.Equal(4242, root.GetProperty("TerrainSeed").GetInt32());

            Assert.All(
                document.RootElement.GetProperty("Vessels").EnumerateArray(),
                vessel => Assert.Equal(
                    "Easy",
                    vessel.GetProperty("World").GetProperty("Difficulty").GetString()));
        }

        FleetSaveFile file = FleetSaveService.FromJson(json);

        Assert.NotNull(file.World);
        Assert.Equal("Hard", file.World!.Difficulty);
        Assert.Equal(4242, file.World.TerrainSeed);
        Assert.All(file.Vessels, vessel => Assert.Null(vessel.World));

        string rewritten = FleetSaveService.ToJson(file);
        WorldSettings reread = SaveGameService.ReadWorld(rewritten);

        // Sigue mandando después de releer el sobre reescrito: la copia por nave
        // no queda en el archivo ni vuelve a competir.
        Assert.Equal(Difficulty.Hard, reread.Difficulty);
        Assert.Equal(4242, reread.TerrainSeed);

        using (JsonDocument document = JsonDocument.Parse(rewritten))
        {
            Assert.True(document.RootElement.TryGetProperty("World", out _), "el sobre reescrito lleva el bloque");
            Assert.All(
                document.RootElement.GetProperty("Vessels").EnumerateArray(),
                vessel => Assert.False(vessel.TryGetProperty("World", out _)));
        }
    }

    /// <summary>
    /// Sobre escrito a mano con la version del contenido declarada en la raiz.
    ///
    /// Es la forma que el revisor midio: la raiz dice 3, la misma version que
    /// cada nave, porque quien lo escribio puso en la raiz la version de la
    /// partida en vez de la del contenedor. Ningun campo del archivo esta mal:
    /// las naves y el mundo son los de siempre.
    /// </summary>
    private const string EnvelopeWithContentVersionJson = """
        {
          "Version": 3,
          "World": { "Difficulty": "Hard", "TerrainSeed": 4242 },
          "Vessels": [
            {
              "Version": 3,
              "Time": 12.5,
              "BodyCodeName": "Earth",
              "PositionX": 451976.0,
              "PositionY": 0.0,
              "VelocityX": 0.0,
              "VelocityY": 0.0,
              "Angle": 0.0,
              "Mode": "Physics",
              "WarpIndex": 0,
              "Vessel": {
                "Name": "Sobre con raiz 3 primero",
                "ActiveStageIndex": 0,
                "Parts": [
                  { "DefinitionId": "engine_hawk", "GridX": 0.0, "GridY": 0.0, "Rotation": 0, "Resources": {}, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 },
                  { "DefinitionId": "tank_2x4", "GridX": 0.0, "GridY": 2.0, "Rotation": 0, "Resources": { "Fuel": 12.5 }, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 },
                  { "DefinitionId": "capsule_small", "GridX": 0.0, "GridY": 6.0, "Rotation": 0, "Resources": {}, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 }
                ]
              }
            },
            {
              "Version": 3,
              "Time": 33.0,
              "BodyCodeName": "Earth",
              "PositionX": 511976.0,
              "PositionY": 0.0,
              "VelocityX": 0.0,
              "VelocityY": 0.0,
              "Angle": 0.0,
              "Mode": "Physics",
              "WarpIndex": 0,
              "Vessel": {
                "Name": "Sobre con raiz 3 segundo",
                "ActiveStageIndex": 0,
                "Parts": [
                  { "DefinitionId": "engine_hawk", "GridX": 0.0, "GridY": 0.0, "Rotation": 0, "Resources": {}, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 },
                  { "DefinitionId": "tank_2x4", "GridX": 0.0, "GridY": 2.0, "Rotation": 0, "Resources": { "Fuel": 9.0 }, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 },
                  { "DefinitionId": "capsule_small", "GridX": 0.0, "GridY": 6.0, "Rotation": 0, "Resources": {}, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 }
                ]
              }
            }
          ]
        }
        """;

    [Fact]
    public void UnSobreConLaVersionDelContenidoEnLaRaiz_SeAbreYSeRestaura()
    {
        // La raiz puede declarar la version del contenido —la misma que las
        // naves— sin que el sobre se rechace: lo que decide el formato son las
        // naves y el mundo, no un numero de la raiz. Rechazarlo costaba una
        // flota entera que esta compilacion sabe leer.
        string json = EnvelopeWithContentVersionJson;

        using (JsonDocument document = JsonDocument.Parse(json))
        {
            Assert.Equal(3, document.RootElement.GetProperty("Version").GetInt32());
            Assert.All(
                document.RootElement.GetProperty("Vessels").EnumerateArray(),
                vessel => Assert.Equal(3, vessel.GetProperty("Version").GetInt32()));
        }

        FleetSaveFile file = FleetSaveService.FromJson(json);

        Assert.Equal(2, file.Vessels.Count);

        // Las naves conservan la version que declaraba el archivo: la 3 sigue
        // siendo legible aunque la compilacion escriba la 4.
        Assert.All(file.Vessels, vessel => Assert.Equal(3, vessel.Version));

        // El mundo se releyó del sobre, que es su dueño.
        WorldSettings reread = SaveGameService.ReadWorld(json);
        Assert.Equal(Difficulty.Hard, reread.Difficulty);
        Assert.Equal(4242, reread.TerrainSeed);

        var loaded = FleetSaveService.Restore(file, DefaultSolarSystem.Create(reread));

        Assert.Equal(2, loaded.Count);
        Assert.Equal("Sobre con raiz 3 primero", loaded[0].Vessel.Name);
        Assert.Equal(12.5, loaded[0].Time, 6);
        Assert.Equal("Sobre con raiz 3 segundo", loaded[1].Vessel.Name);
        Assert.Equal(33.0, loaded[1].Time, 6);
    }

    [Fact]
    public void UnaNaveConVersionImposible_SeRechazaConElMensajeDeLaFlota()
    {
        // Una version de contenido que esta compilacion no conoce es un hecho
        // del archivo, no un fallo de reconstruccion de una nave: el mensaje no
        // puede decir "no se pudo reconstruir una nave", porque las naves las
        // escribio una version posterior y ninguna es la culpable.
        // Se prueban los dos bordes, igual que en la partida suelta.
        var alta = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.FromJson(
                """{ "Version": 2, "Vessels": [ { "Version": 999, "BodyCodeName": "Earth" } ] }"""));

        Assert.Contains("flota", alta.Message);
        Assert.Contains("999", alta.Message);
        Assert.Contains(
            $"se aceptan de {SaveGameService.FirstSupportedVersion} a {SaveGameService.CurrentVersion}",
            alta.Message);
        Assert.DoesNotContain("No se pudo reconstruir", alta.Message);

        var baja = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.FromJson(
                """{ "Version": 2, "Vessels": [ { "Version": 0, "BodyCodeName": "Earth" } ] }"""));

        Assert.Contains("0", baja.Message);
        Assert.DoesNotContain("No se pudo reconstruir", baja.Message);
    }

    /// <summary>
    /// El literal viejo tiene que ser de solo lectura y no una constante de
    /// compilacion.
    ///
    /// Un <c>const</c> se incrusta en cada ensamblado que lo usa: una escena
    /// compilada contra otra version escribe sus bytes viejos y el testigo vive
    /// en ese mismo ensamblado viejo, asi que coincide consigo mismo. Con
    /// <c>static readonly</c> el valor se lee del nucleo cargado y la diferencia
    /// aparece (item 488, hallazgo 10).
    /// </summary>
    [Fact]
    public void ElLiteralViejo_NoEsUnaConstanteIncrustada()
    {
        FieldInfo field = typeof(FleetSaveService).GetField(
            nameof(FleetSaveService.LegacyWorldPerVesselJson),
            BindingFlags.Public | BindingFlags.Static)!;

        Assert.False(field.IsLiteral, "el literal no puede ser una constante de compilacion");
        Assert.True(field.IsInitOnly, "el literal debe ser de solo lectura");
    }

    /// <summary>
    /// Clava los bytes del literal viejo: si alguien edita la flota de prueba, el
    /// hash cambia y la prueba lo dice. Es el testigo que no depende de la
    /// escena: el texto se normaliza a LF para que la cifra no dependa de los
    /// finales de linea del checkout.
    /// </summary>
    [Fact]
    public void ElLiteralViejo_ConservaSusBytes()
    {
        const string Expected =
            "A9287202CB92A8C24A09CFFCC59EE432DBA4F1491F79413698EC895CF938AD21";

        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(
            FleetSaveService.LegacyWorldPerVesselJson.Replace("\r\n", "\n"));

        string hash = System.Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(bytes));

        Assert.True(
            hash == Expected,
            $"el literal viejo cambio: el hash de sus bytes es {hash}");
    }

    /// <summary>
    /// R21 / T-C14-14: una flota con varias naves en cuerpos, tiempos y
    /// combustibles distintos tiene que conservar el orden exacto por indice al
    /// guardar y recargar desde archivo.
    /// </summary>
    [Fact]
    public void FlotaDeCuatroNaves_ConservaElOrdenExactoPorIndice()
    {
        var earth = World.Require("Earth");
        var moon = World.Require("Moon");

        var first = InOrbit(TestVessels.SingleStage(), earth, 110_000);
        first.Vessel.Name = "Alfa";
        first.AdvancePhysics(3.0);

        var second = InOrbit(TestVessels.TwoStage(), moon, 80_000);
        second.Vessel.Name = "Beta";
        second.Throttle = 0.5;
        second.AdvancePhysics(5.0);

        var third = InOrbit(TestVessels.SingleStage(), earth, 240_000);
        third.Vessel.Name = "Gamma";
        third.AdvancePhysics(9.0);

        var fourth = InOrbit(TestVessels.TwoStage(), earth, 310_000);
        fourth.Vessel.Name = "Delta";
        fourth.AdvancePhysics(11.0);

        var fleet = FleetOf(first, second, third, fourth);

        string path = Path.Combine(Path.GetTempPath(), $"ors-flota-orden-{Guid.NewGuid():N}.json");

        try
        {
            FleetSaveService.Save(fleet, path);
            IReadOnlyList<FlightSimulator> restored = FleetSaveService.LoadFile(path, World);

            Assert.Equal(4, restored.Count);
            Assert.Equal(new[] { "Alfa", "Beta", "Gamma", "Delta" }, restored.Select(s => s.Vessel.Name));
            Assert.Equal(new[] { "Earth", "Moon", "Earth", "Earth" }, restored.Select(s => s.CurrentBody.CodeName));
            Assert.Equal(first.Time, restored[0].Time, 6);
            Assert.Equal(second.Time, restored[1].Time, 6);
            Assert.Equal(third.Time, restored[2].Time, 6);
            Assert.Equal(fourth.Time, restored[3].Time, 6);
            Assert.Equal(second.Vessel.FuelMass, restored[1].Vessel.FuelMass, 6);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
