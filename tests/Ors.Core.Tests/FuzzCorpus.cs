using System.Text;
using System.Text.RegularExpressions;

namespace Ors.Core.Tests;

/// <summary>
/// Corpus compartido de las campañas de fuzzing del ítem 583 (C15).
///
/// Todas las campañas usan la misma semilla y el mismo tope de tamaño, de modo
/// que un fallo se puede reproducir con el número de caso. El generador no toca
/// archivos: trabaja sobre el texto de un archivo válido que cada prueba arma en
/// memoria, y ninguna campaña lee ni escribe el disco del jugador.
///
/// Las familias fijas cubren los seis casos que pide la unidad: válido,
/// truncado, corrupto, vacío, gigante y números no finitos. Un número no finito
/// no se puede escribir como literal <c>NaN</c> ni <c>Infinity</c> porque
/// <c>System.Text.Json</c> los rechaza como JSON inválido; el desbordamiento
/// <c>1e400</c> sí es JSON válido y el lector lo convierte en infinito, que es
/// el vector real de un archivo editado a mano.
/// </summary>
internal static class FuzzCorpus
{
    /// <summary>Semilla fija de todas las campañas. Un fallo se reproduce con ella.</summary>
    public const int Seed = 20261201;

    /// <summary>Casos por campaña corta.</summary>
    public const int CasesPerCampaign = 100;

    /// <summary>Tope de tamaño de una entrada: 1 MiB.</summary>
    public const int MaxInputBytes = 1 << 20;

    /// <summary>Tope de tiempo de una campaña. Superarlo es un fallo, no una lentitud.</summary>
    public static readonly TimeSpan CampaignBudget = TimeSpan.FromSeconds(30);

    private const string Alphabet = "{}[]:,\"\\0123456789.eE+- \t\nnulltruefalse/x";

    /// <summary>Un caso del corpus: la familia que lo generó y el texto exacto.</summary>
    public readonly record struct Case(string Family, string Text);

    /// <summary>
    /// Corpus de una campaña: las familias fijas, las familias propias del lector
    /// y el relleno aleatorio, hasta <see cref="CasesPerCampaign"/> casos.
    /// </summary>
    /// <param name="valid">Archivo válido del lector, en memoria.</param>
    /// <param name="random">Generador con la semilla de la campaña.</param>
    /// <param name="extra">Familias propias del lector (nombre, texto).</param>
    public static List<Case> Campaign(string valid, Random random, params (string Family, string Text)[] extra)
    {
        var cases = new List<Case>(CasesPerCampaign)
        {
            new("valido", valid),
            new("vacio", string.Empty),
            new("vacio-espacios", "  \r\n\t "),
            new("truncado", Truncate(valid, 0.6)),
            new("truncado-mitad", Truncate(valid, 0.5)),
            new("corrupto", Corrupt(valid, random, 1)),
            new("corrupto-doble", Corrupt(valid, random, 2)),
            new("gigante-valido", Giant(valid, 0)),
            new("gigante-basura", Giant(valid, 1)),
        };

        foreach ((string family, string text) in extra)
        {
            cases.Add(new Case(family, text));
        }

        int index = 0;
        while (cases.Count < CasesPerCampaign)
        {
            cases.Add(new Case($"aleatorio-{index}", Mutate(valid, random, index)));
            index++;
        }

        return cases;
    }

    /// <summary>Corta el texto en el punto relativo indicado.</summary>
    public static string Truncate(string text, double fraction)
    {
        int length = (int)(text.Length * fraction);
        return text.Substring(0, Math.Clamp(length, 0, text.Length));
    }

    /// <summary>Cambia <paramref name="edits"/> caracteres por otros del alfabeto JSON.</summary>
    public static string Corrupt(string text, Random random, int edits)
    {
        if (text.Length == 0)
        {
            return text;
        }

        var builder = new StringBuilder(text);

        for (int edit = 0; edit < edits; edit++)
        {
            int at = random.Next(builder.Length);
            builder[at] = Alphabet[random.Next(Alphabet.Length)];
        }

        return builder.ToString();
    }

    /// <summary>
    /// Archivo de tamaño máximo. Con <paramref name="garbage"/> en uno el relleno
    /// es basura que no es JSON; con cero es espacio en blanco final, que sí lo es.
    /// Los dos se quedan por debajo de <see cref="MaxInputBytes"/>.
    /// </summary>
    public static string Giant(string text, int garbage)
    {
        int room = MaxInputBytes - text.Length;

        if (room <= 0)
        {
            return text;
        }

        return garbage == 0
            ? text + new string(' ', room)
            : text + new string('x', room);
    }

    /// <summary>
    /// Sustituye el valor de una propiedad por una pieza de JSON cruda, tal cual,
    /// sin validarla: así entra un <c>1e400</c> donde el archivo espera un número,
    /// un texto donde espera un objeto o un entero enorme donde espera un índice.
    /// </summary>
    /// <param name="json">Archivo válido.</param>
    /// <param name="property">Nombre de la propiedad, sin comillas.</param>
    /// <param name="rawJson">Valor nuevo, ya serializado.</param>
    /// <param name="all">Reemplaza todas las apariciones en lugar de la primera.</param>
    public static string ReplaceValue(string json, string property, string rawJson, bool all = true)
    {
        var regex = new Regex($"\"{Regex.Escape(property)}\"\\s*:\\s*");
        MatchCollection matches = regex.Matches(json);

        if (matches.Count == 0)
        {
            return json;
        }

        var builder = new StringBuilder(json.Length + 32);
        int cursor = 0;

        foreach (Match match in matches)
        {
            if (match.Index < cursor)
            {
                continue;
            }

            int end = EndOfValue(json, match.Index + match.Length);

            if (end < 0)
            {
                break;
            }

            builder.Append(json, cursor, match.Index - cursor);
            builder.Append('"').Append(property).Append("\": ").Append(rawJson);
            cursor = end;

            if (!all)
            {
                break;
            }
        }

        builder.Append(json, cursor, json.Length - cursor);

        return builder.ToString();
    }

    /// <summary>Indica si la propiedad aparece en el texto.</summary>
    public static bool Has(string json, string property)
        => Regex.IsMatch(json, $"\"{Regex.Escape(property)}\"\\s*:");

    /// <summary>Fin exclusivo del valor JSON que empieza en <paramref name="start"/>, o -1.</summary>
    private static int EndOfValue(string json, int start)
    {
        int at = start;

        while (at < json.Length && char.IsWhiteSpace(json[at]))
        {
            at++;
        }

        if (at >= json.Length)
        {
            return -1;
        }

        char first = json[at];

        if (first == '{' || first == '[')
        {
            int depth = 0;
            bool inString = false;

            for (int index = at; index < json.Length; index++)
            {
                char current = json[index];

                if (inString)
                {
                    if (current == '\\')
                    {
                        index++;
                    }
                    else if (current == '"')
                    {
                        inString = false;
                    }

                    continue;
                }

                if (current == '"')
                {
                    inString = true;
                }
                else if (current is '{' or '[')
                {
                    depth++;
                }
                else if (current is '}' or ']')
                {
                    depth--;

                    if (depth == 0)
                    {
                        return index + 1;
                    }
                }
            }

            return -1;
        }

        if (first == '"')
        {
            for (int index = at + 1; index < json.Length; index++)
            {
                if (json[index] == '\\')
                {
                    index++;
                }
                else if (json[index] == '"')
                {
                    return index + 1;
                }
            }

            return -1;
        }

        while (at < json.Length && json[at] is not (',' or '}' or ']') && !char.IsWhiteSpace(json[at]))
        {
            at++;
        }

        return at;
    }

    /// <summary>Una mutación aleatoria determinista del archivo válido.</summary>
    private static string Mutate(string valid, Random random, int index)
    {
        var builder = new StringBuilder(valid);

        switch (index % 6)
        {
            case 0:
                return Truncate(valid, random.NextDouble());
            case 1:
                if (builder.Length > 0)
                {
                    builder.Remove(random.Next(builder.Length), 1);
                }

                return builder.ToString();
            case 2:
                return Corrupt(valid, random, 1 + random.Next(3));
            case 3:
            {
                int at = builder.Length == 0 ? 0 : random.Next(builder.Length);
                int length = random.Next(1, 8);

                for (int i = 0; i < length; i++)
                {
                    builder.Insert(at, Alphabet[random.Next(Alphabet.Length)]);
                }

                return builder.ToString();
            }
            case 4:
            {
                if (builder.Length < 4)
                {
                    return valid;
                }

                int a = random.Next(builder.Length);
                int b = random.Next(builder.Length);
                (builder[a], builder[b]) = (builder[b], builder[a]);

                return builder.ToString();
            }
            default:
            {
                // Duplicar una porción: el caso que hace crecer un arreglo entero
                // (piezas, teclas, pasos) mientras el resto del archivo sigue siendo
                // válido.
                int at = builder.Length == 0 ? 0 : random.Next(builder.Length);
                int length = Math.Min(random.Next(1, 64), builder.Length - at);

                if (length <= 0)
                {
                    return valid;
                }

                string slice = builder.ToString(at, length);
                builder.Insert(Math.Min(at + length, builder.Length), slice);

                return builder.Length > MaxInputBytes
                    ? builder.ToString(0, MaxInputBytes)
                    : builder.ToString();
            }
        }
    }

    /// <summary>
    /// Informe legible de una campaña: una línea por familia, con la cantidad de
    /// casos y una muestra. Se agrupa porque un mismo campo sin validar produce
    /// dos problemas por caso (estado y reescritura) y el informe tiene que caber
    /// en una pantalla.
    /// </summary>
    public static string Report(string reader, IReadOnlyList<Case> corpus, IReadOnlyList<string> problems)
    {
        var text = new StringBuilder();
        text.AppendLine($"{reader}: {problems.Count} caso(s) fuera del contrato " +
                        $"(semilla {Seed}, {corpus.Count} casos).");

        foreach (var group in problems.GroupBy(problem => problem.Split(':')[0]))
        {
            text.AppendLine($"{group.Key}: {group.Count()} problema(s); muestra: {group.First()}");
        }

        return text.ToString();
    }
}
