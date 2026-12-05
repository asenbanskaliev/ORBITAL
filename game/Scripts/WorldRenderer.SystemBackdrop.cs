using System;
using System.Diagnostics;
using Godot;

namespace Ors.Game;

// Una textura original de carta, no una proyección astronómica. Sustituye el
// cielo genérico de Sistema; no suma una segunda pasada ni afecta al vuelo.
public partial class WorldRenderer
{
    internal bool SystemBackdropEnabled { get; set; }
        = OS.GetEnvironment("ORS_DIAG_SYSTEM_BACKDROP_OFF") != "1";
    internal int SystemBackdropBuilds { get; private set; }
    internal double SystemBackdropBuildMs { get; private set; }
    internal ImageTexture? SystemBackdropTexture => _systemBackdrop;
    private ImageTexture? _systemBackdrop;

    private bool DrawSystemBackdrop(Vector2 size)
    {
        if (!SystemView || !SystemExplorerEnabled || !SystemBackdropEnabled
            || MapSkyBenchmark != MapSkyMeasureMode.Production || size.X <= 0f || size.Y <= 0f)
            return false;
        if (_systemBackdrop is null)
        {
            long start = Stopwatch.GetTimestamp();
            _systemBackdrop = CreateSystemBackdrop();
            SystemBackdropBuildMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            SystemBackdropBuilds++;
        }
        DrawTextureRect(_systemBackdrop, new Rect2(Vector2.Zero, size), false);
        return true;
    }

    internal Vector2 ChartOrbitSampleForTest(string code, int step, Vector2 size)
    {
        var frame = GetSystemFrame(size);
        var orbit = Sim.World.Find(code)?.Orbit ?? throw new InvalidOperationException("Órbita de prueba no encontrada.");
        return ProjectSystem(orbit.PositionAt(frame.Time + orbit.Period * step / 128),
            SystemCenter(size), frame, GetSystemOverviewScale(frame, size));
    }

    private static ImageTexture CreateSystemBackdrop()
    {
        const int width = 960, height = 540;
        byte[] rgb = new byte[width * height * 3];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float u = (x + .5f) / width, v = (y + .5f) / height;
            float lane = v - SystemDustLane(u);
            float turbulence = Field(u * 30 + .7f, v * 31 + 3f) * .61f + Field(u * 65, v * 68) * .39f;
            float envelope = Field(u * 9f + 2.4f, v * 11f + 3.8f);
            float fog = Mathf.Exp(-88f * lane * lane) * (.44f + .56f * envelope);
            float rift = Mathf.Exp(-680f * (lane + .035f) * (lane + .035f)) * (1f - turbulence);
            float central = 1f - Mathf.SmoothStep(.13f, .29f, Mathf.Abs(u - .50f));
            float cloud = Mathf.Max(0, fog * (.62f + .38f * turbulence) - .42f * rift)
                * (1f - .29f * central);
            int i = (y * width + x) * 3;
            int grain = (int)(Hash((uint)(i + 12397)) >> 31);
            rgb[i] = (byte)(5 + Mathf.RoundToInt(cloud * 46 + fog * 5) + grain);
            rgb[i + 1] = (byte)(8 + Mathf.RoundToInt(cloud * 42 + fog * 9) + grain);
            rgb[i + 2] = (byte)(17 + Mathf.RoundToInt(cloud * 33 + fog * 11) + grain);
        }

        for (uint j = 0; j < 4200; j++)
        {
            uint a = Hash(j * 7 + 10891), b = Hash(j * 7 + 10893), c = Hash(j * 7 + 10897);
            float x = 1 + (a >> 8) / 16777216f * (width - 3);
            float y = 1 + (b >> 8) / 16777216f * (height - 3);
            float d = y / height - SystemDustLane(x / width);
            float density = .21f + .57f * Mathf.Exp(-115f * d * d);
            if ((c & 255u) / 256f > density) continue;
            float intensity = (c >> 8) / 16777216f;
            float peak = 9f + 46f * intensity * intensity * intensity;
            int ix = (int)x, iy = (int)y;
            for (int dy = 0; dy <= 1; dy++)
            for (int dx = 0; dx <= 1; dx++)
            {
                float flux = peak * (1 - Mathf.Abs(x - ix - dx)) * (1 - Mathf.Abs(y - iy - dy));
                int pos = ((iy + dy) * width + ix + dx) * 3;
                rgb[pos] = (byte)Math.Min(62, rgb[pos] + Mathf.RoundToInt(flux * ((a & 3) == 0 ? 1f : .81f)));
                rgb[pos + 1] = (byte)Math.Min(66, rgb[pos + 1] + Mathf.RoundToInt(flux * .93f));
                rgb[pos + 2] = (byte)Math.Min(75, rgb[pos + 2] + Mathf.RoundToInt(flux));
            }
        }
        using var bitmap = Image.CreateFromData(width, height, false, Image.Format.Rgb8, rgb);
        return ImageTexture.CreateFromImage(bitmap);
    }

    private static float SystemDustLane(float u)
        => .91f - .80f * u + .043f * Mathf.Sin(u * 5.3f) + .032f * (Field(u * 8 + 3, 5) - .5f);
}
