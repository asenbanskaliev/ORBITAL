using System;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

// Sólo posiciones y predicción del simulador. La carta JPL nunca invoca este dibujo.
public partial class WorldRenderer
{
    private static readonly Color SystemFlightNose = new(1f, .75f, .36f);
    private static readonly Color SystemFlightVelocity = new(.43f, .84f, 1f);
    private static readonly Color SystemFlightCurve = new(.7f, .81f, .97f, .74f);
    private static readonly Color SystemFlightEncounter = new(.62f, 1f, .67f);
    private int _systemFlightRoutes;
    private Vector2? _systemFlightEncounterPoint;
    private (CelestialBody Body, double Time)? _systemFlightEncounter;
    internal (int Routes, bool MarkedEncounter, bool Arrows) LastSystemFlightOverlay { get; private set; }
    internal (Vector2 Nose, Vector2 Motion)? LastSystemFlightDirections { get; private set; }

    private void PaintSystemFlightRoute(Vector2 size, Vector2 center, SystemMapFrame frame,
        (double Edge, double Knee, float Radius)? overview)
    {
        LastSystemFlightOverlay = default;
        LastSystemFlightDirections = null;
        _systemFlightRoutes = 0;
        _systemFlightEncounterPoint = null;
        _systemFlightEncounter = null;
        if (!SystemExplorerEnabled || SystemReferenceChartActive || Prediction is not { Count: > 0 } segments
            || Sim.Mode is not (FlightMode.Physics or FlightMode.OnRails)
            || Sim.CurrentBody.IsInsideAtmosphere(Sim.RigidBody.Position)
            || segments[0].Body != Sim.CurrentBody || segments[0].StartTime > frame.Time)
            return;

        double maxRadius = IsInnerSystemFocus(frame.Focus) && overview is { } inner ? inner.Edge : double.PositiveInfinity;
        var safeBounds = new Rect2(Vector2.Zero, size).Grow(8);
        Vector2? Point(Vec2d position)
        {
            if (!(position.Magnitude <= maxRadius)) return null;
            var point = ProjectSystem(position, center, frame, overview);
            return point.IsFinite() ? point : null;
        }

        foreach (var segment in segments)
        {
            if (!SystemFlightPath.TrySlice(segment, frame.Time, out var slice)) continue;
            // Refinar según la curvatura proyectada y recortar cada cuerda
            // al viewport. El trazo mantiene el tamaño de guiones en píxeles.
            Vec2d? last = null;
            double phase = 0;
            bool lineDrawn = false;
            MapCurveSampler.Draw(slice.Start, slice.End,
                t => Point(SystemFlightPath.PositionInFocus(slice, frame.Focus, t)) is { } pixel
                    ? new Vec2d(pixel.X, pixel.Y) : null,
                new Vec2d(safeBounds.Position.X, safeBounds.Position.Y),
                new Vec2d(safeBounds.End.X, safeBounds.End.Y),
                (a, b) =>
                {
                    if (last is not { } previous || (a - previous).Magnitude > .5) phase = 0;
                    last = b;
                    double length = (b - a).Magnitude;
                    if (!(length > 1e-5)) return;
                    const double dash = 8, period = 13;
                    for (double offset = 0; offset < length - 1e-5;)
                    {
                        bool visible = phase < dash;
                        double step = Math.Min(length - offset, (visible ? dash : period) - phase);
                        if (!(step > 1e-8)) { phase = visible ? dash : 0; continue; }
                        if (visible)
                        {
                            Vec2d p = a + (b - a) * (offset / length);
                            Vec2d q = a + (b - a) * ((offset + step) / length);
                            DrawLine(new Vector2((float)p.X, (float)p.Y), new Vector2((float)q.X, (float)q.Y),
                                SystemFlightCurve, 1.5f, true);
                            lineDrawn = true;
                        }
                        phase += step;
                        if (phase >= period - 1e-8) phase = 0;
                        offset += step;
                    }
                });
            if (lineDrawn) _systemFlightRoutes++;
            if (_systemFlightEncounter is null && SystemFlightPath.NextInfluence(slice) is { } encounter)
            {
                _systemFlightEncounter = encounter;
                var marker = Point(SystemFlightPath.PositionInFocus(slice, frame.Focus, encounter.Time));
                _systemFlightEncounterPoint = marker is { } p && safeBounds.HasPoint(p) ? p : null;
            }
        }
        LastSystemFlightOverlay = (_systemFlightRoutes, false, false);
    }

    private void PaintSystemFlightVectors(Vector2 size, Vector2 center, SystemMapFrame frame,
        (double Edge, double Knee, float Radius)? overview, Vec2d relative, Vector2 shipPoint)
    {
        bool onScreen = shipPoint.IsFinite() && new Rect2(Vector2.Zero, size).Grow(-4).HasPoint(shipPoint);
        bool hasArrows = false;
        if (onScreen && Sim.Mode != FlightMode.Destroyed)
        {
            double step = Math.Max(1, Math.Max(relative.Magnitude * .001, frame.FarthestRadius * 1e-5));
            Vector2 Direction(Vec2d axis)
                => (ProjectSystem(relative + axis.Normalized * step, center, frame, overview) - shipPoint).Normalized();
            double angle = Sim.RigidBody.Angle;
            var nose = Direction(Vec2d.FromAngle(angle + Math.PI / 2));
            Vec2d flightVelocity = SystemFlightPath.VelocityInFocus(Sim.CurrentBody, frame.Focus, Sim.RigidBody.Velocity, frame.Time);
            var drift = flightVelocity.Magnitude >= .001 ? Direction(flightVelocity) : Vector2.Zero;
            LastSystemFlightDirections = (nose, drift);
            if (nose.LengthSquared() > .5f)
            {
                var side = new Vector2(-nose.Y, nose.X);
                Vector2[] hull = { shipPoint + nose * 7, shipPoint - nose * 5 + side * 4,
                    shipPoint - nose * 3, shipPoint - nose * 5 - side * 4 };
                DrawColoredPolygon(hull, new Color(.86f, .94f, 1f));
                DrawPolyline(new[] { hull[0], hull[1], hull[2], hull[3], hull[0] },
                    new Color(.05f, .11f, .18f), 1.4f, true);
            }
            if (drift.LengthSquared() > .5f) PaintVector(shipPoint, drift, 42, SystemFlightVelocity, false);
            if (nose.LengthSquared() > .5f)
            {
                PaintVector(shipPoint, nose, 25, SystemFlightNose, true);
                hasArrows = true;
            }
        }
        if (_systemFlightEncounterPoint is { } point)
        {
            DrawArc(point, 6, 0, Mathf.Tau, 20, new Color(.026f, .075f, .051f), 4, true);
            DrawArc(point, 6, 0, Mathf.Tau, 20, SystemFlightEncounter, 2, true);
        }
        LastSystemFlightOverlay = (_systemFlightRoutes, _systemFlightEncounterPoint.HasValue, hasArrows);

        if (!hasArrows && _systemFlightRoutes == 0 && _systemFlightEncounter is null) return;
        bool es = Localization.Current != Language.English;
        Vector2 key = new(16, 188);
        DrawRect(new Rect2(key - new Vector2(6, 12), new Vector2(246, _systemFlightEncounter.HasValue ? 79 : 64)), new Color(.018f, .031f, .057f, .87f));
        Label(es ? "Morro" : "Nose", 0, SystemFlightNose);
        Label(es ? "Movimiento (respecto al foco)" : "Motion (relative to focus)", 15, SystemFlightVelocity);
        Label(es ? "Trayectoria prevista, sin empuje" : "Predicted path, no thrust", 30, SystemFlightCurve);
        Label((es ? "Influencia actual: " : "Current influence: ") + LocalizedBodyName(Sim.CurrentBody), 45, new Color(.86f, .9f, .96f));
        if (_systemFlightEncounter is { } e)
            Label((es ? "Influencia prevista: " : "Influence predicted: ") + LocalizedBodyName(e.Body), 60, SystemFlightEncounter);

        void Label(string value, int dy, Color color)
        {
            var p = key + Vector2.Down * dy;
            DrawLine(p + Vector2.Down * 2, p + new Vector2(12, 2), color, 2, true);
            DrawString(MapLabelFont, p + new Vector2(17, 6), value, HorizontalAlignment.Left, -1, 12, color);
        }
    }

    private void PaintVector(Vector2 origin, Vector2 direction, float length, Color color, bool solid)
    {
        Vector2 tip = origin + direction * length;
        Vector2 side = new(-direction.Y, direction.X);
        Vector2 left = tip - direction * 7 + side * 4;
        Vector2 right = tip - direction * 7 - side * 4;
        DrawLine(origin + direction * 5, tip, color, solid ? 2 : 1.4f, true);
        if (solid)
            DrawColoredPolygon(new[] { tip, left, right }, color);
        else
        {
            DrawLine(left, tip, color, 1.5f, true);
            DrawLine(tip, right, color, 1.5f, true);
        }
    }
}
