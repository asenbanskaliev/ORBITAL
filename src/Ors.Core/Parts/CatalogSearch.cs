using System.Globalization;

namespace Ors.Core.Parts;

/// <summary>Consulta del catálogo sin depender del motor ni del idioma del sistema.</summary>
public static class CatalogSearch
{
    public static bool Matches(string? query, params string[] fields)
    {
        var words = (query ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        const CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        var compare = CultureInfo.InvariantCulture.CompareInfo;
        static string Normalize(string s) => s.Replace('_', ' ').Replace('×', 'x');
        return words.All(word => fields.Any(field =>
            compare.IndexOf(Normalize(field), Normalize(word), options) >= 0));
    }
}
