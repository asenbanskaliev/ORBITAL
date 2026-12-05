using System;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class WorldRenderer
{
    private FlightSimulator? _launchSiteFlight;
    private double _launchSiteTime;
    private Vec2d _launchSiteOrigin;
    internal bool LaunchSiteVisible { get; private set; }
    internal bool UseLaunchEnvironmentDetail { get; set; } = true;
    private LaunchFootprint _launchFootprint;
    internal LaunchFootprint LaunchDeckFootprint => _launchFootprint;
    internal float LaunchDeckWidthPixels { get; private set; }

    private void ObserveLaunchSite(FlightSimulator sim)
    {
        if (_launchSiteFlight == sim && sim.Time >= _launchSiteTime) return;
        _launchSiteFlight = null;
        if (sim.CurrentBody.CodeName != "Earth" || sim.Time > 3 || sim.AirDensity <= 0
            || sim.Altitude > 18 || sim.World.IsWaterAt(sim.CurrentBody, MathUtil.PositiveAngle(sim.RigidBody.Position.AngleRadians)))
            return;
        Vec2d radial = sim.RigidBody.Position.Normalized;
        _launchSiteTime = sim.Time;
        _launchSiteOrigin = radial * sim.World.SurfaceRadiusAt(sim.CurrentBody, MathUtil.PositiveAngle(radial.AngleRadians));
        _launchFootprint = MeasureLaunchFootprint(sim.Vessel, sim.RigidBody.Angle, radial);
        _launchSiteFlight = sim;
    }

    private bool DrawLaunchSky(Vector2 size)
    {
        if (_launchSiteFlight != Sim || Sim.CurrentBody.CodeName != "Earth" || Sim.Altitude > 100 || Sim.Time - _launchSiteTime > 30)
            return false;
        float coverage = 1 - Mathf.SmoothStep(38, 100, (float)Sim.Altitude);
        if (coverage < 1) DrawStars(size);
        var zenith = new Color(.082f, .142f, .228f);
        var horizon = new Color(.24f, .34f, .44f);
        // Franja de horizonte acotada al punto de partida; fuera del despegue
        // se conserva bit a bit el cielo normal, incluso en la Luna.
        for (int i = 0; i < 16; i++)
        {
            float t = (i + .5f) / 16;
            Color color = zenith.Lerp(horizon, Mathf.Pow(t, 1.55f));
            DrawRect(new Rect2(0, i * size.Y / 16, size.X, size.Y / 16 + 1),
                new Color(color.R, color.G, color.B, coverage));
        }
        return true;
    }

    private void DrawLaunchPlatform(Vec2d reference, Vector2 center, double scale)
    {
        LaunchSiteVisible = false;
        LaunchDeckWidthPixels = 0;
        if (_launchSiteFlight != Sim || Sim.CurrentBody.CodeName != "Earth" || scale < 3 || Sim.Altitude > 120)
            return;
        double period = Sim.CurrentBody.RotationPeriod;
        Vec2d site = _launchSiteOrigin.Rotate(period == 0 ? 0 : (Sim.Time - _launchSiteTime) * Math.Tau / period);
        double offset = reference.AngleRadians;
        double siteAngle = site.AngleRadians;
        double deckAngle = siteAngle + (UseLaunchEnvironmentDetail ? _launchFootprint.Center / site.Magnitude : 0);
        // Solo se desplaza el basamento pintado respecto del centro de masa
        // para cubrir un montaje asimétrico; el terreno no cambia.
        Vec2d board = Vec2d.FromAngle(deckAngle,
            Sim.World.SurfaceRadiusAt(Sim.CurrentBody, MathUtil.PositiveAngle(deckAngle)));
        Vector2 pad = ToScreen(board, reference, center, scale, offset);
        Vector2 up = (ToScreen(board + board.Normalized, reference, center, scale, offset) - pad).Normalized();
        if (up == Vector2.Zero) return;
        double desiredHalf = UseLaunchEnvironmentDetail
            ? scale * _launchFootprint.DeckWidth * .5
            : Mathf.Clamp((float)scale * 12.5f, 65, 245);
        if (!double.IsFinite(desiredHalf) || desiredHalf >= float.MaxValue / 16) return;
        float half = (float)desiredHalf;
        LaunchDeckWidthPixels = 2 * half;
        float depth = Mathf.Clamp((float)scale * .26f, 4, 12);
        var screen = GetViewportRect().Size;
        if (pad.X + half < 0 || pad.X - half > screen.X || pad.Y < 0 || pad.Y > screen.Y + depth)
            return;
        LaunchSiteVisible = true;
        if (UseLaunchEnvironmentDetail)
        {
            Vec2d sun = LaunchSiteSun(Sim, deckAngle);
            float daylight = Mathf.SmoothStep(-.16f, .34f, (float)sun.X);
            float glow = 0;
            float glowX = 0;
            if (UseLaunchSoilLayers && Sim.AirDensity > 0 && Sim.Altitude is >= 0 and < 26)
            {
                bool reachable = Sim.Vessel.HasReachableFuel;
                foreach (var part in Sim.Vessel.Parts)
                    if (part.Definition.Thrust > 0)
                        glow = Mathf.Max(glow, (float)Math.Clamp(
                            VisiblePower(Sim, part, reachable) / part.Definition.Thrust, 0, 1));
                Vec2d axis = Vec2d.FromAngle(Sim.RigidBody.Angle + Math.PI / 2 - deckAngle);
                glow *= (1 - Mathf.SmoothStep(4, 26, (float)Sim.Altitude)) * Mathf.SmoothStep(.6f, .98f, (float)axis.X);
                glowX = (float)((Sim.RigidBody.Position - board).Rotate(-deckAngle).Y * scale -
                    axis.Y * (Sim.Altitude + 1) * scale);
            }
            DrawLaunchGroundArtwork(reference, center, scale, site, screen, daylight);
            DrawDetailedLaunchDeck(pad, up.Angle() + Mathf.Pi * .5f, half, depth, screen,
                (float)sun.Y, daylight, glow, glowX);
            return;
        }
        DrawSetTransform(pad, up.Angle() + Mathf.Pi * .5f);
        // Concreto, juntas y marcas pintadas: solo dibujo. El suelo y su
        // colisión siguen saliendo del terreno de la escena, sin añadir piezas.
        DrawColoredPolygon(new[]
        {
            new Vector2(-half, 0), new Vector2(half, 0), new Vector2(half*.87f, depth*2.7f),
            new Vector2(-half*.87f, depth*2.7f),
        }, new Color(.135f, .151f, .166f));
        DrawRect(new Rect2(-half, -depth * .55f, half * 2, depth), new Color(.38f, .42f, .44f));
        DrawLine(new Vector2(-half, -depth * .54f), new Vector2(half, -depth * .54f),
            new Color(.68f, .72f, .75f), 1.5f, true);
        for (int i = -4; i <= 4; i++)
        {
            float x = i * .205f * half;
            if (i != 0)
                DrawLine(new Vector2(x, depth * .49f), new Vector2(x, depth * 2.25f),
                    new Color(.22f, .25f, .28f), 1.4f, true);
            if (Math.Abs(i) >= 2)
                DrawLine(new Vector2(x - 1, -depth * .49f), new Vector2(x + half * .075f, depth * .17f),
                    new Color(.82f, .65f, .35f), Mathf.Max(depth * .48f, 2), true);
        }
        DrawSetTransform(Vector2.Zero);
    }
    internal static Vec2d LaunchSiteSun(FlightSimulator sim, double radialAngle)
    {
        var world = sim.CurrentBody;
        var star = world;
        while (star.Parent is not null) star = star.Parent;
        if (star == world) return Vec2d.Zero;
        // La misma estrella, tiempo y proyección radial/tangente que usa el cielo.
        return (star.SolarSystemPosition(sim.Time) - world.SolarSystemPosition(sim.Time))
            .Normalized.Rotate(-radialAngle);
    }

    internal double LaunchDeckLift { get; private set; }

    private Vec2d DisplayLaunchDeckLift(FlightSimulator sim)
    {
        Vec2d lift = LaunchSiteVisible ? LaunchVisualLift(sim) : Vec2d.Zero;
        LaunchDeckLift = lift.Magnitude;
        return lift;
    }

    private Vec2d LaunchVisualLift(FlightSimulator sim)
    {
        if (_launchSiteFlight != sim || sim.CurrentBody.CodeName != "Earth"
            || sim.Altitude > 18 || sim.Time - _launchSiteTime > 12)
            return Vec2d.Zero;
        var body = sim.RigidBody;
        Vec2d radial = body.Position.Normalized;
        Vec2d localUp = radial.Rotate(-body.Angle);
        if (localUp.Y < .88) return Vec2d.Zero;
        double lowest = 0;
        foreach (var piece in sim.Vessel.Parts)
        {
            if (!piece.Attached) continue;
            bool turned = piece.Rotation % 2 != 0;
            double width = turned ? piece.Definition.Height : piece.Definition.Width;
            double height = turned ? piece.Definition.Width : piece.Definition.Height;
            var corner = new Vec2d(piece.GridX + (localUp.X < 0 ? width : 0),
                piece.GridY + (localUp.Y < 0 ? height : 0));
            lowest = Math.Min(lowest, Vec2d.Dot(corner - body.LocalCenterOfMass, localUp));
        }

        // Al nacer, el simulador expresa la altura del centro de masa frente
        // al terreno. Ajusta solo el dibujo de la silueta y sus marcas para
        // que no atraviesen el basamento decorativo durante el primer encendido.
        // No toca posición, velocidad, contacto, daño ni telemetría.
        return radial * Math.Clamp(.13 - sim.Altitude - lowest, 0, 18);
    }


    // La cámara contempla la silueta que se pinta, no sólo el centro de masa
    // físico. No altera Zoom: una ampliación manual vuelve a poder recortarla.
    private double FitInitialLaunchView(FlightSimulator sim, Vector2 size, double scale)
    {
        if (_launchSiteFlight != sim || sim.Altitude > 35 || sim.Time - _launchSiteTime > 12
            || sim.Mode == FlightMode.Destroyed)
            return scale;
        var body = sim.RigidBody;
        double radialAngle = body.Position.AngleRadians;
        double relativeAttitude = body.Angle - radialAngle;
        Vec2d lift = LaunchVisualLift(sim).Rotate(-radialAngle);
        double up = 0, down = 0, side = 0;
        foreach (var piece in sim.Vessel.Parts)
        {
            if (!piece.Attached) continue;
            bool turned = piece.Rotation % 2 != 0;
            double width = turned ? piece.Definition.Height : piece.Definition.Width;
            double height = turned ? piece.Definition.Width : piece.Definition.Height;
            for (int corner = 0; corner < 4; ++corner)
            {
                var cell = new Vec2d(piece.GridX + ((corner & 1) != 0 ? width : 0),
                    piece.GridY + ((corner & 2) != 0 ? height : 0));
                var point = (cell - body.LocalCenterOfMass).Rotate(relativeAttitude) + lift;
                up = Math.Max(up, point.X);
                down = Math.Max(down, -point.X);
                side = Math.Max(side, Math.Abs(point.Y));
            }
        }
        double cap = Math.Min(Math.Min(size.Y * .39 / Math.Max(up, 1),
            size.Y * .34 / Math.Max(down, 1)), size.X * .43 / Math.Max(side, 1));
        return Math.Min(scale, cap * Zoom);
    }

    internal readonly record struct LaunchFootprint(double MinBase, double MaxBase)
    {
        public double BaseWidth => MaxBase - MinBase;
        public double Center => MinBase + .5 * BaseWidth;
        public double MarginPerSide => 4 + .68 * BaseWidth;
        public double DeckWidth => BaseWidth + 2 * MarginPerSide;
    }

    internal static LaunchFootprint MeasureLaunchFootprint(Vessel vessel, double attitude, Vec2d radial)
    {
        const double lowerBand = 3.25;
        Vec2d localUp = radial.Rotate(-attitude);
        // El +X local de pantalla corresponde al tangente de la proyección consistente
        // con ToScreen. El centro medido no es el centro de masa.
        Vec2d localRight = Vec2d.FromAngle(radial.AngleRadians + Math.PI / 2 - attitude);
        var bounds = new System.Collections.Generic.List<(double Low, double Min, double Max)>();
        double lowest = double.PositiveInfinity;
        foreach (var piece in vessel.Parts)
        {
            if (!piece.Attached) continue;
            var rect = GridRect.Of(piece);
            Vec2d com = vessel.CenterOfMass;
            var lowCorner = new Vec2d(localUp.X < 0 ? rect.MaxX : rect.MinX,
                localUp.Y < 0 ? rect.MaxY : rect.MinY) - com;
            var leftCorner = new Vec2d(localRight.X < 0 ? rect.MaxX : rect.MinX,
                localRight.Y < 0 ? rect.MaxY : rect.MinY) - com;
            var rightCorner = new Vec2d(localRight.X < 0 ? rect.MinX : rect.MaxX,
                localRight.Y < 0 ? rect.MinY : rect.MaxY) - com;
            double low = Vec2d.Dot(lowCorner, localUp);
            double min = Vec2d.Dot(leftCorner, localRight);
            double max = Vec2d.Dot(rightCorner, localRight);
            if (!double.IsFinite(low) || !double.IsFinite(min) || !double.IsFinite(max)) continue;
            bounds.Add((low, min, max));
            lowest = Math.Min(lowest, low);
        }

        double minBase = double.PositiveInfinity, maxBase = double.NegativeInfinity;
        foreach (var boundsOfPiece in bounds)
        {
            // Solo la franja baja: un apéndice alto o una cápsula no redefinen
            // la huella de las toberas, las patas rígidas o los propulsores bajos.
            if (boundsOfPiece.Low > lowest + lowerBand) continue;
            minBase = Math.Min(minBase, boundsOfPiece.Min);
            maxBase = Math.Max(maxBase, boundsOfPiece.Max);
        }
        return maxBase > minBase ? new LaunchFootprint(minBase, maxBase) : new LaunchFootprint(-.5, .5);
    }

}
