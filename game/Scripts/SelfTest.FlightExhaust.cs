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
                using Image off = await Capture(label + "-apagado");
                vessel.SetEngines(true);
                int active = compact ? 3 : 1;
                Need(Count(sim) == active, "No se ven todos los motores encendidos.");
                using Image on = await Capture(label + "-encendido");
                int changed = Difference(off, on);
                Need(changed > 100 && changed < 60000, "El penacho no apareció o cambió demasiados píxeles.");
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
                    using Image coast = await Capture(label + "-etapa-separada");
                    Need(Difference(immediate, coast) > 100 && HasSkyBetweenStages(coast),
                        "La captura no muestra ambos cuerpos separados por un hueco visible.");
                    GD.Print($"EFECTOSVUELO separación distancia={startDistance:F2}->{finalDistance:F2}");
                }
                GD.Print($"EFECTOSVUELO {label} OK motores={active} canales={changed}");
            }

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

            static int Count(FlightSimulator sim) => sim.Vessel.Parts.Count(p =>
                WorldRenderer.VisiblePower(sim, p, sim.Vessel.HasReachableFuel) > 0);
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
