using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Ajustes con los que se crea un mundo nuevo: dificultad y semilla del terreno.
///
/// Son los dos ajustes de la pantalla de mundo de la referencia que HOY tienen un
/// efecto observable en este simulador: la dificultad elige el preset con el que
/// se construye el sistema (<see cref="DefaultSolarSystem.Create(WorldSettings)"/>)
/// y la semilla cambia el relieve de cada cuerpo, que es lo unico que el
/// generador puede variar sin datos nuevos. Resolucion, escala y cantidad de
/// cuerpos no se prueban aca porque el nucleo no los parametriza: ver el
/// fragmento de documentacion de la unidad.
///
/// La semilla 0 es el mundo de siempre: un mundo sin semilla declarada tiene que
/// producir exactamente el mismo terreno que la version anterior, y por eso hay
/// anclas literales de altura y de nivel del mar observadas antes del cambio.
/// </summary>
public class WorldSettingsTests
{
    private const int Samples = 360;

    /// <summary>Altura de la Tierra en el angulo 0 con el mundo de siempre, en metros.</summary>
    private const double EarthHeightAtZero = 1177.493066798302;

    /// <summary>Altura de la Tierra en un tercio de vuelta con el mundo de siempre.</summary>
    private const double EarthHeightAtThird = 1506.4846801566011;

    /// <summary>Nivel del mar de la Tierra con el mundo de siempre, en metros.</summary>
    private const double EarthSeaLevel = 1502.1807608645267;

    [Fact]
    public void ElMundoSinSemilla_DejaElTerrenoDeSiempre()
    {
        SolarSystem plain = DefaultSolarSystem.Create();
        SolarSystem explicitZero = DefaultSolarSystem.Create(new WorldSettings());

        Assert.Equal(Difficulty.Normal, explicitZero.Settings.Difficulty);
        Assert.Equal(0, explicitZero.Settings.TerrainSeed);

        CelestialBody earth = explicitZero.Require("Earth");

        // Anclas literales: si el hash del generador cambia, el mundo de siempre
        // deja de ser el de siempre aunque el codigo siga compilando.
        Assert.Equal(EarthHeightAtZero, explicitZero.TerrainHeightAt(earth, 0.0), 9);
        Assert.Equal(EarthHeightAtThird, explicitZero.TerrainHeightAt(earth, System.Math.Tau / 3.0), 9);
        Assert.Equal(EarthSeaLevel, earth.SeaLevel!.Value, 9);

        // Un mundo sin semilla y uno con la semilla 0 son el mismo terreno.
        CelestialBody plainEarth = plain.Require("Earth");

        for (int i = 0; i < Samples; i++)
        {
            double angle = i * System.Math.Tau / Samples;
            Assert.Equal(plain.TerrainHeightAt(plainEarth, angle), explicitZero.TerrainHeightAt(earth, angle), 12);
        }
    }

    [Fact]
    public void DosSemillasDistintas_GeneranTerrenoDistinto()
    {
        SolarSystem first = DefaultSolarSystem.Create(new WorldSettings { TerrainSeed = 1 });
        SolarSystem second = DefaultSolarSystem.Create(new WorldSettings { TerrainSeed = 2 });
        CelestialBody firstEarth = first.Require("Earth");
        CelestialBody secondEarth = second.Require("Earth");

        int different = 0;
        double difference = 0.0;

        for (int i = 0; i < Samples; i++)
        {
            double angle = i * System.Math.Tau / Samples;
            double heightDifference =
                System.Math.Abs(first.TerrainHeightAt(firstEarth, angle) - second.TerrainHeightAt(secondEarth, angle));

            difference += heightDifference;

            if (heightDifference > 0.0)
            {
                different++;
            }
        }

        // El relieve cambia en la mayor parte de la vuelta, no en un par de
        // muestras: una semilla que mueve dos puntos no es un ajuste de terreno.
        Assert.True(
            different > Samples / 2,
            $"solo cambiaron {different} de {Samples} muestras; diferencia total {difference:R} m");

        // El relieve declarado es una propiedad del cuerpo (depende del radio),
        // no de la semilla: el corte de timewarp no puede moverse con ella.
        Assert.Equal(firstEarth.MaxTerrainHeight, secondEarth.MaxTerrainHeight, 12);

        // Tampoco comparten el generador: cada mundo tiene el suyo.
        Assert.NotSame(first.GetTerrain(firstEarth), second.GetTerrain(secondEarth));
    }

    [Fact]
    public void LaMismaSemilla_ReproduceElTerreno()
    {
        var world = new WorldSettings { TerrainSeed = 4242 };

        SolarSystem first = DefaultSolarSystem.Create(world);
        SolarSystem second = DefaultSolarSystem.Create(world);
        CelestialBody firstMoon = first.Require("Moon");
        CelestialBody secondMoon = second.Require("Moon");

        for (int i = 0; i < Samples; i++)
        {
            double angle = i * System.Math.Tau / Samples;
            Assert.Equal(first.TerrainHeightAt(firstMoon, angle), second.TerrainHeightAt(secondMoon, angle), 12);
        }

        // El tramo cacheado sale del mismo generador, asi que tambien coincide:
        // el terreno que dibuja el mapa es el que pisa el vuelo.
        TerrainChunk firstChunk = first.GetTerrainChunk(firstMoon, 1.0);
        TerrainChunk secondChunk = second.GetTerrainChunk(secondMoon, 1.0);

        for (int i = 0; i < firstChunk.Heights.Count; i++)
        {
            Assert.Equal(firstChunk.Heights[i], secondChunk.Heights[i], 12);
        }
    }

    [Fact]
    public void LaDificultadDelMundo_EligeElPresetDelSistema()
    {
        SolarSystem hard = DefaultSolarSystem.Create(new WorldSettings { Difficulty = Difficulty.Hard });
        SolarSystem realistic = DefaultSolarSystem.Create(new WorldSettings { Difficulty = Difficulty.Realistic });

        Assert.Equal(Difficulty.Hard, hard.Settings.Difficulty);
        Assert.Equal(Difficulty.Realistic, realistic.Settings.Difficulty);

        // La escala del sistema es lo que hace observable la dificultad: Difícil
        // duplica el radio y Realista lo multiplica por veinte.
        Assert.Equal(2.0, hard.Scaling.Length, 9);
        Assert.Equal(20.0, realistic.Scaling.Length, 9);
        Assert.Equal(
            hard.Require("Earth").Radius * 10.0,
            realistic.Require("Earth").Radius,
            hard.Require("Earth").Radius * 1e-9);

        // Un mundo con dificultad pero sin semilla sigue siendo el terreno de
        // siempre: los dos ajustes son independientes.
        Assert.Equal(0, hard.Settings.TerrainSeed);
    }

    [Fact]
    public void ElMundo_ViajaConLaPartidaYSeReleeAlCargar()
    {
        var world = new WorldSettings { Difficulty = Difficulty.Hard, TerrainSeed = 4242 };
        SolarSystem system = DefaultSolarSystem.Create(world);
        CelestialBody earth = system.Require("Earth");

        double angle = 0.5;
        var state = new OrbitalState(
            0,
            Vec2d.FromAngle(angle, earth.Radius + system.TerrainHeightAt(earth, angle) + 500.0),
            Vec2d.Zero);

        var sim = new FlightSimulator(system, TestVessels.SingleStage(), earth, state);
        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));

        Assert.Contains("\"World\"", json, System.StringComparison.Ordinal);

        // Se relee antes de cargar: con los ajustes de la partida se reconstruye
        // el mundo y sólo entonces el vuelo se apoya en el terreno que pisa.
        WorldSettings reread = SaveGameService.ReadWorld(json);
        Assert.Equal(Difficulty.Hard, reread.Difficulty);
        Assert.Equal(4242, reread.TerrainSeed);

        SolarSystem rebuilt = DefaultSolarSystem.Create(reread);

        Assert.Equal(system.Scaling.Length, rebuilt.Scaling.Length, 12);
        Assert.Equal(system.Bodies.Count, rebuilt.Bodies.Count);

        for (int i = 0; i < Samples; i++)
        {
            double sample = i * System.Math.Tau / Samples;
            Assert.Equal(system.TerrainHeightAt(earth, sample), rebuilt.TerrainHeightAt(rebuilt.Require("Earth"), sample), 12);
        }

        FlightSimulator loaded = SaveGameService.Load(json, rebuilt);

        Assert.Equal("Earth", loaded.CurrentBody.CodeName);
        Assert.Equal(state.Position.X, loaded.RigidBody.Position.X, 6);
        Assert.Equal(state.Position.Y, loaded.RigidBody.Position.Y, 6);
    }

    [Fact]
    public void UnaPartidaSinMundo_LeeElMundoPorDefecto()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), new Vec2d(0, 1_500));
        var sim = new FlightSimulator(system, TestVessels.SingleStage(), earth, state);

        // El bloque de mundo es aditivo: una partida escrita antes de que existiera
        // no lo trae y se lee con el mundo de siempre, que es el que esa partida
        // jugaba. No sube la version del formato.
        SaveGame save = SaveGameService.Capture(sim);
        save.World = null;
        string json = SaveGameService.ToJson(save);

        Assert.DoesNotContain("\"World\"", json, System.StringComparison.Ordinal);
        Assert.Equal(SaveGameService.CurrentVersion, save.Version);

        WorldSettings world = SaveGameService.ReadWorld(json);

        Assert.Equal(Difficulty.Normal, world.Difficulty);
        Assert.Equal(0, world.TerrainSeed);
    }

    [Fact]
    public void UnMundoIlegible_SeRechazaAlReleerlo()
    {
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "World": {
                "Difficulty": "Imposible",
                "TerrainSeed": 7
              },
              "Vessel": {
                "Name": "Rota",
                "Parts": []
              }
            }
            """;

        SaveGameException error = Assert.Throws<SaveGameException>(() => SaveGameService.ReadWorld(json));

        Assert.Equal(
            "La partida declara la dificultad 'Imposible', que no existe en esta compilacion.",
            error.Message);
    }

    [Fact]
    public void UnaDificultadNumericaDesconocida_SeRechaza()
    {
        // "99" no figura en el enum: Enum.TryParse lo acepta como numero y solo
        // Enum.IsDefined lo rechaza. Sin esa comprobacion el mundo se arma con un
        // preset que no existe.
        const string json = """{ "World": { "Difficulty": "99", "TerrainSeed": 7 } }""";

        SaveGameException error = Assert.Throws<SaveGameException>(() => SaveGameService.ReadWorld(json));

        Assert.Equal(
            "La partida declara la dificultad '99', que no existe en esta compilacion.",
            error.Message);
    }

    [Fact]
    public void UnBloqueDeMundoQueNoEsObjeto_SeRechaza()
    {
        // El bloque de mundo es un objeto con dificultad y semilla. Un numero en
        // su lugar no se puede leer con valores por defecto: es un archivo roto.
        const string json = """{ "World": 5 }""";

        SaveGameException error = Assert.Throws<SaveGameException>(() => SaveGameService.ReadWorld(json));

        Assert.Equal("La partida guardada no es JSON valido.", error.Message);
    }

    /// <summary>
    /// El mundo de un sistema propio conserva la dificultad de la partida al
    /// guardarse y releerse (item 481, hallazgo 1 de la revision 479).
    ///
    /// El archivo de un sistema propio declara geometria, no balance (item 467):
    /// sus radios no pasan por el preset. Pero la dificultad elegida sigue siendo
    /// el balance de la partida, asi que el bloque <c>World</c> de la partida
    /// tiene que devolverla. Con el cargador forzando Normal, elegir Dificil y
    /// guardar dejaba el calor y el paracaidas en Normal al continuar.
    ///
    /// Los radios se comparan contra el sistema de fabrica para fijar el otro
    /// lado de la regla: la dificultad viaja, la geometria no se reescala.
    /// </summary>
    [Fact]
    public void UnSistemaPropio_ElMundoGuardadoConservaLaDificultadDeLaPartida()
    {
        SolarSystem factory = DefaultSolarSystem.Create();
        var chosen = new WorldSettings { Difficulty = Difficulty.Hard, TerrainSeed = 4242 };

        // El archivo de un sistema propio es el del sistema de fabrica guardado:
        // declara los cuerpos y no declara ninguna dificultad.
        SolarSystem own = SolarSystemLoader.FromFile(SolarSystemLoader.FromSystem(factory), chosen);
        CelestialBody earth = own.Require("Earth");

        Assert.Equal(Difficulty.Hard, own.Settings.Difficulty);
        Assert.Equal(4242, own.Settings.TerrainSeed);

        // La geometria es la del archivo: Dificil no duplica el radio.
        Assert.Equal(factory.Require("Earth").Radius, earth.Radius, 9);

        var state = new OrbitalState(0, Vec2d.FromAngle(0.0, earth.Radius + 500.0), Vec2d.Zero);
        var sim = new FlightSimulator(own, TestVessels.SingleStage(), earth, state);
        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));

        WorldSettings reread = SaveGameService.ReadWorld(json);

        Assert.Equal(Difficulty.Hard, reread.Difficulty);
        Assert.Equal(4242, reread.TerrainSeed);
    }

    /// <summary>
    /// Guarda del 467 que este cambio puede romper: un sistema propio sigue
    /// tomando del mundo solo la semilla del terreno, y la dificultad no le
    /// reescala un solo cuerpo. Se compara contra el sistema de fabrica para
    /// fijar las dos mitades sin copiar numeros del cargador.
    /// </summary>
    [Fact]
    public void UnSistemaPropio_ConservaLaGeometriaDelArchivoYSoloCambiaElRelieve()
    {
        SolarSystem factory = DefaultSolarSystem.Create();
        SolarSystem own = SolarSystemLoader.FromFile(
            SolarSystemLoader.FromSystem(factory),
            new WorldSettings { Difficulty = Difficulty.Realistic, TerrainSeed = 1 });

        CelestialBody factoryEarth = factory.Require("Earth");
        CelestialBody ownEarth = own.Require("Earth");

        Assert.Equal(factoryEarth.Radius, ownEarth.Radius, 9);
        Assert.Equal(factoryEarth.SurfaceGravity, ownEarth.SurfaceGravity, 9);
        Assert.Equal(SystemScaling.Unscaled.Length, own.Scaling.Length, 12);

        int distintas = 0;

        for (int i = 0; i < Samples; i++)
        {
            double angle = i * System.Math.Tau / Samples;

            if (own.TerrainHeightAt(ownEarth, angle) != factory.TerrainHeightAt(factoryEarth, angle))
            {
                distintas++;
            }
        }

        // La semilla 1 mueve el relieve en la mayor parte de la vuelta, y el
        // relieve maximo sigue siendo el del cuerpo declarado.
        Assert.True(distintas > Samples / 2, $"solo {distintas} de {Samples} alturas cambiaron");
        Assert.Equal(factoryEarth.MaxTerrainHeight, ownEarth.MaxTerrainHeight, 12);
    }

    /// <summary>
    /// La dificultad de un mundo de fabrica es el preset que escala los cuerpos,
    /// y el registro lo declara (item 493, hallazgo 7 de la revision 488).
    ///
    /// La distincion no se puede deducir despues: un mundo de fabrica en Normal
    /// tambien tiene la escala neutra, igual que un sistema propio, asi que el
    /// unico discriminador posible viaja con el propio registro.
    /// </summary>
    [Fact]
    public void ElMundoDeFabrica_DeclaraQueSuDificultadEscalaLosCuerpos()
    {
        Assert.True(DefaultSolarSystem.Create().Settings.DifficultyScalesBodies);
        Assert.True(DefaultSolarSystem.Create(new WorldSettings { Difficulty = Difficulty.Hard })
            .Settings.DifficultyScalesBodies);
    }

    /// <summary>
    /// Un sistema propio conserva la dificultad como balance y lo declara: sus
    /// cuerpos no pasan por el preset. Es el otro lado de la regla, y el que un
    /// lector de <see cref="SolarSystem.Settings"/> necesita para no confundir
    /// <see cref="Difficulty.Hard"/> con "duplicar los radios".
    /// </summary>
    [Fact]
    public void UnSistemaPropio_DeclaraQueSuDificultadNoEscalaLosCuerpos()
    {
        SolarSystem own = SolarSystemLoader.FromFile(
            SolarSystemLoader.FromSystem(DefaultSolarSystem.Create()),
            new WorldSettings { Difficulty = Difficulty.Hard });

        Assert.Equal(Difficulty.Hard, own.Settings.Difficulty);
        Assert.False(own.Settings.DifficultyScalesBodies);
    }

    /// <summary>
    /// El mundo por defecto es el de fabrica: lo es tambien cuando una partida
    /// vieja no trae bloque de mundo y <see cref="SaveGameService.ReadWorld"/>
    /// cae en el. Si el defecto declarara lo contrario, el lector de una partida
    /// guardada recibiria dos semantica distintas para la misma dificultad.
    /// </summary>
    [Fact]
    public void ElMundoPorDefecto_DeclaraQueSuDificultadEscalaLosCuerpos()
    {
        Assert.True(WorldSettings.Default.DifficultyScalesBodies);

        Assert.True(SaveGameService.ReadWorld(SaveGameService.ToJson(new SaveGame()))
            .DifficultyScalesBodies);
    }

    [Fact]
    public void UnaPartidaNula_SeRechazaComoVacia()
    {
        // `null` es JSON bien formado que no es una partida: el rechazo lo dice
        // en vez de reventar con una referencia nula.
        SaveGameException error = Assert.Throws<SaveGameException>(() => SaveGameService.ReadWorld("null"));

        Assert.Equal("La partida guardada esta vacia.", error.Message);
    }
}
