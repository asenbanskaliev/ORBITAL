using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Text;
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
            bool showHud = System.Environment.GetEnvironmentVariable("ORS_FX_RECOVERY_HUD") == "1";
            bool large = System.Environment.GetEnvironmentVariable("ORS_FX_LARGE") == "1";
            if (showHud) Localization.SetLanguage(large ? Language.English : Language.Spanish);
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
            }
            if (!large || showHud)
                await RecordContinuousRecovery(powered: false);
            if (showHud)
                await RecordContinuousRecovery(powered: true);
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
                GD.Print($"LONARECUPERACION OK size={size.X}x{size.Y} lonaNueva=True pausa=True angulos=2 unidades=2");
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
            async Task RecordContinuousRecovery(bool powered)
            {
                double agua = Enumerable.Range(0, 720).Select(i => i * Math.Tau / 720)
                    .First(a => system.IsWaterAt(earth, a));
                Vec2d posicion = Vec2d.FromAngle(agua, system.SurfaceRadiusAt(earth, agua) + 12_000);
                // Son dos entradas atmosféricas preparadas, no salidas desde órbita.
                // La versión motorizada monta tres unidades de catálogo estándar; no es el
                // módulo experimental central. No se reposiciona ni recompone ninguna nave.
                Vec2d descenso = Vec2d.FromAngle(agua, powered ? -400 : -825);
                Vessel vessel = Build("montaje");
                if (powered)
                {
                    vessel.AddPart(PartCatalog.Require("tank_1x2"), -2, 0).Fuel = .25;
                    vessel.AddPart(PartCatalog.Require("tank_1x2"), 1, 0).Fuel = .25;
                    vessel.AddPart(PartCatalog.Require("engine_kolibri"), -2, -1);
                    vessel.AddPart(PartCatalog.Require("engine_kolibri"), 1, -1);
                    vessel.AddPart(PartCatalog.Require("parachute_2x1"), -3, 2);
                    vessel.AddPart(PartCatalog.Require("parachute_2x1"), 1, 2);
                    Need(vessel.Validate().IsValid, "El montaje motorizado no es válido.");
                }

                var sim = new FlightSimulator(system, vessel, earth,
                    new OrbitalState(0, posicion, CoRotation.VelocityAt(earth, posicion) + descenso));
                sim.RigidBody.Angle = agua - Math.PI / 2;
                renderer.Sim = sim;
                var chutes = vessel.Parts.Where(p => p.Definition.Id == "parachute_2x1").ToArray();
                var instances = vessel.Parts.ToArray();
                string variant = powered ? "motorizada" : "base";
                Hud? hud = showHud ? new Hud { Sim = sim, Vessel = vessel } : null;
                if (hud is not null) tree.Root.AddChild(hud);
                var timeline = new System.Collections.Generic.List<string>
                {
                    "captura;tiempo_s;altura_m;vertical_ms;reserva_t;consumo_kg_s;indice_termico;masa_t;fase;modo"
                };
                double lastCapture = -1;
                double stockBeforeBurn = vessel.FuelMass;

                try
                {
                    if (powered)
                    {
                        vessel.SetEngines(true);
                        sim.Throttle = .35;
                        for (int step = 0; step < 6; step++) sim.AdvancePhysics(.05);
                        double fuelWhileFiring = vessel.FuelMass;
                        Need(sim.MotorFuelRate > 0 && fuelWhileFiring < stockBeforeBurn && sim.PeakTemperature > 1,
                            "El pulso no tuvo consumo efectivo y calentamiento reales.");
                        using Image fired = await Capturar("motor-activo");
                        sim.Throttle = 0;
                        vessel.SetEngines(false);
                        sim.AdvancePhysics(.05);
                        Need(sim.MotorFuelRate == 0 && vessel.FuelMass == fuelWhileFiring,
                            "El corte no detuvo el consumo, o cambió la reserva.");
                        using Image cut = await Capturar("motor-cortado");
                    }

                    bool abierto = false, caliente = false, parcial = false, completo = false;
                    for (int i = 0; i < 10_000 && sim.Mode == FlightMode.Physics; i++)
                    {
                        Need(ReferenceEquals(sim.Vessel, vessel) && instances.All(p => p.Attached),
                            "La trayectoria cambió de nave o perdió piezas del montaje.");
                        if (!abierto)
                            abierto = vessel.TryDeployParachutes(sim, out _);
                        if (!caliente && sim.PeakTemperature > 100)
                        {
                            Need(!abierto, "La prueba llegó al calor después de desplegar.");
                            caliente = true;
                            using Image frame = await Capturar("reentrada-continua");
                        }
                        if (abierto && !parcial && ParachuteRules.PhaseOf(sim) == ParachutePhase.Partial)
                        {
                            Need(caliente && chutes.All(p => p.ParachuteDeployed), "Falta la fase anterior o una vela parcial.");
                            parcial = true;
                            using Image frame = await Capturar("apertura-continua-parcial");
                        }
                        if (abierto && !completo && ParachuteRules.PhaseOf(sim) == ParachutePhase.Full)
                        {
                            Need(parcial && chutes.All(p => WorldRenderer.RecoveryCanopyVisible(sim, p)),
                                "Falta una vela de catálogo durante la apertura completa.");
                            completo = true;
                            using Image frame = await Capturar("apertura-continua-completa");
                        }
                        sim.AdvancePhysics(.05);
                    }
                    Need(caliente && parcial && completo && sim.Mode == FlightMode.Splashed
                        && instances.All(p => p.Attached)
                        && sim.LastImpactSpeed > (powered ? 5.8 : 7.8)
                        && sim.LastImpactSpeed < (powered ? 6.0 : 8.0),
                        "No se completó el amerizaje de la misma cápsula de prueba sin perder piezas.");
                    using Image contacto = await Capturar("amerizaje-continuo");
                    if (!powered)
                        GD.Print($"RECUPERACIONCONTINUA OK caliente=True parcial=True completa=True amerizo=True impacto={sim.LastImpactSpeed:F3} tiempo={sim.Time:F2}");
                    if (hud is not null)
                    {
                        File.WriteAllLines(Path.Combine(folder, $"telemetria-{variant}.csv"), timeline);
                        GD.Print($"RECUPERACIONHUD OK variante={variant} velas={chutes.Length} piezas={instances.Length} hitos={timeline.Count - 1} impacto={sim.LastImpactSpeed:F3} tiempo={sim.Time:F2} sinReposicionar=True");
                    }
                }
                finally
                {
                    if (hud is not null)
                    {
                        tree.Root.RemoveChild(hud);
                        hud.QueueFree();
                    }
                }

                async Task<Image> Capturar(string nombre)
                {
                    renderer.Zoom = (Math.Max(0, sim.Altitude) + 14) / 14 * 1.65;
                    if (hud is null)
                        return await Take(nombre);

                    Need(hud.Visible && ReferenceEquals(hud.Sim, sim) && ReferenceEquals(hud.Vessel, vessel),
                        "El HUD no muestra la nave de esta trayectoria.");
                    Need(sim.Time > lastCapture, "Dos capturas comparten tiempo o se ha recargado la trayectoria.");
                    lastCapture = sim.Time;
                    for (int frame = 0; frame < 3; frame++)
                    {
                        renderer.QueueRedraw();
                        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                    }
                    var (text, bounds) = hud.MeasureTelemetry();
                    var view = new Vector2(size.X, size.Y);
                    string stock = string.Format(Localization.Get("hud.telemetry.fuel"), vessel.FuelMass, vessel.TotalMass, vessel.DeltaV);
                    string motor = string.Format(Localization.Get("hud.telemetry.motorFuelRate"), sim.MotorFuelRate * 1000);
                    string heat = string.Format(Localization.Get("hud.telemetry.thermal"), sim.PeakTemperature);
                    Need(text.Contains(stock, StringComparison.Ordinal) &&
                        text.Contains(motor, StringComparison.Ordinal) == powered &&
                        text.Contains(heat, StringComparison.Ordinal) == (powered || sim.PeakTemperature > 1) &&
                        InsideScreen(bounds, view),
                        $"Lectura ausente o recortada para {variant}/{nombre}: {Flatten(text)}");
                    (Rect2 strip, _) = hud.MeasureTelemetryStrip();
                    Need(InsideScreen(strip, view) && !strip.HasPoint(view * .5f),
                        "La telemetría invade el centro de la nave.");
                    if (nombre == "amerizaje-continuo")
                        Need(text.Contains(Localization.Get("hud.telemetry.mode.splashed"), StringComparison.Ordinal),
                            "El HUD no confirma amerizaje.");
                    string stamp = variant + "-" + nombre;
                    timeline.Add(FormattableString.Invariant(
                        $"{stamp};{sim.Time:F6};{sim.Altitude:F3};{sim.VerticalSpeed:F3};{vessel.FuelMass:F6};{sim.MotorFuelRate * 1000:F6};{sim.PeakTemperature:F6};{vessel.TotalMass:F6};{ParachuteRules.PhaseOf(sim)};{sim.Mode}"));
                    File.WriteAllText(Path.Combine(folder, stamp + ".txt"), text);
                    return await Take(stamp);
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
