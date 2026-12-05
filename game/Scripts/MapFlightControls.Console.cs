using System;
using Godot;

namespace Ors.Game;

// Consola vectorial propia. Los elementos interactivos que la recubren siguen siendo nodos accesibles.
internal sealed partial class MapPilotDialPlate : HBoxContainer
{
    internal Button Left { get; set; } = null!;
    internal Button Right { get; set; } = null!;
    private double _angle;
    private (bool LeftHot, bool RightHot, bool LeftHeld, bool RightHeld, bool Enabled) _state;

    internal void Present(double angle, bool enabled, bool leftHeld, bool rightHeld)
    {
        var next = (Left.IsHovered(), Right.IsHovered(), leftHeld, rightHeld, enabled);
        if (_state == next && _angle.Equals(angle)) return;
        _state = next;
        _angle = angle;
        QueueRedraw();
    }

    public override void _Ready() => Resized += QueueRedraw;

    public override void _Draw()
    {
        if (Left is null || Right is null || Size.X < 80) return;
        float lx = Left.Position.X + Left.Size.X / 2, rx = Right.Position.X + Right.Size.X / 2;
        var center = new Vector2((lx + rx) / 2, Size.Y * .40f);
        var rim = new Color(.22f, .43f, .55f);
        var quiet = new Color(.08f, .18f, .25f);
        var brass = _state.Enabled ? new Color(1f, .76f, .37f) : new Color(.59f, .61f, .64f);
        DrawCircle(center, 20, new Color(.03f, .075f, .13f));
        DrawArc(center, 20, 0, Mathf.Tau, 56, rim, 1.1f, true);
        DrawArc(center, 16, 0, Mathf.Tau, 52, quiet, 1, true);
        for (int i = 0; i < 16; i++)
        {
            Vector2 ray = Vector2.FromAngle(i * Mathf.Tau / 16);
            DrawLine(center + ray * (i % 4 == 0 ? 13 : 16), center + ray * 18, rim, 1, true);
        }
        if (double.IsFinite(_angle))
        {
            // El rumbo se mide como en la escala numérica: este a la derecha y norte arriba.
            Vector2 point = Vector2.FromAngle(-(float)_angle);
            Vector2 side = new(-point.Y, point.X);
            DrawColoredPolygon(new[] { center + point * 15, center - point * 6 + side * 4,
                center - point * 2, center - point * 6 - side * 4 }, brass);
            DrawCircle(center, 2, brass);
        }
        PaintGrip(lx, _state.LeftHot, _state.LeftHeld, false);
        PaintGrip(rx, _state.RightHot, _state.RightHeld, true);

        void PaintGrip(float x, bool hot, bool pressed, bool right)
        {
            var c = new Vector2(x, Size.Y * .5f);
            var grip = !_state.Enabled ? new Color(.074f, .12f, .17f)
                : pressed ? new Color(.21f, .45f, .56f) : hot ? new Color(.14f, .32f, .42f) : new Color(.095f, .23f, .31f);
            DrawCircle(c, 21, grip);
            float start = right ? -1.35f : 1.8f;
            DrawArc(c, 20, start, start + 2.85f, 26, _state.Enabled ? new Color(.38f, .67f, .76f) : rim, pressed ? 3f : 1.7f, true);
            DrawArc(c, 16, start, start + 2.85f, 22, new Color(.035f, .13f, .19f), 1.2f, true);
        }
    }
}

internal sealed partial class MapPilotThrottleTrack : Control
{
    private double _level;
    private bool _ready;
    private bool _drag;
    private bool _hot;
    internal float ThumbInset => MapFlightControls.LeverSkin ? 16 : 13;
    internal float RailY => MapFlightControls.LeverSkin ? 16 : Size.Y * .5f;
    internal float PointX(double level) => ThumbInset + (Size.X - 2 * ThumbInset) * (float)level;
    internal bool HitThumb(Vector2 local) => MathF.Abs(local.X - PointX(_level)) <= (MapFlightControls.LeverSkin ? 13 : 12)
        && MathF.Abs(local.Y - RailY) <= 12;
    internal double LevelAt(float x) => Math.Clamp((x - ThumbInset) / Math.Max(1, Size.X - 2 * ThumbInset), 0, 1);

    internal void Present(double level, bool ready, bool drag)
    {
        if (_level.Equals(level) && _ready == ready && _drag == drag) return;
        _level = level;
        _ready = ready;
        _drag = drag;
        QueueRedraw();
    }

    public override void _Ready()
    {
        Resized += QueueRedraw;
        MouseEntered += () => { _hot = true; QueueRedraw(); };
        MouseExited += () => { _hot = false; QueueRedraw(); };
    }

    public override void _Draw()
    {
        if (MapFlightControls.LeverSkin)
        {
            DrawLever();
            return;
        }
        float y = RailY;
        var left = new Vector2(ThumbInset, y);
        var right = new Vector2(Size.X - ThumbInset, y);
        var thumb = new Vector2(PointX(_level), y);
        var metal = !_ready ? new Color(.41f, .50f, .59f)
            : _drag ? new Color(1f, .84f, .46f) : _hot ? new Color(.75f, .91f, .96f) : new Color(.62f, .81f, .89f);
        DrawLine(left, right, new Color(.025f, .07f, .11f), 10, true);
        DrawLine(left, right, new Color(.18f, .33f, .43f), 5, true);
        DrawLine(left, thumb, new Color(.37f, .75f, .74f), 3, true);
        for (int i = 0; i <= 4; i++)
        {
            var tick = left.Lerp(right, i / 4f);
            DrawLine(tick + Vector2.Down * 6, tick + Vector2.Down * 8, metal, 1, true);
        }
        DrawRect(new Rect2(thumb - new Vector2(6, 9), new Vector2(12, 18)), metal);
        DrawRect(new Rect2(thumb - new Vector2(3, 5), new Vector2(6, 10)), new Color(.05f, .15f, .23f), false, 1.1f);
    }

    private void DrawLever()
    {
        float y = RailY;
        var left = new Vector2(ThumbInset, y);
        var right = new Vector2(Size.X - ThumbInset, y);
        var shaft = new Vector2(PointX(_level), y);
        var grip = shaft - Vector2.Up * 2;
        var shell = new Rect2(left - new Vector2(13, 14), new Vector2(right.X - left.X + 26, 29));
        DrawStyleBox(LeverPlate(new Color(.034f, .067f, .095f), new Color(.21f, .37f, .46f), 8), shell);
        DrawLine(left, right, new Color(.009f, .016f, .028f), 10, true);
        DrawLine(left + Vector2.Down * 5, right + Vector2.Down * 5, new Color(.29f, .42f, .49f), 1.15f, true);
        DrawLine(left, shaft, new Color(.39f, .80f, .74f), 2.2f, true);
        for (int i = 0; i <= 4; i++)
        {
            Vector2 tick = left.Lerp(right, i / 4f);
            DrawLine(tick + Vector2.Down * 8, tick + Vector2.Down * (i % 2 == 0 ? 13 : 10),
                new Color(.57f, .72f, .78f), 1, true);
        }
        var font = ThemeDB.FallbackFont;
        DrawString(font, left + new Vector2(-4, 22), "0", HorizontalAlignment.Left, -1, 11, new Color(.76f, .86f, .91f));
        DrawString(font, (left + right) * .5f + new Vector2(-7, 22), "50", HorizontalAlignment.Left, -1, 11, new Color(.76f, .86f, .91f));
        DrawString(font, right + new Vector2(-11, 22), "100", HorizontalAlignment.Left, -1, 11, new Color(.76f, .86f, .91f));

        var cap = !_ready ? new Color(.23f, .30f, .35f)
            : _drag ? new Color(.20f, .53f, .57f) : _hot ? new Color(.27f, .42f, .50f) : new Color(.20f, .32f, .40f);
        var edge = !_ready ? new Color(.48f, .56f, .60f) : new Color(.72f, .86f, .90f);
        DrawCircle(shaft + Vector2.Down * 3, 5, new Color(.04f, .075f, .103f));
        DrawLine(shaft + Vector2.Down * 6, grip - Vector2.Down * 5, edge.Darkened(.38f), 5, true);
        var handle = new Rect2(grip - new Vector2(12, 9), new Vector2(24, 15));
        DrawStyleBox(LeverPlate(cap.Darkened(.27f), edge.Darkened(.25f), 5), handle.Grow(.9f));
        DrawStyleBox(LeverPlate(cap, edge, 5), handle);
        for (int i = -1; i <= 1; i++)
            DrawLine(grip + new Vector2(i * 4, -5), grip + new Vector2(i * 4, 1),
                edge.Darkened(.14f), 1.2f, true);
    }

    private static StyleBoxFlat LeverPlate(Color fill, Color edge, int radius)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = edge };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(radius);
        return box;
    }
}
