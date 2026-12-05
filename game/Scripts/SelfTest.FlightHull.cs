using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    private static bool StartFlightHullTints()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return false;
        try
        {
            VerifyFlightHullTints();
            GD.Print("FLIGHTHULL TINTS OK suelo=True dia=True noche=True vacio=True luna=True geometria=True pintura=True material=True");
            tree.Quit();
        }
        catch (Exception e) { GD.PrintErr("FLIGHTHULL TINTS FALLO " + e); tree.Quit(1); }
        return true;
    }

    private static void VerifyFlightHullTints()
    {
        var worlds = DefaultSolarSystem.Create();
        var earth = worlds.Require("Earth");
        var moon = worlds.Require("Moon");
        const double time = 2700;
        var rocket = DemoRocket.Build();
        var tank = rocket.Parts.First(p => p.Definition.Category == PartCategory.FuelTank);
        tank.CustomColor = new PartColor(74, 145, 171);
        var capsule = rocket.Parts.First(p => p.Definition.Category == PartCategory.Command);
        var engine = rocket.Parts.First(p => p.Definition.Category == PartCategory.Engine);
        Color baseColor = PartColors.Of(tank);
        WorldRenderer.FlightHullLight Light(CelestialBody body, double relative, double clearance)
        {
            double angle = (worlds.Root.SolarSystemPosition(time) - body.SolarSystemPosition(time)).AngleRadians + relative;
            var vertical = Vec2d.FromAngle(angle);
            double radius = worlds.SurfaceRadiusAt(body, MathUtil.PositiveAngle(vertical.AngleRadians)) + clearance;
            var flight = new FlightSimulator(worlds, rocket, body, new OrbitalState(time, vertical * radius, Vec2d.Zero));
            return WorldRenderer.ResolveFlightHullLight(flight, angle);
        }
        var daylight = Light(earth, -1.02, 18);
        var otherSide = Light(earth, 1.02, 18);
        var dark = Light(earth, Math.PI, 18);
        var right = WorldRenderer.ResolveFlightHullPalette(tank, baseColor, Vector2.Right, 30, daylight)!.Value;
        var left = WorldRenderer.ResolveFlightHullPalette(tank, baseColor, Vector2.Right, 30, otherSide)!.Value;
        var night = WorldRenderer.ResolveFlightHullPalette(tank, baseColor, Vector2.Right, 30, dark)!.Value;
        var darkMotor = WorldRenderer.ResolveFlightHullPalette(engine, baseColor, Vector2.Right, 30, daylight)!.Value;
        if (!(right.Last.G > baseColor.G && right.First.G < baseColor.G && left.First.G > baseColor.G
            && left.Last.G < baseColor.G && right.Position is > .5f and < .7f && left.Position is > .30f and < .5f
            && night.First.IsEqualApprox(night.Last) && night.First.G > baseColor.G * .93f && night.First.G < baseColor.G
            && darkMotor.Last.G - darkMotor.First.G < right.Last.G - right.First.G
            && Math.Abs(right.First.R / right.First.G - baseColor.R / baseColor.G) < .001f
            && right.Last.A == baseColor.A
            && WorldRenderer.ResolveFlightHullPalette(capsule, baseColor, Vector2.Right, 30, daylight) is null
            && WorldRenderer.ResolveFlightHullPalette(tank, baseColor, Vector2.Right, 5, daylight) is null
            && WorldRenderer.ResolveFlightHullPalette(tank, baseColor, Vector2.Right, 30, Light(earth, 0, 1.2 * earth.AtmosphereHeight)) is null
            && WorldRenderer.ResolveFlightHullPalette(tank, baseColor, Vector2.Right, 30, Light(moon, 0, 18)) is null))
            throw new InvalidOperationException("La prueba de tintas no preserva dirección, matiz, geometría o alcance.");
    }

    private static bool StartFlightHull()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return false;
        Callable.From(() => RunFlightHull(tree)).CallDeferred();
        return true;
    }

    private static async void RunFlightHull(SceneTree tree)
    {
        WorldRenderer? map = null;
        try
        {
            VerifyFlightHullTints();
            string? output = System.Environment.GetEnvironmentVariable("ORS_FLIGHT_HULL_OUT");
            Need(DisplayServer.GetName() != "headless" && Path.IsPathFullyQualified(output ?? ""), "Hace falta una ventana y salida absoluta.");
            Directory.CreateDirectory(output!);
            var bodies = DefaultSolarSystem.Create();
            var earth = bodies.Require("Earth");
            var rocket = DemoRocket.Build();
            var tank = rocket.Parts.First(p => p.Definition.Category == PartCategory.FuelTank);
            tank.CustomColor = new PartColor(74, 145, 171);
            var capsule = rocket.Parts.First(p => p.Definition.Category == PartCategory.Command);
            var engine = rocket.Parts.First(p => p.Definition.Category == PartCategory.Engine);
            double[] times = Enumerable.Range(0, 12).Select(i => 2700d + i * 365.25 / 12 * 86400).ToArray();
            FlightSimulator MakeFlight(double relative, double? altitude = null)
            {
                double time = times.First(t =>
                    MathUtil.PositiveAngle((bodies.Root.SolarSystemPosition(t) - earth.SolarSystemPosition(t)).AngleRadians + relative) is > .20 and < 2.90);
                double angle = (bodies.Root.SolarSystemPosition(time) - earth.SolarSystemPosition(time)).AngleRadians + relative;
                var vertical = Vec2d.FromAngle(angle);
                double surface = bodies.SurfaceRadiusAt(earth, MathUtil.PositiveAngle(vertical.AngleRadians));
                var sim = new FlightSimulator(bodies, rocket, earth,
                    new OrbitalState(time, vertical * (altitude.HasValue ? earth.Radius + altitude.Value : surface + 18), Vec2d.Zero));
                sim.RigidBody.Angle = angle - Math.PI / 2;
                return sim;
            }
            map = new() { Sim = MakeFlight(0), Zoom = 1.45 };
            tree.Root.AddChild(map);
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(960, 540), new Vector2I(1920, 1080) })
            {
                string mode = size.Y == 720 ? "720" : size.Y == 540 ? "960" : "1080";
                tree.Root.ContentScaleSize = size;
                tree.Root.Size = size;
                foreach (var (label, angle) in new[] { ("sol-derecha", -1.02), ("sol-izquierda", 1.02),
                    ("ocaso-derecha", -1.48), ("ocaso-izquierda", 1.48), ("noche", Math.PI) })
                {
                    map.Sim = MakeFlight(angle);
                    double stateTime = map.Sim.Time;
                    Vec2d pos = map.Sim.RigidBody.Position, velocity = map.Sim.RigidBody.Velocity;
                    double orientation = map.Sim.RigidBody.Angle, mass = map.Sim.Vessel.TotalMass;
                    using var flat = await Capture(label + "-plano", true);
                    var marks = map.PartMarks.ToDictionary(p => p.PartId, p => p.Corners.ToArray());
                    var oldTank = marks[tank.Id];
                    using var lit = await Capture(label + "-luz", false);
                    Need(map.PartMarks.All(p => marks[p.PartId].SequenceEqual(p.Corners))
                        && pos.Equals(map.Sim.RigidBody.Position) && velocity.Equals(map.Sim.RigidBody.Velocity)
                        && stateTime == map.Sim.Time && orientation == map.Sim.RigidBody.Angle && mass == map.Sim.Vessel.TotalMass,
                        "Cambió la geometría, los hitboxes o el estado del vuelo.");
                    Need(EqualRegion(flat, lit, marks[capsule.Id]), "Cambió la cápsula.");
                    var (left, right) = LateralPixels(oldTank);
                    Color a = Pixel(flat, left), b = Pixel(lit, left), c = Pixel(flat, right), d = Pixel(lit, right);
                    float leftDelta = b.G - a.G, rightDelta = d.G - c.G;
                    static float Chroma(Color color) => color.R / color.G;
                    Need(Math.Abs(Chroma(a) - Chroma(b)) < .018f && Math.Abs(Chroma(c) - Chroma(d)) < .018f,
                        "La pintura del depósito ha cambiado de matiz.");
                    var (motorLeft, motorRight) = LateralPixels(marks[engine.Id]);
                    Need((Pixel(lit, motorLeft).G + Pixel(lit, motorRight).G) / 2 > .26f,
                        "La pieza de color oscuro pierde contraste.");
                    float separation = rightDelta - leftDelta;
                    if (label == "sol-derecha") Need(separation > .027f, "El lateral derecho no responde al Sol.");
                    if (label == "sol-izquierda") Need(separation < -.027f, "El lateral izquierdo no responde al Sol.");
                    if (label == "ocaso-derecha") Need(separation > .011f && separation < .075f, "El ocaso derecho no es direccional y suave.");
                    if (label == "ocaso-izquierda") Need(separation < -.011f && separation > -.075f, "El ocaso izquierdo no es direccional y suave.");
                    if (label == "noche") Need(Math.Abs(separation) < .008f && leftDelta is < -.013f and > -.065f,
                        "La noche debe iluminar suave y simétricamente, sin apagar el casco.");
                    GD.Print($"FLIGHTHULL {mode} {label} lateral={separation:F4}");
                }
                map.Sim = MakeFlight(0, earth.AtmosphereHeight * 1.2);
                using var vacuumA = await Capture(null, true);
                using var vacuumB = await Capture(null, false);
                Need(vacuumA.GetData().AsSpan().SequenceEqual(vacuumB.GetData()), "Cambió el vacío.");
                map.Sim = MakeFlight(0);
                map.MapPlanetMotionPaused = true;
                map.MapMode = true;
                using var mapA = await Capture(null, true);
                using var mapB = await Capture(null, false);
                map.MapMode = false;
                Need(mapA.GetData().AsSpan().SequenceEqual(mapB.GetData()), "Cambió el mapa.");
                GD.Print($"FLIGHTHULL OK {mode} geometria=igual capsula=igual vacio=igual mapa=igual pintura=igual");

                async Task<Image> Capture(string? frame, bool unlit)
                {
                    map.FlightHullUnlitForTest = unlit;
                    for (int i = 0; i < 6; i++)
                    {
                        map.QueueRedraw();
                        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                    }
                    await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                    Image image = tree.Root.GetTexture().GetImage();
                    if (frame is not null) Need(image.SavePng(Path.Combine(output!, $"{mode}-{frame}.png")) == Error.Ok, "No se guardó PNG.");
                    return image;
                }
            }
            tree.Quit();
        }
        catch (Exception e) { GD.PrintErr("FLIGHTHULL FALLO " + e); tree.Quit(1); }
        finally { map?.QueueFree(); }

        static Color Pixel(Image image, Vector2 position) => image.GetPixel((int)position.X, (int)position.Y);
        static (Vector2, Vector2) LateralPixels(Vector2[] p)
        {
            Vector2 a = p[0].Lerp(p[3], .44f), b = p[1].Lerp(p[2], .44f);
            if (a.X > b.X) (a, b) = (b, a);
            return (a.Lerp(b, .14f), a.Lerp(b, .86f));
        }

        static bool EqualRegion(Image a, Image b, Vector2[] bounds)
        {
            int minX = Mathf.CeilToInt(bounds.Min(p => p.X)) + 1, maxX = Mathf.FloorToInt(bounds.Max(p => p.X)) - 1;
            int minY = Mathf.CeilToInt(bounds.Min(p => p.Y)) + 1, maxY = Mathf.FloorToInt(bounds.Max(p => p.Y)) - 1;
            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
                if (a.GetPixel(x, y) != b.GetPixel(x, y)) return false;
            return maxX > minX && maxY > minY;
        }
        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
