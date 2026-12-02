using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica las tres ventanas que la revision adversarial del C21-R midio en
/// <see cref="PlayerFile"/> (item 724): la que separa la comprobacion del
/// archivo vivo de su rotacion (R1), la que separa la lectura de vuelta del
/// retorno del guardado (R4) y la que deja sin artefacto a la copia que rescato
/// al jugador (R5).
///
/// Los tres casos comparten una sola causa: la puerta resolvia la ruta en vez de
/// sostener el archivo. Por eso el archivo vivo se abre una vez, se sostiene con
/// un permiso que niega la escritura ajena mientras dura la operacion, y el
/// respaldo se llena con lo que se valido, no con lo que haya en la ruta.
///
/// Todas las pruebas escriben en <c>%TEMP%</c> y borran su directorio en el
/// <c>Dispose</c>. Nunca se toca un archivo real del jugador.
/// </summary>
public class PlayerFileWindowTests
{
    /// <summary>Directorio temporal propio de cada prueba, borrado al terminar.</summary>
    private sealed class Scratch : IDisposable
    {
        public Scratch()
        {
            Root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"ors-ventanas724-{Guid.NewGuid():N}");
            System.IO.Directory.CreateDirectory(Root);
        }

        public string Root { get; }

        public string File(string name) => System.IO.Path.Combine(Root, name);

        public string Directory(string name)
        {
            string path = System.IO.Path.Combine(Root, name);
            System.IO.Directory.CreateDirectory(path);
            return path;
        }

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
    /// R1. La ventana del C21-R: entre la comprobacion del archivo vivo y la
    /// rotacion, un escritor ajeno podia reemplazar el contenido, y el respaldo
    /// terminaba con esos bytes (<c>bak_es_el_roto=True</c> en las cinco rondas
    /// del informe). El archivo vivo se abre una sola vez y se sostiene desde
    /// antes de la comprobacion hasta que la rotacion termina, asi que el
    /// escritor ajeno no puede entrar: el respaldo recibe lo que se valido.
    /// </summary>
    [Fact]
    public void R1_ElVivoNoCambiaEntreLaValidacionYLaRotacion()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        string backup = path + PlayerFile.BackupSuffix;

        PlayerFile.Write(path, "version uno");
        PlayerFile.Write(path, "version dos");
        Assert.Equal("version uno", System.IO.File.ReadAllText(backup));

        // La puerta entrega el vivo y anota ese texto: es el que puede rotar.
        Assert.Equal("version dos", PlayerFile.Read(path, AceptaCualquiera, out bool fromBackup));
        Assert.False(fromBackup, "el vivo valido y la lectura miro el respaldo");

        // El temporal ya esta completo y el vivo todavia no se movio: es
        // exactamente la ventana que el informe abrio con un observador.
        bool ajenoEscrito = false;
        Exception? errorAjeno = null;
        PlayerFile.FlushCompletedHook = _ =>
        {
            try
            {
                System.IO.File.WriteAllText(path, "{ roto");
                ajenoEscrito = true;
            }
            catch (Exception error)
            {
                errorAjeno = error;
            }
        };

        try
        {
            PlayerFile.Write(path, "version tres");
        }
        finally
        {
            PlayerFile.FlushCompletedHook = null;
        }

        Assert.Equal(
            "version dos",
            System.IO.File.ReadAllText(backup));
        Assert.DoesNotContain("{ roto", System.IO.File.ReadAllText(backup));
        Assert.False(
            ajenoEscrito,
            "un escritor ajeno cambio el archivo vivo entre la validacion y la rotacion");
        Assert.NotNull(errorAjeno);
        Assert.Equal("version tres", System.IO.File.ReadAllText(path));
    }

    /// <summary>
    /// R1. La otra mitad del requisito: la clave del cerrojo. El C21-R midio
    /// <c>mismo_cerrojo=False</c> para dos nombres del mismo archivo, porque el
    /// nombre salia del texto de la ruta y no de la identidad del archivo. Un
    /// junction es el caso medido: las dos rutas tienen que pedir el mismo
    /// cerrojo o las dos instancias compiten por el mismo temporal.
    /// </summary>
    [Fact]
    public void R1_ElCerrojoEsElMismoParaDosNombresDelMismoArchivo()
    {
        using var scratch = new Scratch();
        string real = scratch.Directory("real");
        string alias = scratch.File("atajo");
        CrearJunction(alias, real);

        Assert.Equal(
            PlayerFile.WriteLockName(System.IO.Path.Combine(real, "partida.json")),
            PlayerFile.WriteLockName(System.IO.Path.Combine(alias, "partida.json")));
    }

    /// <summary>
    /// R4. La ventana del C21-R: <c>exito_sin_los_bytes=3</c> de 4 guardados
    /// exitosos, porque el archivo podia cambiar despues de la lectura de vuelta
    /// y antes del retorno. El handle con el que se verifica niega la escritura
    /// ajena y se sostiene hasta que la puerta retorna: si el guardado informa
    /// exito, los bytes siguen ahi.
    /// </summary>
    [Fact]
    public void R4_ElGuardadoNoInformaExitoSiLosBytesYaNoEstan()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        const string nuevo = "version dos";

        PlayerFile.Write(path, "version uno");

        bool ajenoEscrito = false;
        PlayerFile.LiveVerifiedHook = target =>
        {
            try
            {
                System.IO.File.WriteAllText(target, "otro");
                ajenoEscrito = true;
            }
            catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException)
            {
                // La puerta sostiene el archivo: el escritor ajeno no entra.
            }
        };

        try
        {
            PlayerFile.Write(path, nuevo);
        }
        finally
        {
            PlayerFile.LiveVerifiedHook = null;
        }

        Assert.False(
            ajenoEscrito,
            "el archivo vivo cambio entre la lectura de vuelta y el retorno con exito");
        Assert.Equal(nuevo, System.IO.File.ReadAllText(path));
    }

    /// <summary>
    /// R5. La copia que rescato al jugador desaparecia en el segundo guardado:
    /// <c>C4_copia_sana_sostenida=NINGUN ARTEFACTO</c> en los doce archivos del
    /// informe. El respaldo rota con cada guardado y la copia recuperada no
    /// tiene por que rotar: se conserva una generacion aparte, que ningun
    /// guardado pisa, para que el jugador la pueda recuperar a mano.
    /// </summary>
    [Fact]
    public void R5_LaCopiaQueRescatoAlJugador_SobreviveAlSegundoGuardado()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        string backup = path + PlayerFile.BackupSuffix;
        string rescued = path + PlayerFile.RescuedSuffix;

        PlayerFile.Write(path, "buena");
        PlayerFile.Write(path, "nueva");
        byte[] copiaSana = System.IO.File.ReadAllBytes(backup);

        System.IO.File.WriteAllText(path, "{ roto");

        Assert.Equal("buena", PlayerFile.Read(path, SoloLaBuena, out bool fromBackup));
        Assert.True(fromBackup, "la carga no informo que uso el respaldo");

        Assert.True(
            System.IO.File.Exists(rescued),
            "la copia que rescato al jugador no quedo en ningun artefacto");
        Assert.Equal(copiaSana, System.IO.File.ReadAllBytes(rescued));

        // Primer guardado: aparta el vivo roto y no toca el respaldo.
        PlayerFile.Write(path, "tercera");
        Assert.Equal(copiaSana, System.IO.File.ReadAllBytes(backup));

        // Segundo guardado: el respaldo rota, la copia recuperada no.
        PlayerFile.Write(path, "cuarta");
        Assert.Equal("tercera", System.IO.File.ReadAllText(backup));
        Assert.Equal(copiaSana, System.IO.File.ReadAllBytes(rescued));
        Assert.Equal("cuarta", System.IO.File.ReadAllText(path));
    }

    private static string AceptaCualquiera(string text) => text;

    private static string SoloLaBuena(string text)
        => string.Equals(text, "{ roto", StringComparison.Ordinal)
            ? throw new FormatException("el archivo vivo no vale")
            : text;

    /// <summary>
    /// Crea un junction como el que midio el C21-R. Un junction no necesita
    /// privilegios en Windows; un enlace simbolico si, asi que la prueba usa
    /// <c>mklink /J</c>.
    /// </summary>
    private static void CrearJunction(string link, string target)
    {
        var start = new System.Diagnostics.ProcessStartInfo("cmd.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        start.ArgumentList.Add("/c");
        start.ArgumentList.Add("mklink");
        start.ArgumentList.Add("/J");
        start.ArgumentList.Add(link);
        start.ArgumentList.Add(target);

        using System.Diagnostics.Process process = System.Diagnostics.Process.Start(start)!;
        process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit(30_000);

        Assert.True(
            process.HasExited && process.ExitCode == 0 && System.IO.Directory.Exists(link),
            $"la prueba no pudo crear el junction {link} -> {target}");
    }
}
