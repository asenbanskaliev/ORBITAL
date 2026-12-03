using System.Linq;
using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class Editor
{
    // Diagnostic only: do not feed these contacts back into PartStructure, physics,
    // staging, fuel routes, design serialization or the permission to launch.
    private readonly System.Collections.Generic.HashSet<Vector2> _cornerJoins = new();

    private void UpdateCornerJoins(StructureReport report)
    {
        _cornerJoins.Clear();
        if (!report.IsValid)
            return; // Real structural errors keep their existing priority.

        var parts = _vessel.Parts.Where(part => part.Attached).Select(GridRect.Of).ToArray();
        const double epsilon = 1e-6; // Same tolerance as GridRect.Touches.
        var parents = System.Linq.Enumerable.Range(0, parts.Length).ToArray();
        var diagonal = new System.Collections.Generic.List<(int A, int B, Vector2 Point)>();
        for (int a = 0; a < parts.Length; ++a)
        {
            for (int b = a + 1; b < parts.Length; ++b)
            {
                var left = parts[a];
                var right = parts[b];
                if (!left.Touches(right))
                    continue;

                double x0 = System.Math.Max(left.MinX, right.MinX);
                double x1 = System.Math.Min(left.MaxX, right.MaxX);
                double y0 = System.Math.Max(left.MinY, right.MinY);
                double y1 = System.Math.Min(left.MaxY, right.MaxY);
                if (x1 - x0 > epsilon || y1 - y0 > epsilon)
                {
                    parents[Root(b)] = Root(a);
                }
                else
                {
                    diagonal.Add((a, b, new Vector2((float)((x0 + x1) * 0.5), (float)((y0 + y1) * 0.5))));
                }
            }
        }

        // A diagonal already joined through another face is not a warning.
        foreach (var (a, b, point) in diagonal)
            if (Root(a) != Root(b))
                _cornerJoins.Add(point);

        int Root(int node)
        {
            while (parents[node] != node)
            {
                parents[node] = parents[parents[node]];
                node = parents[node];
            }
            return node;
        }
    }

    private void DrawCornerJoins()
    {
        foreach (Vector2 joint in _cornerJoins)
        {
            Vector2 point = ToScreen(joint.X, joint.Y);
            DrawCircle(point, 7f, new Color(0.10f, 0.08f, 0.05f), antialiased: true);
            DrawCircle(point, 4.5f, new Color(1f, 0.66f, 0.15f), antialiased: true);
        }
    }
}
