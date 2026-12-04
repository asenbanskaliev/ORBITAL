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

// Escena independiente. La exportación ordinaria sigue arrancando en el menú.
public partial class SaturnRingAudit : Node
{
    public override async void _Ready()
    {
        try { await Run(GetTree()); GetTree().Quit(); }
        catch (Exception e) { GD.PrintErr("SATURNO FALLÓ " + e); GetTree().Quit(1); }
    }

    private async Task Run(SceneTree tree)
    {
        Need(DisplayServer.GetName() != "headless", "Hace falta framebuffer nativo.");
        string folder = System.Environment.GetEnvironmentVariable("ORS_SATURNO_AUDIT_DIR") ?? "";
        Need(Path.IsPathFullyQualified(folder), "La evidencia necesita una ruta absoluta.");
        Directory.CreateDirectory(folder);
        var system = DefaultSolarSystem.Create();
        var body = system.Require("Saturn");
        var flight = new FlightSimulator(system, DemoRocket.Build(), body,
            ConicOrbit.Circular(body.Radius * 1.47, body.Mass, 0, 1.99).Origin);
        var root = tree.Root;
        var renderer = new WorldRenderer { MapMode = true, Zoom = .1, Visible = false, Sim = flight, Fleet = new[] { flight } };
        AddChild(renderer);
        await Draw(4);
        Need(renderer.SaturnRingLoadAttempts == 0, "Solicitó anillos ocultos.");
        renderer.Visible = true;
        await Draw(4);
        Need(renderer.SaturnRingLoadAttempts == 0, "Solicitó anillos a distancia.");

        int pairs = 0;
        foreach (var size in new[] { new Vector2I(1280,720), new Vector2I(1920,1080) })
        {
            bool es = size.Y == 720;
            string name = es ? "720p-es" : "1080p-en";
            Localization.SetLanguage(es ? Language.Spanish : Language.English);
            root.ContentScaleSize = size;
            root.Size = size;
            renderer.Zoom = 1;
            renderer.SaturnRingEnabled = false;
            await Draw(48);
            Need(renderer.MapPlanetVolumeCompleted == 1, "Falta textura del disco de Saturno.");
            byte[] flatRing = await Capture(name + "-sin-anillo", size);
            var view = new Vector2(size.X, size.Y);
            var disc = renderer.MapDiscFor(view);
            var state = Snapshot();
            var labels = renderer.MapLabels.ToArray();
            var markers = renderer.MapMarkers.ToArray();
            Need(markers.Any(marker => marker.Active) && labels.Length > 0, "Faltan nave o rótulos.");
            int Pixel(Vector2 pt) => (Math.Clamp((int)pt.Y,0,size.Y-1)*size.X + Math.Clamp((int)pt.X,0,size.X-1))*4;
            var shipMarker = markers.First(marker => marker.Active);
            var (shipRingRadius, shipRingDepth, _, _, _) = WorldRenderer.SaturnRingProjection(
                (shipMarker.Position-disc.Center)/disc.Radius);
            Need(shipRingRadius > 1.3 && shipRingRadius < 2.2 && shipRingDepth > 0.1,
                "La prueba necesita superponer la nave deliberadamente sobre la corona cercana.");
            int shipPixel = Pixel(shipMarker.Position);

            renderer.SaturnRingEnabled = true;
            byte[] ring = await Capture(name + "-con-anillo", size);
            Need(disc.Equals(renderer.MapDiscFor(view)) && state.Equals(Snapshot())
                && labels.SequenceEqual(renderer.MapLabels) && markers.SequenceEqual(renderer.MapMarkers)
                && flatRing.AsSpan(shipPixel, 4).SequenceEqual(ring.AsSpan(shipPixel,4)), "Cambió la geometría, estado o nave.");
            renderer.SaturnRingShadowEnabled = false;
            byte[] noShadow = await Capture(name + "-sin-sombra", size);
            renderer.SaturnRingShadowEnabled = true;
            int near = 0, far = 0, shadow = 0, outside = 0, shadowOutside = 0;
            double tolerance = 3.2 / disc.Radius;
            for (int y = 0; y < size.Y; y++)
            for (int x = 0; x < size.X; x++)
            {
                int index = (y*size.X+x)*4;
                bool differs = !flatRing.AsSpan(index,4).SequenceEqual(ring.AsSpan(index,4));
                bool shadowDiffers = !ring.AsSpan(index,4).SequenceEqual(noShadow.AsSpan(index,4));
                if (!differs && !shadowDiffers) continue;
                var point = (new Vector2(x+.5f,y+.5f)-disc.Center)/disc.Radius;
                double length = point.Length();
                var (r,z,shadowRad,shadowRay,lit) = WorldRenderer.SaturnRingProjection(point);
                bool physicalRing = r >= 1.2-tolerance && r <= 2.3+tolerance;
                bool physicalShadow = length <= 1+tolerance && shadowRad >= 1.2-tolerance && shadowRad <= 2.3+tolerance
                    && shadowRay >= -tolerance && lit >= -tolerance;
                if (shadowDiffers)
                {
                    if (physicalShadow) shadow++;
                    else shadowOutside++;
                }
                if (!differs) continue;
                if (physicalRing && z >= -tolerance) near++;
                else if (physicalRing && length >= 1-tolerance) far++;
                else if (!physicalShadow) outside++;
            }
            Need(near > 1000 && far > 1000 && shadow > 100 && outside == 0 && shadowOutside == 0,
                $"Silueta {name}: cerca={near}, lejos={far}, sombra={shadow}, fuera={outside}, sombraFuera={shadowOutside}.");

            renderer.SaturnRingForceUnavailableForTest = true;
            var ringMissing = await Capture(null,size);
            Need(flatRing.AsSpan().SequenceEqual(ringMissing), "El fallback de corona dejó residuos.");
            renderer.SaturnRingForceUnavailableForTest = false;
            renderer.MapPlanetVolumeForceUnavailableForTest = true;
            byte[] backendMissing = await Capture(null,size);
            renderer.SaturnRingEnabled = false;
            var backendPlain = await Capture(null,size);
            Need(backendMissing.AsSpan().SequenceEqual(backendPlain), "Quedó corona con backend del disco ausente.");
            renderer.MapPlanetVolumeForceUnavailableForTest = false;

            renderer.SystemView = true;
            byte[] global = await Capture(name + "-sistema",size);
            renderer.SaturnRingEnabled = true;
            var globalWithSwitch = await Capture(null,size);
            Need(global.AsSpan().SequenceEqual(globalWithSwitch), "Cambió el anillo esquemático de sistema.");
            renderer.SystemView = false;
            pairs++;
            GD.Print($"SATURNO A/B {name} cerca={near} lejos={far} sombra={shadow} fuera={outside} sombraFuera={shadowOutside} naveSolapada=True global=True");
        }
        Need(pairs == 2 && renderer.SaturnRingLoadAttempts == 1 && renderer.MapPlanetVolumeRequested == 1,
            "No se reutilizaron texturas entre casos.");
        GD.Print("SATURNO OK pares=2 fuera=0 cache=1 nave=True global=True fallback=True oclusion=True");

        (CelestialBody, double, Ors.Core.Numerics.Vec2d, Ors.Core.Numerics.Vec2d, double) Snapshot()
            => (flight.CurrentBody, flight.Time, flight.RigidBody.Position, flight.RigidBody.Velocity, renderer.Zoom);
        async Task Draw(int frames)
        {
            renderer.QueueRedraw();
            for (int i=0;i<frames;i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
        async Task<byte[]> Capture(string? file, Vector2I size)
        {
            await Draw(5);
            using Image image=root.GetTexture().GetImage();
            Need(image is not null && !image.IsEmpty() && image.GetSize()==size, "Framebuffer incorrecto.");
            image!.Convert(Image.Format.Rgba8);
            if (file is not null)
                Need(image.SavePng(Path.Combine(folder,file+".png"))==Error.Ok, "No se guardó "+file);
            return image.GetData();
        }
    }

    private static void Need(bool condition, string problem)
    {
        if (!condition) throw new InvalidOperationException(problem);
    }
}
