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
    private static bool StartMapSunCoronaTest()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return false;
        Callable.From(() => RunMapSunCoronaTest(tree)).CallDeferred();
        return true;
    }

    private static async void RunMapSunCoronaTest(SceneTree tree)
    {
        WorldRenderer? map = null;
        var priorVsync = DisplayServer.WindowGetVsyncMode();
        int oldLimit = Engine.MaxFps;
        try
        {
            Need(DisplayServer.GetName() != "headless", "Hace falta una ventana real.");
            string folder = OS.GetEnvironment("ORS_CI_MAP_SUN_OUT");
            Need(Path.IsPathFullyQualified(folder), "La carpeta de evidencia no es absoluta.");
            Directory.CreateDirectory(folder);
            var system = DefaultSolarSystem.Create();
            var sun = system.Require("Sun");
            var sim = new FlightSimulator(system, DemoRocket.Build(), sun,
                ConicOrbit.Circular(sun.Radius * 1.65, sun.Mass, 0, .3).Origin);
            map = new WorldRenderer { MapMode = true, Zoom = 1, MapSunEnabled = true, Sim = sim,
                Fleet = new[] { sim }, MapSunUseOriginalCorona = true };
            tree.Root.AddChild(map);

            foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1920, 1080) })
            {
                string prefix = size.Y == 720 ? "720p-es" : "1080p-en";
                Localization.SetLanguage(size.Y == 720 ? Language.Spanish : Language.English);
                tree.Root.ContentScaleSize = size;
                tree.Root.Size = size;
                await Frames(5);
                foreach ((double zoom, string name) in new[] { (1.0, "normal"), (1.35, "zoom") })
                {
                    map.Zoom = zoom;
                    map.MapSunUseOriginalCorona = true;
                    var before = await Capture(prefix + "-" + name + "-a", size);
                    var disc = map.MapDiscFor(new Vector2(size.X, size.Y));
                    var phase = map.MapSunPhase;
                    var labels = map.MapLabels.ToArray();
                    var markers = map.MapMarkers.ToArray();
                    map.MapSunUseOriginalCorona = false;
                    var after = await Capture(prefix + "-" + name + "-b", size);
                    Need(map.MapSunPhase == phase
                        && disc.Equals(map.MapDiscFor(new Vector2(size.X, size.Y))) 
                        && labels.SequenceEqual(map.MapLabels) && markers.SequenceEqual(map.MapMarkers)
                        && markers.Any(marker => marker.Active) && labels.Length > 0,
                        "Cambió la fase, la escala, las etiquetas o la nave.");
                    int outside = 0, inside = 0, corona = 0;
                    float limit = WorldRenderer.MapSunEffectLimit(disc.Radius);
                    var sectorLight = new long[16];
                    var sectorCount = new int[16];
                    for (int y = 0; y < size.Y; y++)
                    for (int x = 0; x < size.X; x++)
                    {
                        int i = (y * size.X + x) * 4;
                        var direction = new Vector2(x + .5f, y + .5f) - disc.Center;
                        float delta = direction.Length() - disc.Radius;
                        bool differs = !before.AsSpan(i, 4).SequenceEqual(after.AsSpan(i, 4));
                        if (delta > limit + 2f && differs) outside++;
                        else if (delta < -2f && differs) inside++;
                        else if (delta > 2f && differs) corona++;
                        if (delta >= limit * .41f && delta <= limit * .63f)
                        {
                            float angle = direction.Angle();
                            int sector = Math.Clamp((int)((angle + Mathf.Pi) * 16f / Mathf.Tau), 0, 15);
                            sectorLight[sector] += after[i];
                            sectorCount[sector]++;
                        }
                    }
                    var mean = sectorLight.Select((light, sector) => light / (double)sectorCount[sector]).ToArray();
                    double spread = mean.Max() - mean.Min();
                    Need(outside == 0 && inside == 0 && corona > 1000 && spread > 7,
                        $"Corona insuficiente fuera={outside}, disco={inside}, detalle={corona}, variación angular={spread:F2}.");
                    GD.Print(FormattableString.Invariant($"MAPSUNCORONA EVIDENCE {prefix} {name} corona={corona} outside={outside} inside={inside} spread={spread:F2} phase=True orbit=True"));
                }
            }

            map.Zoom = 1;
            Engine.MaxFps = 0;
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Need(DisplayServer.WindowGetVsyncMode() == DisplayServer.VSyncMode.Disabled, "No se pudo desactivar sincronización vertical.");
            const int count = 240;
            double[] stock = new double[2 * count], atlas = new double[2 * count];
            int stockCount = 0, atlasCount = 0, order = 0;
            foreach (bool legacy in new[] { true, false, false, true })
            {
                map.MapSunUseOriginalCorona = legacy;
                await Frames(36);
                ulong before = Godot.Time.GetTicksUsec();
                double[] series = new double[count];
                for (int i = 0; i < count; i++)
                {
                    await Frames(1);
                    ulong now = Godot.Time.GetTicksUsec();
                    series[i] = (now - before) / 1000d;
                    before = now;
                }
                foreach (double ms in series)
                    if (legacy) stock[stockCount++] = ms;
                    else atlas[atlasCount++] = ms;
                GD.Print(FormattableString.Invariant($"MAPSUNCORONA FRAME slot={++order} legacy={legacy} p99={P99(series):F2} samples={count}"));
            }
            double a = P99(stock), b = P99(atlas);
            int slowA = stock.Count(x => x > 33.3), slowB = atlas.Count(x => x > 33.3);
            GD.Print(FormattableString.Invariant($"MAPSUNCORONA PERF a99={a:F2} b99={b:F2} slowA={slowA} slowB={slowB} withinBudget={b <= 33.3 && b <= a + 4.0 && slowB <= slowA + 10}"));
            Need(map.MapSunTextureBuilds == 1 && map.MapSunCoronaMeshBuilds >= 2 && map.MapSunCoronaMeshBuilds <= 5, "No se reutilizó el disco o la malla.");
            GD.Print("MAPSUNCORONA OK pairs=4 outside=0 stageSame=True mapSame=True cache=True abba=True");
            tree.Quit(0);

            static double P99(double[] v)
            {
                Array.Sort(v);
                return v[(int)Math.Ceiling(v.Length * .99) - 1];
            }

            async Task Frames(int n)
            {
                for (int i = 0; i < n; i++)
                {
                    map.QueueRedraw();
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }
            }

            async Task<byte[]> Capture(string name, Vector2I size)
            {
                await Frames(5);
                using Image frame = tree.Root.GetTexture().GetImage();
                Need(frame is not null && !frame.IsEmpty() && frame.GetSize() == size, "Falta framebuffer nativo.");
                frame!.Convert(Image.Format.Rgba8);
                Need(frame.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok, "PNG no guardado.");
                return frame.GetData();
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr("MAPSUNCORONA FAILED " + ex);
            tree.Quit(1);
        }
        finally
        {
            DisplayServer.WindowSetVsyncMode(priorVsync);
            Engine.MaxFps = oldLimit;
            map?.QueueFree();
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
