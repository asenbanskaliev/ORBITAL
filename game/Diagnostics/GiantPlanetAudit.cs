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

// Escena de diagnóstico explícita. No se conecta a partidas ni al arranque del juego.
public partial class GiantPlanetAudit : Node
{
    public override async void _Ready()
    {
        try
        {
            await Run(GetTree());
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PrintErr("GIGANTES FAILED " + error);
            GetTree().Quit(1);
        }
    }

    private async Task Run(SceneTree tree)
    {
        Need(DisplayServer.GetName() != "headless", "Hace falta framebuffer nativo.");
        string folder = System.Environment.GetEnvironmentVariable("ORS_GIANT_AUDIT_DIR") ?? "";
        Need(Path.IsPathFullyQualified(folder), "La evidencia necesita una ruta absoluta.");
        Directory.CreateDirectory(folder);
        var system = DefaultSolarSystem.Create();
        FlightSimulator MakeFlight(CelestialBody body)
            => new(system, DemoRocket.Build(), body, ConicOrbit.Circular(body.Radius * 1.47, body.Mass, 0, .3).Origin);
        var root = tree.Root;
        var renderer = new WorldRenderer { MapMode = true, Zoom = .1, Visible = false, Sim = MakeFlight(system.Require("Jupiter")) };
        AddChild(renderer);
        await Draw(4);
        Need(renderer.MapPlanetVolumeRequested == 0, "Caché solicitada con mapa oculto.");
        renderer.Visible = true;
        await Draw(4);
        Need(renderer.MapPlanetVolumeRequested == 0, "Caché solicitada con disco lejano.");

        foreach (var size in new[] { new Vector2I(1280,720), new Vector2I(1920,1080) })
        {
            bool spanish = size.Y == 720;
            Localization.SetLanguage(spanish ? Language.Spanish : Language.English);
            root.ContentScaleSize = size;
            root.Size = size;
            await Draw(6);
            foreach (string bodyCode in new[] { "Jupiter", "Saturn", "Uranus", "Neptune" })
            {
                string name = (spanish ? "720p-es-" : "1080p-en-") + bodyCode.ToLowerInvariant();
                var body = system.Require(bodyCode);
                var flight = MakeFlight(body);
                renderer.Sim = flight;
                renderer.Fleet = new[] { flight };
                renderer.Target = system.Require("Sun");
                renderer.Zoom = 1;

                renderer.MapPlanetVolumeEnabled = false;
                byte[] flat = await Capture(name + "-plano", size);
                var viewport = new Vector2(size.X, size.Y);
                var disc = renderer.MapDiscFor(viewport);
                Need(disc.Radius > WorldRenderer.MapPlanetVolumeMinRadius, "Vista sin disco cercano: " + name);
                var viewState = (flight.CurrentBody, flight.Time, flight.RigidBody.Position, flight.RigidBody.Velocity,
                                 renderer.Target, renderer.Zoom, renderer.Prediction);
                var labels = renderer.MapLabels.ToArray();
                var markers = renderer.MapMarkers.ToArray();
                Need(labels.Length > 0 && markers.Any(marker => marker.Active), "Vista sin rótulos ni marcador activo: " + name);

                renderer.MapPlanetVolumeEnabled = true;
                await Draw(45);
                byte[] volume = await Capture(name + "-volumen", size);
                Need(viewState.Equals((flight.CurrentBody, flight.Time, flight.RigidBody.Position, flight.RigidBody.Velocity,
                                      renderer.Target, renderer.Zoom, renderer.Prediction)) && disc.Equals(renderer.MapDiscFor(viewport))
                    && labels.SequenceEqual(renderer.MapLabels) && markers.SequenceEqual(renderer.MapMarkers)
                    && ReferenceEquals(flight, renderer.Sim), "Cambió estado o geometría: " + name);
                int inside = 0, outside = 0;
                float r = disc.Radius + .71f;
                for (int y = 0; y < size.Y; y++)
                for (int x = 0; x < size.X; x++)
                {
                    if (flat.AsSpan((y * size.X + x) * 4, 4).SequenceEqual(volume.AsSpan((y * size.X + x) * 4, 4))) continue;
                    if ((new Vector2(x + .5f, y + .5f) - disc.Center).LengthSquared() <= r * r) inside++;
                    else outside++;
                }
                Need(inside > 3500 && outside == 0, $"Diferencia A/B {name}: dentro={inside} fuera={outside}.");
                int requests = renderer.MapPlanetVolumeRequested;
                renderer.MapPlanetVolumeForceUnavailableForTest = true;
                byte[] fallback = await Capture(null, size);
                renderer.MapPlanetVolumeForceUnavailableForTest = false;
                Need(flat.AsSpan().SequenceEqual(fallback) && requests == renderer.MapPlanetVolumeRequested, "Respaldo plano distinto: " + name);
                GD.Print($"GIGANTES A/B {name} dentro={inside} fuera={outside} mismaGeometria=True");
            }
        }
        Need(renderer.MapPlanetVolumeRequested == 4 && renderer.MapPlanetVolumeCompleted == 4
            && !renderer.MapPlanetVolumePending, "No se reutilizaron cuatro texturas entre resoluciones.");
        GD.Print("GIGANTES OK pares=8 fuera=0 cache=4 lejano=True oculto=True respaldo=True geometria=True");

        async Task Draw(int frames)
        {
            renderer.QueueRedraw();
            for (int i = 0; i < frames; i++)
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
        async Task<byte[]> Capture(string? file, Vector2I size)
        {
            await Draw(5);
            using Image image = root.GetTexture().GetImage();
            Need(image is not null && !image.IsEmpty() && image.GetSize() == size, "Framebuffer incorrecto.");
            image!.Convert(Image.Format.Rgba8);
            if (file is not null)
                Need(image.SavePng(Path.Combine(folder, file + ".png")) == Error.Ok, "No se guardó la captura " + file);
            return image.GetData();
        }
    }

    private static void Need(bool condition, string problem)
    {
        if (!condition) throw new InvalidOperationException(problem);
    }
}
