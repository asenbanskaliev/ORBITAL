using System.Linq;
using Godot;

namespace Ors.Game;

public partial class Hud
{
    private WorldRenderer? _practiceMapRenderer;

    private string LunarPracticeMapCueLine()
    {
        if (!LunarPracticeGuide.Enabled)
            return string.Empty;
        if (_practiceMapRenderer is null || !GodotObject.IsInstanceValid(_practiceMapRenderer)
            || !ReferenceEquals(_practiceMapRenderer.Sim, Sim))
        {
            _practiceMapRenderer = GetParent()?.GetChildren().OfType<WorldRenderer>()
                .FirstOrDefault(renderer => ReferenceEquals(renderer.Sim, Sim));
        }
        var rendererForMap = _practiceMapRenderer;
        return rendererForMap is not null && (rendererForMap.MapMode || rendererForMap.SystemView)
            ? LunarPracticeMapCue.TextFor(Sim, rendererForMap.Prediction)
            : string.Empty;
    }
}
