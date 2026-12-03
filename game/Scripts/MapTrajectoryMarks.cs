using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>Marcas de la traza ya dibujada; inspeccionar no manda órdenes al vuelo.</summary>
public partial class MapTrajectoryMarks : Node2D
{
    internal enum Kind { Escape, Encounter }

    internal readonly record struct Mark(Kind Type, CelestialBody From, CelestialBody To, double Time,
        Vector2 Anchor, Rect2 Glyph, Rect2 Label, string Text, Color Accent);

    internal Func<WorldRenderer> Renderer { get; set; } = null!;
    internal Func<bool> Allowed { get; set; } = null!;
    internal Func<IEnumerable<Rect2>> Occupied { get; set; } = null!;
    internal Action<Mark> Inspect { get; set; } = null!;

    private const float AnchorRadius = 9;
    private const float Margin = 5;
    private const int FontSize = 14;
    private const float DragSquared = 36;
    internal static readonly Color Ink = new(0.97f, 0.98f, 1.0f);
    internal static readonly Color Card = new(0.04f, 0.06f, 0.10f);
    internal static readonly Color EscapeColor = new(1f, 0.73f, 0.34f);
    internal static readonly Color EncounterColor = new(0.29f, 0.90f, 1f);
    private static readonly Color Stroke = new(0.015f, 0.022f, 0.035f);
    private readonly List<Mark> _drawn = new();
    private FlightSimulator? _drawFlight;
    private CelestialBody? _drawBody;
    private IReadOnlyList<PredictedSegment>? _drawSource;
    private Vector2 _drawSize;
    private double _drawZoom;
    private Mark? _pressed;
    private Vector2 _down;
    private int _gesture;

    internal IReadOnlyList<Mark> LastDrawn => _drawn;
    internal string LayoutStatus { get; private set; } = "not drawn";
    internal bool TraceLayout { get; set; }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        _drawn.Clear();
        var renderer = Renderer();
        _drawFlight = renderer.Sim;
        _drawBody = _drawFlight?.CurrentBody;
        _drawSource = renderer.Prediction;
        _drawSize = GetViewportRect().Size;
        _drawZoom = renderer.Zoom;
        if (TraceLayout)
            LayoutStatus = $"enabled={Allowed()} orbital={renderer.MapMode} system={renderer.SystemView} mode={_drawFlight?.Mode} segments={_drawSource?.Count ?? 0} body={_drawBody?.CodeName}";
        if (!Allowed() || !renderer.MapMode || renderer.SystemView
            || _drawFlight is not { Mode: FlightMode.Physics or FlightMode.OnRails } flight
            || _drawSource is not { Count: >= 2 } source
            || !ReferenceEquals(source[0].Body, flight.CurrentBody)
            || Math.Abs(source[0].StartTime - flight.Time) > 2.5)
            return;

        Font font = ThemeDB.FallbackFont;
        var viewport = new Rect2(Vector2.Zero, _drawSize).Grow(-8);
        var occupied = Occupied().Where(rect => rect.HasArea()).ToList();
        var bodyNames = renderer.MapLabels.Select(label => label.Rect).ToArray();
        var bodyDiscs = renderer.LastBodyMarkers.ToArray();
        var shipDiscs = renderer.MapMarkers.ToArray();
        var origin = flight.CurrentBody.SolarSystemPosition(flight.Time);

        for (int i = 1; i < source.Count; i++)
        {
            PredictedSegment before = source[i - 1];
            PredictedSegment after = source[i];
            if (!ReferenceEquals(before.NextBody, after.Body) || Math.Abs(before.EndTime - after.StartTime) > 0.1
                || !double.IsFinite(after.StartTime) || after.StartTime <= flight.Time)
                continue;
            CelestialBody from = before.Body;
            CelestialBody to = after.Body;
            Kind kind = Kind.Encounter;
            for (CelestialBody? ancestor = from.Parent; ancestor is not null; ancestor = ancestor.Parent)
            {
                if (!ReferenceEquals(to, ancestor)) continue;
                kind = Kind.Escape;
                break;
            }
            // Idéntico punto al primer punto de DrawPredictedSegment.
            var absolute = to.SolarSystemPosition(after.StartTime) + after.Orbit.PositionAt(after.StartTime);
            var anchor = renderer.MapPointFor(_drawSize, absolute - origin);
            var glyph = Around(anchor, AnchorRadius);
            if (!anchor.IsFinite() || !viewport.Encloses(glyph))
            {
                if (TraceLayout) LayoutStatus += $" {kind} {anchor}:offscreen";
                continue; // no simular una marca en el borde
            }
            if (!Free(glyph))
            {
                if (TraceLayout) LayoutStatus += $" {kind} {anchor}:occupied";
                continue; // no simular una marca debajo de la interfaz
            }

            string words = LabelText(kind, from, to, after.StartTime - flight.Time);
            float textWidth = font.GetStringSize(words, HorizontalAlignment.Left, -1, FontSize).X;
            var size = new Vector2(Mathf.Ceil(textWidth) + 14, Mathf.Ceil(font.GetHeight(FontSize)) + 8);
            Vector2[] offsets =
            {
                new(15, 11), new(15, -size.Y - 11), new(-size.X - 15, 11), new(-size.X - 15, -size.Y - 11),
                new(-size.X * 0.5f, 20), new(-size.X * 0.5f, -size.Y - 20),
            };
            Rect2? label = null;
            foreach (Vector2 offset in offsets)
            {
                var fit = new Rect2(anchor + offset, size);
                if (viewport.Encloses(fit) && Free(fit))
                {
                    label = fit;
                    break;
                }
            }

            // El glifo permanece inspeccionable aunque a este zoom no haya
            // sitio para texto; el HUD conserva el detalle al pulsarlo.
            Color accent = kind == Kind.Escape ? EscapeColor : EncounterColor;
            var mark = new Mark(kind, from, to, after.StartTime, anchor, glyph, label ?? default, words, accent);
            Paint(mark, font);
            _drawn.Add(mark);
            if (TraceLayout) LayoutStatus += $" {kind} {anchor}:drawn/label={mark.Label.HasArea()}";
        }

        bool Free(Rect2 area)
        {
            var padded = area.Grow(Margin);
            if (occupied.Any(rect => padded.Intersects(rect)) || bodyNames.Any(rect => padded.Intersects(rect)))
                return false;
            foreach (var disc in bodyDiscs)
            {
                // Incluye la tolerancia de clic del disco: los objetivos no compiten.
                if (TouchesDisc(padded, disc.Center, disc.Radius + 8))
                    return false;
            }
            foreach (var ship in shipDiscs)
                if (TouchesDisc(padded, ship.Position, ship.Radius + 3))
                    return false;
            return !_drawn.Any(mark => padded.Intersects(mark.Glyph) || mark.Label.HasArea() && padded.Intersects(mark.Label));
        }
    }

    private static Rect2 Around(Vector2 center, float radius)
    {
        var half = new Vector2(radius, radius);
        return new Rect2(center - half, 2 * half);
    }

    private static bool TouchesDisc(Rect2 box, Vector2 center, float radius)
    {
        var closest = new Vector2(Mathf.Clamp(center.X, box.Position.X, box.End.X),
            Mathf.Clamp(center.Y, box.Position.Y, box.End.Y));
        return closest.DistanceSquaredTo(center) <= radius * radius;
    }

    internal static Vector2[] Geometry(Kind kind, Vector2 center) => kind == Kind.Escape
        ? new[] { center + new Vector2(0, -7), center + new Vector2(7, 6), center + new Vector2(-7, 6), center + new Vector2(0, -7) }
        : new[] { center + new Vector2(0, -7), center + new Vector2(7, 0), center + new Vector2(0, 7),
            center + new Vector2(-7, 0), center + new Vector2(0, -7) };

    private void Paint(Mark mark, Font font)
    {
        if (mark.Label.HasArea())
        {
            Vector2 edge = new(Mathf.Clamp(mark.Anchor.X, mark.Label.Position.X, mark.Label.End.X),
                Mathf.Clamp(mark.Anchor.Y, mark.Label.Position.Y, mark.Label.End.Y));
            DrawLine(mark.Anchor, edge, Stroke, 3f, true);
            DrawLine(mark.Anchor, edge, mark.Accent, 1f, true);
            DrawRect(mark.Label, Card);
            DrawRect(mark.Label, mark.Accent, false, 1f);
            DrawString(font, mark.Label.Position + new Vector2(7, 4 + font.GetAscent(FontSize)), mark.Text,
                HorizontalAlignment.Left, -1, FontSize, Ink);
        }
        Vector2[] shape = Geometry(mark.Type, mark.Anchor);
        DrawColoredPolygon(shape.Take(shape.Length - 1).ToArray(), Card);
        DrawPolyline(shape, Stroke, 5f, true);
        DrawPolyline(shape, mark.Accent, 2f, true);
    }

    private static string Word(Kind kind)
        => kind == Kind.Escape ? "Escape" : Localization.Current == Language.English ? "Encounter" : "Encuentro";

    private static string Remaining(double seconds)
    {
        int whole = (int)Math.Ceiling(Math.Clamp(seconds, 0, 1e7));
        return whole >= 3600
            ? $"{whole / 3600} h {(whole / 60) % 60:00} min"
            : whole >= 60 ? $"{whole / 60}:{whole % 60:00}" : $"{whole} s";
    }

    private static string LabelText(Kind kind, CelestialBody from, CelestialBody to, double remaining)
        => $"{Word(kind)} · {from.DisplayName} → {to.DisplayName} · {(Localization.Current == Language.English ? "in" : "en")} {Remaining(remaining)}";

    internal static string InspectionText(Mark mark, double now)
        => LabelText(mark.Type, mark.From, mark.To, mark.Time - now)
            + (Localization.Current == Language.English ? " · predicted, flight time" : " · previsto, reloj de vuelo");

    internal Mark? Hit(Vector2 viewportPoint)
    {
        var renderer = Renderer();
        if (!Allowed() || !renderer.MapMode || renderer.SystemView || _drawSize != GetViewportRect().Size
            || !ReferenceEquals(_drawFlight, renderer.Sim) || !ReferenceEquals(_drawBody, renderer.Sim?.CurrentBody)
            || !ReferenceEquals(_drawSource, renderer.Prediction) || _drawZoom != renderer.Zoom
            || Occupied().Any(rect => rect.HasPoint(viewportPoint)))
            return null;
        Vector2 local = GetGlobalTransformWithCanvas().AffineInverse() * viewportPoint;
        for (int i = _drawn.Count - 1; i >= 0; i--)
            if (_drawn[i].Time > renderer.Sim!.Time && (_drawn[i].Glyph.HasPoint(local) || _drawn[i].Label.HasPoint(local)))
                return _drawn[i];
        return null;
    }

    public override void _Input(InputEvent input)
    {
        switch (input)
        {
            case InputEventMouseMotion motion when _pressed is not null:
                if (motion.Position.DistanceSquaredTo(_down) > DragSquared)
                    _pressed = null;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown or MouseButton.WheelUp
                or MouseButton.WheelLeft or MouseButton.WheelRight }:
                _pressed = null;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }:
                _pressed = null;
                _gesture++;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left }:
                int gesture = _gesture;
                Callable.From(() => { if (_gesture == gesture) _pressed = null; }).CallDeferred();
                break;
        }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click
            || click.AltPressed || click.CtrlPressed || click.ShiftPressed || click.MetaPressed)
            return;
        if (click.Pressed)
        {
            _down = click.Position;
            _pressed = Hit(click.Position);
            if (_pressed is not null)
                GetViewport().SetInputAsHandled();
            return;
        }

        var previous = _pressed;
        _pressed = null;
        if (previous is not Mark expected || click.Position.DistanceSquaredTo(_down) > DragSquared
            || Hit(click.Position) is not Mark mark || !ReferenceEquals(expected.From, mark.From)
            || !ReferenceEquals(expected.To, mark.To) || expected.Type != mark.Type || Math.Abs(expected.Time - mark.Time) > 2)
            return;
        Inspect(mark);
        GetViewport().SetInputAsHandled();
    }
}
