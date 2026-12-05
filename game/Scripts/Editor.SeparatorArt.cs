using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

// Sólo el separador montado. El icono, la huella y la acción de la etapa
// conservan sus rutas anteriores.
public partial class Editor
{
    private bool _separatorClassicForAudit;
    private static readonly ImageTexture?[] MountedSeparatorCache = new ImageTexture?[4];

    private void DrawMountedSeparatorArt(PartInstance part, Rect2 target)
    {
        int rotation = part.Rotation & 3;
        var texture = MountedSeparatorCache[rotation] ??= MakeMountedSeparatorArt(rotation);
        DrawTextureRect(texture, target, false);
    }

    private static ImageTexture MakeMountedSeparatorArt(int rotation)
    {
        const int width = 256, height = 128;
        var rgba = new byte[width * height * 4];
        Vector2 light = new Vector2(-.49f, -.34f).Rotated(rotation * Mathf.Pi * .5f);
        Vector3 key = new Vector3(light.X, light.Y, .80f).Normalized();
        var upper = new Color(.73f, .741f, .704f);
        var lower = new Color(.638f, .671f, .647f);
        var recessed = new Color(.151f, .177f, .169f);

        for (int iy = 0; iy < height; iy++)
        for (int ix = 0; ix < width; ix++)
        {
            float u = (ix + .5f) / width, v = (iy + .5f) / height;
            float ax = Mathf.Abs(2 * u - 1), outer = Mathf.Min(v, 1 - v);
            float inward = 1 - Mathf.SmoothStep(.008f, .121f, outer);
            float radius = Mathf.Lerp(.978f, .903f, inward);
            float alpha = Mathf.SmoothStep(.000f, .017f, outer)
                * (1 - Mathf.SmoothStep(radius - .011f, radius + .006f, ax));
            if (alpha <= 0) continue;
            float lateral = Mathf.Clamp((2 * u - 1) / radius, -1, 1);
            float frontal = Mathf.Sqrt(Mathf.Max(0, 1 - lateral * lateral));
            // Los dos aros rodean el mismo cuerpo. Una depresión estrecha,
            // no una línea brillante, da lectura de las dos caras de la junta.
            float bend = (1 - frontal) * .025f;
            float seam = Mathf.Abs(v - .49f + bend);
            float groove = 1 - Mathf.SmoothStep(.019f, .065f, seam);
            float lip = 1 - Mathf.SmoothStep(.005f, .027f, Mathf.Abs(seam - .072f));
            float bevel = inward * (v < .5f ? -.36f : .36f);
            var normal = new Vector3(lateral, bevel, frontal).Normalized();
            float irradiance = .37f + .56f * Mathf.Max(0, normal.Dot(key));
            float shoulder = 1 - Mathf.SmoothStep(.014f, .053f, Mathf.Abs(outer - .08f));
            float edgeShade = 1 - .25f * inward - .055f * shoulder;
            float grain = Speck(ix, iy) * .013f;
            Color surface = (v < .49f - bend ? upper : lower).Lerp(recessed, groove * .82f);
            // Un escalón bajo con luz en una cara y sombra en la otra:
            // queda dentro del cuerpo, sin dibujar un hueco contra el tanque.
            float step = outer - (.052f + bend * .32f);
            float bevelLight = .024f * (1 - Mathf.SmoothStep(.002f, .013f, Mathf.Abs(step + .011f)));
            float bevelShadow = .063f * (1 - Mathf.SmoothStep(.002f, .015f, Mathf.Abs(step - .006f)));
            float leftSeat = Seat(u, v, .225f, .265f, .024f, .040f);
            float rightSeat = Seat(u, v, .766f, .265f, .024f, .040f);
            float plate = Seat(u, v, .648f, .755f, .062f, .024f);
            float recess = Mathf.Max(Mathf.Max(leftSeat, rightSeat), plate);
            float value = irradiance * edgeShade * (1 + lip * .055f)
                + bevelLight - bevelShadow - recess * .24f + grain;
            int at = (iy * width + ix) * 4;
            rgba[at] = Channel(surface.R * value);
            rgba[at + 1] = Channel(surface.G * value);
            rgba[at + 2] = Channel(surface.B * value);
            rgba[at + 3] = Channel(alpha);
        }

        using var image = Image.CreateFromData(width, height, false, Image.Format.Rgba8, rgba);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);

        static float Seat(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return 1 - Mathf.SmoothStep(.24f, 1, dx * dx + dy * dy);
        }
        static byte Channel(float x) => (byte)Mathf.RoundToInt(Mathf.Clamp(x, 0, 1) * 255);
        static float Speck(int x, int y)
        {
            uint n = unchecked((uint)(x * 374761393 + y * 668265263));
            n = unchecked((n ^ (n >> 13)) * 1274126177u);
            return ((n ^ (n >> 16)) & 255) / 255f - .5f;
        }
    }
}
