using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Persistence;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    private static async void StartRecoveryClusterAudit()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        try
        {
            Need(DisplayServer.GetName() != "headless", "Hace falta una ventana real.");
            string folder = System.Environment.GetEnvironmentVariable("ORS_FX_EVIDENCE")
                ?? throw new InvalidOperationException("Falta la carpeta de evidencias.");
            bool large = System.Environment.GetEnvironmentVariable("ORS_FX_LARGE") == "1";
            var size = large ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            tree.Root.ContentScaleSize = tree.Root.Size = size;
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var system = DefaultSolarSystem.Create();
            var earth = system.Require("Earth");
            var moon = system.Require("Moon");
            double sea = Enumerable.Range(0, 720).Select(i => i * Math.Tau / 720)
                .First(angle => system.IsWaterAt(earth, angle));
            var standard = PartCatalog.Require("parachute_2x1");
            var cluster = PartCatalog.Require(CentralRecoveryModule.Id);
            using Image cloth = GD.Load<Texture2D>("res://Assets/Flight/Recovery/lona-central.svg").GetImage();
            Need(WorldRenderer.RecoveryHemUvForAudit.Count == 7
                && WorldRenderer.RecoveryHemUvForAudit.All(uv =>
                {
                    int x = (int)(uv.X * cloth.GetWidth()), y = (int)(uv.Y * cloth.GetHeight());
                    int edge = y + Mathf.CeilToInt(cloth.GetHeight() * .05f);
                    return cloth.GetPixel(x, y).A > .95f && cloth.GetPixel(x, edge).A < .05f;
                }),
                "Algún pasador está en el fondo transparente, no cosido a la tela.");
            var renderer = new WorldRenderer();
            tree.Root.AddChild(renderer);

            var single = Setup(earth, 250, 38, standard);
            Need(single.Vessel.TryDeployParachutes(single, out _), "No abre el paquete de control.");
            using Image old = await Capture(single, "modulo-estandar");
            Need(renderer.RecoveryClusterMarks.Count == 0
                && single.Vessel.Parts.Count(p => WorldRenderer.RecoveryCanopyVisible(single, p)) == 1
                && ParachuteRules.EffectiveDeployedArea(single) == standard.ParachuteArea,
                "La pieza estándar ya no conserva una sola vela.");

            var closed = Setup(earth, 250, 38, cluster);
            using Image packed = await Capture(closed, "modulo-central-cerrado");
            Need(renderer.RecoveryClusterMarks.Count == 0, "Aparecen velas en un paquete cerrado.");
            renderer.ShowSeparateLowClusterForAudit = true;
            using Image previousLow = await Capture(closed, "modulo-central-tapa-baja-anterior");
            renderer.ShowSeparateLowClusterForAudit = false;
            CheckFlushSilhouette(closed, packed, previousLow);
            Need(closed.Vessel.TryDeployParachutes(closed, out _), "No abre el módulo central.");
            using Image deployed = await Capture(closed, "modulo-central-abierto");
            var origin = renderer.RecoveryClusterMarks.ToArray();
            AssertCentral(closed, deployed, origin);
            var lateral = origin.OrderBy(m => m.Skirt.X).ToArray();
            Need(lateral.Zip(lateral.Skip(1), (a, b) => b.Skirt.X - a.Skirt.X)
                .All(gap => gap >= lateral[0].Width * .50f), "El abanico no separa las tres velas.");
            using Image paused = await Capture(closed, "modulo-central-pausa");
            Need(deployed.GetData().SequenceEqual(paused.GetData()), "La pausa no congela los paños.");
            Need(!packed.GetData().SequenceEqual(deployed.GetData()), "No se ven las tres velas.");
            var fixedArea = ParachuteRules.EffectiveDeployedArea(closed);

            var lunar = Setup(moon, 250, 38, cluster);
            Need(!lunar.Vessel.TryDeployParachutes(lunar, out _), "Abre sin atmósfera.");
            using Image vacuum = await Capture(lunar, "modulo-central-luna");
            Need(renderer.RecoveryClusterMarks.Count == 0 && ParachuteRules.EffectiveDeployedArea(lunar) == 0,
                "La Luna muestra o aplica un paracaídas.");

            await SolarLighting();
            if (!large)
            {
                string animation = "centro-secuencia";
                Directory.CreateDirectory(Path.Combine(folder, animation));
                bool independent = false;
                for (int i = 0; i < 24; i++)
                {
                    var shot = Setup(earth, 250, 38, cluster, i / 12d);
                    Need(shot.Vessel.TryDeployParachutes(shot, out _), "No abre la muestra de movimiento.");
                    using Image frame = await Capture(shot, Path.Combine(animation, i.ToString("D3")));
                    var marks = renderer.RecoveryClusterMarks.ToArray();
                    AssertCentral(shot, frame, marks);
                    Need(marks.All(mark => mark.Anchor.DistanceTo(origin[0].Anchor) < .001f)
                        && ParachuteRules.EffectiveDeployedArea(shot) == fixedArea,
                        "Se movió la argolla o el área física cambió con la animación.");
                    float[] displacements = marks.Zip(origin, (a, b) => a.Skirt.X - b.Skirt.X).ToArray();
                    independent |= displacements.Max() - displacements.Min() > 5f;
                }
                Need(independent, "Los tres haces se mueven al mismo compás.");
                GD.Print("CENTROSECUENCIA OK cuadros=24 fps=12 argolla=True fases=True area=True");
                await Waterline();
            }
            string? catalogDesign = System.Environment.GetEnvironmentVariable("ORS_FX_CENTRAL_DESIGN");
            if (!string.IsNullOrEmpty(catalogDesign))
                await CatalogDescent(catalogDesign);
            GD.Print($"CENTRALRECUPERACION OK size={size.X}x{size.Y} normal=1 modulo=3 punto=1 pausa=True lunaBloqueada=True area={fixedArea:F3}");
            tree.Quit(0);

            async Task SolarLighting()
            {
                var star = earth;
                while (star.Parent is not null) star = star.Parent;
                double sunAngle = (star.SolarSystemPosition(0) - earth.SolarSystemPosition(0)).AngleRadians;
                var sideA = Setup(earth, 250, 38, cluster, angle: sunAngle - Math.PI / 3);
                var sideB = Setup(earth, 250, 38, cluster, angle: sunAngle + Math.PI / 3);
                var night = Setup(earth, 250, 38, cluster, angle: sunAngle + Math.PI);
                foreach (var scene in new[] { sideA, sideB, night })
                    Need(scene.Vessel.TryDeployParachutes(scene, out _), "No abre el banco de iluminación.");

                using Image a = await Capture(sideA, "modulo-sol-lado-a");
                var la = renderer.RecoveryClusterSun;
                var mark = renderer.RecoveryClusterMarks[0].Anchor;
                var module = sideA.Vessel.Parts.Single(p => p.Definition.Id == CentralRecoveryModule.Id);
                var corners = renderer.PartMarks.Single(m => m.PartId == module.Id).Corners;
                Vector2 c = (corners[0] + corners[1]) * .5f
                    + (corners[0] - corners[3]) * .26f;
                float spread = (corners[1] - corners[0]).Length() * .14f;

                using Image b = await Capture(sideB, "modulo-sol-lado-b");
                var lb = renderer.RecoveryClusterSun;
                using Image dark = await Capture(night, "modulo-sol-oculto");
                var ln = renderer.RecoveryClusterSun;
                Need(la.Day > .8f && lb.Day > .8f && ln.Day < .05f
                    && Math.Abs(la.Direction.X) > .5f && Math.Abs(lb.Direction.X) > .5f
                    && la.Direction.X * lb.Direction.X < 0f, "El Sol no se invierte o no cae bajo el horizonte.");
                Need(renderer.RecoveryClusterMarks.Count == 3 && renderer.RecoveryClusterMarks.All(m => m.Anchor.DistanceTo(mark) < .02f),
                    "Cambió la geometría al invertir la iluminación.");
                Vector2 left = c - Vector2.Right * spread;
                Vector2 right = c + Vector2.Right * spread;
                float dl = Luma(a, left) - Luma(b, left), dr = Luma(a, right) - Luma(b, right);
                Need(dl * dr < 0f && Math.Abs(dl) > .015f && Math.Abs(dr) > .015f
                    && Luma(dark, c) > .20f && Luma(dark, c) < .66f,
                    "No cambia el lado iluminado de la tapa o la noche pierde legibilidad.");
                GD.Print($"CENTRALSOL OK size={size.X}x{size.Y} izquierdaDerecha=True bajoHorizonte=True nocheLegible=True sombras={dl:F3}/{dr:F3}");

                static float Luma(Image image, Vector2 p)
                {
                    Color rgb = image.GetPixel((int)p.X, (int)p.Y);
                    return rgb.R * .2126f + rgb.G * .7152f + rgb.B * .0722f;
                }
            }

            FlightSimulator Setup(CelestialBody body, double height, double relative, PartDefinition pack,
                double time = 0, double? angle = null)
            {
                var vessel = new Vessel("Banco de recuperación central");
                vessel.AddPart(PartCatalog.Require("heat_shield_2x1"), -1, -1);
                vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 0);
                vessel.AddPart(pack, -1, 2);
                Need(vessel.Validate().IsValid && vessel.Parts.Count == 3, "El montaje central no es válido.");
                double radial = angle ?? sea;
                Vec2d position = Vec2d.FromAngle(radial, system.SurfaceRadiusAt(body, radial) + height);
                var sim = new FlightSimulator(system, vessel, body, new OrbitalState(time, position,
                    CoRotation.VelocityAt(body, position) + Vec2d.FromAngle(radial, -relative)));
                sim.RigidBody.Angle = radial - Math.PI / 2;
                return sim;
            }

            async Task CatalogDescent(string path)
            {
                Vessel vessel = VesselDesignStore.LoadFile(path);
                PartInstance pack = vessel.Parts.Single(p => p.Definition.Id == CentralRecoveryModule.Id);
                Need(vessel.Validate().IsValid && vessel.Parts.Count == 3 && pack.Definition.ParachuteArea == 18d,
                    "No se puede volar el montaje que el editor guardó.");
                var pos = Vec2d.FromAngle(sea, system.SurfaceRadiusAt(earth, sea) + 12_000);
                var sim = new FlightSimulator(system, vessel, earth,
                    new OrbitalState(0, pos, CoRotation.VelocityAt(earth, pos) + Vec2d.FromAngle(sea, -825)));
                sim.RigidBody.Angle = sea - Math.PI / 2;
                bool hot = false, partial = false, full = false;
                string[] abStages = ["parcial", "completa", "agua"];
                var ab = abStages.ToDictionary(k => k, _ => false);
                for (int step = 0; step < 10_000 && sim.Mode == FlightMode.Physics; step++)
                {
                    if (!pack.ParachuteDeployed) vessel.TryDeployParachutes(sim, out _);
                    if (!hot && sim.PeakTemperature > 100)
                    {
                        Need(!pack.ParachuteDeployed, "La carga térmica debe preceder a la apertura.");
                        using Image entry = await Capture(sim, "catalogo-entrada");
                        await CompareHem(sim, "cerrada");
                        hot = true;
                    }
                    if (!partial && pack.ParachuteDeployed && ParachuteRules.PhaseOf(sim) == ParachutePhase.Partial)
                    {
                        using Image opening = await Capture(sim, "catalogo-apertura-parcial");
                        Need(hot && renderer.RecoveryClusterMarks.Count == 3, "Falta alguna vela o hito anterior.");
                        await CompareLook(sim, "parcial");
                        await CompareHem(sim, "parcial");
                        partial = true;
                    }
                    if (!full && pack.ParachuteDeployed && ParachuteRules.PhaseOf(sim) == ParachutePhase.Full)
                    {
                        using Image opening = await Capture(sim, "catalogo-apertura-completa");
                        Need(partial, "Falta apertura parcial.");
                        AssertCentral(sim, opening, renderer.RecoveryClusterMarks.ToArray());
                        await CompareLook(sim, "completa");
                        await CompareHem(sim, "completa");
                        using Image detail = await Capture(sim, "catalogo-detalle-argolla", 1.35);
                        var marks = renderer.RecoveryClusterMarks;
                        Need(marks.Count == 3 && marks.All(m => m.Anchor.DistanceTo(marks[0].Anchor) < .001f),
                            "El primer plano separa los anclajes.");
                        full = true;
                    }

                    // La última proyección aérea se conserva para el colapso al tocar.
                    if (full && sim.Altitude < 35 && step % 8 == 0)
                    {
                        renderer.QueueRedraw();
                        await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    }
                    sim.AdvancePhysics(.05);
                }
                Need(hot && partial && full && sim.Mode == FlightMode.Splashed
                    && ReferenceEquals(sim.Vessel, vessel) && vessel.Parts.All(p => p.Attached),
                    "El montaje salido del editor no llegó entero al agua.");
                using Image contact = await Capture(sim, "catalogo-contacto");
                float fold = 0;
                for (int i = 1; i <= 23; i++)
                {
                    sim.AdvancePhysics(1d / 12d);
                    if (i is not (13 or 18 or 23)) continue;
                    using Image collapse = await Capture(sim, i switch
                    {
                        13 => "catalogo-holgura",
                        18 => "catalogo-detalle-pliegue",
                        _ => "catalogo-caida",
                    }, i == 18 ? 2 : 1);
                    var marks = renderer.RecoveryClusterMarks.ToArray();
                    Need(marks.Length > 0 && marks.All(m => m.Anchor.DistanceTo(marks[0].Anchor) < .001f),
                        "Los cordones se separaron durante el pliegue.");
                    fold = Math.Max(fold, marks.Max(m => m.FoldDepth));
                    if (i == 13) await CompareLook(sim, "agua");
                    if (i == 18) await CompareHem(sim, "agua", 2);
                }
                Need(ab.Values.All(ok => ok), "Falta una comparación A/B del montaje.");
                Need(fold > .19f, "El primer plano no registró un pliegue real.");
                GD.Print($"CENTRALCATALOGOVUELO OK tresVelas=True unaArgolla=True mismoDiseno=True entradaPreparada=True pliegue={fold:F3} impacto={sim.LastImpactSpeed:F3}");

                async Task CompareHem(FlightSimulator state, string phase, double zoom = 1)
                {
                    string Stamp() => FormattableString.Invariant(
                        $"{state.Time:R};{state.Altitude:R};{state.CurrentBody.CodeName};{state.Mode};{state.RigidBody.Position.X:R};{state.RigidBody.Position.Y:R};{state.RigidBody.Velocity.X:R};{state.RigidBody.Velocity.Y:R};{vessel.TotalMass:R};{ParachuteRules.EffectiveDeployedArea(state):R}");
                    string priorState = Stamp();
                    renderer.UsePriorHemForAudit = true;
                    using Image prior = await Capture(state, "costura-anterior-" + phase, zoom);
                    var before = renderer.RecoveryClusterMarks.ToArray();
                    renderer.UsePriorHemForAudit = false;
                    using Image current = await Capture(state, "costura-nueva-" + phase, zoom);
                    var after = renderer.RecoveryClusterMarks.ToArray();
                    Need(priorState == Stamp(), "El A/B cambió el cuerpo, la altura o el estado.");
                    bool same = prior.GetData().SequenceEqual(current.GetData());
                    if (phase == "cerrada")
                    {
                        Need(same && before.Length == 0 && after.Length == 0, "Cambió el perfil de la cápsula cerrada.");
                        GD.Print("CENTRALCOSTURAAB OK fase=cerrada pixelesIdenticos=True");
                        return;
                    }
                    float priorError = before.Length == 0 ? 0f : before.Max(mark => mark.CordHemError);
                    float currentError = after.Length == 0 ? -1f : after.Max(mark => mark.CordHemError);
                    int returned = after.Sum(mark => mark.ReturnedFaces);
                    Need(!same && before.Length == 3 && after.Length == 3 && priorError > .5f && currentError >= 0f && currentError < .001f
                        && before.Zip(after, (a, b) => a.Anchor == b.Anchor && a.Bounds == b.Bounds && a.Skirt == b.Skirt).All(match => match),
                        $"No se cose el cordón al pasador o cambió el encuadre ({phase}): {priorError:F2}→{currentError:F3}; caras={returned}.");
                    Need(phase == "agua" ? returned > 0 : returned == 0,
                        $"El orden del revés no corresponde a la fase ({phase}): {returned}.");
                    GD.Print($"CENTRALCOSTURAAB OK fase={phase} estadoIdentico=True anclajeComun=True errorPx={priorError:F3}→{currentError:F3} carasRevueltas={returned}");
                }

                async Task CompareLook(FlightSimulator state, string phase)
                {
                    string Stamp()
                        => FormattableString.Invariant(
                            $"{state.Time:R};{state.RigidBody.Position.X:R};{state.RigidBody.Position.Y:R};{state.RigidBody.Velocity.X:R};{state.RigidBody.Velocity.Y:R};{vessel.TotalMass:R};{ParachuteRules.EffectiveDeployedArea(state):R}");
                    string start = Stamp();
                    renderer.UseCatalogScaleForAudit = true;
                    using Image baseline = await Capture(state, "arte-anterior-" + phase);
                    var prior = renderer.RecoveryClusterMarks.ToArray();
                    renderer.UseCatalogScaleForAudit = false;
                    using Image chosen = await Capture(state, "arte-nuevo-" + phase);
                    var now = renderer.RecoveryClusterMarks.ToArray();
                    var cabin = vessel.Parts.Single(p => p.Definition.Id == "capsule_small");
                    Vector2[] outline = renderer.PartMarks.Single(m => m.PartId == cabin.Id).Corners;
                    float capsuleWidth = (outline[0] - outline[1]).Length();
                    float beforeRatio = prior.Average(m => m.Width) / capsuleWidth;
                    float afterRatio = now.Average(m => m.Width) / capsuleWidth;
                    var screen = new Rect2(7, 7, size.X - 14, size.Y - 14);
                    float beforeCord = prior.Average(m => m.Skirt.DistanceTo(m.Anchor));
                    float afterCord = now.Average(m => m.Skirt.DistanceTo(m.Anchor));
                    Need(start == Stamp() && prior.Length == 3 && now.Length == 3
                        && now.All(m => screen.Encloses(m.Bounds) && m.Anchor.DistanceTo(prior[0].Anchor) < .001f),
                        $"La comparación alteró el estado, el anclaje o recortó tela ({phase}).");
                    if (phase == "completa")
                        Need(afterRatio is >= 1.8f and <= 2.45f && afterRatio > beforeRatio * 1.07
                            && afterCord <= beforeCord * 1.015f,
                            $"Proporción sin mejora o cordón alargado: {beforeRatio:F2}→{afterRatio:F2}; {beforeCord:F1}→{afterCord:F1}.");
                    GD.Print($"CENTRALARTEAB OK fase={phase} antes={beforeRatio:F3} ahora={afterRatio:F3} cuerdaAntes={beforeCord:F1} cuerdaAhora={afterCord:F1} dentro=True estadoIdentico=True");
                    ab[phase] = true;
                }
            }

            async Task Waterline()
            {
                const int frames = 40;
                var earlier = await Record(true);
                var revised = await Record(false);
                Need(earlier.States.SequenceEqual(revised.States)
                    && Math.Abs(earlier.Impact - revised.Impact) < 1e-9,
                    "La revisión visual modificó el recorrido físico.");
                Need(earlier.FoldDepth < .001f && !earlier.HemReversed && revised.FoldDepth > .19f
                    && revised.HemReversed && revised.DifferentShapes && revised.MaxDrift < 45f
                    && revised.FellToWater, "No hay pliegue local, fases distintas o caída continua.");
                GD.Print($"CENTRALAGUA OK tension=True holgura=True giro=True sinAplastar=True retirada=True impacto={revised.Impact:F3}");
                GD.Print($"CENTRALPLIEGUE OK anterior=2c85caa cuadros={frames} fps=12 irregular=True revierteBorde=True agua=True fisicaIdentica=True profundidad={revised.FoldDepth:F3} maxPaso={revised.MaxDrift:F3}");

                async Task<(double Impact, string[] States, float FoldDepth, bool HemReversed, bool DifferentShapes,
                    float MaxDrift, bool FellToWater)> Record(bool prior)
                {
                    renderer.UsePriorClusterForAudit = prior;
                    var sim = Setup(earth, 35, 20, cluster);
                    Need(sim.Vessel.TryDeployParachutes(sim, out _), "No abre el descenso real a agua.");
                    string sequence = prior ? "colapso-referencia" : "colapso-pliegues";
                    Directory.CreateDirectory(Path.Combine(folder, sequence));
                    using Image sky = await Capture(sim, prior ? "modulo-anterior-antes-de-agua" : "modulo-central-antes-de-agua");
                    var reference = renderer.RecoveryClusterMarks.ToArray();
                    if (!prior) AssertCentral(sim, sky, reference);
                    for (int i = 0; i < 2000 && sim.Mode == FlightMode.Physics; i++)
                        sim.AdvancePhysics(.025);
                    Need(sim.Mode == FlightMode.Splashed && sim.LastImpactSpeed > 0, "No ameriza la cápsula de prueba.");
                    using Image contact = await Capture(sim, prior ? "modulo-anterior-contacto" : "modulo-central-contacto");
                    var lastTaut = renderer.RecoveryClusterMarks.ToArray();
                    Need(lastTaut.Length == 3 && lastTaut.All(m => m.Slack < .1f), "El contacto pierde las velas antes de tiempo.");
                    var states = new string[frames];
                    float foldDepth = 0f, maxStep = 0f;
                    bool reversed = false, distinct = false, water = false;
                    var previous = lastTaut;
                    for (int f = 0; f < frames; f++)
                    {
                        if (f > 0) sim.AdvancePhysics(1d / 12d);
                        using Image frame = await Capture(sim, Path.Combine(sequence, f.ToString("D3")));
                        if (f == 13)
                        {
                            using Image slack = await Capture(sim, prior ? "modulo-anterior-holgura" : "modulo-central-holgura");
                            Need(renderer.RecoveryClusterMarks.Count == 3 && renderer.RecoveryClusterMarks.All(m => m.Slack > 1f),
                                "Se perdió un haz antes de que pueda ganar holgura.");
                        }
                        if (f == 23)
                            using (Image fall = await Capture(sim, prior ? "modulo-anterior-caida" : "modulo-central-caida")) { }
                        var marks = renderer.RecoveryClusterMarks.ToArray();
                        if (marks.Length > 0)
                        {
                            Need(marks.All(m => m.Height / m.Width > .31f),
                                "La malla se comprime en conjunto en vez de plegarse.");
                            foldDepth = Math.Max(foldDepth, marks.Max(m => m.FoldDepth));
                            reversed |= marks.Any(m => m.HemReversed);
                            if (marks.Length == 3)
                            {
                                distinct |= marks.Max(m => m.FoldDepth) - marks.Min(m => m.FoldDepth) > .17f;
                                Need(marks.All(mark => mark.Anchor.DistanceTo(marks[0].Anchor) < .001f),
                                    "Los cordones se separaron de la argolla.");
                            }
                            if (marks.Length == previous.Length)
                                maxStep = Math.Max(maxStep, marks.Zip(previous, (a, b) => a.Skirt.DistanceTo(b.Skirt)).Max());
                            water |= marks.Any(m => m.Skirt.Y > size.Y * .49f && m.Alpha > .05f);
                        }
                        previous = marks;
                        states[f] = FormattableString.Invariant(
                            $"{sim.Time:R};{sim.RigidBody.Position.X:R};{sim.RigidBody.Position.Y:R};{sim.RigidBody.Velocity.X:R};{sim.RigidBody.Velocity.Y:R};{sim.Vessel.TotalMass:R};{sim.Mode}");
                    }
                    using Image still = await Capture(sim, prior ? "modulo-anterior-retirada" : "modulo-central-retirada");
                    Need(renderer.RecoveryClusterMarks.Count == 0 && sim.Vessel.Parts.Count(p => p.ParachuteDeployed) == 1,
                        "El efecto no termina o altera la bandera física.");
                    renderer.UsePriorClusterForAudit = false;
                    return (sim.LastImpactSpeed, states, foldDepth, reversed, distinct, maxStep, water);
                }
            }

            void AssertCentral(FlightSimulator sim, Image image, WorldRenderer.RecoveryClusterMark[] marks)
            {
                Need(marks.Length == 3 && marks.All(mark => mark.Anchor.DistanceTo(marks[0].Anchor) < .001f),
                    "Las tres velas no nacen de una sola argolla.");
                var module = sim.Vessel.Parts.Single(p => p.Definition.Id == CentralRecoveryModule.Id);
                Need(WorldRenderer.RecoveryMountFits(module, sim.Vessel.Parts.Single(p => p.Definition.Id == "capsule_small")),
                    "El módulo no está en la tapa de una sola cápsula.");
                var bounds = renderer.PartMarks.Single(m => m.PartId == module.Id).Corners;
                Vector2 roof = (bounds[0] + bounds[1]) * .5f;
                Vector2 inner = bounds[0] - bounds[3];
                Need(marks[0].Anchor.DistanceTo(roof) < inner.Length() * .12f,
                    "La argolla no está en el propio morro.");
                var p = marks[0].Anchor;
                Color material = image.GetPixel((int)p.X, (int)p.Y);
                Need(material.R > .23f && material.G > .22f, "Se ve el fondo en el punto de anclaje.");
                Vector2 seam = roof + inner * .18f;
                Color join = image.GetPixel((int)seam.X, (int)seam.Y);
                Need(join.R > .20f && join.G > .20f, "Se ve el cielo entre la tapa y la cápsula.");
                foreach (var sail in marks)
                {
                    Vector2 dome = sail.Skirt + Vector2.Right.Rotated(sail.Angle) * sail.Height * .51f;
                    Color fabric = image.GetPixel((int)dome.X, (int)dome.Y);
                    Need(fabric.R > .23f && fabric.G > .17f, "Falta tela visible de una de las velas.");
                }
            }

            void CheckFlushSilhouette(FlightSimulator sim, Image flush, Image former)
            {
                var module = sim.Vessel.Parts.Single(p => p.Definition.Id == CentralRecoveryModule.Id);
                var tile = renderer.PartMarks.Single(m => m.PartId == module.Id).Corners;
                Vector2 roof = (tile[0] + tile[1]) * .5f;
                Vector2 inner = tile[0] - tile[3];
                Vector2 lateral = tile[1] - tile[0];
                int highFlush = 0, highFormer = 0;
                for (int row = 3; row <= 45; row++)
                for (int col = -15; col <= 15; col++)
                {
                    Vector2 sample = roof + lateral * (col / 100f) - inner * (row / 100f);
                    if (Lit(flush, sample)) highFlush++;
                    if (Lit(former, sample)) highFormer++;
                }
                Need(highFormer > 200 && highFlush < highFormer * .08f,
                    "El perfil enrasado conserva un cuerpo visible sobre la cubierta.");
                Need(Lit(flush, roof + inner * .17f)
                    && module.Attached && sim.Vessel.Parts.Count == 3 && sim.Vessel.Validate().IsValid,
                    "La tapa visual se separó de la cápsula o se modificó la pieza real.");
                GD.Print($"CENTRALRAS OK size={size.X}x{size.Y} unaSilueta=True huella=True techoAntes={highFormer} techoAhora={highFlush}");

                static bool Lit(Image image, Vector2 p)
                {
                    Color rgb = image.GetPixel((int)p.X, (int)p.Y);
                    return rgb.R > .20f && rgb.G > .22f;
                }
            }

            async Task<Image> Capture(FlightSimulator sim, string name, double zoomFactor = 1)
            {
                renderer.Sim = sim;
                renderer.Zoom = (Math.Max(0, sim.Altitude) + 14) / 14 * 1.65 * zoomFactor;
                renderer.QueueRedraw();
                await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                Image image = tree.Root.GetTexture().GetImage();
                Need(image.GetSize() == size && image.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok,
                    "No se pudo guardar la captura nativa: " + name);
                return image;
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
