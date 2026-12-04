using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool MapSunUseOriginalCorona { get; set; }
        = OS.GetEnvironment("ORS_DIAG_MAP_SUN_LEGACY_CORONA") == "1";

    private readonly ArrayMesh?[] _mapSunCorona = new ArrayMesh?[8];
    private readonly int[] _mapSunCoronaKeys = new int[8];
    internal int MapSunCoronaMeshBuilds { get; private set; }

    private void DrawMapSunCorona(Vector2 center, float radius, float limit)
    {
        if (MapSunUseOriginalCorona)
        {
            for (int i = 7; i >= 1; i--)
            {
                float t = i / 7f;
                DrawCircle(center, radius + limit * .74f * t,
                    new Color(1f, .43f, .10f, .073f * (1f - .8f * t)), true, -1, true);
            }
            return;
        }

        // Redondear hacia dentro nunca extiende la cota. Se conserva un pequeño
        // caché por zoom; una sola malla dibuja exclusivamente el halo exterior.
        int key = Mathf.FloorToInt(1024f * limit / radius);
        if (key < 1) return;
        int slot = key % _mapSunCorona.Length;
        var mesh = _mapSunCorona[slot];
        if (mesh is null || _mapSunCoronaKeys[slot] != key)
        {
            mesh = CreateMapSunCoronaMesh(key / 1024f);
            _mapSunCorona[slot] = mesh;
            _mapSunCoronaKeys[slot] = key;
            MapSunCoronaMeshBuilds++;
        }
        DrawMesh(mesh, null, new Transform2D(new Vector2(radius, 0), new Vector2(0, radius), center));
    }

    private static ArrayMesh CreateMapSunCoronaMesh(float reach)
    {
        const int steps = 160;
        float[] radial = { 0f, .11f, .23f, .37f, .54f, .71f, .86f, 1f };
        var vertices = new Vector2[radial.Length * steps];
        var colors = new Color[vertices.Length];
        var indices = new int[(radial.Length - 1) * steps * 6];
        int idx = 0;
        for (int k = 0; k < radial.Length; k++)
        for (int i = 0; i < steps; i++)
        {
            float angle = i * Mathf.Tau / steps;
            float t = radial[k];
            // Penachos que se abren al salir y no tienen igual longitud.
            // Es una composición esquemática; no reproduce un eclipse.
            float a = Plume(angle, .53f - .055f * t, .105f + .15f * t, .93f, t);
            float b = Plume(angle, 2.26f + .12f * t, .14f + .10f * t, .79f, t);
            float c = Plume(angle, 4.65f - .08f * t, .090f + .14f * t, 1f, t);
            float d = Plume(angle, 5.34f + .06f * t, .11f + .08f * t, .59f, t);
            float shape = Mathf.Min(1f, .92f * a + .68f * b + .85f * c + .46f * d);
            float variation = .65f + .35f * Mathf.Cos(angle * 3f + .65f);
            float fade = 1f - Mathf.SmoothStep(.60f, 1f, t);
            float fan = .57f * shape * Mathf.Exp(-1.18f * t);
            float background = .12f * variation * Mathf.Exp(-4.9f * t);
            float labelCorridor = Mathf.Lerp(.25f, 1f,
                Mathf.SmoothStep(.04f, .20f, Mathf.Abs(Mathf.AngleDifference(angle, 0f))));
            float brightness = Mathf.Min(.66f, (background + fan) * fade * labelCorridor);
            float r = .998f + reach * t;
            int p = k * steps + i;
            vertices[p] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
            colors[p] = new Color(1f, .43f + t * .19f, .13f + t * .10f, brightness);
            if (k == radial.Length - 1) continue;
            int q = k * steps + (i + 1) % steps;
            indices[idx++] = p; indices[idx++] = q + steps; indices[idx++] = q;
            indices[idx++] = p; indices[idx++] = p + steps; indices[idx++] = q + steps;
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.Color] = colors;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;

        static float Plume(float angle, float center, float width, float length, float t)
        {
            float delta = Mathf.Abs(Mathf.AngleDifference(angle, center));
            float angular = Mathf.Exp(-.5f * (delta / width) * (delta / width));
            return angular * (1f - Mathf.SmoothStep(length * .39f, length, t));
        }
    }
}
