using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Telemetry;
using Ors.Core.Text;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Item 517: la bitacora registra eventos, no solo muestras.
///
/// Verifica que cada suceso que el simulador puede medir deje una linea en el
/// historial: aterrizaje (tierra o agua), choque contra el terreno, orbita
/// estable alcanzada, reingreso atmosferico y acople. La deteccion es del
/// nucleo; aca se mide el registro, no el texto del panel.
///
/// La regla de repeticion es una linea por transicion: mientras el estado no
/// cambie, seguir observando no agrega nada (nada de una linea por fotograma).
/// Las claves con que el HUD redacta cada tipo se verifican contra la tabla en
/// los dos idiomas y sin acentos.
/// </summary>
[Collection("TextosLocalizados")]
public class TelemetryEventTests
{
    private static SolarSystem World => DefaultSolarSystem.Create();

    /// <summary>
    /// Nave de una etapa apoyada a un metro del suelo seco. Tarda menos de un
    /// segundo en tocar el terreno, sin atmosfera que estorbe.
    /// </summary>
    private static FlightSimulator OnDryGround(out SolarSystem system)
    {
        system = World;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);
        double terrain = system.TerrainHeightAt(earth, angle);
        double radius = earth.Radius + terrain + 1.0;
        Vec2d position = Vec2d.FromAngle(angle, radius);

        // La nave ya viaja con el suelo: el descenso es vertical respecto de la
        // superficie y no un deslizamiento a 46 m/s contra ella.
        return new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, position, TestVessels.SurfaceVelocity(earth, position)));
    }

    /// <summary>Caida de 200 m sobre suelo seco: el golpe destruye la nave.</summary>
    private static FlightSimulator FallingOnDryGround(out SolarSystem system)
    {
        system = World;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);
        double terrain = system.TerrainHeightAt(earth, angle);
        double radius = earth.Radius + terrain + 200.0;

        return new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, Vec2d.FromAngle(angle, radius), Vec2d.Zero));
    }

    /// <summary>Nave en el vacio, a 200 km, sin orbita: cae en linea recta.</summary>
    private static FlightSimulator Suborbital(out SolarSystem system)
    {
        system = World;
        var earth = system.Require("Earth");

        return new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000.0, 0), Vec2d.Zero));
    }

    /// <summary>
    /// Reingreso real: entra desde arriba del borde de la atmosfera a 1,2 km/s.
    /// La altura inicial se mide contra el borde del cuerpo, no contra una
    /// cifra fija: la Tierra del sistema por defecto tiene 30 km de atmosfera.
    /// </summary>
    private static FlightSimulator FallingFromSpace(out SolarSystem system)
    {
        system = World;
        var earth = system.Require("Earth");
        var vessel = new Vessel("Reingreso");
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 4);
        vessel.SetEngines(false);

        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(
                0,
                new Vec2d(earth.Radius + earth.Atmosphere!.Height + 50_000.0, 0),
                new Vec2d(0, -1200)));
        sim.RigidBody.Angle = 0;
        return sim;
    }

    /// <summary>
    /// Nave sin escudo a 20 km de altura entrando a 1,2 km/s: el calor la
    /// destruye antes de que el terreno la alcance (misma corrida que
    /// <c>ThermalTests.ReingresoSinEscudo_SinProteccionLaCapsulaTambienSeQuema</c>).
    /// </summary>
    private static FlightSimulator BurningUp(out SolarSystem system)
    {
        system = World;
        var earth = system.Require("Earth");
        var vessel = new Vessel("Sin escudo");
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 4);
        vessel.SetEngines(false);

        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 20_000.0, 0), new Vec2d(0, -1200)));
        sim.RigidBody.Angle = 0;
        return sim;
    }

    /// <summary>Angulo de mar abierto, para el caso de amerizaje.</summary>
    private static double WaterAngle(SolarSystem system, CelestialBody body)
    {
        for (int i = 0; i < 720; i++)
        {
            double angle = i * System.Math.Tau / 720.0;

            if (system.IsWaterAt(body, angle))
            {
                return angle;
            }
        }

        throw new InvalidOperationException($"El cuerpo '{body.CodeName}' no tiene mar.");
    }

    [Fact]
    public void ElAterrizaje_DejaUnaLineaYNoSeRepiteMientrasElEstadoSigue()
    {
        var sim = OnDryGround(out _);
        var recorder = new TelemetryRecorder();

        // La primera observacion siembra el estado: todavia no aterrizo nada.
        recorder.Track(sim);
        Assert.Empty(recorder.Events);

        sim.AdvancePhysics(10.0);
        Assert.Equal(FlightMode.Landed, sim.Mode);

        recorder.Track(sim);

        FlightEvent landing = Assert.Single(recorder.Events);
        Assert.Equal(FlightEventKind.Landed, landing.Kind);
        Assert.Equal(sim.Time, landing.Time, 6);

        // Seguir observando la misma transicion no agrega renglones.
        for (int frame = 0; frame < 5; frame++)
        {
            recorder.Track(sim);
        }

        Assert.Single(recorder.Events);
    }

    [Fact]
    public void ElAmerizaje_TambienDejaLaLineaDeAterrizaje()
    {
        var system = World;
        var earth = system.Require("Earth");
        double angle = WaterAngle(system, earth);
        double surface = system.SurfaceRadiusAt(earth, angle);

        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(
                0,
                Vec2d.FromAngle(angle, surface + 1.0),
                TestVessels.SurfaceVelocity(earth, Vec2d.FromAngle(angle, surface + 1.0))));

        var recorder = new TelemetryRecorder();
        recorder.Track(sim);

        sim.AdvancePhysics(2.0);
        Assert.Equal(FlightMode.Splashed, sim.Mode);

        recorder.Track(sim);

        FlightEvent landing = Assert.Single(recorder.Events);
        Assert.Equal(FlightEventKind.Landed, landing.Kind);
    }

    [Fact]
    public void ElChoque_DejaUnaLineaUnaSolaVez()
    {
        var sim = FallingOnDryGround(out _);
        var recorder = new TelemetryRecorder();

        recorder.Track(sim);

        StepResult result = sim.AdvancePhysics(30.0);

        Assert.True(result.Crashed, "una caida de 200 m tiene que destruir la nave");
        Assert.Equal(FlightMode.Destroyed, sim.Mode);
        Assert.Equal(DestructionCause.Impact, sim.LastDestruction);

        recorder.Track(sim);

        FlightEvent crash = Assert.Single(recorder.Events);
        Assert.Equal(FlightEventKind.Crashed, crash.Kind);

        for (int frame = 0; frame < 5; frame++)
        {
            recorder.Track(sim);
        }

        Assert.Single(recorder.Events);
    }

    /// <summary>
    /// Una nave que se quema en el reingreso tambien termina destruida, pero no
    /// choco contra nada: la bitacora no puede escribir "choque" por eso.
    /// </summary>
    [Fact]
    public void LaDestruccionPorCalor_NoSeRegistraComoChoque()
    {
        var sim = BurningUp(out _);
        var recorder = new TelemetryRecorder();

        recorder.Track(sim);

        StepResult result = sim.AdvancePhysics(40.0);

        Assert.True(result.Overheated, $"modo {sim.Mode}, pico {sim.PeakTemperature:0}");
        Assert.Equal(FlightMode.Destroyed, sim.Mode);

        recorder.Track(sim);

        Assert.DoesNotContain(recorder.Events, e => e.Kind == FlightEventKind.Crashed);
    }

    [Fact]
    public void LaOrbitaAlcanzada_DejaUnaLineaUnaSolaVez()
    {
        var sim = Suborbital(out var system);
        var recorder = new TelemetryRecorder();

        // A 200 km sin velocidad lateral no hay orbita: la caida es radial.
        recorder.Track(sim);
        Assert.Empty(recorder.Events);

        sim.SetOrbit(200_000.0);
        recorder.Track(sim);

        FlightEvent reached = Assert.Single(recorder.Events);
        Assert.Equal(FlightEventKind.Orbit, reached.Kind);

        for (int frame = 0; frame < 5; frame++)
        {
            recorder.Track(sim);
        }

        Assert.Single(recorder.Events);
        Assert.NotNull(sim.CurrentOrbit);
    }

    /// <summary>
    /// Una orbita cuya periapsis queda por debajo del borde de la atmosfera no
    /// es una orbita estable: la nave vuelve a caer y no hay linea.
    /// </summary>
    [Fact]
    public void UnaOrbitaQueTocaLaAtmosfera_NoCuentaComoAlcanzada()
    {
        var sim = Suborbital(out _);
        var recorder = new TelemetryRecorder();

        recorder.Track(sim);

        sim.SetOrbit(20_000.0);
        recorder.Track(sim);

        Assert.DoesNotContain(recorder.Events, e => e.Kind == FlightEventKind.Orbit);

        // Tampoco una conica abierta: la nave que escapa no vuelve. Se siembra
        // un estado sin conica y se pasa al hiperbolico, que es la transicion
        // que la regla mira: el sembrado solo no escribe nada.
        var escape = Suborbital(out _);
        var escapeRecorder = new TelemetryRecorder();
        escapeRecorder.Track(escape);
        Assert.Null(escape.CurrentOrbit);

        escape.RestoreState(
            0,
            new Vec2d(escape.CurrentBody.Radius + 200_000.0, 0),
            new Vec2d(0, 12_000),
            0,
            FlightMode.Physics,
            0);

        Assert.False(
            escape.CurrentOrbit!.IsClosed,
            "la nave escapa: la conica tiene que estar abierta");

        escapeRecorder.Track(escape);

        Assert.DoesNotContain(escapeRecorder.Events, e => e.Kind == FlightEventKind.Orbit);
    }

    [Fact]
    public void ElReingreso_DejaUnaLineaAlCruzarElBordeDeLaAtmosfera()
    {
        var sim = FallingFromSpace(out var system);
        var recorder = new TelemetryRecorder();

        double border = system.Require("Earth").Atmosphere!.Height;
        Assert.True(sim.AltitudeAboveSeaLevel > border, "la nave arranca fuera de la atmosfera");

        recorder.Track(sim);
        Assert.Empty(recorder.Events);

        // El descenso cruza el borde en algun momento de los primeros cientos
        // de segundos; se avanza en tramos y se corta al entrar.
        for (int step = 0; step < 60 && sim.AltitudeAboveSeaLevel >= border; step++)
        {
            sim.AdvancePhysics(5.0);
        }

        Assert.True(sim.AltitudeAboveSeaLevel < border, "la nave ya entro en la atmosfera");

        recorder.Track(sim);

        FlightEvent reentry = Assert.Single(recorder.Events);
        Assert.Equal(FlightEventKind.Reentry, reentry.Kind);

        for (int frame = 0; frame < 5; frame++)
        {
            recorder.Track(sim);
        }

        Assert.Single(recorder.Events);
    }

    [Fact]
    public void ElAcople_DejaUnaLineaConElNombreDeLaNaveInvitada()
    {
        var sim = Suborbital(out _);
        var recorder = new TelemetryRecorder();

        recorder.Track(sim);
        recorder.RecordDock(sim, "Sonda");

        FlightEvent dock = Assert.Single(recorder.Events);
        Assert.Equal(FlightEventKind.Docked, dock.Kind);
        Assert.Equal("Sonda", dock.Detail);
        Assert.Equal(sim.Time, dock.Time, 6);
    }

    [Fact]
    public void LaBitacora_PublicaLosEventosDelMasViejoAlMasNuevo()
    {
        var sim = Suborbital(out _);
        var recorder = new TelemetryRecorder();

        recorder.Track(sim);
        recorder.RecordDock(sim, "Sonda");
        sim.AdvancePhysics(1.0);
        recorder.RecordDock(sim, "Nave de servicio");

        IReadOnlyList<FlightEvent> events = recorder.LogEvents(10);

        Assert.Equal(2, events.Count);
        Assert.Equal("Sonda", events[0].Detail);
        Assert.Equal("Nave de servicio", events[1].Detail);
        Assert.True(events[1].Time > events[0].Time);

        // El tope conserva lo mas nuevo: con un renglon, el que sale es el
        // ultimo evento y no el primero.
        Assert.Equal("Nave de servicio", Assert.Single(recorder.LogEvents(1)).Detail);
        Assert.Throws<ArgumentOutOfRangeException>(() => recorder.LogEvents(0));
    }

    [Fact]
    public void Limpiar_BorraLosEventosYVuelveASembrarElEstado()
    {
        var sim = OnDryGround(out _);
        var recorder = new TelemetryRecorder();

        recorder.Track(sim);
        sim.AdvancePhysics(10.0);
        recorder.Track(sim);
        Assert.Single(recorder.Events);

        recorder.Clear();

        Assert.Empty(recorder.Events);

        // Despues de limpiar, la primera observacion siembra otra vez: el
        // aterrizaje que ya estaba no se vuelve a escribir.
        recorder.Track(sim);
        Assert.Empty(recorder.Events);
    }

    [Theory]
    [InlineData(FlightEventKind.Landed)]
    [InlineData(FlightEventKind.Crashed)]
    [InlineData(FlightEventKind.Orbit)]
    [InlineData(FlightEventKind.Reentry)]
    [InlineData(FlightEventKind.Docked)]
    public void CadaTipoDeEvento_TieneSuTextoEnLosDosIdiomasSinAcentos(FlightEventKind kind)
    {
        try
        {
            string key = EventKey(kind);

            Localization.SetLanguage(Language.Spanish);
            Assert.True(Localization.Has(key), $"falta {key}");
            string spanish = Localization.Get(key);

            Localization.SetLanguage(Language.English);
            string english = Localization.Get(key);

            Assert.NotEqual(key, spanish);
            Assert.NotEqual(spanish, english);
            Assert.False(TieneAcentos(spanish), $"el texto castellano tiene acentos: {spanish}");
            Assert.False(TieneAcentos(english), $"el texto ingles tiene acentos: {english}");
        }
        finally
        {
            Localization.SetLanguage(Language.Spanish);
        }
    }

    /// <summary>
    /// La linea que envuelve el evento (hora y redaccion) y el encabezado de la
    /// lista tambien viven en la tabla y se escriben sin acentos.
    /// </summary>
    [Fact]
    public void LaLineaYElEncabezadoDeEventos_SalenDeLaTablaEnLosDosIdiomas()
    {
        try
        {
            foreach (string key in new[] { "hud.log.event.line", "hud.log.events" })
            {
                Localization.SetLanguage(Language.Spanish);
                Assert.True(Localization.Has(key), $"falta {key}");
                string spanish = Localization.Get(key);

                Localization.SetLanguage(Language.English);
                string english = Localization.Get(key);

                Assert.NotEqual(key, spanish);
                Assert.NotEqual(spanish, english);
                Assert.False(TieneAcentos(spanish), $"el texto castellano tiene acentos: {spanish}");
                Assert.False(TieneAcentos(english), $"el texto ingles tiene acentos: {english}");
            }
        }
        finally
        {
            Localization.SetLanguage(Language.Spanish);
        }
    }

    /// <summary>
    /// El panel de la bitacora no puede tener una copia de las frases: elige la
    /// clave del tipo y deja que la tabla redacte. La escena del HUD no maneja
    /// eventos (los arma el vuelo), asi que se vigila la fuente del panel, igual
    /// que <c>LocalizationTests</c> hace con el menu de pausa.
    /// </summary>
    [Fact]
    public void ElPanelDeBitacora_TomaLaRedaccionDeLosEventosDeLaTabla()
    {
        string fuente = File.ReadAllText(RutaDelRepositorio("game", "Scripts", "Hud.Log.cs"));

        Assert.Contains("Localization.Get(\"hud.log.event.line\")", fuente);
        Assert.Contains("Localization.Get(\"hud.log.events\")", fuente);
        Assert.Contains("LogEventKey", fuente);

        foreach (string copia in new[] { "\"aterrizaje\"", "\"choque\"", "\"orbita alcanzada\"", "\"reingreso atmosferico\"" })
        {
            Assert.DoesNotContain(copia, fuente);
        }
    }

    /// <summary>Sube desde el binario hasta la raiz del repositorio.</summary>
    private static string RutaDelRepositorio(params string[] partes)
    {
        DirectoryInfo? carpeta = new(AppContext.BaseDirectory);

        while (carpeta is not null)
        {
            string candidato = Path.Combine(new[] { carpeta.FullName }.Concat(partes).ToArray());

            if (File.Exists(candidato))
            {
                return candidato;
            }

            carpeta = carpeta.Parent;
        }

        throw new InvalidOperationException(
            $"no se encontro {Path.Combine(partes)} subiendo desde {AppContext.BaseDirectory}");
    }

    /// <summary>
    /// Misma derivacion que el HUD: el nombre del enum en minuscula inicial pide
    /// `hud.log.event.<nombre>`. Si las dos derivaciones se separan, la tabla
    /// devuelve la clave y la prueba de texto lo dice.
    /// </summary>
    private static string EventKey(FlightEventKind kind)
    {
        string name = kind.ToString();
        return $"hud.log.event.{char.ToLowerInvariant(name[0])}{name[1..]}";
    }

    private static bool TieneAcentos(string text)
        => text.Any(c => "áéíóúÁÉÍÓÚüÜñÑ".Contains(c));
}
