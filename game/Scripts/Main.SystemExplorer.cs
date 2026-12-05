using Godot;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    private CelestialBody? _systemSelection;

    private void InstallSystemExplorer()
    {
        _renderer.SystemExplorerEnabled = true;
        _renderer.SystemReferenceChart = true;
        _hud.InstallSystemExplorer(_renderer, () => _systemSelection, SelectSystemBody,
            CenterSystemBody, SetSystemDestination, SetSystemChartExtent, ToggleSystemReference);
    }

    private void SelectSystemBody(CelestialBody body)
    {
        if (_paused || !_renderer.SystemView) return;
        _systemSelection = body;
        _renderer.SystemGuideSelection = body;
        _renderer.QueueRedraw();
    }

    private void CenterSystemBody(CelestialBody? body)
    {
        if (_paused || !_renderer.SystemView) return;
        if (body is null || body == _sim.World.Root) _renderer.SystemInnerPlanets = false;
        _renderer.SystemFocus = body;
        _systemSelection = null;
        _renderer.SystemGuideSelection = null;
        _renderer.QueueRedraw();
    }

    private void SetSystemChartExtent(bool inner)
    {
        if (_paused || !_renderer.SystemView || _renderer.SystemFocusBody() != _sim.World.Root
            || (inner && !_renderer.HasSystemInnerPlanets)) return;
        _renderer.SystemInnerPlanets = inner;
        if (_systemSelection is { } selected && !_renderer.IsBodyInSystemChart(selected))
        {
            _systemSelection = null;
            _renderer.SystemGuideSelection = null;
        }
        // Cambia únicamente lo que se encuadra; no toca el destino ni la nave.
        _renderer.QueueRedraw();
    }

    private bool TrySelectSystemBody(Vector2 position)
    {
        if (_paused || !_renderer.SystemView) return false;
        CelestialBody? selected = null;
        float nearest = 14 * 14;
        foreach (var m in _renderer.GetSystemMarkers(GetViewport().GetVisibleRect().Size))
        {
            float distance = m.Point.DistanceSquaredTo(position);
            if (distance >= nearest) continue;
            selected = m.Body;
            nearest = distance;
        }
        if (selected is null) return false;
        SelectSystemBody(selected);
        return true;
    }

    private void ToggleSystemReference()
    {
        if (_paused || !_renderer.SystemView || !_renderer.HasSystemReferenceChart) return;
        _renderer.SystemReferenceChart = !_renderer.SystemReferenceChart;
        _renderer.QueueRedraw();
    }

    private void SetSystemDestination()
    {
        if (_paused || !_renderer.SystemView || _renderer.SystemReferenceChartActive
            || _systemSelection is not { } body) return;
        if (body != _target && (body.Parent is null || body == _sim.CurrentBody)) return;

        _target = body == _target ? null : body;
        _plan = null;
        UpdateTransferPlan();
        ApplyTarget();

        bool es = Localization.Current != Language.English;
        _hud.ShowMessage(_target is null
            ? (es ? "Destino quitado." : "Destination cleared.")
            : (es ? "Destino: " : "Destination: ") + WorldRenderer.LocalizedBodyName(body)
                + (_plan is not null ? "" : es ? " (sin transferencia calculada)" : " (no transfer computed)"));
    }
}
