using System;
using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool SaturnRingOrbitContrastEnabled { get; set; } = true;
    internal int SaturnRingOrbitContrastDraws { get; private set; }
    internal int SaturnRingOrbitContrastOrdersInCurrentDraw { get; private set; }

    private const int RingOrbitSamples = 256;
    private const int OrbitRailRows = 3;
    private const int OrbitRailColumns = 2 * OrbitRailRows;
    private static readonly float ContrastRingCosRoll = Mathf.Cos(SaturnRingRoll);
    private static readonly float ContrastRingSinRoll = Mathf.Sin(SaturnRingRoll);
    private static readonly float ContrastRingInvSinTilt = 1f / Mathf.Sin(SaturnRingTilt);
    private static readonly float[] RingOrbitOffsets = { .95f, 1.65f, 2.45f };
    private static readonly int[] RingContrastIndices = BuildRingContrastIndices();
    private readonly Vector2[] _saturnOrbitContrastPoints = new Vector2[RingOrbitSamples * OrbitRailColumns];
    private readonly Color[] _saturnOrbitContrastInk = new Color[RingOrbitSamples * OrbitRailColumns];

    private void DrawSaturnOrbitRingContrast(Vector2[] points, Vector2 center, float radius)
    {
        if (!SaturnRingOrbitContrastEnabled || points.Length != RingOrbitSamples)
            return;
        float inv = 1f / radius;
        bool colored = false;
        for (int i = 0; i < points.Length; i++)
        {
            if (!points[i].IsFinite()) return;
            float x = (points[i].X - center.X) * inv;
            float y = (center.Y - points[i].Y) * inv;
            float u = x * ContrastRingCosRoll + y * ContrastRingSinRoll;
            float v = (-x * ContrastRingSinRoll + y * ContrastRingCosRoll) * ContrastRingInvSinTilt;
            float alpha = 0;
            if (v < -.12f && float.IsFinite(u) && float.IsFinite(v))
            {
                float rr = u*u + v*v;
                if (rr > 1.26f*1.26f && rr < 2.24f*2.24f)
                {
                    float r = Mathf.Sqrt(rr);
                    float band = Mathf.SmoothStep(1.26f, 1.49f, r) * (1f - Mathf.SmoothStep(2.18f, 2.24f, r));
                    // La división oscura ya tiene contraste; sigue sin contorno duro.
                    float gap = Mathf.SmoothStep(1.94f, 1.99f, r) * (1f - Mathf.SmoothStep(2.02f, 2.07f, r));
                    alpha = .86f * band * (1f - .80f * gap) * Mathf.SmoothStep(.12f, .34f, -v);
                }
            }
            colored |= alpha > .01f;
            Vector2 tangent = points[Math.Min(i+1, points.Length-1)] - points[Math.Max(i-1, 0)];
            // Filetes suaves a ambos lados, dejando libre el núcleo opaco de
            // la línea original. Ni el borde ni su antialias repintan el centro.
            Vector2 normal = tangent.IsFinite() ? new Vector2(-tangent.Y, tangent.X).Normalized() : Vector2.Zero;
            for (int side = 0; side < 2; side++)
            for (int row = 0; row < OrbitRailRows; row++)
            {
                int j = i * OrbitRailColumns + side * OrbitRailRows + row;
                _saturnOrbitContrastPoints[j] = points[i] + normal * (RingOrbitOffsets[row] * (side == 0 ? 1f : -1f));
                _saturnOrbitContrastInk[j] = new(.035f, .04f, .063f, row == 1 ? alpha : 0f);
            }
        }
        if (!colored) return;
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), RingContrastIndices, _saturnOrbitContrastPoints,
            _saturnOrbitContrastInk, Array.Empty<Vector2>(), Array.Empty<int>(), Array.Empty<float>(), default);
        SaturnRingOrbitContrastDraws++;
        SaturnRingOrbitContrastOrdersInCurrentDraw++;
    }

    private static int[] BuildRingContrastIndices()
    {
        var indices = new int[(RingOrbitSamples - 1) * 2 * (OrbitRailRows - 1) * 6];
        int i = 0;
        for (int col = 0; col < RingOrbitSamples - 1; col++)
        for (int side = 0; side < 2; side++)
        for (int row = 0; row < OrbitRailRows - 1; row++)
        {
            int v = col * OrbitRailColumns + side * OrbitRailRows + row, w = v + OrbitRailColumns;
            indices[i++] = v; indices[i++] = v+1; indices[i++] = w;
            indices[i++] = v+1; indices[i++] = w+1; indices[i++] = w;
        }
        return indices;
    }
}
