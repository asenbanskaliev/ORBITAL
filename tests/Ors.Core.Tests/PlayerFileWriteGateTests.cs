using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la puerta de escritura frente a los cuatro requisitos del propietario
/// que el item 708 resuelve en <see cref="PlayerFile"/> (707-P1):
///
/// 1. <b>Nunca sobrescribir una copia valida con datos corruptos</b>: antes de
///    mover el archivo vivo al respaldo se comprueba que siga siendo el que la
///    puerta entrego. Si cambio por fuera, se aparta como
///    <c>nombre.json.danado</c> y no llega al respaldo.
/// 2. <b>Conservar el ultimo respaldo valido</b>: un respaldo que valida no se
///    pisa con el contenido corrupto, ni en el primer guardado ni en el
///    siguiente.
/// 3. <b>Integridad ante interrupciones</b>: el temporal esta completo y
///    forzado a disco antes de cualquier paso destructivo, y el archivo vivo
///    sigue intacto en ese instante.
/// 4. <b>Escrituras simultaneas</b>: dos instancias no escriben la misma ruta a
///    la vez; el segundo espera el cerrojo en vez de competir por el temporal.
///
/// Todos los archivos viven en <c>%TEMP%</c> y se borran en el <c>Dispose</c>.
/// Nunca se toca un archivo real del jugador.
/// </summary>
public class PlayerFileWriteGateTests
{
    /// <summary>Directorio temporal propio de cada prueba, borrado al terminar.</summary>
    private sealed class Scratch : IDisposable
    {
        public Scratch()
        {
            Root = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"ors-puerta708-{Guid.NewGuid():N}");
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
    /// R1. El archivo vivo valido y despues corrupto por fuera de la puerta: el
    /// guardado siguiente no puede empujar ese contenido al respaldo. Se aparta
    /// como danado y el respaldo sano queda donde estaba.
    /// </summary>
    [Fact]
    public void R1_VivoQueCambioFueraDeLaPuerta_NoLlegaAlRespaldo()
    {
        using var scratch = new Scratch();
        string path = scratch.File("carrera.json");
        string backup = path + PlayerFile.BackupSuffix;
        string damaged = path + PlayerFile.DamagedSuffix;

        PlayerFile.Write(path, "{\"version\": 1}");
        PlayerFile.Write(path, "{\"version\": 2}");
        Assert.Equal("{\"version\": 1}", System.IO.File.ReadAllText(backup));

        // La puerta valida el archivo vivo: desde aca sabe que su contenido es
        // "{\"version\": 2}".
        string leido = PlayerFile.Read(path, AceptaCualquiera, out bool fromBackup);
        Assert.Equal("{\"version\": 2}", leido);
        Assert.False(fromBackup, "el archivo vivo valido y la lectura miro el respaldo");

        // Alguien lo corrompe por fuera de la puerta, como el corte del C21-B.
        System.IO.File.WriteAllText(path, "{ roto");

        PlayerFile.Write(path, "{\"version\": 3}");

        Assert.Equal("{\"version\": 3}", System.IO.File.ReadAllText(path));
        Assert.Equal(
            "{\"version\": 1}",
            System.IO.File.ReadAllText(backup));
        Assert.Equal("{ roto", System.IO.File.ReadAllText(damaged));
    }

    /// <summary>
    /// R5. El respaldo valido sobrevive al guardado que sigue a la corrupcion y
    /// tampoco lo pisa el guardado posterior: ningun artefacto de respaldo
    /// contiene nunca los bytes rotos.
    /// </summary>
    [Fact]
    public void R5_RespaldoValido_NoSePisaConElVivoCorrupto()
    {
        using var scratch = new Scratch();
        string path = scratch.File("carrera.json");
        string backup = path + PlayerFile.BackupSuffix;

        PlayerFile.Write(path, "{\"version\": 1}");
        PlayerFile.Write(path, "{\"version\": 2}");
        PlayerFile.Read(path, AceptaCualquiera, out _);

        System.IO.File.WriteAllText(path, "{ roto");

        PlayerFile.Write(path, "{\"version\": 3}");
        Assert.Equal("{\"version\": 1}", System.IO.File.ReadAllText(backup));

        PlayerFile.Write(path, "{\"version\": 4}");
        Assert.Equal("{\"version\": 3}", System.IO.File.ReadAllText(backup));
        Assert.DoesNotContain("{ roto", System.IO.File.ReadAllText(backup));
        Assert.Equal("{\"version\": 4}", System.IO.File.ReadAllText(path));
    }

    /// <summary>
    /// R3. La carrera medida en el C21-B: veinte rondas de dos escritores sobre
    /// la misma ruta. Con el cerrojo los dos guardados se publican y el vivo y
    /// el respaldo son, entre los dos, los dos contenidos. Sin cerrojo, uno
    /// pierde con <c>IOException</c> sobre el temporal compartido o el par de
    /// archivos deja de contener los dos guardados.
    /// </summary>
    [Fact]
    public async Task R3_VeinteRondasDeDosEscritoresEnLaMismaRuta_ConservanLosDosGuardados()
    {
        using var scratch = new Scratch();
        string path = scratch.File("partida.json");
        string backup = path + PlayerFile.BackupSuffix;
        PlayerFile.Write(path, Relleno("inicial"));

        const int rondas = 20;
        var fallos = new List<string>();
        var report = Environment.GetEnvironmentVariable("ORS_R3_DIAGNOSTIC_CSV");
        bool dedicated = Environment.GetEnvironmentVariable("ORS_R3_DIAGNOSTIC_WORKERS") == "dedicated";
        var timings = new List<string>();

        for (int ronda = 1; ronda <= rondas; ronda++)
        {
            string primero = Relleno($"A{ronda}");
            string segundo = Relleno($"B{ronda}");
            var measurement = new WriterMeasurement[2];

            using (var barrera = new Barrier(2))
            {
                Task StartWriter(int index, string contents)
                {
                    long queued = System.Diagnostics.Stopwatch.GetTimestamp();
                    void Write()
                    {
                        long started = System.Diagnostics.Stopwatch.GetTimestamp();
                        barrera.SignalAndWait();
                        long writing = System.Diagnostics.Stopwatch.GetTimestamp();
                        Exception? failure = null;
                        try
                        {
                            PlayerFile.Write(path, contents);
                        }
                        catch (Exception error)
                        {
                            failure = error;
                        }
                        measurement[index] = new(queued, started, writing,
                            System.Diagnostics.Stopwatch.GetTimestamp(), failure);
                    }

                    return dedicated
                        ? Task.Factory.StartNew(Write, CancellationToken.None,
                            TaskCreationOptions.LongRunning, TaskScheduler.Default)
                        : Task.Run(Write);
                }

                Task uno = StartWriter(0, primero);
                Task dos = StartWriter(1, segundo);
                await Task.WhenAll(uno, dos);
            }

            Exception? errorPrimero = measurement[0].Error;
            Exception? errorSegundo = measurement[1].Error;
            for (int writer = 0; writer < measurement.Length; writer++)
            {
                var m = measurement[writer];
                // Write incluye la espera del cerrojo, no atribuye toda la duración al disco.
                timings.Add(FormattableString.Invariant(
                    $"{ronda},{writer},{Milliseconds(m.Queued, m.Started):F3},{Milliseconds(m.Started, m.Writing):F3},{Milliseconds(m.Writing, m.Completed):F3}"));
            }

            if (errorPrimero is not null)
            {
                fallos.Add($"ronda {ronda}: el primer escritor fallo con {errorPrimero.GetType().Name}");
            }

            if (errorSegundo is not null)
            {
                fallos.Add($"ronda {ronda}: el segundo escritor fallo con {errorSegundo.GetType().Name}");
            }

            string vivo = System.IO.File.ReadAllText(path);
            string respaldo = System.IO.File.ReadAllText(backup);
            if (!(vivo == primero && respaldo == segundo)
                && !(vivo == segundo && respaldo == primero))
            {
                fallos.Add($"ronda {ronda}: el vivo y el respaldo no son los dos guardados");
            }
        }

        if (report is not null)
        {
            timings.Insert(0, "Round,Writer,QueueMs,BarrierMs,WriteAndGateMs");
            System.IO.File.WriteAllLines(report, timings);
        }
        Assert.True(fallos.Count == 0, string.Join(" | ", fallos));
    }

    private readonly record struct WriterMeasurement(
        long Queued, long Started, long Writing, long Completed, Exception? Error);

    private static double Milliseconds(long start, long end)
        => System.Diagnostics.Stopwatch.GetElapsedTime(start, end).TotalMilliseconds;

    /// <summary>
    /// R6. El temporal esta completo y forzado a disco antes de cualquier paso
    /// destructivo, y en ese instante el archivo vivo sigue siendo el anterior:
    /// un corte ahi deja el temporal entero y la version previa intacta, nunca
    /// medio archivo en la ruta viva.
    /// </summary>
    [Fact]
    public void R6_AntesDeMoverElTemporal_EstaCompletoYElVivoSigueIntacto()
    {
        using var scratch = new Scratch();
        string path = scratch.File("carrera.json");
        string anterior = "{\"version\": 1}";
        string nuevo = "{\"version\": 2}";

        PlayerFile.Write(path, anterior);
        byte[] anteriores = System.IO.File.ReadAllBytes(path);

        bool temporalCompleto = false;
        bool vivoIntacto = false;
        int avisos = 0;

        PlayerFile.FlushCompletedHook = temp =>
        {
            avisos++;
            temporalCompleto = System.IO.File.Exists(temp)
                               && System.IO.File.ReadAllText(temp) == nuevo;
            vivoIntacto = System.IO.File.ReadAllBytes(path).SequenceEqual(anteriores);
        };

        try
        {
            PlayerFile.Write(path, nuevo);
        }
        finally
        {
            PlayerFile.FlushCompletedHook = null;
        }

        Assert.Equal(1, avisos);
        Assert.True(
            temporalCompleto,
            "el temporal no estaba completo en disco cuando la puerta se dispuso a moverlo");
        Assert.True(
            vivoIntacto,
            "el archivo vivo ya habia cambiado antes de mover el temporal");
        Assert.Equal(nuevo, System.IO.File.ReadAllText(path));
        Assert.Equal(
            anterior,
            System.IO.File.ReadAllText(path + PlayerFile.BackupSuffix));
    }

    private static string AceptaCualquiera(string text) => text;

    /// <summary>Contenido de un guardado real: un megabyte para abrir la ventana de la carrera.</summary>
    private static string Relleno(string marca)
        => $"{{\"marca\": \"{marca}\", \"datos\": \"{new string('x', 1_000_000)}\"}}";
}
