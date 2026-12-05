using System;
using System.Diagnostics;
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
    private static async void StartLaunchSiteArtworkAudit()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        try
        {
            Need(DisplayServer.GetName() != "headless", "Hace falta una ventana real.");
            string mode = System.Environment.GetEnvironmentVariable("ORS_PAD_VIEW") ?? "720es";
            string folder = System.Environment.GetEnvironmentVariable("ORS_PAD_OUT")
                ?? throw new InvalidOperationException("Falta carpeta de capturas.");
            var size = mode switch { "1080en" => new Vector2I(1920,1080), "960es" => new Vector2I(960,540), _ => new Vector2I(1280,720) };
            tree.Root.ContentScaleSize = tree.Root.Size = size;
            await Frames(8);
            var system = DefaultSolarSystem.Create();
            var earth = system.Require("Earth");
            var moon = system.Require("Moon");
            var renderer = new WorldRenderer { Zoom = .65 };
            tree.Root.AddChild(renderer);

            foreach (var (name, columns, width) in new (string, int[], double)[]
            {
                ("normal", new[] {-2,1}, 4), ("estrecho", Array.Empty<int>(), 2),
                ("ancho", new[] {-5,-4,-3,-2,1,2,3,4}, 10), ("asimetrico", new[] {-4,-3,-2,1}, 6),
            })
            {
                var sim = Fixture(earth, columns);
                renderer.Sim = sim;
                var state = Snapshot(sim);
                renderer.UseLaunchSiteArtwork = false;
                using Image before = await Capture(name == "normal" ? "antes" : null);
                renderer.UseLaunchSiteArtwork = true;
                using Image after = await Capture(name == "normal" || mode == "720es" ? name : null);
                var footprint = renderer.LaunchDeckFootprint;
                Need(renderer.LaunchSiteVisible && Math.Abs(footprint.BaseWidth - width) < .035
                    && footprint.DeckWidth >= width + 8
                    && (name != "asimetrico" || Math.Abs(footprint.Center) > .06),
                    $"No se respetó la huella visible: {name}, {footprint}.");
                Need(renderer.TryToWorld(new Vector2(size.X * .5f - 50, size.Y * .5f), out Vec2d a)
                    && renderer.TryToWorld(new Vector2(size.X * .5f + 50, size.Y * .5f), out Vec2d b)
                    && Math.Abs(renderer.LaunchDeckWidthPixels - 100 / (b - a).Magnitude * footprint.DeckWidth) < .1,
                    "No coincide tamaño en píxeles con la escala real del mapa de vuelo.");
                Need(Snapshot(sim) == state && Difference(before.GetData(), after.GetData()) > 5000,
                    "El decorado no cambia visualmente o cambió el estado físico.");
                // El decorado nunca debe cambiar cielo alto, nada del marco ni motor.
                int skyline = size.X * 4 * (size.Y / 5);
                Need(before.GetData().AsSpan(0, skyline).SequenceEqual(after.GetData().AsSpan(0, skyline)),
                    "Cambió la capa de cielo alta.");
                GD.Print($"PLATAFORMAVISUAL OK {mode} caso={name} base={width:F0} sueloFisicoIgual=True cieloAltoIgual=True");
            }

            var timed = Fixture(earth, new[] {-2,1});
            renderer.Sim = timed;
            double a1 = await Measure(false), b1 = await Measure(true), b2 = await Measure(true), a2 = await Measure(false);
            double beforeP95 = Math.Max(a1,a2), afterP95 = Math.Max(b1,b2);
            Need(afterP95 <= Math.Max(33.34, beforeP95 + 4), $"Coste p95 no aceptable: {afterP95:F2} ms frente a {beforeP95:F2}.");
            GD.Print($"PLATAFORMAPERF OK {mode} p95={afterP95:F2} anterior={beforeP95:F2}");

            renderer.Sim = Fixture(moon, Array.Empty<int>());
            renderer.UseLaunchSiteArtwork = false;
            using Image moonBefore = await Capture(null);
            renderer.UseLaunchSiteArtwork = true;
            using Image moonAfter = await Capture(null);
            Need(!renderer.LaunchSiteVisible && moonBefore.GetData().SequenceEqual(moonAfter.GetData()), "La rampa se dibujó en Luna.");
            GD.Print($"PLATAFORMAAISLAMIENTO OK {mode} lunaIgual=True");
            tree.Quit();
            FlightSimulator Fixture(CelestialBody body, int[] columns)
            {
                var vessel = new Vessel("Banco civil");
                vessel.AddPart(PartCatalog.Require("engine_hawk"), -1, 0);
                vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 2);
                vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 6);
                foreach (int x in columns) vessel.AddPart(PartCatalog.Require("engine_kolibri"), x, 0);
                vessel.RecalculateMassProperties();
                double angle = Enumerable.Range(0, 360).Select(i => i * Math.Tau / 360)
                    .First(t => !system.IsWaterAt(body, t) && !system.IsWaterAt(body, t - .001)
                        && !system.IsWaterAt(body, t + .001));
                Vec2d pos = Vec2d.FromAngle(angle, system.SurfaceRadiusAt(body, MathUtil.PositiveAngle(angle)) + 4);
                var sim = new FlightSimulator(system, vessel, body, new OrbitalState(0, pos, Vec2d.Zero));
                sim.RestoreState(0, pos, Vec2d.Zero, angle - Math.PI / 2, FlightMode.Landed, 0);
                return sim;
            }
            async Task Frames(int n)
            {
                for (int i = 0; i < n; i++)
                {
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }
            }
            async Task<Image> Capture(string? file)
            {
                renderer.QueueRedraw();
                await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                var image = tree.Root.GetTexture().GetImage();
                if (file is not null) Need(image.SavePng(Path.Combine(folder, file + ".png")) == Error.Ok, "No se guardó PNG nativo.");
                return image;
            }
            async Task<double> Measure(bool art)
            {
                renderer.UseLaunchSiteArtwork = art;
                for (int i=0;i<16;i++) {renderer.QueueRedraw(); await Frames(1);}
                var samples = new double[90];
                for(int i=0;i<90;i++)
                {
                    long start = Stopwatch.GetTimestamp();
                    renderer.QueueRedraw();
                    await Frames(1);
                    samples[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                }
                Array.Sort(samples);
                return samples[85];
            }
        }
        catch (Exception error)
        {
            GD.PushError($"PLATAFORMAVISUAL FALLO {error}");
            tree.Quit(1);
        }

        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        static (Vec2d Position, Vec2d Velocity, double Time, double Fuel) Snapshot(FlightSimulator sim)
            => (sim.RigidBody.Position, sim.RigidBody.Velocity, sim.Time, sim.Vessel.FuelMass);
        static int Difference(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return 0;
            int n=0;
            for (int i=0;i<a.Length;i++) if (Math.Abs(a[i]-b[i])>4) n++;
            return n;
        }
    }
}
