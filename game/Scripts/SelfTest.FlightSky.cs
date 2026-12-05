using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    private static bool StartFlightSky()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return false;
        Callable.From(() => RunFlightSky(tree)).CallDeferred();
        return true;
    }

    private static async void RunFlightSky(SceneTree tree)
    {
        WorldRenderer? map = null;
        try
        {
            string? output = System.Environment.GetEnvironmentVariable("ORS_FLIGHT_SKY_OUT");
            Need(DisplayServer.GetName() != "headless" && Path.IsPathFullyQualified(output ?? ""), "Hace falta una ventana y salida absoluta.");
            Directory.CreateDirectory(output!);
            var bodies = DefaultSolarSystem.Create();
            var earth = bodies.Require("Earth");
            var moon = bodies.Require("Moon");
            map = new() { Sim = Flight(earth, 0) };
            tree.Root.AddChild(map);
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps = 120;

            foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1920, 1080) })
            {
                string mode = size.Y == 720 ? "720es" : "1080en";
                Localization.SetLanguage(size.Y == 720 ? Language.Spanish : Language.English);
                tree.Root.ContentScaleSize = size;
                tree.Root.Size = size;
                await Frames(12);
                map.Sim = Flight(earth, 0);
                var state = Snapshot();
                map.FlightSkyUsePreviousForTest = true;
                using var baseline = await Capture("anterior");
                map.FlightSkyUsePreviousForTest = false;
                using var day = await Capture("dia");
                Need(Sample(day, .49, .72).B > Sample(day, .49, .14).B + .07f
                    && !baseline.GetData().AsSpan().SequenceEqual(day.GetData()), "No aparece el gradiente de día.");
                Need(Sample(baseline, .5, .99).IsEqualApprox(Sample(day, .5, .99)), "Cambió la capa de agua o tierra.");
                Need(state.Equals(Snapshot()), "El fondo alteró el vuelo.");
                tree.Paused = true;
                map.MapPlanetMotionPaused = true;
                await Frames(20);
                using var paused = await Capture(null);
                map.MapPlanetMotionPaused = false;
                tree.Paused = false;
                Need(day.GetData().AsSpan().SequenceEqual(paused.GetData()), "El cielo se mueve en pausa.");
                var skyBefore = WorldRenderer.ResolveFlightSky(earth, map.Sim.RigidBody.Position, map.Sim.AltitudeAboveSeaLevel, map.Sim.Time);
                var later = Flight(earth, 0, time: map.Sim.Time + 450);
                var skyLater = WorldRenderer.ResolveFlightSky(earth, later.RigidBody.Position, later.AltitudeAboveSeaLevel, later.Time);
                Need(Math.Abs(WorldRenderer.FlightSkyAt(skyBefore, .42f, .85f).B
                    - WorldRenderer.FlightSkyAt(skyLater, .42f, .85f).B) > .001f, "Las capas no siguen el reloj.");
                map.Sim = Flight(earth, Math.PI / 2);
                using var duskLeft = await Capture("ocaso-izquierda");
                map.Sim = Flight(earth, -Math.PI / 2);
                using var duskRight = await Capture("ocaso-derecha");
                float Warm(Image image, double x) { Color c = Sample(image, x, .72); return c.R - c.B; }
                Need(Warm(duskLeft, .22) > Warm(duskLeft, .78) + .025f
                    && Warm(duskRight, .78) > Warm(duskRight, .22) + .025f, "El ocaso no sigue al Sol.");
                map.Sim = Flight(earth, Math.PI);
                using var night = await Capture("noche");
                Need(Luminance(Sample(night, .5, .72)) * 3 < Luminance(Sample(day, .5, .72)), "La noche no se distingue.");
                map.Sim = Flight(earth, 0, earth.AtmosphereHeight * .74);
                using var upper = await Capture("borde");
                Need(Luminance(Sample(upper, .49, .72)) < Luminance(Sample(day, .49, .72)), "No se atenúa el fondo con la altura.");
                map.Sim = Flight(earth, 0, earth.AtmosphereHeight * 1.2);
                await CheckVacuum("vacio");
                map.Sim = Flight(moon, 0);
                await CheckVacuum("luna");

                float minContrast = float.MaxValue;
                foreach (Image image in new[] { day, duskLeft, duskRight, night, upper })
                for (int ix = 1; ix < 10; ix++)
                for (int iy = 1; iy < 8; iy++)
                {
                    if (ix == 5 && iy is 4 or 5 or 6) continue;
                    minContrast = Math.Min(minContrast, 1.05f / (Luminance(Sample(image, ix / 10.0, iy / 10.0)) + .05f));
                }
                Need(minContrast >= 4.5f, $"El cielo no deja contraste para rótulos claros: {minContrast:F2}.");

                // A/B/B/A con render nativo, sin --fixed-fps ni capturas durante la medición.
                map.Sim = Flight(earth, Math.PI / 2);
                var a1 = await Measure(true); var b1 = await Measure(false);
                var b2 = await Measure(false); var a2 = await Measure(true);
                double baselineP95 = Math.Max(a1, a2), skyP95 = Math.Max(b1, b2);
                GD.Print($"FLIGHTSKY PERF {mode} A1={a1:F2} B1={b1:F2} B2={b2:F2} A2={a2:F2}");
                Need(skyP95 <= Math.Max(33.34, baselineP95 + 4), $"Coste p95 no aceptable: {skyP95:F2} ms frente a {baselineP95:F2}.");
                GD.Print($"FLIGHTSKY OK {mode} day=True duskDirection=True night=True pause=True vacuum=True moon=True flightSame=True contrast={minContrast:F2} perf=True");

                async Task CheckVacuum(string title)
                {
                    await Frames(4);
                    int draws = map.FlightSkyDrawsForTest;
                    using var next = await Capture(title);
                    Need(map.FlightSkyDrawsForTest == draws, "Se dibuja bruma en el vacío o en la Luna.");
                    map.FlightSkyUsePreviousForTest = true;
                    using var old = await Capture(null);
                    map.FlightSkyUsePreviousForTest = false;
                    Need(next.GetData().AsSpan().SequenceEqual(old.GetData()), "Cambió el fondo de vacío: " + title);
                }

                async Task<Image> Capture(string? file)
                {
                    await Frames(4);
                    using var original = tree.Root.GetTexture().GetImage();
                    Need(!original.IsEmpty() && original.GetSize() == size, "Resolución nativa incorrecta.");
                    original.Convert(Image.Format.Rgba8);
                    var copy = Image.CreateFromData(size.X, size.Y, false, Image.Format.Rgba8, original.GetData());
                    if (file is not null)
                        Need(copy.SavePng(Path.Combine(output!, mode + "-" + file + ".png")) == Error.Ok, "No se guardó " + file);
                    return copy;
                }
            }

            tree.Quit(0); return;
            FlightSimulator Flight(CelestialBody body, double relative, double altitude = 0, double time = 2700)
            {
                var sunlight = bodies.Root.SolarSystemPosition(time) - body.SolarSystemPosition(time);
                double angle = sunlight.AngleRadians + relative;
                // El radio nominal no es el suelo. Preparamos una cámara que de verdad mira sobre la superficie.
                // El contacto utiliza el ángulo positivo de la posición real;
                // el ruido del relieve no es periódico en el ángulo firmado.
                double theta = Vec2d.FromAngle(angle).AngleRadians;
                double surface = bodies.SurfaceRadiusAt(body, MathUtil.PositiveAngle(theta));
                double radius = Math.Max(body.Radius + altitude, surface + 580);
                var p = Vec2d.FromAngle(angle, radius);
                var sim = new FlightSimulator(bodies, DemoRocket.Build(), body, new OrbitalState(time, p, Vec2d.FromAngle(angle, -20)));
                sim.RigidBody.Angle = angle - Math.PI / 2;
                Need(sim.Altitude >= 579.9, "El observador del cielo está debajo de la superficie.");
                return sim;
            }
            object Snapshot() => (map.Sim.Time, map.Sim.RigidBody.Position, map.Sim.RigidBody.Velocity, map.Sim.RigidBody.Angle);
            async Task Frames(int n)
            {
                for (int i = 0; i < n; i++)
                {
                    map.QueueRedraw();
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }
            }
            async Task<double> Measure(bool previous)
            {
                map.FlightSkyUsePreviousForTest = previous;
                await Frames(16);
                var samples = new double[90];
                for (int i = 0; i < samples.Length; i++)
                {
                    long start = Stopwatch.GetTimestamp();
                    await Frames(1);
                    samples[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                }
                Array.Sort(samples);
                return samples[85];
            }
        }
        catch (Exception e) { GD.PrintErr("FLIGHTSKY FALLO " + e); tree.Quit(1); }
        finally { map?.QueueFree(); }

        static Color Sample(Image image, double x, double y) => image.GetPixel((int)(image.GetWidth() * x), (int)(image.GetHeight() * y));
        static float Luminance(Color color)
        {
            static float Linear(float c) => c <= .04045f ? c / 12.92f : MathF.Pow((c + .055f) / 1.055f, 2.4f);
            return .2126f * Linear(color.R) + .7152f * Linear(color.G) + .0722f * Linear(color.B);
        }
        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
