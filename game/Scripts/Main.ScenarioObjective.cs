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
            string key = _fleet?.Vessels.Count == 1 ? "flight.exampleDockDone" : "flight.exampleDockHint";
            _hud.TutorialText = Localization.Get(key);
            return true;
        }

        if (_baseVisitorPractice)
        {
            _hud.TutorialText = Localization.Get(_vessel.IsAnchored
                ? "flight.exampleBaseService" : "flight.exampleBaseObjective");
            return true;
        }
        return false;
    }
}
