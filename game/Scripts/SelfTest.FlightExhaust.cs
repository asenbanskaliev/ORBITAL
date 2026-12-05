using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    private static async void StartFlightExhaustAudit()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        try
        {
            if (DisplayServer.GetName() == "headless") throw new InvalidOperationException("Hace falta una ventana real.");
            string folder = System.Environment.GetEnvironmentVariable("ORS_FX_EVIDENCE")
                ?? throw new InvalidOperationException("Falta la carpeta de evidencias.");
            bool large = System.Environment.GetEnvironmentVariable("ORS_FX_LARGE") == "1";
            string locale = large ? "en" : "es";
            Localization.SetLanguage(large ? Language.English : Language.Spanish);
            var size = large ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            tree.Root.ContentScaleSize = tree.Root.Size = size;
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var system = DefaultSolarSystem.Create();
            var earth = system.Require("Earth");
            var orbit = ConicOrbit.Circular(earth.Radius + 200_000, earth.Mass, 0).Origin;
            var renderer = new WorldRenderer { Zoom = 15_000, UseLaunchPlume = false };
            tree.Root.AddChild(renderer);

            foreach (bool compact in new[] { false, true })
            {
                var vessel = new Vessel("Banco civil");
                vessel.AddPart(PartCatalog.Require("engine_hawk"), -1, 0);
                vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 2);
                if (compact)
                {
                    vessel.AddPart(PartCatalog.Require("decoupler_2x1"), -1, 6);
                    vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 7);
                    foreach (int x in new[] { -2, 1 })
                    {
                        vessel.AddPart(PartCatalog.Require("engine_kolibri"), x, 0);
                        vessel.AddPart(PartCatalog.Require("tank_1x2"), x, 1);
                        vessel.AddPart(PartCatalog.Require("tank_1x2"), x, 3);
                    }
                }
                vessel.AddPart(PartCatalog.Require("capsule_small"), -1, compact ? 11 : 6);
                Need(vessel.Validate().IsValid, "Montaje inválido.");
                var sim = new FlightSimulator(system, vessel, earth, orbit) { Throttle = .35, };
                sim.RigidBody.Angle = Math.PI / -2;
                renderer.Sim = sim;

                string label = compact ? "compacto" : "motor-unico";
                vessel.SetEngines(false);
                Need(Count(sim) == 0, "Motor activo antes de encender.");
                double originalMass = vessel.TotalMass;
                using Image off = await Capture(label + "-apagado");
                vessel.SetEngines(true);
                int active = compact ? 3 : 1;
                Need(Count(sim) == active, "No se ven todos los motores encendidos.");
                using Image on = await Capture(label + "-encendido");
                int changed = Difference(off, on);
                Need(changed > 100 && changed < 60000,
                    $"El penacho no apareció o se salió del presupuesto: {label}, canales={changed}, límite=60000.");
                var pausedPixels = (await Capture(label + "-pausa"));
                using (pausedPixels)
                    Need(Difference(on, pausedPixels) == 0, "El dibujo cambia sin avance de reloj.");
                renderer.UseLegacyFlightExhaust = true;
                using Image old = await Capture(label + "-anterior-35");
                renderer.UseLegacyFlightExhaust = false;
                int lowReach = AffectedRows(off, on);
                Need(lowReach > AffectedRows(off, old) + 8, "Sigue pareciendo un punto a potencia parcial.");
                sim.Throttle = 1;
                renderer.UseLegacyFlightExhaust = true;
                using Image oldHigh = await Capture(label + "-anterior-100");
                renderer.UseLegacyFlightExhaust = false;
                using Image high = await Capture(label + "-100");
                int highReach = AffectedRows(off, high);
                int formerHighReach = AffectedRows(off, oldHigh);
                Need(highReach > lowReach + 12 && highReach > formerHighReach + 12,
                    $"No se lee el aumento de empuje a máxima potencia: 35%={lowReach}, 100%={highReach}, anterior={formerHighReach}.");
                GD.Print($"ESCAPELEGIBLE {label} filas35={lowReach} filas100={highReach} pausa=True");
                if (compact)
                {
                    int splitLow = ThreeDistinctJetsRows(off, on);
                    int splitHigh = ThreeDistinctJetsRows(off, high);
                    Need(splitLow >= 8 && splitHigh >= 8,
                        $"No se distinguen tres chorros: filas al 35%={splitLow}, al 100%={splitHigh}.");
                    GD.Print($"ESCAPELEGIBLE tresChorros=True filas35={splitLow} filas100={splitHigh}");
                    sim.RigidBody.Angle = -.86;
                    using Image turning = await Capture(label + "-girado");
                    sim.Throttle = 0;
                    using Image turningOff = await Capture(label + "-girado-sin-empuje");
                    Need(Difference(turning, turningOff) > 200 && Count(sim) == 0,
                        "Falta el escape al girar o no desaparece al cortar.");
                    sim.Throttle = 1;
                    sim.RigidBody.Angle = Math.PI / -2;

                    const double groundAngle = .62;
                    var point = Vec2d.FromAngle(groundAngle,
                        earth.Radius + system.TerrainHeightAt(earth, groundAngle) + 850);
                    var airSim = new FlightSimulator(system, vessel, earth,
                        new OrbitalState(0, point, CoRotation.VelocityAt(earth, point))) { Throttle = 1 };
                    airSim.RigidBody.Angle = groundAngle - Math.PI / 2;
                    renderer.Sim = airSim;
                    double zoom = renderer.Zoom;
                    renderer.Zoom = (airSim.Altitude + 14) / 14 * 1.65;
                    Need(airSim.AirDensity > 0 && sim.AirDensity == 0 && Count(airSim) == active, "Falta el caso con aire.");
                    renderer.UseLegacyFlightExhaust = true;
                    using Image oldAir = await Capture(label + "-tierra-anterior-100");
                    renderer.UseLegacyFlightExhaust = false;
                    using Image newAir = await Capture(label + "-tierra-100");
                    airSim.Throttle = 0;
                    using Image offAir = await Capture(label + "-tierra-sin-empuje");
                    Need(Difference(oldAir, newAir) > 200
                        && AffectedRows(offAir, newAir) > AffectedRows(offAir, oldAir) + 10,
                        "El perfil en la atmósfera de juego no gana claridad.");
                    var pad = CreateNearSurface(earth, 2.0);
                    Need(pad.AirDensity > 0 && pad.Altitude > 0 && pad.Altitude < 34, "Falta el caso terrestre próximo al suelo.");
                    renderer.ShowGroundExhaustVapor = false;
                    using Image padDry = await Capture(label + "-superficie-sin-vapor");
                    renderer.ShowGroundExhaustVapor = true;
                    using Image padWet = await Capture(label + "-superficie-con-vapor");
                    using Image padStill = await Capture(label + "-superficie-en-pausa");
                    int groundDiff = Difference(padDry, padWet);
                    Need(groundDiff > 350 && groundDiff < size.X * 120 && Difference(padWet, padStill) == 0,
                        "Falta la nube local, es excesiva o no respeta la pausa.");
                    var padLater = CreateNearSurface(earth, 2.38);
                    using Image padMotion = await Capture(label + "-superficie-movimiento");
                    Need(Difference(padWet, padMotion) > 400, "El vapor no tiene movimiento visual.");
                    padLater.Throttle = 0;
                    using Image padCut = await Capture(label + "-superficie-tras-corte");
                    renderer.ShowGroundExhaustVapor = false;
                    using Image padCutControl = await Capture(label + "-superficie-tras-corte-control");
                    int residual = Difference(padCut, padCutControl);
                    Need(Count(padLater) == 0 && residual > 350,
                        "Al cortar debe desaparecer la llama, pero no todo el vapor de golpe.");
                    renderer.ShowGroundExhaustVapor = true;
                    for (int step = 0; step < 8; step++) padLater.AdvancePhysics(.25);
                    using Image padCleared = await Capture(label + "-superficie-disipada");
                    renderer.ShowGroundExhaustVapor = false;
                    using Image padClearedControl = await Capture(label + "-superficie-disipada-control");
                    Need(Difference(padCleared, padClearedControl) == 0,
                        "Quedó vapor pasado su tiempo de disipación.");

                    var moon = CreateNearSurface(system.Require("Moon"), 2.0);
                    Need(moon.AirDensity == 0 && Count(moon) == active, "Falta el caso lunar en vacío con motor.");
                    using Image moonDry = await Capture(label + "-luna-control");
                    renderer.ShowGroundExhaustVapor = true;
                    using Image moonWet = await Capture(label + "-luna-sin-vapor");
                    Need(Difference(moonDry, moonWet) == 0, "El vapor de plataforma apareció en vacío.");
                    GD.Print($"ESCAPELEGIBLE vapor={groundDiff} residual={residual} lunaSinVapor=True pausa=True disipacion=True");

                    await AuditLaunchPlume();
                    renderer.Zoom = zoom;
                    renderer.Sim = sim;
                    GD.Print("ESCAPELEGIBLE tierra=True orbita=True giro=True");

                    async Task AuditLaunchPlume()
                    {
                        double dryAngle = Enumerable.Range(0, 360)
                            .Select(i => i * Math.Tau / 360)
                            .First(angle => !system.IsWaterAt(earth, angle));
                        var padPosition = Vec2d.FromAngle(dryAngle,
                            system.SurfaceRadiusAt(earth, dryAngle) + 10);
                        var launch = new FlightSimulator(system, vessel, earth,
                            new OrbitalState(20, padPosition, CoRotation.VelocityAt(earth, padPosition)))
                        { Throttle = 1 };
                        launch.RigidBody.Angle = dryAngle - Math.PI / 2;
                        renderer.Sim = launch;
                        renderer.Zoom = .72;
                        renderer.ShowGroundExhaustVapor = true;
                        using Image previous = await Capture("despegue-anterior");
                        renderer.UseLaunchPlume = true;
                        using Image launchOn = await Capture("despegue-columna-y-suelo");
                        using Image launchPause = await Capture("despegue-en-pausa");
                        int alternative = Difference(previous, launchOn);
                        Need(alternative is > 500 and < 150000 && Difference(launchOn, launchPause) == 0,
                            $"La nube nueva no es local o no conserva pausa: {alternative}.");
                        Vec2d initialAnchor = renderer.LaunchPlumeAnchor;
                        double startingAltitude = launch.Altitude;
                        for (int step = 0; step < 12; step++)
                        {
                            launch.AdvancePhysics(.125);
                            renderer.QueueRedraw();
                            await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                        }
                        using Image climbed = await Capture("despegue-ascenso-y-estela");
                        double gained = launch.Altitude - startingAltitude;
                        int samples = renderer.LaunchPlumeSamples;
                        Need(gained > .25 && samples is >= 4 and <= 8
                            && (renderer.LaunchPlumeAnchor - initialAnchor).Magnitude < 1e-8,
                            $"No subió la nave con una estela de muestras y un ancla fija: {gained}, {samples}.");
                        launch.Throttle = 0;
                        using Image cooled = await Capture("despegue-corte-nube-gris");
                        renderer.ShowGroundExhaustVapor = false;
                        using Image clearControl = await Capture("despegue-corte-control");
                        int retained = Difference(clearControl, cooled);
                        Need(Count(launch) == 0 && retained > 500,
                            "El motor no cortó o el humo se apagó de golpe.");
                        renderer.ShowGroundExhaustVapor = true;
                        for (int step = 0; step < 14; step++) launch.AdvancePhysics(.25);
                        using Image cleared = await Capture("despegue-disipado");
                        renderer.ShowGroundExhaustVapor = false;
                        using Image clearedControl = await Capture("despegue-disipado-control");
                        Need(Difference(cleared, clearedControl) == 0, "La nube no se disipó.");
                        renderer.Sim = sim;
                        renderer.Zoom = zoom;
                        using Image vacuumControl = await Capture("despegue-vacio-control");
                        renderer.ShowGroundExhaustVapor = true;
                        using Image vacuum = await Capture("despegue-vacio-sin-nube");
                        Need(Difference(vacuumControl, vacuum) == 0, "La variante dibujó humo en órbita.");
                        renderer.UseLaunchPlume = false;
                        GD.Print(FormattableString.Invariant(
                            $"DESPEGUEVISUAL OK alturaGanada={gained:F3} muestras={samples} variante={alternative} residual={retained} sueloFijo=True pausa=True vacio=True"));
                    }

                    FlightSimulator CreateNearSurface(CelestialBody body, double time)
                    {
                        Vec2d p = Vec2d.FromAngle(groundAngle,
                            system.SurfaceRadiusAt(body, groundAngle) + 12);
                        var scene = new FlightSimulator(system, vessel, body,
                            new OrbitalState(time, p, CoRotation.VelocityAt(body, p))) { Throttle = 1 };
                        scene.RigidBody.Angle = groundAngle - Math.PI / 2;
                        renderer.Sim = scene;
                        renderer.Zoom = .82;
                        return scene;
                    }
                }
                sim.Throttle = 0;
                Need(Count(sim) == 0, "La llama líquida no debe quedar con acelerador cero.");
                using Image zero = await Capture(label + "-acelerador-cero");
                Need(Difference(off, zero) == 0, "El efecto no desapareció al cortar empuje.");
                sim.Throttle = .35;
                double before = vessel.FuelMass;
                sim.AdvancePhysics(.25);
                Need(vessel.FuelMass < before, "No hubo consumo con el motor encendido.");

                vessel.SetEngines(false);
                Need(Count(sim) == 0, "Llama residual tras apagar el motor.");
                Need(vessel.TotalMass < originalMass, "No se redujo la masa tras consumir combustible.");
                GD.Print($"EFECTOSVUELO {label} OK motores={active} canales={changed}");
            }

            GD.Print($"EFECTOSVUELO OK size={size.X}x{size.Y} lang={locale}");
            tree.Quit(0);

            async Task<Image> Capture(string name)
            {
                renderer.QueueRedraw();
                await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                Image image = tree.Root.GetTexture().GetImage();
                Need(image.GetSize() == size, "La captura no tiene el tamaño esperado.");
                Need(image.SavePng(Path.Combine(folder, name + ".png")) == Error.Ok, "No se pudo conservar la captura.");
                return image;
            }

            static int Count(FlightSimulator sim) => sim.Vessel.Parts.Count(p =>
                WorldRenderer.VisiblePower(sim, p, sim.Vessel.HasReachableFuel) > 0);
            static int AffectedRows(Image off, Image on)
            {
                byte[] original = off.GetData(), actual = on.GetData();
                int width = off.GetWidth(), height = off.GetHeight();
                int channels = original.Length / (width * height);
                int covered = 0;
                for (int y = 0; y < height; y++)
                {
                    int distinct = 0;
                    for (int x = width / 4; x < width * 3 / 4; x++)
                    {
                        int pixel = (y * width + x) * channels;
                        if (Math.Abs(original[pixel] - actual[pixel]) + Math.Abs(original[pixel + 1] - actual[pixel + 1])
                            + Math.Abs(original[pixel + 2] - actual[pixel + 2]) >= 49 && ++distinct >= 3)
                        { covered++; break; }
                    }
                }
                return covered;
            }
            static int ThreeDistinctJetsRows(Image off, Image on)
            {
                byte[] left = off.GetData(), right = on.GetData();
                int width = off.GetWidth(), height = off.GetHeight();
                int channels = left.Length / (width * height), rows = 0;
                for (int y = height / 3; y < height; y++)
                {
                    int run = 0, brightBands = 0;
                    for (int x = width / 4; x < width * 3 / 4; x++)
                    {
                        int p = (y * width + x) * channels;
                        bool bright = right[p] + right[p + 1] + right[p + 2]
                            - left[p] - left[p + 1] - left[p + 2] >= 75;
                        if (bright && ++run == 3) brightBands++;
                        if (!bright) run = 0;
                    }
                    if (brightBands == 3) rows++;
                }
                return rows;
            }
            static int Difference(Image a, Image b)
            {
                byte[] left = a.GetData();
                byte[] right = b.GetData();
                Need(left.Length == right.Length && a.GetFormat() == b.GetFormat(), "Formato de fotograma distinto.");
                return left.Where((value, i) => value != right[i]).Count();
            }

            static void Need(bool condition, string message)
            {
                if (!condition) throw new InvalidOperationException(message);
            }

        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            tree.Quit(1);
        }
    }
}
