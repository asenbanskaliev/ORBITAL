using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Guardas de la partida individual que el barrido de mutaciones dejó sin
/// dientes: la partida nula, la versión por debajo del primer formato
/// soportado, la pieza nula, la clave de recurso numérica, la reserva de gas
/// negativa, el ángulo de vectorización fuera de rango y el modo de vuelo
/// desconocido.
/// </summary>
public class PersistenceGuardTests
{
    private static SolarSystem World => DefaultSolarSystem.Create();

    [Fact]
    public void UnaPartidaNula_SeRechazaComoVacia()
    {
        // El JSON "null" se deserializa a nulo: sin la guarda, la carga sigue
        // con una referencia nula y falla con NullReferenceException.
        var error = Assert.Throws<SaveGameException>(() => SaveGameService.Load("null", World));

        Assert.Contains("vacia", error.Message);
    }

    [Fact]
    public void UnaVersionPorDebajoDeLaPrimera_SeRechaza()
    {
        // La versión 1 es la más vieja que se lee; la 0 no existió nunca y no
        // puede colarse por el borde de abajo del rango.
        const string json = """
            {
              "Version": 0,
              "BodyCodeName": "Earth",
              "Vessel": { "Name": "X", "Parts": [ { "DefinitionId": "probe_core" } ] }
            }
            """;

        var error = Assert.Throws<SaveGameException>(() => SaveGameService.Load(json, World));

        Assert.Contains("no soportada", error.Message);
    }

    [Fact]
    public void UnaPiezaNula_SeRechazaComoVacia()
    {
        // La lista puede traer un hueco: no es una pieza sin identificador, es
        // la ausencia de la pieza, y el mensaje lo dice.
        const string json = """
            {
              "Version": 1,
              "BodyCodeName": "Earth",
              "Vessel": { "Name": "X", "Parts": [ null ] }
            }
            """;

        var error = Assert.Throws<SaveGameException>(() => SaveGameService.Load(json, World));

        Assert.Contains("vacia", error.Message);
    }

    [Fact]
    public void UnaClaveDeRecursoNumerica_SeRechaza()
    {
        // La clave se compara contra los nombres del enum: "0" no es Fuel. Con
        // Enum.TryParse se colaría como el recurso de índice cero.
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "Vessel": {
                "Name": "X",
                "Parts": [ { "DefinitionId": "tank_2x4", "Resources": { "0": 1.0 } } ]
              }
            }
            """;

        var error = Assert.Throws<SaveGameException>(() => SaveGameService.Load(json, World));

        Assert.Contains("recurso '0'", error.Message);
    }

    [Fact]
    public void UnaReservaDeGasNegativa_SeRechaza()
    {
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "Vessel": {
                "Name": "X",
                "Parts": [ { "DefinitionId": "balloon_2x2", "GasRemaining": -5.0 } ]
              }
            }
            """;

        var error = Assert.Throws<SaveGameException>(() => SaveGameService.Load(json, World));

        Assert.Contains("gas negativa", error.Message);
    }

    [Fact]
    public void UnAnguloDeVectorizacionFueraDeRango_SeRecorta()
    {
        // El vuelo aplica el límite del motor; la carga tiene que dejar el mismo
        // estado, no el ángulo del archivo.
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "PositionX": 414970,
              "VelocityY": 1500,
              "Vessel": {
                "Name": "X",
                "Parts": [ { "DefinitionId": "engine_kolibri", "GimbalAngle": 99.0 } ]
              }
            }
            """;

        PartInstance engine = SaveGameService.Load(json, World).Vessel.Parts[0];
        double range = PartCatalog.Require("engine_kolibri").GimbalRange;

        Assert.True(range > 0.0, "el motor de prueba necesita un rango de cardán declarado");
        Assert.Equal(range, engine.GimbalAngle, 9);
    }

    [Fact]
    public void UnModoDeVueloDesconocido_SeLeeComoFisica()
    {
        // Un modo que esta compilación no conoce no puede dejar el vuelo en un
        // estado que no existe: se lee como el modo por defecto.
        const string json = """
            {
              "Version": 2,
              "BodyCodeName": "Earth",
              "PositionX": 414970,
              "VelocityY": 1500,
              "Mode": "Teletransporte",
              "Vessel": { "Name": "X", "Parts": [ { "DefinitionId": "probe_core" } ] }
            }
            """;

        FlightSimulator loaded = SaveGameService.Load(json, World);

        Assert.Equal(FlightMode.Physics, loaded.Mode);
    }
}

/// <summary>
/// Guardas de la flota que el barrido de mutaciones dejó sin dientes: el texto
/// vacío, la raíz que no es objeto, el documento sin forma de flota ni de
/// partida suelta, la lista de naves ausente o vacía al restaurar, la nave nula,
/// el error de una nave que se envuelve, el número de la raíz que no decide la
/// forma, las dos versiones del archivo suelto y los argumentos nulos.
/// </summary>
public class FleetGuardTests
{
    private static SolarSystem World => DefaultSolarSystem.Create();

    [Fact]
    public void UnTextoVacio_SeRechazaComoFlotaVacia()
    {
        var error = Assert.Throws<FleetSaveException>(() => FleetSaveService.FromJson("   "));

        Assert.Contains("vacia", error.Message);
    }

    [Fact]
    public void UnDocumentoSinFormaDeFlota_SeRechaza()
    {
        // Raíz que no es objeto y objeto sin ninguna de las dos formas
        // conocidas: los dos son el mismo rechazo, con el mismo mensaje.
        var raiz = Assert.Throws<FleetSaveException>(() => FleetSaveService.FromJson("[1, 2]"));
        Assert.Contains("formato", raiz.Message);

        var campos = Assert.Throws<FleetSaveException>(() => FleetSaveService.FromJson("""{ "Foo": 1 }"""));
        Assert.Contains("formato", campos.Message);
    }

    [Fact]
    public void LaRestauracion_RechazaUnaFlotaSinListaYSinNaves()
    {
        var sinLista = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.Restore(new FleetSaveFile { Vessels = null! }, World));
        Assert.Contains("lista de naves", sinLista.Message);

        var sinNaves = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.Restore(new FleetSaveFile(), World));
        Assert.Contains("naves", sinNaves.Message);
    }

    [Fact]
    public void LaRestauracion_RechazaUnaNaveNula()
    {
        var file = new FleetSaveFile();
        file.Vessels.Add(null!);

        var error = Assert.Throws<FleetSaveException>(() => FleetSaveService.Restore(file, World));

        Assert.Contains("nave vacia", error.Message);
    }

    [Fact]
    public void LaRestauracion_EnvuelveElErrorDeUnaNave()
    {
        // El fallo de una nave no puede salir como SaveGameException: quien
        // restaura una flota sólo captura FleetSaveException.
        var file = new FleetSaveFile();
        file.Vessels.Add(new SaveGame { BodyCodeName = "PlanetaInventado" });

        var error = Assert.Throws<FleetSaveException>(() => FleetSaveService.Restore(file, World));

        Assert.Contains("No se pudo reconstruir", error.Message);
    }

    [Fact]
    public void UnSobreConCualquierNumeroEnLaRaiz_SeLeePorSuForma()
    {
        // La version de la raiz no decide la forma: el formato 1 de flota era un
        // SaveGame suelto y eso se ve en la estructura, no en el numero. Un sobre
        // cuya raiz declare 1 se lee como la flota que es, y el contenido se
        // valida por nave (item 473).
        const string json = """
            { "Version": 1, "Vessels": [ { "Version": 1, "BodyCodeName": "Earth" } ] }
            """;

        FleetSaveFile file = FleetSaveService.FromJson(json);

        Assert.Single(file.Vessels);
        Assert.Equal(1, file.Vessels[0].Version);
    }

    [Fact]
    public void UnaFlotaConListaNula_SeRechaza()
    {
        var error = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.FromJson("""{ "Version": 2, "Vessels": null }"""));

        Assert.Contains("lista de naves", error.Message);
    }

    [Fact]
    public void UnArchivoSueltoConVersionFueraDeRango_SeRechaza()
    {
        // El archivo suelto acepta el mismo rango que la carga de una nave: los
        // dos bordes, no sólo el de arriba.
        var baja = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.FromJson("""{ "Version": 0, "BodyCodeName": "Earth" }"""));
        Assert.Contains("no soportada", baja.Message);

        var alta = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.FromJson("""{ "Version": 99, "BodyCodeName": "Earth" }"""));
        Assert.Contains("99", alta.Message);
    }

    [Fact]
    public void UnaFlotaSinCampoDeVersion_SeLeeIgual()
    {
        // El sobre no necesita version propia: la del contenido la declara cada
        // nave y es la unica que se valida.
        const string json = """
            { "Vessels": [ { "Version": 2, "BodyCodeName": "Earth" } ] }
            """;

        FleetSaveFile file = FleetSaveService.FromJson(json);

        Assert.Single(file.Vessels);
        Assert.Equal(2, file.Vessels[0].Version);
    }

    [Fact]
    public void UnaVersionIlegibleEnLaRaiz_NoDecideNada()
    {
        // La raiz ya no declara version: un texto ahi es un campo desconocido y
        // lo que decide es el contenido. La version de la nave si tiene que ser un
        // numero, y si no lo es el archivo no se puede leer como flota.
        var raiz = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.FromJson("""{ "Version": "dos", "Vessels": [] }"""));
        Assert.Contains("naves", raiz.Message);

        var nave = Assert.Throws<FleetSaveException>(
            () => FleetSaveService.FromJson("""{ "Vessels": [ { "Version": "dos" } ] }"""));
        Assert.Contains("JSON", nave.Message);
    }

    [Fact]
    public void LaRestauracion_RechazaArgumentosNulos()
    {
        Assert.Throws<ArgumentNullException>(() => FleetSaveService.Restore(null!, World));
    }
}

/// <summary>
/// Guardas de la reversión que el barrido de mutaciones dejó sin dientes: la
/// tolerancia de un paso en el corte, el vuelo activo que pasa a ser el
/// restaurado y los argumentos nulos.
/// </summary>
public class RevertGuardTests
{
    private static SolarSystem Default => DefaultSolarSystem.Create();

    private static FlightSimulator InFlight(out SolarSystem system)
    {
        system = Default;
        var earth = system.Require("Earth");
        return new FlightSimulator(
            system,
            TestVessels.TwoStage(),
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 1_000_000.0, 0), Vec2d.Zero));
    }

    [Fact]
    public void UnPasoAntesDelCorte_LaToleranciaHabilitaElPunto()
    {
        // La integración suma pasos binarios: un instante que cae una fracción
        // de nanosegundo antes del corte cuenta como el corte.
        var sim = InFlight(out _);
        var stack = new RevertStack();
        stack.BeginFlight(sim);
        sim.RestoreState(
            RevertStack.ShortRevert.TotalSeconds - 1e-9,
            sim.RigidBody.Position,
            sim.RigidBody.Velocity,
            0.0,
            FlightMode.Physics,
            0);

        Assert.True(stack.CanRevertTo(RevertStack.ShortRevert));
    }

    [Fact]
    public void SinLanzamiento_VolverAlLanzamiento_SeRechaza()
    {
        SolarSystem system = Default;

        var error = Assert.Throws<InvalidOperationException>(() => new RevertStack().RevertToLaunch(system));

        Assert.Contains("lanzamiento", error.Message);
    }

    [Fact]
    public void VolverAlLanzamiento_ReiniciaElTiempoTranscurrido()
    {
        // Después de revertir, el vuelo activo es el restaurado: el tiempo
        // transcurrido se mide contra la foto y vale cero, no los segundos del
        // vuelo que se abandonó.
        var sim = InFlight(out var system);
        var stack = new RevertStack();
        stack.BeginFlight(sim);
        sim.AdvancePhysics(5.0);
        Assert.True(stack.ElapsedSeconds > 4.0, "el vuelo debería haber avanzado");

        stack.RevertToLaunch(system);

        Assert.Equal(0.0, stack.ElapsedSeconds, 6);
    }

    [Fact]
    public void RegistrarUnVueloNulo_SeRechaza()
    {
        Assert.Throws<ArgumentNullException>(() => new RevertStack().BeginFlight(null!));
    }
}
