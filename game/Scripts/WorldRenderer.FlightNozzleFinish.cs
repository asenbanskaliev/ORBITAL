using Godot;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Alternancia exclusivamente para comparar el acabado en la misma exportación.
    internal bool ShowFlightNozzleFinish { get; set; } = true;
    internal bool MeasureFlightNozzleFinish { get; set; }
    internal int FlightNozzleMeasurementSerial { get; private set; }
    internal double FlightNozzleVesselMicroseconds { get; private set; }
    internal double FlightNozzleWorkMicroseconds { get; private set; }
    private long _flightNozzleWorkTicks;
    private const int NozzleLightLevels = 6;
    private readonly ArrayMesh?[] _flightNozzleShells = new ArrayMesh?[2 * NozzleLightLevels];
    private ArrayMesh? _flightNozzleBounce;

    private void DrawFlightNozzleFinish(PartInstance part, Vector2[] corners, Color paint,
        FlightSimulator sim, bool hasReachableFuel, RecoverySunLight sun)
    {
        Vector2 start = corners[0];
        Vector2 across = corners[1] - start, up = corners[3] - start;
        float side = across.Normalized().Dot(sun.Direction);
        float key = Mathf.Abs(side) * sun.Day;
        int level = Mathf.Clamp(Mathf.RoundToInt(key * (NozzleLightLevels - 1)), 0, NozzleLightLevels - 1);
        bool solid = part.Definition.SolidFuel;
        int profile = (solid ? NozzleLightLevels : 0) + level;
        ArrayMesh shell = _flightNozzleShells[profile] ??= CreateNozzleShell(solid, level);
        var transform = new Transform2D(across, up, start);
        var mirrored = level != 0 && side < 0
            ? new Transform2D(-across, up, start + across) : transform;
        var shade = SolarTint(sun, -up.Normalized())
            * new Color(.82f + .18f * paint.R, .82f + .18f * paint.G, .82f + .18f * paint.B);
        DrawMesh(shell, null, mirrored, shade);

        float power = part.Definition.Thrust > 0
            ? Mathf.Clamp((float)(VisiblePower(sim, part, hasReachableFuel) / part.Definition.Thrust), 0, 1)
            : 0;
        if (power <= 0) return;
        // La malla de luz está acotada a la boca: no alcanza el chorro ni
        // otra pieza. Su color de juego no representa calor físico.
        Color bounce = sim.AirDensity > 0
            ? new Color(.76f, .35f, .17f, power) : new Color(.68f, .60f, .52f, power);
        DrawMesh(_flightNozzleBounce ??= CreateNozzleBounce(), null, transform, bounce);
    }

    private static ArrayMesh CreateNozzleShell(bool solid, int level)
    {
        float shoulder = solid ? .29f : .32f;
        var edge = new Color(.53f, .54f, .55f);
        var rim = new Color(.40f, .415f, .43f);
        var inner = new Color(.14f, .15f, .16f);
        var floor = new Color(.066f, .071f, .08f);
        var points = new Vector2[24];
        var colors = new Color[24];
        int n = 0;
        Quad(.27f, .015f, .73f, .015f, 1 - shoulder, .27f, shoulder, .27f, edge);
        Quad(.24f, .012f, .43f, .012f, .45f, .215f, shoulder, .215f,
            rim.Darkened(.044f * level));
        Quad(.57f, .012f, .76f, .012f, 1 - shoulder, .215f, .55f, .215f,
            rim.Lightened(.044f * level));
        Quad(.32f, .012f, .68f, .012f, .59f, .145f, .41f, .145f, inner);
        Quad(.377f, .012f, .623f, .012f, .55f, .082f, .45f, .082f, floor);
        Quad(.28f, .138f, .72f, .138f, .70f, .162f, .30f, .162f, edge);
        var indices = new int[n / 4 * 6];
        for (int i = 0; i < n / 4; i++)
            NozzleTriangles(indices, i * 6, i * 4, i * 4 + 1, i * 4 + 2, i * 4 + 3);
        return MakeNozzleMesh(points, colors, indices);

        void Quad(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, Color color)
        {
            points[n] = new Vector2(x0, y0);
            points[n + 1] = new Vector2(x1, y1);
            points[n + 2] = new Vector2(x2, y2);
            points[n + 3] = new Vector2(x3, y3);
            System.Array.Fill(colors, color, n, 4);
            n += 4;
        }
    }

    private static ArrayMesh CreateNozzleBounce()
    {
        const int stride = 5;
        float[] offsets = [-1f, -.55f, 0, .55f, 1f];
        float[] along = [.012f, .046f, .077f, .153f];
        float[] envelope = [.34f, .46f, .32f, 0];
        var points = new Vector2[stride * along.Length];
        var colors = new Color[points.Length];
        var indices = new int[(stride - 1) * (along.Length - 1) * 6];
        for (int row = 0; row < along.Length; row++)
        for (int col = 0; col < stride; col++)
        {
            int i = row * stride + col;
            points[i] = new Vector2(.5f + offsets[col] * (.2f - .03f * row), along[row]);
            colors[i] = new Color(1f, 1f, 1f, (1f - offsets[col] * offsets[col]) * envelope[row]);
            if (row > 0 && col > 0)
                NozzleTriangles(indices, ((row - 1) * (stride - 1) + col - 1) * 6,
                    i - stride - 1, i - stride, i, i - 1);
        }
        return MakeNozzleMesh(points, colors, indices);
    }

    private static void NozzleTriangles(int[] indices, int offset, int a, int b, int c, int d)
    {
        indices[offset] = a; indices[offset + 1] = b; indices[offset + 2] = c;
        indices[offset + 3] = a; indices[offset + 4] = c; indices[offset + 5] = d;
    }

    private static ArrayMesh MakeNozzleMesh(Vector2[] vertices, Color[] colors, int[] indices)
    {
        var mesh = new ArrayMesh();
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.Color] = colors;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
