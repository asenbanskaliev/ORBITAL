using System;
using System.Collections.Generic;
using Godot;
using Ors.Core.Numerics;

namespace Ors.Game;

public partial class WorldRenderer
{
    private ImageTexture? _launchSoilTexture;
    private ImageTexture? _launchSoilLegacyTexture;
    internal bool UseLaunchSoilLayers { get; set; } = true;

    private void DrawDetailedLaunchDeck(Vector2 origin, float angle, float half, float depth, Vector2 screen, float solarX, float daylight, float glow, float glowX)
    {
        float top = Mathf.Clamp(depth * 1.33f, 6, 18);
        float front = Mathf.Clamp(depth * 2.64f, 12, 38);
        // La escala horizontal nunca se limita al viewport. Si el montaje es
        // ancho, lo que no cabe queda fuera de cámara, no fuera del basamento.
        DrawSetTransform(origin, angle);
        float cast = UseLaunchSoilLayers ? -Mathf.Clamp(solarX, -1, 1) * front * 1.65f * daylight : half * .10f;
        // Sombra suave de contacto y proyección opuesta a la luz solar del juego.
        DeckPolygon(new[] { new Vector2(-half * .98f, -1), new Vector2(half * 1.03f, 2),
            new Vector2(half * 1.04f + cast, front * 1.23f), new Vector2(-half * .94f + cast, front * 1.3f) },
            new Color(.034f, .042f, .045f, .32f));
        DeckPolygon(new[] { new Vector2(-half * .99f, 0), new Vector2(half * .99f, 2),
            new Vector2(half * .99f + cast * .5f, front * 1.07f), new Vector2(-half * .95f + cast * .5f, front * 1.07f) },
            new Color(.041f, .048f, .055f, .40f));

        // Losa superior en perspectiva, fascia y canto lateral, propios del
        // juego: no representan un plano técnico de una instalación real.
        DeckPolygon(new[] { new Vector2(-half * .88f, -top), new Vector2(half * .88f, -top),
            new Vector2(half, 0), new Vector2(-half, 0) },
            new Color(.43f, .47f, .50f));
        DeckPolygon(new[] { new Vector2(-half, 0), new Vector2(half, 0),
            new Vector2(half * .90f, front), new Vector2(-half * .90f, front) },
            new Color(.21f, .25f, .28f));
        DeckPolygon(new[] { new Vector2(half * .88f, -top), new Vector2(half, 0),
            new Vector2(half * .9f, front), new Vector2(half * .86f, front * .78f) },
            new Color(.145f, .18f, .21f));
        DeckPolygon(new[] { new Vector2(-half * .99f, 0), new Vector2(half * .99f, 0),
            new Vector2(half * .97f, depth * .58f), new Vector2(-half * .97f, depth * .58f) },
            new Color(.32f, .37f, .40f));

        // La abertura y la parte baja se leen por contraste, sin mover el
        // contacto físico o hacer agujeros de colisión.
        float slot = Mathf.Min(half * .19f, Mathf.Max(11, top * 2.7f));
        DeckPolygon(new[] { new Vector2(-slot * .66f, -top * .98f), new Vector2(slot * .66f, -top * .98f),
            new Vector2(slot, 0), new Vector2(-slot, 0) },
            new Color(.17f, .21f, .24f));
        DeckPolygon(new[] { new Vector2(-slot, 0), new Vector2(slot, 0),
            new Vector2(slot * .82f, front * .76f), new Vector2(-slot * .82f, front * .76f) },
            new Color(.081f, .105f, .132f));
        DeckPolygon(new[] { new Vector2(-slot, 0), new Vector2(-slot * .78f, depth * .42f),
            new Vector2(-slot * .65f, front * .67f), new Vector2(-slot * .82f, front * .76f) },
            new Color(.30f, .34f, .37f));
        DrawLine(new Vector2(slot, 0), new Vector2(slot * .82f, front * .76f),
            new Color(.11f, .14f, .17f), 1.5f, true);

        var lip = new Color(.61f, .66f, .69f, .84f);
        DrawLine(new Vector2(-half * .875f, -top), new Vector2(half * .875f, -top), lip, 1, true);
        DrawLine(new Vector2(-half, -.3f), new Vector2(-slot - 1, -.3f), lip, 1.1f, true);
        DrawLine(new Vector2(slot + 1, -.3f), new Vector2(half * .99f, -.3f), lip, 1.1f, true);
        // Pequeñas juntas, registros, tornillos y señalización mate: pocos
        // contrastes de alto valor para no competir con la llama.
        for (int i = -4; i <= 4; i++)
        {
            if (i == 0) continue;
            float x = i * .196f * half;
            if (Mathf.Abs(x) < slot * 1.25f) continue;
            DrawLine(new Vector2(x * .88f, -top + 1), new Vector2(x, .2f),
                new Color(.25f, .28f, .31f, .88f), .85f, true);
            DrawLine(new Vector2(x, depth * .73f), new Vector2(x * .91f, front * .9f),
                new Color(.15f, .19f, .23f), 1.3f, true);
            if (Mathf.Abs(x) >= slot * 1.65f)
            {
                float band = Mathf.Max(3, Mathf.Min(half * .052f, 14));
                DrawLine(new Vector2(x - band * .64f, -top * .44f), new Vector2(x + band * .51f, -top * .16f),
                    new Color(.76f, .61f, .36f, .67f), Mathf.Max(1.3f, top * .19f), true);
            }
            if (half >= 52 && half < screen.X * 1.5f)
            {
                DrawCircle(new Vector2(x * .94f, front * .31f), Mathf.Max(.65f, depth * .1f),
                    new Color(.42f, .46f, .48f, .72f), true, -1, true);
                DrawLine(new Vector2(x * .95f, front * .71f), new Vector2(x * .95f + 4, front * .71f),
                    new Color(.12f, .17f, .20f, .76f), .9f, true);
            }
        }
        if (UseLaunchSoilLayers && glow > .01f)
        {
            // Reflejo próximo al impacto: sólo colorea la losa; no emite humo.
            // Se corta con la llama aunque la nube visual siga en pantalla.
            for (int i = 0; i < 8; i++)
            {
                float radius = Mathf.Min(half * .83f, (8 - i) * front * .64f);
                float left = Mathf.Max(-half * .89f, glowX - radius);
                float right = Mathf.Min(half * .89f, glowX + radius);
                if (right <= left) continue;
                DrawRect(new Rect2(left, -top * .46f, right - left, top * .77f),
                    new Color(.90f, .43f, .18f, .015f * glow));
            }
        }
        DrawSetTransform(Vector2.Zero);
    }

    private void DeckPolygon(Vector2[] vertices, Color color)
    {
        // Los planos del decorado son abanicos convexos pequeños. Triángulos
        // explícitos evitan que puntos colineales del horizonte provoquen
        // errores del triangulador de CanvasItem al cambiar la cámara.
        for (int i = 1; i < vertices.Length - 1; i++)
        {
            Vector2 a = vertices[0], b = vertices[i], c = vertices[i + 1];
            if (Mathf.Abs((b - a).Cross(c - a)) < .1f) continue;
            DrawPrimitive(new[] { a, b, c }, new[] { color, color, color }, Array.Empty<Vector2>());
        }
    }

    private void DrawLaunchGroundArtwork(Vec2d reference, Vector2 center, double scale, Vec2d site, Vector2 screen, float daylight)
    {
        const int strips = 30;
        double siteAngle = site.AngleRadians;
        double halfAngle = Math.Min(.012, screen.X * .82 / scale / site.Magnitude);
        double offset = reference.AngleRadians;
        var points = new Vector2[strips + 1];
        var dry = new bool[strips + 1];
        for (int i = 0; i <= strips; i++)
        {
            double angle = siteAngle + (i * 2.0 / strips - 1) * halfAngle;
            dry[i] = !Sim.World.IsWaterAt(Sim.CurrentBody, MathUtil.PositiveAngle(angle));
            points[i] = ToScreen(Vec2d.FromAngle(angle, Sim.World.SurfaceRadiusAt(Sim.CurrentBody, MathUtil.PositiveAngle(angle))),
                reference, center, scale, offset);
            points[i].Y += 1.2f;
        }

        if (UseLaunchSoilLayers)
        {
            Vector2 projectedSite = ToScreen(site, reference, center, scale, offset);
            DrawDistantLaunchMeadow(points, dry, projectedSite, center, screen, daylight);
        }
        var soil = UseLaunchSoilLayers
            ? (_launchSoilTexture ??= CreateLayeredLaunchSoilTexture())
            : (_launchSoilLegacyTexture ??= CreateLaunchSoilTexture());
        int first = 0;
        while (first <= strips)
        {
            if (!dry[first++]) continue;
            int start = first - 1;
            while (first <= strips && dry[first]) first++;
            int count = first - start;
            if (count < 2) continue;
            float groundDepth = screen.Y * .54f;
            for (int i = 0; i < count - 1; i++)
            {
                Vector2 a = points[start + i], b = points[start + i + 1];
                if (b.X - a.X <= .08f) continue;
                float u = (float)i / (count - 1), v = (float)(i + 1) / (count - 1);
                var aEnd = a + new Vector2(0, groundDepth);
                var bEnd = b + new Vector2(0, groundDepth);
                Color colorA = Fade(u), colorB = Fade(v);
                float textureA = UseLaunchSoilLayers ? (float)(start + i) / strips : u;
                float textureB = UseLaunchSoilLayers ? (float)(start + i + 1) / strips : v;
                var zero = new Color(1, 1, 1, 0);
                DrawPrimitive(new[] { a, b, bEnd }, new[] { colorA, colorB, zero },
                    new[] { new Vector2(textureA, 0), new Vector2(textureB, 0), new Vector2(textureB, 1) }, soil);
                DrawPrimitive(new[] { a, bEnd, aEnd }, new[] { colorA, zero, zero },
                    new[] { new Vector2(textureA, 0), new Vector2(textureB, 1), new Vector2(textureA, 1) }, soil);
            }
        }
        static Color Fade(float u)
        {
            float alpha = .84f * Mathf.SmoothStep(0, .13f, u) * (1 - Mathf.SmoothStep(.87f, 1, u));
            return new Color(1, 1, 1, alpha);
        }
        // Vegetación de horizonte, no una textura que cubra la plataforma.
        for (int i = 3; i < strips; i += 3)
        {
            if (!dry[i] || Mathf.Abs(points[i].X - center.X) < screen.X * .225f) continue;
            float span = Mathf.Lerp(5, 15, GroundHash(i, 2));
            float height = Mathf.Lerp(2, 6, GroundHash(i, 8));
            var x = points[i];
            DeckPolygon(new[] { x + new Vector2(-span, 0), x + new Vector2(-span * .55f, -height * .69f),
                x + new Vector2(-span * .12f, -height), x + new Vector2(span * .33f, -height * .5f),
                x + new Vector2(span, 0) }, new Color(.26f, .32f, .27f, .74f));
        }
    }

    private void DrawDistantLaunchMeadow(Vector2[] points, bool[] dry, Vector2 site, Vector2 center,
        Vector2 screen, float daylight)
    {
        // Sólo decorado atmosférico local, detrás de la superficie y la nave.
        // Las dos capas se desplazan menos que el terreno cercano con la cámara.
        for (int layer = 0; layer < 2; layer++)
        {
            float parallax = layer == 0 ? .20f : .45f;
            float drift = (site.X - center.X) * parallax;
            float unit = screen.Y / 720;
            Color haze = layer == 0
                ? new Color(.27f, .33f, .365f, .65f)
                : new Color(.255f, .307f, .313f, .84f);
            haze = haze.Lerp(layer == 0
                ? new Color(.42f, .48f, .48f, .65f)
                : new Color(.36f, .42f, .36f, .84f), daylight * .65f);
            for (int i = 0; i + 1 < points.Length; i++)
            {
                if (!dry[i] || !dry[i + 1]) continue;
                Vector2 a = points[i], b = points[i + 1];
                if (b.X - a.X <= .08f) continue;
                float ha = Ridge(a.X), hb = Ridge(b.X);
                DeckPolygon(new[] { a + new Vector2(0, -ha), b + new Vector2(0, -hb), b, a }, haze);
            }

            float Ridge(float x) => unit * (3 + (layer == 0 ? 17 : 10) *
                GroundNoise((x - drift) / screen.X * (layer == 0 ? 6 : 13) + 71, 3 + layer));
        }
    }

    private static ImageTexture CreateLayeredLaunchSoilTexture()
    {
        const int width = 768, height = 320;
        using Image img = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        var clay = new Color(.39f, .29f, .191f);
        var ochre = new Color(.52f, .405f, .277f);
        var chalk = new Color(.49f, .449f, .357f);
        var meadow = new Color(.326f, .383f, .245f);
        var moss = new Color(.274f, .303f, .197f);
        var dusk = new Color(.247f, .235f, .202f);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float u = (float)x / (width - 1), v = (float)y / (height - 1);
            // Varias escalas componen islas/claros antes de añadir grano.
            // La franja pisada se estrecha al fondo y se abre junto al visor.
            float bend = .035f * Mathf.Sin(v * 6f) + .038f * (GroundNoise(15 + v * 3f, 27) - .5f);
            float path = 1 - Mathf.SmoothStep(.027f + .07f * v, .082f + .14f * v, Mathf.Abs(u - .5f - bend));
            float land = .57f * GroundNoise(u * 7.3f + 36f, v * 5.2f + 58f)
                + .27f * GroundNoise(u * 19f + 13, v * 12f + 4)
                + .16f * GroundNoise(u * 52f + 119, v * 34f + 61);
            float flecks = GroundNoise(u * 61f + 52f, v * 49f + 17f);
            float grass = Mathf.SmoothStep(.39f, .61f, land + .15f * (flecks - .5f) - .26f * path);
            float dust = GroundNoise(u * 16f + 38, v * 8f + 9) * .75f + .25f * flecks;
            float gravel = Mathf.SmoothStep(.51f, .74f,
                GroundNoise(u * 24f + 16, v * 14f + 73) * .81f + path * .24f) * (1 - grass);
            Color c = clay.Lerp(ochre, dust * .67f + path * .16f)
                .Lerp(chalk, gravel * .73f)
                .Lerp(moss.Lerp(meadow, .26f + .66f * flecks), grass * .93f);
            // Lomas rasantes con la misma luz superior izquierda del hormigón.
            // Son relieves dibujados dentro del color, no altura ni colisiones.
            float slope = GroundNoise(u * 15f + 90.19f, v * 18f + 24.16f)
                - GroundNoise(u * 15f + 89.81f, v * 18f + 23.84f);
            float swale = GroundNoise(u * 7f + 27f, v * 24f + 48f);
            float light = .12f * slope + .068f * (swale - .5f)
                + .037f * (GroundHash(x, y) - .5f);

            // Cantos dispersos y agrupados por material, más pequeños al fondo.
            // En tierra casi no aparecen; sobre las vetas de grava sí se leen.
            float stone = GroundSpeckle(x, y, 7.5f, 5.3f, gravel, false);
            float blade = GroundSpeckle(x, y, 6.1f, 8.6f, grass, true);
            light += (stone + blade) * Mathf.SmoothStep(.02f, .28f, v);
            c = c.Lerp(dusk, .19f * Mathf.SmoothStep(.68f, 1, v));
            float alpha = .97f - .29f * Mathf.SmoothStep(.62f, 1, v);
            img.SetPixel(x, y, new Color(c.R + light, c.G + light, c.B + light * .84f, alpha));
        }
        return ImageTexture.CreateFromImage(img);
    }

    private static float GroundSpeckle(float x, float y, float sx, float sy, float material, bool grass)
    {
        int ix = (int)(x / sx), iy = (int)(y / sy);
        int seed = grass ? 314 : 729;
        float presence = GroundHash(ix + seed, iy + 123);
        if (presence > (grass ? .46f : .52f) * material) return 0;
        float dx = x / sx - ix - (.24f + .52f * GroundHash(ix + seed, iy + 28));
        float dy = y / sy - iy - (.20f + .56f * GroundHash(ix - 12, iy + seed));
        float radius = .11f + .11f * GroundHash(ix + 70, iy + seed);
        if (grass)
        {
            float r = Mathf.Abs(dx + dy * .36f) + Mathf.Abs(dy) * .32f;
            return .08f * (1 - Mathf.SmoothStep(.04f, radius * .62f, r));
        }
        float d = Mathf.Abs(dx) * .76f + Mathf.Abs(dy) * 1.16f;
        return (.075f - .27f * dy) * (1 - Mathf.SmoothStep(radius * .35f, radius, d));
    }

    private static ImageTexture CreateLaunchSoilTexture()
    {
        const int width = 384, height = 172;
        using Image img = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        var ochre = new Color(.33f, .285f, .213f);
        var moss = new Color(.273f, .31f, .24f);
        var slate = new Color(.19f, .198f, .186f);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float u = (float)x / (width - 1), v = (float)y / (height - 1);
            float bed = .6f * GroundNoise(u * 18f, v * 13f) + .4f * GroundNoise(u * 35f, v * 26f);
            float mossCover = (1 - Mathf.SmoothStep(.04f, .31f, v))
                * Mathf.SmoothStep(.39f, .77f, GroundNoise(u * 23f, v * 8f));
            float layers = .5f + .5f * Mathf.Sin(v * 38f + GroundNoise(u * 9f, v * 3f) * 2.1f);
            Color c = ochre.Lerp(moss, .58f * mossCover)
                .Lerp(slate, Mathf.Clamp(.52f * v + .21f * layers, 0, 1));
            float grain = .036f * (GroundHash(x, y) - .5f)
                + .024f * (GroundNoise(x * .25f, y * .44f) - .5f) + .065f * (bed - .5f);
            if (GroundHash(x + 411, y + 37) > .966f) grain += .047f * (1 - .5f * v);
            img.SetPixel(x, y, new Color(c.R + grain, c.G + grain, c.B + grain, .92f - .53f * v));
        }
        return ImageTexture.CreateFromImage(img);
    }

    private static float GroundNoise(float x, float y)
    {
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float fx = Mathf.SmoothStep(0, 1, x - ix), fy = Mathf.SmoothStep(0, 1, y - iy);
        return Mathf.Lerp(Mathf.Lerp(GroundHash(ix, iy), GroundHash(ix + 1, iy), fx),
            Mathf.Lerp(GroundHash(ix, iy + 1), GroundHash(ix + 1, iy + 1), fx), fy);
    }

    private static float GroundHash(int x, int y)
    {
        unchecked
        {
            uint n = (uint)x * 374761393u + (uint)y * 668265263u + 1367130551u;
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0x00ffffff) / 16777215f;
        }
    }
}
