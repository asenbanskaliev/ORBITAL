using System;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class WorldRenderer
{
    private FlightSimulator? _launchSiteFlight;
    private double _launchSiteTime;
    private Vec2d _launchSiteOrigin;
    internal bool LaunchSiteVisible { get; private set; }

    private void ObserveLaunchSite(FlightSimulator sim)
    {
        if (_launchSiteFlight == sim && sim.Time >= _launchSiteTime) return;
        _launchSiteFlight = null;
        if (sim.CurrentBody.CodeName != "Earth" || sim.Time > 3 || sim.AirDensity <= 0
            || sim.Altitude > 18 || sim.World.IsWaterAt(sim.CurrentBody, sim.RigidBody.Position.AngleRadians))
            return;
        Vec2d radial = sim.RigidBody.Position.Normalized;
        _launchSiteTime = sim.Time;
        _launchSiteOrigin = radial * sim.World.SurfaceRadiusAt(sim.CurrentBody, radial.AngleRadians);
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
        if (_launchSiteFlight != Sim || Sim.CurrentBody.CodeName != "Earth" || scale < 3 || Sim.Altitude > 120)
            return;
        double period = Sim.CurrentBody.RotationPeriod;
        Vec2d site = _launchSiteOrigin.Rotate(period == 0 ? 0 : (Sim.Time - _launchSiteTime) * Math.Tau / period);
        double offset = reference.AngleRadians;
        Vector2 pad = ToScreen(site, reference, center, scale, offset);
        Vector2 up = (ToScreen(site + site.Normalized, reference, center, scale, offset) - pad).Normalized();
        if (up == Vector2.Zero) return;
        float half = Mathf.Clamp((float)scale * 12.5f, 65, 245);
        float depth = Mathf.Clamp((float)scale * .26f, 4, 12);
        var screen = GetViewportRect().Size;
        if (pad.X + half < 0 || pad.X - half > screen.X || pad.Y < 0 || pad.Y > screen.Y + depth)
            return;
        LaunchSiteVisible = true;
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
}
