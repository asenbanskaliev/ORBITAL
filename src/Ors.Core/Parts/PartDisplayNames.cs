using Ors.Core.Text;

namespace Ors.Core.Parts;

/// <summary>Nombres originales de los propulsores de fábrica; no traduce rótulos personalizados.</summary>
internal static class PartDisplayNames
{
    private static readonly Dictionary<string, (string Es, string En)> Engines = new(StringComparer.OrdinalIgnoreCase)
    {
        ["engine_kolibri"] = ("Motor ORB-M15 · Ligero", "Engine ORB-M15 · Light"),
        ["engine_hawk"] = ("Motor ORB-A120 · Ascenso", "Engine ORB-A120 · Ascent"),
        ["engine_valiant"] = ("Motor ORB-I40 · Inserción", "Engine ORB-I40 · Insertion"),
        ["engine_frontier"] = ("Motor ORB-V100 · Crucero", "Engine ORB-V100 · Transfer"),
        ["engine_titan"] = ("Motor ORB-D400 · Pesado", "Engine ORB-D400 · Heavy"),
        ["booster_solid_1x2"] = ("Impulsor ORB-S60 · Sólido", "Booster ORB-S60 · Solid"),
    };

    internal static string StockSpanish(string id) => Engines[id].Es;

    internal static string InCurrentLanguage(string id, string canonical)
        => Localization.Current == Language.English
            && Engines.TryGetValue(id, out var names)
            && canonical == names.Es
            ? names.En
            : canonical;
}
