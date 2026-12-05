using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la puerta unica de escritura de los archivos del jugador (item 589,
/// C17-b; hallazgo F1 de la revision C13): toda escritura pasa por un temporal
/// del mismo directorio, se intercambia con reemplazo atomico donde el sistema
/// lo ofrece y deja la version anterior en <c>.bak</c>. Una escritura que no
/// puede completarse no toca el archivo vivo ni deja un archivo a medias.
///
/// La reproduccion del borrado de carrera (hallazgo B1) vive aca porque el
/// escritor de <c>carrera.json</c> es esta misma puerta: un archivo que la
/// compilacion no entiende se reescribe, y la version anterior tiene que seguir
/// siendo recuperable.
/// </summary>
public class PlayerFileTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    /// <summary>Directorio temporal propio de cada prueba, borrado al terminar.</summary>
    private sealed class Scratch : IDisposable
    {
        public Scratch()
        {
            Root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"ors-c17-{Guid.NewGuid():N}");
            System.IO.Directory.CreateDirectory(Root);
        }

        public string Root { get; }

        public string File(string name) => System.IO.Path.Combine(Root, name);

        public void Dispose()
        {
            try
            {
                System.IO.Directory.Delete(Root, recursive: true);
            }
            catch (System.IO.IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VersionFutura_SobreviveVariosGuardadosSinPerderSusBytes(bool fleet)
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        string future = fleet
            ? """{"Version":2,"Vessels":[{"Version":99,"Unknown":"dato futuro"},{"Version":6}]}"""
            : """{"Version":99,"Unknown":"dato futuro"}""";
        string current = fleet
            ? """{"Vessels":[{"Version":6}]}"""
            : """{"Version":6}""";
        // Un archivo con BOM y codificación distinta debe conservarse byte a byte.
        System.IO.File.WriteAllText(path, future, System.Text.Encoding.Unicode);
        byte[] expected = System.IO.File.ReadAllBytes(path);
        for (int i = 0; i < 4; i++) PlayerFile.Write(path, current);

        string[] archives = System.IO.Directory.GetFiles(scratch.Root, "*.future-*");
        Assert.Single(archives);
        Assert.Equal(expected, System.IO.File.ReadAllBytes(archives[0]));
        Assert.Equal(current, System.IO.File.ReadAllText(path));
        Assert.Equal(current, System.IO.File.ReadAllText(path + PlayerFile.BackupSuffix));
    }

    [Fact]
    public void RespaldoFuturoYaExistente_NoSePierdeAlRotar()
    {
        using var scratch = new Scratch();
        string path = scratch.File("carrera.json");
        const string current = """{"Version":1,"Funds":100}""";
        PlayerFile.Write(path, current);
        string backup = path + PlayerFile.BackupSuffix;
        System.IO.File.WriteAllText(backup, """{"Version":42,"Funds":98765,"Extra":true}""");
        byte[] expected = System.IO.File.ReadAllBytes(backup);

        PlayerFile.Write(path, current);

        string archive = Assert.Single(System.IO.Directory.GetFiles(scratch.Root, "*.future-*"));
        Assert.Equal(expected, System.IO.File.ReadAllBytes(archive));
        Assert.Equal(current, System.IO.File.ReadAllText(backup));
    }

    [Fact]
    public void ArchivoFuturo_NoSeSobrescribeSiNoPuedeArchivarse()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        const string future = """{"Version":99,"Extra":true}""";
        const string current = """{"Version":6}""";
        System.IO.File.WriteAllText(path, future);
        byte[] bytes = System.IO.File.ReadAllBytes(path);
        string hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        System.IO.Directory.CreateDirectory(path + ".future-" + hash);

        Assert.ThrowsAny<System.IO.IOException>(() => PlayerFile.Write(path, current));
        Assert.Equal(bytes, System.IO.File.ReadAllBytes(path));
        Assert.False(System.IO.File.Exists(path + PlayerFile.BackupSuffix));
    }

    [Fact]
    public void TemporalConIgualLongitudPeroBytesDistintos_NoSePublica()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        PlayerFile.Write(path, "anterior");
        PlayerFile.Write(path, "vigente");
        byte[] live = System.IO.File.ReadAllBytes(path);
        byte[] backup = System.IO.File.ReadAllBytes(path + PlayerFile.BackupSuffix);
        PlayerFile.FlushCompletedHook = temp => System.IO.File.WriteAllText(temp, "cambiado");
        try
        {
            Assert.Throws<System.IO.IOException>(() => PlayerFile.Write(path, "propuesto"[..8]));
        }
        finally { PlayerFile.FlushCompletedHook = null; }
        Assert.Equal(live, System.IO.File.ReadAllBytes(path));
        Assert.Equal(backup, System.IO.File.ReadAllBytes(path + PlayerFile.BackupSuffix));
        Assert.False(System.IO.File.Exists(path + PlayerFile.TempSuffix));
    }

    [Fact]
    public void EscrituraPorEncimaDelLimite_NoDestruyeUnaPartidaValida()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        PlayerFile.Write(path, "anterior");
        PlayerFile.Write(path, "vigente");
        Assert.Throws<PlayerFileTooLargeException>(() =>
            PlayerFile.Write(path, new string('x', 1_048_577)));
        Assert.Equal("vigente", System.IO.File.ReadAllText(path));
        Assert.Equal("anterior", System.IO.File.ReadAllText(path + PlayerFile.BackupSuffix));
        Assert.False(System.IO.File.Exists(path + PlayerFile.TempSuffix));
    }

    [Fact]
    public void Escritura_DejaLaVersionAnteriorEnElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");

        PlayerFile.Write(path, "primera version");
        PlayerFile.Write(path, "segunda version");

        Assert.Equal("segunda version", System.IO.File.ReadAllText(path));
        Assert.True(
            System.IO.File.Exists(path + PlayerFile.BackupSuffix),
            "la escritura no dejo respaldo de la version anterior");
        Assert.Equal(
            "primera version",
            System.IO.File.ReadAllText(path + PlayerFile.BackupSuffix));
    }

    [Fact]
    public void Escritura_SinArchivoPrevio_NoDejaRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");

        PlayerFile.Write(path, "unica version");

        Assert.Equal("unica version", System.IO.File.ReadAllText(path));
        Assert.False(
            System.IO.File.Exists(path + PlayerFile.BackupSuffix),
            "no hay version anterior que respaldar");
    }

    [Fact]
    public void Escritura_NoDejaTemporalesEnElDirectorio()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");

        PlayerFile.Write(path, "primera version");
        PlayerFile.Write(path, "segunda version");

        string[] names = System.IO.Directory
            .GetFiles(scratch.Root)
            .Select(System.IO.Path.GetFileName)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray()!;

        Assert.Equal(
            new[] { "partida.json", "partida.json.bak" },
            names);
    }

    [Fact]
    public void Escritura_QueNoPuedeEscribirElTemporal_NoTocaElArchivoVivo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        PlayerFile.Write(path, "version que no se puede perder");
        byte[] previous = System.IO.File.ReadAllBytes(path);

        // El temporal esta ocupado por un directorio: la escritura no puede
        // empezar. Es el mismo camino que un disco lleno o un permiso denegado.
        System.IO.Directory.CreateDirectory(path + PlayerFile.TempSuffix);

        Exception? error = Record.Exception(() => PlayerFile.Write(path, "contenido nuevo"));

        Assert.NotNull(error);
        Assert.Equal(previous, System.IO.File.ReadAllBytes(path));
        Assert.Equal(
            "version que no se puede perder",
            System.IO.File.ReadAllText(path));
    }

    [Fact]
    public void Escritura_QueNoPuedeReemplazar_NoTocaElArchivoVivo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        PlayerFile.Write(path, "version que no se puede perder");
        byte[] previous = System.IO.File.ReadAllBytes(path);

        // El respaldo esta ocupado por un directorio: el temporal se escribe
        // entero y el intercambio falla a mitad de camino.
        System.IO.Directory.CreateDirectory(path + PlayerFile.BackupSuffix);

        Exception? error = Record.Exception(() => PlayerFile.Write(path, "contenido nuevo"));

        Assert.NotNull(error);
        Assert.Equal(previous, System.IO.File.ReadAllBytes(path));
        Assert.False(
            System.IO.File.Exists(path + PlayerFile.TempSuffix),
            "un intercambio fallido dejo el temporal en el directorio");
    }

    /// <summary>
    /// La vuelta atras del camino sin reemplazo atomico (item 646). Donde el
    /// sistema no ofrece <c>File.Replace</c>, la puerta aparta el anterior al
    /// respaldo y despues pone el temporal; si ese movimiento falla, el anterior
    /// vuelve a la ruta viva y la excepcion sale sin dejar el archivo a medias.
    /// </summary>
    [Fact]
    public void SinReemplazoAtomico_SiElTemporalNoLlega_ElAnteriorVuelveASuRuta()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");

        PlayerFile.Write(path, "primera version");
        PlayerFile.Write(path, "segunda version");
        byte[] previous = System.IO.File.ReadAllBytes(path);

        Exception? error;
        PlayerFile.AtomicReplaceHook = (_, _, _) =>
            throw new PlatformNotSupportedException("sin reemplazo atomico");
        PlayerFile.TempMoveHook = (_, _) =>
            throw new IOException("el temporal no llega a la ruta viva");
        try
        {
            error = Record.Exception(() => PlayerFile.Write(path, "tercera version"));
        }
        finally
        {
            PlayerFile.TempMoveHook = null;
            PlayerFile.AtomicReplaceHook = null;
        }

        Assert.NotNull(error);
        Assert.Equal(previous, System.IO.File.ReadAllBytes(path));
        Assert.False(
            System.IO.File.Exists(path + PlayerFile.TempSuffix),
            "un intercambio fallido dejo el temporal en el directorio");
    }

    /// <summary>
    /// La puerta no cambia lo que hay en el archivo: los bytes son los mismos que
    /// dejaba <c>File.WriteAllText</c>, incluidos los acentos y sin marca de orden
    /// al principio. Un cambio de codificacion romperia los archivos ya escritos.
    /// </summary>
    [Fact]
    public void Escritura_ProduceLosMismosBytesQueElEscritorAnterior()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        string reference = scratch.File("referencia.json");

        string content = "{\n  \"nombre\": \"Nave Ñandú\",\n  \"lineas\": [1, 2, 3]\n}";

        PlayerFile.Write(path, content);
        System.IO.File.WriteAllText(reference, content);

        Assert.Equal(
            System.IO.File.ReadAllBytes(reference),
            System.IO.File.ReadAllBytes(path));
    }

    /// <summary>
    /// Los siete escritores del nucleo comparten la puerta: el segundo guardado
    /// de cualquiera de ellos tiene que dejar el primero en el respaldo. Si uno
    /// volviera a <c>File.WriteAllText</c>, esta tabla lo delata.
    /// </summary>
    [Fact]
    public void TodosLosEscritoresDelNucleo_DejanRespaldoDeLaVersionAnterior()
    {
        using var scratch = new Scratch();
        CelestialBody earth = World.Require("Earth");

        var writers = new (string Name, Action<string> Primero, Action<string> Segundo)[]
        {
            (
                "partida.json",
                path => SaveGameService.Save(InOrbit(TestVessels.SingleStage(), earth, 100_000), path),
                path => SaveGameService.Save(InOrbit(TestVessels.TwoStage(), earth, 220_000), path)
            ),
            (
                "flota.json",
                path => FleetSaveService.Save(FleetOf(InOrbit(TestVessels.SingleStage(), earth, 100_000)), path),
                path =>
                {
                    FlightSimulator first = InOrbit(TestVessels.SingleStage(), earth, 100_000);
                    FlightSimulator second = InOrbit(TestVessels.TwoStage(), earth, 200_000);
                    FleetSaveService.Save(FleetOf(first, second), path);
                }
            ),
            (
                "disenio.json",
                path => VesselDesignStore.Save(TestVessels.SingleStage(), path),
                path => VesselDesignStore.Save(TestVessels.TwoStage(), path)
            ),
            (
                "sistema.json",
                path => SolarSystemLoader.Save(DefaultSolarSystem.Create(), path),
                path => SolarSystemLoader.Save(
                    DefaultSolarSystem.Create(new WorldSettings { TerrainSeed = 24680 }), path)
            ),
            (
                "ajustes.json",
                path => GameSettingsStore.Save(
                    new GameSettings { MasterVolume = 0.25 }, path),
                path => GameSettingsStore.Save(
                    new GameSettings { MasterVolume = 0.75 }, path)
            ),
            (
                "teclas.json",
                path => KeyBindingsStore.Save(KeyBindings.Default, path),
                path =>
                {
                    KeyBindings rebind = KeyBindings.Default;
                    Assert.True(
                        rebind.TryBind(KeyAction.TimeWarpUp, "Z", out _, out _),
                        "la prueba necesita una tecla distinta de la de fabrica");
                    KeyBindingsStore.Save(rebind, path);
                }
            ),
            (
                "piezas.json",
                path => PartLibraryLoader.Save(PartCatalog.Default, path),
                path => PartLibraryLoader.Save(
                    new PartLibrary(PartCatalog.All.Skip(1)), path)
            ),
        };

        foreach ((string name, Action<string> primero, Action<string> segundo) in writers)
        {
            string path = scratch.File(name);

            primero(path);
            byte[] previous = System.IO.File.ReadAllBytes(path);

            segundo(path);

            Assert.True(
                System.IO.File.Exists(path + PlayerFile.BackupSuffix),
                $"{name}: el segundo guardado no dejo respaldo del primero");
            Assert.Equal(previous, System.IO.File.ReadAllBytes(path + PlayerFile.BackupSuffix));
        }
    }

    /// <summary>
    /// Reproduccion del borrado de carrera (hallazgo B1): el archivo que esta
    /// compilacion no entiende se reescribe con una carrera nueva y, sin
    /// respaldo, los fondos y los desbloqueos del jugador se pierden.
    /// </summary>
    [Fact]
    public void Carrera_QueLaCompilacionNoEntiende_DejaRecuperableElArchivoAnterior()
    {
        using var scratch = new Scratch();
        string path = scratch.File("carrera.json");

        // Lo que subir CareerState.CurrentVersion a 2 escribe en disco: el mismo
        // formato con otro numero, que este lector rechaza por igualdad.
        string versionQueNadieEntiende = """
            {
              "Version": 2,
              "Funds": 4321.0,
              "UnlockedParts": [ "capsule_small" ],
              "CompletedMissions": 3
            }
            """;

        PlayerFile.Write(path, versionQueNadieEntiende);
        byte[] previous = System.IO.File.ReadAllBytes(path);

        Assert.Throws<CareerException>(
            () => CareerState.FromJson(System.IO.File.ReadAllText(path)));

        // El arranque cae a una carrera nueva y el primer aterrizaje la escribe
        // encima, que es lo que hace el juego cuando no puede leer el archivo.
        PlayerFile.Write(path, CareerRules.NewCareer().ToJson());

        Assert.Equal(
            CareerRules.StartingFunds,
            CareerState.FromJson(System.IO.File.ReadAllText(path)).Funds,
            6);

        // El archivo anterior no se destruyo: esta entero en el respaldo. No se
        // relee con CareerState.FromJson porque es, justamente, el archivo que
        // esta compilacion no sabe leer; lo abre la version nueva del formato o
        // una migracion, y para eso tiene que estar completo.
        string backup = path + PlayerFile.BackupSuffix;
        Assert.True(
            System.IO.File.Exists(backup),
            "el saldo y los desbloqueos de la carrera anterior se perdieron sin respaldo");
        Assert.Equal(previous, System.IO.File.ReadAllBytes(backup));
        Assert.Contains("\"Funds\": 4321.0", System.IO.File.ReadAllText(backup));
        Assert.Contains("capsule_small", System.IO.File.ReadAllText(backup));
    }

    [Fact]
    public void Carrera_ConEscrituraFallida_ConservaElArchivoAnterior()
    {
        using var scratch = new Scratch();
        string path = scratch.File("carrera.json");

        PlayerFile.Write(path, CareerRules.NewCareer().ToJson());
        byte[] previous = System.IO.File.ReadAllBytes(path);
        System.IO.Directory.CreateDirectory(path + PlayerFile.TempSuffix);

        Exception? error = Record.Exception(
            () => PlayerFile.Write(path, CareerRules.NewCareer().ToJson()));

        Assert.NotNull(error);
        Assert.Equal(previous, System.IO.File.ReadAllBytes(path));
    }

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

        foreach (FlightSimulator simulator in simulators)
        {
            fleet.Adopt(simulator);
        }

        return fleet;
    }
}
