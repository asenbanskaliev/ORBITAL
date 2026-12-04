using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

/// <summary>Original three-color asymmetric badge, shared by editor and ordinary flight.</summary>
internal static class PartEmblem
{
    private static readonly (Vector2 Point, Color Color, float Scale)[] Marks =
    {
        (new Vector2(.23f, .27f), new Color(.17f, .91f, .98f), .105f),
        (new Vector2(.62f, .35f), new Color(1f, .72f, .17f), .080f),
        (new Vector2(.36f, .68f), new Color(.99f, .96f, .87f), .066f),
    };

    internal static void Draw(CanvasItem canvas, Vector2[] corners, PartInstance part, bool previewUnmarked = false)
    {
        if (!part.SupportsVisualReflection || (!previewUnmarked && part.Reflection == VisualReflection.None))
            return;

        float shortSide = System.Math.Min(corners[0].DistanceTo(corners[1]), corners[0].DistanceTo(corners[3]));
        if (shortSide < 12f) return; // Do not turn the badge into noise when zoomed out.

        foreach (var (source, color, scale) in Marks)
        {
            Vector2 local = source;
            if ((part.Reflection & VisualReflection.Horizontal) != 0) local.X = 1 - local.X;
            if ((part.Reflection & VisualReflection.Vertical) != 0) local.Y = 1 - local.Y;
            for (int i = 0; i < part.Rotation; i++) local = new Vector2(1 - local.Y, local.X);

            Vector2 position = corners[0] + (corners[1] - corners[0]) * local.X + (corners[3] - corners[0]) * local.Y;
            float radius = shortSide * scale;
            canvas.DrawCircle(position, radius + 1.05f, new Color(.04f, .08f, .12f), antialiased: true);
            canvas.DrawCircle(position, radius, color, antialiased: true);
        }
    }
}
