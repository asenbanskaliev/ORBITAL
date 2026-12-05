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

    // Solo añade el collar visible cuando ambas huellas ya comparten la
    // cara completa desde el centro. Nunca salva huecos reales ni parejas
    // que el dibujo ortográfico no representa.
    internal static bool RecoveryMountFits(PartInstance chute, PartInstance capsule) =>
        chute.Definition.Id == "parachute_2x1" && capsule.Definition.Id == "capsule_small"
        && chute.Attached && capsule.Attached && chute.Rotation == 0 && capsule.Rotation == 0
        && chute.CustomColor is null && capsule.CustomColor is null
        && System.Math.Abs(chute.GridX - capsule.GridX) < 1e-8
        && System.Math.Abs(chute.GridY - (capsule.GridY + capsule.Definition.Height)) < 1e-8;

    private void DrawRecoveryMount(Vessel vessel, PartInstance part, Vector2[] corners, Color tint)
    {
        if (part.Definition.Id != "parachute_2x1" || part.Rotation != 0 || part.CustomColor is not null)
            return;

        foreach (var support in vessel.Parts)
        {
            if (!RecoveryMountFits(part, support)) continue;
            Vector2 lip = (corners[0] + corners[1]) * .5f;
            Vector2 across = corners[1] - corners[0];
            Vector2 inboard = corners[0] - corners[3];
            DrawColoredPolygon(
                [
                    lip - across * .176f - inboard * .024f,
                    lip + across * .176f - inboard * .024f,
                    lip + across * .135f + inboard * .14f,
                    lip - across * .135f + inboard * .14f,
                ],
                new Color(.41f, .43f, .39f) * tint);
            DrawLine(lip - across * .15f + inboard * .032f,
                     lip + across * .15f + inboard * .032f,
                     new Color(.56f, .56f, .50f) * tint, 1f, true);
            return;
        }
    }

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
