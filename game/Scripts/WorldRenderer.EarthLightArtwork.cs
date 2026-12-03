using Godot;
using Ors.Core.Numerics;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Dirección de la lámpara del dibujo, no una efeméride ni el estado de
    // iluminación del mundo. La comparten el paisaje local y el limbo.
    private const double EarthLightAzimuth = 1.18;
    private static readonly Color EarthLightPaper = new("#a5c9d0");
    private static readonly Color EarthOrbitalOcean = new("#285875");
    private static readonly Color EarthOrbitalLand = new("#365969");
    private static readonly Color EarthLimbOuter = new("#23384c");
    private static readonly Color EarthLimbMiddle = new("#466f8a");
    private static readonly Color EarthLimbInner = new("#6396b0");

    private static float EarthIllustrativeLight(double angle)
        => (float)(0.5 + 0.5 * System.Math.Cos(angle - EarthLightAzimuth));

    private bool TryDrawEarthLimb(CelestialBody body, Vec2d ship, Vector2 center, double scale,
        SurfaceProfile profile, Vector2[] surface)
    {
        if (body.CodeName != "Earth" || Sim.Altitude < body.Radius * 0.15
            || Sim.Altitude > body.Radius * 1.05
            || surface[surface.Length / 2].Y > GetViewportRect().Size.Y + 12)
            return false;

        // El brillo usa el borde visual existente (suelo o mar), sin dar a
        // su espesor de pantalla significado de altitud o densidad.
        int count = System.Math.Min(profile.Angles.Count, 56);
        double unit = GetViewportRect().Size.Y / 720.0;
        double frame = ship.AngleRadians;
        Band(EarthLimbOuter, 18, 30);
        Band(EarthLimbMiddle, 8, 18);
        Band(EarthLimbInner, 0, 8);
        return true;

        void Band(Color baseColor, double lower, double upper)
        {
            var points = new Vector2[2 * count];
            var colors = new Color[points.Length];
            for (int i = 0; i < count; i++)
            {
                int sample = i * (profile.Angles.Count - 1) / (count - 1);
                double angle = profile.Angles[sample];
                double floor = System.Math.Max(profile.GroundRadius[sample], profile.WaterRadius ?? 0);
                points[i] = P(floor + upper * unit / scale, angle);
                points[points.Length - 1 - i] = P(floor + lower * unit / scale, angle);
                colors[i] = colors[points.Length - 1 - i] =
                    baseColor.Lerp(EarthLightPaper, EarthIllustrativeLight(angle) * 0.37f);
            }
            DrawPolygon(points, colors);
        }

        Vector2 P(double r, double angle) => ToScreen(Vec2d.FromAngle(angle, r), ship, center, scale, frame);
    }

    private void DrawEarthCloudTraces(CelestialBody body, Vec2d ship, Vector2 center, double scale)
    {
        float unit = GetViewportRect().Size.Y / 720;
        var viewport = GetViewportRect().Grow(40 * unit);
        double frame = ship.AngleRadians;
        // Trazos de nubes impresos, no clima, ni blancos de navegación.
        // Muestreo fijo al sector del cuerpo; no persigue la cámara.
        const int stamps = 96;
        for (int i = 0; i < stamps; i++)
        {
            double angle = (i + 0.31 + (i * 19 % 11) * 0.041) * System.Math.Tau / stamps;
            double offset = System.Math.Atan2(System.Math.Sin(angle - frame), System.Math.Cos(angle - frame));
            if (System.Math.Abs(offset) > 0.94)
                continue;
            double floor = Sim.World.SurfaceRadiusAt(body, angle);
            float down = (24 + (i * 23 % 31)) * unit;
            var point = ToScreen(Vec2d.FromAngle(angle, floor - down / scale), ship, center, scale, frame);
            if (!viewport.HasPoint(point))
                continue;

            float w = (22 + (i * 17 % 30)) * unit;
            var direction = new Vector2((float)System.Math.Cos(offset), (float)System.Math.Sin(offset));
            var normal = new Vector2(-direction.Y, direction.X);
            var pale = new Color("#769bab").Lerp(EarthLightPaper, EarthIllustrativeLight(angle) * 0.66f);
            DrawLine(point - direction * w * 0.7f, point + direction * w * 0.68f, pale, unit * 2.4f, true);
            DrawLine(point + normal * (5 * unit) - direction * w * 0.23f,
                point + normal * (5 * unit) + direction * w * 0.33f, pale, unit * 1.5f, true);
        }
    }
}
