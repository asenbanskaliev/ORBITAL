using System;
using Godot;
using Ors.Core.World;

namespace Ors.Game;

// Acabado visual local: usa el perfil que ya llegó a pantalla, no el núcleo.
public partial class WorldRenderer
{
    private static readonly Color OceanShallow = new("#7bb3bf");
    private static readonly Color OceanDeep = new("#295578");
    private static readonly Color EarthLit = new("#698470");
    private static readonly Color EarthDark = new("#242e30");
    private static readonly Color MoonSlopeLight = new("#aebcca");
    private static readonly Color MoonSlopeShadow = new("#252735");

    private void DrawLocalSurfaceShading(CelestialBody body, Vector2[] surface, Vector2[]? water, bool onWater)
    {
        if (body.CodeName is not ("Earth" or "Moon")
            || (onWater && (water is null || body.CodeName != "Earth")))
            return;

        int n = surface.Length;
        var edge = onWater ? water! : surface;
        var viewport = GetViewportRect().Size;
        // Sólo arcos locales: a grandes distancias se conserva íntegro el disco.
        if (edge[0].X > 0 || edge[n - 1].X < viewport.X)
            return;
        for (int i = 1; i < n; i++)
            if (!edge[i - 1].IsFinite() || !edge[i].IsFinite() || edge[i].X <= edge[i - 1].X)
                return;

        float unit = viewport.Y / 720f;
        bool moon = body.CodeName == "Moon";
        int visibleStart = 0, visibleEnd = n - 1;
        while (visibleStart + 1 < visibleEnd && edge[visibleStart + 1].X < 0) visibleStart++;
        while (visibleEnd - 1 > visibleStart && edge[visibleEnd - 1].X > viewport.X) visibleEnd--;

        float bandDepth = unit * (onWater ? 62 : moon ? 140 : 111);
        if (!onWater && (water is null || moon))
        {
            DrawRibbon(visibleStart, visibleEnd, 8, bandDepth);
            return;
        }

        // Cada banda sigue tramos visibles del material ya elegido por el
        // renderer. No dibuja una línea de costa ni altera su máscara física.
        int batches = 0;
        for (int i = visibleStart; i < visibleEnd && batches < 4; i++)
        {
            if (!HasMaterial(i))
                continue;
            int start = i;
            while (i < visibleEnd && HasMaterial(i + 1))
                i++;
            if (i > start && edge[i].X - edge[start].X >= 12 * unit)
            {
                DrawRibbon(start, i, 8, bandDepth);
                batches++;
            }
        }

        bool HasMaterial(int index) => Clearance(index) * (onWater ? 1 : -1) >= (onWater ? 3f : .35f) * unit;
        float Clearance(int index) => surface[index].Y - water![index].Y;

        void DrawRibbon(int first, int last, int step, float depth)
        {
            int length = (last - first + step - 1) / step + 1;
            if (length < 2)
                return;
            Vector2[] points = new Vector2[2 * length];
            Color[] color = new Color[points.Length];

            // Ajusta la banda interior a los puntos originales entre cada par
            // reducido para no superar nunca el contorno físico.
            float inset = 2 * unit;
            for (int i = first; i < last; i += step)
            {
                int j = Math.Min(i + step, last);
                for (int k = i + 1; k < j; k++)
                {
                    float t = (edge[k].X - edge[i].X) / (edge[j].X - edge[i].X);
                    inset = Math.Max(inset, edge[k].Y - Mathf.Lerp(edge[i].Y, edge[j].Y, t) + 2 * unit);
                }
            }

            for (int v = 0; v < length; v++)
            {
                int i = Math.Min(first + v * step, last);
                int innerIndex = points.Length - 1 - v;
                points[v] = edge[i] + new Vector2(0, inset);
                points[innerIndex] = edge[i] + new Vector2(0, inset + depth);
                // Fundido lateral: los tramos cortados por el material no
                // pueden dejar rectángulos sobre una costa poco profunda.
                float lateral = 1;
                if (edge[first].X > 0) lateral *= Mathf.SmoothStep(0, 40 * unit, edge[i].X - edge[first].X);
                if (edge[last].X < viewport.X) lateral *= Mathf.SmoothStep(0, 40 * unit, edge[last].X - edge[i].X);
                if (onWater)
                {
                    float exposure = Mathf.Clamp(Clearance(i) / (50 * unit), 0, 1);
                    float fade = Mathf.Clamp(Math.Abs(Clearance(i)) / (18 * unit), 0, 1);
                    color[v] = new Color(OceanShallow.Lerp(OceanDeep, exposure * .65f), .46f * fade * lateral);
                    color[innerIndex] = new Color(OceanDeep, 0);
                }
                else
                {
                    Vector2 a = edge[Math.Max(first, i - step)];
                    Vector2 b = edge[Math.Min(last, i + step)];
                    float slope = (b.Y - a.Y) / Math.Max(b.X - a.X, .01f);
                    float light = Mathf.Clamp(.52f + slope * 8f, .20f, .87f);
                    Color lit = moon ? MoonSlopeLight : EarthLit;
                    Color dark = moon ? MoonSlopeShadow : EarthDark;
                    float fade = moon || water is null ? 1 : Mathf.Clamp(Math.Abs(Clearance(i)) / (12 * unit), .45f, 1);
                    color[v] = new Color(dark.Lerp(lit, light), .59f * fade * lateral);
                    color[innerIndex] = new Color(dark.Lerp(lit, light * .38f), .10f * fade * lateral);
                }
            }
            DrawPolygon(points, color);
        }
    }
}
