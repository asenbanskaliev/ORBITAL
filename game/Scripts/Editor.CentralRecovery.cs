using System.Linq;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Editor
{
    private bool CentralRecoveryPlacement(double x, double y, int rotation, bool mirror)
    {
        if (mirror && System.Math.Abs(x + _selected.Width * .5) >= 1e-9) return false;
        var foot = new GridRect(x, y, x + _selected.Width, y + _selected.Height);
        return _vessel.Parts.Any(capsule => CentralRecoveryModule.Fits(x, y, rotation, capsule))
            && !_vessel.Parts.Any(p => p.Attached && GridRect.Of(p).Overlaps(foot));
    }

    private void UpdateCentralRecoveryLabel(Button button)
    {
        string summary = DeckText("1 módulo · 3 velas", "1 module · 3 canopies");
        button.AccessibilityName = summary;
        button.TooltipText = summary + "\n" + Localization.Get("editor.structure.centralRecovery");
    }
}
