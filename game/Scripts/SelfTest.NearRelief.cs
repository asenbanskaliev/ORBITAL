using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public partial class Main
{
    private sealed record NearReliefFrame(byte[] Pixels, double MedianUs, int Batches, int BackdropBatches, int DetailStops, Vector2[]? Profile);

    internal async Task CheckNearReliefProof(SceneTree tree)
    {
        SetProcess(false);
        _hud.Hide();
        _renderer.BackdropProbeEnabled = true;
        var original = _sim;
        var earth = _system.Require("Earth");
        var moon = _system.Require("Moon");
        const double ZoomFixed = .4;
        var size = new Vector2I(1280, 720);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        for (int i = 0; i < 5; i++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        HorizonVisualAudit.Require(tree.Root.GetVisibleRect().Size == new Vector2(size.X, size.Y), "Viewport inesperado.");
        var folder = System.Environment.GetEnvironmentVariable("ORS_CI_PLANET_RELIEF_OUT")
            ?? throw new InvalidOperationException("Falta carpeta de evidencia.");
        Directory.CreateDirectory(folder);
        bool rollback = WorldRenderer.NearReliefBackoutRequested();
        HorizonVisualAudit.Require(_renderer.NearReliefEnabled == !rollback,
            "El valor inicial no coincide con el interruptor de recuperación.");

        if (rollback)
        {
            foreach (var (body, angle, name) in new[] { (earth, 2.02752561, "earth"), (moon, 0.0, "moon") })
            {
                var sim = Place(body, angle, 1400);
                var shot = await Capture(name + "-near-rollback", _renderer.NearReliefEnabled, sim);
                HorizonVisualAudit.Require(shot.DetailStops == 0, "La vuelta al aspecto previo dejó detalle activo.");
            }
            GD.Print("PLANETRELIEF BACKOUT OK disabled=True");
            return;
        }

        await Compare(earth, 2.02752561, "earth", 1400, near: true);
        await Compare(moon, 0, "moon", 1400, near: true);
        await Compare(earth, 2.02752561, "earth", 5200, near: false);
        await Compare(moon, 0, "moon", 5200, near: false);
        GD.Print("PLANETRELIEF OK pairs=4 unchangedSilhouette=True unchangedFlight=True");

        async Task Compare(CelestialBody body, double angle, string name, double height, bool near)
        {
            FlightSimulator sim = Place(body, angle, height);
            string label = $"{name}-{(near ? "near" : "far")}";
            var baseline = await Capture(label + "-off", enabled: false, sim);
            var detailed = await Capture(label + "-on", enabled: true, sim);
            if (!near)
            {
                HorizonVisualAudit.Require(baseline.Pixels.AsSpan().SequenceEqual(detailed.Pixels)
                    && baseline.Batches == detailed.Batches && baseline.BackdropBatches == detailed.BackdropBatches
                    && detailed.DetailStops == 0,
                    "La vista lejana no debe gastar paradas ni cambiar píxeles.");
            }
            else
            {
                HorizonVisualAudit.Require(baseline.Profile is not null && detailed.Profile is not null
                    && baseline.Profile.AsSpan().SequenceEqual(detailed.Profile),
                    "Cambió la geometría proyectada.");
                var profile = baseline.Profile!;
                int changed = 0, legible = 0, outside = 0, peak = 0;
                for (int x = 0, segment = 0; x < size.X; x++)
                {
                    float center = x + .5f;
                    while (segment < profile.Length - 2 && profile[segment + 1].X < center) segment++;
                    var p = profile[segment];
                    var q = profile[segment + 1];
                    float edge = Mathf.Lerp(p.Y, q.Y, Mathf.Clamp((center - p.X) / (q.X - p.X), 0, 1));
                    for (int y = 0; y < size.Y; y++)
                    {
                        int offset = (y * size.X + x) * 4;
                        var a = baseline.Pixels;
                        var b = detailed.Pixels;
                        if (a[offset] == b[offset] && a[offset+1] == b[offset+1] && a[offset+2] == b[offset+2]) continue;
                        changed++;
                        int contrast = Math.Abs(Luma(a, offset) - Luma(b, offset));
                        if (contrast >= 4) legible++;
                        if (y + .5f <= edge + .5f) outside++;
                        peak = Math.Max(peak, contrast);
                    }
                }
                GD.Print($"PLANETRELIEF PIXELS {label} changed={changed} legible={legible} silhouetteOrSky={outside} peakLuma={peak}");
                HorizonVisualAudit.Require(outside == 0 && legible >= 400 && peak <= 58,
                    "El detalle no se lee, domina el encuadre o invade la silueta.");
                HorizonVisualAudit.Require(baseline.DetailStops == 0 && detailed.DetailStops > 0
                    && detailed.DetailStops <= 72 && detailed.Batches == baseline.Batches
                    && detailed.BackdropBatches == baseline.BackdropBatches,
                    "El detalle añade lotes o cuesta demasiadas paradas.");
                HorizonVisualAudit.Require(detailed.MedianUs <= baseline.MedianUs + 650,
                    "Presupuesto CPU de dibujo superado.");
            }
            GD.Print(FormattableString.Invariant($"PLANETRELIEF COST {label} cpuMedianUs={baseline.MedianUs:F1}/{detailed.MedianUs:F1} surfaceBatches={baseline.Batches}/{detailed.Batches} backdropBatches={baseline.BackdropBatches}/{detailed.BackdropBatches} detailStops={detailed.DetailStops}"));
        }

        FlightSimulator Place(CelestialBody body, double angle, double height)
        {
            var position = Vec2d.FromAngle(angle, _system.SurfaceRadiusAt(body, angle) + height);
            var fixture = new FlightSimulator(_system, original.Vessel.Clone("Encuadre de detalle QA"), body,
                new OrbitalState(0, position, CoRotation.VelocityAt(body, position)));
            fixture.RigidBody.Angle = angle - Math.PI / 2;
            ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { fixture }, _system, _world,
                null, 0, GameFlow.Tutorials));
            HorizonVisualAudit.Require(ReferenceEquals(_sim, fixture) && !_renderer.MapMode && !_renderer.SystemView
                && Math.Abs(fixture.Altitude - height) < .001, "Encuadre inexacto.");
            _renderer.Zoom = ZoomFixed;
            return fixture;
        }

        async Task<NearReliefFrame> Capture(string name, bool enabled, FlightSimulator fixture)
        {
            _renderer.NearReliefEnabled = enabled;
            _renderer.PlanetMotionFrames = 0;
            Array.Clear(_renderer.PlanetMotionTicks);
            var state = (fixture.RigidBody.Position, fixture.RigidBody.Velocity, fixture.RigidBody.Angle,
                fixture.Time, fixture.Altitude, fixture.CurrentBody);
            for (int i = 0; i < _renderer.PlanetMotionTicks.Length + 4; i++)
            {
                _renderer.QueueRedraw();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            HorizonVisualAudit.Require(_renderer.PlanetMotionFrames == _renderer.PlanetMotionTicks.Length,
                "Faltan muestras de dibujo.");
            HorizonVisualAudit.Require(ReferenceEquals(_sim, fixture) && _renderer.Zoom == ZoomFixed
                && state.Equals((fixture.RigidBody.Position, fixture.RigidBody.Velocity, fixture.RigidBody.Angle,
                    fixture.Time, fixture.Altitude, fixture.CurrentBody)), "El detalle cambió el simulador o encuadre.");
            var times = _renderer.PlanetMotionTicks.Skip(8).Order().ToArray();
            double median = times[times.Length / 2] * 1e6 / Stopwatch.Frequency;
            var image = tree.Root.GetTexture().GetImage();
            HorizonVisualAudit.Require(image is not null && !image.IsEmpty() && image.GetSize() == size,
                "Falta framebuffer nativo.");
            image!.Convert(Image.Format.Rgba8);
            HorizonVisualAudit.Require(image.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok, "No se guardó PNG.");
            return new(image.GetData(), median, _renderer.LocalSurfaceProbeBatches, _renderer.PlanetMotionBatches,
                _renderer.NearReliefProbeStops,
                _renderer.ReliefProbeSurface);
        }

        static int Luma(byte[] pixels, int i) =>
            (54 * pixels[i] + 183 * pixels[i + 1] + 19 * pixels[i + 2]) / 256;
    }
}
