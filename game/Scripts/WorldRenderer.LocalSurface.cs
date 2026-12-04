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
    private static readonly Color EarthShoreLit = new("#8e9371");
    private static readonly Color MoonSlopeLight = new("#aebcca");
    private static readonly Color MoonSlopeShadow = new("#252735");

    internal const string NearReliefBackoutEnv = "ORS_DIAG_PLANET_RELIEF_OFF";
    internal bool NearReliefEnabled { get; set; } = !NearReliefBackoutRequested();
    internal static bool NearReliefBackoutRequested()
        => string.Equals(System.Environment.GetEnvironmentVariable(NearReliefBackoutEnv), "1", StringComparison.Ordinal);

    // Lecturas para el banco nativo. No se asignan perfiles extra en juego.
    internal int LocalSurfaceProbeBatches { get; private set; }
    internal int NearReliefProbeStops { get; private set; }
    internal Vector2[]? ReliefProbeSurface { get; private set; }

    private void ResetLocalSurfaceProbe()
    {
        LocalSurfaceProbeBatches = 0;
        NearReliefProbeStops = 0;
        ReliefProbeSurface = null;
    }

    private float NearReliefWeight(float unit)
        => NearReliefEnabled
            ? Mathf.SmoothStep(0f, 1f, ((float)_flightScale - .052f * unit) / (.050f * unit))
            : 0f;

    private void DrawLocalSurfaceShading(CelestialBody body, SurfaceProfile profile,
        Vector2[] surface, Vector2[]? water, bool onWater)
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
        if (!onWater && BackdropProbeEnabled) ReliefProbeSurface = surface;

        // Cuanto menos terreno cubre cada píxel, más paradas de tono merece
        // la franja. Un fundido conserva el aspecto al alejar la cámara.
        // Nunca afecta a la capa de agua ni al atlas orbital.
        float detailWeight = onWater ? 0f : NearReliefWeight(unit);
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
            // Entre paradas originales se añaden tonos, no un borde nuevo:
            // cada punto nuevo se interpola en el mismo segmento grueso.
            int colorStep = detailWeight > 0 ? step / 2 : step;
            int length = (last - first + colorStep - 1) / colorStep + 1;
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
                int i = Math.Min(first + v * colorStep, last);
                int innerIndex = points.Length - 1 - v;
                Vector2 point = edge[i];
                if (colorStep != step && (i - first) % step != 0 && i < last)
                {
                    int left = first + (i - first) / step * step;
                    int right = Math.Min(left + step, last);
                    float t = (point.X - edge[left].X) / (edge[right].X - edge[left].X);
                    point = edge[left].Lerp(edge[right], t);
                }
                points[v] = point + new Vector2(0, inset);
                points[innerIndex] = point + new Vector2(0, inset + depth);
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
                    float shoreExposure = 0f;
                    if (detailWeight > 0)
                    {
                        // La pendiente y la curvatura se miden sobre las
                        // cotas radiales propias, sin ruido ni datos externos.
                        int lo = Math.Max(first, i - colorStep);
                        int hi = Math.Min(last, i + colorStep);
                        float before = Grade(lo, i);
                        float after = Grade(i, hi);
                        float inclination = Mathf.Clamp((before + after) * .85f, -.55f, .55f);
                        float breakOfSlope = Mathf.Clamp((before - after) * 2.4f, -.55f, .55f);
                        shoreExposure = moon || profile.WaterRadius is not double sea
                            ? 0f : 1f - Mathf.SmoothStep(6f, 145f,
                                (float)(profile.GroundRadius[i] - sea));

                        // Conserva la lectura de la pendiente amplia. La
                        // curvatura radial sólo añade contraste alrededor de
                        // un quiebre, no reemplaza la iluminación anterior.
                        float correction = moon
                            ? inclination * .26f + breakOfSlope * 1.12f
                            : inclination * .24f + breakOfSlope * .74f + shoreExposure * .12f;
                        light = Mathf.Clamp(light + detailWeight * correction, .17f, .94f);
                    }
                    Color lit = moon ? MoonSlopeLight : EarthLit;
                    Color dark = moon ? MoonSlopeShadow : EarthDark;
                    if (shoreExposure > 0)
                        lit = lit.Lerp(EarthShoreLit, shoreExposure * detailWeight * .72f);
                    float fade = moon || water is null ? 1 : Mathf.Clamp(Math.Abs(Clearance(i)) / (12 * unit), .45f, 1);
                    color[v] = new Color(dark.Lerp(lit, light), .59f * fade * lateral);
                    color[innerIndex] = new Color(dark.Lerp(lit, light * .38f), .10f * fade * lateral);
                }
            }
            DrawPolygon(points, color);
            if (BackdropProbeEnabled)
            {
                LocalSurfaceProbeBatches++;
                if (colorStep != step) NearReliefProbeStops += length;
            }
        }

        float Grade(int a, int b)
        {
            if (a == b) return 0f;
            double distance = (profile.Angles[b] - profile.Angles[a]) * body.Radius;
            return (float)((profile.GroundRadius[b] - profile.GroundRadius[a]) / Math.Max(distance, .01));
        }
    }
}
