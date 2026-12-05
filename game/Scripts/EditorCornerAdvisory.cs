using System.Collections.Generic;
using System.Linq;
using Ors.Core.Numerics;
using Ors.Core.Parts;

namespace Ors.Game;

// Diagnóstico exclusivo del hangar: no interviene en la conectividad de la
// nave, las uniones de vuelo, las etapas ni la alimentación de combustible.
internal static class EditorCornerAdvisory
{
    internal static Vec2d[] Find(IEnumerable<PartInstance> parts)
    {
        const double epsilon = 1e-6; // Tolerancia ya usada por GridRect.Touches.
        var rectangles = parts.Where(part => part.Attached).Select(GridRect.Of).ToArray();
        var components = Enumerable.Range(0, rectangles.Length).ToArray();
        var corners = new List<(int First, int Second, Vec2d Point)>();

        for (int i = 0; i < rectangles.Length; i++)
        for (int j = i + 1; j < rectangles.Length; j++)
        {
            GridRect a = rectangles[i], b = rectangles[j];
            if (!a.Touches(b, epsilon)) continue;
            double left = System.Math.Max(a.MinX, b.MinX), right = System.Math.Min(a.MaxX, b.MaxX);
            double bottom = System.Math.Max(a.MinY, b.MinY), top = System.Math.Min(a.MaxY, b.MaxY);
            if (right - left > epsilon || top - bottom > epsilon)
            {
                int first = Root(i), second = Root(j);
                if (first != second) components[second] = first;
            }
            else
            {
                corners.Add((i, j, new((left + right) * .5, (bottom + top) * .5)));
            }
        }

        // Una esquina se marca solo si cruza entre dos conjuntos que no
        // tienen ningún camino alternativo de contactos por aristas.
        return corners.Where(corner => Root(corner.First) != Root(corner.Second))
            .Select(corner => corner.Point).Distinct().OrderBy(point => point.X).ThenBy(point => point.Y).ToArray();

        int Root(int n)
        {
            while (components[n] != n)
            {
                components[n] = components[components[n]];
                n = components[n];
            }
            return n;
        }
    }
}
