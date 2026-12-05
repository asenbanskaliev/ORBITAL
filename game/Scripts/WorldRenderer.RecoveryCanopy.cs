using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class WorldRenderer
{
    private Texture2D? _recoveryCanvasTexture;

    internal static bool RecoveryCanopyVisible(FlightSimulator sim, PartInstance part) =>
        part.Attached && part.ParachuteDeployed && part.Definition.Id == "parachute_2x1"
        && sim.Mode == FlightMode.Physics && sim.CurrentBody.Atmosphere is not null
        && sim.AirDensity > ParachuteRules.MinDensity;

    private void DrawRecoveryCanopy(FlightSimulator sim, PartInstance part, Vector2[] corners,
        Vec2d reference, Vector2 center, double scale, double referenceAngle)
    {
        if (ShortSideOf(corners) < 3 || !RecoveryCanopyVisible(sim, part))
            return;

        var upstream = -CoRotation.AirRelativeVelocity(sim.CurrentBody, sim.RigidBody.Position, sim.RigidBody.Velocity);
        if (upstream.SqrMagnitude < 1e-10) return;
        var axis = (ToScreen(reference + upstream.Normalized, reference, center, scale, referenceAngle)
            - center).Normalized();
        if (axis == Vector2.Zero) return;

        Vector2 anchor = (corners[0] + corners[2]) * .5f;
        Vector2 across = new(-axis.Y, axis.X);
        bool full = ParachuteRules.PhaseOf(sim) == ParachutePhase.Full;
        float width = Mathf.Clamp((float)scale * (full ? 6.4f : 2.8f), 18, full ? 188 : 90);
        float height = width * .40f;
        float cord = Mathf.Clamp((float)scale * 4.1f, 27, 128);
        Vector2 skirt = anchor + axis * cord;
        for (int i = 0; i <= 4; i++)
            DrawLine(anchor, skirt + across * (width * (.5f - i * .25f)), new Color(.78f, .74f, .60f, .83f), 1f, true);
        _recoveryCanvasTexture ??= GD.Load<Texture2D>("res://Assets/Flight/Recovery/canopy.svg");
        if (_recoveryCanvasTexture is not Texture2D canvas) return;
        DrawSetTransform(skirt, axis.Angle() + Mathf.Pi * .5f);
        DrawTextureRect(canvas, new Rect2(-width * .5f, -height, width, height), false);
        DrawSetTransform(Vector2.Zero);
    }
}
