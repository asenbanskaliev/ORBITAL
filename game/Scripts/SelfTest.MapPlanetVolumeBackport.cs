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
    // Banco del renderer real, sin menú, HUD ni simulación en avance.
    // Se despacha por el autotest normal para usar el mismo EXE de distribución.
    private static bool StartMapPlanetVolumeBackport()
    {
        if (Engine.GetMainLoop() is not SceneTree tree)
            return false;
        Callable.From(() => RunMapPlanetVolumeBackport(tree)).CallDeferred();
        return true;
    }

    private static async void RunMapPlanetVolumeBackport(SceneTree tree)
    {
        WorldRenderer? renderer = null;
        try
        {
            Validate(DisplayServer.GetName() != "headless", "Hace falta una ventana real para la comparación.");
            var folder = System.Environment.GetEnvironmentVariable("ORS_CI_MAP_PLANET_VOLUME_OUT");
            Validate(Path.IsPathFullyQualified(folder ?? ""), "Falta la carpeta absoluta de evidencia.");
            Directory.CreateDirectory(folder!);
            var system = DefaultSolarSystem.Create();
            var earth = system.Require("Earth");
            var moon = system.Require("Moon");
            bool inner = System.Environment.GetEnvironmentVariable("ORS_CI_MAP_PLANET_INNER") == "1";
            var bodies = inner ? new[] { system.Require("Mercury"), system.Require("Venus") } : new[] { earth, moon };
            renderer = new WorldRenderer { MapMode = true, Zoom = .1, Visible = false, Sim = MakeFlight(earth) };
            tree.Root.AddChild(renderer);
            var root = tree.Root;

            Validate(renderer.MapPlanetVolumeEnabled, "El volumen debe venir activado por omisión.");
            await DrawFrames(3);
            Validate(renderer.MapPlanetVolumeRequested == 0, "El renderer oculto solicitó una textura.");
            renderer.Visible = true;
            await DrawFrames(5);
            Validate(renderer.MapPlanetVolumeRequested == 0, "El mapa lejano solicitó una textura.");

            foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1920, 1080) })
            {
                bool spanish = size.Y == 720;
                Localization.SetLanguage(spanish ? Language.Spanish : Language.English);
                root.ContentScaleSize = size;
                root.Size = size;
                await DrawFrames(5);
                foreach (var body in bodies)
                {
                    bool lunar = ReferenceEquals(body, moon);
                    bool venus = body.CodeName == "Venus";
                    string prefix = (spanish ? "720p-es" : "1080p-en") + "-" + body.CodeName.ToLowerInvariant();
                    var sim = MakeFlight(body);
                    renderer.Sim = sim;
                    renderer.Fleet = new[] { sim };
                    renderer.Target = inner ? null : lunar ? earth : moon;
                    renderer.Zoom = 1;
                    renderer.MapPlanetVolumeEnabled = false;
                    byte[] baseline = await Capture(prefix + "-flat", size);

                    var viewport = new Vector2(size.X, size.Y);
                    var disc = renderer.MapDiscFor(viewport);
                    Validate(disc.Radius > WorldRenderer.MapPlanetVolumeMinRadius, "Disco demasiado pequeño.");
                    var state = (sim.CurrentBody, sim.Time, sim.RigidBody.Position, sim.RigidBody.Velocity,
                        renderer.Target, renderer.Zoom, renderer.Prediction);
                    var labels = renderer.MapLabels.ToArray();
                    var markers = renderer.MapMarkers.ToArray();
                    Validate(labels.Length > 0 && markers.Any(marker => marker.Active),
                        "Faltan etiquetas o marca activa de control.");

                    renderer.MapPlanetVolumeEnabled = true;
                    await DrawFrames(45);
                    byte[] volume = await Capture(prefix + "-volume", size);
                    Validate(disc.Equals(renderer.MapDiscFor(viewport)) && labels.SequenceEqual(renderer.MapLabels)
                        && markers.SequenceEqual(renderer.MapMarkers)
                        && ReferenceEquals(sim, renderer.Sim)
                        && state.Equals((sim.CurrentBody, sim.Time, sim.RigidBody.Position, sim.RigidBody.Velocity,
                            renderer.Target, renderer.Zoom, renderer.Prediction)), "Cambió la geometría o el estado.");

                    int changed = 0, outside = 0, orbit = 0, blue = 0, warm = 0;
                    // El acabado nuevo también tiñe el píxel del borde del
                    // mismo disco. Se discrimina el círculo rasterizado del
                    // halo/espacio exterior por media diagonal de píxel.
                    bool legacy = System.Environment.GetEnvironmentVariable("ORS_DIAG_MAP_PLANET_LEGACY_LOOK") == "1";
                    float radiusSafe = disc.Radius + (legacy ? -1f : .71f);
                    for (int y = 0; y < size.Y; y++)
                    for (int x = 0; x < size.X; x++)
                    {
                        int i = (y * size.X + x) * 4;
                        bool inside = (new Vector2(x + .5f, y + .5f) - disc.Center).LengthSquared() <= radiusSafe * radiusSafe;
                        bool differs = !baseline.AsSpan(i, 4).SequenceEqual(volume.AsSpan(i, 4));
                        if (!inside)
                        {
                            if (differs) outside++;
                            if (baseline[i] > 45 && baseline[i] < 155 && baseline[i + 1] > 155 && baseline[i + 2] > 211)
                                orbit++;
                        }
                        else if (differs)
                        {
                            changed++;
                            if (volume[i + 2] - volume[i] > 30 && volume[i + 2] - volume[i + 1] > 18) blue++;
                            if (volume[i] > 135 && volume[i] - volume[i + 2] > 26) warm++;
                        }
                    }
                    bool appropriateColor = inner ? blue == 0 && (venus ? warm > 900 : warm < 600)
                        : lunar ? blue < 350 : blue > 450;
                    Validate(outside == 0 && orbit > 80 && changed > 3500 && appropriateColor,
                        $"Falló el A/B {prefix}: dentro={changed} fuera={outside} órbita={orbit} azul={blue} cálido={warm}.");

                    int requested = renderer.MapPlanetVolumeRequested;
                    renderer.MapPlanetVolumeForceUnavailableForTest = true;
                    byte[] fallback = await Capture(null, size);
                    renderer.MapPlanetVolumeForceUnavailableForTest = false;
                    Validate(baseline.AsSpan().SequenceEqual(fallback) && requested == renderer.MapPlanetVolumeRequested,
                        $"No se preservó el respaldo plano de {prefix}.");
                    GD.Print($"MAPPLANETBACKPORT EVIDENCE {prefix} inside={changed} outside={outside} orbit={orbit} blue={blue} warm={warm}");
                }
            }

            Validate(renderer.MapPlanetVolumeRequested == 2 && renderer.MapPlanetVolumeCompleted == 2
                && !renderer.MapPlanetVolumePending, "No se reutilizaron las dos texturas.");
            if (inner)
                GD.Print("MAPINNERPLANETS OK pairs=4 outside=0 cache=2 farIdle=True hiddenIdle=True flatFallback=True trajectory=True");
            else
                GD.Print("MAPPLANETBACKPORT OK pairs=4 outside=0 cache=2 farIdle=True hiddenIdle=True flatFallback=True trajectory=True");
            tree.Quit(0);

            FlightSimulator MakeFlight(CelestialBody body)
                => new(system, DemoRocket.Build(), body, ConicOrbit.Circular(body.Radius * 1.47, body.Mass, 0, .3).Origin);

            async Task DrawFrames(int count)
            {
                renderer.QueueRedraw();
                for (int i = 0; i < count; i++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            async Task<byte[]> Capture(string? file, Vector2I size)
            {
                await DrawFrames(5);
                using Image image = root.GetTexture().GetImage();
                Validate(image is not null && !image.IsEmpty() && image.GetSize() == size, "Falta framebuffer nativo.");
                image!.Convert(Image.Format.Rgba8);
                if (file is not null)
                    Validate(image.SavePng(Path.Combine(folder!, file + ".png")) == Error.Ok, "No se guardó evidencia nativa.");
                return image.GetData();
            }
        }
        catch (Exception error)
        {
            GD.PrintErr("MAPPLANETBACKPORT FAILED " + error);
            tree.Quit(1);
        }
        finally
        {
            renderer?.QueueFree();
        }

        static void Validate(bool valid, string message)
        {
            if (!valid)
                throw new InvalidOperationException(message);
        }
    }
}
