using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Punto del nuevo vuelo, no una plataforma que siga a la nave ni a las partidas cargadas.
    internal bool HasNewFlightLaunchSite { get; init; }
    private double? _launchSiteAngle;

    // La caja se deriva de las piezas enviadas realmente al dibujo, no de un
    // rectángulo de cámara estimado. Sólo se aplica al tramo visual de salida.
    internal bool TryGetLaunchSilhouette(out Rect2 bounds)
    {
        bounds = default;
        if (!_hasFlightFrame || MapMode || SystemView || !HasNewFlightLaunchSite
            || Sim.CurrentBody.CodeName != "Earth" || Sim.Altitude > 64
            || Sim.Mode is not (FlightMode.Landed or FlightMode.Physics) || _partMarks.Count == 0)
            return false;

        Vector2 start = _partMarks[0].Corners[0];
        bounds = new Rect2(start, Vector2.Zero);
        foreach (PartMark mark in _partMarks)
            foreach (Vector2 corner in mark.Corners)
                bounds = bounds.Expand(corner);
        return bounds.HasArea();
    }

    private static readonly Color PadInk = new("#18252e");
    private static readonly Color PadDeck = new("#344650");
    private static readonly Color PadChalk = new("#dae9df");
    private static readonly Color ExhaustInk = new("#21323a");
    private static readonly Color ExhaustEdge = new("#ffd591");
    private static readonly Color ExhaustCore = new("#fff7dd");

    private void DrawLaunchSite(CelestialBody body, Vec2d ship, Vector2 center, double scale)
    {
        if (!HasNewFlightLaunchSite || body.CodeName != "Earth" || Sim.Altitude > 64)
            return;

        // El inicio tiene un breve asentamiento. Fija el hito en el primer
        // apoyo real, y no lo vuelve a centrar mientras la nave se mueve.
        if (_launchSiteAngle is null && Sim.Mode == FlightMode.Landed && Sim.Time < 10)
            _launchSiteAngle = ship.AngleRadians;
        if (_launchSiteAngle is not double angle)
            return;

        double radius = Sim.World.SurfaceRadiusAt(body, angle);
        Vector2 foot = ToScreen(Vec2d.FromAngle(angle, radius), ship, center, scale, ship.AngleRadians);
        // Una referencia cartográfica: contorno, travesaño y franjas legibles sin color.
        // No agrega un colisionador ni altera el perfil físico del terreno.
        float unit = (float)System.Math.Clamp(scale / 10.0, 0.75, GetViewportRect().Size.Y / 540.0);
        float halfWidth = 79 * unit;
        Rect2 clip = GetViewportRect().Grow(halfWidth + 18 * unit);
        if (!clip.HasPoint(foot))
            return;

        Vector2 P(float x, float y) => foot + new Vector2(x, y) * unit;
        Vector2[] deck = [P(-79, 0), P(79, 0), P(67, 14), P(-67, 14)];
        DrawColoredPolygon(deck, PadDeck);
        DrawPolyline([deck[0], deck[1], deck[2], deck[3], deck[0]], PadInk, 4 * unit, true);
        DrawLine(P(-76, 0), P(76, 0), PadChalk, 1.7f * unit, true);
        foreach (int side in new[] { -1, 1 })
        {
            DrawLine(P(side * 57, 14), P(side * 57, 22), PadInk, 4 * unit, true);
            for (int i = 0; i < 3; i++)
            {
                float x = side * (46 + i * 8);
                DrawLine(P(x, 4), P(x - side * 4, 10), PadChalk, 1.8f * unit, true);
            }
            // Dos escuadras verticales señalan los bordes sin invadir el centro.
            Vector2[] marker = [P(side * 71, 0), P(side * 71, -18), P(side * 60, -18)];
            DrawPolyline(marker, PadInk, 5 * unit, true);
            DrawPolyline(marker, PadChalk, 2 * unit, true);
        }
    }

    private void DrawLaunchExhaust(FlightSimulator simulator, Vec2d reference, Vector2 center, double scale)
    {
        if (simulator.CurrentBody.CodeName != "Earth" || simulator.Mode != FlightMode.Physics
            || simulator.Altitude is < 2 or > 64 || !simulator.Vessel.HasControl)
            return;

        bool fuel = simulator.Vessel.HasReachableFuel;
        var body = simulator.RigidBody;
        double frame = reference.AngleRadians;
        foreach (PartInstance part in simulator.Vessel.Parts)
        {
            if (!part.Attached || !part.IsEngine || !part.EngineOn
                || part.StageIndex != simulator.Vessel.ActiveStageIndex)
                continue;

            double output = part.Definition.SolidFuel
                ? BoosterRules.Thrust(part)
                : fuel ? part.EffectiveThrust(simulator.Throttle) : 0;
            if (!(output > 0) || (!part.Definition.SolidFuel && !(simulator.Throttle > 0)))
                continue;

            double length = part.Rotation % 2 == 0 ? part.Definition.Height : part.Definition.Width;
            Vec2d nozzle = body.LocalPointToWorld(part.LocalCenter - body.LocalCenterOfMass - new Vec2d(0, length * 0.5));
            Vec2d away = Vec2d.FromAngle(body.Angle - part.GimbalAngle - System.Math.PI / 2);
            Vector2 root = ToScreen(nozzle, reference, center, scale, frame);
            Vector2 axis = ToScreen(nozzle + away, reference, center, scale, frame) - root;
            if (axis.LengthSquared() < 4 || !GetViewportRect().Grow(40).HasPoint(root))
                continue;

            Vector2 dir = axis.Normalized();
            Vector2 side = new(-dir.Y, dir.X);
            float reach = System.Math.Clamp((float)(scale * 2.4), 12, 38);
            float spread = reach * 0.18f;
            Vector2 tip = root + dir * reach;
            Vector2 left = root + side * spread;
            Vector2 right = root - side * spread;
            DrawColoredPolygon([left, tip, right], ExhaustEdge);
            DrawPolyline([left, tip, right, left], ExhaustInk, 2, true);
            DrawLine(root + dir * 2, root + dir * reach * 0.72f, ExhaustCore, 2.5f, true);
        }
    }
}
