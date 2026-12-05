using System.Collections.Generic;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal readonly record struct RecoveryClusterMark(Vector2 Anchor, Vector2 Skirt, float Height,
        float Width, float Angle, float Slack, float Alpha);

    internal readonly record struct RecoverySunLight(Vector2 Direction, float Day);
    internal RecoverySunLight RecoveryClusterSun { get; private set; }

    private readonly List<RecoveryClusterMark> _clusterMarks = new();
    private readonly Dictionary<int, Vector2> _clusterAirAxes = new();
    private FlightSimulator? _clusterSim;
    private double _clusterWaterStart = double.NaN;
    private Texture2D? _clusterCloth;
    private const int ClothColumns = 8, ClothRows = 4;
    private static readonly (int[] Indices, Vector2[] Uvs) ClusterMesh = MakeClusterMesh();
    private readonly Vector2[] _clothPoints = new Vector2[(ClothColumns + 1) * (ClothRows + 1)];
    private readonly Color[] _clothColors = new Color[(ClothColumns + 1) * (ClothRows + 1)];

    internal IReadOnlyList<RecoveryClusterMark> RecoveryClusterMarks => _clusterMarks;

    private void BeginRecoveryClusterPass(FlightSimulator sim)
    {
        _clusterMarks.Clear();
        if (!ReferenceEquals(_clusterSim, sim))
        {
            _clusterSim = sim;
            _clusterAirAxes.Clear();
            _clusterWaterStart = double.NaN;
        }
        if (sim.Mode == FlightMode.Splashed && _clusterAirAxes.Count > 0)
        {
            if (double.IsNaN(_clusterWaterStart)) _clusterWaterStart = sim.Time;
        }
        else
        {
            _clusterAirAxes.Clear();
            _clusterWaterStart = double.NaN;
        }
    }

    private void DrawRecoveryCluster(FlightSimulator sim, PartInstance pack, Vector2[] corners,
        Vec2d reference, Vector2 center, double scale, double referenceAngle)
    {
        if (!pack.Attached || !pack.ParachuteDeployed || ShortSideOf(corners) < 3)
            return;
        bool inAir = sim.Mode == FlightMode.Physics && sim.CurrentBody.Atmosphere is not null
            && sim.AirDensity > ParachuteRules.MinDensity;
        bool inWater = sim.Mode == FlightMode.Splashed && !double.IsNaN(_clusterWaterStart)
            && sim.Time >= _clusterWaterStart && sim.Time - _clusterWaterStart < 3.2;
        Vector2 axis;
        if (inAir)
        {
            var relative = -CoRotation.AirRelativeVelocity(sim.CurrentBody, sim.RigidBody.Position, sim.RigidBody.Velocity);
            if (relative.SqrMagnitude < 1e-10) return;
            axis = (ToScreen(reference + relative.Normalized, reference, center, scale, referenceAngle) - center).Normalized();
            if (axis == Vector2.Zero) return;
            _clusterAirAxes[pack.Id] = axis;
        }
        else if (!inWater || !_clusterAirAxes.TryGetValue(pack.Id, out axis))
            return;

        RecoverySunLight sun = ClusterSun(sim, reference, center, scale, referenceAngle);
        RecoveryClusterSun = sun;
        _clusterCloth ??= GD.Load<Texture2D>("res://Assets/Flight/Recovery/lona-central.svg");
        if (_clusterCloth is not Texture2D cloth) return;
        var (packCenter, packSize, packAngle) = RecoveryFlightFrame(pack.Rotation, corners);
        // El ojete está dentro de la propia tapa del paquete. Los tres haces
        // nacen en esta misma coordenada, no en hombros ni montajes laterales.
        Vector2 root = packCenter + new Vector2(0f, -packSize.Y * .17f).Rotated(packAngle);
        bool full = inWater || ParachuteRules.PhaseOf(sim) == ParachutePhase.Full;
        float cap = AvailableRecoveryRoom(root, axis, GetViewportRect().Size);
        float baseWidth = Mathf.Max(11f, Mathf.Min(
            Mathf.Clamp((float)scale * (full ? 6.1f : 2.85f), 18f, full ? 258f : 116f),
            cap / (full ? 1.94f : 2.20f)));
        float baseCord = baseWidth * (full ? 1.47f : 1.72f);

        // Se dibuja cada ramal completo. El orden permanece estable para que
        // un cambio de inclinación no provoque saltos al invertir dos velas.
        for (int i = 0; i < RecoveryClusterPrototype.Canopies; i++)
        {
            float rank = i - 1f;
            double frequency = 1.17 + .083 * i;
            // Diez vueltas conservan la continuidad de todos los armónicos.
            float phase = (float)((sim.Time % (System.Math.Tau * 10 / frequency)) * frequency) + i * 2.03f;
            float drift = .078f * Mathf.Sin(phase * .7f + .2f);
            float roll = rank * .28f + .145f * Mathf.Sin(phase - .23f);
            float fan = rank * .57f + drift;
            Vector2 cordAxis = axis.Rotated(fan);
            Vector2 sailUp = axis.Rotated(roll);
            float width = baseWidth * (1f + .045f * Mathf.Sin(phase * .8f));
            float height = width * .49f * (1f + .04f * Mathf.Sin(phase * 1.4f + .25f));
            float length = baseCord * (1f + .08f * Mathf.Sin(phase * .9f)) * (i == 1 ? 1.13f : 1f);
            Vector2 skirt = root + cordAxis * length;
            float slack = 0f, alpha = 1f, tension = 1f;
            if (inWater)
            {
                float elapsed = (float)(sim.Time - _clusterWaterStart) - i * .24f;
                float fall = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(elapsed / 1.9f, 0f, 1f));
                float curl = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(elapsed / 1.23f, 0f, 1f));
                Vector2 side = new(-axis.Y, axis.X);
                Vector2 waterTarget = root + side * (.62f + rank * 1.31f) * baseWidth - axis * baseWidth * .28f;
                skirt = skirt.Lerp(waterTarget, fall);
                sailUp = sailUp.Rotated((i == 0 ? 1.49f : i == 1 ? -.97f : -1.26f) * curl
                    + Mathf.Sin(phase * 1.2f) * curl * .18f);
                // No se aplasta el paño: se reduce un poco, se ladea y cae.
                width *= 1f - .22f * fall;
                height *= 1f - .28f * curl;
                slack = baseWidth * .38f * curl * (1f - .32f * fall);
                tension = 1f - Mathf.SmoothStep(.72f, 1.86f, elapsed);
                alpha = 1f - Mathf.SmoothStep(1.48f, 2.58f, elapsed);
                if (alpha <= .005f) continue;
            }

            Vector2 across = new(-sailUp.Y, sailUp.X);
            for (int cord = 0; cord < 7; cord++)
            {
                float u = (cord - 3f) / 3f;
                Vector2 end = Point(.5f + .46f * u, .955f - .13f * u * u);
                // Tres haces, con curva de holgura gradual en el medio. Aun
                // con la tela ladeada, la punta de cada cordón sigue el faldón.
                Vector2 lineNormal = (across * u + sailUp * .46f).Normalized();
                Color line = SolarTint(sun, lineNormal, (cord % 2 == 0 ? .72f : .52f) * tension)
                    * new Color(.93f, .94f, .88f);
                if (slack < .15f)
                    DrawLine(root, end, line, 1f, true);
                else if (tension > .005f)
                {
                    Vector2 kink = -axis * slack;
                    Vector2 early = root.Lerp(end, .31f) + kink * .72f;
                    Vector2 late = root.Lerp(end, .68f) + kink;
                    DrawLine(root, early, line, 1f, true);
                    DrawLine(early, late, line, 1f, true);
                    DrawLine(late, end, line, 1f, true);
                }
            }

            // Pequeña malla propia de visualización. Ondeamos cada gajo con
            // límites suaves; la cinemática real de la nave nunca lee estos puntos.
            for (int vertex = 0; vertex < ClusterMesh.Uvs.Length; vertex++)
            {
                Vector2 uv = ClusterMesh.Uvs[vertex];
                _clothPoints[vertex] = Point(uv.X, uv.Y);
                Vector2 normal = (across * (uv.X * 2f - 1f)
                    + sailUp * (1f - uv.Y) * .79f).Normalized();
                float ripple = .96f + .04f * Mathf.Sin(phase * 1.1f + uv.X * 5.4f - uv.Y * 1.9f);
                _clothColors[vertex] = SolarTint(sun, normal, alpha)
                    * new Color(ripple, ripple, ripple);
            }
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), ClusterMesh.Indices,
                _clothPoints, _clothColors, ClusterMesh.Uvs, texture: cloth.GetRid());
            _clusterMarks.Add(new RecoveryClusterMark(root, skirt, height, width, sailUp.Angle(), slack, alpha));

            Vector2 Point(float u, float v)
            {
                float edge = Mathf.Abs(2f * u - 1f);
                float response = .55f + slack / Mathf.Max(1f, baseWidth) * 1.36f;
                float ripple = Mathf.Sin(phase * 1.3f + u * 11f + v * 3f) * response;
                float fold = Mathf.Sin(phase * .9f - u * 7.6f - v * 2f);
                float x = width * (u - .5f + .014f * ripple * v + .019f * fold * edge * v);
                float y = height * (1f - v + .034f * ripple * (.45f + edge * .45f) * v + .022f * fold * (1f - v));
                return skirt + across * x + sailUp * y;
            }
        }
    }
    private static bool IsCentralRecoveryAssembly(Vessel vessel, PartInstance part)
    {
        if (part.Definition.Id == RecoveryClusterPrototype.Id) return true;
        if (part.Definition.Id is not ("capsule_small" or "heat_shield_2x1")
            || !part.Attached || part.Rotation != 0 || part.CustomColor is not null)
            return false;
        foreach (var cabin in vessel.Parts)
        {
            if (cabin.Definition.Id != "capsule_small") continue;
            bool sameCapsule = cabin.Id == part.Id;
            bool matchingShield = part.Definition.Id == "heat_shield_2x1"
                && cabin.GridX == part.GridX && cabin.GridY == part.GridY + part.Definition.Height;
            if (!sameCapsule && !matchingShield) continue;
            foreach (var module in vessel.Parts)
                if (module.Definition.Id == RecoveryClusterPrototype.Id && RecoveryMountFits(module, cabin)) return true;
        }
        return false;
    }

    private static RecoverySunLight ClusterSun(FlightSimulator sim, Vec2d reference, Vector2 center,
        double scale, double referenceAngle)
    {
        // La posición de la estrella y la del cuerpo usan el mismo reloj y
        // el mismo origen orbital. La vertical local determina día y noche.
        var body = sim.CurrentBody;
        var star = body;
        while (star.Parent is not null) star = star.Parent;
        Vec2d position = body.SolarSystemPosition(sim.Time) + sim.RigidBody.Position;
        Vec2d toward = (star.SolarSystemPosition(sim.Time) - position).Normalized;
        Vector2 direction = (ToScreen(reference + toward, reference, center, scale, referenceAngle) - center).Normalized();
        float above = (float)Vec2d.Dot(toward, sim.RigidBody.Position.Normalized);
        float day = Mathf.SmoothStep(-.055f, .20f, above);
        return new RecoverySunLight(direction, day);
    }

    private static Color SolarTint(RecoverySunLight sun, Vector2 surfaceNormal, float alpha = 1f)
    {
        float key = Mathf.Max(0f, surfaceNormal.Dot(sun.Direction));
        float w = sun.Day * (.11f + .34f * key);
        // Relleno ambiental limitado: la noche no se renderiza en negro.
        return new Color(.57f + w, .64f + w * .79f, .74f + w * .54f, alpha);
    }

    private static (int[] Indices, Vector2[] Uvs) MakeClusterMesh()
    {
        int step = ClothColumns + 1;
        var uv = new Vector2[step * (ClothRows + 1)];
        var indices = new int[ClothColumns * ClothRows * 6];
        int n = 0;
        for (int row = 0; row <= ClothRows; row++)
        for (int col = 0; col <= ClothColumns; col++)
        {
            int p = row * step + col;
            uv[p] = new Vector2(col / (float)ClothColumns, row / (float)ClothRows);
            if (row == ClothRows || col == ClothColumns) continue;
            indices[n++] = p;
            indices[n++] = p + 1;
            indices[n++] = p + step;
            indices[n++] = p + 1;
            indices[n++] = p + step + 1;
            indices[n++] = p + step;
        }
        return (indices, uv);
    }

}
