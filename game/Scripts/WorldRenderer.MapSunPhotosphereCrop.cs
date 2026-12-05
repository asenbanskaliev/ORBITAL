using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool MapSunUseUncroppedPhotosphere { get; set; }
    internal int MapSunCropBuilds { get; private set; }
    private ArrayMesh? _mapSunCrop;
    private Texture2D? _mapSunCropSource;

    private bool DrawCroppedMapSunPhotosphere(Texture2D texture, Vector2 center, float radius)
    {
        int dimension = texture.GetWidth();
        if (dimension != 448 || texture.GetHeight() != dimension)
            return false;
        if (!ReferenceEquals(_mapSunCropSource, texture))
        {
            _mapSunCropSource = texture;
            _mapSunCrop = CreateSunPhotosphereCrop(dimension);
            MapSunCropBuilds++;
        }
        if (_mapSunCrop is not { } crop)
            return false;
        DrawMesh(crop, texture, new Transform2D(new Vector2(radius, 0), new Vector2(0, radius), center));
        return true;
    }

    private static ArrayMesh CreateSunPhotosphereCrop(int dimension)
    {
        // El atlas original sólo pinta el disco. Intersectar una envolvente
        // conservadora con el rectángulo omite el exterior transparente sin mover
        // el disco, sin repetir texel en el borde y sin recortar el limbo.
        // Se reserva un radio de ocho texeles para muestreo del borde.
        const int sides = 32;
        float tangent = 1f + 16f / dimension;
        var polygon = new List<Vector2>
        {
            new(-1, -1), new(1, -1), new(1, 1), new(-1, 1),
        };
        for (int edge = 0; edge < sides; edge++)
        {
            var normal = Vector2.FromAngle((edge + .5f) * Mathf.Tau / sides);
            var clipped = new List<Vector2>(polygon.Count + 1);
            Vector2 from = polygon[^1];
            float f = from.Dot(normal) - tangent;
            foreach (Vector2 to in polygon)
            {
                float t = to.Dot(normal) - tangent;
                if ((f <= 0f) != (t <= 0f))
                    clipped.Add(from.Lerp(to, f / (f - t)));
                if (t <= 0f)
                    clipped.Add(to);
                from = to;
                f = t;
            }
            polygon = clipped;
        }
        Vector2[] vertices = polygon.ToArray();
        Vector2[] uv = vertices.Select(v => (v + Vector2.One) * .5f).ToArray();
        var indices = new int[(vertices.Length - 2) * 3];
        for (int i = 0; i + 2 < vertices.Length; i++)
        {
            indices[3 * i] = 0;
            indices[3 * i + 1] = i + 1;
            indices[3 * i + 2] = i + 2;
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uv;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
