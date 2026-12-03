using System.Collections.Generic;
using Godot;

namespace Ors.Game;

public partial class Hud
{
    internal IEnumerable<Rect2> MapTrajectoryHudBounds()
    {
        foreach (Label label in new[] { _telemetry, _controls, _message, _log })
        {
            if (label is not null && label.IsVisibleInTree() && label.Text.Length > 0)
                yield return new Rect2(label.GetGlobalRect().Position, label.GetMinimumSize());
        }
    }
}
