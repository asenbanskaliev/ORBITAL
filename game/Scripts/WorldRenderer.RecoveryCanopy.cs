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
        (chute.Definition.Id is "parachute_2x1" or RecoveryClusterPrototype.Id) && capsule.Definition.Id == "capsule_small"
        && chute.Attached && capsule.Attached && chute.Rotation == 0 && capsule.Rotation == 0
        && chute.CustomColor is null && capsule.CustomColor is null
        && System.Math.Abs(chute.GridX - capsule.GridX) < 1e-8
        && System.Math.Abs(chute.GridY - (capsule.GridY + capsule.Definition.Height)) < 1e-8;

    private void DrawRecoveryMount(Vessel vessel, PartInstance part, Vector2[] corners, Color tint)
    {
        if (part.Definition.Id is not ("parachute_2x1" or RecoveryClusterPrototype.Id) || part.Rotation != 0 || part.CustomColor is not null)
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

    internal bool ShowLegacyRecoveryCanvasForAudit { get; set; }
    private Texture2D? _legacyRecoveryCanvasTexture;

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

        bool full = ParachuteRules.PhaseOf(sim) == ParachutePhase.Full;
        if (ShowLegacyRecoveryCanvasForAudit)
        {
            DrawLegacyRecoveryCanvas((corners[0] + corners[2]) * .5f, axis, scale, full);
            return;
        }

        // Una campana por unidad desplegada. Si hay varias, se escalonan
        // ligeramente en abanico; esto no modifica el arrastre ni la trayectoria.
        // El centro de huella queda dentro del paquete encastrado incluso
        // si el borde superior de su dibujo deja un pequeño receso.
        Vector2 anchor = (corners[0] + corners[2]) * .5f;
        Vector2 fanAcross = new(-axis.Y, axis.X);
        int count = 0, index = 0;
        bool passedSelf = false;
        foreach (var other in sim.Vessel.Parts)
        {
            if (!RecoveryCanopyVisible(sim, other)) continue;
            count++;
            if (other.Id == part.Id) { passedSelf = true; continue; }
            float offset = (ProjectPack(other) - anchor).Dot(fanAcross);
            if (offset < -.1f || (Mathf.Abs(offset) <= .1f && !passedSelf)) index++;
        }
        float rank = index - (count - 1) * .5f;
        float phase = (float)(sim.Time % 40) * 1.26f + index * 1.73f;
        float fan = Mathf.Clamp(rank * .55f, -.75f, .75f);
        float drift = Mathf.Sin(phase * .70f + .30f) * .066f;
        Vector2 cordAxis = axis.Rotated(fan + drift);
        Vector2 canopyAxis = cordAxis.Rotated(
            Mathf.Clamp(rank * .07f, -.16f, .16f) + .09f * Mathf.Sin(phase - .40f));
        Vector2 across = new(-canopyAxis.Y, canopyAxis.X);

        float width = Mathf.Clamp((float)scale * (full ? 10.1f : 4.55f), 18, full ? 338 : 153);
        if (count > 1) width *= .78f;
        float airFit = AvailableRecoveryRoom(anchor, cordAxis, GetViewportRect().Size);
        width = Mathf.Max(12f, Mathf.Min(width, airFit / (full ? 1.04f : 1.58f)));
        float height = width * (full ? .45f : .59f)
            * (1f + .027f * Mathf.Sin(phase * 1.70f + .8f));
        float cord = width * (full ? .59f : .98f) * (1f + .04f * Mathf.Abs(rank));
        Vector2 skirt = anchor + cordAxis * cord;

        // Los ramales parten de dos puntos del paquete y se abren hacia la falda.
        // Se dibujan antes de la lona y de la nave, no por encima del casco.
        Vector2 attach = (corners[3] - corners[2]) * .065f;
        for (int i = 0; i < 9; i++)
        {
            float u = (i - 4f) / 4f;
            Vector2 root = anchor + attach * Mathf.Sign(u);
            Vector2 tip = skirt + across * (width * .465f * u)
                + canopyAxis * (height * (.055f + .145f * u * u));
            Color line = new(.83f, .84f, .83f, i % 2 == 0 ? .65f : .49f);
            DrawLine(root, tip, line, 1f, true);
        }
        _recoveryCanvasTexture ??= GD.Load<Texture2D>("res://Assets/Flight/Recovery/canopy.svg");
        if (_recoveryCanvasTexture is not Texture2D canvas) return;
        DrawSetTransform(skirt, canopyAxis.Angle() + Mathf.Pi * .5f);
        DrawTextureRect(canvas, new Rect2(-width * .5f, -height, width, height), false);
        DrawSetTransform(Vector2.Zero);

        Vector2 ProjectPack(PartInstance p)
        {
            var body = sim.RigidBody;
            bool swapped = p.Rotation % 2 != 0;
            double w = swapped ? p.Definition.Height : p.Definition.Width;
            double h = swapped ? p.Definition.Width : p.Definition.Height;
            var d = new Vec2d(p.GridX + w * .5, p.GridY + h * .5) - body.LocalCenterOfMass;
            double c = System.Math.Cos(body.Angle), sn = System.Math.Sin(body.Angle);
            var position = body.Position + new Vec2d(d.X * c - d.Y * sn, d.X * sn + d.Y * c);
            return ToScreen(position, reference, center, scale, referenceAngle);
        }
    }

    private static float AvailableRecoveryRoom(Vector2 p, Vector2 axis, Vector2 viewport)
    {
        const float epsilon = .01f;
        float left = viewport.X * .12f, right = viewport.X * .88f;
        float top = viewport.Y * .105f, bottom = viewport.Y * .82f;
        float x = Mathf.Abs(axis.X) <= epsilon ? float.PositiveInfinity
            : ((axis.X > 0 ? right : left) - p.X) / axis.X;
        float y = Mathf.Abs(axis.Y) <= epsilon ? float.PositiveInfinity
            : ((axis.Y > 0 ? bottom : top) - p.Y) / axis.Y;
        return Mathf.Max(20f, Mathf.Min(x, y));
    }

    private void DrawLegacyRecoveryCanvas(Vector2 anchor, Vector2 axis, double scale, bool full)
    {
        Vector2 across = new(-axis.Y, axis.X);
        float width = Mathf.Clamp((float)scale * (full ? 6.4f : 2.8f), 18, full ? 188 : 90);
        float height = width * .40f;
        Vector2 skirt = anchor + axis * Mathf.Clamp((float)scale * 4.1f, 27, 128);
        for (int i = 0; i <= 4; i++)
            DrawLine(anchor, skirt + across * (width * (.5f - i * .25f)), new Color(.78f, .74f, .60f, .83f), 1f, true);
        _legacyRecoveryCanvasTexture ??= GD.Load<Texture2D>("res://Assets/Flight/Recovery/canopy-anterior.svg");
        if (_legacyRecoveryCanvasTexture is not Texture2D canvas) return;
        DrawSetTransform(skirt, axis.Angle() + Mathf.Pi * .5f);
        DrawTextureRect(canvas, new Rect2(-width * .5f, -height, width, height), false);
        DrawSetTransform(Vector2.Zero);
    }
}
