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
    internal async Task CheckPlanetMotionProof(SceneTree tree)
    {
        SetProcess(false);
        var enabledByDefault = _renderer.PlanetMotionProof;
        _renderer.BackdropProbeEnabled = true;
        _hud.Hide();
        var original = _sim;
        var earth = _system.Require("Earth");
        var moon = _system.Require("Moon");
        const double height = 1400, zoom = .4, translation = 1100;
        var size = new Vector2I(1280, 720);
        tree.Root.ContentScaleSize = size;
        tree.Root.Size = size;
        for (int frame = 0; frame < 5; frame++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        HorizonVisualAudit.Require(tree.Root.GetVisibleRect().Size == new Vector2(size.X, size.Y), "Viewport inesperado.");
        string folder = System.Environment.GetEnvironmentVariable("ORS_CI_PLANET_MOTION_OUT")
            ?? throw new InvalidOperationException("Falta carpeta de evidencia.");
        Directory.CreateDirectory(folder);
        if (WorldRenderer.BackdropBackoutRequested())
        {
            HorizonVisualAudit.Require(!enabledByDefault && !_renderer.PlanetMotionProof,
                "El interruptor de diagnóstico no desactiva todas las capas.");
            var a = Place(earth, 2.02752561);
            var (defaultOff, _, countOff) = await Capture("diagnostic-off-default", _renderer.PlanetMotionProof, a);
            var (explicitOff, _, countExplicitOff) = await Capture("diagnostic-off-control", false, a);
            HorizonVisualAudit.Require(defaultOff.AsSpan().SequenceEqual(explicitOff)
                && countOff == 0 && countExplicitOff == 0,
                "El interruptor no reproduce la escena sin capas.");
            GD.Print("PLANETMOTION BACKOUT OK disabled=True pixelsEqual=True");
            return;
        }
        HorizonVisualAudit.Require(enabledByDefault, "El ejecutable no activa las capas de producción por defecto.");
        await Body(earth, 2.02752561, "earth");
        await Body(moon, 0, "moon");
        GD.Print("PLANETMOTION OK color=10 stillExact=True scope=local-horizon");

        async Task Body(CelestialBody body, double start, string name)
        {
            double displacement = translation / body.Radius;
            var firstFixture = Place(body, start);
            var (originalA, beforeA, _) = await Capture(name + "-a-stock", false, firstFixture);
            var (styleA, afterA, batchesA) = await Capture(name + "-a-motion", true, firstFixture);
            var (still, _, _) = await Capture(name + "-a-still", true, firstFixture);
            HorizonVisualAudit.Require(styleA.AsSpan().SequenceEqual(still), "La cámara quieta mostró deriva.");
            var nextFixture = Place(body, start + displacement);
            var (originalB, beforeB, _) = await Capture(name + "-b-stock", false, nextFixture);
            var (styleB, afterB, batchesB) = await Capture(name + "-b-motion", true, nextFixture);
            int sky = 0, within = 0, moved = 0;
            bool lunar = body.CodeName == "Moon";
            for (int y = 0; y < size.Y; y += 2)
            for (int x = size.X / 10; x < size.X * 9 / 10; x += 2)
            {
                int i = (size.X * y + x) * 4;
                int a = Luma(styleA, i) - Luma(originalA, i);
                int b = Luma(styleB, i) - Luma(originalB, i);
                // Las estrellas del tercio superior nunca se desplazan,
                // y en la Luna no cambia ni el cielo ni su borde físico.
                bool moonSky = (originalA[i + 2] <= 20 && originalA[i] <= 8 && a != 0)
                    || (originalB[i + 2] <= 20 && originalB[i] <= 8 && b != 0);
                if ((y < 0.19 * size.Y && (a != 0 || b != 0))
                    || (lunar && moonSky)) sky++;
                if (Math.Abs(a) > 4 || Math.Abs(b) > 4) within++;
                if (Math.Abs(a - b) >= 5) moved++;
            }
            double projected = translation * (size.Y * .45 / (height + 14) * zoom);
            GD.Print(FormattableString.Invariant($"PLANETMOTION PIXELS {name} affected={within} moved={moved} upperSky={sky} stillExact=True cameraTranslationM={translation:F0} cameraTranslationPx={projected:F1} batches={batchesA}/{batchesB} cpuDeltaUs={afterA-beforeA:F1}/{afterB-beforeB:F1}"));
            HorizonVisualAudit.Require(sky == 0 && within > 250 && moved > 120,
                "No hay movimiento del acabado o se alteró el cielo.");
            HorizonVisualAudit.Require(batchesA > 0 && batchesB > 0 && batchesA <= 24 && batchesB <= 24
                && afterA <= beforeA + 600 && afterB <= beforeB + 600,
                "Presupuesto visual superado o capa ausente.");
        }

        FlightSimulator Place(CelestialBody body, double angle)
        {
            var position = Vec2d.FromAngle(angle, _system.SurfaceRadiusAt(body, angle) + height);
            var fixture = new FlightSimulator(_system, original.Vessel.Clone("Encuadre visual QA"), body,
                new OrbitalState(0, position, CoRotation.VelocityAt(body, position)));
            fixture.RigidBody.Angle = angle - Math.PI / 2;
            ApplyLoadedFlight(new LoadedSave(new List<FlightSimulator> { fixture }, _system, _world,
                null, 0, GameFlow.Tutorials));
            HorizonVisualAudit.Require(ReferenceEquals(_sim, fixture) && !_renderer.MapMode && !_renderer.SystemView
                && Math.Abs(fixture.Altitude - height) < .001, "Encuadre inexacto.");
            _renderer.Zoom = zoom;
            return fixture;
        }

        async Task<(byte[] Pixels, double MedianUs, int Batches)> Capture(string name, bool enabled, FlightSimulator fixture)
        {
            _renderer.PlanetMotionProof = enabled;
            _renderer.PlanetMotionFrames = 0;
            Array.Clear(_renderer.PlanetMotionTicks);
            var state = (fixture.RigidBody.Position, fixture.RigidBody.Velocity, fixture.RigidBody.Angle, fixture.Time);
            for (int f = 0; f < _renderer.PlanetMotionTicks.Length + 4; f++)
            {
                _renderer.QueueRedraw();
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            HorizonVisualAudit.Require(_renderer.PlanetMotionFrames == _renderer.PlanetMotionTicks.Length,
                "Faltan muestras de dibujo.");
            HorizonVisualAudit.Require(ReferenceEquals(_sim, fixture) && _renderer.Zoom == zoom
                && state.Equals((fixture.RigidBody.Position, fixture.RigidBody.Velocity, fixture.RigidBody.Angle, fixture.Time)),
                "El acabado cambió el estado de vuelo o el encuadre.");
            long[] times = _renderer.PlanetMotionTicks.Skip(8).Order().ToArray();
            double median = times[times.Length / 2] * 1e6 / Stopwatch.Frequency;
            var image = tree.Root.GetTexture().GetImage();
            HorizonVisualAudit.Require(image is not null && !image.IsEmpty() && image.GetSize() == size,
                "Falta framebuffer nativo.");
            image!.Convert(Image.Format.Rgba8);
            HorizonVisualAudit.Require(image.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok, "No se guardó PNG.");
            return (image.GetData(), median, _renderer.PlanetMotionBatches);
        }

        static int Luma(byte[] pixels, int i) => (54 * pixels[i] + 183 * pixels[i + 1] + 19 * pixels[i + 2]) / 256;
    }
}
