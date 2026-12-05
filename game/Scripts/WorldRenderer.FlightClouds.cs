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
    private static readonly int[] FlightCloudIndices = { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };
    private readonly Vector2[] _flightCloudPoints = new Vector2[8];
    private readonly Vector2[] _flightCloudUvs = new Vector2[8];
    private readonly Color[] _flightCloudColors = new Color[8];
    private ImageTexture? _flightCloudFar, _flightCloudNear;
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

    private void PaintCloudRibbon(Vector2 size, FlightCloudLayer layer, FlightSkyState sky, ImageTexture texture, bool near)
    {
        float seam = (1 - layer.Phase) * size.X;
        float top = layer.Top * size.Y, bottom = (layer.Top + layer.Height) * size.Y;
        PutQuad(0, 0, seam, layer.Phase, 1);
        PutQuad(4, seam, size.X, 0, layer.Phase);
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), FlightCloudIndices,
            _flightCloudPoints, _flightCloudColors, _flightCloudUvs, texture: texture.GetRid());
        FlightCloudDrawsForTest++;

        void PutQuad(int start, float left, float right, float u, float v)
        {
            _flightCloudPoints[start] = new(left, top);
            _flightCloudPoints[start + 1] = new(right, top);
            _flightCloudPoints[start + 2] = new(right, bottom);
            _flightCloudPoints[start + 3] = new(left, bottom);
            _flightCloudUvs[start] = new(u, 0);
            _flightCloudUvs[start + 1] = new(v, 0);
            _flightCloudUvs[start + 2] = new(v, 1);
            _flightCloudUvs[start + 3] = new(u, 1);
            _flightCloudColors[start] = CloudTint(left / size.X, sky, layer.Opacity, near);
            _flightCloudColors[start + 1] = CloudTint(right / size.X, sky, layer.Opacity, near);
            _flightCloudColors[start + 2] = _flightCloudColors[start + 1];
            _flightCloudColors[start + 3] = _flightCloudColors[start];
        }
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

    private static ImageTexture CreateFlightCloudTexture(bool near)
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
        return ImageTexture.CreateFromImage(bitmap);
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
