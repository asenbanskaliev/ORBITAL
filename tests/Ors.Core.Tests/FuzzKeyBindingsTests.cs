using System.Diagnostics;
using Ors.Core.Settings;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Campaña de fuzzing del lector del mapa de teclas (ítem 583, riesgo R28/R43).
///
/// <see cref="KeyBindingsStore.FromJson"/> rechaza el archivo entero con
/// <see cref="KeyBindingsException"/> cuando el JSON no es válido, el documento
/// está vacío o la versión no es la que entiende, y repara las filas rotas. El
/// contrato que se ataca es que un mapa aceptado siempre tenga todas las
/// acciones, ninguna tecla repetida, ninguna tecla reservada y ninguna fila en
/// blanco: media tabla repartida deja una acción sin entrada.
/// </summary>
public class FuzzKeyBindingsTests : IDisposable
{
    /// <summary>Carpeta temporal propia de la prueba; se borra al terminar.</summary>
    private readonly string _temporary = Path.Combine(
        Path.GetTempPath(),
        "ors-c15-teclas-" + Guid.NewGuid().ToString("N"));

    private int _written;

    public void Dispose()
    {
        if (Directory.Exists(_temporary))
        {
            Directory.Delete(_temporary, recursive: true);
        }
    }

    private static string ValidBindings() => KeyBindingsStore.ToJson(KeyBindings.Default);

    private static KeyAction UnknownAction() => Enum.GetValues<KeyAction>()[0];

    private static KeyAction SecondAction() => Enum.GetValues<KeyAction>()[1];

    private static (string, string)[] BindingsFamilies(string valid)
    {
        KeyAction first = UnknownAction();
        KeyAction second = SecondAction();
        string firstKey = KeyBindings.Defaults()[first];

        return new[]
        {
            ("tecla-repetida", FuzzCorpus.ReplaceValue(valid, second.ToString(), $"\"{firstKey}\"", all: false)),
            ("tecla-reservada", FuzzCorpus.ReplaceValue(valid, second.ToString(), "\"M\"", all: false)),
            ("tecla-otra-reservada", FuzzCorpus.ReplaceValue(valid, second.ToString(), "\"F2\"", all: false)),
            ("tecla-vacia", FuzzCorpus.ReplaceValue(valid, second.ToString(), "\"\"", all: false)),
            ("tecla-en-blanco", FuzzCorpus.ReplaceValue(valid, second.ToString(), "\"   \"", all: false)),
            ("tecla-no-es-texto", FuzzCorpus.ReplaceValue(valid, second.ToString(), "3", all: false)),
            ("tecla-es-objeto", FuzzCorpus.ReplaceValue(valid, second.ToString(), "{\"a\":1}", all: false)),
            ("accion-desconocida", FuzzCorpus.ReplaceValue(
                valid,
                "Version",
                "1, \"SaltoCuantico\": \"Q\"",
                all: false)),
            ("nulo-Bindings", FuzzCorpus.ReplaceValue(valid, "Bindings", "null", all: false)),
            ("bindings-texto", FuzzCorpus.ReplaceValue(valid, "Bindings", "\"x\"", all: false)),
            ("bindings-lista", FuzzCorpus.ReplaceValue(valid, "Bindings", "[]", all: false)),
            ("bindings-numero", FuzzCorpus.ReplaceValue(valid, "Bindings", "0", all: false)),
            ("moved-fuera-de-rango", FuzzCorpus.ReplaceValue(valid, "Moved", "[-1, 999]", all: false)),
            ("moved-texto", FuzzCorpus.ReplaceValue(valid, "Moved", "\"x\"", all: false)),
            ("version-cero", FuzzCorpus.ReplaceValue(valid, "Version", "0", all: false)),
            ("version-futura", FuzzCorpus.ReplaceValue(valid, "Version", "2", all: false)),
            ("raiz-lista", "[]"),
        };
    }

    [Fact]
    public void CampanaDeTeclas_SoloRechazaConKeyBindingsExceptionYDejaElMapaCompleto()
    {
        string valid = ValidBindings();
        List<FuzzCorpus.Case> corpus = FuzzCorpus.Campaign(
            valid,
            new Random(FuzzCorpus.Seed),
            BindingsFamilies(valid));

        var problems = new List<string>();
        var watch = Stopwatch.StartNew();

        foreach (FuzzCorpus.Case one in corpus)
        {
            try
            {
                KeyBindings bindings = KeyBindingsStore.FromJson(one.Text);
                CheckBindings(one.Family, bindings, problems);
            }
            catch (KeyBindingsException)
            {
                // Error de validación controlado: es un resultado válido.
            }
            catch (Exception error)
            {
                problems.Add($"{one.Family}: excepción inesperada {error.GetType().Name}: {error.Message}");
            }

            // La lectura tolerante del archivo no declara ninguna excepción: el
            // archivo roto devuelve la tabla de fábrica y nunca impide jugar.
            try
            {
                KeyBindings tolerant = KeyBindingsStore.Load(
                    WriteTemporary(one.Text));
                CheckBindings($"tolerante-{one.Family}", tolerant, problems);
            }
            catch (Exception error)
            {
                problems.Add($"tolerante-{one.Family}: excepción inesperada " +
                             $"{error.GetType().Name}: {error.Message}");
            }
        }

        watch.Stop();

        Assert.True(
            watch.Elapsed < FuzzCorpus.CampaignBudget,
            $"la campaña tardó {watch.ElapsedMilliseconds} ms, sobre el tope de " +
            $"{FuzzCorpus.CampaignBudget.TotalSeconds:0} s");

        Assert.True(problems.Count == 0, FuzzCorpus.Report("KeyBindingsStore.FromJson", corpus, problems));
    }

    /// <summary>
    /// La tabla de fábrica sigue volviendo idéntica: misma versión, mismas
    /// acciones y las mismas teclas que declara <see cref="KeyBindings.Defaults"/>.
    /// </summary>
    [Fact]
    public void LaTablaDeFabrica_SeSigueLeyendoIgualQueAntes()
    {
        KeyBindings loaded = KeyBindingsStore.FromJson(ValidBindings());
        Dictionary<KeyAction, string> factory = KeyBindings.Defaults();

        Assert.Equal(KeyBindings.CurrentVersion, loaded.Version);

        foreach ((KeyAction action, string key) in factory)
        {
            Assert.Equal(key, loaded.Bindings[action]);
        }
    }

    /// <summary>
    /// Escribe el texto en un archivo temporal propio: la lectura tolerante solo
    /// existe mirando el disco, y ningún caso toca el archivo del jugador.
    /// </summary>
    private string WriteTemporary(string text)
    {
        Directory.CreateDirectory(_temporary);

        string path = Path.Combine(_temporary, $"teclas-{_written++}.json");
        File.WriteAllText(path, text);

        return path;
    }

    private static void CheckBindings(string family, KeyBindings bindings, List<string> problems)
    {
        if (bindings.Version != KeyBindings.CurrentVersion)
        {
            problems.Add($"{family}: la versión quedó en {bindings.Version}");
        }

        if (bindings.Bindings is null)
        {
            problems.Add($"{family}: el mapa quedó nulo");
            return;
        }

        var used = new HashSet<string>(StringComparer.Ordinal);

        foreach (KeyAction action in Enum.GetValues<KeyAction>())
        {
            if (!bindings.Bindings.TryGetValue(action, out string? key))
            {
                problems.Add($"{family}: la acción {action} quedó sin tecla");
                continue;
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                problems.Add($"{family}: la acción {action} quedó con la tecla en blanco");
                continue;
            }

            if (key != key.Trim())
            {
                problems.Add($"{family}: la acción {action} quedó con la tecla '{key}' sin recortar");
            }

            if (KeyBindings.IsReserved(key))
            {
                problems.Add($"{family}: la acción {action} quedó con la tecla reservada '{key}'");
            }

            if (!used.Add(key))
            {
                problems.Add($"{family}: la tecla '{key}' quedó asignada dos veces");
            }
        }

        foreach (KeyAction moved in bindings.Moved)
        {
            if (!Enum.IsDefined(moved))
            {
                problems.Add($"{family}: el aviso de desplazamiento nombra {moved}, que no existe");
            }
        }
    }
}
