using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    private static async void StartFlightExhaustAudit()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        try
        {
            if (DisplayServer.GetName() == "headless") throw new InvalidOperationException("Hace falta una ventana real.");
            string folder = System.Environment.GetEnvironmentVariable("ORS_FX_EVIDENCE")
                ?? throw new InvalidOperationException("Falta la carpeta de evidencias.");
            bool large = System.Environment.GetEnvironmentVariable("ORS_FX_LARGE") == "1";
            string locale = large ? "en" : "es";
            Localization.SetLanguage(large ? Language.English : Language.Spanish);
            var size = large ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            tree.Root.ContentScaleSize = tree.Root.Size = size;
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var system = DefaultSolarSystem.Create();
            var earth = system.Require("Earth");
            var orbit = ConicOrbit.Circular(earth.Radius + 200_000, earth.Mass, 0).Origin;
            var renderer = new WorldRenderer { Zoom = 15_000 };
            tree.Root.AddChild(renderer);

            foreach (bool compact in new[] { false, true })
            {
                var vessel = new Vessel("Banco civil");
                vessel.AddPart(PartCatalog.Require("engine_hawk"), -1, 0);
                vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 2);
                if (compact)
                {
                    vessel.AddPart(PartCatalog.Require("decoupler_2x1"), -1, 6);
                    vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 7);
                    foreach (int x in new[] { -2, 1 })
                    {
                        vessel.AddPart(PartCatalog.Require("engine_kolibri"), x, 0);
                        vessel.AddPart(PartCatalog.Require("tank_1x2"), x, 1);
                        vessel.AddPart(PartCatalog.Require("tank_1x2"), x, 3);
                    }
                }
                vessel.AddPart(PartCatalog.Require("capsule_small"), -1, compact ? 11 : 6);
                Need(vessel.Validate().IsValid, "Montaje inválido.");
                var sim = new FlightSimulator(system, vessel, earth, orbit) { Throttle = .35, };
                sim.RigidBody.Angle = Math.PI / -2;
                renderer.Sim = sim;

                string label = compact ? "compacto" : "motor-unico";
                vessel.SetEngines(false);
                Need(Count(sim) == 0, "Motor activo antes de encender.");
                string originalPlan = VesselDesignStore.ToJson(vessel);
                double originalMass = vessel.TotalMass;
                renderer.ShowCivilFlightArt = false;
                using Image flat = await Capture(label + "-bloques-anteriores");
                var originalMarks = renderer.PartMarks.ToDictionary(mark => mark.PartId, mark => mark.Corners.ToArray());
                renderer.ShowCivilFlightArt = true;
                using Image off = await Capture(label + "-apagado");
                Need(Difference(flat, off) > 500 && SameMarks(originalMarks), "La piel no cambió o cambió las huellas.");
                foreach (PartInstance part in vessel.Parts)
                    Need(PiecePixelsChanged(flat, off, originalMarks[part.Id]) > 25,
                        $"No se ve la piel de {part.Definition.Id} en {label}.");
                Need(vessel.TotalMass == originalMass && VesselDesignStore.ToJson(vessel) == originalPlan,
                    "Aplicar el arte cambió los datos del plano.");
                vessel.SetEngines(true);
                int active = compact ? 3 : 1;
                Need(Count(sim) == active, "No se ven todos los motores encendidos.");
                using Image on = await Capture(label + "-encendido");
                int changed = Difference(off, on);
                Need(changed > 100 && changed < 60000,
                    $"El penacho no apareció o se salió del presupuesto: {label}, canales={changed}, límite=60000.");
                var pausedPixels = (await Capture(label + "-pausa"));
                using (pausedPixels)
                    Need(Difference(on, pausedPixels) == 0, "El dibujo cambia sin avance de reloj.");
                renderer.UseLegacyFlightExhaust = true;
                using Image old = await Capture(label + "-anterior-35");
                renderer.UseLegacyFlightExhaust = false;
                int lowReach = AffectedRows(off, on);
                Need(lowReach > AffectedRows(off, old) + 8, "Sigue pareciendo un punto a potencia parcial.");
                sim.Throttle = 1;
                renderer.UseLegacyFlightExhaust = true;
                using Image oldHigh = await Capture(label + "-anterior-100");
                renderer.UseLegacyFlightExhaust = false;
                using Image high = await Capture(label + "-100");
                int highReach = AffectedRows(off, high);
                int formerHighReach = AffectedRows(off, oldHigh);
                Need(highReach > lowReach + 12 && highReach > formerHighReach + 12,
                    $"No se lee el aumento de empuje a máxima potencia: 35%={lowReach}, 100%={highReach}, anterior={formerHighReach}.");
                GD.Print($"ESCAPELEGIBLE {label} filas35={lowReach} filas100={highReach} pausa=True");
                if (compact)
                {
                    int splitLow = ThreeDistinctJetsRows(off, on);
                    int splitHigh = ThreeDistinctJetsRows(off, high);
                    Need(splitLow >= 8 && splitHigh >= 8,
                        $"No se distinguen tres chorros: filas al 35%={splitLow}, al 100%={splitHigh}.");
                    GD.Print($"ESCAPELEGIBLE tresChorros=True filas35={splitLow} filas100={splitHigh}");
                    sim.RigidBody.Angle = -.86;
                    using Image turning = await Capture(label + "-girado");
                    sim.Throttle = 0;
                    using Image turningOff = await Capture(label + "-girado-sin-empuje");
                    Need(Difference(turning, turningOff) > 200 && Count(sim) == 0,
                        "Falta el escape al girar o no desaparece al cortar.");
                    sim.Throttle = 1;
                    sim.RigidBody.Angle = Math.PI / -2;

                    const double groundAngle = .62;
                    var point = Vec2d.FromAngle(groundAngle,
                        earth.Radius + system.TerrainHeightAt(earth, groundAngle) + 850);
                    var airSim = new FlightSimulator(system, vessel, earth,
                        new OrbitalState(0, point, CoRotation.VelocityAt(earth, point))) { Throttle = 1 };
                    airSim.RigidBody.Angle = groundAngle - Math.PI / 2;
                    renderer.Sim = airSim;
                    double zoom = renderer.Zoom;
                    renderer.Zoom = (airSim.Altitude + 14) / 14 * 1.65;
                    Need(airSim.AirDensity > 0 && sim.AirDensity == 0 && Count(airSim) == active, "Falta el caso con aire.");
                    renderer.UseLegacyFlightExhaust = true;
                    using Image oldAir = await Capture(label + "-tierra-anterior-100");
                    renderer.UseLegacyFlightExhaust = false;
                    using Image newAir = await Capture(label + "-tierra-100");
                    airSim.Throttle = 0;
                    using Image offAir = await Capture(label + "-tierra-sin-empuje");
                    Need(Difference(oldAir, newAir) > 200
                        && AffectedRows(offAir, newAir) > AffectedRows(offAir, oldAir) + 10,
                        "El perfil en la atmósfera de juego no gana claridad.");
                    var pad = CreateNearSurface(earth, 2.0);
                    Need(pad.AirDensity > 0 && pad.Altitude > 0 && pad.Altitude < 34, "Falta el caso terrestre próximo al suelo.");
                    renderer.ShowGroundExhaustVapor = false;
                    using Image padDry = await Capture(label + "-superficie-sin-vapor");
                    renderer.ShowGroundExhaustVapor = true;
                    using Image padWet = await Capture(label + "-superficie-con-vapor");
                    using Image padStill = await Capture(label + "-superficie-en-pausa");
                    int groundDiff = Difference(padDry, padWet);
                    Need(groundDiff > 350 && groundDiff < size.X * 120 && Difference(padWet, padStill) == 0,
                        "Falta la nube local, es excesiva o no respeta la pausa.");
                    var padLater = CreateNearSurface(earth, 2.38);
                    using Image padMotion = await Capture(label + "-superficie-movimiento");
                    Need(Difference(padWet, padMotion) > 400, "El vapor no tiene movimiento visual.");
                    padLater.Throttle = 0;
                    using Image padCut = await Capture(label + "-superficie-tras-corte");
                    renderer.ShowGroundExhaustVapor = false;
                    using Image padCutControl = await Capture(label + "-superficie-tras-corte-control");
                    int residual = Difference(padCut, padCutControl);
                    Need(Count(padLater) == 0 && residual > 350,
                        "Al cortar debe desaparecer la llama, pero no todo el vapor de golpe.");
                    renderer.ShowGroundExhaustVapor = true;
                    for (int step = 0; step < 8; step++) padLater.AdvancePhysics(.25);
                    using Image padCleared = await Capture(label + "-superficie-disipada");
                    renderer.ShowGroundExhaustVapor = false;
                    using Image padClearedControl = await Capture(label + "-superficie-disipada-control");
                    Need(Difference(padCleared, padClearedControl) == 0,
                        "Quedó vapor pasado su tiempo de disipación.");

                    var moon = CreateNearSurface(system.Require("Moon"), 2.0);
                    Need(moon.AirDensity == 0 && Count(moon) == active, "Falta el caso lunar en vacío con motor.");
                    using Image moonDry = await Capture(label + "-luna-control");
                    renderer.ShowGroundExhaustVapor = true;
                    using Image moonWet = await Capture(label + "-luna-sin-vapor");
                    Need(Difference(moonDry, moonWet) == 0, "El vapor de plataforma apareció en vacío.");
                    GD.Print($"ESCAPELEGIBLE vapor={groundDiff} residual={residual} lunaSinVapor=True pausa=True disipacion=True");

                    renderer.Zoom = zoom;
                    renderer.Sim = sim;
                    GD.Print("ESCAPELEGIBLE tierra=True orbita=True giro=True");

                    FlightSimulator CreateNearSurface(CelestialBody body, double time)
                    {
                        Vec2d p = Vec2d.FromAngle(groundAngle,
                            system.SurfaceRadiusAt(body, groundAngle) + 12);
                        var scene = new FlightSimulator(system, vessel, body,
                            new OrbitalState(time, p, CoRotation.VelocityAt(body, p))) { Throttle = 1 };
                        scene.RigidBody.Angle = groundAngle - Math.PI / 2;
                        renderer.Sim = scene;
                        renderer.Zoom = .82;
                        return scene;
                    }
                }
                sim.Throttle = 0;
                Need(Count(sim) == 0, "La llama líquida no debe quedar con acelerador cero.");
                using Image zero = await Capture(label + "-acelerador-cero");
                Need(Difference(off, zero) == 0, "El efecto no desapareció al cortar empuje.");
                sim.Throttle = .35;
                double before = vessel.FuelMass;
                sim.AdvancePhysics(.25);
                Need(vessel.FuelMass < before, "No hubo consumo con el motor encendido.");

                vessel.SetEngines(false);
                Need(Count(sim) == 0, "Llama residual tras apagar el motor.");
                if (compact)
                {
                    using Image beforeCut = await Capture(label + "-antes-de-separar");
                    var origin = sim.RigidBody;
                    double cutTime = sim.Time;
                    var centers = vessel.Parts.Where(p => p.Attached)
                        .ToDictionary(p => p.Id, p => origin.LocalPointToWorld(p.LocalCenter - origin.LocalCenterOfMass));
                    var separated = sim.SeparateStage(igniteNextStage: false);
                    Need(separated.Separated && separated.Parts.Count == 9
                        && vessel.Parts.Count(p => p.Attached) == 2 && Count(sim) == 0
                        && separated.Parts.All(p => !p.EngineOn),
                        "La etapa separada siguió mostrando motor o la nave perdió la cápsula.");
                    // Se mide sin ceder un fotograma al motor ni integrar física.
                    // La cámara cambia de centro al aligerar la nave; las
                    // coordenadas del mundo, no los píxeles, prueban continuidad.
                    double remainingJump = vessel.Parts.Where(p => p.Attached).Max(p =>
                        (origin.LocalPointToWorld(p.LocalCenter - origin.LocalCenterOfMass) - centers[p.Id]).Magnitude);
                    double debrisJump = sim.Debris.Max(d => (d.Body.Position - centers[d.Part.Id]).Magnitude);
                    Need(sim.Time == cutTime && remainingJump <= 1e-8 && debrisJump <= 1e-8,
                        $"Salto instantáneo en el montaje compacto: nave={remainingJump:G17} m, descartadas={debrisJump:G17} m.");
                    GD.Print(FormattableString.Invariant(
                        $"EFECTOSVUELO CONTINUIDAD OK tiempo={cutTime:F6}->{sim.Time:F6} naveMaxM={remainingJump:G17} restosMaxM={debrisJump:G17}"));
                    using Image immediate = await Capture(label + "-separacion-inmediata");
                    var detachedEngine = sim.Debris.Single(d => d.Part.Definition.Id == "engine_hawk");
                    double startDistance = (detachedEngine.Body.Position - sim.RigidBody.Position).Magnitude;
                    for (int step = 0; step < 6; step++) sim.AdvancePhysics(.25);
                    double finalDistance = (detachedEngine.Body.Position - sim.RigidBody.Position).Magnitude;
                    Need(finalDistance > startDistance + .3 && Count(sim) == 0,
                        "La captura final requiere separación visible y etapa superior sin encender.");
                    // Abrir el encuadre solo después de comprobar el estado
                    // inmediato y avanzar los seis pasos reales. No cambia la nave.
                    const double border = 36;
                    double radius = StageCenters(sim).Max(p =>
                        (p.World - sim.RigidBody.Position).Magnitude + p.Radius);
                    double pixelsAtZoomOne = size.Y * .45 / Math.Max(sim.Altitude + 14, 14);
                    double previousZoom = renderer.Zoom;
                    renderer.Zoom = Math.Min(previousZoom,
                        (Math.Min(size.X, size.Y) * .5 - border) / (radius * pixelsAtZoomOne));
                    using Image coast = await Capture(label + "-etapa-separada");
                    Need(renderer.TryToWorld(Vector2.Zero, out Vec2d p0)
                        & renderer.TryToWorld(new Vector2(100, 0), out Vec2d px)
                        & renderer.TryToWorld(new Vector2(0, 100), out Vec2d py),
                        "Falta la proyección dibujada del desacople.");
                    Vec2d across = px - p0, down = py - p0;
                    double pixelsPerMeter = 100.0 / across.Magnitude;
                    double minimumMargin = StageCenters(sim).Min(p =>
                    {
                        Vec2d translated = p.World - p0;
                        double x = 100 * Vec2d.Dot(translated, across) / across.SqrMagnitude;
                        double y = 100 * Vec2d.Dot(translated, down) / down.SqrMagnitude;
                        return Math.Min(Math.Min(x, size.X - x), Math.Min(y, size.Y - y)) - p.Radius * pixelsPerMeter;
                    });
                    Need(minimumMargin >= 24, "Quedó recortada alguna pieza de las dos etapas.");
                    GD.Print(FormattableString.Invariant(
                        $"EFECTOSVUELO ENCUADRE OK tiempo={sim.Time:F6} zoom={renderer.Zoom:F2} margenMinPx={minimumMargin:F2}"));
                    renderer.Zoom = previousZoom;
                    Need(Difference(immediate, coast) > 100 && HasSkyBetweenStages(coast),
                        "La captura no muestra ambos cuerpos separados por un hueco visible.");
                    GD.Print($"EFECTOSVUELO separación distancia={startDistance:F2}->{finalDistance:F2}");
                }
                GD.Print($"EFECTOSVUELO {label} OK motores={active} canales={changed}");
            }

            // Escenas individuales: las piezas pasivas no necesitan motor;
            // los motores se muestran con el menor montaje alimentado del banco.
            foreach (string id in new[] {
                "capsule_small", "tank_2x4", "tank_1x2",
                "decoupler_2x1", "engine_hawk", "engine_kolibri"
            })
            {
                var isolated = new Vessel("Banco individual " + id);
                PartInstance target;
                if (id == "capsule_small")
                    target = Add(id, -1, 0);
                else if (id.StartsWith("tank_", StringComparison.Ordinal))
                {
                    target = Add(id, -1, 0);
                    Add("capsule_small", -1, target.Definition.Height);
                }
                else if (id == "decoupler_2x1")
                {
                    Add("tank_1x2", -1, 0);
                    target = Add(id, -1, 2);
                    Add("capsule_small", -1, 3);
                }
                else
                {
                    target = Add(id, -1, 0);
                    var tank = Add(id == "engine_hawk" ? "tank_2x4" : "tank_1x2", -1, target.Definition.Height);
                    Add("capsule_small", -1, target.Definition.Height + tank.Definition.Height);
                }
                Need(isolated.Validate().IsValid, "Montaje individual inválido: " + id);
                renderer.Sim = new FlightSimulator(system, isolated, earth, orbit);
                renderer.Sim.RigidBody.Angle = Math.PI / -2;
                renderer.ShowCivilFlightArt = false;
                using Image soloFlat = await Capture("pieza-" + id + "-bloques");
                var soloMarks = renderer.PartMarks.ToDictionary(mark => mark.PartId, mark => mark.Corners.ToArray());
                renderer.ShowCivilFlightArt = true;
                using Image soloCivil = await Capture("pieza-" + id + "-perfil");
                Need(SameMarks(soloMarks) && PiecePixelsChanged(soloFlat, soloCivil, soloMarks[target.Id]) > 25,
                    "No se conserva un perfil individual con la misma huella: " + id);
                AssertUprightProfile(soloCivil, soloMarks[target.Id], id);
                GD.Print($"PIELVUELO PIEZA id={id} soporte={isolated.Parts.Count - 1} huella=True ok=True");

                PartInstance Add(string part, double x, double y) => isolated.AddPart(PartCatalog.Require(part), x, y);
            }

            var rotated = new Vessel("Banco de giro de piel");
            var rotatedTank = rotated.AddPart(PartCatalog.Require("tank_2x4"), -2, 0, rotation: 1);
            rotated.AddPart(PartCatalog.Require("capsule_small"), -1, 2);
            Need(rotated.Validate().IsValid, "Acople del depósito girado inválido.");
            renderer.Sim = new FlightSimulator(system, rotated, earth, orbit);
            renderer.Sim.RigidBody.Angle = -.86;
            renderer.ShowCivilFlightArt = false;
            using Image turnedFlat = await Capture("deposito-girado-bloques");
            var rotatedMarks = renderer.PartMarks.ToDictionary(mark => mark.PartId, mark => mark.Corners.ToArray());
            renderer.ShowCivilFlightArt = true;
            using Image turnedCivil = await Capture("deposito-girado-piel");
            var tankCorners = rotatedMarks[rotatedTank.Id];
            var frame = WorldRenderer.CivilFlightFrame(rotatedTank.Rotation, tankCorners);
            Need(Difference(turnedFlat, turnedCivil) > 500 && SameMarks(rotatedMarks)
                && Mathf.IsEqualApprox(frame.Size.Y / frame.Size.X, 2),
                "La piel estiró la pieza girada o alteró la huella.");

            GD.Print($"PIELVUELO OK size={size.X}x{size.Y} arte=6 huellas=True planos=True giro=True");
            GD.Print($"EFECTOSVUELO OK size={size.X}x{size.Y} lang={locale}");
            tree.Quit(0);

            async Task<Image> Capture(string name)
            {
                renderer.QueueRedraw();
                await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                Image image = tree.Root.GetTexture().GetImage();
                Need(image.GetSize() == size, "La captura no tiene el tamaño esperado.");
                Need(image.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok, "No se pudo conservar la captura.");
                return image;
            }

            static void AssertUprightProfile(Image frame, Vector2[] corners, string id)
            {
                if (id is not ("capsule_small" or "engine_hawk" or "engine_kolibri")) return;
                // Referencia independiente del acople del dibujo: el punto se
                // mide entre las caras de la huella, no desde CivilFlightFrame.
                Vector2 across = corners[2] - corners[3], toTail = corners[0] - corners[3];
                bool HasMaterial(float x, float y)
                {
                    Vector2 p = corners[3] + x * across + y * toTail;
                    Color c = frame.GetPixel((int)p.X, (int)p.Y);
                    return c.R > .14f && c.G > .14f;
                }
                if (id == "capsule_small")
                    Need(!HasMaterial(.22f, .20f) && HasMaterial(.22f, .88f),
                        "La cápsula no muestra la base ancha detrás y el morro estrecho delante.");
                else
                    Need(!HasMaterial(.20f, .44f) && HasMaterial(.24f, .945f),
                        "El perfil no muestra la gola estrecha y la boca de tobera en la cola: " + id);
            }

            static int PiecePixelsChanged(Image a, Image b, Vector2[] corners)
            {
                int minX = Math.Max(0, (int)Math.Ceiling(corners.Min(p => p.X)) + 2);
                int maxX = Math.Min(a.GetWidth(), (int)Math.Floor(corners.Max(p => p.X)) - 2);
                int minY = Math.Max(0, (int)Math.Ceiling(corners.Min(p => p.Y)) + 2);
                int maxY = Math.Min(a.GetHeight(), (int)Math.Floor(corners.Max(p => p.Y)) - 2);
                int count = 0;
                for (int y = minY; y < maxY; y++)
                    for (int x = minX; x < maxX; x++)
                        if (a.GetPixel(x, y) != b.GetPixel(x, y)) count++;
                return count;
            }

            bool SameMarks(System.Collections.Generic.Dictionary<int, Vector2[]> before)
                => before.Count == renderer.PartMarks.Count
                    && renderer.PartMarks.All(mark => before.TryGetValue(mark.PartId, out Vector2[]? corners)
                        && corners.SequenceEqual(mark.Corners));

            static System.Collections.Generic.IEnumerable<(Vec2d World, double Radius)> StageCenters(FlightSimulator s)
            {
                static double Radius(PartInstance p) =>
                    .5 * Math.Sqrt(Math.Pow(p.Definition.Width, 2) + Math.Pow(p.Definition.Height, 2));
                foreach (PartInstance p in s.Vessel.Parts.Where(p => p.Attached))
                    yield return (s.RigidBody.LocalPointToWorld(p.LocalCenter - s.RigidBody.LocalCenterOfMass), Radius(p));
                foreach (var debris in s.Debris)
                    yield return (debris.Body.Position, Radius(debris.Part));
            }

            static int Count(FlightSimulator sim) => sim.Vessel.Parts.Count(p =>
                WorldRenderer.VisiblePower(sim, p, sim.Vessel.HasReachableFuel) > 0);
            static int AffectedRows(Image off, Image on)
            {
                byte[] original = off.GetData(), actual = on.GetData();
                int width = off.GetWidth(), height = off.GetHeight();
                int channels = original.Length / (width * height);
                int covered = 0;
                for (int y = 0; y < height; y++)
                {
                    int distinct = 0;
                    for (int x = width / 4; x < width * 3 / 4; x++)
                    {
                        int pixel = (y * width + x) * channels;
                        if (Math.Abs(original[pixel] - actual[pixel]) + Math.Abs(original[pixel + 1] - actual[pixel + 1])
                            + Math.Abs(original[pixel + 2] - actual[pixel + 2]) >= 49 && ++distinct >= 3)
                        { covered++; break; }
                    }
                }
                return covered;
            }
            static int ThreeDistinctJetsRows(Image off, Image on)
            {
                byte[] left = off.GetData(), right = on.GetData();
                int width = off.GetWidth(), height = off.GetHeight();
                int channels = left.Length / (width * height), rows = 0;
                for (int y = height / 3; y < height; y++)
                {
                    int run = 0, brightBands = 0;
                    for (int x = width / 4; x < width * 3 / 4; x++)
                    {
                        int p = (y * width + x) * channels;
                        bool bright = right[p] + right[p + 1] + right[p + 2]
                            - left[p] - left[p + 1] - left[p + 2] >= 75;
                        if (bright && ++run == 3) brightBands++;
                        if (!bright) run = 0;
                    }
                    if (brightBands == 3) rows++;
                }
                return rows;
            }
            static int Difference(Image a, Image b)
            {
                byte[] left = a.GetData();
                byte[] right = b.GetData();
                Need(left.Length == right.Length && a.GetFormat() == b.GetFormat(), "Formato de fotograma distinto.");
                return left.Where((value, i) => value != right[i]).Count();
            }
            static bool HasSkyBetweenStages(Image frame)
            {
                int center = frame.GetWidth() / 2;
                int body = 0, gap = 0, next = 0;
                for (int y = frame.GetHeight() / 4; y < frame.GetHeight() - 12; y++)
                {
                    bool IsDark(int x)
                    {
                        Color c = frame.GetPixel(x, y);
                        return c.R < .10f && c.G < .12f && c.B < .17f;
                    }
                    bool dark = IsDark(center - 8) && IsDark(center) && IsDark(center + 8);
                    if (body < 20)
                    {
                        body = dark ? 0 : body + 1;
                        continue;
                    }
                    if (dark)
                    {
                        if (next != 0) { gap = 0; next = 0; }
                        gap++;
                    }
                    else if (gap >= 18)
                    {
                        if (++next >= 20) return true;
                    }
                    else
                    {
                        gap = 0;
                    }
                }
                return false;
            }

            static void Need(bool condition, string message)
            {
                if (!condition) throw new InvalidOperationException(message);
            }
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            tree.Quit(1);
        }
    }
}
