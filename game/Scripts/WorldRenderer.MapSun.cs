using Godot;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

// Fotografía no incorporada: el aspecto visible se inspira en la fotosfera,
// corona y prominencias del SDO, sin simular llamaradas, calor ni actividad real.
public partial class WorldRenderer
{
    internal const float MapSunMinimumRadius = 45f;
    internal static float MapSunEffectLimit(float radius) => Mathf.Min(radius * .18f, 20f);
    internal bool MapSunEnabled { get; set; } = OS.GetEnvironment("ORS_DIAG_MAP_SUN_OFF") != "1";
    internal bool MapSunUseOriginalPhotosphere { get; set; }
        = OS.GetEnvironment("ORS_DIAG_MAP_SUN_LEGACY_PHOTOSPHERE") == "1";
    internal bool MapSunHasPhotosphereAtlas => _sunPhotosphereAtlas is not null;
    internal double MapSunPhase { get; private set; }
    internal int MapSunTextureBuilds { get; private set; }

    private ImageTexture? _mapSunTexture;
    private Texture2D? _sunPhotosphereAtlas;
    private bool _sunAtlasRequested;
    private FlightSimulator? _mapSunFlight;
    private double _mapSunLastTick;
    private readonly Vector2[] _mapSunArc = new Vector2[23];

    private void DrawMapSun(CelestialBody body, Vector2 center, float radius, Vector2 size)
    {
        if (!MapSunEnabled || body.CodeName != "Sun" || radius < MapSunMinimumRadius
            || !center.IsFinite() || !float.IsFinite(radius)
            || center.X + radius < 0f || center.Y + radius < 0f
            || center.X - radius > size.X || center.Y - radius > size.Y)
            return;

        Texture2D? surface = null;
        if (!MapSunUseOriginalPhotosphere)
        {
            if (!_sunAtlasRequested)
            {
                _sunAtlasRequested = true;
                const string path = "res://Assets/PlanetMaps/sun_photosphere.png";
                if (ResourceLoader.Exists(path))
                    _sunPhotosphereAtlas = ResourceLoader.Load<Texture2D>(path);
                if (_sunPhotosphereAtlas is not null) MapSunTextureBuilds++;
            }
            surface = _sunPhotosphereAtlas;
        }
        if (surface is null)
        {
            if (_mapSunTexture is null)
            {
                _mapSunTexture = MakeMapSunDisc();
                MapSunTextureBuilds++;
            }
            surface = _mapSunTexture;
        }

        // La fase sigue al reloj de simulación, no al reloj de la máquina. Un salto
        // temporal o una pausa no hace parpadear el limbo; al volver, sigue suave.
        double tick = Sim.Time;
        if (!ReferenceEquals(_mapSunFlight, Sim))
        {
            _mapSunFlight = Sim;
            MapSunPhase = tick % 113d;
        }
        else if (!GetTree().Paused && Sim.Warp.Speed <= 5d && tick >= _mapSunLastTick)
            MapSunPhase = (MapSunPhase + System.Math.Min(tick - _mapSunLastTick, .5d)) % 113d;
        _mapSunLastTick = tick;

        float p = (float)(MapSunPhase * Mathf.Tau / 113d);
        float limit = MapSunEffectLimit(radius);
        DrawMapSunCorona(center, radius, limit);
        if (!ReferenceEquals(surface, _sunPhotosphereAtlas) || MapSunUseUncroppedPhotosphere
            || !DrawMapSunLimbRing(center, radius))
            DrawCircle(center, radius, MapSunLimbColor, true, -1, true);
        float e = radius * 2f;
        if (!ReferenceEquals(surface, _sunPhotosphereAtlas) || MapSunUseUncroppedPhotosphere
            || !DrawCroppedMapSunPhotosphere(surface, center, radius))
            DrawTextureRect(surface, new Rect2(center - Vector2.One * radius, Vector2.One * e), false);

        for (int j = 0; j < 4; j++)
        {
            float wobble = j + p;
            float lift = (.50f + .30f * Mathf.Sin(wobble * 2f + j)) * limit;
            float baseAngle = .48f + j * 1.63f + .062f * Mathf.Sin(wobble);
            float width = .185f + .027f * Mathf.Sin(wobble + .7f);
            for (int i = 0; i < _mapSunArc.Length; i++)
            {
                float t = i / (float)(_mapSunArc.Length - 1);
                float angle = baseAngle + width * (2f * t - 1f);
                float loop = Mathf.Sin(t * Mathf.Pi);
                float r = radius - .65f + lift * loop * loop;
                _mapSunArc[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
            }
            float opacity = .41f + .15f * Mathf.Sin(wobble + 1.3f);
            DrawPolyline(_mapSunArc, new Color(1f, .32f, .075f, opacity * .45f), 3f, true);
            DrawPolyline(_mapSunArc, new Color(1f, .65f, .23f, opacity), 1.25f, true);
        }
    }

    private static ImageTexture MakeMapSunDisc()
    {
        const int size = 160;
        var px = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + .5f) * 2f / size - 1f;
            float v = (y + .5f) * 2f / size - 1f;
            float r = Mathf.Sqrt(u * u + v * v);
            if (r > 1f) continue;
            float limb = Mathf.Sqrt(Mathf.Max(0f, 1f - r * r));
            float granular = .65f * SolarGrain(x, y, 4) + .35f * SolarGrain(x, y, 9);
            float activity = Mathf.Sin(15f * u + 2.4f * Mathf.Sin(5.5f * v)) * Mathf.Sin(7f * v + 3f * u);
            float shade = limb * (.73f + .17f * granular + .10f * activity);
            int i = (y * size + x) * 4;
            px[i] = (byte)(227f + 28f * shade);
            px[i + 1] = (byte)(92f + 153f * shade);
            px[i + 2] = (byte)(20f + 130f * shade);
            px[i + 3] = 255;
        }

        using var img = Image.CreateFromData(size, size, false, Image.Format.Rgba8, px);
        return ImageTexture.CreateFromImage(img);

        static float SolarGrain(int x, int y, int step)
        {
            int u = x / step, v = y / step;
            float a = x % step / (float)step, b = y % step / (float)step;
            a *= a * (3f - 2f * a);
            b *= b * (3f - 2f * b);
            return Mathf.Lerp(Mathf.Lerp(Sample(u, v), Sample(u + 1, v), a),
                Mathf.Lerp(Sample(u, v + 1), Sample(u + 1, v + 1), a), b);

            static float Sample(int i, int j)
            {
                unchecked
                {
                    uint h = (uint)(i + 723 * j) * 0x7FEB352Du;
                    h ^= h >> 15;
                    h *= 0x846CA68Bu;
                    return (h >> 8) / 16777216f;
                }
            }
        }
    }
}
