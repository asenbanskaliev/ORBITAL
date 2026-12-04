using Godot;

namespace Ors.Game;

// Capa puramente visual en coordenadas de pantalla. No usa tiempo, zoom ni objetos del mundo.
public partial class WorldRenderer
{
    private static readonly bool MapBackdropDisabled =
        OS.GetEnvironment("ORS_DIAG_MAP_BACKDROP_OFF") == "1";

    private ImageTexture? _mapBackdrop;

    private void DrawMapBackdrop(Vector2 size)
    {
        if (MapBackdropDisabled || size.X <= 0f || size.Y <= 0f)
            return;

        _mapBackdrop ??= CreateMapBackdrop();
        DrawTextureRect(_mapBackdrop, new Rect2(Vector2.Zero, size), false);
    }

    private static ImageTexture CreateMapBackdrop()
    {
        const int width = 1280;
        const int height = 720;
        var pixels = new byte[width * height * 3];

        // Luz difusa con grano mínimo para evitar bandas. No es un mapa astronómico.
        for (int y = 0; y < height; y++)
        {
            float v = (y + .5f) / height;
            for (int x = 0; x < width; x++)
            {
                float u = (x + .5f) / width;
                float d = v - (.68f - .43f * u + .08f * Mathf.Sin(u * 5f));
                float glow = (1f - Mathf.SmoothStep(.01f, .41f, Mathf.Abs(d)))
                    * (.59f + .41f * Mathf.Sin(u * Mathf.Pi));
                float haze = glow * (.8f + .2f * Mathf.Sin(u * 16f + v * 11f));
                int grain = (int)(Hash((uint)(y * width + x)) >> 31);
                int p = (y * width + x) * 3;
                pixels[p] = (byte)(4 + Mathf.RoundToInt(haze * 8f) + grain);
                pixels[p + 1] = (byte)(7 + Mathf.RoundToInt(haze * 12f) + grain);
                pixels[p + 2] = (byte)(15 + Mathf.RoundToInt(haze * 15f) + grain);
            }
        }

        // Puntos sin halos ni centelleo; los símbolos navegables son mucho más grandes y luminosos.
        for (uint i = 0; i < 1450; i++)
        {
            uint a = Hash(i * 4 + 0x7CAC61u);
            uint b = Hash(i * 4 + 0x7CAC62u);
            uint c = Hash(i * 4 + 0x7CAC63u);
            float x = 2f + ((a >> 8) / 16777216f) * (width - 4f);
            float y = 2f + ((b >> 8) / 16777216f) * (height - 4f);
            float u = x / width;
            float v = y / height;
            float d = Mathf.Abs(v - (.68f - .43f * u + .08f * Mathf.Sin(u * 5f)));
            if (d > .19f && (c & 3u) != 0u)
                continue;

            float magnitude = (c >> 8) / 16777216f;
            float bright = 16f + 48f * magnitude * magnitude;
            int ix = (int)x;
            int iy = (int)y;
            for (int dy = 0; dy <= 1; dy++)
            for (int dx = 0; dx <= 1; dx++)
            {
                float coverage = (1f - Mathf.Abs(x - (ix + dx)))
                    * (1f - Mathf.Abs(y - (iy + dy)));
                int value = Mathf.RoundToInt(bright * coverage);
                int p = ((iy + dy) * width + ix + dx) * 3;
                pixels[p] = (byte)System.Math.Min(77, pixels[p] + value);
                pixels[p + 1] = (byte)System.Math.Min(85, pixels[p + 1] + value);
                pixels[p + 2] = (byte)System.Math.Min(96, pixels[p + 2] + value);
            }
        }

        using var image = Image.CreateFromData(width, height, false, Image.Format.Rgb8, pixels);
        return ImageTexture.CreateFromImage(image);
    }

    private static uint Hash(uint x)
    {
        unchecked
        {
            x ^= x >> 16;
            x *= 0x7FEB352Du;
            x ^= x >> 15;
            x *= 0x846CA68Bu;
            return x ^ (x >> 16);
        }
    }
}
