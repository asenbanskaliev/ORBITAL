using System;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Arte del juego exclusivamente; ninguna lectura de esta capa afecta al vuelo.
    internal bool UseLaunchPlume { get; set; } = true;
    private const int TrailMax = 8;
    private const double SampleInterval = .105, TrailLifetime = 1.65, GroundLifetime = 3.2;
    private readonly (Vec2d Position, double Time, float Power)[] _launchTrail = new (Vec2d, double, float)[TrailMax];
    private int _launchTrailCount, _launchTrailNext;
    private double _launchLastTime, _launchSampleTime, _launchGroundTime, _launchOriginTime;
    private FlightSimulator? _launchPlumeFlight;
    private CelestialBody? _launchPlumeBody;
    private Vec2d _launchGroundAnchor, _launchGroundRadial;
    private float _launchGroundPower;
    internal int LaunchPlumeSamples => _launchTrailCount;
    internal Vec2d LaunchPlumeAnchor => _launchGroundAnchor;

    private void DrawLaunchPlume(FlightSimulator sim, Vec2d reference, Vector2 center, double scale,
        double referenceAngle, float viewportScale, bool hasReachableFuel, Vec2d visualPosition)
    {
        if (_launchPlumeFlight != sim || _launchPlumeBody != sim.CurrentBody || sim.Time < _launchLastTime)
        {
            _launchPlumeFlight = sim;
            _launchPlumeBody = sim.CurrentBody;
            _launchTrailCount = _launchTrailNext = 0;
            _launchGroundPower = 0;
            _launchSampleTime = double.NegativeInfinity;
        }
        _launchLastTime = sim.Time;

        Vec2d position = sim.RigidBody.Position, radial = position.Normalized;
        Vec2d shipUp = Vec2d.FromAngle(sim.RigidBody.Angle + Math.PI / 2);
        // Solo una secuencia atmosférica que nace cerca del terreno. No crea una
        // nube nueva para cada encendido en altitud ni moviendo un ancla ya emitida.
        float power = 0;
        double height = sim.Altitude;
        if (height is >= 0 and < 175 && sim.VerticalSpeed > -3 && Vec2d.Dot(radial, shipUp) > .82)
        {
            foreach (var part in sim.Vessel.Parts)
                if (part.Definition.Thrust > 0)
                    power = Mathf.Max(power, (float)Math.Clamp(
                        VisiblePower(sim, part, hasReachableFuel) / part.Definition.Thrust, 0, 1));
        }

        if (_launchGroundPower > 0 && sim.Time - _launchGroundTime >= GroundLifetime)
        {
            // Si el efecto anterior acabó, un nuevo despegue puede poner otro ancla.
            _launchGroundPower = 0;
            _launchTrailCount = _launchTrailNext = 0;
            _launchSampleTime = double.NegativeInfinity;
        }
        if (power > .01f && height < 34)
        {
            if (_launchGroundPower == 0)
            {
                double surface = sim.World.SurfaceRadiusAt(sim.CurrentBody, radial.AngleRadians);
                _launchGroundRadial = radial;
                _launchOriginTime = sim.Time;
                _launchGroundAnchor = radial * (surface + .08);
            }
            _launchGroundPower = power;
            _launchGroundTime = sim.Time;
        }

        if (_launchGroundPower <= 0) return;
        if (power > .01f && sim.Time - _launchSampleTime >= SampleInterval)
        {
            // Una sola semilla ambiental por muestra y como máximo ocho; va
            // detrás del montaje y queda en el mundo cuando la nave se mueve.
            Vec2d trailingPoint = visualPosition - shipUp * Math.Min(Math.Max(height - .4, 0), 5 + height * .21);
            _launchTrail[_launchTrailNext] = (trailingPoint, sim.Time, power);
            _launchTrailNext = (_launchTrailNext + 1) % TrailMax;
            _launchTrailCount = Math.Min(TrailMax, _launchTrailCount + 1);
            _launchSampleTime = sim.Time;
        }

        Texture2D mask = _launchCloud ??= CreateLaunchCloudTexture();
        float elapsed = (float)(sim.Time - _launchGroundTime);
        float heat = power > .01f ? power : 0f;
        Color warm = new(.95f, .59f, .37f), cool = new(.49f, .52f, .56f);
        // El terreno y la atmósfera del juego corrotan: la nube queda
        // fija al suelo, no fija en el marco inercial de la cámara.
        double angularSpeed = sim.CurrentBody.RotationPeriod == 0 ? 0 : Math.Tau / sim.CurrentBody.RotationPeriod;
        double groundTurn = (sim.Time - _launchOriginTime) * angularSpeed;
        Vec2d groundWorld = _launchGroundAnchor.Rotate(groundTurn);
        Vec2d groundUp = _launchGroundRadial.Rotate(groundTurn);
        Vector2 anchor = ToScreen(groundWorld, reference, center, scale, referenceAngle);
        Vector2 up = (ToScreen(groundWorld + groundUp, reference, center, scale, referenceAngle)
            - anchor).Normalized();
        if (up == Vector2.Zero) return;
        float angle = up.Angle() + Mathf.Pi * .5f;

        // Bultos laterales solapados: base fría densa y luz ámbar concentrada
        // cerca del chorro. La cobertura se abre, no arrastra el punto de origen.
        float plumeAge = (float)Math.Clamp(sim.Time - _launchOriginTime, 0, 2.8);
        float spread = Mathf.Clamp((float)scale * (6.2f + 2.4f * plumeAge + 1.9f * elapsed), 24, 132 * viewportScale);
        float remaining = 1f - Mathf.SmoothStep(0f, (float)GroundLifetime, elapsed);
        DrawSetTransform(anchor, angle);
        for (int i = 0; i < 5; i++)
        {
            int side = i - 2;
            float wave = Mathf.Sin((float)(sim.Time % 64) * 2.15f + i * 1.72f);
            float x = side * .41f * spread + wave * .036f * spread;
            float w = spread * (.57f + .035f * wave);
            float h = spread * (.43f + .058f * wave + (side == 0 ? .09f : 0f));
            Color light = cool.Lerp(warm, heat * (side == 0 ? .84f : Math.Abs(side) == 1 ? .42f : .10f));
            float alpha = remaining * (.42f + .18f * _launchGroundPower);
            DrawTextureRect(mask, new Rect2(x - w, -h, 2 * w, h), false,
                new Color(light.R, light.G, light.B, alpha));
        }
        DrawSetTransform(Vector2.Zero);

        for (int i = _launchTrailCount - 1; i >= 0; i--)
        {
            var sample = _launchTrail[(_launchTrailNext + TrailMax - 1 - i) % TrailMax];
            float age = (float)(sim.Time - sample.Time);
            if (age < 0 || age >= TrailLifetime) continue;
            float spreadAtAge = Mathf.Lerp(.95f, 4.9f, age / (float)TrailLifetime);
            float w = Mathf.Clamp((float)scale * spreadAtAge, 3.5f, 58 * viewportScale);
            Vector2 point = ScreenSample(sample);
            Vector2 next = i > 0
                ? ScreenSample(_launchTrail[(_launchTrailNext + TrailMax - i) % TrailMax])
                : point;
            Vector2 direction = next - point;
            float bodyHeight = w * 1.53f;
            float localAngle = angle;
            if (direction.LengthSquared() > 1)
            {
                // Une muestras vecinas con solape suave, sin convertirse en
                // puntos aislados. El tope evita un rectángulo enorme en warp.
                float gap = Math.Min(direction.Length(), 100 * viewportScale);
                bodyHeight = Math.Max(bodyHeight, 1.48f * gap + w * .55f);
                point += direction.Normalized() * (gap * .40f);
                localAngle = direction.Angle() + Mathf.Pi * .5f;
            }
            Color tint = cool.Lerp(warm, heat * .73f * (1f - age / (float)TrailLifetime));
            float alpha = (.32f + .23f * sample.Power) * (1f - Mathf.SmoothStep(.22f, (float)TrailLifetime, age));
            DrawSetTransform(point, localAngle);
            DrawTextureRect(mask, new Rect2(-w, -bodyHeight * .54f, 2 * w, bodyHeight), false,
                new Color(tint.R, tint.G, tint.B, alpha));

        }
        DrawSetTransform(Vector2.Zero);

        Vector2 ScreenSample((Vec2d Position, double Time, float Power) sample)
        {
            double elapsedSample = sim.Time - sample.Time;
            Vec2d world = sample.Position.Rotate(elapsedSample * angularSpeed);
            return ToScreen(world + world.Normalized * (.8 * elapsedSample), reference, center, scale, referenceAngle);
        }
    }

    private Texture2D? _launchCloud;

    private static Texture2D CreateLaunchCloudTexture()
    {
        const int width = 120, height = 84;
        using Image image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        // Estos pocos lóbulos, pintados a mano, dan borde irregular y volumen
        // aparente sin dependencia, shader extra ni ruido que parpadee.
        (float X, float Y, float R)[] lobes =
        {
            (-.63f,.19f,.32f), (-.43f,-.21f,.33f), (-.18f,-.40f,.35f),
            (.12f,-.47f,.31f), (.38f,-.32f,.34f), (.63f,-.13f,.29f),
            (.65f,.24f,.27f), (.32f,.31f,.42f), (-.10f,.29f,.42f), (-.44f,.24f,.38f),
        };
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float u = 2f * x / (width - 1) - 1, v = 2f * y / (height - 1) - 1;
            float blend = 0, light = 0;
            foreach (var lobe in lobes)
            {
                float dx = u - lobe.X, dy = v - lobe.Y;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float rim = .026f * Mathf.Sin(42f * dx + 18f * dy) * Mathf.Sin(34f * dy - 7f * dx);
                float a = 1 - Mathf.SmoothStep(lobe.R * .42f, lobe.R + rim, r);
                blend = 1 - (1 - blend) * (1 - a * .78f);
                if (a > 0) light = Mathf.Max(light, a * Mathf.Clamp(.66f - dy * .77f - dx * .12f, .37f, .94f));
            }
            float fine = .045f * Mathf.Sin(37f * u + 16f * v) * Mathf.Sin(42f * v + 10f * u);
            float brightness = Mathf.Clamp(.47f + .59f * light + fine, 0, 1);
            float bottom = 1 - Mathf.SmoothStep(.64f, 1f, v);
            image.SetPixel(x, y, new Color(brightness, brightness, brightness, blend * bottom));
        }
        return ImageTexture.CreateFromImage(image);
    }

}
