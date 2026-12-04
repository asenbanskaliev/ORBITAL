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
    private static bool StartMapSunPhotosphereTest()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return false;
        Callable.From(() => RunMapSunPhotosphereTest(tree)).CallDeferred();
        return true;
    }

    private static async void RunMapSunPhotosphereTest(SceneTree tree)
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
                Fleet = new[] { sim }, MapSunUseOriginalPhotosphere = true };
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
                    map.MapSunUseOriginalPhotosphere = true;
                    var before = await Capture(prefix + "-" + name + "-a", size);
                    var disc = map.MapDiscFor(new Vector2(size.X, size.Y));
                    var phase = map.MapSunPhase;
                    var labels = map.MapLabels.ToArray();
                    var markers = map.MapMarkers.ToArray();
                    map.MapSunUseOriginalPhotosphere = false;
                    var after = await Capture(prefix + "-" + name + "-b", size);
                    Need(map.MapSunHasPhotosphereAtlas && map.MapSunPhase == phase
                        && disc.Equals(map.MapDiscFor(new Vector2(size.X, size.Y))) 
                        && labels.SequenceEqual(map.MapLabels) && markers.SequenceEqual(map.MapMarkers)
                        && markers.Any(marker => marker.Active) && labels.Length > 0,
                        "Cambió la fase, la escala, las etiquetas o la nave.");
                    int outside = 0, fringe = 0, oldDetail = 0, granules = 0, changed = 0;
                    // Margen máximo del filtrado en la textura anterior de 160 px.
                    // A 720p medimos 2,70 px, no un cambio de radio o corona.
                    const float oldRasterSupport = 3f / 160f;
                    long center = 0, limb = 0;
                    int nCenter = 0, nLimb = 0;
                    for (int y = 0; y < size.Y; y++)
                    for (int x = 0; x < size.X; x++)
                    {
                        int i = (y * size.X + x) * 4;
                        float r = (new Vector2(x + .5f, y + .5f) - disc.Center).Length() / disc.Radius;
                        bool differs = !before.AsSpan(i, 4).SequenceEqual(after.AsSpan(i, 4));
                        if (r > 1 + oldRasterSupport && differs) outside++;
                        else if (r > 1 && differs) fringe++;
                        if (r < .88f && differs) changed++;
                        if (r < .24f)
                        {
                            center += after[i + 1]; nCenter++;
                            if (Math.Abs(after[i + 1] - after[i + 9]) >= 7) granules++;
                            if (Math.Abs(before[i + 1] - before[i + 9]) >= 7) oldDetail++;
                        }
                        if (r > .88f && r < .95f) { limb += after[i + 1]; nLimb++; }
                    }
                    double limbDrop = center / (double)nCenter - limb / (double)nLimb;
                    Need(outside == 0 && changed > 8000 && granules > 120 && granules > 2 * oldDetail && limbDrop > 18,
                        $"Fotosfera insuficiente fuera={outside}, detalle anterior={oldDetail}, gránulos={granules}, limbo={limbDrop:F2}.");
                    GD.Print(FormattableString.Invariant($"MAPSUNPHOTO EVIDENCE {prefix} {name} changed={changed} outside={outside} fringe={fringe} detailsOld={oldDetail} granules={granules} limbDrop={limbDrop:F2} phase=True orbit=True"));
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
                map.MapSunUseOriginalPhotosphere = legacy;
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
                GD.Print(FormattableString.Invariant($"MAPSUNPHOTO FRAME slot={++order} legacy={legacy} p99={P99(series):F2} samples={count}"));
            }
            double a = P99(stock), b = P99(atlas);
            int slowA = stock.Count(x => x > 33.3), slowB = atlas.Count(x => x > 33.3);
            GD.Print(FormattableString.Invariant($"MAPSUNPHOTO PERF a99={a:F2} b99={b:F2} slowA={slowA} slowB={slowB} withinBudget={b <= 33.3 && b <= a + 4.0 && slowB <= slowA + 10}"));
            Need(map.MapSunTextureBuilds == 2, "Las variantes no reutilizaron una textura cada una.");
            GD.Print("MAPSUNPHOTO OK pairs=4 outside=0 stageSame=True mapSame=True cached=2 abba=True");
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
            GD.PrintErr("MAPSUNPHOTO FAILED " + ex);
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
