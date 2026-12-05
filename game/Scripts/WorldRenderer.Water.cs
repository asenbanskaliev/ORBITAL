using System;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool DetailedWaterEnabled { get; set; } = true;
    internal int WaterContactEvents { get; private set; }
    internal int WaterDrawCalls { get; private set; }
    internal double WaterContactDisplacedVolume { get; private set; }
    internal float WaterContactStrength => _waterImpact?.Strength ?? 0;
    internal int WaterTextureBuilds { get; private set; }
    internal double LastWaterSunHeight { get; private set; }
    internal double WaterContactAge => _waterImpact is { } hit ? Sim.Time - hit.Time : double.NaN;

    private const float WaterPulseSeconds = 2.45f;
    private FlightSimulator? _waterObserved;
    private CelestialBody? _waterObservedBody;
    private FlightMode _waterPreviousMode;
    private double _waterPreviousTime;
    private WaterImpact? _waterImpact;
    private ImageTexture? _waterTexture;
    private Vector2[] _waterUv = Array.Empty<Vector2>();
    private Color[] _waterTint = Array.Empty<Color>();
    private readonly Vector2[] _waterRipplePoints = new Vector2[25];

    private readonly record struct WaterImpact(double Time, double Longitude, float Strength, float EntryStrength);
    private readonly record struct WaterIllumination(float Height, float Side, float Day, float Dusk);

    // Si se carga una nave ya flotando, cambia la nave o retrocede el reloj no
    // se recrea ningún impacto. La transición observada sólo lee el simulador.
    private void ObserveWaterContact()
    {
        WaterDrawCalls = 0;
        var body = Sim.CurrentBody;
        double now = Sim.Time;
        bool same = ReferenceEquals(Sim, _waterObserved) && ReferenceEquals(body, _waterObservedBody);
        if (!same || now < _waterPreviousTime)
        {
            _waterImpact = null;
            WaterContactDisplacedVolume = 0;
        }
        else if (now > _waterPreviousTime && Sim.Mode == FlightMode.Splashed
            && _waterPreviousMode is FlightMode.Physics or FlightMode.Landed && WaterRadius(body) is not null)
        {
            double angle = Sim.RigidBody.Position.AngleRadians;
            if (OceanSurface.HasWaves(body))
            {
                if (Sim.OceanContactTime is double contact && Sim.OceanContactLongitude is double longitude
                    && contact >= _waterPreviousTime && contact <= now
                    && double.IsFinite(Sim.LastImpactSpeed) && Sim.LastImpactSpeed > .05)
                {
                    float strength = Mathf.Clamp(Mathf.Sqrt((float)Sim.LastImpactSpeed) / 3.2f, .26f, 1.6f);
                    _waterImpact = new(contact, longitude, strength, strength);
                    WaterContactDisplacedVolume = 0;
                    WaterContactEvents++;
                }
            }
            else if (Sim.World.IsWaterAt(body, angle))
            {
                double speed = _waterPreviousMode == FlightMode.Physics ? Sim.LastImpactSpeed : 1.0;
                if (double.IsFinite(speed) && speed > .05)
                {
                    float strength = Mathf.Clamp(Mathf.Sqrt((float)speed) / 3.2f, .26f, 1.6f);
                    _waterImpact = new(now, angle - body.RotationAt(now), strength, strength);
                    WaterContactEvents++;
                }
            }
        }

        // La espuma lee el pico del núcleo, no genera fuerzas ni depende del
        // número de cuadros entre la entrada y el primer dibujo.
        if (_waterImpact is { } hit && Sim.OceanContactTime == hit.Time)
        {
            WaterContactDisplacedVolume = Sim.OceanImpactPeakVolume;
            float contribution = (float)(.10 * Math.Cbrt(Sim.OceanImpactPeakVolume)
                + .12 * Math.Sqrt(Sim.OceanImpactPeakVolumeRate));
            _waterImpact = hit with { Strength = Mathf.Clamp(hit.EntryStrength + contribution, .26f, 1.6f) };
        }

        _waterObserved = Sim;
        _waterObservedBody = body;
        _waterPreviousTime = now;
        _waterPreviousMode = Sim.Mode;
    }

    private WaterIllumination IlluminateWater(CelestialBody body, double angle)
    {
        Vec2d sun = Sim.World.Root.SolarSystemPosition(Sim.Time) - body.SolarSystemPosition(Sim.Time);
        Vec2d radial = Vec2d.FromAngle(angle);
        Vec2d ray = sun.Normalized;
        float height = ray == Vec2d.Zero ? 0.7f : (float)Vec2d.Dot(radial, ray);
        float side = (float)Vec2d.Dot(radial.Perpendicular, ray);
        float day = Mathf.SmoothStep(-0.15f, 0.65f, height);
        float dusk = Mathf.SmoothStep(-0.26f, 0.0f, height) * (1f - Mathf.SmoothStep(0.10f, 0.48f, height));
        LastWaterSunHeight = height;
        return new(height, side, day, dusk);
    }

    private void PaintWater(Vector2[] outline, CelestialBody body, Vec2d ship, Vector2 center,
        double scale, double seaRadius, double closureRadius)
    {
        if (!DetailedWaterEnabled || center.X < 1 || center.Y < 1)
        {
            DrawColoredPolygon(outline, WaterColor);
            return;
        }

        int surfaceCount = outline.Length - 2;
        var light = IlluminateWater(body, ship.AngleRadians);
        _waterTexture ??= BuildWaterTexture();
        if (PaintNearWater(body, ship, center, scale, seaRadius, light))
        {
            PaintWaterPulse(body, ship, center, scale, light);
            return;
        }
        if (_waterUv.Length != outline.Length)
        {
            _waterUv = new Vector2[outline.Length];
            _waterTint = new Color[outline.Length];
        }

        float shift = 0.12f * Mathf.Sin(WaterPhase(0.37)) + 0.032f * Mathf.Sin(WaterPhase(0.79));
        float top = 0.008f + 0.010f * (1 + Mathf.Sin(WaterPhase(0.68)));
        float bottom = top + (float)((seaRadius - closureRadius) * scale / (center.Y * 1.3));
        float specularCenter = 0.50f + light.Side * 0.34f;
        Color cold = new(0.30f, 0.37f, 0.56f);
        Color noon = new(0.81f, 0.96f, 0.98f);
        var ambient = cold.Lerp(noon, light.Day);
        var amber = new Color(1.0f, 0.83f, 0.43f);

        for (int i = 0; i < outline.Length; i++)
        {
            float x = Mathf.Clamp(outline[i].X / (2 * center.X), -0.5f, 1.5f);
            float reflect = Mathf.Exp(-8.5f * (x - specularCenter) * (x - specularCenter));
            float hot = light.Dusk * reflect;
            Color tint = ambient.Lerp(amber, hot * 0.67f);
            float intensity = (0.86f + 0.19f * reflect) * (0.86f + 0.14f * light.Day);
            _waterTint[i] = new(tint.R * intensity, tint.G * intensity, tint.B * intensity);
            _waterUv[i] = new(.0007f + Mathf.Clamp(0.20f + 0.57f * x + shift, 0, 1) * .4986f, i < surfaceCount ? top : bottom);
        }

        DrawPolygon(outline, _waterTint, _waterUv, _waterTexture);
        WaterDrawCalls++;

        // Crestas rasantes cortas: parten del borde real sin subir la superficie
        // y quedan debajo del terreno de costa que se dibuja a continuación.
        for (int i = 6; i + 2 < surfaceCount; i += 9)
        {
            Vector2 a = outline[i], b = outline[i + 2];
            if (b.X < 0 || a.X > center.X * 2 || a.Y > center.Y * 2 || b.DistanceTo(a) < 2)
                continue;
            float crest = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(i * 0.33f - WaterPhase(1.9)), 3.0f);
            float alpha = crest * (0.07f + 0.15f * light.Day + 0.08f * light.Dusk);
            if (alpha < 0.035f)
                continue;
            Color color = new Color(0.62f, 0.81f, 0.86f).Lerp(new Color(0.88f, 0.72f, 0.52f), light.Dusk);
            DrawLine(a + Vector2.Down, a.Lerp(b, 0.48f + 0.45f * crest) + Vector2.Down, WithAlpha(color, alpha), 1.0f, true);
            WaterDrawCalls++;
        }

        if (light.Dusk > 0.03f && Sim.AltitudeAboveSeaLevel < 3500)
            PaintDuskGleam(outline, surfaceCount, center, specularCenter, light.Dusk);
        PaintWaterPulse(body, ship, center, scale, light);
    }

    private float WaterPhase(double frequency) => (float)((Sim.Time * frequency) % Math.Tau);

    private void PaintDuskGleam(Vector2[] outline, int surfaceCount, Vector2 center, float azimuth, float dusk)
    {
        float mid = center.X * 2 * azimuth;
        // Sólo pequeñas facetas discontinuas en la dirección del Sol; la
        // amplitud se ensancha y cae hacia primer plano, no pinta todo el mar.
        for (int i = 0; i < 13; i++)
        {
            float depth = i / 12f;
            float radius = 13 + depth * 65;
            float x = mid + radius * Mathf.Sin(2.78f * i + WaterPhase(.57));
            int j = 0;
            while (j + 1 < surfaceCount && outline[j + 1].X < x)
                j++;
            if (j + 1 >= surfaceCount || outline[j].X > x || outline[j + 1].X <= outline[j].X)
                continue;
            float y = Mathf.Lerp(outline[j].Y, outline[j + 1].Y, (x - outline[j].X) / (outline[j + 1].X - outline[j].X));
            float glint = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(i * 2.73f - WaterPhase(1.48)), 1.6f);
            float alpha = dusk * (1 - 0.55f * depth) * (.023f + .17f * glint);
            if (alpha < .024f)
                continue;
            Vector2 start = new(x, y + 2.5f + depth * depth * center.Y * .42f);
            DrawLine(start, start + new Vector2((3f + glint * 8f) * (1 + depth), -.20f),
                new Color(.83f, .56f, .31f, alpha), 1.1f, true);
            WaterDrawCalls++;
        }
    }

    private ImageTexture BuildWaterTexture()
    {
        // Textura de autoría propia, generada una vez. La profundidad separa
        // las crestas en primer plano y las comprime en el horizonte.
        // No hay shader de cómputo, lectura del framebuffer ni simulación.
        const int width = 384, height = 192;
        const int atlasWidth = width * 2;
        var rgb = new byte[atlasWidth * height * 3];
        for (int iy = 0; iy < height; iy++)
        {
            float v = iy / (height - 1f);
            float depth = Mathf.Sqrt(v);
            float bands = 24.0f * Mathf.Log(1 + 8.5f * v);
            for (int ix = 0; ix < width; ix++)
            {
                float x = ix / (width - 1f) * Mathf.Tau;
                float curve = 1.48f * Mathf.Sin(4 * x + v * 11) + 0.80f * Mathf.Sin(10 * x - v * 28)
                    + .24f * Mathf.Sin(19 * x + v * 27);
                float ripple = 0.5f + 0.5f * Mathf.Cos(bands + curve);
                float crest = Mathf.Pow(ripple, 14);
                float fragment = Mathf.SmoothStep(0.42f, 0.87f,
                    0.50f + .28f * Mathf.Sin(16 * x + v * 38) + .18f * Mathf.Cos(27 * x - v * 53));
                float scatter = .56f + .36f * Mathf.Sin(37 * x + v * 93 + .62f * Mathf.Cos(3 * x));
                float cross = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(bands * 0.68f - 3 * x - curve * 0.81f), 5);
                float sheen = crest * fragment * (0.43f + 0.33f * depth) * scatter + 0.045f * cross;
                float horizon = Mathf.Exp(-v * 8.0f);
                int p = (iy * atlasWidth + ix) * 3;
                rgb[p] = WaterByte(0.050f + 0.14f * horizon + 0.19f * sheen);
                rgb[p + 1] = WaterByte(0.165f + 0.21f * horizon + 0.28f * sheen);
                rgb[p + 2] = WaterByte(0.242f + 0.20f * horizon + 0.34f * sheen);

                // Segunda mitad del atlas: canales curvos y cortados por
                // manchas independientes, no una textura de franjas rectas.
                float u = ix / (width - 1f);
                float bend = WaveAtlasNoise(u * 7f + 16, v * 8f + 8);
                float patch = WaveAtlasNoise(u * 24f + 40, v * 17f + 16);
                float depthScale = Mathf.Log(1 + 8.5f * v) * 14.5f;
                float field = depthScale + (bend - .5f) * 7f + (patch - .5f) * 1.6f;
                float crestDetail = Mathf.Pow(.5f + .5f * Mathf.Cos(field), 7)
                    * Mathf.SmoothStep(.32f, .73f, patch);
                float trough = Mathf.Pow(.5f + .5f * Mathf.Cos(field + 1.45f), 2)
                    * Mathf.SmoothStep(.27f, .78f, WaveAtlasNoise(u * 16f + 12, v * 16f + 4));
                float lace = WaveAtlasNoise(u * 66 + 19, v * 44 + 21);
                float relief = .87f - .34f * trough + .26f * crestDetail + .11f * (bend - .5f)
                    + .08f * (lace - .5f) + .022f * (WaterFacetSeed(ix + 851 * iy) - .5f);
                p += width * 3;
                rgb[p] = WaterByte(relief * .93f);
                rgb[p + 1] = WaterByte(relief);
                rgb[p + 2] = WaterByte(relief * 1.015f);
            }
        }
        using var img = Image.CreateFromData(atlasWidth, height, false, Image.Format.Rgb8, rgb);
        WaterTextureBuilds++;
        return ImageTexture.CreateFromImage(img);
    }

    private static float WaveAtlasNoise(float x, float y)
    {
        int ix = (int)x, iy = (int)y;
        float a = Mathf.SmoothStep(0, 1, x - ix), b = Mathf.SmoothStep(0, 1, y - iy);
        int n = ix + iy * 739;
        return Mathf.Lerp(Mathf.Lerp(WaterFacetSeed(n), WaterFacetSeed(n + 1), a),
            Mathf.Lerp(WaterFacetSeed(n + 739), WaterFacetSeed(n + 740), a), b);
    }

    private static byte WaterByte(float x) => (byte)(255 * Mathf.Clamp(x, 0, 1));
    private static Color WithAlpha(Color c, float alpha) => new(c.R, c.G, c.B, alpha);

    private bool WaterFrame(CelestialBody body, Vec2d ship, Vector2 center, double scale,
        out Vector2 origin, out float age, out float size)
    {
        origin = default;
        age = size = 0;
        if (_waterImpact is not { } hit || WaterRadius(body) is not double radius)
            return false;
        age = (float)(Sim.Time - hit.Time);
        if (age < 0 || age > WaterPulseSeconds)
            return false;
        double angle = hit.Longitude + body.RotationAt(Sim.Time);
        double lift = UseLocalWaves(Sim, scale) ? WaterWaveLift(body, radius, angle, Sim.Time) : 0;
        origin = ToScreen(Vec2d.FromAngle(angle, radius + lift), ship, center, scale, ship.AngleRadians);
        size = Mathf.Clamp((float)scale, 7f, 44f) * hit.Strength;
        return new Rect2(-125, -125, center.X * 2 + 250, center.Y * 2 + 250).HasPoint(origin);
    }

    private void PaintWaterPulse(CelestialBody body, Vec2d ship, Vector2 center, double scale, WaterIllumination light)
    {
        if (!WaterFrame(body, ship, center, scale, out var origin, out var age, out var size))
            return;

        var foam = new Color(0.44f, 0.72f, 0.79f).Lerp(new Color(0.94f, 0.84f, 0.70f), light.Dusk * 0.65f);
        float visible = 0.30f + 0.61f * light.Day + 0.09f * light.Dusk;
        for (int ring = 0; ring < 3; ring++)
        {
            float time = age - ring * 0.17f;
            if (time < 0 || time > 1.85f)
                continue;
            float spread = Mathf.Sqrt(time + 0.06f);
            float wide = size * (0.35f + spread * 2.30f);
            float deep = 1.2f + wide * 0.085f;
            for (int i = 0; i < _waterRipplePoints.Length; i++)
            {
                float a = i / 24f * Mathf.Tau;
                float irregular = 1 + .044f * Mathf.Sin(3 * a + ring * 1.5f + time);
                _waterRipplePoints[i] = origin + new Vector2(wide * Mathf.Cos(a) * irregular,
                    1.0f + deep + Mathf.Sin(a) * deep);
            }
            float alpha = Mathf.Pow(1 - time / 1.85f, 1.75f) * visible * (0.70f - ring * 0.12f);
            DrawPolyline(_waterRipplePoints, WithAlpha(foam, alpha), 1.0f + (1f - time / 1.85f), true);
            WaterDrawCalls++;
        }

        float spreadFoam = size * (0.34f + 1.2f * Mathf.Sqrt(age + 0.05f));
        float amount = Mathf.Pow(1 - Mathf.Clamp(age / 1.8f, 0, 1), 2) * visible;
        if (amount <= 0.025f)
            return;
        for (int i = 0; i < 12; i++)
        {
            float f = i / 11f * 2 - 1;
            float x = f * spreadFoam + Mathf.Sin(i * 4.1f + age * 3f) * size * 0.12f;
            float y = 2.2f + 4f * Mathf.Abs(Mathf.Cos(i * 0.94f + age));
            var pos = origin + new Vector2(x, y);
            float length = 1 + size * (0.10f + 0.08f * Mathf.Abs(Mathf.Sin(i * 3.63f)));
            DrawLine(pos, pos + new Vector2(length, -0.30f), WithAlpha(foam, amount * (0.38f + (i % 3) * .19f)), 1.3f, true);
            WaterDrawCalls++;
        }
    }

    private void PaintWaterSpray(CelestialBody body, Vec2d ship, Vector2 center, double scale)
    {
        if (!DetailedWaterEnabled || !WaterFrame(body, ship, center, scale, out var origin, out var age, out var size)
            || age > 0.93f)
            return;
        var light = IlluminateWater(body, ship.AngleRadians);
        Color pale = new Color(0.67f, 0.87f, 0.92f).Lerp(new Color(0.93f, 0.77f, 0.58f), light.Dusk * 0.8f);
        float visibility = 0.29f + 0.65f * light.Day + 0.06f * light.Dusk;
        for (int i = 0; i < 20; i++)
        {
            float launch = i % 4 * .025f;
            float t = age - launch;
            if (t <= 0)
                continue;
            float spread = i / 19f * 2f - 1f;
            float feather = 0.8f + 0.25f * Mathf.Sin(i * 2.4f);
            float speedX = size * spread * (2.1f + Mathf.Abs(Mathf.Sin(i * .83f)) * 1.34f);
            float speedY = size * (2.4f + 1.4f * (1f - Mathf.Abs(spread))) * feather;
            float height = speedY * t - size * 4.8f * t * t;
            if (height <= 0)
                continue;
            Vector2 p = origin + new Vector2(speedX * t, -height);
            float alpha = visibility * Mathf.Pow(1 - t / .95f, 1.25f);
            float radius = Mathf.Clamp(size * .055f * feather, .75f, 2.1f);
            if (t < .38f)
            {
                var tail = p - new Vector2(speedX, -speedY + size * 9.6f * t) * 0.030f;
                DrawLine(tail, p, WithAlpha(pale, alpha * 0.57f), radius, true);
                WaterDrawCalls++;
            }
            DrawCircle(p, radius, WithAlpha(pale, alpha * .9f), true);
            WaterDrawCalls++;
        }
    }
}
