using Godot;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    // Viewport pixels. Crossing this threshold once cancels even if the pointer
    // returns to its starting point before release.
    private const float PartClickMaxTravelSquared = 6f * 6f;

    private sealed record PartClick(FlightSimulator Flight, PartInstance Part, Vector2 Start);

    private PartClick? _partClick;
    private PartClick? _releasedPartClick;
    private ulong _partClickReleaseId;
    private bool _canArmPartClick;
    private bool _leftPointerDown;

    public override void _Input(InputEvent input)
    {
        _canArmPartClick = false;
        _releasedPartClick = null;

        bool consumePracticeRelease = _mapBrowser?.ManualControls.ObservePointer(input) == true;
        consumePracticeRelease |= _mapBrowser?.StageControls.ObservePointer(input) == true;
        bool consumeAtlasPointer = _atlasFlightDial?.ObserveThrottleLever(input) == true;
        consumePracticeRelease |= consumeAtlasPointer;
        if (consumeAtlasPointer && input is InputEventMouseMotion)
        {
            _partClick = null;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left } left)
        {
            if (left.Pressed)
            {
                _canArmPartClick = !_leftPointerDown && !left.DoubleClick;
                _leftPointerDown = true;
            }
            else
            {
                // Capture only for this event. If GUI consumes it, the next
                // input invalidates the candidate instead of clicking through.
                if (CanUsePartClick(left.Position) && PlainPointer(left))
                {
                    _releasedPartClick = _partClick;
                    _partClickReleaseId = left.GetInstanceId();
                }

                _leftPointerDown = false;
            }

            _partClick = null;
            if (consumePracticeRelease)
                GetViewport().SetInputAsHandled();
            return;
        }

        if (_partClick is { } active
            && (input is InputEventMouseButton or InputEventKey { Pressed: true }
                || input is InputEventMouseMotion move
                    && (!CanUsePartClick(move.Position) || !PlainPointer(move)
                        || move.Position.DistanceSquaredTo(active.Start) > PartClickMaxTravelSquared)))
        {
            _partClick = null;
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut)
        {
            _mapBrowser?.StageControls.CancelGesture();
            _leftPointerDown = false;
            _canArmPartClick = false;
            _partClick = null;
            _releasedPartClick = null;
        }
    }

    private void HandlePartClick(InputEventMouseButton click)
    {
        // A newly visible control can cover the release without becoming the
        // GUI's mouse-focus owner. Do not treat its unhandled release as flight.
        if (!CanUsePartClick(click.Position) || !PlainPointer(click)
            || GetViewport().GuiGetHoveredControl() is Control { MouseFilter: not Control.MouseFilterEnum.Ignore })
            return;

        if (click.Pressed)
        {
            if (_canArmPartClick && PickPartAtClick(click.Position) is { } picked)
                _partClick = new PartClick(_sim, picked, click.Position);
            return;
        }

        PartClick? released = _releasedPartClick;
        _releasedPartClick = null;
        if (released is not null && _partClickReleaseId == click.GetInstanceId()
            && ReferenceEquals(released.Flight, _sim)
            && click.Position.DistanceSquaredTo(released.Start) <= PartClickMaxTravelSquared
            && ReferenceEquals(released.Part, PickPartAtClick(click.Position)))
        {
            ActivateClickedPart(released.Part);
        }
    }

    private bool CanUsePartClick(Vector2 position)
        => _renderer is not null && _sim is not null && !_paused
            && !_pause.IsOpen && !_sandboxPanel.IsOpen && !_hud.LogOpen
            && !_renderer.MapMode && !_renderer.SystemView
            && _sim.Mode != FlightMode.Destroyed && GetViewportRect().HasPoint(position);

    private static bool PlainPointer(InputEventWithModifiers input)
        => !input.AltPressed && !input.CtrlPressed && !input.ShiftPressed && !input.MetaPressed;
}
