using System;
using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    // La banda de brillo se desplaza, no las partículas físicas ni el plano.
    // Se apoya sólo sobre una franja interior de alta opacidad: no cambia
    // el perfil, la división, la esfera, ni las sombras ya dibujadas.
    private const int SaturnMotionSegments = 36;
    private const int SaturnMotionRows = 3;
    private const double SaturnMotionPeriod = 36;
    private const double SaturnMotionMaxWarp = 5;
    private static readonly int[] SaturnMotionIndices = MakeSaturnMotionIndices();
    private static readonly SaturnMotionPoint[][] SaturnMotionBands =
        { MakeSaturnMotionBand(near: false), MakeSaturnMotionBand(near: true) };
    private readonly Vector2[] _saturnMotionPoints = new Vector2[(SaturnMotionSegments + 1) * SaturnMotionRows];
    private readonly Color[] _saturnMotionColors = new Color[(SaturnMotionSegments + 1) * SaturnMotionRows];

    internal double SaturnRingWarpSpeed { get; set; } = 1;
    internal bool SaturnRingMotionEnabled { get; set; } = true;
    internal int SaturnRingMotionPasses { get; private set; }

    private readonly record struct SaturnMotionPoint(Vector2 Position, float Highlight, float Cos, float Sin);

    internal static double? SaturnRingPhase(double simTime, double warp)
        => double.IsFinite(simTime) && double.IsFinite(warp) && warp > 0 && warp <= SaturnMotionMaxWarp
            ? simTime % SaturnMotionPeriod * (Math.Tau / SaturnMotionPeriod)
            : null;

    private void DrawSaturnRingShimmer(Vector2 center, float radius, bool near)
    {
        if (!SaturnRingMotionEnabled || radius < 54
            || SaturnRingPhase(Sim.Time, SaturnRingWarpSpeed) is not double phase)
            return;

        float c = (float)Math.Cos(phase), s = (float)Math.Sin(phase);
        var band = SaturnMotionBands[near ? 1 : 0];
        for (int i = 0; i < band.Length; i++)
        {
            var p = band[i];
            _saturnMotionPoints[i] = center + p.Position * radius;
            float wave = Math.Max(0, p.Cos * c + p.Sin * s);
            // Media onda con entrada y salida suaves, sin saltos discretos.
            _saturnMotionColors[i] = new(1f, .90f, .73f, p.Highlight * wave * wave);
        }
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), SaturnMotionIndices, _saturnMotionPoints,
            _saturnMotionColors, Array.Empty<Vector2>(), Array.Empty<int>(), Array.Empty<float>(), default);
        SaturnRingMotionPasses++;
    }

    private static int[] MakeSaturnMotionIndices()
    {
        var indices = new int[SaturnMotionSegments * (SaturnMotionRows - 1) * 6];
        int i = 0;
        for (int col = 0; col < SaturnMotionSegments; col++)
        for (int row = 0; row < SaturnMotionRows - 1; row++)
        {
            int v = col * SaturnMotionRows + row, w = v + SaturnMotionRows;
            indices[i++] = v; indices[i++] = w; indices[i++] = w + 1;
            indices[i++] = v; indices[i++] = w + 1; indices[i++] = v + 1;
        }
        return indices;
    }

    private static SaturnMotionPoint[] MakeSaturnMotionBand(bool near)
    {
        var points = new SaturnMotionPoint[(SaturnMotionSegments + 1) * SaturnMotionRows];
        double cr = Math.Cos(SaturnRingRoll), sr = Math.Sin(SaturnRingRoll);
        double ct = Math.Cos(SaturnRingTilt), st = Math.Sin(SaturnRingTilt);
        var sun = new Vector3(-.56f, .63f, .60f).Normalized();
        for (int col = 0; col <= SaturnMotionSegments; col++)
        {
            double segment = Math.PI * col / SaturnMotionSegments;
            double az = near ? -segment : segment;
            // Evita duplicar el brillo en el borde antialias de las mitades.
            double seam = Ease(0, .13, Math.Sin(segment));
            for (int row = 0; row < SaturnMotionRows; row++)
            {
                double r = 1.59 + .16 * row;
                double u = r * Math.Cos(az), v = r * Math.Sin(az), q = v * st;
                var world = new Vector3((float)(u * cr - q * sr), (float)(u * sr + q * cr), (float)(-v * ct));
                // Misma dirección ilustrativa que las imágenes estáticas.
                // No añadir luminancia a la umbra, ni mover la sombra.
                double along = world.Dot(sun);
                double miss = Math.Sqrt(Math.Max(0, r * r - along * along));
                double shadow = (1 - Ease(.975, 1.035, miss)) * (1 - Ease(-.04, .02, along));
                points[col * SaturnMotionRows + row] = new(
                    new(world.X, -world.Y), row == 1 ? (float)(.22 * seam * (1 - shadow)) : 0,
                    (float)Math.Cos(az * 2 + r), (float)Math.Sin(az * 2 + r));
            }
        }
        return points;
    }

    private static double Ease(double min, double max, double value)
    {
        double f = Math.Clamp((value - min) / (max - min), 0, 1);
        return f * f * (3 - 2 * f);
    }
}
