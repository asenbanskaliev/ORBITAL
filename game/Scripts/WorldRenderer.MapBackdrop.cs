using Godot;

namespace Ors.Game;

// Capa puramente visual en coordenadas de pantalla. No usa tiempo, zoom ni objetos del mundo.
public partial class WorldRenderer
{
    private static readonly bool MapBackdropDisabled =
        OS.GetEnvironment("ORS_DIAG_MAP_BACKDROP_OFF") == "1";

    private static readonly bool MapBackdropFirstLook =
        OS.GetEnvironment("ORS_DIAG_MAP_BACKDROP_FIRST_LOOK") == "1";

    private static readonly bool MapBackdropDepth =
        OS.GetEnvironment("ORS_DIAG_MAP_BACKDROP_DEPTH") != "0";

    private ImageTexture? _mapBackdrop;
    internal double MapBackdropBuildMs { get; private set; }
    internal int MapBackdropBuilds { get; private set; }
    internal ImageTexture? MapBackdropTextureForTest => _mapBackdrop;

    internal enum MapSkyMeasureMode { Production, Flat, Replace, Overlay }
    internal MapSkyMeasureMode MapSkyBenchmark { get; set; }
    
    // RGB8 es opaco y cubre todo el lienzo: sustituye el color plano, no se suma
    // otra pasada de pantalla completa. El banco puede restaurar esa pasada.
    private bool DrawMapBackdrop(Vector2 size, Rid? canvas = null)
    {
        if (MapSkyBenchmark == MapSkyMeasureMode.Flat
            || MapBackdropDisabled && MapSkyBenchmark == MapSkyMeasureMode.Production
            || size.X <= 0f || size.Y <= 0f)
            return false;

        if (_mapBackdrop is null)
        {
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            _mapBackdrop = MapBackdropFirstLook ? CreateFirstMapBackdrop() : CreateMapBackdrop(MapBackdropDepth);
            MapBackdropBuildMs = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            MapBackdropBuilds++;
        }
        var rect = new Rect2(Vector2.Zero, size);
        if (canvas is { } item)
        {
            if (MapSkyBenchmark == MapSkyMeasureMode.Overlay)
                RenderingServer.CanvasItemAddRect(item, rect, SkyColor);
            RenderingServer.CanvasItemAddTextureRect(item, rect, _mapBackdrop.GetRid());
        }
        else
        {
            if (MapSkyBenchmark == MapSkyMeasureMode.Overlay)
                DrawRect(rect, SkyColor);
            DrawTextureRect(_mapBackdrop, rect, false);
        }
        return true;
    }

    private static ImageTexture CreateFirstMapBackdrop()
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

    private static ImageTexture CreateMapBackdrop(bool depth)
    {
        const int width = 1280;
        const int height = 720;
        var pixels = new byte[width * height * 3];

        // Contraste atmosférico: un velo ancho y difuso queda detrás del campo
        // existente. Sustracción suave en el centro y luz a los flancos; nada
        // cambia en los márgenes de los mandos ni en las posiciones de estrellas.
        var depthColumns = new float[width];
        var depthRows = new float[height];
        if (depth)
        {
            for (int x = 0; x < width; x++)
            {
                float u = (x + .5f) / width;
                depthColumns[x] = Mathf.SmoothStep(.13f, .29f, u) * (1f - Mathf.SmoothStep(.61f, .77f, u));
            }
            for (int y = 0; y < height; y++)
            {
                float v = (y + .5f) / height;
                depthRows[y] = Mathf.SmoothStep(.24f, .36f, v) * (1f - Mathf.SmoothStep(.68f, .79f, v));
            }
        }

        // La trama se suaviza antes de dibujar: el polvo resta luz localmente,
        // mientras la banda lejana y los huecos no forman una cenefa repetida.
        for (int y = 0; y < height; y++)
        {
            float v = (y + .5f) / height;
            for (int x = 0; x < width; x++)
            {
                float u = (x + .5f) / width;
                float band = GalaxyBand(u, v);
                float drift = .48f * Field(u * 5.2f + 2.4f, v * 6.7f + .2f)
                    + .52f * Field(u * 12.5f + .3f, v * 15.1f + 1.7f);
                float cloud = band * (.7f + .3f * drift);
                float dust = 1f - .64f * RiftWeight(u, v);
                float cool = cloud * dust;
                float warm = cloud * (.38f + .62f * drift);
                float veil = 0f;
                if (depth && depthRows[y] > 0f && depthColumns[x] > 0f)
                {
                    float lowDetail = Field(u * 3.2f + 4f, v * 3.7f + 2.4f);
                    float center = 1f - Mathf.SmoothStep(.08f, .26f, Mathf.Abs(u - .48f) + .5f * Mathf.Abs(v - .49f));
                    veil = depthColumns[x] * depthRows[y] * ((lowDetail - .18f) * 5.5f - 6.5f * center);
                }
                int grain = (int)(Hash((uint)(y * width + x)) >> 31);
                int p = (y * width + x) * 3;
                pixels[p] = (byte)Mathf.Max(2, 4 + Mathf.RoundToInt(cool * 6f + warm * 6f + veil * .44f) + grain);
                pixels[p + 1] = (byte)Mathf.Max(3, 7 + Mathf.RoundToInt(cool * 10f + warm * 3f + veil * .68f) + grain);
                pixels[p + 2] = (byte)(15 + Mathf.RoundToInt(cool * 16f + veil) + grain);
            }
        }

        for (uint i = 0; i < 1670; i++)
        {
            uint a = Hash(i * 4 + 0x7CAC61u);
            uint b = Hash(i * 4 + 0x7CAC62u);
            uint c = Hash(i * 4 + 0x7CAC63u);
            float x = 2f + ((a >> 8) / 16777216f) * (width - 4f);
            float y = 2f + ((b >> 8) / 16777216f) * (height - 4f);
            float u = x / width;
            float v = y / height;
            float density = .22f + .73f * GalaxyBand(u, v) - .18f * RiftWeight(u, v);
            if ((c & 255u) / 256f > density)
                continue;

            // Muchas estrellas discretas, pocas algo mayores; sin cruz, halo ni destello.
            float magnitude = (c >> 8) / 16777216f;
            float flux = 11f + 65f * magnitude * magnitude * magnitude;
            float extent = .72f + .35f * magnitude;
            bool warm = (a & 3u) == 0u;
            int ix = (int)x;
            int iy = (int)y;
            for (int dy = -1; dy <= 2; dy++)
            for (int dx = -1; dx <= 2; dx++)
            {
                float coverage = Mathf.Max(0f, 1f - Mathf.Abs(x - (ix + dx)) / extent)
                    * Mathf.Max(0f, 1f - Mathf.Abs(y - (iy + dy)) / extent);
                if (coverage == 0f)
                    continue;
                float value = flux * coverage;
                int p = ((iy + dy) * width + ix + dx) * 3;
                pixels[p] = (byte)System.Math.Min(80, pixels[p] + Mathf.RoundToInt(value * (warm ? 1f : .82f)));
                pixels[p + 1] = (byte)System.Math.Min(88, pixels[p + 1] + Mathf.RoundToInt(value * .91f));
                pixels[p + 2] = (byte)System.Math.Min(96, pixels[p + 2] + Mathf.RoundToInt(value * (warm ? .78f : 1f)));
            }
        }

        using var image = Image.CreateFromData(width, height, false, Image.Format.Rgb8, pixels);
        return ImageTexture.CreateFromImage(image);
    }

    private static float GalaxyBand(float u, float v)
    {
        float lane = .74f - .53f * u + .08f * Mathf.Sin(u * 5.5f);
        float offset = .07f * (Field(u * 6.3f + 1f, 1.8f) - .5f);
        return 1f - Mathf.SmoothStep(.016f, .32f, Mathf.Abs(v - lane - offset));
    }

    private static float RiftWeight(float u, float v)
    {
        float meander = .70f - .49f * u + .052f * Mathf.Sin(u * 8.6f - 1.1f);
        float stripe = 1f - Mathf.SmoothStep(.012f, .10f, Mathf.Abs(v - meander));
        return stripe * (.22f + .78f * Field(u * 8.7f, v * 6.1f));
    }

    private static float Field(float x, float y)
    {
        int ix = (int)x;
        int iy = (int)y;
        float a = x - ix;
        float b = y - iy;
        a *= a * (3f - 2f * a);
        b *= b * (3f - 2f * b);
        return Mathf.Lerp(Mathf.Lerp(Cell(ix, iy), Cell(ix + 1, iy), a),
            Mathf.Lerp(Cell(ix, iy + 1), Cell(ix + 1, iy + 1), a), b);

        static float Cell(int i, int j) => (Hash((uint)(i + 109 * j + 19817)) >> 8) / 16777216f;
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
