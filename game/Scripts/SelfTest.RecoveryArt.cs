using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    private static async void StartRecoveryArtAudit()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        try
        {
            if (DisplayServer.GetName() == "headless") throw new InvalidOperationException("Hace falta una ventana real.");
            string folder = System.Environment.GetEnvironmentVariable("ORS_FX_EVIDENCE")
                ?? throw new InvalidOperationException("Falta la carpeta de evidencias.");
            bool large = System.Environment.GetEnvironmentVariable("ORS_FX_LARGE") == "1";
            var size = large ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            tree.Root.ContentScaleSize = tree.Root.Size = size;
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var system = DefaultSolarSystem.Create();
            var earth = system.Require("Earth");
            var moon = system.Require("Moon");
            var renderer = new WorldRenderer();
            tree.Root.AddChild(renderer);

            foreach (string label in new[] { "capsula", "escudo", "paracaidas", "montaje" })
            {
                var sim = Below(earth, 1000, Build(label));
                renderer.ShowRecoveryArt = true;
                renderer.ShowRecoveryExterior = false;
                using Image previous = await Take(label + "-aspecto-anterior");
                if (label != "capsula") renderer.ShowRecoveryArt = false;
                using Image? flat = label == "capsula" ? null : await Take(label + "-bloques");
                var original = renderer.PartMarks.ToDictionary(mark => mark.PartId, mark => mark.Corners.ToArray());
                renderer.ShowRecoveryArt = true;
                renderer.ShowRecoveryExterior = true;
                using Image art = await Take(label + "-perfil");
                Need(Different(previous, art) > 200 && (flat is null || Different(flat, art) > 200)
                    && renderer.PartMarks.Count == original.Count &&
                    renderer.PartMarks.All(mark => original[mark.PartId].SequenceEqual(mark.Corners)),
                    "Los perfiles no conservan la huella o no se dibujan: " + label);
                if (label is "escudo" or "montaje")
                {
                    var shield = sim.Vessel.Parts.Single(p => p.Definition.Id == "heat_shield_2x1");
                    Need(Material(shield, previous, .50f, .52f) && !Material(shield, art, .50f, .52f)
                         && Material(shield, art, .50f, .07f),
                        "El escudo fino no muestra piel en la base o sigue formando otro piso.");
                }
                if (label is "paracaidas" or "montaje")
                {
                    var pack = sim.Vessel.Parts.Single(p => p.Definition.Id == "parachute_2x1");
                    var cabin = sim.Vessel.Parts.Single(p => p.Definition.Id == "capsule_small");
                    CheckMount(pack, cabin, art);
                    Need(Material(pack, previous, .20f, .82f) && !Material(pack, art, .20f, .82f)
                         && Material(pack, art, .50f, .82f),
                        "La tapa aún sobresale o ya no se ve concentrada en el morro.");
                    pack.GridY += 1;
                    Need(!WorldRenderer.RecoveryMountFits(pack, cabin), "Dibujaría una unión sobre una celda vacía.");
                    pack.GridY -= 1;
                    pack.GridX += 1;
                    Need(!WorldRenderer.RecoveryMountFits(pack, cabin), "Dibujaría una unión lateral descentrada.");
                    pack.GridX -= 1;
                    pack.Rotation = 1;
                    Need(!WorldRenderer.RecoveryMountFits(pack, cabin), "Dibujaría una unión con el paquete girado.");
                    pack.Rotation = 0;
                    pack.Attached = false;
                    Need(!WorldRenderer.RecoveryMountFits(pack, cabin), "Dibujaría una unión a un paquete desprendido.");
                }
            }

            var thermal = Build("escudo");
            var bare = Build("capsula");
            thermal.ApplyHeating(400, new Vec2d(0, -1), 2, .5);
            bare.ApplyHeating(400, new Vec2d(0, -1), 2, .5);
            Need(thermal.Parts.Single(p => p.Definition.Id == "heat_shield_2x1").Temperature > 0
                && thermal.Parts.Single(p => p.Definition.Id == "capsule_small").Temperature < bare.Parts.Single().Temperature,
                "El banco térmico no confirmó protección aguas abajo en el juego.");

            int partial = await Opening(1000, ParachutePhase.Partial, "apertura-parcial");
            int full = await Opening(250, ParachutePhase.Full, "apertura-completa");
            Need(full > partial + 20, "La lona de apertura completa no ocupa más ancho que la parcial.");
            var empty = Below(moon, 250, Build("montaje"));
            Need(!empty.Vessel.TryDeployParachutes(empty, out _) && !empty.Vessel.Parts.Any(p => p.ParachuteDeployed)
                && ParachuteRules.EffectiveDeployedArea(empty) == 0, "La Luna no debe desplegar ni frenar.");
            using Image lunar = await Take("luna-sin-lona");
            await CompareCanopies();
            if (!large)
            {
                await RecordDescent();
                await RecordContinuousRecovery();
            }
            GD.Print($"RECUPERACIONARTE OK size={size.X}x{size.Y} escudo=True montaje=True fases={partial}/{full} lunaBloqueada=True unionVisual=True exteriorV2=True cordones=True");
            tree.Quit(0);

            static Vessel Build(string label)
            {
                var vessel = new Vessel("Banco de recuperación " + label);
                vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 0);
                if (label is "escudo" or "montaje")
                    vessel.AddPart(PartCatalog.Require("heat_shield_2x1"), -1, -1);
                if (label is "paracaidas" or "montaje")
                    vessel.AddPart(PartCatalog.Require("parachute_2x1"), -1, 2);
                Need(vessel.Validate().IsValid, "Montaje no válido: " + label);
                return vessel;
            }

            FlightSimulator Below(CelestialBody body, double height, Vessel vessel, double now = 0, double motion = 0)
            {
                // Perfil ficticio: velocidad de descenso respecto al aire del
                // juego y altura sobre el terreno representado por el juego.
                const double angle = .62;
                double soil = system.TerrainHeightAt(body, angle);
                Vec2d pos = Vec2d.FromAngle(angle, body.Radius + soil + height);
                Vec2d falling = Vec2d.FromAngle(angle + motion, -38);
                var sim = new FlightSimulator(system, vessel, body,
                    new OrbitalState(now, pos, CoRotation.VelocityAt(body, pos) + falling));
                sim.RigidBody.Angle = angle - Math.PI / 2;
                renderer.Sim = sim;
                // Misma escala para contrastar la anchura de ambas fases.
                renderer.Zoom = (sim.Altitude + 14) / 14 * 1.65;
                return sim;
            }

            async Task<int> Opening(double height, ParachutePhase phase, string name)
            {
                var sim = Below(earth, height, Build("montaje"));
                var chute = sim.Vessel.Parts.Single(p => p.Definition.Id == "parachute_2x1");
                using Image closed = await Take(name + "-cerrada-control");
                Need(!WorldRenderer.RecoveryCanopyVisible(sim, chute)
                    && sim.Vessel.TryDeployParachutes(sim, out _) && chute.ParachuteDeployed
                    && WorldRenderer.RecoveryCanopyVisible(sim, chute)
                    && ParachuteRules.PhaseOf(sim) == phase && ParachuteRules.EffectiveDeployedArea(sim) > 0,
                    "No se alcanzó la fase visual real: " + name);
                using Image open = await Take(name);
                Need(Different(closed, open) > 200, "La lona no cambia los píxeles: " + name);
                var cabin = sim.Vessel.Parts.Single(p => p.Definition.Id == "capsule_small");
                CheckMount(chute, cabin, closed);
                CheckMount(chute, cabin, open);
                CheckCordAttachment(chute, closed, open);
                int min = size.X, max = 0;
                for (int y = size.Y / 10; y < size.Y * .46; y++)
                    for (int x = size.X / 4; x < size.X * 3 / 4; x++)
                        if (open.GetPixel(x, y) != closed.GetPixel(x, y))
                        { min = Math.Min(min, x); max = Math.Max(max, x); }
                Need(max > min, "No hay lona en la franja sobre la cápsula.");
                return max - min;
            }

            async Task CompareCanopies()
            {
                var sim = Below(earth, 250, Build("montaje"));
                Need(sim.Vessel.TryDeployParachutes(sim, out _), "No abre el escenario común de comparación.");
                renderer.ShowLegacyRecoveryCanvasForAudit = true;
                using Image old = await Take("lona-anterior");
                renderer.ShowLegacyRecoveryCanvasForAudit = false;
                using Image current = await Take("lona-volumen");
                using Image paused = await Take("lona-pausa");
                Need(Different(old, current) > 700 && Different(current, paused) == 0,
                    "No cambia la lona o late a reloj de pared en la escena congelada.");
                foreach (var (name, motion, now) in new[] {
                    ("lona-inclinada-izquierda", -.38, 1.0),
                    ("lona-inclinada-derecha", .46, 1.0),
                    ("lona-movimiento", 0d, 2.0) })
                {
                    sim = Below(earth, 250, Build("montaje"), now, motion);
                    Need(sim.Vessel.TryDeployParachutes(sim, out _), "No abre la muestra: " + name);
                    using Image shifted = await Take(name);
                    Need(Different(current, shifted) > 300, "La lona queda inmóvil en: " + name);
                }
                var multiple = Build("montaje");
                multiple.AddPart(PartCatalog.Require("capsule_small"), 1, 0);
                multiple.AddPart(PartCatalog.Require("parachute_2x1"), 1, 2);
                Need(multiple.Validate().IsValid, "El montaje visual de dos unidades no es válido.");
                sim = Below(earth, 250, multiple, .6);
                Need(multiple.TryDeployParachutes(sim, out _)
                    && multiple.Parts.Count(p => WorldRenderer.RecoveryCanopyVisible(sim, p)) == 2,
                    "El banco no tiene dos unidades visibles y en uso.");
                using Image dual = await Take("lona-doble");
                var triple = Build("montaje");
                // Una sola cápsula: dos soportes alojan los paquetes laterales.
                // Todas son piezas existentes unidas, sin velas decorativas extra.
                foreach (int side in new[] { -1, 1 })
                {
                    triple.AddPart(PartCatalog.Require("strut_1x1"), side < 0 ? -2 : 1, 1);
                    triple.AddPart(PartCatalog.Require("parachute_2x1"), side < 0 ? -3 : 1, 2);
                }
                Need(triple.Validate().IsValid && triple.Parts.Count(p => p.Definition.Id == "capsule_small") == 1,
                    "El montaje de una cápsula con tres paquetes no es válido.");
                sim = Below(earth, 250, triple, .6);
                Need(triple.TryDeployParachutes(sim, out _), "No abre el conjunto de tres.");
                var packs = triple.Parts.Where(p => p.ParachuteDeployed).ToArray();
                Need(packs.Length == 3, "El banco no tiene tres paquetes desplegados.");
                packs[1].ParachuteDeployed = packs[2].ParachuteDeployed = false;
                using Image solo = await Take("lona-una-de-tres");
                Need(renderer.RecoveryCanopyMarks.Count == 1, "Aparecieron velas sin desplegar.");
                packs[1].ParachuteDeployed = packs[2].ParachuteDeployed = true;
                using Image full = await Take("lona-tres");
                var capsule = triple.Parts.Single(p => p.Definition.Id == "capsule_small");
                foreach (var support in triple.Parts.Where(p => p.Definition.Id == "strut_1x1"))
                {
                    var pack = packs.Single(p => WorldRenderer.RecoverySupportSide(support, capsule, p) != 0);
                    var corners = renderer.PartMarks.Single(m => m.PartId == support.Id).Corners;
                    int direction = WorldRenderer.RecoverySupportSide(support, capsule, pack);
                    Vector2 sample = (corners[0] + corners[2]) * .5f
                        + (corners[1] - corners[0]) * (.79f * direction);
                    Color bridge = full.GetPixel((int)sample.X, (int)sample.Y);
                    Need(bridge.R > .28f && bridge.G > .30f, "El soporte conserva un hueco visible.");
                    pack.Attached = false;
                    Need(WorldRenderer.RecoverySupportSide(support, capsule, pack) == 0, "Aparece una unión falsa.");
                    pack.Attached = true;
                }
                var basis = renderer.RecoveryCanopyMarks.OrderBy(p => p.Anchor.X).ToArray();
                Need(basis.Length == 3, "No aparecen tres velas diferentes.");
                var lateral = basis.OrderBy(p => p.Skirt.X).ToArray();
                Need(lateral.Zip(lateral.Skip(1), (a, b) => b.Skirt.X - a.Skirt.X)
                    .All(distance => distance > lateral[0].Width * .66f), "El abanico superpone las velas.");
                double deployedArea = ParachuteRules.EffectiveDeployedArea(sim);
                using Image stable = await Take("lona-tres-pausa");
                Need(Different(full, stable) == 0, "La foto de tres telas no se congela al pausar.");
                if (!large)
                {
                    await TresEnMovimiento(triple, basis, deployedArea);
                    await TresSobreElAgua(triple);
                }
                GD.Print($"LONARECUPERACION OK size={size.X}x{size.Y} lonaNueva=True pausa=True angulos=2 unidades=2");
                GD.Print($"VELASDESPLIEGUE OK size={size.X}x{size.Y} control=1 total=3 pausa=True capsulas=1 soportes=True area={deployedArea:F3}");

                async Task TresSobreElAgua(Vessel rig)
                {
                    // Simulación real de flotación/impacto, sin reposicionar al tocar.
                    double water = Enumerable.Range(0, 720).Select(i => i * Math.Tau / 720)
                        .First(a => system.IsWaterAt(earth, a));
                    Vec2d position = Vec2d.FromAngle(water, system.SurfaceRadiusAt(earth, water) + 35);
                    Vec2d fall = Vec2d.FromAngle(water, -20);
                    foreach (var pack in rig.Parts) pack.ParachuteDeployed = false;
                    var flight = new FlightSimulator(system, rig, earth,
                        new OrbitalState(0, position, CoRotation.VelocityAt(earth, position) + fall));
                    flight.RigidBody.Angle = water - Math.PI / 2;
                    renderer.Sim = flight;
                    Need(rig.TryDeployParachutes(flight, out _), "No abre el conjunto sobre el agua.");
                    using Image aire = await Capture("velas-tres-antes-del-agua");
                    Need(renderer.RecoveryCanopyMarks.Count == 3, "No hay tres velas antes del amerizaje.");
                    for (int i = 0; i < 1600 && flight.Mode == FlightMode.Physics; i++)
                        flight.AdvancePhysics(.025);
                    Need(flight.Mode == FlightMode.Splashed, "El conjunto no amerizó en la prueba.");
                    using Image contacto = await Capture("velas-tres-contacto");
                    Need(renderer.RecoveryCanopyMarks.Count == 3, "Alguna tela desaparece en el contacto.");
                    var contact = renderer.RecoveryCanopyMarks.OrderBy(m => m.Anchor.X).ToArray();
                    flight.AdvancePhysics(1.23);
                    using Image caida = await Capture("velas-tres-colapso");
                    var collapsed = renderer.RecoveryCanopyMarks.OrderBy(m => m.Anchor.X).ToArray();
                    Need(collapsed.Length == 3 && collapsed.Max(m => m.Alpha) - collapsed.Min(m => m.Alpha) > .10f
                        && collapsed.Zip(contact, (a, b) => Math.Abs(a.Skirt.Y - a.Anchor.Y)
                            / Math.Max(1f, Math.Abs(b.Skirt.Y - b.Anchor.Y))).All(ratio => ratio < .72f), "El colapso triple no es visible ni escalonado.");
                    flight.AdvancePhysics(1.10);
                    using Image retirada = await Capture("velas-tres-retirada");
                    Need(renderer.RecoveryCanopyMarks.Count == 0, "Cuelga una tela después del efecto.");
                    GD.Print($"VELASTRESAGUA OK contacto=3 colapso=3 retirada=0 impacto={flight.LastImpactSpeed:F3}");

                    async Task<Image> Capture(string name)
                    {
                        renderer.Zoom = (Math.Max(0, flight.Altitude) + 14) / 14 * 1.65;
                        return await Take(name);
                    }
                }

                async Task TresEnMovimiento(Vessel rig, WorldRenderer.RecoveryCanopyPoseMark[] original, double area)
                {
                    const int count = 18;
                    string path = "velas-secuencia";
                    Directory.CreateDirectory(Path.Combine(folder, path));
                    bool movimientoDistinto = false;
                    for (int i = 0; i < count; i++)
                    {
                        var frameSim = Below(earth, 250, rig, .6 + i / 12d);
                        using Image frame = await Take(Path.Combine(path, i.ToString("D3")));
                        var actual = renderer.RecoveryCanopyMarks.OrderBy(p => p.Anchor.X).ToArray();
                        Need(actual.Length == 3 && actual.Zip(original, (a, b) => a.Anchor.DistanceTo(b.Anchor))
                            .All(distance => distance < .001f), "Un anclaje se mueve respecto a su paquete.");
                        Need(ParachuteRules.EffectiveDeployedArea(frameSim) == area, "Cambió el área física en la prueba de arte.");
                        if (i > 0)
                        {
                            float[] offsets = actual.Zip(original, (a, b) => a.Skirt.X - b.Skirt.X).ToArray();
                            movimientoDistinto |= offsets.Max() - offsets.Min() > 5f;
                        }
                    }
                    Need(movimientoDistinto, "Las tres telas se mueven al mismo compás.");
                    GD.Print($"SECUENCIAVELAS OK cuadros={count} fps=12 anclajes=True fases=True area=True");
                }
            }

            // Verifica que la cuerda se ve pegada al paquete, no solo
            // que hay lona en otra zona del fotograma.
            void CheckCordAttachment(PartInstance pack, Image closed, Image open)
            {
                var corners = renderer.PartMarks.Single(m => m.PartId == pack.Id).Corners;
                var (center, canvasSize, angle) = WorldRenderer.RecoveryFlightFrame(pack.Rotation, corners);
                Vector2 Local(float u, float v) =>
                    center + new Vector2((u - .5f) * canvasSize.X, (v - .5f) * canvasSize.Y).Rotated(angle);
                foreach (float u in new[] { .435f, .50f, .565f })
                    Need(Material(pack, closed, u, .50f), "El anclaje de cuerda quedó fuera de la tapa.");
                int visible = 0;
                for (int row = 19; row <= 36; row++)
                    for (int col = 26; col <= 74; col++)
                    {
                        Vector2 p = Local(col / 100f, row / 100f);
                        int x = (int)p.X, y = (int)p.Y;
                        if (open.GetPixel(x, y) != closed.GetPixel(x, y)) visible++;
                    }
                Need(visible > 12, "No se ven los cordones junto al borde de la tapa.");
            }

            async Task RecordDescent()
            {
                const int frames = 24, framesPerSecond = 12;
                string clip = Path.Combine(folder, "descenso-secuencia");
                Directory.CreateDirectory(clip);
                var sim = Below(earth, 220, Build("montaje"), .5, .12);
                var chute = sim.Vessel.Parts.Single(p => p.Definition.Id == "parachute_2x1");
                Need(sim.Vessel.TryDeployParachutes(sim, out _),
                    "No abre el escenario de la secuencia.");
                double start = sim.Time, altitude = sim.Altitude;
                var timeline = new string[frames + 1];
                timeline[0] = "fotograma;segundos_simulados;altura_sobre_terreno;fase";
                for (int i = 0; i < frames; i++)
                {
                    if (i > 0) sim.AdvancePhysics(1d / framesPerSecond);
                    Need(WorldRenderer.RecoveryCanopyVisible(sim, chute)
                        && ParachuteRules.PhaseOf(sim) == ParachutePhase.Full,
                        "La secuencia dejó el estado de descenso con la lona completa.");
                    Need(Math.Abs(sim.Time - start - i / (double)framesPerSecond) < 1e-5,
                        "La secuencia no mantiene el ritmo de tiempo simulado.");
                    using Image frame = await Take(Path.Combine("descenso-secuencia", i.ToString("D3")));
                    timeline[i + 1] = FormattableString.Invariant(
                        $"{i};{sim.Time - start:F6};{sim.Altitude:F3};completa");
                }
                Need(sim.Altitude < altitude - 5, "La cápsula no perdió altura durante la secuencia.");
                File.WriteAllLines(Path.Combine(clip, "descenso-tiempos.csv"), timeline);
                GD.Print($"SECUENCIADESCENSO OK cuadros={frames} fps={framesPerSecond} avance={sim.Time - start:F6}");
            }

            // Una sola trayectoria nativa: no se reubica la cápsula al cambiar de fase.
            async Task RecordContinuousRecovery()
            {
                double agua = Enumerable.Range(0, 720).Select(i => i * Math.Tau / 720)
                    .First(a => system.IsWaterAt(earth, a));
                Vec2d posicion = Vec2d.FromAngle(agua, system.SurfaceRadiusAt(earth, agua) + 12_000);
                Vec2d descenso = Vec2d.FromAngle(agua, -825);
                var sim = new FlightSimulator(system, Build("montaje"), earth,
                    new OrbitalState(0, posicion, CoRotation.VelocityAt(earth, posicion) + descenso));
                sim.RigidBody.Angle = agua - Math.PI / 2;
                renderer.Sim = sim;
                var chute = sim.Vessel.Parts.Single(p => p.Definition.Id == "parachute_2x1");
                bool abierto = false, caliente = false, parcial = false, completo = false;
                for (int i = 0; i < 10_000 && sim.Mode == FlightMode.Physics; i++)
                {
                    if (!abierto)
                        abierto = sim.Vessel.TryDeployParachutes(sim, out _);
                    if (!caliente && sim.PeakTemperature > 100)
                    {
                        caliente = true;
                        using Image frame = await Capturar("reentrada-continua");
                    }
                    if (abierto && !parcial && ParachuteRules.PhaseOf(sim) == ParachutePhase.Partial)
                    {
                        parcial = true;
                        using Image frame = await Capturar("apertura-continua-parcial");
                    }
                    if (abierto && !completo && ParachuteRules.PhaseOf(sim) == ParachutePhase.Full)
                    {
                        Need(WorldRenderer.RecoveryCanopyVisible(sim, chute), "La lona continua no se dibuja.");
                        completo = true;
                        using Image frame = await Capturar("apertura-continua-completa");
                    }
                    sim.AdvancePhysics(.05);
                }
                Need(caliente && parcial && completo && sim.Mode == FlightMode.Splashed
                    && sim.LastImpactSpeed is > 7.8 and < 8.0,
                    "No se completó el amerizaje de la misma cápsula de prueba.");
                double tiempoContacto = sim.Time;
                using Image contacto = await Capturar("amerizaje-continuo");
                Need(renderer.RecoveryCanopyMarks.Count == 1, "La tela desaparece al tocar el agua.");
                var llegada = renderer.RecoveryCanopyMarks[0];
                sim.AdvancePhysics(.86);
                using Image colapso = await Capturar("amerizaje-lona-caida");
                Need(renderer.RecoveryCanopyMarks.Count == 1
                    && renderer.RecoveryCanopyMarks[0].Skirt.DistanceTo(renderer.RecoveryCanopyMarks[0].Anchor)
                        < llegada.Skirt.DistanceTo(llegada.Anchor) * .85f,
                    "La lona no cae hacia el agua.");
                sim.AdvancePhysics(1.6);
                using Image aguaSinLona = await Capturar("amerizaje-lona-disipada");
                Need(renderer.RecoveryCanopyMarks.Count == 0, "El efecto no se retira al terminar.");
                GD.Print("VELASAMERIZAJE OK contacto=True colapso=True retirada=True");
                GD.Print($"RECUPERACIONCONTINUA OK caliente=True parcial=True completa=True amerizo=True impacto={sim.LastImpactSpeed:F3} tiempo={tiempoContacto:F2}");

                async Task<Image> Capturar(string nombre)
                {
                    renderer.Zoom = (Math.Max(0, sim.Altitude) + 14) / 14 * 1.65;
                    return await Take(nombre);
                }
            }

            bool Material(PartInstance part, Image image, float u, float v)
            {
                var corners = renderer.PartMarks.Single(m => m.PartId == part.Id).Corners;
                var (center, size, angle) = WorldRenderer.RecoveryFlightFrame(part.Rotation, corners);
                var sample = center + new Vector2((u - .5f) * size.X, (v - .5f) * size.Y).Rotated(angle);
                var pixel = image.GetPixel((int)sample.X, (int)sample.Y);
                return pixel.R > .14f && pixel.G > .14f;
            }

            void CheckMount(PartInstance pack, PartInstance cabin, Image image)
            {
                Need(WorldRenderer.RecoveryMountFits(pack, cabin), "No se reconoce la unión real de recuperación.");
                var corners = renderer.PartMarks.Single(m => m.PartId == pack.Id).Corners;
                Vector2 lip = (corners[0] + corners[1]) * .5f;
                Vector2 inboard = corners[0] - corners[3];
                Vector2 across = corners[1] - corners[0];
                // Leer varios píxeles en el centro de la cara común, por
                // debajo del labio y antes de empezar el cuerpo de la cápsula.
                for (int i = -1; i <= 1; i++)
                {
                    var sample = lip + inboard * .052f + across * (.049f * i);
                    var pixel = image.GetPixel((int)sample.X, (int)sample.Y);
                    Need(pixel.R > .28f && pixel.G > .28f && pixel.B > .24f && pixel.R >= pixel.B,
                        "Se ve el fondo entre las dos piezas encajadas.");
                }
            }

            async Task<Image> Take(string name)
            {
                renderer.QueueRedraw();
                await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                Image image = tree.Root.GetTexture().GetImage();
                Need(image.GetSize() == size && image.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok,
                    "No se pudo guardar captura nativa " + name);
                return image;
            }

            static int Different(Image a, Image b)
            {
                byte[] left = a.GetData(), right = b.GetData();
                Need(left.Length == right.Length && a.GetFormat() == b.GetFormat(), "Formato desigual");
                return left.Where((value, i) => value != right[i]).Count();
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
