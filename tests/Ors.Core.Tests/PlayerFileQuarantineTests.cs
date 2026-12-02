using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la cuarentena del archivo danado (item 629).
///
/// El lector del respaldo del item 626 recupera la partida cuando el archivo
/// vivo no valida, pero no impide el dano siguiente: el primer guardado empuja
/// el archivo roto al respaldo y la copia sana desaparece en el mismo
/// movimiento. La regla que se prueba aca vive en <see cref="PlayerFile"/>:
///
/// 1. Si una lectura entrego el respaldo porque el archivo vivo no valido, el
///    guardado siguiente de esa ruta aparta el archivo vivo como
///    <c>nombre.json.danado</c> en vez de empujarlo al respaldo.
/// 2. La copia sana sigue siendo el respaldo: el guardado no lo toca.
/// 3. El archivo danado nunca se borra: se conserva apartado, byte a byte.
/// 4. La marca es de esa ruta y de ese guardado: un archivo que no se recupero
///    guarda como siempre, con un solo respaldo y sin archivo apartado, y el
///    guardado siguiente a la cuarentena vuelve a rotar el respaldo normal.
/// 5. Una lectura posterior que acepte el mismo texto no la desarma: el mismo
///    archivo puede pasar el validador de los tutoriales y no el del vuelo.
/// 6. Si el temporal no llega a la ruta viva despues de apartar el danado, el
///    apartado vuelve a su lugar y el respaldo sano no se toca: un guardado
///    fallido no puede dejar la ruta viva vacia (item 646).
/// </summary>
public class PlayerFileQuarantineTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    /// <summary>Directorio temporal propio de cada prueba, borrado al terminar.</summary>
    private sealed class Scratch : IDisposable
    {
        public Scratch()
        {
            Root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"ors-danado629-{Guid.NewGuid():N}");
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
    /// El caso del informe: archivo vivo roto, respaldo sano, el jugador
    /// recupera y guarda. Antes de esta regla el guardado ponia el archivo roto
    /// en el respaldo y la copia sana desaparecia.
    /// </summary>
    [Fact]
    public void TrasRecuperarYGuardar_LaCopiaSanaSigueEnElRespaldoYElRotoQuedaApartado()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        CelestialBody earth = World.Require("Earth");

        SaveGameService.Save(InOrbit("Buena", earth, 100_000), path);
        SaveGameService.Save(InOrbit("Nueva", earth, 200_000), path);

        string backup = path + PlayerFile.BackupSuffix;
        string damaged = path + PlayerFile.DamagedSuffix;
        byte[] goodCopy = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{ esto no es una partida");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);

        FlightSimulator recovered = SaveGameService.LoadFile(path, World, out bool fromBackup);
        Assert.Equal("Buena", recovered.Vessel.Name);
        Assert.True(fromBackup, "la carga no informo que uso el respaldo");

        SaveGameService.Save(InOrbit("Despues", earth, 300_000), path);

        Assert.Equal(
            goodCopy,
            System.IO.File.ReadAllBytes(backup));
        Assert.Equal(corruptBytes, System.IO.File.ReadAllBytes(damaged));

        FlightSimulator saved = SaveGameService.LoadFile(path, World, out bool afterSave);
        Assert.Equal("Despues", saved.Vessel.Name);
        Assert.False(afterSave, "el archivo vivo guardado no valida y la carga volvio al respaldo");
    }

    /// <summary>
    /// Sin recuperacion no hay cuarentena: dos guardados dejan la version
    /// anterior en el respaldo y ningun archivo apartado.
    /// </summary>
    [Fact]
    public void GuardadoNormal_DejaUnSoloRespaldoYSinArchivoApartado()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        CelestialBody earth = World.Require("Earth");

        SaveGameService.Save(InOrbit("Primera", earth, 100_000), path);
        SaveGameService.Save(InOrbit("Segunda", earth, 200_000), path);
        byte[] secondVersion = System.IO.File.ReadAllBytes(path);

        SaveGameService.Save(InOrbit("Tercera", earth, 300_000), path);

        Assert.Equal(
            secondVersion,
            System.IO.File.ReadAllBytes(path + PlayerFile.BackupSuffix));
        Assert.False(
            System.IO.File.Exists(path + PlayerFile.DamagedSuffix),
            "un guardado normal no puede apartar un archivo danado");
    }

    /// <summary>
    /// La cuarentena se consume con el guardado que la usa: el siguiente vuelve
    /// a rotar el respaldo como cualquier otro, sin arrastrar el archivo
    /// apartado.
    /// </summary>
    [Fact]
    public void TrasLaCuarentena_ElSiguienteGuardadoVuelveARotarElRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        CelestialBody earth = World.Require("Earth");

        SaveGameService.Save(InOrbit("Buena", earth, 100_000), path);
        SaveGameService.Save(InOrbit("Nueva", earth, 200_000), path);
        System.IO.File.WriteAllText(path, "{ esto no es una partida");
        byte[] corruptBytes = System.IO.File.ReadAllBytes(path);
        string damaged = path + PlayerFile.DamagedSuffix;

        SaveGameService.LoadFile(path, World, out _);
        SaveGameService.Save(InOrbit("Despues", earth, 300_000), path);
        byte[] afterQuarantine = System.IO.File.ReadAllBytes(path);

        SaveGameService.Save(InOrbit("Tercera", earth, 400_000), path);

        Assert.Equal(
            afterQuarantine,
            System.IO.File.ReadAllBytes(path + PlayerFile.BackupSuffix));
        Assert.Equal(corruptBytes, System.IO.File.ReadAllBytes(damaged));
    }

    /// <summary>
    /// La marca es de la ruta recuperada y no de la puerta entera: recuperar
    /// una partida no puede cambiar como se guarda otro archivo del jugador.
    /// </summary>
    [Fact]
    public void RecuperarUnArchivo_NoApartaElGuardadoDeOtroArchivo()
    {
        using var scratch = new Scratch();
        string partida = scratch.File("partida.json");
        string carrera = scratch.File("carrera.json");
        CelestialBody earth = World.Require("Earth");

        PlayerFile.Write(carrera, "primera carrera");

        SaveGameService.Save(InOrbit("Buena", earth, 100_000), partida);
        SaveGameService.Save(InOrbit("Nueva", earth, 200_000), partida);
        System.IO.File.WriteAllText(partida, "{ esto no es una partida");
        SaveGameService.LoadFile(partida, World, out bool fromBackup);
        Assert.True(fromBackup, "la carga no informo que uso el respaldo");

        PlayerFile.Write(carrera, "segunda carrera");

        Assert.Equal(
            "primera carrera",
            System.IO.File.ReadAllText(carrera + PlayerFile.BackupSuffix));
        Assert.Equal("segunda carrera", System.IO.File.ReadAllText(carrera));
        Assert.False(
            System.IO.File.Exists(carrera + PlayerFile.DamagedSuffix),
            "recuperar la partida aparto un archivo que no estaba danado");
    }

    /// <summary>
    /// El mismo texto puede pasar un validador y no otro: los tutoriales abren
    /// un archivo que el vuelo rechaza. Esa lectura posterior no desarma la
    /// cuarentena, porque el respaldo sano seguiria a un guardado de distancia.
    /// </summary>
    [Fact]
    public void OtraLecturaQueAceptaElMismoTexto_NoDesarmaLaCuarentena()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");

        System.IO.File.WriteAllText(path, "partida v6 que el vuelo no entiende");
        System.IO.File.WriteAllText(path + PlayerFile.BackupSuffix, "partida v5 que el vuelo entiende");

        Assert.Equal(
            "partida v5 que el vuelo entiende",
            PlayerFile.Read(path, SoloVersion5, out bool fromBackup));
        Assert.True(fromBackup, "la carga no informo que uso el respaldo");

        Assert.Equal(
            "partida v6 que el vuelo no entiende",
            PlayerFile.Read(path, AceptaCualquiera, out bool secondFromBackup));
        Assert.False(secondFromBackup, "el segundo lector acepto el archivo vivo y el respaldo no se uso");

        PlayerFile.Write(path, "guardado nuevo");

        Assert.Equal(
            "partida v5 que el vuelo entiende",
            System.IO.File.ReadAllText(path + PlayerFile.BackupSuffix));
        Assert.Equal(
            "partida v6 que el vuelo no entiende",
            System.IO.File.ReadAllText(path + PlayerFile.DamagedSuffix));
    }

    /// <summary>
    /// La vuelta atras de la cuarentena (item 646). Si el temporal no llega a la
    /// ruta viva despues de apartar el danado, la ruta vuelve a tener el archivo
    /// que tenia antes del intento y el respaldo sano sigue donde estaba. Sin la
    /// restitucion el jugador queda sin archivo vivo y con el roto en
    /// <c>.danado</c>, que es el estado que la cuarentena evita.
    /// </summary>
    [Fact]
    public void SiElTemporalNoLlegaALaRutaViva_ElArchivoApartadoVuelveASuLugar()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");

        System.IO.File.WriteAllText(path, "partida v6 que el vuelo no entiende");
        System.IO.File.WriteAllText(
            path + PlayerFile.BackupSuffix, "partida v5 que el vuelo entiende");

        Assert.Equal(
            "partida v5 que el vuelo entiende",
            PlayerFile.Read(path, SoloVersion5, out bool fromBackup));
        Assert.True(fromBackup, "la carga no informo que uso el respaldo");

        byte[] before = System.IO.File.ReadAllBytes(path);

        Exception? error;
        PlayerFile.TempMoveHook = (_, _) =>
            throw new IOException("el temporal no llega a la ruta viva");
        try
        {
            error = Record.Exception(() => PlayerFile.Write(path, "guardado nuevo"));
        }
        finally
        {
            PlayerFile.TempMoveHook = null;
        }

        Assert.NotNull(error);
        Assert.Equal(before, System.IO.File.ReadAllBytes(path));
        Assert.False(
            System.IO.File.Exists(path + PlayerFile.DamagedSuffix),
            "el archivo apartado no volvio a la ruta viva");
        Assert.Equal(
            "partida v5 que el vuelo entiende",
            System.IO.File.ReadAllText(path + PlayerFile.BackupSuffix));
        Assert.False(
            System.IO.File.Exists(path + PlayerFile.TempSuffix),
            "un intento fallido dejo el temporal en el directorio");
    }

    private static string SoloVersion5(string text)
        => text.Contains("v6", StringComparison.Ordinal)
            ? throw new FormatException("el vuelo no entiende este archivo")
            : text;

    private static string AceptaCualquiera(string text) => text;

    private static FlightSimulator InOrbit(string name, CelestialBody body, double altitude)
    {
        Vessel vessel = TestVessels.SingleStage();
        vessel.Name = name;

        var state = new OrbitalState(0, new Vec2d(body.Radius + altitude, 0), Vec2d.Zero);
        var simulator = new FlightSimulator(World, vessel, body, state);
        simulator.SetOrbit(altitude);
        return simulator;
    }
}
