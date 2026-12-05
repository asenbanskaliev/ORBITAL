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
                renderer.ShowCivilFlightArt = true;
                renderer.ShowRecoveryExterior = false;
                using Image previous = await Take(label + "-aspecto-anterior");
                if (label != "capsula") renderer.ShowCivilFlightArt = false;
                using Image? flat = label == "capsula" ? null : await Take(label + "-bloques");
                var original = renderer.PartMarks.ToDictionary(mark => mark.PartId, mark => mark.Corners.ToArray());
                renderer.ShowCivilFlightArt = true;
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
            GD.Print($"RECUPERACIONARTE OK size={size.X}x{size.Y} escudo=True montaje=True fases={partial}/{full} lunaBloqueada=True unionVisual=True exteriorV2=True");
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

            FlightSimulator Below(CelestialBody body, double height, Vessel vessel)
            {
                // Perfil ficticio: velocidad de descenso respecto al aire del
                // juego y altura sobre el terreno representado por el juego.
                const double angle = .62;
                double soil = system.TerrainHeightAt(body, angle);
                Vec2d pos = Vec2d.FromAngle(angle, body.Radius + soil + height);
                Vec2d falling = Vec2d.FromAngle(angle, -38);
                var sim = new FlightSimulator(system, vessel, body,
                    new OrbitalState(0, pos, CoRotation.VelocityAt(body, pos) + falling));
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
                int min = size.X, max = 0;
                for (int y = size.Y / 10; y < size.Y * .46; y++)
                    for (int x = size.X / 4; x < size.X * 3 / 4; x++)
                        if (open.GetPixel(x, y) != closed.GetPixel(x, y))
                        { min = Math.Min(min, x); max = Math.Max(max, x); }
                Need(max > min, "No hay lona en la franja sobre la cápsula.");
                return max - min;
            }

            bool Material(PartInstance part, Image image, float u, float v)
            {
                var corners = renderer.PartMarks.Single(m => m.PartId == part.Id).Corners;
                var (center, size, angle) = WorldRenderer.CivilFlightFrame(part.Rotation, corners);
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
