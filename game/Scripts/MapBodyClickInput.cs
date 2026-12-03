using System;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>Observa la pareja de ratón; sólo inspecciona después del reparto de GUI.</summary>
public partial class MapBodyClickInput : Node
{
    internal Func<Vector2, CelestialBody?> Pick { get; set; } = null!;
    internal Action<CelestialBody> Inspect { get; set; } = null!;

    private const float DragThresholdSquared = 36.0f;
    private CelestialBody? _downBody;
    private Vector2 _downPoint;
    private int _gesture;

    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseMotion motion when _downBody is not null:
                if (motion.Position.DistanceSquaredTo(_downPoint) > DragThresholdSquared)
                    _downBody = null;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown or MouseButton.WheelUp
                or MouseButton.WheelLeft or MouseButton.WheelRight }:
                _downBody = null;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }:
                _downBody = null;
                _gesture++;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left }:
                // Si la GUI consume la suelta, no habrá _UnhandledInput.
                int gesture = _gesture;
                Callable.From(() =>
                {
                    if (_gesture == gesture)
                        _downBody = null;
                }).CallDeferred();
                break;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click
            || click.AltPressed || click.CtrlPressed || click.ShiftPressed || click.MetaPressed)
            return;

        if (click.Pressed)
        {
            _downPoint = click.Position;
            _downBody = Pick(click.Position);
            if (_downBody is not null)
                GetViewport().SetInputAsHandled();
            return;
        }

        CelestialBody? body = _downBody;
        _downBody = null;
        if (body is null || click.Position.DistanceSquaredTo(_downPoint) > DragThresholdSquared
            || !ReferenceEquals(body, Pick(click.Position)))
            return;

        Inspect(body);
        GetViewport().SetInputAsHandled();
    }
}
