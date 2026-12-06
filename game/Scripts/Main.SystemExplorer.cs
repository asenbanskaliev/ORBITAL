using System.Linq;
using Godot;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    private CelestialBody? _systemSelection;
    private bool _systemChartDragging;

    private void ResetSystemChartCamera()
    {
        _systemChartDragging = false;
        _renderer.ResetSystemChartCamera();
    }

    private bool HandleSystemChartCameraInput(InputEvent input)
    {
        if (_paused || !_renderer.SystemChartCameraActive)
        {
            _systemChartDragging = false;
            return false;
        }
        var size = GetViewport().GetVisibleRect().Size;
        if (input is InputEventMouseButton mouse)
        {
            if (mouse.ButtonIndex == MouseButton.Middle)
            {
                _systemChartDragging = mouse.Pressed;
                return true;
            }
            if (mouse.Pressed && mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                _renderer.ZoomSystemChartCamera(mouse.ButtonIndex == MouseButton.WheelUp, mouse.Position, size);
                return true;
            }
        }
        if (input is not InputEventMouseMotion motion || !_systemChartDragging) return false;
        if ((motion.ButtonMask & MouseButtonMask.Middle) == 0)
        {
            _systemChartDragging = false; // Puede soltarse sobre un control de la barra.
            return false;
        }
        _renderer.MoveSystemChartCamera(motion.Relative, size);
        return true;
    }

    private void InstallSystemExplorer()
    {
        _renderer.SystemExplorerEnabled = true;
        _renderer.SystemReferenceChart = true;
        _hud.InstallSystemExplorer(_renderer, () => _systemSelection, SelectSystemBody,
            CenterSystemBody, SetSystemDestination, PickSystemDestination, SetSystemChartExtent, ToggleSystemReference);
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
        ResetSystemChartCamera();
        _renderer.SystemFocus = body;
        _systemSelection = null;
        _renderer.SystemGuideSelection = null;
        _renderer.QueueRedraw();
    }

    private void SetSystemChartExtent(bool inner)
    {
        if (_paused || !_renderer.SystemView || _renderer.SystemFocusBody() != _sim.World.Root
            || (inner && !_renderer.HasSystemInnerPlanets)) return;
        ResetSystemChartCamera();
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
            float reach = _renderer.SystemChartCameraActive ? Mathf.Max(14, m.Radius) : 14;
            if (distance >= reach * reach || selected is not null && distance >= nearest) continue;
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
        ResetSystemChartCamera();
        _renderer.SystemReferenceChart = !_renderer.SystemReferenceChart;
        _renderer.QueueRedraw();
    }

    private void SetSystemDestination()
    {
        if (_paused || !_renderer.SystemView || _renderer.SystemReferenceChartActive
            || _systemSelection is not { } body) return;
        if (body != _target && (body.Parent is null || body == _sim.CurrentBody)) return;

        ApplySystemDestination(body == _target ? null : body);
    }

    private bool _systemSearchCapturesFlightKeys;
    private static readonly Key[] SystemSearchFlightKeys =
        [Key.W, Key.A, Key.S, Key.D, Key.Up, Key.Down, Key.Left, Key.Right];

    private bool SystemSearchBlocksFlightInput()
    {
        if (_hud.SystemDestinationSearchOpen)
        {
            _systemSearchCapturesFlightKeys = true;
            return true;
        }

        // Al cerrar, no se hereda una tecla que se pulsó en la búsqueda.
        if (_systemSearchCapturesFlightKeys && !SystemSearchFlightKeys.Any(Input.IsKeyPressed))
            _systemSearchCapturesFlightKeys = false;
        return _systemSearchCapturesFlightKeys;
    }

    private void PickSystemDestination(CelestialBody body)
    {
        if (_paused || !_renderer.SystemView || _renderer.SystemReferenceChartActive
            || body.Parent is null || body == _sim.CurrentBody || body == _target) return;
        if (_renderer.IsBodyInSystemChart(body)) SelectSystemBody(body);
        else
        {
            _systemSelection = null;
            _renderer.SystemGuideSelection = null;
            _renderer.QueueRedraw();
        }
        ApplySystemDestination(body);
    }

    private void ApplySystemDestination(CelestialBody? body)
    {
        _target = body;
        _plan = null;
        UpdateTransferPlan();
        ApplyTarget();

        bool es = Localization.Current != Language.English;
        _hud.ShowMessage(_target is null
            ? (es ? "Destino quitado." : "Destination cleared.")
            : (es ? "Destino: " : "Destination: ") + WorldRenderer.LocalizedBodyName(body!)
                + (_plan is not null ? "" : es ? " (sin transferencia calculada)" : " (no transfer computed)"));
    }
}
