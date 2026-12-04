using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    private static bool StartMapSunTest()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return false;
        Callable.From(() => RunMapSunTest(tree)).CallDeferred();
        return true;
    }

    private static async void RunMapSunTest(SceneTree tree)
    {
        WorldRenderer? map = null;
        try
        {
            Need(DisplayServer.GetName() != "headless", "Hace falta una ventana real.");
            string folder = OS.GetEnvironment("ORS_CI_MAP_SUN_OUT");
            Need(Path.IsPathFullyQualified(folder), "La carpeta de evidencia no es absoluta.");
            Directory.CreateDirectory(folder);
            var system = DefaultSolarSystem.Create();
            var sun = system.Require("Sun");
            var earth = system.Require("Earth");
            var sim = MakeFlight(sun);
            map = new WorldRenderer { MapMode = true, Zoom = .1, Visible = false, Sim = sim, MapPlanetVolumeEnabled = false };
            tree.Root.AddChild(map);
            await Frames();
            Need(map.MapSunTextureBuilds == 0, "La vista oculta no debe crear recursos.");
            map.Visible = true;
            await Frames();
            Need(map.MapSunTextureBuilds == 0, "El disco lejano no debe crear recursos.");

            foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1920, 1080) })
            {
                string prefix = size.Y == 720 ? "720p-es" : "1080p-en";
                Localization.SetLanguage(size.Y == 720 ? Language.Spanish : Language.English);
                tree.Root.ContentScaleSize = size;
                tree.Root.Size = size;
                sim = MakeFlight(sun);
                map.Sim = sim;
                map.Fleet = new[] { sim };
                map.Zoom = 1;
                map.MapSunEnabled = false;
                var baseline = await Capture(prefix + "-base", size);
                var view = new Vector2(size.X, size.Y);
                var disc = map.MapDiscFor(view);
                var frozen = (sim.CurrentBody, sim.Time, sim.RigidBody.Position, sim.RigidBody.Velocity, sim.Warp.Index);
                var labels = map.MapLabels.ToArray();
                var markers = map.MapMarkers.ToArray();
                Need(markers.Any(marker => marker.Active) && labels.Length > 0, "Faltan marca activa o etiquetas.");
                map.MapSunEnabled = true;
                var phaseA = await Capture(prefix + "-fase-a", size);
                Need(disc.Equals(map.MapDiscFor(view)) && markers.SequenceEqual(map.MapMarkers)
                    && labels.SequenceEqual(map.MapLabels) && frozen.Equals((sim.CurrentBody, sim.Time,
                        sim.RigidBody.Position, sim.RigidBody.Velocity, sim.Warp.Index)),
                    "La capa alteró el radio, las etiquetas, la nave o la simulación.");

                // Adelanta el reloj sin alterar las coordenadas del banco:
                // la comparación busca únicamente animación en el limbo.
                var rb = sim.RigidBody;
                for (int i = 0; i < 12; i++)
                {
                    sim.RestoreState(sim.Time + .5d, rb.Position, rb.Velocity, rb.Angle, sim.Mode, 0);
                    await Frames(2);
                }
                var phaseB = await Capture(prefix + "-fase-b", size);
                double hold = map.MapSunPhase;
                tree.Paused = true;
                sim.RestoreState(sim.Time + 12, rb.Position, rb.Velocity, rb.Angle, sim.Mode, 0);
                var paused = await Capture(null, size);
                Need(phaseB.AsSpan().SequenceEqual(paused) && map.MapSunPhase == hold,
                    "La fase avanzó durante una pausa.");
                tree.Paused = false;
                sim.RestoreState(sim.Time + 100, rb.Position, rb.Velocity, rb.Angle, sim.Mode, sim.Warp.MaxIndex);
                var warped = await Capture(null, size);
                Need(sim.Warp.Speed > 5 && phaseB.AsSpan().SequenceEqual(warped) && map.MapSunPhase == hold,
                    "La fase saltó con la aceleración alta.");
                int inside = 0, rim = 0, outside = 0, animated = 0;
                float cap = disc.Radius + WorldRenderer.MapSunEffectLimit(disc.Radius) + 2f;
                for (int y = 0; y < size.Y; y++)
                for (int x = 0; x < size.X; x++)
                {
                    int i = (y * size.X + x) * 4;
                    float radius = (new Vector2(x + .5f, y + .5f) - disc.Center).Length();
                    if (!baseline.AsSpan(i, 4).SequenceEqual(phaseA.AsSpan(i, 4)))
                    {
                        if (radius < disc.Radius - 1f) inside++;
                        else if (radius <= cap) rim++;
                        else outside++;
                    }
                    if (!phaseA.AsSpan(i, 4).SequenceEqual(phaseB.AsSpan(i, 4)))
                    {
                        Need(radius >= disc.Radius - 4f && radius <= cap, "Animación fuera del limbo.");
                        animated++;
                    }
                }
                Need(inside > 5000 && rim > 150 && outside == 0 && animated > 100 && map.MapSunTextureBuilds == 1,
                    $"A/B insuficiente: disco={inside} limbo={rim} fuera={outside} animados={animated}.");
                map.Sim = MakeFlight(earth);
                map.Fleet = new[] { map.Sim };
                map.MapSunEnabled = false;
                var earthA = await Capture(null, size);
                map.MapSunEnabled = true;
                var earthB = await Capture(null, size);
                Need(earthA.AsSpan().SequenceEqual(earthB)
                    && map.MapSunTextureBuilds == 1, "La capa solar invadió otro cuerpo.");
                GD.Print($"MAPSUN EVIDENCE {prefix} disk={inside} rim={rim} outside={outside} animated={animated} cap={cap - disc.Radius:F1}");
            }
            GD.Print("MAPSUN OK pairs=2 outside=0 pause=True warp=True near=True farIdle=True cache=1 orbit=True");
            tree.Quit(0);

            FlightSimulator MakeFlight(CelestialBody body)
                => new(system, DemoRocket.Build(), body, ConicOrbit.Circular(body.Radius * 1.65, body.Mass, 0, .3).Origin);

            async Task Frames(int count = 5)
            {
                map.QueueRedraw();
                for (int i = 0; i < count; i++) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            async Task<byte[]> Capture(string? file, Vector2I size)
            {
                await Frames();
                using Image image = tree.Root.GetTexture().GetImage();
                Need(image is not null && !image.IsEmpty() && image.GetSize() == size, "Falta framebuffer nativo.");
                image!.Convert(Image.Format.Rgba8);
                if (file is not null)
                    Need(image.SavePng(Path.Combine(folder, file + ".png")) == Error.Ok, "No se guardó PNG.");
                return image.GetData();
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr("MAPSUN FAILED " + ex);
            tree.Quit(1);
        }
        finally
        {
            tree.Paused = false;
            map?.QueueFree();
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
