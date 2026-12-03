using System.Linq;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private bool _baseVisitorPractice;
    private bool _dockStationPractice;

    private bool ShowScenarioObjective()
    {
        if (_dockStationPractice)
        {
            string key = _fleet?.Vessels.Count == 1 ? "flight.exampleDockDone"
                : _vessel.Name == DockStationTemplate.StationName ? "flight.exampleDockSwitch" : "flight.exampleDockHint";
            _hud.TutorialText = string.Format(Localization.Get(key), KeyMap.Label(KeyAction.Fleet));
            return true;
        }

        if (_baseVisitorPractice)
        {
            string key = !_vessel.Parts.Any(p => p.Attached && p.Definition.Id == "base_core_2x2")
                ? "flight.exampleBaseSwitch" : _vessel.IsAnchored
                    ? "flight.exampleBaseService" : "flight.exampleBaseObjective";
            _hud.TutorialText = string.Format(Localization.Get(key), KeyMap.Label(KeyAction.Fleet));
            return true;
        }
        return false;
    }
}
