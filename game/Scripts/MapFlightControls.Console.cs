using System;
using Godot;

namespace Ors.Game;

// Consola vectorial propia. Los elementos interactivos que la recubren siguen siendo nodos accesibles.
internal sealed partial class MapPilotDialPlate : HBoxContainer
{
    internal Button Left { get; set; } = null!;
    internal Button Right { get; set; } = null!;
    private double _angle;
    private double? _motionRelative;
    private string _motionLabel = "Movimiento";
    private (bool LeftHot, bool RightHot, bool LeftHeld, bool RightHeld, bool Enabled) _state;

    internal void Present(double angle, bool enabled, bool leftHeld, bool rightHeld, double? motionRelative, string motionLabel)
    {
        var next = (Left.IsHovered(), Right.IsHovered(), leftHeld, rightHeld, enabled);
        if (_state == next && _angle.Equals(angle) && _motionRelative == motionRelative && _motionLabel == motionLabel) return;
        _state = next;
        _angle = angle;
        _motionRelative = motionRelative;
        _motionLabel = motionLabel;
        QueueRedraw();
    }

    public override void _Ready() => Resized += QueueRedraw;

    public override void _Draw()
    {
        if (Left is null || Right is null || Size.X < 80) return;
        if (MapFlightControls.AtlasSkin) { DrawAtlas(); return; }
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

    // Lenguaje propio de Atlas (#164/#173): el morro permanece arriba y el
    // rombo indica la dirección de velocidad en el marco visual de ese morro.
    private void DrawAtlas()
    {
        float instrumentWidth = Left.Position.X - 3;
        var dial = new Vector2(instrumentWidth * .5f, 20f);
        float span = Math.Min(55, instrumentWidth * .46f);
        var ink = _state.Enabled ? new Color(.90f, .96f, .99f) : new Color(.53f, .61f, .69f);
        var aqua = _state.Enabled ? new Color(.44f, .90f, .91f) : new Color(.42f, .62f, .66f);
        if (!MapFlightControls.DeckSkin)
            DrawStyleBox(MapPilotModulePlate.Box(new Color(.03f, .075f, .115f)), new Rect2(Vector2.Zero, Size));
        DrawColoredPolygon(Oval(new Vector2(span, 17), 0, Mathf.Tau, 48, false), new Color(.068f, .132f, .18f));
        DrawPolyline(Oval(new Vector2(span, 17), 0, Mathf.Tau, 48), new Color(.29f, .48f, .58f), 1.1f, true);
        DrawPolyline(Oval(new Vector2(span * .63f, 11), 3.48f, 5.94f, 25), new Color(.21f, .36f, .45f), 1.1f, true);
        DrawLine(dial + Vector2.Up * 3, dial + Vector2.Down * 11, new Color(.28f, .44f, .54f), 1, true);
        DrawColoredPolygon(new[] { dial + new Vector2(0, -14), dial + new Vector2(-6, -3),
            dial + new Vector2(6, -3) }, ink);

        if (_motionRelative is { } motion)
        {
            float motionY = MapFlightControls.DeckSkin ? 7 - Mathf.Cos((float)motion) * 5 : -Mathf.Cos((float)motion) * 7;
            Vector2 marker = dial + new Vector2(Mathf.Sin((float)motion) * span * .49f, motionY);
            DrawColoredPolygon(new[] { marker + Vector2.Up * 5, marker + Vector2.Right * 5,
                marker + Vector2.Down * 5, marker + Vector2.Left * 5 }, aqua);
        }

        if (MapFlightControls.DeckSkin)
            DrawRocker();
        else
            DrawLine(new Vector2(instrumentWidth + 1, 6), new Vector2(instrumentWidth + 1, Size.Y - 6),
                new Color(.22f, .36f, .43f), 1f, true);
        PaintCurve(Left, false, _state.LeftHot, _state.LeftHeld);
        PaintCurve(Right, true, _state.RightHot, _state.RightHeld);
        var font = ThemeDB.FallbackFont;
        var giro = _motionLabel == "Motion" ? "TURN" : "GIRO";
        float gripCenter = (Left.Position.X + Right.Position.X + Right.Size.X) * .5f;
        DrawString(font, new Vector2(gripCenter - font.GetStringSize(giro, fontSize: 10).X * .5f, 55),
            giro, HorizontalAlignment.Left, -1, 10, ink);
        var motionCaption = "◇ " + _motionLabel;
        DrawString(font, new Vector2((instrumentWidth - font.GetStringSize(motionCaption, fontSize: 11).X) * .5f, 47),
            motionCaption, HorizontalAlignment.Left, -1, 11, aqua);

        void DrawRocker()
        {
            // Un mando, dos mitades. La unión visual es sólo tinta:
            // queda fuera de las dos zonas de clic verificadas.
            float a = Left.Position.X + 2, b = Right.Position.X + Right.Size.X - 2;
            float seam = (Left.Position.X + Left.Size.X + Right.Position.X) * .5f;
            var well = MapPilotModulePlate.Box(new Color(.018f, .036f, .056f));
            well.SetBorderWidthAll(0);
            well.SetCornerRadiusAll(11);
            DrawStyleBox(well, new Rect2(a, 8, b - a, 34));
            var top = MapPilotModulePlate.Box(new Color(.09f, .154f, .193f));
            top.BorderColor = new Color(.26f, .42f, .48f);
            top.SetCornerRadiusAll(9);
            DrawStyleBox(top, new Rect2(a + 1, 9, b - a - 2, 29));
            DrawLine(new Vector2(seam, 12), new Vector2(seam, 34),
                new Color(.031f, .063f, .078f), 2f, true);
            DrawLine(new Vector2(seam + 1, 13), new Vector2(seam + 1, 33),
                new Color(.23f, .35f, .39f), 1, true);
        }

        void PaintCurve(Button button, bool right, bool hot, bool held)
        {
            var c = !_state.Enabled ? new Color(.29f, .43f, .50f) : held ? new Color(.49f, .89f, .91f)
                : hot ? new Color(.83f, .95f, .98f) : new Color(.67f, .81f, .87f);
            var grip = new Vector2(button.Position.X + button.Size.X / 2, 24);
            var background = held ? new Color(.12f, .32f, .38f)
                : hot ? new Color(.10f, .24f, .29f) : new Color(.069f, .15f, .20f);
            if (MapFlightControls.DeckSkin)
            {
                if (hot || held)
                {
                    var feedback = MapPilotModulePlate.Box(background);
                    feedback.SetCornerRadiusAll(7);
                    feedback.SetBorderWidthAll(0);
                    DrawStyleBox(feedback, new Rect2(grip.X - 19, 11, 38, 25));
                }
            }
            else
            {
                DrawCircle(grip, 18, background);
                DrawArc(grip, 18, 0, Mathf.Tau, 27, new Color(.30f, .49f, .58f), 1, true);
            }
            var positions = new Vector2[18];
            for (int i = 0; i < positions.Length; i++)
            {
                float angle = Mathf.Lerp(right ? 3.62f : -.48f, right ? 6.05f : -2.91f, i / 17f);
                positions[i] = grip + Vector2.FromAngle(angle) * 10;
            }
            DrawPolyline(positions, c, held ? 2.6f : 1.8f, true);
            var p = positions[^1];
            var tangent = (p - positions[^2]).Normalized();
            var perpendicular = new Vector2(-tangent.Y, tangent.X);
            DrawPolyline(new[] { p - tangent * 6 + perpendicular * 4, p, p - tangent * 6 - perpendicular * 4 },
                c, 1.8f, true);
        }

        Vector2[] Oval(Vector2 radius, float from, float to, int steps, bool close = true)
        {
            var points = new Vector2[steps + (close ? 1 : 0)];
            for (int i = 0; i < points.Length; i++)
            {
                float a = from + (to - from) * i / steps;
                points[i] = dial + new Vector2(Mathf.Cos(a) * radius.X, Mathf.Sin(a) * radius.Y);
            }
            return points;
        }
    }
}

internal sealed partial class MapPilotModulePlate : HBoxContainer
{
    internal static StyleBoxFlat Box(Color fill)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = new Color(.24f, .38f, .47f) };
        box.SetCornerRadiusAll(7);
        box.SetBorderWidthAll(1);
        return box;
    }

    public override void _Ready() => Resized += QueueRedraw;
    public override void _Draw()
    {
        if (MapFlightControls.DeckSkin)
        {
            DrawLine(new Vector2(-7, 6), new Vector2(-7, Size.Y - 6), new Color(.16f, .29f, .35f), 1, true);
            return;
        }
        DrawStyleBox(Box(new Color(.043f, .088f, .12f)), new Rect2(Vector2.Zero, Size));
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
