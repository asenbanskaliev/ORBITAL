using Ors.Core.Text;

namespace Ors.Core.Parts;

/// <summary>Identidad visible propia de los propulsores de fábrica; no modifica el catálogo almacenado.</summary>
public static class PartDisplayNames
{
    private sealed record Label(string Canonical, string HistoricalEnglish, string Code,
        string Spanish, string English, string CompactSpanish, string CompactEnglish);

    private static readonly Dictionary<string, Label> Propulsion = new(StringComparer.OrdinalIgnoreCase)
    {
        ["engine_kolibri"] = new("Motor Kolibri", "Kolibri engine", "ORB-M15",
            "Maniobra ligera", "Light maneuver", "Ligero", "Light"),
        ["engine_hawk"] = new("Motor Hawk", "Hawk engine", "ORB-A120",
            "Ascenso medio", "Medium ascent", "Ascenso", "Ascent"),
        ["engine_valiant"] = new("Motor Valiant", "Valiant engine", "ORB-I40",
            "Inserción orbital", "Orbital insertion", "Inserción", "Insertion"),
        ["engine_frontier"] = new("Motor Frontier", "Frontier engine", "ORB-V100",
            "Transferencia eficiente", "Efficient transfer", "Crucero", "Transfer"),
        ["engine_titan"] = new("Motor Titan", "Titan engine", "ORB-D400",
            "Despegue pesado", "Heavy launch", "Pesado", "Heavy"),
        ["booster_solid_1x2"] = new("Booster sólido 1×2", "Solid booster 1×2", "ORB-S60",
            "Impulso sólido", "Solid booster", "Sólido", "Solid"),
    };

    private static Label? Stock(PartDefinition part)
        => Propulsion.TryGetValue(part.Id, out var item)
            && part.Category == PartCategory.Engine
            && string.Equals(part.DisplayName, item.Canonical, StringComparison.Ordinal)
            ? item : null;

    public static string? StockPropulsion(PartDefinition part, Language language, bool compact = false)
        => Stock(part) is Label item
            ? item.Code + " · " + (language == Language.English
                ? (compact ? item.CompactEnglish : item.English)
                : (compact ? item.CompactSpanish : item.Spanish))
            : null;

    public static string InCurrentLanguage(PartDefinition part, bool compact = false)
        => StockPropulsion(part, Localization.Current, compact) ?? part.DisplayName;

    public static string HistoricalSearchAlias(PartDefinition part)
        => Stock(part)?.HistoricalEnglish ?? string.Empty;
}
