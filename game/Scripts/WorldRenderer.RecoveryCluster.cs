using System.Collections.Generic;
using System.Linq;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.World;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal readonly record struct RecoveryClusterMark(Vector2 Anchor, Vector2 Skirt, float Height,
        float Width, float Angle, float Slack, float Alpha, float FoldDepth, bool HemReversed, Rect2 Bounds,
        float CordHemError, int ReturnedFaces);

    internal readonly record struct RecoverySunLight(Vector2 Direction, float Day);
    internal RecoverySunLight RecoveryClusterSun { get; private set; }
    internal bool UsePriorHemForAudit { get; set; }
    internal bool UsePriorClusterForAudit { get; set; }
    internal bool ShowSeparateLowClusterForAudit { get; set; }
    internal bool UseCatalogScaleForAudit { get; set; }

    private readonly List<RecoveryClusterMark> _clusterMarks = new();
    private readonly Dictionary<int, Vector2> _clusterAirAxes = new();
    private FlightSimulator? _clusterSim;
    private CelestialBody? _clusterBody;
    private FlightMode _clusterMode;
    private double _clusterWaterStart = double.NaN;
    private Texture2D? _clusterCloth;
    private const int ClothColumns = 8, ClothRows = 4;
    private static readonly (int[] Indices, Vector2[] Uvs) ClusterMesh = MakeClusterMesh();
    private readonly Vector2[] _clothPoints = new Vector2[(ClothColumns + 1) * (ClothRows + 1)];
    private readonly Color[] _clothColors = new Color[(ClothColumns + 1) * (ClothRows + 1)];

    private readonly int[] _orderedClothIndices = new int[ClothColumns * ClothRows * 6];
    // Pasadores sobre la cara interior del dobladillo de lona-central, en UV.
    private static readonly Vector2[] ClusterHem =
    [new(.155f, .854f), new(.27f, .888f), new(.385f, .913f), new(.5f, .929f),
     new(.615f, .913f), new(.73f, .888f), new(.845f, .854f)];

    internal static IReadOnlyList<Vector2> RecoveryHemUvForAudit => ClusterHem;

    internal IReadOnlyList<RecoveryClusterMark> RecoveryClusterMarks => _clusterMarks;

    private void BeginRecoveryClusterPass(FlightSimulator sim)
    {
        _clusterMarks.Clear();
        bool sameFlight = ReferenceEquals(_clusterSim, sim) && ReferenceEquals(_clusterBody, sim.CurrentBody);
        double? contact = sim.OceanContactTime;
        // Los mares sin oleaje no publican OceanContactTime, pero sí el
        // contacto físico del mismo cuerpo. Cargar borra ambos testimonios.
        if (sim.Mode == FlightMode.Splashed && !OceanSurface.HasWaves(sim.CurrentBody)
            && sim.LastContact is { Outcome: FlightMode.Splashed, IsWater: true } stillWater
            && stillWater.BodyCode == sim.CurrentBody.CodeName)
            contact = stillWater.Time;

        // Conserva el último eje aéreo visible, incluso si un cuadro no dibuja
        // el módulo por encuadre. Una carga o un nuevo tramo no lo hereda.
        if (!sameFlight || sim.Mode is not (FlightMode.Physics or FlightMode.Splashed)
            || (sim.Mode == FlightMode.Physics && _clusterMode == FlightMode.Splashed)
            || (sim.Mode == FlightMode.Splashed && !contact.HasValue)
            || (contact.HasValue && !double.IsNaN(_clusterWaterStart) && contact.Value != _clusterWaterStart))
            _clusterAirAxes.Clear();

        _clusterSim = sim;
        _clusterBody = sim.CurrentBody;
        _clusterMode = sim.Mode;
        // El mapa y los cambios de encuadre pueden retrasar el primer dibujo.
        // Sin contacto acreditado (p. ej. al cargar) no se repite el pliegue.
        _clusterWaterStart = contact ?? double.NaN;
    }

    private void DrawRecoveryCluster(FlightSimulator sim, PartInstance pack, Vector2[] corners,
        Vec2d reference, Vector2 center, double scale, double referenceAngle)
    {
        if (!pack.Attached || !pack.ParachuteDeployed || ShortSideOf(corners) < 3
            || !sim.Vessel.Parts.Any(capsule => CentralRecoveryModule.Fits(pack, capsule)))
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
        Vector2 root = DrawFlushCentralPackage(sim.Vessel, pack)
            ? (corners[0] + corners[1]) * .5f + (corners[0] - corners[3]) * .067f
            : packCenter + new Vector2(0f,
                packSize.Y * (UsePriorClusterForAudit ? -.17f : .155f)).Rotated(packAngle);
        bool full = inWater || ParachuteRules.PhaseOf(sim) == ParachutePhase.Full;
        bool legacyScale = UsePriorClusterForAudit || UseCatalogScaleForAudit;
        Vector2 view = GetViewportRect().Size;
        float cap = AvailableRecoveryRoom(root, axis, view);
        float baseWidth = legacyScale
            ? Mathf.Max(11f, Mathf.Min(
                Mathf.Clamp((float)scale * (full ? 6.1f : 2.85f), 18f, full ? 258f : 116f),
                cap / (full ? 1.94f : 2.20f)))
            : Mathf.Max(11f, Mathf.Min(
                Mathf.Clamp((float)scale * (full ? 4.62f : 3.40f), 18f, full ? 330f : 138f),
                CentralFanFit(root, axis, view, full)));
        // La vela gana ancho, no longitud artificial de cuerda.
        float baseCord = legacyScale ? baseWidth * (full ? 1.47f : 1.72f)
            : baseWidth * (full ? .97f : 1.20f);

        // Se dibuja cada ramal completo. El orden permanece estable para que
        // un cambio de inclinación no provoque saltos al invertir dos velas.
        for (int i = 0; i < CentralRecoveryModule.Canopies; i++)
        {
            float rank = i - 1f;
            double frequency = 1.17 + .083 * i;
            // Diez vueltas conservan la continuidad de todos los armónicos.
            float phase = (float)((sim.Time % (System.Math.Tau * 10 / frequency)) * frequency) + i * 2.03f;
            float drift = .078f * Mathf.Sin(phase * .7f + .2f);
            float roll = rank * .28f + .145f * Mathf.Sin(phase - .23f);
            float fan = rank * (legacyScale ? .57f : .91f) + drift;
            Vector2 cordAxis = axis.Rotated(fan);
            Vector2 sailUp = axis.Rotated(roll);
            float width = baseWidth * (1f + .045f * Mathf.Sin(phase * .8f));
            float height = width * .49f * (1f + .04f * Mathf.Sin(phase * 1.4f + .25f));
            float length = baseCord * (1f + .08f * Mathf.Sin(phase * .9f)) * (i == 1 ? 1.13f : 1f);
            Vector2 skirt = root + cordAxis * length;
            float slack = 0f, alpha = 1f, tension = 1f;
            float curlAmount = 0f;
            float foldSide = i == 1 ? -1f : 1f;
            if (inWater)
            {
                if (UsePriorClusterForAudit)
                {
                    float elapsed = (float)(sim.Time - _clusterWaterStart) - i * .24f;
                    float fall = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(elapsed / 1.9f, 0f, 1f));
                    float curl = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(elapsed / 1.23f, 0f, 1f));
                    Vector2 side = new(-axis.Y, axis.X);
                    skirt = skirt.Lerp(root + side * (.62f + rank * 1.31f) * baseWidth - axis * baseWidth * .28f, fall);
                    sailUp = sailUp.Rotated((i == 0 ? 1.49f : i == 1 ? -.97f : -1.26f) * curl
                        + Mathf.Sin(phase * 1.2f) * curl * .18f);
                    width *= 1f - .22f * fall;
                    height *= 1f - .28f * curl;
                    slack = baseWidth * .38f * curl * (1f - .32f * fall);
                    tension = 1f - Mathf.SmoothStep(.72f, 1.86f, elapsed);
                    alpha = 1f - Mathf.SmoothStep(1.48f, 2.58f, elapsed);
                }
                else
                {
                    float elapsed = (float)(sim.Time - _clusterWaterStart) - i * .34f;
                    float fall = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(elapsed / 2.02f, 0f, 1f));
                    float curl = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((elapsed - .06f) / 1.09f, 0f, 1f));
                    curlAmount = curl;
                    Vector2 side = new(-axis.Y, axis.X);
                    // La deriva tarda más que la pérdida de presión: una falda
                    // ya forma pliegues mientras otra aún cae casi redonda.
                    Vector2 water = root + side * (.44f + rank * 1.36f) * baseWidth - axis * baseWidth * .66f;
                    skirt = skirt.Lerp(water, fall);
                    sailUp = sailUp.Rotated((i == 0 ? .98f : i == 1 ? -.72f : -1.04f) * curl
                        + Mathf.Sin(phase * 1.2f) * curl * .19f);
                    // No se reduce toda la textura: la malla abajo recoge
                    // gajos distintos y da la vuelta al borde de cada falda.
                    slack = baseWidth * .48f * curl * (1f - .14f * fall);
                    tension = 1f - Mathf.SmoothStep(.56f, 2.07f, elapsed);
                    alpha = 1f - Mathf.SmoothStep(1.57f, 2.47f, elapsed);
                }
                if (alpha <= .005f) continue;
            }

            Vector2 across = new(-sailUp.Y, sailUp.X);
            float crease = .51f + .072f * Mathf.Sin(phase * .45f + i);
            bool oldHem = UsePriorHemForAudit || UsePriorClusterForAudit;
            // Preparar los vértices antes de los cordones. Punto de unión y
            // pintura comparten exactamente la misma interpolación triangular.
            for (int vertex = 0; vertex < ClusterMesh.Uvs.Length; vertex++)
            {
                Vector2 uv = ClusterMesh.Uvs[vertex];
                _clothPoints[vertex] = Point(uv.X, uv.Y);
            }
            float cordHemError = 0f;
            for (int cord = 0; cord < ClusterHem.Length; cord++)
            {
                float u = (cord - 3f) / 3f;
                Vector2 sewn = ProjectClusterUv(ClusterHem[cord]);
                Vector2 end = oldHem ? Point(.5f + .46f * u, .955f - .13f * u * u) : sewn;
                cordHemError = Mathf.Max(cordHemError, end.DistanceTo(sewn));
                // Tres haces, con curva de holgura gradual en el medio. Aun
                // con la tela ladeada, la punta de cada cordón sigue el faldón.
                Vector2 lineNormal = (across * u + sailUp * .46f).Normalized();
                Color line = SolarTint(sun, lineNormal, (cord % 2 == 0 ? .72f : .52f) * tension)
                    * new Color(.93f, .94f, .88f);
                if (slack < .15f)
                    DrawLine(root, end, line, 1f, true);
                else if (tension > .005f)
                {
                    Vector2 pull = -axis * slack;
                    if (UsePriorClusterForAudit)
                    {
                        Vector2 early = root.Lerp(end, .31f) + pull * .72f;
                        Vector2 late = root.Lerp(end, .68f) + pull;
                        DrawLine(root, early, line, 1f, true);
                        DrawLine(early, late, line, 1f, true);
                        DrawLine(late, end, line, 1f, true);
                    }
                    else
                    {
                        // La holgura redistribuye los ramales mediante una
                        // curva, pero no mueve ninguno de sus extremos.
                        Vector2 hinge = root.Lerp(end, .53f) + pull * 1.67f + across * (u * slack * .14f);
                        Vector2 prev = root;
                        for (int step = 1; step <= 7; step++)
                        {
                            float t = step / 7f;
                            Vector2 dot = root.Lerp(hinge, t).Lerp(hinge.Lerp(end, t), t);
                            DrawLine(prev, dot, line, 1f, true);
                            prev = dot;
                        }
                    }
                }
            }

            // Pequeña malla propia de visualización. Ondeamos cada gajo con
            // límites suaves; la cinemática real de la nave nunca lee estos puntos.
            for (int vertex = 0; vertex < ClusterMesh.Uvs.Length; vertex++)
            {
                Vector2 uv = ClusterMesh.Uvs[vertex];
                Vector2 normal = (across * (uv.X * 2f - 1f)
                    + sailUp * (1f - uv.Y) * .79f).Normalized();
                // Oscurece el revés junto al pliegue sin picar ni iluminar
                // toda la vela. La luz principal sigue la dirección orbital.
                float ripple = .96f + .04f * Mathf.Sin(phase * 1.1f + uv.X * 5.4f - uv.Y * 1.9f);
                float reverse = FoldAngle(uv.X, uv.Y);
                if (reverse > .15f)
                    ripple *= 1f - .24f * Mathf.SmoothStep(.55f, 2.1f, reverse);
                if (!oldHem && curlAmount > 0f)
                {
                    // Pliegue mate: sombra donde el tejido pasa de cara a
                    // revés; el revés húmedo difunde y pierde algo de luz.
                    float valley = 1f - Mathf.Abs(Mathf.Cos(reverse));
                    float wetBack = Mathf.SmoothStep(1.3f, 2.5f, reverse);
                    Vector2 turnedNormal = (-across * foldSide + sailUp * .24f).Normalized();
                    normal = normal.Lerp(turnedNormal, .58f * wetBack).Normalized();
                    ripple *= 1f - curlAmount * (.13f * valley + .09f * uv.Y * wetBack);
                }
                _clothColors[vertex] = SolarTint(sun, normal, alpha)
                    * new Color(ripple, ripple, ripple);
            }
            var (ordered, returnedFaces) = !oldHem && curlAmount > 0f
                ? FaceOrder(sailUp, across) : (ClusterMesh.Indices, 0);
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), ordered,
                _clothPoints, _clothColors, ClusterMesh.Uvs, texture: cloth.GetRid());
            float probeInside = foldSide > 0 ? .73f : .27f;
            float probeEdge = foldSide > 0 ? .96f : .04f;
            float depth = Point(probeEdge, .93f).DistanceTo(Unfolded(probeEdge, .93f)) / width;
            bool reversed = (Point(probeEdge, .93f) - Point(probeInside, .93f)).Dot(across) * foldSide < 0f;
            Rect2 bounds = new(_clothPoints[0], Vector2.Zero);
            for (int vertex = 1; vertex < _clothPoints.Length; vertex++)
                bounds = bounds.Expand(_clothPoints[vertex]);
            _clusterMarks.Add(new RecoveryClusterMark(root, skirt, height, width,
                sailUp.Angle(), slack, alpha, depth, reversed, bounds, cordHemError, returnedFaces));

            float FoldAngle(float u, float v)
            {
                // Inversión local del faldón: al superar 90°, sus gajos se
                // proyectan de regreso sobre los contiguos. El centro no se
                // comprime con ellos ni cambia el área física del paquete.
                float local = Mathf.Max(0f, (u - (.51f + .072f * Mathf.Sin(phase * .45f + i))) * foldSide);
                float rib = Mathf.SmoothStep(.022f, .34f, local);
                float along = .66f + .34f * v;
                return 3.04f * curlAmount * rib * along;
            }

            Vector2 Unfolded(float u, float v)
            {
                float edge = Mathf.Abs(2f * u - 1f);
                float response = .55f + slack / Mathf.Max(1f, baseWidth) * 1.36f;
                float ripple = Mathf.Sin(phase * 1.3f + u * 11f + v * 3f) * response;
                float fold = Mathf.Sin(phase * .9f - u * 7.6f - v * 2f);
                // Viento desigual por gajo, limitado y reversible antes
                // del contacto. No equivale al trazo de un despliegue físico.
                float gust = UsePriorClusterForAudit ? 0f : Mathf.Sin(phase * 1.8f - u * 13f + v * 3f)
                    * (.48f + .52f * Mathf.Sin(phase * .7f)) * (1f - curlAmount * .55f);
                float x = width * (u - .5f + .014f * ripple * v + .019f * fold * edge * v + .021f * gust * edge * v);
                float y = height * (1f - v + .034f * ripple * (.45f + edge * .45f) * v
                    + .022f * fold * (1f - v) + .072f * gust * v * v);
                return skirt + across * x + sailUp * y;
            }

            Vector2 Point(float u, float v)
            {
                Vector2 flat = Unfolded(u, v);
                float swing = FoldAngle(u, v);
                if (swing < .002f) return flat;
                float distance = Mathf.Max(0f, (u - crease) * foldSide);
                float rollX = width * distance * foldSide * (Mathf.Cos(swing) - 1f) * (.83f + v * .15f);
                float irregular = Mathf.Sin(phase * 1.5f + v * 9f + u * 8f) * curlAmount * height * .077f;
                float rollY = -height * distance * (.75f + v * .57f) * Mathf.Sin(swing) + irregular;
                return flat + across * rollX + sailUp * rollY;
            }
        }
    }
    private Vector2 ProjectClusterUv(Vector2 uv)
    {
        float x = uv.X * ClothColumns, y = uv.Y * ClothRows;
        int col = Mathf.Min((int)x, ClothColumns - 1), row = Mathf.Min((int)y, ClothRows - 1);
        float u = x - col, v = y - row;
        const int stride = ClothColumns + 1;
        int start = row * stride + col;
        Vector2 a = _clothPoints[start], b = _clothPoints[start + 1];
        Vector2 c = _clothPoints[start + stride], d = _clothPoints[start + stride + 1];
        // Misma diagonal b–c de MakeClusterMesh; la UV nunca sale del material.
        return u + v <= 1f ? a * (1f - u - v) + b * u + c * v
            : b * (1f - v) + c * (1f - u) + d * (u + v - 1f);
    }

    private (int[] Indices, int ReturnedFaces) FaceOrder(Vector2 up, Vector2 across)
    {
        // El revés del faldón se proyecta por encima del paño que tapa,
        // independientemente de si se dobló por la izquierda o la derecha.
        int write = 0, frontCount = 0;
        for (int pass = 0; pass <= 1; pass++)
        {
            for (int i = 0; i < ClusterMesh.Indices.Length; i += 3)
            {
                int a = ClusterMesh.Indices[i], b = ClusterMesh.Indices[i + 1], c = ClusterMesh.Indices[i + 2];
                bool returned = (_clothPoints[b] - _clothPoints[a]).Cross(_clothPoints[c] - _clothPoints[a])
                    * across.Cross(-up) < 0f;
                if (returned != (pass == 1)) continue;
                _orderedClothIndices[write++] = a;
                _orderedClothIndices[write++] = b;
                _orderedClothIndices[write++] = c;
            }
            if (pass == 0) frontCount = write;
        }
        return (_orderedClothIndices, (write - frontCount) / 3);
    }

    // Ajuste sobre recorridos de escala unitaria. Cada gajo conserva proporción
    // con su falda y su raíz; se encuadra el abanico, no se deforma por separado.
    internal static float CentralFanFit(Vector2 root, Vector2 axis, Vector2 view, bool full)
    {
        float left = view.X * .045f, right = view.X * .955f;
        float top = view.Y * .055f, bottom = view.Y * .92f;
        float limit = float.PositiveInfinity;
        for (int i = 0; i < CentralRecoveryModule.Canopies; i++)
        {
            float rank = i - 1f;
            float length = (full ? .97f : 1.20f) * 1.08f * (i == 1 ? 1.13f : 1f);
            // Extremos posibles de la deriva y del giro. No se lee el reloj
            // para el límite: el ancho no palpita con el movimiento de tela.
            for (int driftSide = -1; driftSide <= 1; driftSide++)
            for (int rollSide = -1; rollSide <= 1; rollSide++)
            {
                Vector2 cord = axis.Rotated(rank * .91f + .079f * driftSide) * length;
                Vector2 up = axis.Rotated(rank * .28f + .146f * rollSide);
                Vector2 rightward = new(-up.Y, up.X);
                for (int side = -1; side <= 1; side += 2)
                for (int vertical = 0; vertical <= 1; vertical++)
                {
                    Vector2 ray = cord + rightward * (.575f * side) + up * (vertical == 0 ? -.06f : .57f);
                    if (Mathf.Abs(ray.X) > .0001f)
                        limit = Mathf.Min(limit, ((ray.X > 0 ? right : left) - root.X) / ray.X);
                    if (Mathf.Abs(ray.Y) > .0001f)
                        limit = Mathf.Min(limit, ((ray.Y > 0 ? bottom : top) - root.Y) / ray.Y);
                }
            }
        }
        return Mathf.Max(11f, limit);
    }

    private bool DrawFlushCentralPackage(Vessel vessel, PartInstance pack)
    {
        if (!ShowRecoveryExterior || UsePriorClusterForAudit || ShowSeparateLowClusterForAudit || pack.Definition.Id != CentralRecoveryModule.Id)
            return false;
        foreach (var cabin in vessel.Parts)
            if (RecoveryMountFits(pack, cabin)) return true;
        return false;
    }

    private PartInstance? FlushCentralPackForCabin(Vessel vessel, PartInstance cabin)
    {
        if (!ShowRecoveryExterior || UsePriorClusterForAudit || ShowSeparateLowClusterForAudit
            || cabin.Definition.Id != "capsule_small")
            return null;
        return vessel.Parts.FirstOrDefault(pack => CentralRecoveryModule.Fits(pack, cabin));
    }

    private static bool IsCentralRecoveryAssembly(Vessel vessel, PartInstance part)
    {
        if (part.Definition.Id == CentralRecoveryModule.Id) return true;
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
                if (module.Definition.Id == CentralRecoveryModule.Id && RecoveryMountFits(module, cabin)) return true;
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
