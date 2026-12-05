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
        double scale, double referenceAngle)
    {
        if (scale < 3 || sim.Mode != FlightMode.Physics || !sim.Vessel.HasControl)
            return;

        Ors.Core.Physics.RigidBody2D body = sim.RigidBody;
        double cos = System.Math.Cos(body.Angle), sin = System.Math.Sin(body.Angle);
        bool hasReachableFuel = sim.Vessel.HasReachableFuel;

        foreach (PartInstance part in sim.Vessel.Parts)
        {
            double power = VisiblePower(sim, part, hasReachableFuel);
            if (!(power > 0) || !(part.Definition.Thrust > 0)) continue;
            // El núcleo actual aplica empuje axial a piezas rotadas; no se
            // inventa aquí una salida visual que contradiga esa simulación.
            double width = part.Rotation % 2 == 0 ? part.Definition.Width : part.Definition.Height;
            // El labio pintado acaba justo dentro de la huella de estos SVG.
            // Se mueve únicamente el origen luminoso, no se mueve el motor.
            double inset = ShowCivilFlightArt && part.CustomColor is null && part.Rotation == 0
                && part.Definition.Id is ("engine_hawk" or "engine_kolibri")
                && System.Math.Min(width, part.Definition.Height) * scale >= 9
                ? part.Definition.Height / 32.0 : 0;
            Vec2d mouth = new(part.GridX + width * .5, part.GridY + inset);
            Vec2d tail = Vec2d.FromAngle(-System.Math.PI / 2 - part.GimbalAngle);
            Vector2 origin = Project(mouth);
            Vector2 axis = (Project(mouth + tail) - origin).Normalized();
            if (axis == Vector2.Zero) continue;
            Vector2 side = new(-axis.Y, axis.X);
            float strength = (float)System.Math.Clamp(power / part.Definition.Thrust, 0, 1);
            float radius = Mathf.Clamp((float)(width * scale) * .22f, 1, 25);
            float length = Mathf.Clamp(radius * (2.1f + 3.2f * strength), 4, 117);
            Texture2D texture = _flightExhaustTexture ??= CreateFlightExhaustTexture();
            DrawSetTransform(origin, axis.Angle() - Mathf.Pi * .5f);
            DrawTextureRect(texture, new Rect2(-radius * 1.65f, 0, radius * 3.3f, length),
                false, new Color(1, 1, 1, .62f + .38f * strength));
            DrawSetTransform(Vector2.Zero);
        }

        Vector2 Project(Vec2d local)
        {
            Vec2d d = local - body.LocalCenterOfMass;
            var rotated = new Vec2d(d.X * cos - d.Y * sin, d.X * sin + d.Y * cos);
            return ToScreen(body.Position + rotated, reference, center, scale, referenceAngle);
        }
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
