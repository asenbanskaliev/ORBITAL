using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica los tutoriales: el de construcción sólo avanza cuando la nave
/// cumple cada paso y en el orden publicado, el de vuelo exige subir antes de
/// dar el regreso por cumplido (por el orden de sus pasos), y el progreso
/// sobrevive al viaje por JSON.
/// </summary>
public class TutorialTests
{
    /// <summary>Altura de despegue claramente por encima del umbral del tutorial.</summary>
    private const double AlturaDeAscenso = 5_000.0;

    /// <summary>Altura por debajo del umbral, para probar que no se completa.</summary>
    private const double AlturaInsuficiente = 500.0;

    private static FlightSimulator InFlight(Vessel vessel, double altitude, FlightMode mode)
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        var position = new Vec2d(earth.Radius + altitude, 0);
        var simulator = new FlightSimulator(
            system, vessel, earth, new OrbitalState(0, position, Vec2d.Zero));
        simulator.RestoreState(0, position, Vec2d.Zero, 0, mode, 0);
        return simulator;
    }

    [Fact]
    public void ElTutorialDeConstruccion_NoAvanzaSinPiezas()
    {
        Tutorial tutorial = BuildTutorial.Create();
        var vessel = new Vessel("Vacia");

        Tutorial evaluated = BuildTutorial.Evaluate(tutorial, vessel);

        Assert.Same(tutorial, evaluated);
        Assert.False(evaluated.IsComplete);
        Assert.NotNull(evaluated.Current);
        Assert.Equal("command", evaluated.Current!.Id);
        Assert.Empty(evaluated.CompletedStepIds);

        // Una pieza de mando alcanza para el primer paso, no para los demás.
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);

        BuildTutorial.Evaluate(evaluated, vessel);

        Assert.True(evaluated.IsCompleted("command"));
        Assert.False(evaluated.IsCompleted("tank"));
        Assert.Equal("tank", evaluated.Current!.Id);
    }

    [Fact]
    public void ElTutorialDeConstruccion_CompletaEnOrden()
    {
        var vessel = new Vessel("Completa");
        // Pieza suelta a propósito: mantiene la nave inválida hasta que se quita.
        PartInstance strut = vessel.AddPart(PartCatalog.Require("strut_1x1"), 4, 0);
        Tutorial tutorial = BuildTutorial.Create();

        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
        BuildTutorial.Evaluate(tutorial, vessel);
        Assert.Equal("tank", tutorial.Current!.Id);

        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        BuildTutorial.Evaluate(tutorial, vessel);
        Assert.Equal("engine", tutorial.Current!.Id);

        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        BuildTutorial.Evaluate(tutorial, vessel);
        Assert.Equal("parachute", tutorial.Current!.Id);

        vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0, 8);
        BuildTutorial.Evaluate(tutorial, vessel);
        Assert.Equal("valid", tutorial.Current!.Id);
        Assert.False(vessel.Validate().IsValid);

        // Al quitar la pieza suelta la nave queda válida y el tutorial termina.
        vessel.RemovePart(strut.Id);
        BuildTutorial.Evaluate(tutorial, vessel);

        Assert.True(vessel.Validate().IsValid);
        Assert.True(tutorial.IsComplete);
        Assert.Null(tutorial.Current);
    }

    [Fact]
    public void NoSePuedeCompletarUnPasoFueraDeOrden()
    {
        Tutorial tutorial = BuildTutorial.Create();

        Assert.False(tutorial.TryComplete("valid"));
        Assert.False(tutorial.TryComplete("tank"));
        Assert.False(tutorial.TryComplete("command "));
        Assert.Empty(tutorial.CompletedStepIds);

        Assert.True(tutorial.TryComplete("command"));
        Assert.False(tutorial.TryComplete("command"));
        Assert.True(tutorial.IsCompleted("command"));
        Assert.Equal("tank", tutorial.Current!.Id);
    }

    [Theory]
    [InlineData(FlightMode.Destroyed)]
    [InlineData(FlightMode.Splashed)]
    public void ElTutorialDeVuelo_NoConfundeFracasoOAmerizajeConDespegue(FlightMode mode)
    {
        var simulator = InFlight(TestVessels.TwoStage(), AlturaInsuficiente, mode);
        Tutorial tutorial = FlightTutorial.Create();
        FlightTutorial.Evaluate(tutorial, simulator);
        Assert.Empty(tutorial.CompletedStepIds);
        Assert.Equal("launch", tutorial.Current!.Id);
    }

    [Fact]
    public void ElTutorialDeVuelo_NoPremiaAltitudEnNaveDestruida()
    {
        var simulator = InFlight(TestVessels.TwoStage(), AlturaInsuficiente, FlightMode.Physics);
        Tutorial tutorial = FlightTutorial.Create();
        FlightTutorial.Evaluate(tutorial, simulator);
        simulator.RestoreState(0, new Vec2d(simulator.CurrentBody.Radius + AlturaDeAscenso, 0),
            Vec2d.Zero, 0, FlightMode.Destroyed, 0);
        FlightTutorial.Evaluate(tutorial, simulator);
        Assert.Equal("altitude", tutorial.Current!.Id);
        Assert.Single(tutorial.CompletedStepIds);
    }

    [Fact]
    public void ElTutorialDeVuelo_NoDaPorAterrizadoSinHaberSubido()
    {
        var simulator = InFlight(TestVessels.TwoStage(), 0.0, FlightMode.Landed);
        Tutorial tutorial = FlightTutorial.Create();

        FlightTutorial.Evaluate(tutorial, simulator);
        Assert.Equal("launch", tutorial.Current!.Id);

        // Despega, pero se queda por debajo de los 1000 m.
        simulator.RestoreState(
            0, new Vec2d(simulator.CurrentBody.Radius + AlturaInsuficiente, 0), Vec2d.Zero, 0,
            FlightMode.Physics, 0);
        FlightTutorial.Evaluate(tutorial, simulator);

        Assert.True(tutorial.IsCompleted("launch"));
        Assert.False(tutorial.IsCompleted("altitude"));
        Assert.Equal("altitude", tutorial.Current!.Id);

        // Vuelve a tocar el suelo sin haber superado la altura: no es regreso.
        simulator.RestoreState(
            0, new Vec2d(simulator.CurrentBody.Radius, 0), Vec2d.Zero, 0,
            FlightMode.Landed, 0);
        FlightTutorial.Evaluate(tutorial, simulator);

        Assert.False(tutorial.IsCompleted("landed"));
        Assert.False(tutorial.IsComplete);
        Assert.Equal("altitude", tutorial.Current!.Id);
    }

    [Fact]
    public void ElTutorialDeVuelo_SinPasoDeAltura_TerminaAlAterrizar()
    {
        // El orden de los pasos es lo único que exige subir antes de dar el
        // regreso por cumplido: Evaluate sólo completa el paso actual. Por eso
        // un tutorial que no publica el paso de altura no puede quedar imposible
        // de terminar. Es el escenario que distinguía el guardián que preguntaba
        // por "altitude" desde "landed": no hay un paso con ese identificador,
        // así que nunca figuraba como completado.
        var simulator = InFlight(TestVessels.TwoStage(), AlturaInsuficiente, FlightMode.Physics);
        var tutorial = new Tutorial(new[]
        {
            TutorialStep.For(FlightTutorial.TutorialId, "launch"),
            TutorialStep.For(FlightTutorial.TutorialId, "landed"),
        });

        FlightTutorial.Evaluate(tutorial, simulator);

        Assert.True(tutorial.IsCompleted("launch"));
        Assert.Equal("landed", tutorial.Current!.Id);
        Assert.False(tutorial.IsCompleted("landed"));

        // Toca el suelo: el regreso se cumple sin exigir un paso inexistente.
        simulator.RestoreState(
            0, new Vec2d(simulator.CurrentBody.Radius, 0), Vec2d.Zero, 0,
            FlightMode.Landed, 0);
        FlightTutorial.Evaluate(tutorial, simulator);

        Assert.True(tutorial.IsCompleted("landed"));
        Assert.True(tutorial.IsComplete);
        Assert.Null(tutorial.Current);
    }

    [Fact]
    public void ElTutorialDeVuelo_CompletaConAscensoYRegreso()
    {
        Vessel vessel = TestVessels.TwoStage();
        var simulator = InFlight(vessel, 0.0, FlightMode.Landed);
        Tutorial tutorial = FlightTutorial.Create();

        FlightTutorial.Evaluate(tutorial, simulator);
        Assert.Equal("launch", tutorial.Current!.Id);

        // Despega y supera la altura mínima.
        simulator.RestoreState(
            0, new Vec2d(simulator.CurrentBody.Radius + AlturaDeAscenso, 0), Vec2d.Zero, 0,
            FlightMode.Physics, 0);
        FlightTutorial.Evaluate(tutorial, simulator);

        Assert.True(tutorial.IsCompleted("launch"));
        Assert.True(tutorial.IsCompleted("altitude"));
        Assert.Equal("stage", tutorial.Current!.Id);

        // Separa la primera etapa y vuelve a tocar el suelo.
        vessel.AdvanceStage();
        FlightTutorial.Evaluate(tutorial, simulator);
        Assert.True(tutorial.IsCompleted("stage"));
        Assert.Equal("landed", tutorial.Current!.Id);

        simulator.RestoreState(
            0, new Vec2d(simulator.CurrentBody.Radius, 0), Vec2d.Zero, 0,
            FlightMode.Landed, 0);
        FlightTutorial.Evaluate(tutorial, simulator);

        Assert.True(tutorial.IsComplete);
        Assert.Null(tutorial.Current);
    }

    [Fact]
    public void ProgresoIntermedio_ViajaEnPartidaIndividualYFlota()
    {
        var sim = InFlight(TestVessels.TwoStage(), AlturaDeAscenso, FlightMode.Physics);
        var tutorial = FlightTutorial.Evaluate(FlightTutorial.Create(), sim);
        var progress = new TutorialProgress();
        progress.Track(FlightTutorial.TutorialId, tutorial);
        Assert.Equal("stage", progress.Resume(FlightTutorial.TutorialId).Current!.Id);
        var fleet = new VesselFleet(sim.World);
        fleet.Adopt(sim);
        foreach (string json in new[] {
            SaveGameService.ToJson(SaveGameService.Capture(sim, progress)),
            FleetSaveService.ToJson(FleetSaveService.Capture(fleet, progress))
        })
        {
            var restored = SaveGameService.ReadTutorials(json);
            Assert.Equal("stage", restored.Resume(FlightTutorial.TutorialId).Current!.Id);
            Assert.False(restored.IsCompleted(FlightTutorial.TutorialId));
            restored.Restart(FlightTutorial.TutorialId);
            Assert.Equal("launch", restored.Resume(FlightTutorial.TutorialId).Current!.Id);
        }
        Assert.Equal("stage", TutorialProgress.FromJson(progress.ToJson()).Resume(FlightTutorial.TutorialId).Current!.Id);
    }

    [Fact]
    public void ProgresoIntermedio_NoAceptaPasosFueraDeOrden()
    {
        const string invalid = """
            {"Version":8,"Tutorials":{"CompletedTutorials":[],"PartialSteps":{"flight":["altitude"]}}}
            """;
        Assert.Throws<SaveGameException>(() => SaveGameService.ReadTutorials(invalid));
    }

    [Fact]
    public void RepetirTutorial_NoBorraOtrosLogros()
    {
        var progress = new TutorialProgress();
        progress.Complete(BuildTutorial.TutorialId);
        progress.Complete(FlightTutorial.TutorialId);
        progress.Restart(FlightTutorial.TutorialId);
        Assert.True(progress.IsCompleted(BuildTutorial.TutorialId));
        Assert.False(progress.IsCompleted(FlightTutorial.TutorialId));
        Assert.Equal("launch", progress.Resume(FlightTutorial.TutorialId).Current!.Id);
    }

    [Fact]
    public void ElProgreso_SeGuardaYCargaSinPerderTutoriales()
    {
        var progress = new TutorialProgress();
        Assert.True(progress.Complete(BuildTutorial.TutorialId));
        Assert.True(progress.Complete(FlightTutorial.TutorialId));
        Assert.False(progress.Complete(FlightTutorial.TutorialId));

        string json = progress.ToJson();
        TutorialProgress loaded = TutorialProgress.FromJson(json);

        Assert.Equal(TutorialProgress.CurrentVersion, loaded.Version);
        Assert.True(loaded.IsCompleted(BuildTutorial.TutorialId));
        Assert.True(loaded.IsCompleted(FlightTutorial.TutorialId));
        Assert.Equal(2, loaded.CompletedTutorials.Count);
        Assert.Contains("\n", json);
        Assert.Contains("CompletedTutorials", json);
    }

    /// <summary>
    /// El progreso completado viaja dentro de la partida: la partida guardada
    /// lleva su bloque, no se reescribe el archivo por separado, y al releerlo
    /// el tutorial cumplido vuelve cumplido. Sin esto, el tutorial volvía a
    /// empezar en cada sesión porque nadie guardaba lo jugado.
    /// </summary>
    [Fact]
    public void ElProgresoDeTutoriales_ViajaEnLaPartidaYSeRelee()
    {
        FlightSimulator simulator = InFlight(TestVessels.TwoStage(), 0.0, FlightMode.Landed);
        var progress = new TutorialProgress();
        Assert.True(progress.Complete(FlightTutorial.TutorialId));

        string json = SaveGameService.ToJson(SaveGameService.Capture(simulator, progress));

        // El archivo declara la versión del formato que esta compilación escribe
        // y el progreso viaja en su bloque.
        Assert.Contains("\"Version\": 8", json, System.StringComparison.Ordinal);
        Assert.Contains("\"Tutorials\"", json, System.StringComparison.Ordinal);
        Assert.Contains("\"CompletedTutorials\"", json, System.StringComparison.Ordinal);

        TutorialProgress reloaded = SaveGameService.ReadTutorials(json);

        Assert.True(reloaded.IsCompleted(FlightTutorial.TutorialId));
        Assert.False(reloaded.IsCompleted(BuildTutorial.TutorialId));

        // El vuelo se sigue leyendo entero: el bloque no toca la nave.
        FlightSimulator loaded = SaveGameService.Load(json, DefaultSolarSystem.Create());

        Assert.Equal(simulator.Vessel.Parts.Count, loaded.Vessel.Parts.Count);
    }

    /// <summary>
    /// Una partida escrita antes de que el progreso viajara al archivo no trae
    /// el bloque. Al leerla el progreso arranca en fábrica, sin romper la
    /// carga, y una partida sin progreso tampoco escribe el bloque.
    /// </summary>
    [Fact]
    public void UnaPartidaSinProgresoDeTutoriales_AbreEnFabrica()
    {
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "PositionX": 7000000,
              "PositionY": 0,
              "VelocityX": 0,
              "VelocityY": 0,
              "Mode": "Physics",
              "Vessel": { "Name": "Vieja", "Parts": [ { "DefinitionId": "capsule_small" } ] }
            }
            """;

        TutorialProgress progress = SaveGameService.ReadTutorials(json);

        Assert.Empty(progress.CompletedTutorials);

        // La partida se sigue abriendo y, sin progreso, no se le agrega el bloque.
        FlightSimulator loaded = SaveGameService.Load(json, DefaultSolarSystem.Create());

        Assert.Single(loaded.Vessel.Parts);
        Assert.DoesNotContain(
            "Tutorials",
            SaveGameService.ToJson(SaveGameService.Capture(loaded)),
            System.StringComparison.Ordinal);
    }
}
