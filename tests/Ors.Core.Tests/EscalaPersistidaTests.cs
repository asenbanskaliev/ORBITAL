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
/// Verifica que la pieza escalada por la dificultad conserve sus cifras al
/// guardarse y releerse, en el diseno y en la partida (item 494).
///
/// El editor coloca cada pieza con <see cref="DifficultyPreset.Apply"/> y la
/// copia escalada vive en la instancia (<c>PartInstance.Definition</c>). Antes de
/// esta unidad el archivo guardaba solo el identificador y la definicion volvia
/// del catalogo, asi que una partida Realista perdia el ISP y la masa seca de sus
/// piezas en cuanto se recargaba.
///
/// El caso Realista es el unico que separa la pieza escalada del catalogo junto
/// con Facil; Normal y Dificil declaran los multiplicadores en 1.0
/// (<c>DifficultyPreset.cs:328-330</c>, <c>:346-350</c>).
/// </summary>
public class EscalaPersistidaTests
{
    /// <summary>Mundo con la dificultad indicada, como el que arma la escena de vuelo.</summary>
    private static SolarSystem WorldOf(Difficulty level)
        => DefaultSolarSystem.Create(new WorldSettings { Difficulty = level });

    /// <summary>Nave con un motor y un tanque escalados como los coloca el editor.</summary>
    private static Vessel ScaledVessel(Difficulty level)
    {
        DifficultyPreset preset = DifficultyPresets.For(level);
        var vessel = new Vessel("Escalada");
        vessel.AddPart(preset.Apply(PartCatalog.Require("engine_hawk")), 0, 0);
        vessel.AddPart(preset.Apply(PartCatalog.Require("tank_2x4")), 0, 2);
        return vessel;
    }

    [Fact]
    public void UnDisenioEscalado_GuardaYReleeLasMismasCifras()
    {
        Vessel original = ScaledVessel(Difficulty.Realistic);
        DifficultyPreset realistic = DifficultyPresets.For(Difficulty.Realistic);

        // Control negativo: si el preset no separa el motor del catalogo, la
        // prueba podria pasar midiendo el catalogo y no la copia escalada.
        PartDefinition plainEngine = PartCatalog.Require("engine_hawk");
        Assert.NotEqual(plainEngine.Isp, realistic.Apply(plainEngine).Isp);

        Vessel loaded = VesselDesignStore.FromJson(VesselDesignStore.ToJson(original));

        PartDefinition scaledEngine = realistic.Apply(plainEngine);
        PartDefinition scaledTank = realistic.Apply(PartCatalog.Require("tank_2x4"));

        PartInstance engine = loaded.Parts.Single(p => p.Definition.Id == "engine_hawk");
        PartInstance tank = loaded.Parts.Single(p => p.Definition.Id == "tank_2x4");

        Assert.Equal(scaledEngine.Isp, engine.Definition.Isp, 9);
        Assert.Equal(scaledEngine.DryMass, engine.Definition.DryMass, 9);
        Assert.Equal(scaledTank.DryMass, tank.Definition.DryMass, 9);
        Assert.Equal(original.TotalMass, loaded.TotalMass, 9);
    }

    [Fact]
    public void UnaPartidaEscalada_GuardaYReleeLasMismasCifras()
    {
        SolarSystem system = WorldOf(Difficulty.Realistic);
        CelestialBody earth = system.Require("Earth");
        var sim = new FlightSimulator(
            system,
            ScaledVessel(Difficulty.Realistic),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));

        DifficultyPreset realistic = DifficultyPresets.For(Difficulty.Realistic);

        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));
        var loaded = SaveGameService.Load(json, system);

        PartInstance engine = loaded.Vessel.Parts.Single(p => p.Definition.Id == "engine_hawk");
        PartInstance tank = loaded.Vessel.Parts.Single(p => p.Definition.Id == "tank_2x4");

        Assert.Equal(realistic.Apply(PartCatalog.Require("engine_hawk")).Isp, engine.Definition.Isp, 9);
        Assert.Equal(realistic.Apply(PartCatalog.Require("engine_hawk")).DryMass, engine.Definition.DryMass, 9);
        Assert.Equal(realistic.Apply(PartCatalog.Require("tank_2x4")).DryMass, tank.Definition.DryMass, 9);
        Assert.Equal(sim.Vessel.TotalMass, loaded.Vessel.TotalMass, 9);
    }

    [Fact]
    public void UnaPartidaEscalada_DeclaraSusCifrasEnElArchivo()
    {
        SolarSystem system = WorldOf(Difficulty.Realistic);
        CelestialBody earth = system.Require("Earth");
        var sim = new FlightSimulator(
            system,
            ScaledVessel(Difficulty.Realistic),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));

        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));

        // Los numeros que el editor escalo con Realista son los que viajan: el
        // catalogo dice 240 y 3,5 para el mismo motor.
        Assert.Contains("\"Isp\": 360", json, System.StringComparison.Ordinal);
        Assert.Contains("\"DryMass\": 1.75", json, System.StringComparison.Ordinal);
    }

    [Fact]
    public void UnDisenioDelCatalogo_NoEscribeCifrasPropias()
    {
        // Sin escala el archivo no crece: un plano de Normal o Dificil se escribe
        // igual que antes de que el dato existiera.
        string json = VesselDesignStore.ToJson(TestVessels.TwoStage());

        Assert.DoesNotContain("\"Isp\"", json, System.StringComparison.Ordinal);
        Assert.DoesNotContain("\"DryMass\"", json, System.StringComparison.Ordinal);
    }

    [Fact]
    public void LasPiezasEscaladasYLasDelCatalogo_ConvivenEnElMismoArchivo()
    {
        SolarSystem system = WorldOf(Difficulty.Normal);
        CelestialBody earth = system.Require("Earth");

        // El editor escala la pieza que se coloca con la dificultad vigente, no
        // la que ya estaba: una nave puede llevar las dos y cada una tiene que
        // volver con sus propias cifras.
        var vessel = new Vessel("Mixta");
        vessel.AddPart(DifficultyPresets.For(Difficulty.Realistic).Apply(PartCatalog.Require("engine_hawk")), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);

        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));

        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));
        var loaded = SaveGameService.Load(json, system);

        PartInstance engine = loaded.Vessel.Parts.Single(p => p.Definition.Id == "engine_hawk");
        PartInstance tank = loaded.Vessel.Parts.Single(p => p.Definition.Id == "tank_2x4");

        Assert.Equal(
            DifficultyPresets.For(Difficulty.Realistic).Apply(PartCatalog.Require("engine_hawk")).Isp,
            engine.Definition.Isp,
            9);
        Assert.Equal(PartCatalog.Require("tank_2x4").DryMass, tank.Definition.DryMass, 9);
    }

    [Fact]
    public void UnaNaveDelCatalogo_EnUnMundoRealista_NoCambiaAlRecargar()
    {
        // La dificultad del mundo escala los planetas, no reescribe las piezas
        // que la nave ya trae. Si la carga reescalara con el nivel del mundo, la
        // partida rapida en Realista (que arma su nave con el catalogo) ganaria
        // ISP en silencio al pasar por F5 y F9.
        SolarSystem system = WorldOf(Difficulty.Realistic);
        CelestialBody earth = system.Require("Earth");
        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000.0, 0), Vec2d.Zero));

        string json = SaveGameService.ToJson(SaveGameService.Capture(sim));
        var loaded = SaveGameService.Load(json, system);

        PartDefinition catalog = PartCatalog.Require("engine_hawk");
        PartInstance engine = loaded.Vessel.Parts.Single(p => p.Definition.Id == "engine_hawk");

        Assert.Equal(catalog.Isp, engine.Definition.Isp, 9);
        Assert.Equal(catalog.DryMass, engine.Definition.DryMass, 9);
    }

    [Fact]
    public void UnDisenioViejo_SinCifrasPropias_SeAbreConLasCifrasDelCatalogo()
    {
        // Asi se escribia un plano antes del item 494: version 1 y solo el
        // identificador. Abre y se comporta como antes, sin ningun campo nuevo.
        const string json = """
            {
              "Version": 1,
              "Name": "Vieja",
              "Parts": [
                { "DefinitionId": "engine_hawk", "GridX": 0, "GridY": 0, "Rotation": 0 },
                { "DefinitionId": "tank_2x4", "GridX": 0, "GridY": 2, "Rotation": 0 }
              ]
            }
            """;

        Vessel loaded = VesselDesignStore.FromJson(json);

        PartDefinition catalogEngine = PartCatalog.Require("engine_hawk");
        PartDefinition catalogTank = PartCatalog.Require("tank_2x4");
        PartInstance engine = loaded.Parts.Single(p => p.Definition.Id == "engine_hawk");
        PartInstance tank = loaded.Parts.Single(p => p.Definition.Id == "tank_2x4");

        Assert.Equal(catalogEngine.Isp, engine.Definition.Isp, 9);
        Assert.Equal(catalogEngine.DryMass, engine.Definition.DryMass, 9);
        Assert.Equal(catalogTank.DryMass, tank.Definition.DryMass, 9);
    }

    [Fact]
    public void UnaPartidaVieja_SinCifrasPropias_SeAbreConLasCifrasDelCatalogo()
    {
        // Partida v2 sin bloque de mundo ni cifras por pieza: abre con el mundo
        // de fabrica y con los numeros del catalogo, igual que antes del 494.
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
                "Parts": [
                  { "DefinitionId": "engine_hawk" },
                  { "DefinitionId": "tank_2x4", "Resources": { "Fuel": 12.5 } }
                ]
              }
            }
            """;

        FlightSimulator loaded = SaveGameService.Load(json, DefaultSolarSystem.Create());

        PartDefinition catalogTank = PartCatalog.Require("tank_2x4");
        PartInstance engine = loaded.Vessel.Parts.Single(p => p.Definition.Id == "engine_hawk");
        PartInstance tank = loaded.Vessel.Parts.Single(p => p.Definition.Id == "tank_2x4");

        Assert.Equal(PartCatalog.Require("engine_hawk").Isp, engine.Definition.Isp, 9);
        Assert.Equal(catalogTank.DryMass, tank.Definition.DryMass, 9);
        Assert.Equal(12.5, tank.Fuel, 9);
    }

    [Fact]
    public void UnDisenioConIspPropioInvalido_ProduceErrorClaro()
    {
        const string json = """
            {
              "Version": 1,
              "Name": "Rota",
              "Parts": [ { "DefinitionId": "engine_hawk", "Isp": -1 } ]
            }
            """;

        var error = Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(json));

        Assert.Contains("ISP propio", error.Message, System.StringComparison.Ordinal);
        Assert.Contains("engine_hawk", error.Message, System.StringComparison.Ordinal);
    }

    [Fact]
    public void UnaPartidaConMasaPropiaInvalida_ProduceErrorClaro()
    {
        const string json = """
            {
              "Version": 3,
              "BodyCodeName": "Earth",
              "PositionX": 7000000,
              "PositionY": 0,
              "VelocityX": 0,
              "VelocityY": 0,
              "Mode": "Physics",
              "Vessel": {
                "Name": "Rota",
                "Parts": [ { "DefinitionId": "tank_2x4", "DryMass": -1 } ]
              }
            }
            """;

        var error = Assert.Throws<SaveGameException>(
            () => SaveGameService.Load(json, DefaultSolarSystem.Create()));

        Assert.Contains("masa seca propia", error.Message, System.StringComparison.Ordinal);
        Assert.Contains("tank_2x4", error.Message, System.StringComparison.Ordinal);
    }

    // El caso no finito si llega desde un archivo: `1e400` es un numero JSON
    // valido y .NET lo convierte en infinito, asi que el rechazo por «no
    // finito» de ScaledNumbers no es un mensaje inalcanzable. Los literales
    // `NaN` e `Infinity` no son JSON y los rechaza el lector antes de que
    // exista un numero que revisar: por eso los dos casos se prueban por
    // separado y con su propio mensaje.
    [Theory]
    [InlineData("1e400")]
    [InlineData("-1e400")]
    public void UnDisenioConIspPropioDesbordado_ProduceErrorClaro(string literal)
    {
        string json = "{ \"Version\": 2, \"Name\": \"Rota\", \"Parts\": [ { \"DefinitionId\": \"engine_hawk\", \"Isp\": "
            + literal + " } ] }";

        var error = Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(json));

        Assert.Equal(
            "La pieza 'engine_hawk' tiene un ISP propio que no es un numero finito y no negativo.",
            error.Message);
    }

    [Theory]
    [InlineData("1e400")]
    [InlineData("-1e400")]
    public void UnaPartidaConMasaPropiaDesbordada_ProduceErrorClaro(string literal)
    {
        string json = """
            {
              "Version": 3,
              "BodyCodeName": "Earth",
              "PositionX": 7000000,
              "PositionY": 0,
              "VelocityX": 0,
              "VelocityY": 0,
              "Mode": "Physics",
              "Vessel": { "Name": "Rota", "Parts": [ { "DefinitionId": "tank_2x4", "DryMass": LITERAL } ] }
            }
            """.Replace("LITERAL", literal, System.StringComparison.Ordinal);

        var error = Assert.Throws<SaveGameException>(
            () => SaveGameService.Load(json, DefaultSolarSystem.Create()));

        Assert.Equal(
            "La pieza 'tank_2x4' tiene una masa seca propia que no es un numero finito y no negativo.",
            error.Message);
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    public void UnDisenioConLiteralNoFinito_SeRechazaComoJsonInvalido(string literal)
    {
        string json = "{ \"Version\": 2, \"Name\": \"Rota\", \"Parts\": [ { \"DefinitionId\": \"engine_hawk\", \"Isp\": "
            + literal + " } ] }";

        var error = Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(json));

        Assert.Equal("El disenio guardado no es JSON valido.", error.Message);
        Assert.IsType<System.Text.Json.JsonException>(error.InnerException);
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    public void UnaPartidaConLiteralNoFinito_SeRechazaComoJsonInvalido(string literal)
    {
        string json = """
            {
              "Version": 3,
              "BodyCodeName": "Earth",
              "PositionX": 7000000,
              "PositionY": 0,
              "VelocityX": 0,
              "VelocityY": 0,
              "Mode": "Physics",
              "Vessel": { "Name": "Rota", "Parts": [ { "DefinitionId": "engine_hawk", "Isp": LITERAL } ] }
            }
            """.Replace("LITERAL", literal, System.StringComparison.Ordinal);

        var error = Assert.Throws<SaveGameException>(
            () => SaveGameService.Load(json, DefaultSolarSystem.Create()));

        Assert.Equal("La partida guardada no es JSON valido.", error.Message);
        Assert.IsType<System.Text.Json.JsonException>(error.InnerException);
    }

    [Fact]
    public void UnDisenioConUnaSolaCifraPropia_CompletaLaOtraDelCatalogo()
    {
        // Los dos campos son aditivos e independientes: un archivo escrito a
        // mano con uno solo no puede inventar cero en el otro. Sin esta
        // asercion el respaldo `?? catalog` de ScaledNumbers.With no lo mira
        // nadie, porque la salida temprana de las dos cifras nulas lo deja
        // inalcanzable para una pieza del catalogo.
        const string json = """
            {
              "Version": 1,
              "Name": "Parcial",
              "Parts": [
                { "DefinitionId": "engine_kolibri", "DryMass": 1.75 },
                { "DefinitionId": "engine_hawk", "Isp": 300 }
              ]
            }
            """;

        Vessel loaded = VesselDesignStore.FromJson(json);

        PartInstance kolibri = loaded.Parts.Single(p => p.Definition.Id == "engine_kolibri");
        PartInstance hawk = loaded.Parts.Single(p => p.Definition.Id == "engine_hawk");

        Assert.Equal(PartCatalog.Require("engine_kolibri").Isp, kolibri.Definition.Isp, 9);
        Assert.Equal(1.75, kolibri.Definition.DryMass, 9);
        Assert.Equal(300, hawk.Definition.Isp, 9);
        Assert.Equal(PartCatalog.Require("engine_hawk").DryMass, hawk.Definition.DryMass, 9);
    }
}
