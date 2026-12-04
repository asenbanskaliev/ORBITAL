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
    // Sólo el banco nativo activa la ruta densa histórica.
    internal bool SaturnRingOrbitContrastDenseForAudit { get; set; }
    internal bool SaturnRingOrbitContrastNativeForAudit { get; set; }
    internal int SaturnRingOrbitContrastNativeBuilds { get; private set; }
    internal int SaturnRingOrbitContrastVertices { get; private set; }
    internal int SaturnRingOrbitContrastTriangles { get; private set; }
    internal int SaturnRingOrbitContrastCacheHits { get; private set; }

    private sealed class RingContrastBuffer
    {
        internal Vector2[] Points = Array.Empty<Vector2>();
        internal Color[] Ink = Array.Empty<Color>();
        internal int[] Indices = Array.Empty<int>();

        internal void Resize(int points, int segments)
        {
            if (Points.Length != points)
            {
                Points = new Vector2[points];
                Ink = new Color[points];
            }
            int indices = segments * 2 * (OrbitRailRows - 1) * 6;
            if (Indices.Length != indices)
                Indices = new int[indices];
        }
    }

    private readonly RingContrastBuffer _saturnOrbitSparse = new();
    private RingContrastBuffer? _saturnOrbitDense;
    private ArrayMesh? _saturnOrbitNativeMesh;
    private readonly float[] _saturnOrbitAlpha = new float[RingOrbitSamples];
    private readonly Vector2[] _saturnOrbitCachedPoints = new Vector2[RingOrbitSamples];
    private Vector2 _saturnOrbitCachedCenter;
    private float _saturnOrbitCachedRadius;
    private bool _saturnOrbitCacheValid, _saturnOrbitCacheVisible;

    private void DrawSaturnOrbitRingContrast(Vector2[] points, Vector2 center, float radius)
    {
        if (!SaturnRingOrbitContrastEnabled || points.Length != RingOrbitSamples)
            return;

        if (SaturnRingOrbitContrastDenseForAudit)
        {
            if (!ReadRingContrastAlpha(points, center, radius)) return;
            var dense = _saturnOrbitDense ??= new();
            dense.Resize(RingOrbitSamples * OrbitRailColumns, RingOrbitSamples - 1);
            for (int i = 0; i < points.Length; i++)
                WriteRingContrastColumn(dense, points, i, i);
            int next = 0;
            for (int col = 0; col < points.Length - 1; col++)
                WriteRingContrastSegment(dense.Indices, ref next, col, col + 1);
            SendRingContrast(dense);
            return;
        }

        // Una sola caché acotada; comparar la proyección exacta evita que un
        // cambio de zoom, encuadre, órbita o fase reutilice el filete anterior.
        if (_saturnOrbitCacheValid && _saturnOrbitCachedCenter == center
            && _saturnOrbitCachedRadius == radius && points.AsSpan().SequenceEqual(_saturnOrbitCachedPoints))
        {
            SaturnRingOrbitContrastCacheHits++;
        }
        else
        {
            _saturnOrbitCacheVisible = ReadRingContrastAlpha(points, center, radius);
            points.AsSpan().CopyTo(_saturnOrbitCachedPoints);
            _saturnOrbitCachedCenter = center;
            _saturnOrbitCachedRadius = radius;
            _saturnOrbitCacheValid = true;
            _saturnOrbitNativeMesh = null;
            if (_saturnOrbitCacheVisible) BuildSparseRingContrast(points);
        }
        if (!_saturnOrbitCacheVisible) return;
        if (SaturnRingOrbitContrastNativeForAudit)
        {
            if (_saturnOrbitNativeMesh is null)
            {
                var arrays = new Godot.Collections.Array();
                arrays.Resize((int)Mesh.ArrayType.Max);
                arrays[(int)Mesh.ArrayType.Vertex] = _saturnOrbitSparse.Points;
                arrays[(int)Mesh.ArrayType.Color] = _saturnOrbitSparse.Ink;
                arrays[(int)Mesh.ArrayType.Index] = _saturnOrbitSparse.Indices;
                _saturnOrbitNativeMesh = new ArrayMesh();
                _saturnOrbitNativeMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
                SaturnRingOrbitContrastNativeBuilds++;
            }
            DrawMesh(_saturnOrbitNativeMesh, null);
            CountRingContrast(_saturnOrbitSparse);
        }
        else SendRingContrast(_saturnOrbitSparse);
    }

    private bool ReadRingContrastAlpha(Vector2[] points, Vector2 center, float radius)
    {
        float inv = 1f / radius;
        bool colored = false;
        for (int i = 0; i < points.Length; i++)
        {
            if (!points[i].IsFinite()) return false;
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
            _saturnOrbitAlpha[i] = alpha;
            colored |= alpha > .01f;
        }
        return colored;
    }

    private bool VisibleRingContrastSegment(int col)
        => _saturnOrbitAlpha[col] > 0f || _saturnOrbitAlpha[col + 1] > 0f;

    private void BuildSparseRingContrast(Vector2[] points)
    {
        // Sólo se quitan las caras con alpha cero en todos sus vértices.
        // Conservamos los extremos transparentes de la transición y el orden
        // original de los triángulos; no cambia el degradado ni la línea azul.
        int segments = 0, columns = 0;
        bool previous = false;
        for (int col = 0; col < points.Length - 1; col++)
        {
            bool visible = VisibleRingContrastSegment(col);
            if (visible)
            {
                segments++;
                columns += previous ? 1 : 2;
            }
            previous = visible;
        }

        var sparse = _saturnOrbitSparse;
        sparse.Resize(columns * OrbitRailColumns, segments);
        int nextIndex = 0, nextColumn = 0;
        previous = false;
        for (int col = 0; col < points.Length - 1; col++)
        {
            bool visible = VisibleRingContrastSegment(col);
            if (visible)
            {
                if (!previous) WriteRingContrastColumn(sparse, points, col, nextColumn++);
                WriteRingContrastColumn(sparse, points, col + 1, nextColumn++);
                WriteRingContrastSegment(sparse.Indices, ref nextIndex, nextColumn - 2, nextColumn - 1);
            }
            previous = visible;
        }
    }

    private void WriteRingContrastColumn(RingContrastBuffer buffer, Vector2[] points, int source, int packed)
    {
        Vector2 tangent = points[Math.Min(source+1, points.Length-1)] - points[Math.Max(source-1, 0)];
        // Filetes suaves a ambos lados, dejando libre el núcleo opaco de
        // la línea original. Ni el borde ni su antialias repintan el centro.
        Vector2 normal = tangent.IsFinite() ? new Vector2(-tangent.Y, tangent.X).Normalized() : Vector2.Zero;
        for (int side = 0; side < 2; side++)
        for (int row = 0; row < OrbitRailRows; row++)
        {
            int j = packed * OrbitRailColumns + side * OrbitRailRows + row;
            buffer.Points[j] = points[source] + normal * (RingOrbitOffsets[row] * (side == 0 ? 1f : -1f));
            buffer.Ink[j] = new(.035f, .04f, .063f, row == 1 ? _saturnOrbitAlpha[source] : 0f);
        }
    }

    private static void WriteRingContrastSegment(int[] indices, ref int index, int left, int right)
    {
        for (int side = 0; side < 2; side++)
        for (int row = 0; row < OrbitRailRows - 1; row++)
        {
            int rail = side * OrbitRailRows + row;
            int v = left * OrbitRailColumns + rail, w = right * OrbitRailColumns + rail;
            indices[index++] = v; indices[index++] = v+1; indices[index++] = w;
            indices[index++] = v+1; indices[index++] = w+1; indices[index++] = w;
        }
    }

    private void SendRingContrast(RingContrastBuffer buffer)
    {
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), buffer.Indices, buffer.Points,
            buffer.Ink, Array.Empty<Vector2>(), Array.Empty<int>(), Array.Empty<float>(), default);
        CountRingContrast(buffer);
    }

    private void CountRingContrast(RingContrastBuffer buffer)
    {
        SaturnRingOrbitContrastDraws++;
        SaturnRingOrbitContrastOrdersInCurrentDraw++;
        SaturnRingOrbitContrastVertices = buffer.Points.Length;
        SaturnRingOrbitContrastTriangles = buffer.Indices.Length / 3;
    }
}
