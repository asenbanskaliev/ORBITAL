using System.Collections.Generic;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class WorldRenderer
{
    private Texture2D? _recoveryCanvasTexture;
    private readonly Dictionary<int, Vector2> _recoveryLastAxes = new();
    private readonly List<RecoveryCanopyPoseMark> _recoveryCanopyMarks = new();
    private FlightSimulator? _recoveryVisualFlight;
    private double _recoveryContactTime = double.NaN;

    internal readonly record struct RecoveryCanopyPoseMark(Vector2 Anchor, Vector2 Skirt, float Width, float Alpha);
    internal IReadOnlyList<RecoveryCanopyPoseMark> RecoveryCanopyMarks => _recoveryCanopyMarks;

    private void BeginRecoveryCanopyPass(FlightSimulator sim)
    {
        _recoveryCanopyMarks.Clear();
        if (!ReferenceEquals(_recoveryVisualFlight, sim))
        {
            _recoveryLastAxes.Clear();
            _recoveryContactTime = double.NaN;
            _recoveryVisualFlight = sim;
        }
        if (sim.Mode == FlightMode.Splashed && _recoveryLastAxes.Count > 0)
        {
            if (double.IsNaN(_recoveryContactTime)) _recoveryContactTime = sim.Time;
        }
        else
        {
            if (sim.Mode != FlightMode.Physics || !double.IsNaN(_recoveryContactTime))
                _recoveryLastAxes.Clear();
            _recoveryContactTime = double.NaN;
        }
    }

    private bool RecoveryCanopyCollapsing(FlightSimulator sim, PartInstance part) =>
        sim.Mode == FlightMode.Splashed && !double.IsNaN(_recoveryContactTime)
        && sim.Time >= _recoveryContactTime && sim.Time - _recoveryContactTime < 2.2
        && part.Attached && part.ParachuteDeployed && _recoveryLastAxes.ContainsKey(part.Id);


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

    // El revestimiento solo cubre la holgura visual del perfil cónico cuando
    // el soporte, la cápsula y el paquete ya comparten las caras correctas.
    internal static int RecoverySupportSide(PartInstance support, PartInstance capsule, PartInstance pack)
    {
        if (support.Definition.Id != "strut_1x1" || capsule.Definition.Id != "capsule_small"
            || pack.Definition.Id != "parachute_2x1" || !support.Attached || !capsule.Attached
            || !pack.Attached || support.Rotation != 0 || capsule.Rotation != 0 || pack.Rotation != 0
            || support.CustomColor is not null || capsule.CustomColor is not null || pack.CustomColor is not null
            || support.GridY != capsule.GridY + 1 || pack.GridY != support.GridY + 1)
            return 0;
        if (support.GridX == capsule.GridX - 1 && pack.GridX == capsule.GridX - 2)
            return 1;
        if (support.GridX == capsule.GridX + 2 && pack.GridX == capsule.GridX + 2)
            return -1;
        return 0;
    }

    private bool DrawRecoverySupport(Vessel vessel, PartInstance support, Vector2[] corners, Color tint)
    {
        if (!ShowRecoveryArt || !ShowRecoveryExterior || support.Definition.Id != "strut_1x1"
            || ShortSideOf(corners) < 9)
            return false;
        int direction = 0;
        foreach (var capsule in vessel.Parts)
        {
            if (capsule.Definition.Id != "capsule_small") continue;
            foreach (var pack in vessel.Parts)
            {
                direction = RecoverySupportSide(support, capsule, pack);
                if (direction != 0) break;
            }
            if (direction != 0) break;
        }
        if (direction == 0) return false;

        Vector2 center = (corners[0] + corners[2]) * .5f;
        Vector2 inside = (corners[1] - corners[0]) * direction;
        Vector2 up = corners[3] - corners[0];
        Vector2 P(float x, float y) => center + inside * x + up * y;
        DrawColoredPolygon(
            [P(-.49f,.50f), P(.10f,.50f), P(.99f,.12f), P(1.05f,-.20f),
             P(.29f,-.40f), P(-.37f,-.35f), P(-.49f,-.16f)],
            new Color(.40f,.43f,.40f) * tint);
        DrawColoredPolygon(
            [P(-.46f,.48f), P(.09f,.48f), P(.93f,.11f), P(.79f,.01f), P(.04f,.29f), P(-.46f,.30f)],
            new Color(.69f,.70f,.63f) * tint);
        DrawLine(P(-.35f,-.29f), P(.30f,-.31f), new Color(.25f,.28f,.26f) * tint, 1f, true);
        DrawLine(P(.29f,-.31f), P(.98f,-.16f), new Color(.25f,.28f,.26f) * tint, 1f, true);
        DrawCircle(P(-.21f,.09f), Mathf.Max(1f, inside.Length()*.036f), new Color(.24f,.27f,.24f) * tint);
        DrawCircle(P(.13f,.06f), Mathf.Max(1f, inside.Length()*.032f), new Color(.28f,.30f,.27f) * tint);
        return true;
    }

    internal bool ShowLegacyRecoveryCanvasForAudit { get; set; }
    private Texture2D? _legacyRecoveryCanvasTexture;

    private void DrawRecoveryCanopy(FlightSimulator sim, PartInstance part, Vector2[] corners,
        Vec2d reference, Vector2 center, double scale, double referenceAngle)
    {
        bool collapsing = RecoveryCanopyCollapsing(sim, part);
        if (ShortSideOf(corners) < 3 || (!collapsing && !RecoveryCanopyVisible(sim, part)))
            return;

        Vector2 axis;
        if (collapsing)
            axis = _recoveryLastAxes[part.Id];
        else
        {
            var upstream = -CoRotation.AirRelativeVelocity(sim.CurrentBody, sim.RigidBody.Position, sim.RigidBody.Velocity);
            if (upstream.SqrMagnitude < 1e-10) return;
            axis = (ToScreen(reference + upstream.Normalized, reference, center, scale, referenceAngle)
                - center).Normalized();
            if (axis == Vector2.Zero) return;
            _recoveryLastAxes[part.Id] = axis;
        }

        bool full = collapsing || ParachuteRules.PhaseOf(sim) == ParachutePhase.Full;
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
            if (!RecoveryCanopyVisible(sim, other) && !RecoveryCanopyCollapsing(sim, other)) continue;
            count++;
            if (other.Id == part.Id) { passedSelf = true; continue; }
            float offset = (ProjectPack(other) - anchor).Dot(fanAcross);
            if (offset < -.1f || (Mathf.Abs(offset) <= .1f && !passedSelf)) index++;
        }
        float rank = index - (count - 1) * .5f;
        // Fases independientes, pero reloj de simulación común: congelar el
        // vuelo congela las telas y no se modifica ninguna fuerza.
        float phase = (float)(sim.Time % 1000) * (1.19f + .07f * index) + index * 2.07f;
        float fan = Mathf.Clamp(rank * .60f, -.91f, .91f);
        float drift = Mathf.Sin(phase * .70f + .30f) * .096f;
        Vector2 cordAxis = axis.Rotated(fan + drift);
        Vector2 canopyAxis = cordAxis.Rotated(
            Mathf.Clamp(rank * .07f, -.16f, .16f) + .13f * Mathf.Sin(phase - .40f));
        Vector2 across = new(-canopyAxis.Y, canopyAxis.X);

        float width = Mathf.Clamp((float)scale * (full ? 10.1f : 4.55f), 18, full ? 338 : 153);
        if (count > 1) width *= count == 2 ? .72f : .56f;
        float airFit = AvailableRecoveryRoom(anchor, cordAxis, GetViewportRect().Size);
        width = Mathf.Max(12f, Mathf.Min(width, airFit / (full ? (count > 1 ? 1.86f : 1.12f) : 1.72f)));
        float height = width * (full ? .45f : .59f)
            * (1f + .055f * Mathf.Sin(phase * 1.70f + .8f));
        float cord = width * (full ? (count > 1 ? 1.24f : .62f) : 1.06f)
            * (1f + .07f * Mathf.Sin(phase * .8f));
        float alpha = 1f;
        Vector2 skirt = anchor + cordAxis * cord;
        if (collapsing)
        {
            // Escalonado visual: la tela pierde volumen y recae sobre el
            // agua, sin generar otro despliegue ni alterar el simulador.
            float progress = Mathf.Clamp(((float)(sim.Time - _recoveryContactTime) - index * .15f) / 1.63f, 0f, 1f);
            float sag = Mathf.SmoothStep(0f, 1f, progress);
            skirt = skirt.Lerp(anchor + fanAcross * (rank + .58f) * width * 1.23f, sag);
            width *= 1f - .28f * sag;
            height *= 1f - .91f * sag;
            alpha = 1f - Mathf.SmoothStep(.63f, 1f, progress);
            if (alpha <= .005f) return;
        }

        // Los ramales parten de dos puntos del paquete y se abren hacia la falda.
        // Se dibujan antes de la lona y de la nave, no por encima del casco.
        Vector2 attach = (corners[3] - corners[2]) * .065f;
        for (int i = 0; i < 9; i++)
        {
            float u = (i - 4f) / 4f;
            Vector2 root = anchor + attach * Mathf.Sign(u);
            Vector2 tip = skirt + across * (width * .465f * u)
                + canopyAxis * (height * (.055f + .145f * u * u));
            Color line = new(.83f, .84f, .83f, (i % 2 == 0 ? .72f : .53f) * alpha);
            DrawLine(root, tip, line, 1f, true);
        }
        _recoveryCanvasTexture ??= GD.Load<Texture2D>("res://Assets/Flight/Recovery/canopy.svg");
        if (_recoveryCanvasTexture is not Texture2D canvas) return;
        DrawSetTransform(skirt, canopyAxis.Angle() + Mathf.Pi * .5f);
        DrawTextureRect(canvas, new Rect2(-width * .5f, -height, width, height), false, new Color(1f, 1f, 1f, alpha));
        DrawSetTransform(Vector2.Zero);
        _recoveryCanopyMarks.Add(new RecoveryCanopyPoseMark(anchor, skirt, width, alpha));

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
