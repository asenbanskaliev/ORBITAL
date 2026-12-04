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
    private static bool StartSaturnIceMaps()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return false;
        Callable.From(() => RunSaturnIceMaps(tree)).CallDeferred();
        return true;
    }

    private static async void RunSaturnIceMaps(SceneTree tree)
    {
        WorldRenderer? map = null;
        try
        {
            Need(DisplayServer.GetName() != "headless", "Hace falta una ventana real.");
            string? output = System.Environment.GetEnvironmentVariable("ORS_SATURN_ICE_EVIDENCE");
            Need(Path.IsPathFullyQualified(output ?? ""), "Falta la carpeta absoluta de pruebas.");
            Directory.CreateDirectory(output!);
            var bodies = DefaultSolarSystem.Create();
            FlightSimulator Flight(CelestialBody body)
                => new(bodies, DemoRocket.Build(), body, ConicOrbit.Circular(body.Radius * 1.47, body.Mass, 0, .3).Origin);

            map = new() { MapMode = true, Zoom = .065, Visible = false, Sim = Flight(bodies.Require("Enceladus")) };
            tree.Root.AddChild(map);
            await Frames(5);
            Need(map.MapPlanetVolumeRequested == 0 && map.MapMarsMoonPortraitLoads == 0, "Cargó recursos en un mapa oculto.");
            map.Visible = true;
            await Frames(5);
            Need(map.MapPlanetVolumeRequested == 0 && map.MapMarsMoonPortraitLoads == 0, "Cargó recursos con el mapa lejos.");

            int count = 0;
            foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1920, 1080) })
            {
                bool es = size.Y == 720;
                Localization.SetLanguage(es ? Language.Spanish : Language.English);
                tree.Root.ContentScaleSize = size;
                tree.Root.Size = size;
                await Frames(7);
                foreach (string code in new[] { "Enceladus", "Dione" })
                {
                    var body = bodies.Require(code);
                    var sim = Flight(body);
                    map.Sim = sim;
                    map.Fleet = new[] { sim };
                    map.Target = body.Parent;
                    map.Zoom = .065;
                    var zoomViewport = new Vector2(size.X, size.Y);
                    Need(map.MapDiscFor(zoomViewport).Radius < WorldRenderer.MapPlanetVolumeMinRadius,
                        "La muestra lejana quedó demasiado cerca.");
                    int requestsAtDistance = map.MapPlanetVolumeRequested;
                    map.MapPlanetVolumeEnabled = false;
                    byte[] farFlat = await Capture(null, size);
                    map.MapPlanetVolumeEnabled = true;
                    byte[] farEnabled = await Capture(null, size);
                    Need(farFlat.AsSpan().SequenceEqual(farEnabled) && requestsAtDistance == map.MapPlanetVolumeRequested,
                        "Cambió el mapa lejano.");
                    map.Zoom = 1;

                    var viewport = new Vector2(size.X, size.Y);
                    string prefix = $"{(es ? "720p-es" : "1080p-en")}-{code.ToLowerInvariant()}";
                    map.MapPlanetVolumeEnabled = false;
                    byte[] flat = await Capture(prefix + "-plano", size);
                    var disc = map.MapDiscFor(viewport);
                    Need(disc.Radius > WorldRenderer.MapPlanetVolumeMinRadius, "Vista sin disco cercano: " + prefix);
                    var state = Snapshot();
                    var labels = map.MapLabels.ToArray();
                    var markers = map.MapMarkers.ToArray();
                    Need(labels.Length > 0 && markers.Any(marker => marker.Active) && sim.CurrentOrbit is { IsClosed: true },
                        "Sin rótulo, nave u órbita visible: " + prefix);
                    map.MapPlanetVolumeEnabled = true;
                    await Frames(45);
                    byte[] paint = await Capture(prefix + "-acabado", size);
                    Need(disc.Equals(map.MapDiscFor(viewport)) && state.Equals(Snapshot())
                        && labels.SequenceEqual(map.MapLabels) && markers.SequenceEqual(map.MapMarkers),
                        "Cambió la geometría, los rótulos o el estado: " + prefix);
                    int inside = 0, outside = 0, orbit = 0;
                    float r2 = (disc.Radius + .71f) * (disc.Radius + .71f);
                    for (int y = 0; y < size.Y; y++)
                    for (int x = 0; x < size.X; x++)
                    {
                        int i = (y * size.X + x) * 4;
                        bool differs = !flat.AsSpan(i, 4).SequenceEqual(paint.AsSpan(i, 4));
                        if ((new Vector2(x + .5f, y + .5f) - disc.Center).LengthSquared() <= r2)
                        {
                            if (differs) inside++;
                        }
                        else
                        {
                            if (differs) outside++;
                            if (flat[i] > 45 && flat[i] < 155 && flat[i + 1] > 155 && flat[i + 2] > 211)
                                orbit++;
                        }
                    }
                    Need(outside == 0 && inside > 3500 && orbit > 80,
                        $"No se respetó el disco de {prefix}: dentro={inside} fuera={outside} órbita={orbit}.");
                    var cache = (map.MapPlanetVolumeRequested, map.MapMarsMoonPortraitLoads);
                    map.MapPlanetVolumeForceUnavailableForTest = true;
                    byte[] fallback = await Capture(null, size);
                    map.MapPlanetVolumeForceUnavailableForTest = false;
                    Need(flat.AsSpan().SequenceEqual(fallback)
                        && cache.Equals((map.MapPlanetVolumeRequested, map.MapMarsMoonPortraitLoads)),
                        "No se conservó el mismo respaldo plano: " + prefix);
                    count++;
                    GD.Print($"LUNASHIELO A/B {prefix} dentro={inside} fuera={outside} orbita={orbit} mismaGeometria=True");
                    object Snapshot() => (map.Sim, sim.Time, sim.RigidBody.Position, sim.RigidBody.Velocity,
                        sim.CurrentBody, map.Target, map.Zoom, map.Prediction);
                }
            }

            Need(map.MapPlanetVolumeRequested == 2 && map.MapPlanetVolumeCompleted == 2
                && map.MapMarsMoonPortraitLoads == 0 && !map.MapPlanetVolumePending,
                "No se reutilizó el catálogo estático.");
            GD.Print($"LUNASHIELO OK pares={count} fuera=0 cache=2 retratos=0 respaldo=True geometria=True lejos=True oculto=True");
            tree.Quit(0);

            async Task Frames(int n)
            {
                map.QueueRedraw();
                for (int i = 0; i < n; i++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            async Task<byte[]> Capture(string? file, Vector2I size)
            {
                await Frames(5);
                using Image image = tree.Root.GetTexture().GetImage();
                Need(image is not null && !image.IsEmpty() && image.GetSize() == size, "Resolución nativa incorrecta.");
                image!.Convert(Image.Format.Rgba8);
                if (file is not null)
                    Need(image.SavePng(Path.Combine(output!, file + ".png")) == Error.Ok, "No se guardó " + file);
                return image.GetData();
            }
        }
        catch (Exception e)
        {
            GD.PrintErr("LUNASHIELO FALLO " + e);
            tree.Quit(1);
        }
        finally { map?.QueueFree(); }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
