using System.Text.Json;
using System.Text.Json.Serialization;
using Ors.Core.Persistence;

namespace Ors.Core.Settings;

/// <summary>
/// El archivo de teclas no se pudo leer: JSON invalido, documento vacio o una
/// version de formato que esta compilacion no entiende.
/// </summary>
public sealed class KeyBindingsException : Exception
{
    public KeyBindingsException(string message)
        : base(message)
    {
    }

    public KeyBindingsException(string message, Exception inner)
        : base(message, inner)
    {
    }
}

/// <summary>
/// Guardado y carga del mapa de teclas.
///
/// <see cref="FromJson"/> es estricto con la version: una version desconocida se
/// rechaza con <see cref="KeyBindingsException"/> para que el problema no pase
/// inadvertido. <see cref="Load"/> es tolerante, igual que <see cref="GameSettingsStore"/>:
/// un archivo roto o de otra version devuelve los valores de fabrica en vez de
/// impedir jugar, porque perder el remapeo es menos grave que no abrir el juego.
///
/// La diferencia entre un archivo roto y una fila rota es la que decide si se
/// pierde todo o solo una linea: JSON invalido, documento vacio, version
/// desconocida o un mapa que no es un objeto siguen rechazando el archivo
/// entero, y una fila que nombra una accion que esta compilacion no tiene (o
/// cuyo valor no es un texto) se descarta sola, igual que una tecla reservada.
/// Sin ese lector, una sola accion desconocida devolvia la tabla de fabrica
/// completa sin aviso, que es perder el remapeo por culpa de una fila.
/// </summary>
public static class KeyBindingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
    };

    /// <summary>
    /// Opciones de lectura: las mismas de escritura mas el lector de filas. La
    /// escritura no lleva el lector para que el archivo guardado sea el de
    /// siempre, byte por byte.
    /// </summary>
    private static readonly JsonSerializerOptions ReadOptions = new(Options)
    {
        Converters = { new BindingsConverter() },
    };

    /// <summary>
    /// Lee el mapa fila por fila. El nombre se compara sin distinguir
    /// mayusculas, que es como lo hacia <c>System.Text.Json</c> al leer un
    /// diccionario con clave de enumeracion: ningun archivo que antes se leia
    /// deja de leerse. El nombre que no se puede resolver, o el valor que no es
    /// un texto, no entran al mapa y su accion vuelve a la tabla de fabrica en
    /// <see cref="KeyBindings.Clamped"/>, como si la fila faltara.
    /// </summary>
    private sealed class BindingsConverter : JsonConverter<Dictionary<KeyAction, string>>
    {
        public override Dictionary<KeyAction, string>? Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException("El mapa de teclas tiene que ser un objeto.");
            }

            var bindings = new Dictionary<KeyAction, string>();

            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                string? name = reader.GetString();
                reader.Read();

                KeyAction action = default;
                bool known = name is not null
                             && Enum.TryParse(name, ignoreCase: true, out action)
                             && Enum.IsDefined(action);

                if (!known || reader.TokenType != JsonTokenType.String)
                {
                    // La fila rota se pierde sola: descartar el documento entero
                    // por una fila es lo que dejaba al jugador sin remapeos.
                    if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
                    {
                        reader.Skip();
                    }

                    continue;
                }

                bindings[action] = reader.GetString()!;
            }

            return bindings;
        }

        /// <summary>
        /// Escribe el mismo objeto que ya escribia el serializador. La escritura
        /// no usa estas opciones; el miembro existe porque el contrato lo exige
        /// y para que el lector sea simetrico si algun dia se comparte.
        /// </summary>
        public override void Write(
            Utf8JsonWriter writer,
            Dictionary<KeyAction, string> value,
            JsonSerializerOptions options)
        {
            writer.WriteStartObject();

            foreach ((KeyAction action, string key) in value)
            {
                writer.WriteString(action.ToString(), key);
            }

            writer.WriteEndObject();
        }
    }

    public static string ToJson(KeyBindings bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        return JsonSerializer.Serialize(bindings.Clamped(), Options);
    }

    /// <summary>
    /// Lee un texto de teclas. Rechaza version desconocida, JSON roto y el
    /// documento que no trae ninguna fila de teclas (item 725).
    /// </summary>
    public static KeyBindings FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new KeyBindingsException("El archivo de teclas esta vacio.");
        }

        KeyBindings? loaded;

        try
        {
            loaded = JsonSerializer.Deserialize<KeyBindings>(json, ReadOptions);
        }
        catch (JsonException error)
        {
            throw new KeyBindingsException("El archivo de teclas no es JSON valido.", error);
        }

        if (loaded is null)
        {
            throw new KeyBindingsException("El archivo de teclas esta vacio.");
        }

        if (loaded.Version != KeyBindings.CurrentVersion)
        {
            throw new KeyBindingsException(
                $"Version de teclas {loaded.Version} no soportada " +
                $"(se esperaba {KeyBindings.CurrentVersion}).");
        }

        // El documento que no declara la tabla, o la declara sin una sola fila
        // que esta compilacion conozca, no trae ningun remapeo: es un documento
        // vacio, no una lectura (item 725). Aceptarlo devolvia la tabla de
        // fabrica sin abrir el `.bak` con el remapeo del jugador, porque
        // `Bindings` ausente conserva su valor inicial de fabrica y `Clamped` lo
        // daria por bueno.
        if (!DeclaresBindings(json) || loaded.Bindings is null || loaded.Bindings.Count == 0)
        {
            throw new KeyBindingsException(
                "El archivo de teclas esta vacio: no trae ninguna tecla.");
        }

        return loaded.Clamped();
    }

    /// <summary>
    /// Indica si el texto declara la tabla de teclas con al menos una fila.
    ///
    /// Se mira el JSON y no el objeto leido porque una tabla ausente y una tabla
    /// de fabrica se deserializan al mismo valor. La fila que nombra una accion
    /// desconocida cuenta como declarada: la descarta el lector de filas, y una
    /// tabla que solo tiene filas desconocidas se rechaza despues por quedar
    /// vacia, que es lo que corresponde a un archivo de una version futura.
    ///
    /// Se llama solo con un texto que ya deserializo, asi que no puede fallar;
    /// si fallara, el documento no declara la tabla.
    /// </summary>
    private static bool DeclaresBindings(string json)
    {
        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return false;
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                if (property.NameEquals(nameof(KeyBindings.Bindings)))
                {
                    return property.Value.ValueKind == JsonValueKind.Object
                           && property.Value.EnumerateObject().Any();
                }
            }
        }

        return false;
    }

    public static void Save(KeyBindings bindings, string path)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(path);

        PlayerFile.Write(path, ToJson(bindings));
    }

    /// <summary>Lee el archivo de teclas. Ante cualquier problema, valores de fabrica.</summary>
    public static KeyBindings Load(string path) => Load(path, out _);

    /// <summary>Lee el archivo de teclas y avisa si hubo que usar el respaldo (item 709).</summary>
    public static KeyBindings Load(string path, out bool fromBackup)
    {
        fromBackup = false;

        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return KeyBindings.Default;
        }

        try
        {
            return PlayerFile.Read(path, FromJson, out fromBackup);
        }
        catch (Exception error) when (
            error is KeyBindingsException or IOException or UnauthorizedAccessException)
        {
            // Sin respaldo valido se mantiene el contrato de siempre: perder el
            // remapeo es menos grave que no abrir el juego.
            fromBackup = false;
            return KeyBindings.Default;
        }
    }
}
