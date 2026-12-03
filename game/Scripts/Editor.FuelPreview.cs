using System.Linq;
using Ors.Core.Parts;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    // This is the palette selection against the current blueprint, not a
    // selected in-flight engine or a prediction of duration/thrust.
    private string SelectedFuelPreview(StructureReport report)
    {
        if (!_selected.IsEngine)
            return string.Empty;

        string key;
        if (_selected.SolidFuel)
        {
            key = "editor.fuelPreview.solid";
        }
        else if (!report.IsValid)
        {
            // Attached alone does not certify the topology of an invalid blueprint.
            key = "editor.fuelPreview.invalid";
        }
        else
        {
            var sources = _vessel.Parts.Where(p => p.Attached && !p.Definition.SolidFuel
                && p.Definition.FuelCapacity > 0);
            key = sources.Any(p => p.Fuel > 0) ? "editor.fuelPreview.pool" :
                sources.Any() ? "editor.fuelPreview.unknown" : "editor.fuelPreview.none";
            // Blueprint storage restores stock tanks full. Empty tanks are represented
            // by saved flight, and the editor must not imply it can create them.
        }
        return Localization.Get(key) + "\n";
    }
}
