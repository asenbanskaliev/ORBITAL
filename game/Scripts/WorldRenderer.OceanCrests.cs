using System;
using Godot;
using Ors.Core.Numerics;

namespace Ors.Game;

// Sólo óptica dentro de la máscara oceánica: no cambia la altura de una ola,
// el ángulo del casco ni la consulta de contacto. Reutiliza el contorno previo.
public partial class WorldRenderer
{
    internal bool UseOceanCrestOptics { get; set; } = true;
    private const int OceanRows = 23;
    private const int OceanCells = 12;
    private const int OceanQuads = (OceanRows + 1) * (OceanCells + 2) * 7;
    private static readonly int[] OceanIndices = BuildOceanStripIndices();
    private readonly Vector2[] _oceanPoints = new Vector2[OceanQuads * 4];
    private readonly Color[] _oceanColors = new Color[OceanQuads * 4];

    private void PaintOceanCrestOptics(Vector2 center, float bottom, WaterIllumination light, double radial)
    {
        float width = center.X * 2, height = center.Y * 2, unit = height / 720;
        float horizon = _nearWaterEdge[WaterEdgeSteps / 2].Y;
        float visibleDepth = Mathf.Max(0, bottom - horizon);
        Color horizonTone = new Color(.082f, .132f, .222f).Lerp(new Color(.139f, .291f, .431f), light.Day);
        Color deepTone = new Color(.026f, .057f, .122f).Lerp(new Color(.034f, .125f, .264f), light.Day);
        Color rim = new Color(.26f, .44f, .58f).Lerp(new Color(.63f, .78f, .86f), light.Day);
        Color deepShadow = new Color(.020f, .050f, .107f).Lerp(new Color(.027f, .077f, .159f), light.Day);
        Color glint = new Color(.66f, .85f, .94f).Lerp(new Color(.98f, .67f, .40f), light.Dusk);
        float solarX = width * (.5f + .34f * light.Side);
        for (int i = 0; i <= WaterEdgeSteps; i++)
        {
            float x = _nearWaterEdge[i].X;
            float w = Mathf.Abs((x - solarX) / (width * .20f));
            _nearWaterColors[i] = horizonTone.Lerp(glint, Mathf.Max(0, 1 - w * w) * (.034f * light.Day + .065f * light.Dusk));
        }
        _nearWaterColors[^2] = _nearWaterColors[^1] = deepTone;
        DrawPolygon(_nearWaterOutline, _nearWaterColors);
        WaterDrawCalls++;
        if (visibleDepth < 6) return;

        // Un tren continuo atraviesa el campo. Los miembros conservan su perfil
        // al cambiar de fila, y se comprimen en la distancia sin usar TIME real.
        double time = Sim.Time;
        double travel = time * .53;
        double cycle = Math.Floor(travel);
        float fraction = (float)(travel - cycle);
        uint cycleKey = double.IsFinite(cycle) ? unchecked((uint)(long)cycle) : 0;
        var body = Sim.CurrentBody;
        double angle = radial - body.RotationAt(time);
        double globePhase = Math.Tau * Math.IEEERemainder(angle * 112 / Math.Tau, 1);
        float phase = (float)Math.IEEERemainder(time * .81 + globePhase, Math.Tau);
        float coastPhase = (float)Math.IEEERemainder(time * .45 - globePhase, Math.Tau);
        int next = 0;
        for (int row = 0; row <= OceanRows; row++)
        {
            float d = (row + fraction) / OceanRows;
            if (d >= 1) continue;
            float fade = Mathf.SmoothStep(0, .13f, d) * (1 - Mathf.SmoothStep(.93f, 1, d));
            float perspective = .29f + .71f * d;
            float distance = (d * .28f + d * d * .72f) * visibleDepth;
            int id = unchecked((int)((uint)row - cycleKey));
            float bendPhase = Mathf.Tau * WaterFacetSeed(id);
            float rowShift = (WaterFacetSeed(id * 19 + 27) - .5f) * 1.65f;
            for (int col = -1; col <= OceanCells; col++)
            {
                int key = unchecked(id * 71 + col * 169);
                float seed = WaterFacetSeed(key), breakup = WaterFacetSeed(key + 35);
                if (breakup < .15f) continue;
                float x = (col + rowShift + .04f + seed * .86f) * (width / OceanCells)
                    + Mathf.Sin(coastPhase + seed * 9 + d * 3) * 11 * unit * perspective;
                float len = (.39f + seed * .99f) * width / OceanCells * perspective;
                if (x + len < 0 || x - len > width) continue;
                float y = EdgeY(x) + distance + unit * (3 + perspective * Mathf.Sin(x / width * 13 + phase + bendPhase) * 8 + (seed - .5f) * 5 * d);
                if (y < 0 || y > height + 5) continue;
                float bend = (breakup - .46f) * (1f + 6 * d) * unit;
                Vector2 a = new(x - len * .47f, y + bend * .62f);
                Vector2 b = new(x - len * .04f, y - Mathf.Abs(bend) * .51f);
                Vector2 c = new(x + len * .53f, y + bend);
                float pointHeight = unit * (.72f + 1.36f * d);
                float mirror = Mathf.Abs(x - solarX) / (width * (.065f + .155f * d));
                float spec = Mathf.Max(0, 1 - mirror * mirror);
                float flash = Mathf.SmoothStep(.30f, .93f, seed)
                    * (.27f + .73f * Mathf.SmoothStep(.12f, .94f, Mathf.Sin(bendPhase - phase + seed * 8) * .5f + .5f));
                float shine = spec * flash * (.22f + .69f * Mathf.Max(light.Day, light.Dusk));
                float amount = fade * (.26f + .29f * breakup) * (.33f + .67f * Mathf.Max(light.Day, light.Dusk * .64f));
                var highlight = rim.Lerp(glint, Mathf.Clamp(shine + .64f * spec * light.Dusk, 0, 1));
                var lightEdge = WithAlpha(highlight, Mathf.Min(.87f, amount + fade * (shine * .58f + .25f * spec * light.Dusk)));
                var shade = WithAlpha(deepShadow, fade * (.26f + .24f * breakup) * (.46f + .54f * light.Day));
                // Sombra estrecha de cada cara, seguida por su cresta y sus
                // extremos transparentes. La espuma/reflejo sólo ocupa trozos.
                Add(a, b, pointHeight * 1.33f, pointHeight * (3.5f + 1.95f * seed), WithAlpha(shade, 0), shade);
                Add(b, c, pointHeight * 1.33f, pointHeight * (3.5f + 1.95f * seed), shade, WithAlpha(shade, 0));
                if (d > .33f)
                {
                    Color shoulder = WithAlpha(highlight, lightEdge.A * (.23f + .17f * breakup));
                    Add(a, b, .34f * pointHeight, pointHeight * 2.45f, WithAlpha(shoulder, 0), shoulder);
                    Add(b, c, .34f * pointHeight, pointHeight * 2.45f, shoulder, WithAlpha(shoulder, 0));
                }
                Add(a, b, -pointHeight * .42f, pointHeight * .58f, WithAlpha(lightEdge, 0), lightEdge);
                Add(b, c, -pointHeight * .42f, pointHeight * .58f, lightEdge, WithAlpha(lightEdge, 0));
                if (d > .36f && (shine > .22f || breakup > .85f) && lightEdge.A > .25f)
                {
                    Vector2 tip = b.Lerp(c, .31f + seed * .31f);
                    Color foam = WithAlpha(highlight.Lerp(glint, .36f), lightEdge.A * .72f);
                    Add(b, tip, -pointHeight * .52f, pointHeight * .37f, foam, WithAlpha(foam, 0));
                }
            }
        }
        if (next == 0) return;
        Array.Clear(_oceanPoints, next, _oceanPoints.Length - next);
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), OceanIndices, _oceanPoints, _oceanColors);
        WaterDrawCalls++;

        float EdgeY(float x)
        {
            float i = Mathf.Clamp((x + 18) / (width + 36) * WaterEdgeSteps, 0, WaterEdgeSteps - .001f);
            int j = (int)i;
            return Mathf.Lerp(_nearWaterEdge[j].Y, _nearWaterEdge[j + 1].Y, i - j);
        }

        void Add(Vector2 a, Vector2 b, float upper, float lower, Color first, Color last)
        {
            int k = next;
            next += 4;
            _oceanPoints[k] = Clip(a, upper);
            _oceanPoints[k + 1] = Clip(b, upper);
            _oceanPoints[k + 2] = Clip(b, lower);
            _oceanPoints[k + 3] = Clip(a, lower);
            _oceanColors[k] = first;
            _oceanColors[k + 1] = last;
            _oceanColors[k + 2] = WithAlpha(last, 0);
            _oceanColors[k + 3] = WithAlpha(first, 0);

            Vector2 Clip(Vector2 p, float offset) => new(p.X, Mathf.Max(EdgeY(p.X) + .75f, p.Y + offset));
        }
    }

    private static int[] BuildOceanStripIndices()
    {
        var indices = new int[OceanQuads * 6];
        for (int q = 0; q < OceanQuads; q++)
        {
            int k = q * 4, i = q * 6;
            indices[i] = k; indices[i + 1] = k + 1; indices[i + 2] = k + 2;
            indices[i + 3] = k; indices[i + 4] = k + 2; indices[i + 5] = k + 3;
        }
        return indices;
    }
}
