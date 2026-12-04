using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Text;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool ReadableOrbitalMap { get; set; }
    internal bool ShowOrbitalApsides { get; set; }
    internal Action<List<Rect2>>? MapLabelReservations { get; set; }
    private readonly List<Rect2> _mapLabelReservations = new();
    internal static readonly Color MapFocusColor = new(1f, 0.62f, 0.34f);
    internal static Color MapCurrentTraceInk => OrbitColor;
    internal static Color MapManeuverTraceInk => PlannedColor;
    internal static Color MapTransferTraceInk => TransferColor;
    internal static readonly Color MapForecastTraceInk = new(0.55f, 0.78f, 1f, 0.60f);
    internal const float FocusMarkerRadius = 7f;
    private static readonly Color ApsisInk = new(0.68f, 0.83f, 0.92f, 0.95f);
    private static readonly Color FocusOutline = new(0.09f, 0.07f, 0.10f, 0.98f);
    private static readonly float[] PredictedMapPattern = { 7f, 5f };
    private static readonly float[] PlannedMapPattern = { 11f, 5f, 2f, 5f };

    internal static string ActiveMapLabel(string name)
    {
        string focus = Localization.Current == Language.English ? "Your ship" : "Tu nave";
        return !string.IsNullOrWhiteSpace(name)
            && MapLabelFont?.GetStringSize(name, fontSize: MapLabelFontSize).X is <= 116f
            ? $"{focus} · {name}" : focus;
    }

    private void DrawFocusedMapVessel(Vector2 point)
    {
        // Rombo neutro: no afirma apuntar al morro ni al vector de velocidad.
        // Un borde y un centro claro conservan el foco sin depender del naranja.
        DrawColoredPolygon(Diamond(point, FocusMarkerRadius + 1f), FocusOutline);
        DrawColoredPolygon(Diamond(point, FocusMarkerRadius - 1f), MapFocusColor);
        DrawCircle(point, 1.35f, new Color(1f, 0.94f, 0.84f), antialiased: true);
    }

    private static Vector2[] Diamond(Vector2 center, float radius) => new[]
    {
        center + new Vector2(0, -radius), center + new Vector2(radius, 0),
        center + new Vector2(0, radius), center + new Vector2(-radius, 0),
    };

    internal readonly record struct ApsisReadout(Vec2d Position, double Altitude);
    internal readonly record struct ApsisPair(ApsisReadout Pe, ApsisReadout Ap);

    internal static ApsisPair? MapApsides(ConicOrbit? orbit, double bodyRadius)
    {
        // En una órbita circular no hay dos direcciones de ápside identificables.
        // Al cruzar la superficie no mostramos una órbita como si fuera estable.
        if (orbit is not { IsClosed: true } || orbit.Eccentricity < 1e-4
            || !double.IsFinite(bodyRadius) || bodyRadius <= 0
            || !double.IsFinite(orbit.ArgumentOfPeriapsis)
            || !double.IsFinite(orbit.Periapsis) || !double.IsFinite(orbit.Apoapsis)
            || orbit.Periapsis <= bodyRadius || orbit.Apoapsis < orbit.Periapsis)
            return null;

        var peDirection = Vec2d.FromAngle(orbit.ArgumentOfPeriapsis, 1);
        return new ApsisPair(
            new ApsisReadout(peDirection * orbit.Periapsis, orbit.Periapsis - bodyRadius),
            new ApsisReadout(-peDirection * orbit.Apoapsis, orbit.Apoapsis - bodyRadius));
    }

    internal static string ApsisLabel(ApsisReadout point, bool apoapsis)
    {
        var culture = CultureInfo.GetCultureInfo(Localization.Current == Language.English ? "en-US" : "es-ES");
        string altitude = (point.Altitude / 1_000.0).ToString("0.#", culture);
        return $"{(apoapsis ? "Ap" : "Pe")} {altitude} km";
    }

    private void AddApsisLabel(ApsisReadout point, bool apoapsis, MapDisc disc, Vector2 size)
    {
        Vector2 pixel = MapPoint(disc, point.Position);
        if (new Rect2(Vector2.Zero, size).Grow(-4).HasPoint(pixel))
            AddMapLabel(ApsisLabel(point, apoapsis), pixel + new Vector2(7, 0), size);
    }

    private void DrawApsisMark(ApsisReadout point, MapDisc disc, Vector2 size, bool apoapsis)
    {
        Vector2 pixel = MapPoint(disc, point.Position);
        if (!new Rect2(Vector2.Zero, size).Grow(-4).HasPoint(pixel))
            return;

        if (apoapsis)
            DrawArc(pixel, 3.25f, 0, Mathf.Tau, 12, ApsisInk, 1.25f, true);
        else
            DrawRect(new Rect2(pixel - new Vector2(2.75f, 2.75f), new Vector2(5.5f, 5.5f)), ApsisInk, false, 1.25f, true);
    }

    private void DrawStyledOrbitalTrace(Vector2[] points, Color color, float[] pattern)
    {
        // Fase continua entre muestras, pero se trocea sólo el tramo visible.
        // Las transferencias pueden proyectar segmentos de miles de píxeles.
        Rect2 clip = GetViewportRect().Grow(2f);
        float period = 0;
        foreach (float span in pattern) period += span;
        float phase = 0;
        for (int i = 1; i < points.Length; i++)
        {
            Vector2 start = points[i - 1];
            Vector2 diff = points[i] - start;
            float length = diff.Length();
            if (!float.IsFinite(length) || length < 0.01f) continue;
            Vector2 direction = diff / length;
            float lo = 0, hi = length;
            if (ClipTraceAxis(start.X, direction.X, clip.Position.X, clip.End.X, ref lo, ref hi)
                && ClipTraceAxis(start.Y, direction.Y, clip.Position.Y, clip.End.Y, ref lo, ref hi))
            {
                float offset = (phase + lo % period) % period;
                int index = 0;
                while (index < pattern.Length - 1 && offset >= pattern[index])
                    offset -= pattern[index++];
                for (float visible = 0; visible < hi - lo;)
                {
                    float end = Mathf.Min(hi - lo, visible + pattern[index] - offset);
                    if (end <= visible) break;
                    if ((index & 1) == 0)
                    {
                        Vector2 clipStart = start + direction * lo;
                        DrawLine(clipStart + direction * visible, clipStart + direction * end, color, 1.5f, true);
                    }
                    visible = end;
                    index = (index + 1) % pattern.Length;
                    offset = 0;
                }
            }
            phase = (phase + length % period) % period;
        }
    }

    private static bool ClipTraceAxis(float origin, float direction, float min, float max, ref float lo, ref float hi)
    {
        if (Mathf.Abs(direction) < 1e-6f)
            return origin >= min && origin <= max;

        float a = (min - origin) / direction;
        float b = (max - origin) / direction;
        lo = Mathf.Max(lo, Mathf.Min(a, b));
        hi = Mathf.Min(hi, Mathf.Max(a, b));
        return lo < hi;
    }
}
