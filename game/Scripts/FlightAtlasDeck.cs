using System.Collections.Generic;
using System;
using System.Globalization;
using Godot;

namespace Ors.Game;

internal enum AtlasControlPaint { Idle, Hover, Pressed, Disabled }

// Dibuja la cabina. Los mandos nativos se superponen en FlightAtlasDial.
internal partial class FlightAtlasDeck : Control
{
    internal const float DeckWidth = 908, DeckHeight = 134;
    internal bool Spanish { get; set; }
    internal double Throttle { get; set; }
    internal double Altitude { get; set; }
    internal double Speed { get; set; }
    internal double Heading { get; set; }
    internal double Elapsed { get; set; }
    internal double Rate { get; set; }
    internal int RequestedTier { get; set; }
    internal int AppliedTier { get; set; }
    internal int Tiers { get; set; }
    internal bool ClockLocked { get; set; }
    internal AtlasControlPaint ThrottlePaint { get; set; }
    internal AtlasControlPaint LeftPaint { get; set; }
    internal AtlasControlPaint RightPaint { get; set; }
    internal AtlasControlPaint ClockDownPaint { get; set; }
    internal AtlasControlPaint ClockRealTimePaint { get; set; }
    internal AtlasControlPaint ClockUpPaint { get; set; }
    internal double? MotionOffset { get; set; }
    internal double? PreviewOffset { get; set; }
    internal bool PreviewExpired { get; set; }
    internal float PixelScale { get; set; } = 1f;
    internal const float ThrottleTop = 51f, ThrottleBottom = 110f;
    internal static Rect2 ThrottleTarget(double throttle) => new(137,
        ThrottleBottom - (ThrottleBottom - ThrottleTop) * (float)Math.Clamp(throttle, 0, 1) - 22, 48, 44);
    internal static Rect2 LeftTarget => new(335, 22, 48, 48);
    internal static Rect2 RightTarget => new(487, 22, 48, 48);
    internal static Rect2 FineTarget => new(550, 33, 82, 26);
    internal const int RealTimeFontSize = 14;
    internal static string RealTimeActionLabel(bool spanish) => spanish ? "Tiempo real" : "Real time";
    internal static Rect2 ClockTarget(int index) => index switch
    {
        0 => new Rect2(680, 78, 54, 44),
        1 => new Rect2(743, 78, 84, 44),
        _ => new Rect2(836, 78, 54, 44),
    };

    private static readonly Color Ink = new("#f0f7fe");
    private static readonly Color Muted = new("#9fb3c5");
    private static readonly Color Panel = new("#101b28");
    private static readonly Color Surface = new("#182736");
    private static readonly Color Border = new("#3a5368");
    private static readonly Color Accent = new("#6fe2d2");
    private static readonly Color ActionEdge = new("#6a8798");
    private static readonly Color Well = new("#0a1420");
    private static readonly Color EdgeLight = new("#476679");
    private static readonly Color HoverEdge = new("#8cbdb8");
    private static readonly Color RecessPressed = new("#263c4d");
    private static readonly Color PanelShadow = new(0f, 0f, 0f, .34f);
    private static readonly CultureInfo English = CultureInfo.InvariantCulture;
    private static readonly CultureInfo SpanishNumbers = CultureInfo.GetCultureInfo("es-ES");
    private readonly Dictionary<(Color Fill, Color Outline, int Radius), StyleBoxFlat> _skins = new();
    private CultureInfo Numbers => Spanish ? SpanishNumbers : English;

    public override void _Draw()
    {
        DrawPlate(0, 208);
        DrawPlate(220, 430);
        DrawPlate(662, 246);
        DrawThrottle();
        DrawFlight();
        DrawClock();
    }

    private void DrawPlate(float x, float width)
    {
        Box(x + 1, 4, width, DeckHeight, PanelShadow, PanelShadow, 14);
        Box(x, 0, width, DeckHeight, Panel, Border, 14);
        DrawLine(new Vector2(x + 15, 2), new Vector2(x + width - 15, 2), EdgeLight, 1, true);
    }

    private void DrawThrottle()
    {
        Text(18, 25, Spanish ? "EMPUJE" : "THROTTLE", 15, Muted);
        Sep(18, 37, 190, 37);
        double throttle = Math.Clamp(Throttle, 0, 1);
        Text(18, 86, $"{PracticeManualControls.ThrottlePercent(throttle)}", 39, Ink);
        Text(Measure($"{PracticeManualControls.ThrottlePercent(throttle)}", 39) + 22, 85, "%", 18, Accent);

        const float top = ThrottleTop, bottom = ThrottleBottom;
        const int center = 161;
        Box(center - 4, top - 4, 8, bottom - top + 8, Well, ActionEdge, 4);
        for (int i = 0; i <= 4; i++)
        {
            float y = top + (bottom - top) * i / 4f;
            DrawLine(new Vector2(118, y), new Vector2(i is 0 or 4 ? 132 : 126, y), Border, 1, true);
            DrawLine(new Vector2(i is 0 or 4 ? 182 : 189, y), new Vector2(195, y), Border, 1, true);
        }
        Text(92, top + 4, "100", 11, Muted);
        Text(108, bottom + 4, "0", 11, Muted);
        float knob = bottom - (bottom - top) * (float)throttle;
        DrawLine(new Vector2(center, bottom), new Vector2(center, knob), Accent, 2, true);
        bool grabbed = ThrottlePaint == AtlasControlPaint.Pressed;
        if (!grabbed)
            Box(center - 18, knob - 7, 36, 18, Well, Well, 5);
        float face = knob + (grabbed ? 1f : 0f);
        Box(center - 18, face - 9, 36, 18, grabbed ? new Color("#3d6268") : new Color("#253e49"),
            ThrottlePaint == AtlasControlPaint.Hover ? HoverEdge : Accent, 5);
        if (!grabbed)
            DrawLine(new Vector2(center - 12, face - 6), new Vector2(center + 12, face - 6),
                new Color("#61918f"), 1, true);
        for (int i = -1; i <= 1; i++)
            DrawLine(new Vector2(center - 7, face + i * 3), new Vector2(center + 7, face + i * 3), Accent, 1, true);
    }

    private void DrawFlight()
    {
        Text(238, 25, Spanish ? "VUELO" : "FLIGHT", 15, Muted);
        // La silueta no es una brújula fija: gira con la actitud del cuerpo.
        float cx = 435, cy = 46;
        Box(cx - 34, cy - 34, 68, 68, Well, Border, 13);
        Sep(cx, cy - 32, cx, cy - 25);
        Sep(cx, cy + 25, cx, cy + 32);
        Sep(cx - 32, cy, cx - 25, cy);
        Sep(cx + 25, cy, cx + 32, cy);
        var rocket = new Vector2[] { new(0, -20), new(6, -13), new(8, -4), new(8, 8), new(14, 16),
            new(6, 16), new(3, 12), new(-3, 12), new(-6, 16), new(-14, 16), new(-8, 8), new(-8, -4), new(-6, -13), new(0, -20) };
        Vector2 center = new(cx, cy);
        float heading = double.IsFinite(Heading) ? Radians(Heading) : 0;
        for (int i = 0; i < rocket.Length; i++)
            rocket[i] = center + rocket[i].Rotated(heading);
        DrawColoredPolygon(rocket[..^1], new Color("#34525e"));
        DrawPolyline(rocket, Accent, 1.8f, true);
        DrawCircle(center + new Vector2(0, -4).Rotated(heading), 2.8f, Ink, true, -1, true);
        if (MotionOffset is double motion && double.IsFinite(motion))
            DrawBearing(center, heading + Radians(motion), 21, 25, Muted);
        if (PreviewOffset is double offset && double.IsFinite(offset))
            DrawBearing(center, heading + Radians(offset), 27, 33,
                PreviewExpired ? new Color("#a49caf") : new Color("#d0b6ff"));
        TurnButton(LeftTarget.Position.X, LeftTarget.Position.Y, false, LeftPaint);
        TurnButton(RightTarget.Position.X, RightTarget.Position.Y, true, RightPaint);

        Sep(238, 84, 632, 84);
        Sep(435, 94, 435, 121);
        DrawAltitudeIcon(new Vector2(258, 108));
        DrawSpeedIcon(new Vector2(472, 109));
        if (Altitude < 1000) DisplayNumber(282, Altitude, "0", "m");
        else DisplayNumber(282, Altitude / 1000, "0.00", "km");
        DisplayNumber(495, Speed, "0", "m/s");
    }

    private static float Radians(double angle) => (float)Math.IEEERemainder(angle, Math.Tau);

    private void DrawBearing(Vector2 center, float angle, float inner, float outer, Color color)
    {
        Vector2 unit = new(MathF.Sin(angle), -MathF.Cos(angle));
        DrawLine(center + unit * inner, center + unit * outer, color, 2, true);
    }

    private void DisplayNumber(float x, double number, string format, string unit)
    {
        var value = CompactNumber(number, format);
        Text(x, 118, value, 27, Ink);
        Text(x + Measure(value, 27) + 7, 117, unit, 14, Muted);
    }

    private void DrawAltitudeIcon(Vector2 p)
    {
        DrawLine(p + new Vector2(-11, 10), p + new Vector2(11, 10), Muted, 1.5f, true);
        DrawLine(p + new Vector2(0, -10), p + new Vector2(0, 4), Accent, 1.5f, true);
        DrawPolyline(new[] { p + new Vector2(-5, -5), p + new Vector2(0, -10), p + new Vector2(5, -5) }, Accent, 1.6f, true);
        DrawPolyline(new[] { p + new Vector2(-4, 0), p + new Vector2(0, 4), p + new Vector2(4, 0) }, Accent, 1.6f, true);
    }

    private void DrawSpeedIcon(Vector2 p)
    {
        DrawArc(p, 11, Mathf.Pi, Mathf.Tau, 22, Muted, 1.6f, true);
        DrawLine(p + new Vector2(-11, 3), p + new Vector2(11, 3), Muted, 1.5f, true);
        DrawLine(p, p + new Vector2(5, -7), Accent, 1.7f, true);
        DrawCircle(p, 2, Accent, true, -1, true);
    }

    private void TurnButton(float x, float y, bool right, AtlasControlPaint paint)
    {
        float offset = DrawActionFace(new Rect2(x, y, 48, 48), paint);
        float dx = right ? 1 : -1;
        var center = new Vector2(x + 24, y + 24 + offset);
        var points = new Vector2[23];
        for (int i = 0; i < points.Length; i++)
        {
            float angle = 2.6f + 3.27f * i / (points.Length - 1);
            points[i] = center + new Vector2(dx * MathF.Cos(angle), MathF.Sin(angle)) * 10;
        }
        DrawPolyline(points, Ink, 2, true);
        Vector2 head = points[^1];
        Vector2 tangent = (head - points[^2]).Normalized();
        Vector2 normal = new(-tangent.Y, tangent.X);
        DrawPolyline(new[] { head - tangent * 6 + normal * 4, head,
            head - tangent * 6 - normal * 4 }, Ink, 2, true);
    }

    private void DrawClock()
    {
        Text(680, 25, Spanish ? "TIEMPO DE VUELO" : "FLIGHT TIME", 15, Muted);
        if (ClockLocked || RequestedTier != AppliedTier)
        {
            string note = ClockLocked ? (Spanish ? "PILOTO" : "PILOT") : (Spanish ? "LÍMITE" : "LIMIT");
            Text(890 - Measure(note, 11), 25, note, 11, Muted);
        }
        Box(674, 32, 222, 29, Well, Well, 6);
        Text(680, 55, FormatElapsed(Elapsed), 24, Ink);
        string rate = "×" + CompactNumber(Rate, "0.#");
        Text(890 - Measure(rate, 20), 54, rate, 20, Accent);
        int n = Math.Clamp(Tiers, 1, 16);
        const float pitch = 13;
        float start = 785 - ((n - 1) * pitch + 8) / 2;
        for (int i = 0; i < n; i++)
            DrawRect(new Rect2(start + i * pitch, 67, 8, 2), i <= AppliedTier ? Accent : i <= RequestedTier ? Muted : Border);
        ClockButton(0, "−", ClockDownPaint);
        ClockButton(1, RealTimeActionLabel(Spanish), ClockRealTimePaint);
        ClockButton(2, "+", ClockUpPaint);
    }

    private string CompactNumber(double value, string format) => double.IsFinite(value)
        ? value.ToString(Math.Abs(value) >= 100000 ? "0.#E+0" : format, Numbers)
        : "—";

    // Una partida importada admite tiempos finitos mayores que TimeSpan.
    // El reloj no debe fallar ni cubrir el multiplicador en esos casos.
    private string FormatElapsed(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0)
            return "—";
        if (seconds >= 360_000)
            return CompactNumber(seconds / 86400, "0.#") + " d";
        var elapsed = TimeSpan.FromSeconds(seconds);
        return $"{(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
    }

    private void ClockButton(int index, string text, AtlasControlPaint paint)
    {
        Rect2 r = ClockTarget(index);
        float offset = DrawActionFace(r, paint);
        int size = index == 1 ? RealTimeFontSize : 20;
        Text(r.Position.X + (r.Size.X - Measure(text, size)) / 2,
            r.Position.Y + (index == 1 ? 27 : 29) + offset,
            text, size, paint == AtlasControlPaint.Disabled ? Muted : index == 1 ? Accent : Ink);
    }

    private float DrawActionFace(Rect2 r, AtlasControlPaint paint)
    {
        float x = r.Position.X, y = r.Position.Y, w = r.Size.X, h = r.Size.Y;
        float offset = paint == AtlasControlPaint.Pressed ? 2 : 0;
        if (paint is AtlasControlPaint.Idle or AtlasControlPaint.Hover)
            Box(x, y + 2, w, h, Well, Well, 9);
        Color border = paint is AtlasControlPaint.Hover or AtlasControlPaint.Pressed ? HoverEdge
            : paint == AtlasControlPaint.Disabled ? Border : ActionEdge;
        Color fill = paint == AtlasControlPaint.Disabled ? Panel
            : paint == AtlasControlPaint.Pressed ? RecessPressed : Surface;
        Box(x, y + offset, w, h, fill, border, 9);
        if (paint is AtlasControlPaint.Idle or AtlasControlPaint.Hover)
            DrawLine(new Vector2(x + 8, y + 2), new Vector2(x + w - 8, y + 2),
                paint == AtlasControlPaint.Hover ? HoverEdge : EdgeLight, 1, true);
        return offset;
    }

    private void Text(float x, float baseline, string text, int size, Color ink)
    {
        // Rasteriza el texto al tamaño final del framebuffer. Escalar un atlas
        // de glifos de 720p desenfoca los contornos en la captura a 1080p.
        float scale = PixelScale;
        DrawSetTransform(new Vector2(x, baseline), 0, Vector2.One / scale);
        DrawString(ThemeDB.FallbackFont, Vector2.Zero, text,
            HorizontalAlignment.Left, -1, Mathf.RoundToInt(size * scale), ink);
        DrawSetTransform(Vector2.Zero);
    }

    private float Measure(string text, int size) =>
        ThemeDB.FallbackFont.GetStringSize(text, HorizontalAlignment.Left, -1,
            Mathf.RoundToInt(size * PixelScale)).X / PixelScale;
    private void Sep(float x1, float y1, float x2, float y2) =>
        DrawLine(new Vector2(x1, y1), new Vector2(x2, y2), Border, 1, true);
    private void Box(float x, float y, float w, float h, Color fill, Color outline, int radius)
    {
        var key = (fill, outline, radius);
        if (!_skins.TryGetValue(key, out var skin))
        {
            skin = new StyleBoxFlat
            {
                BgColor = fill, BorderColor = outline,
                BorderWidthTop = 1, BorderWidthBottom = 1, BorderWidthLeft = 1, BorderWidthRight = 1,
                CornerRadiusTopLeft = radius, CornerRadiusTopRight = radius,
                CornerRadiusBottomLeft = radius, CornerRadiusBottomRight = radius,
                CornerDetail = 10,
            };
            _skins.Add(key, skin);
        }
        DrawStyleBox(skin, new Rect2(x, y, w, h));
    }
}
