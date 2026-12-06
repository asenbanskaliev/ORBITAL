using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

public class CatalogJsonFivePilotTests
{
    private static readonly string[] PilotIds =
    [
        "tank_2x4", "engine_hawk", "booster_solid_1x2", "parachute_2x1", "strut_1x1",
    ];

    [Fact]
    public void FiveStockDefinitionsRoundTripThroughTheStrictPilot()
    {
        string json = Export();
        ValidateShape(json);
        PartLibrary loaded = PartLibraryLoader.FromJson(json);

        // La igualdad del record cubre todos los campos, no solo el nombre o la masa.
        Assert.Equal(PilotIds.Select(PartCatalog.Require).ToArray(), loaded.All.ToArray());
        Assert.Equal(PilotIds, loaded.All.Select(p => p.Id));
        Assert.Equal(json, PartLibraryLoader.ToJson(loaded));
    }

    [Theory]
    [InlineData("\"Width\"", "\"Widht\"")]
    [InlineData("\"Width\"", "\"width\"")]
    [InlineData("\"DryMass\"", "\"Width\"")]
    [InlineData("\"Version\": 1", "\"Version\": 2")]
    [InlineData("\"HasGimbal\": false", "\"HasGimbal\": null")]
    public void PilotRejectsCompromisedShape(string original, string replacement)
    {
        string json = Export();
        string changed = json.Replace(original, replacement, StringComparison.Ordinal);
        Assert.NotEqual(json, changed);
        Assert.Throws<PartLibraryException>(() => ValidateShape(changed));
    }

    [Fact]
    public void DuplicateIdsPassShapeButAreRejectedByTheLoader()
    {
        string json = Export().Replace("strut_1x1", "tank_2x4", StringComparison.Ordinal);
        ValidateShape(json);
        Assert.Throws<PartLibraryException>(() => PartLibraryLoader.FromJson(json));
    }

    private static string Export() =>
        PartLibraryLoader.ToJson(new PartLibrary(PilotIds.Select(PartCatalog.Require)));

    private static void ValidateShape(string json, [CallerFilePath] string sourcePath = "")
    {
        // Este banco interpreta solo el subconjunto usado por la ficha piloto.
        // No pretende validar otros esquemas ni se ejecuta al arrancar el juego.
        string? repository = Path.GetDirectoryName(sourcePath);
        while (repository is not null && !File.Exists(Path.Combine(repository, "Ors.slnx")))
            repository = Path.GetDirectoryName(repository);
        Assert.NotNull(repository);
        using var schema = JsonDocument.Parse(File.ReadAllText(
            Path.Combine(repository, "docs", "schemas", "catalog-five-pilot.schema.json")));
        using var data = JsonDocument.Parse(json);
        Check(data.RootElement, schema.RootElement, "$");
    }

    private static void Check(JsonElement value, JsonElement schema, string path)
    {
        void Need(bool condition)
        {
            if (!condition)
                throw new PartLibraryException($"La ficha piloto no cumple el esquema en {path}.");
        }

        if (schema.TryGetProperty("const", out var fixedValue))
        {
            Need(value.GetRawText() == fixedValue.GetRawText());
            return;
        }

        if (schema.TryGetProperty("enum", out var choices))
        {
            Need(value.ValueKind == JsonValueKind.String &&
                choices.EnumerateArray().Any(option => option.GetString() == value.GetString()));
            return;
        }

        switch (schema.GetProperty("type").GetString())
        {
            case "object":
                Need(value.ValueKind == JsonValueKind.Object);
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var fields = schema.GetProperty("properties");
                foreach (var field in value.EnumerateObject())
                {
                    if (!seen.Add(field.Name) || !fields.TryGetProperty(field.Name, out var rule))
                        throw new PartLibraryException($"Campo desconocido o duplicado: {path}.{field.Name}.");
                    Check(field.Value, rule, $"{path}.{field.Name}");
                }
                foreach (var required in schema.GetProperty("required").EnumerateArray())
                    Need(seen.Contains(required.GetString()!));
                break;
            case "array":
                Need(value.ValueKind == JsonValueKind.Array);
                int length = value.GetArrayLength();
                Need(length >= schema.GetProperty("minItems").GetInt32()
                    && length <= schema.GetProperty("maxItems").GetInt32());
                int index = 0;
                foreach (var item in value.EnumerateArray())
                    Check(item, schema.GetProperty("items"), $"{path}[{index++}]");
                break;
            case "string":
                Need(value.ValueKind == JsonValueKind.String);
                string content = value.GetString()!;
                if (schema.TryGetProperty("minLength", out var lengthRule))
                    Need(content.Length >= lengthRule.GetInt32());
                if (schema.TryGetProperty("pattern", out var pattern))
                    Need(Regex.IsMatch(content, pattern.GetString()!, RegexOptions.CultureInvariant));
                break;
            case "number":
            case "integer":
                Need(value.ValueKind == JsonValueKind.Number &&
                    value.TryGetDouble(out double n) && double.IsFinite(n));
                double number = value.GetDouble();
                if (schema.GetProperty("type").GetString() == "integer")
                    Need(value.TryGetInt32(out _));
                if (schema.TryGetProperty("minimum", out var min))
                    Need(number >= min.GetDouble());
                if (schema.TryGetProperty("exclusiveMinimum", out var exclusive))
                    Need(number > exclusive.GetDouble());
                break;
            case "boolean":
                Need(value.ValueKind is JsonValueKind.True or JsonValueKind.False);
                break;
            default:
                throw new InvalidOperationException($"Tipo de esquema fuera del alcance: {path}.");
        }
    }
}
