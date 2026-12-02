using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el cuarto requisito del propietario que resuelve el item 710
/// (707-P3): <b>no informar exito cuando fallo</b>.
///
/// La puerta escribe el temporal, lo comprueba completo y lo publica. Hasta el
/// 710 nadie comprobaba que el archivo vivo quedara con esos bytes: un
/// intercambio que «sale bien» y no deja el contenido devolvia exito, y el
/// jugador veia «Partida guardada en ...» (<c>Main.ApplySaveKey</c>,
/// <c>game/Scripts/Main.cs:2340</c>) mientras el archivo no estaba. El rojo del
/// C21-B lo midio con dos instancias: en 6 de 20 rondas las dos reportaron
/// exito.
///
/// Los dos casos usan los puntos de inyeccion internos del item 646 porque un
/// sistema de archivos que acepta el movimiento y no publica los bytes no se
/// puede provocar desde afuera (ver el comentario de
/// <see cref="PlayerFile.TempMoveHook"/>). Todos los archivos viven en
/// <c>%TEMP%</c> y se borran en el <c>Dispose</c>: nunca se toca un archivo del
/// jugador.
/// </summary>
public class PlayerFileLostWriteTests
{
    /// <summary>Directorio temporal propio de cada prueba, borrado al terminar.</summary>
    private sealed class Scratch : IDisposable
    {
        public Scratch()
        {
            Root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"ors-escritura710-{Guid.NewGuid():N}");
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
    /// R4a. El movimiento del temporal termina sin error pero el archivo vivo no
    /// existe: la escritura no puede devolver exito. Hoy vuelve como si hubiera
    /// guardado, el temporal ya no esta y en la ruta no hay nada.
    /// </summary>
    [Fact]
    public void Escritura_QueNoQuedaEnElArchivoVivo_Lanza()
    {
        using var scratch = new Scratch();
        string path = scratch.File("carrera.json");
        const string nuevo = "{\"version\": 7}";

        // El movimiento «sale bien» y el contenido se pierde: nadie publico los
        // bytes en la ruta viva.
        PlayerFile.TempMoveHook = (temp, _) => System.IO.File.Delete(temp);

        try
        {
            IOException error = Assert.Throws<IOException>(() => PlayerFile.Write(path, nuevo));

            Assert.Contains("no quedo escrito", error.Message, StringComparison.Ordinal);
            Assert.Contains("carrera.json", error.Message, StringComparison.Ordinal);
        }
        finally
        {
            PlayerFile.TempMoveHook = null;
        }

        // Nada quedo publicado: ni el vivo, ni el temporal del intento.
        Assert.False(System.IO.File.Exists(path), "la ruta viva tiene un archivo que nadie escribio");
        Assert.False(
            System.IO.File.Exists(path + PlayerFile.TempSuffix),
            "el temporal de un intento fallido quedo en disco");
    }

    /// <summary>
    /// R4b. Lo mismo por la puerta que usan las teclas <c>F5</c> y el menu de
    /// pausa (<see cref="SaveSlotService.Save"/>, que delega en
    /// <see cref="SaveGameService"/> y <see cref="FleetSaveService"/>): los dos
    /// formatos propagan el fallo en vez de devolver exito, y la version anterior
    /// sigue en el respaldo.
    /// </summary>
    [Fact]
    public void Guardado_QueNoQuedaEnElArchivoVivo_LanzaEnPartidaYFlota()
    {
        using var scratch = new Scratch();
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");

        string individual = scratch.File("partida.json");
        string flota = scratch.File("flota.json");

        // Dos versiones previas, escritas por la puerta con el sistema sano.
        PlayerFile.Write(individual, "{\"marca\": \"individual-anterior\"}");
        PlayerFile.Write(flota, "{\"marca\": \"flota-anterior\"}");

        // Reemplazo que «sale bien»: la version anterior va al respaldo y el
        // contenido nuevo se pierde con el temporal. Es la perdida medida en el
        // C21-B, sin depender de un antivirus ni de un disco lleno.
        PlayerFile.AtomicReplaceHook = (temp, target, backup) =>
        {
            System.IO.File.Move(target, backup, overwrite: true);
            System.IO.File.Delete(temp);
        };

        try
        {
            IOException partida = Assert.Throws<IOException>(
                () => SaveSlotService.Save(InOrbit(system, earth, 100_000), null, individual));

            Assert.Contains("partida.json", partida.Message, StringComparison.Ordinal);

            VesselFleet fleet = FleetOf(
                InOrbit(system, earth, 120_000),
                InOrbit(system, earth, 260_000));

            IOException flotaError = Assert.Throws<IOException>(
                () => SaveSlotService.Save(fleet.Vessels[0], fleet, flota));

            Assert.Contains("flota.json", flotaError.Message, StringComparison.Ordinal);
        }
        finally
        {
            PlayerFile.AtomicReplaceHook = null;
        }

        // El fallo no perdio la version anterior: el respaldo la conserva y el
        // vivo no quedo con medio archivo.
        Assert.Equal(
            "{\"marca\": \"individual-anterior\"}",
            System.IO.File.ReadAllText(individual + PlayerFile.BackupSuffix));
        Assert.False(System.IO.File.Exists(individual), "la partida vive sin haberse escrito");

        Assert.Equal(
            "{\"marca\": \"flota-anterior\"}",
            System.IO.File.ReadAllText(flota + PlayerFile.BackupSuffix));
        Assert.False(System.IO.File.Exists(flota), "la flota vive sin haberse escrito");
    }

    private static FlightSimulator InOrbit(SolarSystem system, CelestialBody body, double altitude)
    {
        var state = new OrbitalState(0, new Vec2d(body.Radius + altitude, 0), Vec2d.Zero);
        return new FlightSimulator(system, TestVessels.TwoStage(), body, state);
    }

    private static VesselFleet FleetOf(params FlightSimulator[] simulators)
    {
        var fleet = new VesselFleet(simulators[0].World);

        foreach (FlightSimulator simulator in simulators)
        {
            fleet.Adopt(simulator);
        }

        return fleet;
    }
}
