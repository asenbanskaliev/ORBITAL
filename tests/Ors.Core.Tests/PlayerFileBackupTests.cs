using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el lector del respaldo <c>.bak</c> (item 626).
///
/// La puerta del 589 deja la version anterior en <c>nombre.json.bak</c> en cada
/// guardado, pero hasta este item ningun lector abria ese archivo: «recuperable»
/// significaba renombrar a mano. La regla que se prueba aca es una sola y vive
/// en <see cref="PlayerFile"/>:
///
/// 1. Si el archivo vivo existe y no pasa la validacion del lector, se intenta
///    el respaldo con el mismo validador.
/// 2. Si el archivo vivo pasa, el respaldo no se abre ni se toca.
/// 3. El archivo vivo que falla se conserva entero: la recuperacion solo lee.
///    Apartarlo es del guardado siguiente, y lo mide <see cref="PlayerFileQuarantineTests"/>.
/// 4. Si el respaldo tampoco pasa -o no existe, o no se puede leer- sale el
///    error del archivo vivo, sin enmascararlo.
/// 5. La ausencia del archivo vivo no es corrupcion: sin archivo no hay
///    recuperacion, para que borrar la partida no resucite la anterior.
/// </summary>
public class PlayerFileBackupTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    /// <summary>Directorio temporal propio de cada prueba, borrado al terminar.</summary>
    private sealed class Scratch : IDisposable
    {
        public Scratch()
        {
            Root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"ors-bak626-{Guid.NewGuid():N}");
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

    /// <summary>
    /// El caso del informe: el archivo vivo se corrompe y el respaldo tiene la
    /// version anterior buena. Hasta el item 626 la carga fallaba y el jugador
    /// tenia que renombrar el <c>.bak</c> a mano.
    /// </summary>
    [Fact]
    public void PartidaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        CelestialBody earth = World.Require("Earth");

        SaveGameService.Save(InOrbit("Buena", earth, 100_000), path);
        SaveGameService.Save(InOrbit("Nueva", earth, 200_000), path);
        string backup = path + PlayerFile.BackupSuffix;
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{ esto no es una partida");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);

        FlightSimulator loaded = SaveGameService.LoadFile(path, World, out bool fromBackup);

        Assert.Equal("Buena", loaded.Vessel.Name);
        Assert.True(fromBackup, "la carga no informo que uso el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.Equal(
            corruptBytes,
            System.IO.File.ReadAllBytes(path));
        Assert.Equal("{ esto no es una partida", System.IO.File.ReadAllText(path));
    }

    /// <summary>
    /// La misma regla para el sobre de flota: es el lector del arranque al
    /// continuar, y acepta las dos formas del archivo.
    /// </summary>
    [Fact]
    public void FlotaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        CelestialBody earth = World.Require("Earth");

        FlightSimulator first = InOrbit("Buena", earth, 100_000);
        FleetSaveService.Save(FleetOf(first), path);
        FleetSaveService.Save(
            FleetOf(
                InOrbit("Nueva uno", earth, 200_000),
                InOrbit("Nueva dos", earth, 260_000)),
            path);

        string backup = path + PlayerFile.BackupSuffix;
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{\"Vessels\": [");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);

        List<FlightSimulator> loaded = FleetSaveService.LoadFile(path, World, out bool fromBackup);

        Assert.Single(loaded);
        Assert.Equal("Buena", loaded[0].Vessel.Name);
        Assert.True(fromBackup, "la carga de flota no informo que uso el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.Equal(corruptBytes, System.IO.File.ReadAllBytes(path));
    }

    /// <summary>
    /// Nunca al reves: si el archivo vivo valida, el respaldo no se abre ni se
    /// toca. Una version vieja y sana al lado no puede ganarle al archivo bueno
    /// por ser vieja.
    /// </summary>
    [Fact]
    public void PartidaConArchivoVivoSano_NoLeeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        CelestialBody earth = World.Require("Earth");

        SaveGameService.Save(InOrbit("Vieja", earth, 100_000), path);
        SaveGameService.Save(InOrbit("Vigente", earth, 200_000), path);

        string backup = path + PlayerFile.BackupSuffix;
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        FlightSimulator loaded = SaveGameService.LoadFile(path, World, out bool fromBackup);

        Assert.Equal("Vigente", loaded.Vessel.Name);
        Assert.False(fromBackup, "el archivo vivo valido y la carga miro el respaldo");
        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
    }

    /// <summary>
    /// El aviso que ve el jugador cuando la carga uso el respaldo: nombra el
    /// archivo que fallo, el respaldo que se cargo y donde queda el danado
    /// (item 629: se aparta al guardar, no se borra).
    /// </summary>
    [Fact]
    public void AvisoDelRespaldo_NombraElArchivoYElRespaldoCargado()
    {
        Assert.Equal(
            "Se cargo partida.json.bak porque partida.json no se pudo leer; "
            + "el archivo danado se aparta como partida.json.danado al guardar.",
            PlayerFile.BackupNotice(@"C:\juego\partida.json"));
    }

    /// <summary>
    /// Con los dos archivos rotos no se inventa nada: sale el error del archivo
    /// vivo. El respaldo se lee con el mismo validador que el vivo, asi que un
    /// <c>.bak</c> que no pasa esa validacion tampoco se acepta.
    /// </summary>
    [Fact]
    public void VivoCorruptoYRespaldoConVersionNoSoportada_DaElErrorDelArchivoVivo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        string backup = path + PlayerFile.BackupSuffix;
        CelestialBody earth = World.Require("Earth");

        SaveGameService.Save(InOrbit("Buena", earth, 100_000), path);
        SaveGameService.Save(InOrbit("Nueva", earth, 200_000), path);
        System.IO.File.WriteAllText(backup, WithVersion(System.IO.File.ReadAllText(backup), 99));
        System.IO.File.WriteAllText(path, "{ esto no es una partida");

        SaveGameException error = Assert.Throws<SaveGameException>(
            () => SaveGameService.LoadFile(path, World));

        Assert.Equal("La partida guardada no es JSON valido.", error.Message);
        Assert.Equal("{ esto no es una partida", System.IO.File.ReadAllText(path));
    }

    /// <summary>
    /// El otro lado de la misma regla: el vivo falla por version y el respaldo
    /// por formato. El jugador tiene que ver la causa del archivo vivo.
    /// </summary>
    [Fact]
    public void VivoConVersionNoSoportadaYRespaldoCorrupto_DaElErrorDelArchivoVivo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        string backup = path + PlayerFile.BackupSuffix;
        CelestialBody earth = World.Require("Earth");

        SaveGameService.Save(InOrbit("Buena", earth, 100_000), path);
        SaveGameService.Save(InOrbit("Nueva", earth, 200_000), path);
        System.IO.File.WriteAllText(backup, "{ esto no es una partida");
        System.IO.File.WriteAllText(path, WithVersion(System.IO.File.ReadAllText(path), 99));

        SaveGameException error = Assert.Throws<SaveGameException>(
            () => SaveGameService.LoadFile(path, World));

        Assert.Contains("Version de partida 99", error.Message);
    }

    /// <summary>
    /// Sin respaldo, el comportamiento es el de hoy: el lector rechaza el
    /// archivo y no lo toca.
    /// </summary>
    [Fact]
    public void VivoCorruptoSinRespaldo_DaElErrorDeHoyYConservaElArchivo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        CelestialBody earth = World.Require("Earth");

        SaveGameService.Save(InOrbit("Buena", earth, 100_000), path);
        System.IO.File.WriteAllText(path, "{ esto no es una partida");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);

        Assert.Throws<SaveGameException>(() => SaveGameService.LoadFile(path, World));

        Assert.Equal(corruptBytes, System.IO.File.ReadAllBytes(path));
        Assert.False(System.IO.File.Exists(path + PlayerFile.BackupSuffix));
    }

    /// <summary>
    /// La ausencia del archivo vivo no es corrupcion: borrar la partida no
    /// puede resucitar la version anterior desde el respaldo.
    /// </summary>
    [Fact]
    public void ArchivoVivoAusente_NoSeRecuperaDesdeElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        CelestialBody earth = World.Require("Earth");

        SaveGameService.Save(InOrbit("Buena", earth, 100_000), path);
        SaveGameService.Save(InOrbit("Nueva", earth, 200_000), path);
        string backup = path + PlayerFile.BackupSuffix;
        byte[] backupBytes = System.IO.File.ReadAllBytes(backup);

        System.IO.File.Delete(path);

        Assert.Throws<System.IO.FileNotFoundException>(
            () => SaveGameService.LoadFile(path, World));

        Assert.Equal(backupBytes, System.IO.File.ReadAllBytes(backup));
        Assert.False(System.IO.File.Exists(path));
    }

    private static FlightSimulator InOrbit(string name, CelestialBody body, double altitude)
    {
        Vessel vessel = TestVessels.SingleStage();
        vessel.Name = name;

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

    /// <summary>Reescribe el numero de formato que declara la nave.</summary>
    private static string WithVersion(string json, int version)
        => System.Text.RegularExpressions.Regex.Replace(
            json,
            "\"Version\": \\d+",
            $"\"Version\": {version}");
}
