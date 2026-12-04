using System;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

// Acabado local del vuelo; no controla el terreno, la nave ni el mapa.
public partial class WorldRenderer
{
    internal const string BackdropBackoutEnv = "ORS_DIAG_PLANET_BACKDROP_OFF";
    internal bool PlanetMotionProof { get; set; } = !BackdropBackoutRequested();
    internal bool BackdropProbeEnabled { get; set; }
    internal static bool BackdropBackoutRequested()
        => string.Equals(System.Environment.GetEnvironmentVariable(BackdropBackoutEnv), "1", StringComparison.Ordinal);
    internal int PlanetMotionBatches { get; set; }
    internal long[] PlanetMotionTicks { get; } = new long[48];
    internal int PlanetMotionFrames { get; set; }

    private static readonly Color FarCloud = new("#7ca5bd");
    private static readonly Color NearCloud = new("#a5c4d2");
    private static readonly Color MoonReliefLight = new("#949eac");
    private static readonly Color MoonReliefShade = new("#171d26");

    private void PaintEarthMotionClouds(CelestialBody body, double angle, double scale, Vector2[] surface)
    {
        if (!PlanetMotionProof || body.CodeName != "Earth" || Sim.Altitude > Math.Min(body.Radius * .035, 7000)
            || !VisibleHorizon(surface))
            return;

        Vector2 size = GetViewportRect().Size;
        float unit = size.Y / 720;
        double angularScreen = size.X / (scale * body.Radius);
        if (!double.IsFinite(angularScreen) || angularScreen <= 0 || angularScreen >= .12)
            return;

        // Scroll del marco personalizado: sin reloj, sin desplazamiento con
        // cámara quieta. Al igual que scroll_scale, 0 deja una capa fija
        // (estrellas; quedan intactas) y 1 equivale al terreno cercano.
        var yMid = surface[surface.Length / 2].Y;
        float heightFade = Mathf.Clamp((float)(1 - Sim.Altitude / 9000), 0, 1);
        Sheet(FarCloud, yMid - 132 * unit, 13 * unit, .22, 92, .32f * heightFade);
        Sheet(NearCloud, yMid - 82 * unit, 21 * unit, .38, 114, .34f * heightFade);

        void Sheet(Color shade, float y, float thickness, double scrollScale, int frequency, float alpha)
        {
            const int n = 48;
            var middle = new Vector2[n];
            var rim = new Vector2[n];
            var colors = new Color[n];
            for (int i = 0; i < n; i++)
            {
                double x = i / (double)(n - 1);
                double worldAngle = angle + (x - .5) * angularScreen / scrollScale;
                double phase = worldAngle * frequency;
                double lobe = Math.Clamp(.46 + .42 * Math.Cos(phase) + .21 * Math.Cos(3 * phase + 1.7), 0, 1);
                double driftY = .54 * Math.Sin(phase) + .24 * Math.Sin(phase * 2 + 1.6);
                middle[i] = new Vector2((float)(size.X * x), y + (float)(driftY * thickness * .74));
                colors[i] = new Color(shade, (float)(alpha * lobe * lobe));
                rim[i] = new Vector2(0, thickness * (.67f + .61f * (float)lobe));
            }
            Half(-1);
            Half(1);
            void Half(int sign)
            {
                var polygon = new Vector2[n * 2];
                var tinted = new Color[polygon.Length];
                for (int i = 0; i < n; i++)
                {
                    polygon[i] = middle[i];
                    polygon[polygon.Length - 1 - i] = middle[i] + sign * rim[i];
                    tinted[i] = colors[i];
                    tinted[polygon.Length - 1 - i] = new Color(shade, 0);
                }
                DrawPolygon(polygon, tinted);
                if (BackdropProbeEnabled) PlanetMotionBatches++;
            }
        }
    }

    private bool ApplyMoonMotionFacets(CelestialBody body, double angle, Vector2[] surface)
    {
        if (!PlanetMotionProof || body.CodeName != "Moon")
            return false;
        Vector2 size = GetViewportRect().Size;
        double angularScreen = size.X / (_flightScale * body.Radius);
        if (!double.IsFinite(angularScreen) || angularScreen <= 0 || angularScreen >= .22)
            return false;

        // Facetas internas al perfil lunar, distribuidas por sector. No se 
        // pinta nada entre el contorno físico y el cielo ni se toca el borde.
        const int slots = 320;
        const double scrollScale = .76;
        double left = (angle - angularScreen / (2 * scrollScale)) * slots / Math.Tau;
        double right = (angle + angularScreen / (2 * scrollScale)) * slots / Math.Tau;
        if (right - left is < 2 or > 12)
            return false;
        float unit = size.Y / 720;
        float detailWeight = NearReliefWeight(unit);
        int segment = 0;
        for (int i = (int)Math.Ceiling(left); i < right; i++)
        {
            int id = (i % slots + slots) % slots;
            float x = (float)((i + .12 - left) / (right - left) * size.X);
            float width = unit * (9 + id * 17 % 13);
            if (x < width || x > size.X - width)
                continue;
            float y = ProfileY(x);
            float depth = unit * (15 + id * 29 % 21);
            // Los vértices laterales se limitan localmente para no pintar 
            // sobre una faceta de relieve muy abrupta.
            float xl = x - width, xr = x + width;
            float leftY = ProfileY(xl), rightY = ProfileY(xr);
            float spanY = Math.Max(y, Math.Max(leftY, rightY));
            Color light = MoonLit, dark = MoonShade;
            float brightAlpha = .82f, darkAlpha = .75f;
            if (detailWeight > 0)
            {
                // Refuerza las facetas que ya existen: ni su forma ni su
                // posición cambian. La pendiente modula la luz lateral y
                // la curvatura del perfil refuerza el quiebre cercano.
                float grade = (rightY - leftY) / (2 * width);
                float bend = Math.Abs(leftY + rightY - 2 * y) / width;
                float mix = detailWeight * Mathf.Clamp(.81f + grade * 2.5f + bend * 1.8f, .52f, 1f);
                light = light.Lerp(MoonReliefLight, mix);
                dark = dark.Lerp(MoonReliefShade, mix);
                brightAlpha += mix * .09f;
                darkAlpha += mix * .11f;
            }
            Vector2 ridge = new(x, spanY + depth);
            Vector2 edgeLeft = new(xl, spanY + depth * 1.53f);
            Vector2 edgeRight = new(xr, spanY + depth * 1.45f);
            Vector2 lower = new(x + width * .18f, spanY + depth * 2);
            DrawPolygon([edgeLeft, ridge, lower], [new Color(light, .05f), new Color(light, brightAlpha), new Color(light, 0)]);
            DrawPolygon([ridge, edgeRight, lower], [new Color(dark, darkAlpha), new Color(dark, .04f), new Color(dark, 0)]);
            if (BackdropProbeEnabled) PlanetMotionBatches += 2;
        }
        return true;
        float ProfileY(float x)
        {
            while (segment > 0 && surface[segment].X > x) segment--;
            while (segment < surface.Length - 2 && surface[segment + 1].X < x) segment++;
            Vector2 a = surface[segment], b = surface[segment + 1];
            float t = Mathf.Clamp((x - a.X) / Mathf.Max(b.X - a.X, .01f), 0, 1);
            return Mathf.Lerp(a.Y, b.Y, t);
        }
    }
}

