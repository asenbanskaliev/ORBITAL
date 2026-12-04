using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool SaturnRingOrbitContrastEnabled { get; set; } = true;
    internal int SaturnRingOrbitContrastDraws { get; private set; }

    private static readonly float ContrastRingCosRoll = Mathf.Cos(SaturnRingRoll);
    private static readonly float ContrastRingSinRoll = Mathf.Sin(SaturnRingRoll);
    private static readonly float ContrastRingInvSinTilt = 1f / Mathf.Sin(SaturnRingTilt);
    private readonly Color[] _saturnOrbitContrast = new Color[256];

    private void DrawSaturnOrbitRingContrast(Vector2[] points, Vector2 center, float radius)
    {
        if (!SaturnRingOrbitContrastEnabled || points.Length != _saturnOrbitContrast.Length)
            return;
        float inv = 1f / radius;
        bool colored = false;
        for (int i = 0; i < points.Length; i++)
        {
            float x = (points[i].X - center.X) * inv;
            float y = (center.Y - points[i].Y) * inv;
            float u = x * ContrastRingCosRoll + y * ContrastRingSinRoll;
            float v = (-x * ContrastRingSinRoll + y * ContrastRingCosRoll) * ContrastRingInvSinTilt;
            float alpha = 0;
            if (v < 0 && float.IsFinite(u) && float.IsFinite(v))
            {
                float rr = u*u + v*v;
                if (rr > 1.26f*1.26f && rr < 2.26f*2.26f)
                {
                    float r = Mathf.Sqrt(rr);
                    float band = Mathf.SmoothStep(1.26f, 1.49f, r) * (1f - Mathf.SmoothStep(2.22f, 2.26f, r));
                    // La división oscura ya tiene contraste; sigue sin contorno duro.
                    float gap = Mathf.SmoothStep(1.94f, 1.99f, r) * (1f - Mathf.SmoothStep(2.02f, 2.07f, r));
                    alpha = .78f * band * (1f - .80f * gap) * Mathf.SmoothStep(0f, .20f, -v);
                }
            }
            _saturnOrbitContrast[i] = new(.035f, .040f, .063f, alpha);
            colored |= alpha > .01f;
        }
        if (!colored) return;
        // Exactos puntos y trazo azul original; única orden antialias debajo.
        DrawPolylineColors(points, _saturnOrbitContrast, 4f, true);
        SaturnRingOrbitContrastDraws++;
    }
}
