using System;
using Godot;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

internal partial class FlightAtlasDial
{
    internal bool UseLegacyArt { get; set; }
    internal bool ShowModernDeck => !UseLegacyArt;
    internal Func<object?> ReadCraftOwner { get; set; } = null!;
    internal Func<bool> CanGrabThrottle { get; set; } = null!;
    internal Action<double> SetThrottle { get; set; } = null!;
    internal Func<(double Heading, double Elapsed, double Rate, int RequestedTier, int AppliedTier, int Tiers, bool ClockLocked)> ReadDeckStatus { get; set; } = null!;
    internal Action<KeyAction> RequestClock { get; set; } = null!;
    internal Control Lever => _lever;
    internal Button ClockDown => _clockDown;
    internal Button ClockRealTime => _clockRealTime;
    internal Button ClockUp => _clockUp;
    internal bool LeverActive => _leverOwner is not null;
    private Control _lever = null!;
    private FlightAtlasDeck _deck = null!;
    private Button _clockDown = null!, _clockRealTime = null!, _clockUp = null!;
    private bool _leverOwnsRelease, _leverHover;
    internal AtlasControlPaint PaintedClockUp => _deck.ClockUpPaint;
    internal AtlasControlPaint PaintedClockRealTime => _deck.ClockRealTimePaint;
    private object? _leverOwner;
    private float _leverStart;
    private double _leverThrottle;
    private Vector2 _leverViewport;
    private bool? _modernLayout;

    private void BuildDeck()
    {
        _deck = new FlightAtlasDeck { Name = "AtlasRuntimeDeck", MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_deck);
        _lever = new Control
        {
            Name = "AtlasThrottleLever",
            MouseFilter = MouseFilterEnum.Stop,
            MouseDefaultCursorShape = CursorShape.Vsize,
            MouseForcePassScrollEvents = false
        };
        _lever.MouseEntered += () => _leverHover = true;
        _lever.MouseExited += () => _leverHover = false;
        _lever.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, DoubleClick: false } click &&
                !click.AltPressed && !click.CtrlPressed && !click.ShiftPressed && !click.MetaPressed &&
                !_leverOwnsRelease && ShowModernDeck && Allowed() && CanGrabThrottle() &&
                ReadCraftOwner() is { } craft)
            {
                _leverOwnsRelease = true;
                _leverOwner = craft;
                _leverStart = (_lever.Position + click.Position).Y;
                _leverThrottle = ReadInstruments().Throttle;
                _leverViewport = GetViewportRect().Size;
                _lever.AcceptEvent();
            }
        };
        AddChild(_lever);
        _clockDown = DeckClockButton("AtlasClockDown", KeyAction.TimeWarpDown);
        _clockRealTime = DeckClockButton("AtlasClockRealTime", KeyAction.TimeWarpReset);
        // El rótulo se pinta en la cabina; su réplica semántica no cambia la zona pulsable.
        _clockRealTime.ClipText = true;
        _clockRealTime.AddThemeFontSizeOverride("font_size", FlightAtlasDeck.RealTimeFontSize);
        _clockUp = DeckClockButton("AtlasClockUp", KeyAction.TimeWarpUp);
    }

    private Button DeckClockButton(string name, KeyAction action)
    {
        var button = new Button
        {
            Name = name, Flat = true, SelfModulate = Colors.Transparent,
            FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Stop,
            MouseForcePassScrollEvents = false,
        };
        button.Pressed += () =>
        {
            if (ShowModernDeck && Allowed() && !button.Disabled)
                RequestClock(action);
        };
        AddChild(button);
        return button;
    }

    internal void CancelThrottleLever() => _leverOwner = null;

    // _Input de vuelo entrega también soltar lejos del pomo. Una cancelación
    // conserva el derecho a consumir ese único soltar, no la orden de mover.
    internal bool ObserveThrottleLever(InputEvent input)
    {
        if (!_leverOwnsRelease)
            return false;
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
        {
            _leverOwnsRelease = false;
            CancelThrottleLever();
            return true;
        }
        if (input is not InputEventMouseMotion move)
            return false;
        if ((move.ButtonMask & MouseButtonMask.Left) == 0)
        {
            _leverOwnsRelease = false;
            CancelThrottleLever();
            return false;
        }
        ValidateThrottleOwner();
        if (LeverActive)
        {
            float y = (GetGlobalTransformWithCanvas().AffineInverse() * move.Position).Y;
            if (float.IsFinite(y))
                SetThrottle(Math.Clamp(_leverThrottle + (_leverStart - y) /
                    (FlightAtlasDeck.ThrottleBottom - FlightAtlasDeck.ThrottleTop), 0, 1));
        }
        return true;
    }

    private void ValidateThrottleOwner()
    {
        if (_leverOwner is not null && (!ShowModernDeck || !Allowed() || _leverViewport != GetViewportRect().Size
            || !ReferenceEquals(_leverOwner, ReadCraftOwner())))
            CancelThrottleLever();
    }

    private void ResetThrottleFocus()
    {
        CancelThrottleLever();
        _leverOwnsRelease = false;
        _leverHover = false;
    }

    private void LayoutDeck()
    {
        bool modern = ShowModernDeck;
        if (_modernLayout == modern)
            return;
        _modernLayout = modern;
        MouseFilter = modern ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        Size = modern ? new Vector2(FlightAtlasDeck.DeckWidth, FlightAtlasDeck.DeckHeight) : new Vector2(304, 103);
        _deck.Size = Size;
        _deck.Visible = _lever.Visible = modern;
        _clockDown.Visible = _clockRealTime.Visible = _clockUp.Visible = modern;
        _thrust.Visible = _numbers.Visible = ThrustLess.Visible = ThrustMore.Visible = !modern;
        Place(Left, modern ? FlightAtlasDeck.LeftTarget : new Rect2(13, 16, 68, 66));
        Place(Right, modern ? FlightAtlasDeck.RightTarget : new Rect2(223, 16, 68, 66));
        Place(FineTurn, modern ? FlightAtlasDeck.FineTarget : new Rect2(213, 74, 82, 25));
        Place(_clockDown, FlightAtlasDeck.ClockTarget(0));
        Place(_clockRealTime, FlightAtlasDeck.ClockTarget(1));
        Place(_clockUp, FlightAtlasDeck.ClockTarget(2));
        if (modern)
        {
            Hint.Position = new Vector2(220, -26);
            Hint.Size = new Vector2(430, 23);
            Hint.AddThemeFontSizeOverride("font_size", 14);
        }
        else
        {
            Scale = Vector2.One;
            Hint.Position = new Vector2(5, 71);
        }
        QueueRedraw();
    }

    private void RefreshDeck((double Throttle, double Altitude, double Speed) values, AtlasDirectionSample steering)
    {
        var view = GetViewportRect().Size;
        float scale = Math.Min(1.35f, Math.Min(view.X / (FlightAtlasDeck.DeckWidth + 32), Math.Max(1f, view.Y / 720)));
        Scale = Vector2.One * scale;
        Position = new Vector2((view.X - Size.X * scale) / 2, view.Y - (Size.Y + 20) * scale);
        var (heading, elapsed, rate, requested, applied, tiers, clockLocked) = ReadDeckStatus();
        _deck.PixelScale = scale;
        _deck.Spanish = Localization.Current == Language.Spanish;
        _deck.Throttle = values.Throttle;
        _deck.Altitude = values.Altitude;
        _deck.Speed = values.Speed;
        _deck.Heading = heading;
        _deck.Elapsed = elapsed;
        _deck.Rate = rate;
        _deck.RequestedTier = requested;
        _deck.AppliedTier = applied;
        _deck.Tiers = tiers;
        _deck.ClockLocked = clockLocked;
        _deck.ThrottlePaint = LeverActive ? AtlasControlPaint.Pressed
            : _leverHover && CanGrabThrottle() ? AtlasControlPaint.Hover : AtlasControlPaint.Idle;
        _deck.LeftPaint = PaintButton(Left, steering.Held && Left.ButtonPressed);
        _deck.RightPaint = PaintButton(Right, steering.Held && Right.ButtonPressed);
        _deck.MotionOffset = steering.Motion;
        _deck.PreviewOffset = steering.Preview;
        _deck.PreviewExpired = steering.Remaining is <= 0;
        Place(_lever, FlightAtlasDeck.ThrottleTarget(values.Throttle));
        _lever.TooltipText = LunarPracticeGuide.Text("Arrastra el pomo para ajustar el empuje", "Drag the handle to set thrust");
        _clockDown.Disabled = clockLocked || requested <= 0;
        _clockRealTime.Disabled = _clockDown.Disabled;
        _clockUp.Disabled = clockLocked || requested >= tiers - 1;
        _deck.ClockDownPaint = PaintButton(_clockDown, _clockDown.ButtonPressed);
        _deck.ClockRealTimePaint = PaintButton(_clockRealTime, _clockRealTime.ButtonPressed);
        _deck.ClockUpPaint = PaintButton(_clockUp, _clockUp.ButtonPressed);
        _clockDown.TooltipText = LunarPracticeGuide.Text("Reducir multiplicador", "Decrease time multiplier");
        _clockRealTime.Text = FlightAtlasDeck.RealTimeActionLabel(_deck.Spanish);
        _clockRealTime.TooltipText = LunarPracticeGuide.Text("Volver a tiempo real (×1)", "Return to real time (×1)");
        _clockUp.TooltipText = LunarPracticeGuide.Text("Aumentar multiplicador", "Increase time multiplier");
        _deck.QueueRedraw();
    }

    private static AtlasControlPaint PaintButton(Button button, bool acceptedPress)
        => button.Disabled ? AtlasControlPaint.Disabled : acceptedPress ? AtlasControlPaint.Pressed
            : button.IsHovered() ? AtlasControlPaint.Hover : AtlasControlPaint.Idle;

    private static void Place(Control control, Rect2 target)
    {
        control.Position = target.Position;
        control.Size = target.Size;
    }
}
