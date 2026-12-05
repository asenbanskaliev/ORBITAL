using System;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.World;

namespace Ors.Game;

// Capas decorativas del cielo de Tierra. No representan humedad, viento,
// meteorología, densidad adicional ni sombras sobre el terreno.
public partial class WorldRenderer
{
    private static readonly bool FlightCloudsOff = OS.GetEnvironment("ORS_DIAG_FLIGHT_CLOUDS_OFF") == "1";
    private const int FlightCloudWidth = 448;
    private const int FlightCloudHeight = 112;
    private const int FlightCloudStrips = 32;
    private const int FlightCloudBands = 2;
    private const int FlightCloudMaxQuads = (FlightCloudStrips + 1) * FlightCloudBands;
    private static readonly int[] FlightCloudIndices = MakeCloudIndices();
    private readonly Vector2[] _flightCloudPoints = new Vector2[FlightCloudMaxQuads * 4];
    private readonly Vector2[] _flightCloudUvs = new Vector2[FlightCloudMaxQuads * 4];
    private readonly Color[] _flightCloudColors = new Color[FlightCloudMaxQuads * 4];
    private FlightCloudAtlas? _flightCloudFar, _flightCloudNear;
    private sealed record FlightCloudAtlas(ImageTexture Texture, Vector2[] Bounds);
    internal bool FlightCloudsDisabledForTest { get; set; }
    internal int FlightCloudDrawsForTest { get; private set; }
    internal int FlightCloudTexturesForTest { get; private set; }

    internal readonly record struct FlightCloudLayer(float Phase, float Top, float Height, float Opacity);

    internal static FlightCloudLayer ResolveFlightCloudLayer(CelestialBody body, Vec2d position, double altitude,
        double time, FlightSkyState sky, bool near)
    {
        if (body.CodeName != "Earth" || body.AtmosphereHeight <= 0 || sky.Thickness <= 0)
            return default;
        float fraction = (float)(Math.Max(altitude, 0) / body.AtmosphereHeight);
        float visible = 1 - (near
            ? Mathf.SmoothStep(.018f, .20f, fraction) : Mathf.SmoothStep(.12f, .43f, fraction));
        float illumination = Mathf.Max(sky.Day, sky.Dusk * .78f);
        // Fracción geográfica, con períodos enteros para que el empalme de la
        // textura coincida al cruzar el meridiano. Deriva visual, no viento físico.
        double surfaceTurns = (position.AngleRadians - body.RotationAt(time)) / Math.Tau;
        double driftPeriod = near ? 310 : 850;
        double phase = surfaceTurns * (near ? 5 : 2) + Math.IEEERemainder(time, driftPeriod) / driftPeriod;
        return new((float)(phase - Math.Floor(phase)), (near ? .25f : .092f) + fraction * (near ? 1.10f : .47f),
            near ? .48f : .42f, visible * sky.Thickness * (near ? .55f : .37f) * (.13f + .87f * illumination));
    }

    private void PaintFlightClouds(CelestialBody body, Vec2d position, double altitude, Vector2 size, FlightSkyState sky)
    {
        if (FlightCloudsOff || FlightCloudsDisabledForTest || body.CodeName != "Earth")
            return;
        for (int i = 0; i < 2; i++)
        {
            bool near = i == 1;
            var layer = ResolveFlightCloudLayer(body, position, altitude, Sim.Time, sky, near);
            if (!(layer.Opacity > .001f) || layer.Top >= 1f) continue;
            ref var texture = ref (near ? ref _flightCloudNear : ref _flightCloudFar);
            if (texture is null)
            {
                texture = CreateFlightCloudTexture(near);
                FlightCloudTexturesForTest++;
            }
            PaintCloudRibbon(size, layer, sky, texture, near);
        }
    }

    private void PaintCloudRibbon(Vector2 size, FlightCloudLayer layer, FlightSkyState sky, FlightCloudAtlas atlas, bool near)
    {
        float seam = 1 - layer.Phase;
        Color left = CloudTint(0, sky, layer.Opacity, near);
        Color middle = CloudTint(seam, sky, layer.Opacity, near);
        Color right = CloudTint(1, sky, layer.Opacity, near);
        int next = 0;
        for (int i = 0; i < FlightCloudStrips; i++)
        for (int band = 0; band < FlightCloudBands; band++)
        {
            Vector2 bounds = atlas.Bounds[i * FlightCloudBands + band];
            if (bounds.Y <= bounds.X) continue;
            float u0 = (float)i / FlightCloudStrips, u1 = (float)(i + 1) / FlightCloudStrips;
            // El mismo atlas y muestreo; evitar pintar los píxeles transparentes
            // que rodean cada grupo de nubes, conservando el margen del filtro.
            if (u0 < layer.Phase)
                PutQuad(u0, Mathf.Min(u1, layer.Phase), 1 - layer.Phase, bounds, middle, right, seam, 1);
            if (u1 > layer.Phase)
                PutQuad(Mathf.Max(u0, layer.Phase), u1, -layer.Phase, bounds, left, middle, 0, seam);
        }
        if (next == 0) return;
        Array.Clear(_flightCloudPoints, next, _flightCloudPoints.Length - next);
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), FlightCloudIndices,
            _flightCloudPoints, _flightCloudColors, _flightCloudUvs, texture: atlas.Texture.GetRid());
        FlightCloudDrawsForTest++;

        void PutQuad(float u0, float u1, float offset, Vector2 bounds, Color first, Color last, float x0, float x1)
        {
            int start = next;
            next += 4;
            float l = u0 + offset, r = u1 + offset;
            float top = (layer.Top + bounds.X * layer.Height) * size.Y;
            float bottom = (layer.Top + bounds.Y * layer.Height) * size.Y;
            _flightCloudPoints[start] = new(l * size.X, top);
            _flightCloudPoints[start + 1] = new(r * size.X, top);
            _flightCloudPoints[start + 2] = new(r * size.X, bottom);
            _flightCloudPoints[start + 3] = new(l * size.X, bottom);
            _flightCloudUvs[start] = new(u0, bounds.X);
            _flightCloudUvs[start + 1] = new(u1, bounds.X);
            _flightCloudUvs[start + 2] = new(u1, bounds.Y);
            _flightCloudUvs[start + 3] = new(u0, bounds.Y);
            _flightCloudColors[start] = first.Lerp(last, Mathf.Clamp((l - x0) / (x1 - x0), 0, 1));
            _flightCloudColors[start + 1] = first.Lerp(last, Mathf.Clamp((r - x0) / (x1 - x0), 0, 1));
            _flightCloudColors[start + 2] = _flightCloudColors[start + 1];
            _flightCloudColors[start + 3] = _flightCloudColors[start];
        }
    }

    private static int[] MakeCloudIndices()
    {
        int[] result = new int[FlightCloudMaxQuads * 6];
        for (int q = 0; q < FlightCloudMaxQuads; q++)
        {
            int i = q * 6, v = q * 4;
            result[i] = v; result[i + 1] = v + 1; result[i + 2] = v + 2;
            result[i + 3] = v; result[i + 4] = v + 2; result[i + 5] = v + 3;
        }
        return result;
    }

    private static Color CloudTint(float x, FlightSkyState sky, float opacity, bool near)
    {
        Color night = new(.22f, .27f, .37f);
        Color day = near ? new(.64f, .73f, .81f) : new(.58f, .70f, .80f);
        var tint = night.Lerp(day, sky.Day);
        float towardSun = 1 - Mathf.SmoothStep(.09f, .80f, Mathf.Abs(x - (.5f + .47f * sky.SunSide)));
        var ochre = new Color(.73f, .48f, .35f);
        tint = tint.Lerp(ochre, sky.Dusk * (.18f + .67f * towardSun));
        tint.A = opacity;
        return tint;
    }

    private static FlightCloudAtlas CreateFlightCloudTexture(bool near)
    {
        var bytes = new byte[FlightCloudWidth * FlightCloudHeight * 4];
        uint seed = near ? 62539U : 89681U;
        for (int y = 0; y < FlightCloudHeight; y++)
        for (int x = 0; x < FlightCloudWidth; x++)
        {
            // Muestras periódicas en X, sin un borde específico en el atlas.
            float u = (float)x / (FlightCloudWidth - 1), v = (float)y / (FlightCloudHeight - 1);
            float relief = FlightCloudField(u, v, near, seed);
            float shelf = near ? .22f * Mathf.Abs(v - .58f) : .15f * Mathf.Abs(v - .55f);
            float coverage = Mathf.SmoothStep(near ? .43f : .41f, near ? .65f : .61f, relief - shelf);
            float edge = Mathf.SmoothStep(.025f, .24f, v) * (1 - Mathf.SmoothStep(.76f, .99f, v));
            float under = Mathf.SmoothStep(.38f, .95f, v);
            // Canto iluminado y base en sombra dentro de la propia nube.
            // Negro puro no: incluso la base refleja luz difusa del cielo.
            float edgeLift = relief - FlightCloudField(u - .012f, v - .08f, near, seed);
            float light = Mathf.Clamp(.87f - .29f * under + .46f * edgeLift + .14f * (relief - .5f), .45f, .98f);
            int i = 4 * (y * FlightCloudWidth + x);
            bytes[i] = bytes[i + 1] = bytes[i + 2] = (byte)Mathf.RoundToInt(light * 255);
            bytes[i + 3] = (byte)Mathf.RoundToInt(coverage * edge * 255);
        }
        using var bitmap = Image.CreateFromData(FlightCloudWidth, FlightCloudHeight, false, Image.Format.Rgba8, bytes);
        var bounds = new Vector2[FlightCloudStrips * FlightCloudBands];
        int stripWidth = FlightCloudWidth / FlightCloudStrips;
        // Teselas más estrechas y dos bandas verticales disjuntas. Se conserva
        // el margen del filtro lineal, incluso al cruzar el borde de una banda.
        // Las bandas nunca se solapan: no se oscurecen por mezclar dos veces.
        for (int strip = 0; strip < FlightCloudStrips; strip++)
        for (int band = 0; band < FlightCloudBands; band++)
        {
            int top = band * FlightCloudHeight / FlightCloudBands;
            int bottom = (band + 1) * FlightCloudHeight / FlightCloudBands;
            int first = FlightCloudHeight, last = -1;
            for (int x = Math.Max(0, strip * stripWidth - 2); x < Math.Min(FlightCloudWidth, (strip + 1) * stripWidth + 2); x++)
            for (int y = Math.Max(0, top - 2); y < Math.Min(FlightCloudHeight, bottom + 2); y++)
            {
                if (bytes[4 * (y * FlightCloudWidth + x) + 3] == 0) continue;
                first = Math.Min(first, y);
                last = Math.Max(last, y);
            }
            if (last >= 0)
                bounds[strip * FlightCloudBands + band] = new Vector2(
                    Math.Max(top, first - 2f) / FlightCloudHeight,
                    Math.Min(bottom, last + 3f) / FlightCloudHeight);
        }
        return new FlightCloudAtlas(ImageTexture.CreateFromImage(bitmap), bounds);
    }

    private static float FlightCloudField(float u, float v, bool near, uint seed)
        => .64f * FlightCloudNoise(u, v, near ? 6 : 8, near ? 4 : 7, seed)
         + .25f * FlightCloudNoise(u, v, 14, near ? 9 : 15, seed + 169U)
         + .11f * FlightCloudNoise(u, v, 31, near ? 18 : 28, seed + 311U);

    private static float FlightCloudNoise(float u, float v, int width, int height, uint seed)
    {
        float x = u * width, y = v * height;
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float dx = Mathf.SmoothStep(0, 1, x - ix), dy = Mathf.SmoothStep(0, 1, y - iy);
        float At(int a, int b)
        {
            int nx = (a % width + width) % width;
            return (Hash(unchecked((uint)(nx * 19349663 + b * 73856093)) ^ seed) >> 8) / 16777216f;
        }
        return Mathf.Lerp(Mathf.Lerp(At(ix, iy), At(ix + 1, iy), dx),
            Mathf.Lerp(At(ix, iy + 1), At(ix + 1, iy + 1), dx), dy);
    }
}
