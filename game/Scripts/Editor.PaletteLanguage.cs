using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    // Glosario público del catálogo Atlas; no depende del editor avanzado ni cambia identificadores.
    private static readonly IReadOnlyDictionary<string, string> EditorEnglishParts = new Dictionary<string, string>
    {
        ["capsule_small"] = "Small capsule", ["probe_core"] = "Probe core",
        ["tank_1x2"] = "Tank 1×2", ["tank_2x4"] = "Tank 2×4", ["tank_2x8"] = "Tank 2×8", ["tank_4x8"] = "Tank 4×8",
        ["rcs_thruster"] = "RCS thruster",
        ["strut_1x1"] = "Strut 1×1", ["strut_1x4"] = "Strut 1×4", ["gravity_ring_4x2"] = "Gravity ring 4×2",
        ["fuel_pipe_1x1"] = "Fuel pipe 1×1", ["wheel_1x1"] = "Wheel 1×1", ["escape_tower_1x2"] = "Escape tower 1×2",
        ["decoupler_2x1"] = "Decoupler 2×1", ["fairing_2x2"] = "Fairing 2×2", ["nose_cone_2x2"] = "Nose cone 2×2", ["fin_small"] = "Small fin",
        ["parachute_2x1"] = "Parachute 2×1", [CentralRecoveryModule.Id] = "Central module · 3 canopies", ["balloon_2x2"] = "Balloon 2×2", ["heat_shield_2x1"] = "Heat shield 2×1",
        ["landing_leg"] = "Landing leg", ["battery_1x1"] = "Battery 1×1", ["base_core_2x2"] = "Base module 2×2",
        ["docking_port_1x1"] = "Docking port 1×1",
    };
    private readonly Dictionary<Button, PartDefinition> _editorPartLabels = new();
    private readonly List<(Label Label, List<PartDefinition> Parts, string Original)> _editorFamilies = new();

    private static string EditorPartName(PartDefinition part)
        => PartDisplayNames.StockPropulsion(part, Localization.Current)
           ?? (Localization.Current == Language.English && EditorEnglishParts.TryGetValue(part.Id, out string? name)
               ? name : part.DisplayName);

    private static string EditorPalettePartName(PartDefinition part)
        => part.Id == "capsule_small"
            ? (Localization.Current == Language.English ? "Capsule" : "Cápsula")
            : PartDisplayNames.StockPropulsion(part, Localization.Current, compact: true) ?? EditorPartName(part);

    private static void RefreshPropulsionButtonTooltip(Button button, PartDefinition part)
    {
        string? full = part.Id == "capsule_small"
            ? EditorPartName(part) : PartDisplayNames.StockPropulsion(part, Localization.Current);
        if (full is null) return;
        button.TooltipText = full;
        button.AccessibilityName = full;
    }

    private static string EditorPropulsionNameInReason(string reason, PartDefinition part)
        => PartDisplayNames.StockPropulsion(part, Localization.Current) is string name
            ? reason.Replace($"'{part.Id}'", $"'{name}'", System.StringComparison.Ordinal)
            : reason;

    private void RefreshEditorPaletteLanguage()
    {
        foreach ((PartCategory category, Label label) in _editorCategoryLabels)
            label.Text = EditorCategory(category);
        foreach ((Button label, PartDefinition part) in _editorPartLabels)
        {
            label.Text = EditorPalettePartName(part);
            RefreshPropulsionButtonTooltip(label, part);
            if (part.Id == CentralRecoveryModule.Id) UpdateCentralRecoveryLabel(label);
        }
        foreach (var family in _editorFamilies)
            family.Label.Text = Localization.Current == Language.English ? EditorFamilyName(family.Parts) : family.Original;
    }

    private static string EditorFamilyName(List<PartDefinition> parts)
    {
        // El prefijo común mantiene juntas las variantes sin cambiar su orden ni el modelo.
        var names = parts.Select(EditorPartName).ToArray();
        if (parts.All(part => part.Category == PartCategory.Engine
            && (PartDisplayNames.StockPropulsion(part, Localization.Current) is not null
                || EditorPartName(part).EndsWith(" engine", System.StringComparison.Ordinal))))
            return "Engine";
        string prefix = names[0];
        foreach (string name in names.Skip(1))
        {
            int length = 0;
            while (length < prefix.Length && length < name.Length && prefix[length] == name[length])
                length++;
            prefix = prefix[..length];
        }
        int boundary = prefix.LastIndexOf(' ');
        return boundary > 0 ? prefix[..boundary] : prefix.Trim() is { Length: > 0 } text ? text : names[0];
    }
}
