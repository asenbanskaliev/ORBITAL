using System.Text.Json;
using Ors.Core.Persistence;

namespace Ors.Core.Settings;

/// <summary>
/// Guardado y carga de las preferencias.
///
/// Si el archivo falta o esta roto se devuelven los valores de fabrica en vez de
/// lanzar: una preferencia corrupta no debe impedir jugar. Los valores siempre
/// se recortan al rango valido al cargar.
/// </summary>
public static class GameSettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
    };

    /// <summary>
    /// Nombres de los campos que <see cref="ToJson"/> escribe, derivados de las
    /// propiedades publicas de <see cref="GameSettings"/> con lectura y escritura,
    /// que es exactamente lo que serializa <c>System.Text.Json</c>.
    ///
    /// No es una lista escrita a mano: el validador acepta cualquier documento que
    /// traiga al menos uno de estos nombres, y un campo nuevo entra solo. El
    /// nombre se compara tal cual porque el archivo se escribe con el nombre de la
    /// propiedad y el lector tolerante tampoco reconoce otro.
    /// </summary>
    private static readonly HashSet<string> WrittenFields = typeof(GameSettings)
        .GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
        .Where(property => property.CanRead && property.CanWrite)
        .Select(property => property.Name)
        .ToHashSet(StringComparer.Ordinal);

    public static string ToJson(GameSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return JsonSerializer.Serialize(settings.Clamped(), Options);
    }

    public static void Save(GameSettings settings, string path)
    {
        ArgumentNullException.ThrowIfNull(settings);

        PlayerFile.WriteVersioned(path, ToJson(settings), GameSettings.CurrentVersion);
    }

    /// <summary>Lee un texto de preferencias. Nunca lanza: ante cualquier problema, valores de fabrica.</summary>
    public static GameSettings FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return GameSettings.Default;
        }

        try
        {
            GameSettings? settings = JsonSerializer.Deserialize<GameSettings>(json, Options);
            return settings?.Clamped() ?? GameSettings.Default;
        }
        catch (JsonException)
        {
            return GameSettings.Default;
        }
    }

    /// <summary>Lee el archivo de preferencias. Si no existe, valores de fabrica.</summary>
    public static GameSettings Load(string path) => Load(path, out _);

    /// <summary>Lee el archivo de preferencias y avisa si hubo que usar el respaldo (item 709).</summary>
    public static GameSettings Load(string path, out bool fromBackup)
    {
        fromBackup = false;

        if (!File.Exists(path))
        {
            return GameSettings.Default;
        }

        try
        {
            return PlayerFile.Read(path, ParseStrict, out fromBackup);
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            // Sin respaldo valido ni permiso de lectura se mantiene el contrato de
            // siempre: una preferencia ilegible o inaccesible no impide jugar.
            fromBackup = false;
            return GameSettings.Default;
        }
    }

    /// <summary>
    /// Validador estricto para la puerta. <see cref="FromJson"/> devuelve los
    /// valores de fabrica en vez de rechazar, que es correcto para no impedir
    /// jugar pero deja la puerta mirando un texto que "valida" siempre: con ese
    /// lector el <c>.bak</c> no se abria nunca (defecto del item 630).
    ///
    /// El 630 se cerro para el texto que lanza, no para el documento que
    /// deserializa sin contenido. Un <c>{}</c> no es una lectura: no trae ningun
    /// campo, la deserializacion rellena todo con los de fabrica y el respaldo
    /// sano no se abre. Por eso aca un objeto JSON sin ninguno de los campos que
    /// el escritor emite se rechaza (item 725).
    ///
    /// Que el corte sea "al menos un campo" y no "todos" es la unica forma de
    /// distinguir «vacio» de «viejo» sin version en el archivo: un
    /// <c>ajustes.json</c> de una compilacion anterior trae los campos de
    /// entonces y le faltan los posteriores (pantalla completa, resolucion,
    /// paracaidas e idioma se agregaron despues del formato original), y esa
    /// ausencia es legitima. Cualquier compilacion que escribio el archivo
    /// escribio todos sus campos, asi que ningun archivo real puede traer cero:
    /// cero campos solo lo produce un documento vacio o editado a mano.
    /// </summary>
    private static GameSettings ParseStrict(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new JsonException("El archivo de ajustes esta vacio.");
        }

        // JsonDocument lanza JsonException si el texto no es JSON; el objeto que
        // no trae ningun campo conocido es el documento vacio.
        using JsonDocument document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.EnumerateObject().Any(field => WrittenFields.Contains(field.Name)))
        {
            throw new JsonException(
                "El archivo de ajustes esta vacio: no trae ningun campo de preferencias.");
        }

        GameSettings? settings = JsonSerializer.Deserialize<GameSettings>(json, Options);

        return settings?.Clamped()
               ?? throw new JsonException("El archivo de ajustes esta vacio.");
    }
}
