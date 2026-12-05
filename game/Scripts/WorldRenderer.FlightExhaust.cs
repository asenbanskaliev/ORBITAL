using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Efecto del juego: no estima temperatura ni representa un motor concreto.
    // La llama sigue el estado que usa el núcleo y se dibuja antes del fuselaje.
    internal static double VisiblePower(FlightSimulator sim, PartInstance part, bool hasReachableFuel)
    {
        if (sim.Mode != FlightMode.Physics || !sim.Vessel.HasControl || !part.Attached
            || !part.IsEngine || !part.EngineOn || part.StageIndex != sim.Vessel.ActiveStageIndex)
            return 0;
        return part.Definition.SolidFuel
            ? BoosterRules.Thrust(part)
            : hasReachableFuel ? part.EffectiveThrust(sim.Throttle) : 0;
    }

    private void DrawFlightExhaust(FlightSimulator sim, Vec2d reference, Vector2 center,
        double scale, double referenceAngle, Vec2d visualPosition)
    {
        if (scale < 3 || sim.Mode != FlightMode.Physics || !sim.Vessel.HasControl)
            return;

        Ors.Core.Physics.RigidBody2D body = sim.RigidBody;
        double cos = System.Math.Cos(body.Angle), sin = System.Math.Sin(body.Angle);
        bool hasReachableFuel = sim.Vessel.HasReachableFuel;

        bool inAir = !UseLegacyFlightExhaust && sim.AirDensity > 0;
        float viewportScale = Mathf.Clamp(GetViewportRect().Size.Y / 720f, .55f, 2f);
        if (inAir && ShowGroundExhaustVapor && UseLaunchPlume)
            DrawLaunchPlume(sim, reference, center, scale, referenceAngle, viewportScale, hasReachableFuel, visualPosition);
        if (inAir && ShowGroundExhaustVapor && !UseLaunchPlume)
        {
            if (_groundVaporFlight != sim || _groundVaporBody != sim.CurrentBody || sim.Time < _groundVaporTime)
            {
                _groundVaporFlight = sim;
                _groundVaporBody = sim.CurrentBody;
                _groundVaporStrength = 0;
            }

            Vec2d radial = body.Position.Normalized;
            // Solo emisión estética: mantiene el anclaje en suelo cuando
            // cesa el motor; no cambia estado de vuelo ni se guarda.
            if (sim.Altitude is >= 0 and < 34 && sim.VerticalSpeed > -3
                && Vec2d.Dot(radial, Vec2d.FromAngle(body.Angle + System.Math.PI / 2)) > .82)
            {
                float emission = 0;
                foreach (PartInstance part in sim.Vessel.Parts)
                {
                    if (part.Definition.Thrust <= 0) continue;
                    float candidate = (float)System.Math.Clamp(
                        VisiblePower(sim, part, hasReachableFuel) / part.Definition.Thrust, 0, 1);
                    emission = Mathf.Max(emission, candidate);
                }
                float strength = emission * (1 - Mathf.SmoothStep(12, 34, (float)sim.Altitude));
                if (strength > .01f)
                {
                    _groundVaporTime = sim.Time;
                    _groundVaporStrength = strength;
                    _groundVaporRadial = radial;
                }
            }

            // Usa tiempo simulado: pausar mantiene la nube, acelerar el reloj
            // la consume; nunca hereda el vapor una nave o un cuerpo distinto.
            float life = (float)(sim.Time - _groundVaporTime);
            if (_groundVaporStrength > 0 && life is >= 0 and < GroundVaporLifetime)
                DrawGroundExhaustVapor(sim, _groundVaporRadial, reference, center, scale,
                    referenceAngle, _groundVaporStrength, viewportScale, life);
        }

        int activeJets = 0;
        if (!UseLegacyFlightExhaust)
            foreach (PartInstance part in sim.Vessel.Parts)
                if (VisiblePower(sim, part, hasReachableFuel) > 0) activeJets++;

        foreach (PartInstance part in sim.Vessel.Parts)
        {
            double power = VisiblePower(sim, part, hasReachableFuel);
            if (!(power > 0) || !(part.Definition.Thrust > 0)) continue;
            // El núcleo actual aplica empuje axial a piezas rotadas; no se
            // inventa aquí una salida visual que contradiga esa simulación.
            double width = part.Rotation % 2 == 0 ? part.Definition.Width : part.Definition.Height;
            Vec2d mouth = new(part.GridX + width * .5, part.GridY);
            Vec2d tail = Vec2d.FromAngle(-System.Math.PI / 2 - part.GimbalAngle);
            Vector2 origin = Project(mouth);
            Vector2 axis = (Project(mouth + tail) - origin).Normalized();
            if (axis == Vector2.Zero) continue;
            float strength = (float)System.Math.Clamp(power / part.Definition.Thrust, 0, 1);
            float radius = Mathf.Clamp((float)(width * scale) * .22f, 1, 25);
            DrawSetTransform(origin, axis.Angle() - Mathf.Pi * .5f);
            if (UseLegacyFlightExhaust)
            {
                float oldLength = Mathf.Clamp(radius * (2.1f + 3.2f * strength), 4, 117);
                Texture2D texture = _flightExhaustTexture ??= CreateFlightExhaustTexture();
                DrawTextureRect(texture, new Rect2(-radius * 1.65f, 0, radius * 3.3f, oldLength),
                    false, new Color(1, 1, 1, .62f + .38f * strength));
            }
            else
            {
                // Solo aspecto. La densidad del juego selecciona una paleta y
                // silueta, no representa expansión ni calcula gases reales.
                float tempo = (float)(sim.Time % 1024) * 21f + (part.Id % 37) * .73f;
                float pulse = 1 + .033f * Mathf.Sin(tempo) + .022f * Mathf.Sin(tempo * 1.91f + .4f);
                float nozzle = (float)(width * scale);
                // En racimo se reserva espacio entre penachos; no modifica
                // la longitud (lectura del mando) ni el ancho de las piezas.
                float spacing = activeJets > 1 ? .82f : 1f;
                float span = Mathf.Clamp(nozzle * (inAir ? 1.12f : 1.50f) * spacing,
                    5, 76 * viewportScale * spacing);
                float length = Mathf.Clamp(nozzle * (1.50f + 3.3f * strength) * pulse, 8, 184 * viewportScale);
                Texture2D texture = inAir
                    ? UseLaunchPlume ? _atmosphericPlume ??= CreateAtmosphericPlume()
                        : _flightExhaustAir ??= CreateReadableExhaustTexture(true)
                    : _flightExhaustVacuum ??= CreateReadableExhaustTexture(false);
                if (inAir && UseLaunchPlume)
                {
                    span *= 1f + .035f * Mathf.Sin(tempo * .69f + .5f);
                    if (LaunchSiteVisible && sim.Altitude < 65)
                    {
                        Vec2d radial = body.Position.Normalized;
                        double groundRadius = sim.World.SurfaceRadiusAt(sim.CurrentBody, MathUtil.PositiveAngle(radial.AngleRadians));
                        Vector2 ground = ToScreen(radial * groundRadius, reference, center, scale, referenceAngle);
                        float gap = (ground - origin).Dot(axis);
                        // No se pinta la llama atravesando el hormigón: en su
                        // lugar queda la pequeña luz inicial mezclada con humo.
                        length = Mathf.Min(length, Mathf.Max(3 * viewportScale, gap + 3 * viewportScale));
                    }
                }
                DrawTextureRect(texture, new Rect2(-span / 2, 0, span, length), false,
                    new Color(1, 1, 1, .68f + .29f * strength));
            }
            DrawSetTransform(Vector2.Zero);
        }

        Vector2 Project(Vec2d local)
        {
            Vec2d d = local - body.LocalCenterOfMass;
            var rotated = new Vec2d(d.X * cos - d.Y * sin, d.X * sin + d.Y * cos);
            return ToScreen(visualPosition + rotated, reference, center, scale, referenceAngle);
        }
    }

    // La versión anterior se conserva solo para la comparación nativa A/B.
    internal bool UseLegacyFlightExhaust { get; set; }
    private Texture2D? _flightExhaustAir;
    private Texture2D? _flightExhaustVacuum;

    private Texture2D? _atmosphericPlume;

    // Ilustración propia: llama irregular y estratificada, sin parámetros físicos.
    private static Texture2D CreateAtmosphericPlume()
    {
        const int width = 72, height = 172;
        using Image image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        var edge = new Color(.86f, .22f, .065f);
        var gold = new Color(1f, .54f, .20f);
        var ivory = new Color(1f, .965f, .81f);
        for (int y = 0; y < height; y++)
        {
            float t = (float)y / (height - 1);
            float wave = .59f * Mathf.Sin(t * 37f) + .27f * Mathf.Sin(t * 77f + 1.8f)
                + .14f * Mathf.Sin(t * 149f + .4f);
            float envelope = .48f + .32f * Mathf.Sin(t * Mathf.Pi * .71f)
                - .37f * Mathf.SmoothStep(.61f, 1, t) + .086f * wave * t;
            float drift = t * (.095f * Mathf.Sin(t * 14f) + .062f * Mathf.Sin(t * 42f));
            float fade = 1 - Mathf.SmoothStep(.49f, .99f, t);
            float coreReach = 1 - Mathf.SmoothStep(.16f, .76f, t);
            for (int x = 0; x < width; x++)
            {
                float u = 2f * x / (width - 1) - 1;
                float crossWave = Mathf.Sin(32f * t + u * 8.5f)
                    * Mathf.Sin(79f * t - u * 9.2f + .6f);
                float dist = Mathf.Abs(u - drift - .048f * t * crossWave);
                float sheath = 1 - Mathf.SmoothStep(envelope * .30f, envelope, dist);
                float core = (1 - Mathf.SmoothStep(.063f, .30f * (1 - .24f * t), dist))
                    * coreReach * (.86f + .14f * wave);
                float vein = (.5f + .5f * crossWave) * sheath * (1 - core) * .17f;
                Color rgb = edge.Lerp(gold, Mathf.Clamp(.17f + .66f * sheath + vein, 0, 1))
                    .Lerp(ivory, Mathf.Clamp(core + .3f * vein, 0, 1));
                float a = Mathf.Clamp((.53f * sheath + .63f * core + vein) * fade
                    * (.87f + .10f * wave + .06f * crossWave), 0, 1);
                image.SetPixel(x, y, new Color(rgb.R, rgb.G, rgb.B, a));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static Texture2D CreateReadableExhaustTexture(bool inAir)
    {
        const int width = 64, height = 144;
        using Image image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        var fringe = inAir ? new Color(.86f, .29f, .09f) : new Color(.33f, .50f, .74f);
        var body = inAir ? new Color(1f, .44f, .13f) : new Color(.86f, .77f, .63f);
        var tip = inAir ? new Color(1, .90f, .71f) : new Color(.98f, .97f, .89f);
        for (int y = 0; y < height; y++)
        {
            float t = (float)y / (height - 1);
            float end = Mathf.SmoothStep(inAir ? .47f : .52f, 1, t);
            float expand = Mathf.SmoothStep(0, .56f, t);
            float silhouette = inAir ? .55f + .19f * expand : .47f + .48f * expand;
            float drift = .035f * t * Mathf.Sin(t * 21);
            float coreEnd = 1 - Mathf.SmoothStep(.30f, .81f, t);
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Abs(2f * x / (width - 1) - 1 - drift);
                float core = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(dx / (.42f - .20f * t), 2)), 1.6f) * coreEnd;
                float wing = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(dx / silhouette, 2)), 2.4f);
                Color pixel = fringe.Lerp(body, Mathf.Clamp(wing * .80f + core * .13f, 0, 1))
                    .Lerp(tip, .91f * core);
                pixel.A = Mathf.Clamp((wing * (inAir ? .43f : .33f) + core * .68f) * (1 - end), 0, 1);
                image.SetPixel(x, y, pixel);
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    internal bool ShowGroundExhaustVapor { get; set; } = true;
    private Texture2D? _groundExhaustVapor;
    private FlightSimulator? _groundVaporFlight;
    private Ors.Core.World.CelestialBody? _groundVaporBody;
    private double _groundVaporTime;
    private float _groundVaporStrength;
    private Vec2d _groundVaporRadial;
    internal const float GroundVaporLifetime = 1.75f;

    private void DrawGroundExhaustVapor(FlightSimulator sim, Vec2d radial, Vec2d reference, Vector2 center,
        double scale, double referenceAngle, float strength, float viewportScale, float life)
    {
        double surfaceRadius = sim.World.SurfaceRadiusAt(sim.CurrentBody, MathUtil.PositiveAngle(radial.AngleRadians));
        Vector2 anchor = ToScreen(radial * (surfaceRadius + .08), reference, center, scale, referenceAngle);
        Vector2 up = (ToScreen(radial * (surfaceRadius + 1), reference, center, scale, referenceAngle)
            - anchor).Normalized();
        if (up == Vector2.Zero) return;
        float range = Mathf.Clamp((float)scale * (3.4f + strength * 2.4f), 12, 118 * viewportScale);
        float fade = 1 - Mathf.SmoothStep(0, GroundVaporLifetime, life);
        float visible = fade * strength;
        range *= 1 + .26f * life;
        if (visible < .01f) return;
        Texture2D mask = _groundExhaustVapor ??= CreateGroundExhaustVapor();
        float t = (float)(sim.Time % 1024) * 2.5f;
        DrawSetTransform(anchor, up.Angle() + Mathf.Pi * .5f);
        for (int i = 0; i < 3; i++)
        {
            float sway = Mathf.Sin(t + i * 1.8f);
            float x = ((i - 1) * .52f + .11f * sway) * range;
            float radius = range * (.61f + .07f * Mathf.Cos(t * .6f + i));
            float height = range * (.34f + .08f * Mathf.Sin(t + i));
            var color = i == 1
                ? new Color(.96f, .84f, .71f, visible * (.20f + .40f * strength))
                : new Color(.78f, .78f, .77f, visible * (.14f + .29f * strength));
            DrawTextureRect(mask, new Rect2(x - radius, -height, radius * 2, height), false, color);
        }
        DrawSetTransform(Vector2.Zero);
    }

    private static Texture2D CreateGroundExhaustVapor()
    {
        const int width = 64, height = 40;
        using Image mask = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        for (int y = 0; y < height; y++)
        {
            float row = (float)y / (height - 1);
            for (int x = 0; x < width; x++)
            {
                float col = (float)x / (width - 1);
                float soft = 0;
                for (int i = 0; i < 5; i++)
                {
                    float q = (col - (.19f + i * .155f)) / (.24f - .023f * (i % 2));
                    float v = (row - (.54f + .12f * Mathf.Cos(i * 2.1f))) / (.43f - .044f * (i % 3));
                    soft = 1 - (1 - soft) * (1 - Mathf.SmoothStep(0, .90f, 1 - q * q - v * v));
                }
                float edges = Mathf.SmoothStep(0, .09f, col) * (1 - Mathf.SmoothStep(.91f, 1, col)) *
                    Mathf.SmoothStep(0, .10f, row) * (1 - Mathf.SmoothStep(.88f, 1, row));
                float curl = .87f + .13f * Mathf.Sin(row * 12f + Mathf.Cos(col * 22f) * 1.5f);
                mask.SetPixel(x, y, new Color(1, 1, 1, soft * edges * curl));
            }
        }
        return ImageTexture.CreateFromImage(mask);
    }

    private Texture2D? _flightExhaustTexture;

    // Textura de autor, solo apariencia: un centro claro, bordes suaves y
    // caída de luz progresiva. No es un modelo de gases, calor ni motor real.
    private static Texture2D CreateFlightExhaustTexture()
    {
        const int width = 64, height = 128;
        using Image image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        var warm = new Color(.68f, .31f, .15f);
        var pale = new Color(.99f, .92f, .80f);
        for (int y = 0; y < height; y++)
        {
            float t = (float)y / (height - 1);
            float fade = 1 - Mathf.SmoothStep(.11f, 1, t);
            float envelope = .30f + .64f * Mathf.SmoothStep(0, .35f, t);
            float drift = .10f * t * Mathf.Sin(t * 9f);
            for (int x = 0; x < width; x++)
            {
                float across = (2f * x / (width - 1) - 1f - drift) / envelope;
                float weight = Mathf.Clamp(1 - across * across, 0, 1);
                float core = Mathf.Pow(weight, 5f) * (1 - Mathf.SmoothStep(.04f, .60f, t));
                Color pixel = warm.Lerp(pale, core);
                pixel.A = fade * Mathf.Pow(weight, 2.4f) * (.44f + .48f * core);
                image.SetPixel(x, y, pixel);
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

}
