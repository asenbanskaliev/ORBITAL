using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el limite de tamano de un archivo del jugador (item 713), fijado por
/// la medicion D6 en 1 MiB (1 048 576 B): 48x el <c>sistema.json</c> real y 181x
/// el <c>partida.json</c> real de 5 794 B, 3,59x el peor caso de estres de 25
/// naves completas (292 111 B) y 32x por debajo de los 32 MiB que ya cuestan
/// 299-437 ms de lectura (analisis/c21/D6-LIMITE.md, secciones 3 y 4).
///
/// La regla es una sola: un archivo por encima del limite **no se carga en
/// silencio**, se rechaza con un error que nombra el limite y el tamano. Se
/// aplica en la puerta (<see cref="PlayerFile.Read"/>) y vale para el archivo
/// vivo y para su respaldo <c>.bak</c>, que son las dos unicas lecturas que la
/// puerta hace. El archivo rechazado no se toca ni se aparta.
/// </summary>
public class PlayerFileSizeLimitTests
{
    /// <summary>
    /// El limite medido, escrito como literal a proposito: la prueba fija el
    /// numero que la medicion fijo, no el que hoy tenga la constante. Si alguien
    /// mueve <see cref="PlayerFile.MaxFileBytes"/>, el rechazo de la primera
    /// prueba deja de ocurrir y esta prueba lo delata.
    /// </summary>
    private const int MeasuredLimit = 1_048_576;

    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    /// <summary>Directorio temporal propio de cada prueba, borrado al terminar.</summary>
    private sealed class Scratch : IDisposable
    {
        public Scratch()
        {
            Root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"ors-d6-limite-{Guid.NewGuid():N}");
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
    /// El caso que la regla nombra: un byte de mas sobre el limite se rechaza.
    /// El error dice el tamano real y el limite, el archivo no se toca y no se
    /// aparta ni se rota: rechazar no es recuperar.
    /// </summary>
    [Fact]
    public void ArchivoDeUnMiBConUnByteDeMas_SeRechazaConUnMensajeQueNombraElLimiteYElTamano()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        string content = new string('a', MeasuredLimit + 1);
        System.IO.File.WriteAllText(path, content);
        byte[] before = System.IO.File.ReadAllBytes(path);

        PlayerFileTooLargeException error = Assert.Throws<PlayerFileTooLargeException>(() =>
        {
            PlayerFile.Read(path, text => text.Length, out _);
        });

        Assert.Equal(
            "partida.json ocupa 1048577 bytes y el limite por archivo del jugador es 1048576 bytes (1 MiB); no se carga.",
            error.Message);
        Assert.Equal(1_048_577L, error.ActualBytes);
        Assert.Equal(MeasuredLimit, error.LimitBytes);
        Assert.Equal(before, System.IO.File.ReadAllBytes(path));
        Assert.False(
            System.IO.File.Exists(path + PlayerFile.BackupSuffix),
            "un archivo rechazado por tamano no puede dejar respaldo");
        Assert.False(
            System.IO.File.Exists(path + PlayerFile.DamagedSuffix),
            "rechazar por tamano no aparta el archivo vivo como danado");
    }

    /// <summary>
    /// El borde exacto: 1 MiB se acepta. La comparacion es por bytes del archivo,
    /// no por caracteres del texto, y por eso la prueba fija las dos cosas.
    /// </summary>
    [Fact]
    public void ArchivoDeUnMiBExacto_SeCarga()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        string content = new string('a', MeasuredLimit);
        System.IO.File.WriteAllText(path, content);

        Assert.Equal(MeasuredLimit, new System.IO.FileInfo(path).Length);

        int length = PlayerFile.Read(path, text => text.Length, out bool fromBackup);

        Assert.Equal(MeasuredLimit, length);
        Assert.False(fromBackup, "el archivo vivo valido y la lectura miro el respaldo");
    }

    /// <summary>
    /// El tamano del archivo real medido en D6 (5 794 B) carga por el lector de
    /// produccion. Es el archivo que hoy tiene el jugador: el limite no puede
    /// rechazar el caso corriente para el que se fijo.
    /// </summary>
    [Fact]
    public void PartidaRealDe5794Bytes_SeCarga()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        CelestialBody earth = World.Require("Earth");

        SaveGameService.Save(InOrbit("Real", earth, 100_000), path);

        // El guardado de una nave pesa menos que el archivo real de 3 naves; se
        // completa con espacios de cola hasta el tamano medido. JSON ignora el
        // espacio en blanco final, asi que el documento sigue siendo el mismo.
        string json = System.IO.File.ReadAllText(path);
        Assert.True(
            json.Length < 5794,
            $"la partida de una nave pesa {json.Length} B y ya no cabe en el archivo real medido");
        System.IO.File.WriteAllText(path, json.PadRight(5794, ' '));
        Assert.Equal(5794, new System.IO.FileInfo(path).Length);

        FlightSimulator loaded = SaveGameService.LoadFile(path, World, out bool fromBackup);

        Assert.Equal("Real", loaded.Vessel.Name);
        Assert.False(fromBackup, "el archivo vivo valido y la lectura miro el respaldo");
    }

    /// <summary>
    /// La otra lectura de la puerta: el respaldo. Un <c>.bak</c> por encima del
    /// limite tampoco se carga, y no tapa el error del archivo vivo. Sin esta
    /// guarda el limite del vivo se saltaria por la puerta de atras: un vivo
    /// roto haria leer el respaldo gigante como si nada.
    /// </summary>
    [Fact]
    public void RespaldoPorEncimaDelLimite_NoSeCargaNiTapaElErrorDelArchivoVivo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        string backup = path + PlayerFile.BackupSuffix;

        System.IO.File.WriteAllText(path, "{ esto no es una partida");
        byte[] liveBefore = System.IO.File.ReadAllBytes(path);

        string acceptedPrefix = "BUENO:";
        string huge = acceptedPrefix + new string(
            'a', MeasuredLimit + 1 - acceptedPrefix.Length);
        System.IO.File.WriteAllText(backup, huge);
        byte[] backupBefore = System.IO.File.ReadAllBytes(backup);

        Func<string, int> parse = text => text.StartsWith(acceptedPrefix, StringComparison.Ordinal)
            ? text.Length
            : throw new InvalidDataException("el vivo no vale");

        InvalidDataException error = Assert.Throws<InvalidDataException>(() =>
        {
            PlayerFile.Read(path, parse, out _);
        });

        Assert.Equal("el vivo no vale", error.Message);
        Assert.Equal(liveBefore, System.IO.File.ReadAllBytes(path));
        Assert.Equal(backupBefore, System.IO.File.ReadAllBytes(backup));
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
}
