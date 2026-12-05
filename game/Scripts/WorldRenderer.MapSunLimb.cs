using System;
using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    private static readonly Color MapSunLimbColor = new(.92f, .39f, .09f);
    private readonly ArrayMesh?[] _sunLimbMesh = new ArrayMesh?[4];
    private readonly int[] _sunLimbRadii = new int[4];
    internal int MapSunLimbBuilds { get; private set; }

    private bool DrawMapSunLimbRing(Vector2 center, float radius)
    {
        if (!float.IsFinite(radius) || radius < MapSunMinimumRadius)
            return false;
        int key = BitConverter.SingleToInt32Bits(radius);
        int slot = unchecked((int)((uint)key * 2654435761u >> 30));
        if (_sunLimbMesh[slot] is not { } ring || _sunLimbRadii[slot] != key)
        {
            ring = BakeMapSunLimbRing(radius);
            _sunLimbMesh[slot] = ring;
            _sunLimbRadii[slot] = key;
            MapSunLimbBuilds++;
        }
        DrawMesh(ring, null, new Transform2D(0f, center));
        return true;
    }

    private static ArrayMesh BakeMapSunLimbRing(float radius)
    {
        // Sólo es visible la orla: el centro queda cubierto por el atlas
        // opaco. Reproduce el borde de DrawCircle con AA de Godot 4.7.2
        // (64 segmentos y 1,25 px de transición), sin enviar su relleno.
        const int segments = 64;
        const float feather = 1.25f;
        float edge = radius - feather * .25f;
        var points = new Vector2[3 * (segments + 1)];
        var colors = new Color[points.Length];
        var indices = new int[12 * segments];
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * (Mathf.Tau / segments);
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            int j = 3 * i;
            points[j] = direction * (radius * .93f);
            points[j + 1] = direction * edge;
            points[j + 2] = direction * (edge + feather);
            colors[j] = colors[j + 1] = MapSunLimbColor;
            colors[j + 2] = new Color(MapSunLimbColor, 0f);
            if (i == segments) break;
            int k = 12 * i, n = j + 3;
            for (int band = 0; band < 2; band++)
            {
                indices[k++] = j + band;
                indices[k++] = j + band + 1;
                indices[k++] = n + band;
                indices[k++] = n + band;
                indices[k++] = j + band + 1;
                indices[k++] = n + band + 1;
            }
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points;
        arrays[(int)Mesh.ArrayType.Color] = colors;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var result = new ArrayMesh();
        result.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return result;
    }
}
