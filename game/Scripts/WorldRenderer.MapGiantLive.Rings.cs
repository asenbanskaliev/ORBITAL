using System;
using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Triangulación de sólo la corona; evita dos quads transparentes del
    // tamaño de toda la pantalla. UV y topología se reutilizan.
    private const int GiantRingSegments = 96;
    private static readonly (Vector2[] Vertices, Vector2[] Uvs, Color[] Colors, int[] Indices) GiantRingRearMesh = GiantRingMesh(false);
    private static readonly (Vector2[] Vertices, Vector2[] Uvs, Color[] Colors, int[] Indices) GiantRingFrontMesh = GiantRingMesh(true);
    private readonly Vector2[] _giantRingVertices = new Vector2[2 * (GiantRingSegments + 1)];

    private void UpdateLiveGiantRingGeometry(Vector2 center, float radius)
    {
        DrawLiveGiantRingMesh(_giantRingFar, _giantRingFarTexture!, GiantRingRearMesh);
        DrawLiveGiantRingMesh(_giantRingNear, _giantRingNearTexture!, GiantRingFrontMesh);

        void DrawLiveGiantRingMesh(Rid rid, Texture2D texture,
            (Vector2[] Vertices, Vector2[] Uvs, Color[] Colors, int[] Indices) mesh)
        {
            for (int i = 0; i < _giantRingVertices.Length; i++)
                _giantRingVertices[i] = center + mesh.Vertices[i] * radius;
            RenderingServer.CanvasItemClear(rid);
            RenderingServer.CanvasItemAddTriangleArray(rid, mesh.Indices, _giantRingVertices, mesh.Colors,
                mesh.Uvs, Array.Empty<int>(), Array.Empty<float>(), texture.GetRid());
        }
    }

    private static (Vector2[], Vector2[], Color[], int[]) GiantRingMesh(bool near)
    {
        var vertices = new Vector2[2 * (GiantRingSegments + 1)];
        var uvs = new Vector2[vertices.Length];
        var colors = new Color[vertices.Length];
        var indices = new int[6 * GiantRingSegments];
        double cr = Math.Cos(SaturnRingRoll), sr = Math.Sin(SaturnRingRoll), st = Math.Sin(SaturnRingTilt);
        for (int i = 0; i <= GiantRingSegments; i++)
        {
            double theta = (-.036 + (Math.PI + .072) * i / GiantRingSegments) * (near ? -1 : 1);
            for (int edge = 0; edge < 2; edge++)
            {
                double r = edge == 0 ? 1.194 : 2.306;
                double u = r * Math.Cos(theta), v = r * Math.Sin(theta) * st;
                var screen = new Vector2((float)(u * cr - v * sr), (float)(-u * sr - v * cr));
                int j = i * 2 + edge;
                vertices[j] = screen;
                uvs[j] = new(.5f + screen.X / (2 * SaturnRingHalfWidth), .5f + screen.Y / (2 * SaturnRingHalfHeight));
                colors[j] = new(near ? 1 : 0, 1, 1, 1);
            }
            if (i == GiantRingSegments) continue;
            int k = i * 6, q = i * 2;
            indices[k] = q; indices[k + 1] = q + 2; indices[k + 2] = q + 3;
            indices[k + 3] = q; indices[k + 4] = q + 3; indices[k + 5] = q + 1;
        }
        return (vertices, uvs, colors, indices);
    }
}
