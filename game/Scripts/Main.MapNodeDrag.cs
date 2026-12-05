using System;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    private sealed record MapNodeDrag(FlightSimulator Flight, CelestialBody Body, ConicOrbit Orbit);
    private MapNodeDrag? _mapNodeDrag;

    private bool CanDragMapNode()
        => !_paused && _renderer.MapMode && !_renderer.SystemView && !Piloting
            && !_hud.LogOpen && !_sandboxPanel.IsOpen
            && _sim.Mode is (FlightMode.Physics or FlightMode.OnRails)
            && _node is { ReferenceOrbit.IsClosed: true } && _node.Time > _sim.Time;

    private bool TryStartMapNodeDrag(InputEvent input)
    {
        if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left, AltPressed: false } click
            || !CanDragMapNode() || _nodeOrbit is null || _node is null) return false;
        Vector2 size = GetViewport().GetVisibleRect().Size;
        Vector2 marker = _renderer.MapNodeScreenPoint(_node, size);
        if (!marker.IsFinite() || marker.DistanceSquaredTo(click.Position) > WorldRenderer.MapNodeHitRadius * WorldRenderer.MapNodeHitRadius)
            return false;
        _mapNodeDrag = new(_sim, _sim.CurrentBody, _nodeOrbit);
        return true;
    }

    // Sólo captura el gesto iniciado fuera del HUD. El inicio conserva la
    // prioridad de los botones; la suelta se recibe aunque pase sobre ellos.
    public override void _Input(InputEvent input)
    {
        if (_mapNodeDrag is not { } drag) return;
        if (!CanDragMapNode() || drag.Flight != _sim || drag.Body != _sim.CurrentBody
            || !ReferenceEquals(drag.Orbit, _nodeOrbit))
        {
            _mapNodeDrag = null;
            return;
        }
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
        {
            _mapNodeDrag = null;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (input is not InputEventMouseMotion motion) return;
        if ((motion.ButtonMask & MouseButtonMask.Left) == 0)
        {
            _mapNodeDrag = null;
            return;
        }
        var disk = _renderer.MapDiscFor(GetViewport().GetVisibleRect().Size);
        Vector2 offset = motion.Position - disk.Center;
        if (offset.IsFinite() && offset.LengthSquared() >= 16
            && ManoeuvrePlacement.NextTime(drag.Orbit, new Vec2d(-offset.Y, offset.X), _sim.Time) is double time)
        {
            HandleNodeOutcome(new NodePlan(drag.Orbit, time, _nodePrograde, _nodeRadial),
                false, string.Empty, announce: false);
        }
        GetViewport().SetInputAsHandled();
    }
}
