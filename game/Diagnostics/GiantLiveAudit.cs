using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

// Escena exportada sólo para el banco. Nave sembrada, renderer del juego.
public partial class GiantLiveAudit : Node
{
    public override async void _Ready()
    {
        try { await Run(GetTree()); GetTree().Quit(); }
        catch (Exception e) { GD.PrintErr("GIGANTES LUZ ERROR " + e); GetTree().Quit(1); }
    }

    private async Task Run(SceneTree tree)
    {
        Need(DisplayServer.GetName() != "headless", "Hace falta framebuffer nativo.");
        string folder = System.Environment.GetEnvironmentVariable("ORS_GIANT_AUDIT_DIR") ?? "";
        Need(Path.IsPathFullyQualified(folder), "La evidencia necesita una ruta absoluta.");
        Directory.CreateDirectory(folder);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 120;

        var system = DefaultSolarSystem.Create();
        FlightSimulator Seed(CelestialBody body)
            => new(system, DemoRocket.Build(), body, ConicOrbit.Circular(body.Radius * 1.47, body.Mass, 0,
                body.CodeName == "Saturn" ? 1.99 : .3).Origin);
        var root = tree.Root;
        var renderer = new WorldRenderer { MapMode = true, Zoom = .1, Visible = false, Sim = Seed(system.Require("Jupiter")) };
        AddChild(renderer);
        await Draw(4);
        Need(renderer.MapGiantLiveMapLoads == 0, "Cargó estando oculto.");
        renderer.Visible = true;
        await Draw(5);
        Need(renderer.MapGiantLiveMapLoads == 0 && !renderer.MapGiantLiveVisible, "Cargó a escala lejana.");
        int ok = 0, contrastCases = 0;
        var problems = new List<string>();
        foreach (var size in new[] { new Vector2I(1280,720), new Vector2I(1920,1080) })
        {
            bool es = size.Y == 720;
            Localization.SetLanguage(es ? Language.Spanish : Language.English);
            root.ContentScaleSize = size;
            root.Size = size;
            await Draw(7);
            foreach (string code in new[] { "Jupiter", "Uranus", "Neptune", "Saturn" })
            {
                string name = (es ? "720p-es-" : "1080p-en-") + code.ToLowerInvariant();
                try { await AuditCase(size, name, system.Require(code)); ok++; }
                catch (Exception e) { problems.Add(name + ": " + e.Message); GD.Print("GIGANTES LUZ CASO NO " + problems[^1]); }
            }
        }
        Need(ok == 8 && contrastCases == 4 && renderer.MapGiantLiveMapLoads == 4 && renderer.MapGiantLiveMaterials == 2,
            "Casos " + ok + "/8 o materiales recargados; " + string.Join(" | ", problems));
        GD.Print("GIGANTES LUZ OK pares=8 fuera=0 mapas=4 materialDisco=1 materialAnillo=1 global=True pausa=True warp=True contraste=4");

        async Task AuditCase(Vector2I size, string name, CelestialBody body)
        {
            var flight = Seed(body);
            renderer.Sim = flight;
            renderer.Fleet = new[] { flight };
            renderer.Zoom = 1;
            renderer.SystemView = false;
            renderer.MapPlanetVolumeEnabled = true;
            renderer.MapPlanetVolumeForceUnavailableForTest = false;
            renderer.MapGiantLiveEnabled = false;
            renderer.MapGiantWarpSpeed = 1;
            renderer.SaturnRingEnabled = true;
            renderer.SaturnRingOrbitContrastEnabled = true;
            renderer.MapGiantLiveRingShadowEnabled = true;
            renderer.MapGiantLiveShimmerEnabled = true;
            var view = new Vector2(size.X, size.Y);
            bool saturn = body.CodeName == "Saturn";
            var origin = flight.RigidBody.Position;
            var velocity = flight.RigidBody.Velocity;
            var angle = flight.RigidBody.Angle;
            void Clock(double time) => flight.RestoreState(time, origin, velocity, angle, FlightMode.Physics, 0);
            (double, Ors.Core.Numerics.Vec2d, Ors.Core.Numerics.Vec2d) FlightState()
                => (flight.Time, flight.RigidBody.Position, flight.RigidBody.Velocity);

            Clock(90);
            await Draw(48);
            byte[] baseline = await Capture(name + "-estatico", size);
            var viewState = FlightState();
            var markers = renderer.MapMarkers.ToArray();
            var labels = renderer.MapLabels.ToArray();
            var disc = renderer.MapDiscFor(view);
            var marker = markers.First(m => m.Active).Position;
            int shipOffset = ((int) Math.Clamp(marker.Y, 0, size.Y-1) * size.X + (int)Math.Clamp(marker.X, 0, size.X-1)) * 4;
            renderer.MapGiantLiveEnabled = true;
            byte[] live = await Capture(name + "-luz", size);
            Need(renderer.MapGiantLiveVisible, "No hay Canvas directo.");
            Need(viewState.Equals(FlightState()) && disc.Equals(renderer.MapDiscFor(view))
                && labels.SequenceEqual(renderer.MapLabels) && markers.SequenceEqual(renderer.MapMarkers)
                && baseline.AsSpan(shipOffset,4).SequenceEqual(live.AsSpan(shipOffset,4)),
                "Cambió la geometría, rótulo, nave o estado con reloj fijo.");
            var delta = Count(baseline, live);
            Need(delta.Inside > 2800 && delta.Outside == 0, $"Capa fuera o invisible: {delta}.");

            Vector2 expected = renderer.MapPointFor(view,
                system.Root.SolarSystemPosition(flight.Time)-body.SolarSystemPosition(flight.Time)) - disc.Center;
            Vector3 initialSun = renderer.MapGiantSun;
            Vector2 actual = new(initialSun.X, -initialSun.Y);
            Need(actual.Dot(expected.Normalized()) > .99999f && initialSun.Z == 0, "Sol fuera del plano de juego.");
            float longitude = renderer.MapGiantLongitude;
            int updates = renderer.MapGiantLiveUpdates;
            await Draw(20);
            var paused = await Capture(null, size);
            Need(live.AsSpan().SequenceEqual(paused) && updates == renderer.MapGiantLiveUpdates,
                "Fase no estable si no avanza el reloj.");
            if (saturn)
            {
                renderer.MapGiantLiveRingShadowEnabled = false;
                var noShadow = await Capture(name + "-sin-sombra", size);
                renderer.MapGiantLiveRingShadowEnabled = true;
                var shadows = Count(live, noShadow, discOnly: true);
                Need(shadows.Inside > 100 && shadows.Outside == 0, "Sombra proyectada fuera o ausente.");
                renderer.MapGiantLiveShimmerEnabled = false;
                var noShimmer = await Capture(name + "-sin-brillo", size);
                var shimmer = Count(live, noShimmer, ringBandOnly: true);
                Need(shimmer.Inside > 100 && shimmer.Outside == 0, "Brillo fuera de franja o ausente.");
                renderer.MapGiantLiveShimmerEnabled = true;
                await CheckOrbitRails(live, "sol-inicial");
            }
            Clock(90 + Math.Abs(body.RotationPeriod) * .17);
            byte[] moving = await Capture(name + "-giro", size);
            var rotation = Count(live, moving);
            double diff = Math.IEEERemainder(renderer.MapGiantLongitude - longitude, Math.Tau);
            Need(Math.Sign(diff) == Math.Sign(body.RotationPeriod) && Math.Abs(Math.Abs(diff) - .17*Math.Tau) < 1e-4
                 && rotation.Inside > 1800, "Giro o sentido no observado.");
            int beforeWarp = renderer.MapGiantLiveUpdates;
            renderer.MapGiantWarpSpeed = 25;
            Clock(flight.Time + Math.Abs(body.RotationPeriod) * .33);
            await Draw(14);
            Need(beforeWarp == renderer.MapGiantLiveUpdates && !renderer.MapGiantLongitude.Equals(longitude),
                "Warp alto no congeló el cuadro válido.");
            renderer.MapGiantWarpSpeed = 1;
            Clock(body.Orbit!.Period * .24);
            byte[] shiftedSun = await Capture(name + "-sol-alternativo", size);
            var solar = Count(moving, shiftedSun);
            Need(initialSun.DistanceTo(renderer.MapGiantSun) > .6f && solar.Inside > 2800,
                "No cambió el terminador con la posición solar.");
            if (saturn) await CheckOrbitRails(shiftedSun, "sol-alternativo");
            renderer.SystemView = true;
            byte[] globalA = await Capture(null, size);
            renderer.MapGiantLiveEnabled = false;
            byte[] globalB = await Capture(null, size);
            Need(globalA.AsSpan().SequenceEqual(globalB) && !renderer.MapGiantLiveVisible,
                "Cambió el sistema o quedó visible una capa cercana.");
            renderer.SystemView = false;
            renderer.MapGiantLiveEnabled = true;
            renderer.MapPlanetVolumeForceUnavailableForTest = true;
            byte[] fallback = await Capture(null, size);
            renderer.MapGiantLiveEnabled = false;
            byte[] pureFlat = await Capture(null, size);
            Need(fallback.AsSpan().SequenceEqual(pureFlat), "Quedó capa al fallar el backend.");
            renderer.MapPlanetVolumeForceUnavailableForTest = false;

            // Tiempo de cuadro A/B emparejado, sin captura ni lectura de GPU.
            // Misma carga de vuelo y mapa; sólo cambia la composición visual.
            var timings = new[] { new List<double>(), new List<double>() };
            using var csv = new StreamWriter(Path.Combine(folder, name + "-cuadros.csv"));
            csv.WriteLine("tramo,modo,cuadro,ms");
            int arm = 0;
            foreach (bool on in new[] { false, true, true, false })
            {
                renderer.MapGiantLiveEnabled = on;
                Clock(90);
                await Draw(14);
                var watch = Stopwatch.StartNew();
                double prev = 0;
                for (int i = 0; i < 69; i++)
                {
                    Clock(90 + i / 60.0);
                    renderer.QueueRedraw();
                    await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                    double next = watch.Elapsed.TotalMilliseconds;
                    if (i > 0) timings[on ? 1 : 0].Add(next-prev);
                    prev = next;
                }
                foreach (var pair in timings[on ? 1 : 0].TakeLast(68).Select((ms,i) => (ms,i)))
                    csv.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{arm},{(on?1:0)},{pair.i},{pair.ms:F3}"));
                arm++;
            }
            var p95 = timings.Select(results => results.Order().ElementAt((int)(.95 * results.Count))).ToArray();
            var slow = timings.Select(results => results.Count(ms => ms > 33)).ToArray();
            GD.Print($"GIGANTES LUZ A/B {name} visible={delta.Inside} fuera={delta.Outside} giro={rotation.Inside} luz={solar.Inside} cuadros=136 p95A={p95[0]:F2}ms p95B={p95[1]:F2}ms lentosA={slow[0]} lentosB={slow[1]}");
            Need(p95[1] <= p95[0] + 2.0 && slow[1] <= slow[0] + 2, "Regresión pareada: no promover este cuerpo.");

            async Task CheckOrbitRails(byte[] outlined, string scene)
            {
                var currentDisc = renderer.MapDiscFor(view);
                int passes = renderer.SaturnRingOrbitContrastDraws;
                renderer.SaturnRingOrbitContrastEnabled = false;
                byte[] control = await Capture(name + "-cruce-sin-contraste-" + scene, size);
                renderer.SaturnRingOrbitContrastEnabled = true;
                Need(renderer.MapGiantLiveVisible && renderer.SaturnRingOrbitContrastDraws == passes,
                    "No se aisló el contraste del resto del Canvas.");
                int inside = 0, outside = 0, changedCore = 0;
                double trace = currentDisc.Scale * flight.CurrentOrbit!.SemiMajorAxis;
                for (int y=0;y<size.Y;y++)
                for (int x=0;x<size.X;x++)
                {
                    int i=(y*size.X+x)*4;
                    if (control.AsSpan(i,4).SequenceEqual(outlined.AsSpan(i,4))) continue;
                    var point = new Vector2(x+.5f,y+.5f)-currentDisc.Center;
                    double margin = 9/currentDisc.Radius;
                    var (r,z,_,_,_) = WorldRenderer.SaturnRingProjection(point/currentDisc.Radius);
                    if (r >= 1.2-margin && r <= 2.3+margin && z > -margin
                        && Math.Abs(point.Length()-trace) < 4.5) inside++;
                    else outside++;
                    if (control[i] == 115 && control[i+1] == 217 && control[i+2] == 255) changedCore++;
                }
                Need(inside > 160 && outside == 0 && changedCore == 0,
                    $"Cruce con animación, luz y sombra: dentro={inside} fuera={outside} azulCambiado={changedCore}.");
                contrastCases++;
                GD.Print($"GIGANTES LUZ CRUCE {name} {scene}: dentro={inside} fuera={outside} azulNúcleo={changedCore}.");
                await Draw(4);
            }

            (int Inside, int Outside) Count(byte[] a, byte[] b, bool discOnly = false, bool ringBandOnly = false)
            {
                int inside = 0, outside = 0;
                for (int y = 0; y < size.Y; y++)
                for (int x = 0; x < size.X; x++)
                {
                    int o = (y*size.X+x)*4;
                    if (a.AsSpan(o,4).SequenceEqual(b.AsSpan(o,4))) continue;
                    var point = (new Vector2(x+.5f,y+.5f)-disc.Center)/disc.Radius;
                    double margin = 3.2/disc.Radius;
                    bool allowed = !ringBandOnly && point.Length() <= 1 + .71/disc.Radius;
                    if (saturn && !discOnly && (!allowed || ringBandOnly))
                    {
                        var r = WorldRenderer.SaturnRingProjection(point).Radius;
                        allowed |= ringBandOnly ? r >= 1.59-margin && r <= 1.91+margin : r >= 1.2-margin && r <= 2.3+margin;
                    }
                    if (allowed) inside++; else outside++;
                }
                return (inside, outside);
            }
        }

        async Task Draw(int frames)
        {
            renderer.QueueRedraw();
            for (int i=0;i<frames;i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
        async Task<byte[]> Capture(string? file, Vector2I size)
        {
            await Draw(5);
            using Image image = root.GetTexture().GetImage();
            Need(image is not null && !image.IsEmpty() && image.GetSize()==size, "Framebuffer incorrecto.");
            image!.Convert(Image.Format.Rgba8);
            if (file is not null)
                Need(image.SavePng(Path.Combine(folder,file+".png"))==Error.Ok, "No se guardó " + file);
            return image.GetData();
        }
    }

    private static void Need(bool condition, string problem)
    {
        if (!condition) throw new InvalidOperationException(problem);
    }
}
