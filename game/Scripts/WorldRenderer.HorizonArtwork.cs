using Godot;
using Ors.Core.World;

namespace Ors.Game;

// Capas de ilustración. Sólo consumen la línea ya proyectada del terreno:
// no construyen relieve, nubes, luces, agua ni superficies físicas.
public partial class WorldRenderer
{
    private static readonly Color EarthDistant = new("#405d73");
    private static readonly Color EarthMiddle = new("#36576a");
    private static readonly Color EarthNear = new("#2d4556");
    private static readonly Color EarthBank = new("#303b36");
    private static readonly Color EarthEdge = new("#a5c1bb");
    private static readonly Color MoonGround = new("#42464f");
    private static readonly Color MoonEdge = new("#c5cad2");
    private static readonly Color MoonLit = new("#747b85");
    private static readonly Color MoonShade = new("#252a32");

    private static Color ChartGroundColor(CelestialBody body)
        => body.CodeName == "Moon" ? MoonGround : EarthBank;

    private bool TryDrawDistantHorizon(CelestialBody body, double angle, Vector2[] surface)
    {
        if (body.CodeName is not ("Earth" or "Moon")
            || Sim.Altitude > body.Radius * 0.02 || !VisibleHorizon(surface))
            return false;

        // Luna: cielo limpio y borde duro. Sólo la Tierra añade bandas detrás.
        if (body.CodeName == "Moon")
            return true;
        if (Sim.World.IsWaterAt(body, angle))
            return false;

        var viewport = GetViewportRect().Size;
        const int steps = 48;
        var edge = new Vector2[steps + 1];
        for (int i = 0, segment = 0; i <= steps; i++)
        {
            float x = Mathf.Lerp(-3, viewport.X + 3, i / (float)steps);
            while (segment < surface.Length - 2 && surface[segment + 1].X < x)
                segment++;
            Vector2 a = surface[segment], b = surface[segment + 1];
            float t = Mathf.Clamp((x - a.X) / Mathf.Max(b.X - a.X, 0.01f), 0, 1);
            edge[i] = new Vector2(x, Mathf.Lerp(a.Y, b.Y, t));
        }

        // Una misma luz gráfica y siluetas de valle de distinta escala.
        // Pocos vértices sin texturas, transparencias apiladas ni shaders.
        float unit = viewport.Y / 720;
        double phase = angle * 523;
        DrawBand(EarthDistant, 0.083f, 72, phase, 0.87);
        DrawBand(EarthMiddle, 0.055f, 49, phase + 1.6, 1.23);
        DrawBand(EarthNear, 0.031f, 30, phase - 0.9, 1.54);
        return true;

        void DrawBand(Color color, float height, float furrow, double shift, double wavelength)
        {
            var polygon = new Vector2[(steps + 1) * 2];
            for (int i = 0; i <= steps; i++)
            {
                double x = i / (double)steps;
                double wave = 0.58 + 0.26 * System.Math.Sin(x * 12 * wavelength + shift)
                                   + 0.12 * System.Math.Cos(x * 21 - shift + 1);
                float y = edge[i].Y - viewport.Y * height - unit * furrow * (float)wave;
                polygon[i] = new Vector2(edge[i].X, y);
                polygon[polygon.Length - 1 - i] = new Vector2(edge[i].X, edge[i].Y + 1);
            }
            DrawColoredPolygon(polygon, color);
            if (color == EarthDistant)
            {
                // Iluminación tenue que comparte la tinta del limbo orbital.
                var crest = new Vector2[steps + 1];
                System.Array.Copy(polygon, crest, crest.Length);
                DrawPolyline(crest, new Color(EarthLightPaper, 0.34f * EarthIllustrativeLight(angle)),
                    3 * unit, true);
            }
        }
    }

    private bool VisibleHorizon(Vector2[] surface)
    {
        var viewport = GetViewportRect().Size;
        // La interpolación monotónica sólo se usa cuando se ve un arco local,
        // no en la vista lejana que llega a dibujar un disco completo.
        if (surface[0].X > 0 || surface[^1].X < viewport.X)
            return false;
        for (int i = 1; i < surface.Length; i++)
            if (surface[i].X < surface[i - 1].X)
                return false;
        float center = surface[surface.Length / 2].Y;
        return center >= viewport.Y * 0.3f && center <= viewport.Y * 1.03f;
    }

    private void DrawHorizonFinish(CelestialBody body, double angle, Vector2[] surface, Vector2[]? water)
    {
        if (body.CodeName == "Earth")
        {
            // Si el perfil queda bajo el mar, conserva exactamente su trazo anterior.
            DrawPolyline(surface, water is not null && Sim.World.IsWaterAt(body, angle)
                ? SurfaceColor : EarthEdge, 2, true);
            return;
        }

        float unit = GetViewportRect().Size.Y / 720;
        var viewport = GetViewportRect().Size;
        DrawPolyline(surface, MoonEdge, 2.25f * unit, true);
        if (ApplyMoonMotionFacets(body, angle, surface)) return;
        // Facetas internas al perfil lunar, no dibujan obstáculos por encima.
        const int step = 22;
        for (int i = 0, segment = 0; i < step; i++)
        {
            float x = viewport.X * (i + 0.22f) / step;
            while (segment < surface.Length - 2 && surface[segment + 1].X < x)
                segment++;
            Vector2 a = surface[segment], b = surface[segment + 1];
            float t = Mathf.Clamp((x - a.X) / Mathf.Max(b.X - a.X, 0.01f), 0, 1);
            float y = Mathf.Lerp(a.Y, b.Y, t);
            float depth = unit * (13 + (i * 13 % 19));
            float width = viewport.X / step * (0.32f + (i * 7 % 15) * 0.024f);
            Vector2 ridge = new(x, y + depth + 6 * unit);
            Vector2 left = ridge + new Vector2(-width * 0.74f, depth * 0.33f);
            Vector2 right = ridge + new Vector2(width * 0.86f, depth * 0.43f);
            Vector2 basePoint = ridge + new Vector2(width * 0.1f, depth * 0.91f);
            DrawColoredPolygon([left, ridge, basePoint], MoonLit);
            DrawColoredPolygon([ridge, right, basePoint], MoonShade);
        }
    }
}
