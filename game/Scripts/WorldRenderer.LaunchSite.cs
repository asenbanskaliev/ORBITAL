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
    internal bool UseLaunchSiteArtwork { get; set; } = true;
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

    private void DrawLaunchPlatform(Vec2d reference, Vector2 center, double scale)
    {
        LaunchSiteVisible = false;
        LaunchDeckWidthPixels = 0;
        if (!UseLaunchSiteArtwork || _launchSiteFlight != Sim || Sim.CurrentBody.CodeName != "Earth" || scale < 3 || Sim.Altitude > 120)
            return;
        double period = Sim.CurrentBody.RotationPeriod;
        Vec2d site = _launchSiteOrigin.Rotate(period == 0 ? 0 : (Sim.Time - _launchSiteTime) * Math.Tau / period);
        double offset = reference.AngleRadians;
        double siteAngle = site.AngleRadians;
        double deckAngle = siteAngle + _launchFootprint.Center / site.Magnitude;
        // Solo se desplaza el basamento pintado respecto del centro de masa
        // para cubrir un montaje asimétrico; el terreno no cambia.
        Vec2d board = Vec2d.FromAngle(deckAngle,
            Sim.World.SurfaceRadiusAt(Sim.CurrentBody, MathUtil.PositiveAngle(deckAngle)));
        Vector2 pad = ToScreen(board, reference, center, scale, offset);
        Vector2 up = (ToScreen(board + board.Normalized, reference, center, scale, offset) - pad).Normalized();
        if (up == Vector2.Zero) return;
        double desiredHalf = scale * _launchFootprint.DeckWidth * .5;
        if (!double.IsFinite(desiredHalf) || desiredHalf >= float.MaxValue / 16) return;
        float half = (float)desiredHalf;
        LaunchDeckWidthPixels = 2 * half;
        float depth = Mathf.Clamp((float)scale * .26f, 4, 12);
        var screen = GetViewportRect().Size;
        if (pad.X + half < 0 || pad.X - half > screen.X || pad.Y < 0 || pad.Y > screen.Y + depth)
            return;
        if (Sim.World.IsWaterAt(Sim.CurrentBody, MathUtil.PositiveAngle(deckAngle))) return;
        LaunchSiteVisible = true;
        Vec2d sun = LaunchSiteSun(Sim, deckAngle);
        float daylight = Mathf.SmoothStep(-.16f, .34f, (float)sun.X);
        DrawLaunchGroundArtwork(reference, center, scale, site, screen, daylight);
        // Su borde superior toca el suelo físico. No trasladar casco/cámara
        // para simular una plataforma que no forma parte de la colisión.
        float top = Mathf.Clamp(depth * 1.33f, 6, 18);
        DrawDetailedLaunchDeck(pad - up * top, up.Angle() + Mathf.Pi * .5f,
            half, depth, screen, (float)sun.Y, daylight);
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
