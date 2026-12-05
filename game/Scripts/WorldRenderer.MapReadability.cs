using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Ors.Core.Text;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool ReadableOrbitalMap { get; set; }
    internal bool ShowOrbitalApsides { get; set; }
    internal Action<List<Rect2>>? MapLabelReservations { get; set; }
    private readonly List<Rect2> _mapLabelReservations = new();
    internal static readonly Color MapFocusColor = new(1f, 0.61f, 0.28f);
    internal Vector2? FocusedMapVelocityDirection { get; private set; }
    internal static Color MapCurrentTraceInk => OrbitColor;
    internal static readonly Color MapManeuverTraceInk = new(1f, 0.63f, 0.34f);
    internal static Color MapTransferTraceInk => TransferColor;
    internal static readonly Color MapForecastTraceInk = new(0.55f, 0.78f, 1f, 0.60f);
    internal const float FocusMarkerRadius = 12f;
    internal static readonly Color ApoapsisInk = new(0.50f, 0.81f, 1f);
    internal static readonly Color PeriapsisInk = new(0.47f, 0.98f, 0.64f);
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

    internal static Vector2? MapNavigationHeading(Vector2 velocityInMap)
    {
        float length = velocityInMap.Length();
        return velocityInMap.IsFinite() && float.IsFinite(length) && length > .1f
            ? velocityInMap / length : null;
    }

    private void DrawFocusedMapVessel(Vector2 point, Vector2 velocityInMap)
    {
        var direction = MapNavigationHeading(velocityInMap);
        FocusedMapVelocityDirection = direction;
        var halo = new Color(MapFocusColor.R, MapFocusColor.G, MapFocusColor.B, .40f);
        DrawArc(point, FocusMarkerRadius - .75f, 0, Mathf.Tau, 40, halo, 1.15f, true);
        Color center = new(1f, .95f, .85f);
        if (direction is not { } movement)
        {
            // Si no hay vector legible, un punto centrado no sugiere un rumbo.
            DrawCircle(point, 4f, FocusOutline, antialiased: true);
            DrawCircle(point, 2.3f, center, antialiased: true);
            return;
        }

        // Apunta al movimiento proyectado respecto al cuerpo actual, no al morro.
        Vector2 normal = new(-movement.Y, movement.X);
        Vector2 At(float along, float side) => point + movement * along + normal * side;
        DrawColoredPolygon(new[] { At(10, 0), At(-8.5f, 7.25f), At(-5.3f, 0), At(-8.5f, -7.25f) }, FocusOutline);
        DrawColoredPolygon(new[] { At(8.45f, 0), At(-6.9f, 5.85f), At(-4.2f, 0), At(-6.9f, -5.85f) }, MapFocusColor);
        DrawColoredPolygon(new[] { At(4.5f, 0), At(-3.2f, 2.15f), At(-2.3f, 0), At(-3.2f, -2.15f) }, center);
    }

    private void DrawMapNodeReticle(Vector2 center)
    {
        const float radius = 5.75f;
        Vector2[] diamond =
        {
            center + new Vector2(0, -radius), center + new Vector2(radius, 0),
            center + new Vector2(0, radius), center + new Vector2(-radius, 0),
            center + new Vector2(0, -radius),
        };
        DrawPolyline(diamond, FocusOutline, 3f, true);
        DrawPolyline(diamond, MapManeuverTraceInk, 1.4f, true);

        // Una retícula hueca no se confunde con la flecha llena de la nave.
        DrawLine(center + new Vector2(-1.6f, 0), center + new Vector2(1.6f, 0), MapManeuverTraceInk, 1f, true);
        DrawLine(center + new Vector2(0, -1.6f), center + new Vector2(0, 1.6f), MapManeuverTraceInk, 1f, true);
    }

    internal readonly record struct WarpTransition(Vec2d Position, double Time);

    // Predicción geométrica, no promesa de vuelo libre: empuje, encuentros y
    // otras naves pueden obligar a abandonar rieles antes.
    internal static WarpTransition? PredictWarpTransition(
        ConicOrbit? orbit, CelestialBody body, double now, double horizon)
    {
        if (orbit is null || !double.IsFinite(now) || !(horizon > now)) return null;
        double radius = body.TimewarpRadiusDescend;
        if (orbit.PositionAt(now).Magnitude <= radius) return null;
        double time = RailsRadialBoundary.FirstDescendingCrossing(orbit, radius, now, horizon);
        if (!double.IsFinite(time)) return null;
        return new WarpTransition(orbit.PositionAt(time), time);
    }

    private WarpTransition? CurrentWarpTransition()
    {
        if (!ReadableOrbitalMap || Sim.Mode is not (FlightMode.Physics or FlightMode.OnRails)
            || Sim.CurrentOrbit is not { } orbit) return null;
        double horizon = orbit.IsClosed ? Sim.Time + orbit.Period : orbit.PeriapsisPassageTime;
        if (Prediction is { Count: > 0 } && Prediction[0].Body == Sim.CurrentBody
            && Prediction[0].NextBody is not null && Prediction[0].EndTime > Sim.Time)
            horizon = Math.Min(horizon, Prediction[0].EndTime);
        return PredictWarpTransition(orbit, Sim.CurrentBody, Sim.Time, horizon);
    }

    private static readonly Color WarpTransitionInk = new(1f, .8f, .4f);

    private void AddWarpTransitionLabel(MapDisc disc, Vector2 size)
    {
        if (CurrentWarpTransition() is not { } point) return;
        Vector2 pixel = MapPoint(disc, point.Position);
        if (new Rect2(Vector2.Zero, size).Grow(-8).HasPoint(pixel))
            AddMapLabel(Localization.Current == Language.English ? "Physics ahead (est.)" : "Física prevista",
                pixel + new Vector2(8, 0), size, WarpTransitionInk);
    }

    private void DrawWarpTransition(MapDisc disc, Vector2 size)
    {
        if (CurrentWarpTransition() is not { } point) return;
        Vector2 pixel = MapPoint(disc, point.Position);
        if (!new Rect2(Vector2.Zero, size).Grow(-8).HasPoint(pixel)) return;
        DrawArc(pixel, 6, 0, Mathf.Tau, 24, WarpTransitionInk, 1.5f, true);
        DrawLine(pixel + new Vector2(0, -3), pixel + new Vector2(0, 1), WarpTransitionInk, 1.5f, true);
        DrawCircle(pixel + new Vector2(0, 3), 1, WarpTransitionInk);
    }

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

    internal static string ApsisLabel(ApsisReadout point, bool apoapsis, bool preview = false)
    {
        bool es = Localization.Current != Language.English;
        var culture = CultureInfo.GetCultureInfo(es ? "es-ES" : "en-US");
        string altitude = (point.Altitude / 1_000.0).ToString("0.#", culture);
        string prefix = apoapsis ? "Ap" : preview ? (es ? "Pe prev." : "Pe est.") : "Pe";
        return $"{prefix} {altitude} km";
    }

    private static Color ApsisColor(bool apoapsis, bool preview)
        => preview ? MapManeuverTraceInk : apoapsis ? ApoapsisInk : PeriapsisInk;

    private void AddApsisLabel(ApsisReadout point, bool apoapsis, MapDisc disc, Vector2 size, bool preview = false)
    {
        Vector2 pixel = MapPoint(disc, point.Position);
        if (new Rect2(Vector2.Zero, size).Grow(-4).HasPoint(pixel))
            AddMapLabel(ApsisLabel(point, apoapsis, preview), pixel + new Vector2(7, 0), size, ApsisColor(apoapsis, preview));
    }

    private void DrawApsisMark(ApsisReadout point, MapDisc disc, Vector2 size, bool apoapsis, bool preview = false)
    {
        Vector2 pixel = MapPoint(disc, point.Position);
        if (!new Rect2(Vector2.Zero, size).Grow(-4).HasPoint(pixel))
            return;

        Color ink = ApsisColor(apoapsis, preview);
        if (preview)
        {
            // Marca pequeña de lectura del resultado, no otro nodo accionable.
            DrawLine(pixel + new Vector2(0, -3.5f), pixel + new Vector2(0, 3.5f), ink, 1.25f, true);
            DrawLine(pixel + new Vector2(-3.5f, 0), pixel + new Vector2(3.5f, 0), ink, 1.25f, true);
        }
        else if (apoapsis)
            DrawArc(pixel, 3.25f, 0, Mathf.Tau, 12, ink, 1.25f, true);
        else
            DrawRect(new Rect2(pixel - new Vector2(2.75f, 2.75f), new Vector2(5.5f, 5.5f)), ink, false, 1.25f, true);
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
