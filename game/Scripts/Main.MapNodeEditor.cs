using Ors.Core.Crew;
using Ors.Core.Physics;
using Ors.Core.Settings;

namespace Ors.Game;

public partial class Main
{
    private void InstallMapNodeControls() => _hud.ConnectMapNodeControls(
        ReadMapNodeEditor, UseMapNodeAction,
        () => (_nodePrograde, _nodeRadial));

    private Hud.MapNodeEditorChoice ReadMapNodeEditor()
    {
        if (_renderer is null || !_renderer.MapMode || _renderer.SystemView || _paused
            || (_sandboxPanel?.IsOpen ?? false) || _hud.MapNamedPlansVisible)
            return default;
        if (_sim.Mode is not (FlightMode.Physics or FlightMode.OnRails)
            || CrewRoster.Of(_vessel).Outside is not null)
            return default;

        bool canCreate = !Piloting && _node is null
            && _sim.CurrentOrbit is { IsClosed: true } orbit && orbit.Periapsis > _sim.CurrentBody.Radius;
        return new(canCreate, !Piloting && _node is not null);
    }

    private bool UseMapNodeAction(KeyAction action)
    {
        Hud.MapNodeEditorChoice state = ReadMapNodeEditor();
        if (action == KeyAction.NodeCreate ? !state.CanCreate : !state.CanEdit)
            return false;
        if (action is not (KeyAction.NodeCreate or KeyAction.NodeProgradeUp or KeyAction.NodeProgradeDown
            or KeyAction.NodeRadialUp or KeyAction.NodeRadialDown or KeyAction.NodeClear))
            return false;
        if (!ApplyNodeKey(KeyMap.KeyFor(action), _sim, new NodePlan(_nodeOrbit, _nodeTime, _nodePrograde, _nodeRadial),
                out var plan, out bool clear, out string message))
            return false;
        // Esta puerta no ejecuta: solo publica un plan con la tabla existente.
        HandleNodeOutcome(plan, clear, message);
        return clear || _node is not null;
    }
}
