using Ors.Core.Career;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Versión del formato de partida.
///
/// La compilación escribe <see cref="SaveGameService.CurrentVersion"/>, hoy
/// <c>8</c>, con progreso intermedio; la 7 agregó alarma y nave activa: la 3 la subieron los bloques <c>World</c>, <c>GravityRing</c>,
/// <c>Crew</c> y <c>Tutorials</c>, la 4 las cifras propias de cada pieza,
/// <c>Isp</c> y <c>DryMass</c> (item 502), la 5 las casillas de sandbox del
/// bloque de mundo (item 536) y la 6 la marca del aterrizaje ya cobrado del
/// vuelo (item 712).
/// Una compilación anterior acepta el archivo por el rango de versiones y al
/// volver a guardar lo reescribe sin lo que no conoce, perdiendo el estado en
/// silencio. La versión existe para negarse, no para adivinar.
///
/// Subirla no deja ilegible ninguna partida en disco: el lector acepta desde
/// <see cref="SaveGameService.FirstSupportedVersion"/> hasta la actual, así que
/// un archivo v2 sin los bloques abre con los valores de fábrica, uno v2 o v3 que
/// ya los trae conserva lo que dice, y una v3 sin cifras por pieza abre con las
/// del catálogo.
/// </summary>
public class SaveVersionTests
{
    private static FlightSimulator EnVuelo(out SolarSystem system)
    {
        system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), new Vec2d(0, 1_500.0));
        return new FlightSimulator(system, TestVessels.SingleStage(), earth, state);
    }

    [Fact]
    public void UnaPartidaV2SinLosBloquesNuevos_AbreConValoresDeFabrica()
    {
        // Así se escribía una partida antes de que World, GravityRing, Crew y
        // Tutorials viajaran al archivo: versión 2 y ninguno de los bloques.
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "PositionX": 7000000,
              "PositionY": 0,
              "VelocityX": 0,
              "VelocityY": 0,
              "Mode": "Physics",
              "Vessel": {
                "Name": "Vieja",
                "Parts": [ { "DefinitionId": "capsule_small" } ]
              }
            }
            """;

        FlightSimulator loaded = SaveGameService.Load(json, DefaultSolarSystem.Create());

        Assert.Single(loaded.Vessel.Parts);

        // Mundo: el de fábrica, que es el que esa partida jugaba.
        WorldSettings world = SaveGameService.ReadWorld(json);
        Assert.Equal(Difficulty.Normal, world.Difficulty);
        Assert.Equal(0, world.TerrainSeed);

        // Anillo: quieto y sin pedido.
        Assert.Equal(0.0, ArtificialGravity.AngularVelocity(loaded));
        Assert.False(ArtificialGravity.IsEnabled(loaded));
        Assert.False(ArtificialGravity.IsStopping(loaded));

        // Tripulación: roster vacío, que la capa de juego vuelve a enrolar.
        Assert.True(CrewRoster.Of(loaded.Vessel).IsEmpty);

        // Tutoriales: fábrica.
        Assert.Empty(SaveGameService.ReadTutorials(json).CompletedTutorials);
    }

    [Fact]
    public void UnaPartidaV2ConLosBloquesNuevos_LosConservaAlAbrir()
    {
        // Una partida escrita por la compilación que ya tenía los bloques pero
        // seguía declarando la 2. Al subir la versión no se reemplaza por
        // fábrica lo que el archivo sí trae.
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "PositionX": 7000000,
              "PositionY": 0,
              "VelocityX": 0,
              "VelocityY": 0,
              "Mode": "Physics",
              "World": { "Difficulty": "Hard", "TerrainSeed": 4242 },
              "Tutorials": { "CompletedTutorials": [ "flight" ] },
              "Vessel": {
                "Name": "Vieja",
                "Parts": [ { "DefinitionId": "capsule_small" } ],
                "Crew": [
                  {
                    "Name": "Ana",
                    "State": "Inside",
                    "OxygenSeconds": 900.0,
                    "Propellant": 10.0,
                    "MaxPropellant": 10.0
                  }
                ]
              }
            }
            """;

        WorldSettings world = SaveGameService.ReadWorld(json);
        Assert.Equal(Difficulty.Hard, world.Difficulty);
        Assert.Equal(4242, world.TerrainSeed);

        Assert.True(SaveGameService.ReadTutorials(json).IsCompleted(FlightTutorial.TutorialId));

        FlightSimulator loaded = SaveGameService.Load(json, DefaultSolarSystem.Create());
        CrewMember ana = Assert.Single(CrewRoster.Of(loaded.Vessel).Members);

        Assert.Equal("Ana", ana.Name);
        Assert.Equal(CrewState.Inside, ana.State);
        Assert.Equal(900.0, ana.OxygenSeconds, 9);
    }

    [Fact]
    public void UnaPartidaDeLaVersionNueva_SeAbre()
    {
        // El archivo que escribe esta compilación puede no traer Crew,
        // GravityRing ni Tutorials cuando no hay nada que conservar: la versión
        // nueva sola no puede impedir que se abra.
        //
        // La versión del archivo sale de SaveGameService.CurrentVersion y no de
        // un literal: escrito a mano, el número mide la versión que existía
        // cuando se escribió la prueba, no la que la compilación escribe hoy, y
        // sigue pasando aunque el lector empiece a exigir algo nuevo para la
        // versión viva.
        string json = $$"""
            {
              "Version": {{SaveGameService.CurrentVersion}},
              "BodyCodeName": "Earth",
              "PositionX": 7000000,
              "PositionY": 0,
              "VelocityX": 0,
              "VelocityY": 0,
              "Mode": "Physics",
              "Vessel": {
                "Name": "Nueva",
                "Parts": [ { "DefinitionId": "capsule_small" } ]
              }
            }
            """;

        FlightSimulator loaded = SaveGameService.Load(json, DefaultSolarSystem.Create());

        Assert.Single(loaded.Vessel.Parts);
    }

    [Fact]
    public void LaPartidaEscritaPorEstaCompilacion_DeclaraLaVersionNuevaYSeRelee()
    {
        var progress = new TutorialProgress();
        Assert.True(progress.Complete(FlightTutorial.TutorialId));

        FlightSimulator simulator = EnVuelo(out SolarSystem system);
        string json = SaveGameService.ToJson(SaveGameService.Capture(simulator, progress));

        // La versión que se escribe es la que el lector acepta como actual. El
        // literal es la aserción: la 7 agrega alarma y nave activa; la 6 añadió la marca del aterrizaje
        // ya cobrado al vuelo (item 712), y si el escritor deja de declararla
        // esta prueba tiene que fallar y no acompañar el cambio.
        Assert.Contains("\"Version\": 8", json, System.StringComparison.Ordinal);

        FlightSimulator loaded = SaveGameService.Load(json, system);

        Assert.Equal(simulator.Vessel.Parts.Count, loaded.Vessel.Parts.Count);
        Assert.True(SaveGameService.ReadTutorials(json).IsCompleted(FlightTutorial.TutorialId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    public void MetadatosDeVersionNoSoportada_NoSeAplicanAntesDeCargar(int version)
    {
        string json = """
            {"Version":__VERSION__,"BodyCodeName":"Earth","World":{"Difficulty":"Hard","TerrainSeed":4242},
             "Tutorials":{"CompletedTutorials":["flight"]},"Vessel":{"Parts":[{"DefinitionId":"capsule_small"}]}}
            """.Replace("__VERSION__", version.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Throws<SaveGameException>(() => SaveGameService.ReadWorld(json));
        Assert.Throws<SaveGameException>(() => SaveGameService.ReadTutorials(json));
        Assert.Throws<SaveGameException>(() => SaveGameService.Load(json, DefaultSolarSystem.Create()));

        string fleet = """
            {"Version":1,"World":{"Difficulty":"Hard","TerrainSeed":4242},
             "Tutorials":{"CompletedTutorials":["flight"]},"Vessels":[{"Version":6},{"Version":__VERSION__}]}
            """.Replace("__VERSION__", version.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Throws<SaveGameException>(() => SaveGameService.ReadWorld(fleet));
        Assert.Throws<SaveGameException>(() => SaveGameService.ReadTutorials(fleet));
    }

    [Fact]
    public void SobreHistorico_UsaVersionPorNaveYRecuperaElMundoAntiguo()
    {
        const string fleet = """
            {"Version":99,"Vessels":[
                {"Version":3,"World":{"Difficulty":"Hard","TerrainSeed":4242}},
                {"Version":6}
            ],"Tutorials":{"CompletedTutorials":["flight"]}}
            """;
        Assert.Equal(4242, SaveGameService.ReadWorld(fleet).TerrainSeed);
        Assert.True(SaveGameService.ReadTutorials(fleet).IsCompleted(FlightTutorial.TutorialId));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void VersionesHistoricas_DeIdaYVueltaEntreCulturas(int version)
    {
        // Muestras mínimas del contrato histórico, no archivos de jugadores.
        string json = """
            {"Version":__VERSION__,"Time":123.456,"BodyCodeName":"Earth","PositionX":7000000.25,
             "PositionY":25.5,"VelocityX":-0.125,"VelocityY":1500.75,"Mode":"Physics",
             "Vessel":{"Name":"Nave de prueba","Parts":[{"DefinitionId":"capsule_small"}]}}
            """.Replace("__VERSION__", version.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        var uiCulture = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("es-ES");
            System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.CurrentCulture;
            var world = DefaultSolarSystem.Create(SaveGameService.ReadWorld(json));
            var first = SaveGameService.Load(json, world);
            string rewritten = SaveGameService.ToJson(SaveGameService.Capture(first,
                SaveGameService.ReadTutorials(json)));

            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
            System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.CurrentCulture;
            var second = SaveGameService.Load(rewritten, world);
            Assert.Equal(123.456, second.Time, 9);
            Assert.Equal(7000000.25, second.RigidBody.Position.X, 6);
            Assert.Equal(25.5, second.RigidBody.Position.Y, 6);
            Assert.Equal(-.125, second.RigidBody.Velocity.X, 9);
            Assert.Equal(1500.75, second.RigidBody.Velocity.Y, 9);
            Assert.Equal("Nave de prueba", second.Vessel.Name);
            Assert.Equal(rewritten, SaveGameService.ToJson(SaveGameService.Capture(second,
                SaveGameService.ReadTutorials(rewritten))));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = culture;
            System.Globalization.CultureInfo.CurrentUICulture = uiCulture;
        }
    }
}
