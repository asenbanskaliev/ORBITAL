using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.World;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    // Sólo para la segunda captura del banco: mismo cohete y navegación real,
    // en tierra firme bajo el Sol real del juego. No se toca el arranque usual.
    private OrbitalState SunlitLaunchAuditState(CelestialBody earth)
    {
        var sun = earth.Parent ?? throw new InvalidOperationException("La Tierra de prueba no tiene Sol.");
        double sunAngle = (sun.SolarSystemPosition(0) - earth.SolarSystemPosition(0)).AngleRadians;
        double bestScore = double.NegativeInfinity, bestAngle = 0;
        for (int i = 0; i < 720; ++i)
        {
            double angle = i * Math.Tau / 720;
            const double tangentProbe = .00008;
            if (_system.IsWaterAt(earth, angle)
                || _system.IsWaterAt(earth, angle - tangentProbe) || _system.IsWaterAt(earth, angle + tangentProbe))
                continue;
            double localSun = Math.Cos(sunAngle - angle);
            if (localSun < .65) continue;
            double variation = Math.Abs(_system.TerrainHeightAt(earth, angle - tangentProbe)
                - _system.TerrainHeightAt(earth, angle + tangentProbe));
            double score = localSun - .5 * variation;
            if (score <= bestScore) continue;
            bestScore = score;
            bestAngle = angle;
        }
        if (!double.IsFinite(bestScore))
            throw new InvalidOperationException("No se encontró una plataforma terrestre a plena luz.");
        var position = Vec2d.FromAngle(bestAngle, earth.Radius + _system.TerrainHeightAt(earth, bestAngle) + .5);
        GD.Print(FormattableString.Invariant(
            $"DESPEGUE SOL sitio=prueba angulo={bestAngle:F4} proyeccion={Math.Cos(sunAngle - bestAngle):F3}"));
        return new OrbitalState(0, position, CoRotation.VelocityAt(earth, position));
    }

    private async void RunFlightCockpitTest()
    {
        var tree = GetTree();
        int result = 0;
        try
        {
            string mode = System.Environment.GetEnvironmentVariable("ORS_FLIGHT_COCKPIT_MODE") ?? "720-es";
            string? directory = System.Environment.GetEnvironmentVariable("ORS_FLIGHT_COCKPIT_CAPTURES");
            bool sceneAudit = System.Environment.GetEnvironmentVariable("ORS_LAUNCH_SCENE_AUDIT") == "1";
            bool en = mode == "1080-en";
            var size = mode switch { "1080-en" => new Vector2I(1920, 1080), "960-es" => new Vector2I(960, 540), _ => new Vector2I(1280, 720) };
            Localization.SetLanguage(en ? Language.English : Language.Spanish);
            tree.Root.ContentScaleSize = size;
            tree.Root.Size = size;
            tree.Root.GrabFocus();
            _vessel.SetEngines(false);
            _throttle = 0;
            await Frames(45);
            Require(_sim.Mode == FlightMode.Landed && !_renderer.MapMode, $"inicio sin contacto: {_sim.Mode}");
            var reads = Find<Control>("FlightReadings");
            var clock = Find<Control>("FlightClockPanel");
            var pilot = Find<Control>("FlightPilot");
            var left = Find<Button>("FlightPilotLeft");
            var more = Find<Button>("FlightPilotMore");
            var motor = Find<Button>("FlightPilotMotor");
            var info = Find<Control>("FlightReadoutInfo");
            var help = Find<Button>("FlightKeys");
            var data = Find<Button>("FlightData");
            var detail = Find<Button>("FlightGroupDetail");
            var view = GetViewport().GetVisibleRect();
            Require(tree.Root.Size == size && _hud.FlightLegacyHidden && !info.Visible, "tamaño o HUD plegado incorrectos");
            Require(new[] { reads, clock, pilot }.All(x => x.IsVisibleInTree() && view.Encloses(x.GetGlobalRect()) && !x.GetGlobalRect().HasPoint(view.GetCenter())), "cabina fuera de vista o sobre la nave");
            Require(!reads.GetGlobalRect().Intersects(clock.GetGlobalRect()) && !clock.GetGlobalRect().Intersects(pilot.GetGlobalRect()), "reloj solapado");
            if (sceneAudit)
            {
                Require(_renderer.LaunchSiteVisible && _renderer.UseLaunchEnvironmentDetail,
                    "la cabina de vuelo no muestra la plataforma y el suelo combinados");
                var position = _sim.RigidBody.Position;
                var world = _sim.World;
                var earth = _sim.CurrentBody;
                var seam = WorldRenderer.SampleRenderedFlightSurface(world, earth, 0, .002, 5);
                Require(seam.Angles.Zip(seam.GroundRadius).All(sample => Math.Abs(sample.Second
                    - (earth.Radius + world.TerrainHeightAt(earth, MathUtil.PositiveAngle(sample.First)))) < 1e-8),
                    "el horizonte de vuelo consultó el lado opuesto de la costura");
                double longitude = MathUtil.PositiveAngle(position.AngleRadians);
                var signedProfile = WorldRenderer.SampleRenderedFlightSurface(world, earth, position.AngleRadians, .002, 5);
                var canonicalProfile = WorldRenderer.SampleRenderedFlightSurface(world, earth, longitude, .002, 5);
                Require(signedProfile.GroundRadius.SequenceEqual(canonicalProfile.GroundRadius), "la forma del terreno dependió del signo de longitud");
                GD.Print($"DESPEGUE MERIDIANO OK costura=True hemisferioFirmado={position.AngleRadians < 0}");
                var sky = WorldRenderer.ResolveFlightSky(_sim.CurrentBody, position, _sim.AltitudeAboveSeaLevel, _sim.Time);
                var light = WorldRenderer.LaunchSiteSun(_sim, position.AngleRadians);
                bool sunlit = OS.GetEnvironment("ORS_LAUNCH_DAY_FIXTURE") == "1";
                Require(Math.Abs(sky.SunSide - light.Y) < .00001
                    && (sunlit ? (sky.Day > .9f && light.X > .65) : (sky.Day < .05f && light.X < 0))
                    && _renderer.FlightSkyDrawsForTest > 0 && _renderer.FlightCloudDrawsForTest > 0
                    && _renderer.FlightCloudTexturesForTest == 2,
                    "cielo, nubes y rampa no comparten luz solar en el arranque terrestre");
                GD.Print(FormattableString.Invariant(
                    $"DESPEGUE LUZ OK cieloRampa=True capas=2 luz={(sunlit ? "dia" : "noche")} vertical={light.X:F3} lateral={light.Y:F3}"));
                var safeFrame = view.Grow(-2);
                var activeMarks = _renderer.PartMarks;
                Require(activeMarks.Count == _vessel.Parts.Count(part => part.Attached)
                    && activeMarks.All(mark => mark.Corners.All(safeFrame.HasPoint)),
                    "el encuadre normal cortó el morro o parte de la nave antes del despegue");
                GD.Print($"DESPEGUE ENCUADRE OK {mode} cascoCompleto=True zoomNormal={_renderer.Zoom == 1}");
                var initialWarning = Find<Label>("FlightPriority");
                string initialDamage = Hud.DamageMark(_vessel).Trim();
                Require(initialDamage.Length == 0 || (initialWarning.IsVisibleInTree() && initialWarning.Text.Contains(initialDamage)),
                    "el aviso real del primer contacto desapareció de la cabina plegada");
                GD.Print(FormattableString.Invariant(
                    $"DESPEGUE INTEGRADO escena=Main rampa=True HUDPlegado=True integridadInicial={_vessel.Parts.Min(p => p.Integrity):F3} aviso={initialDamage.Length > 0}"));
            }
            await Capture("cerrado");
            await Click(help);
            Require(info.IsVisibleInTree() && !detail.IsVisibleInTree(), "ayuda no se abrió de forma independiente");
            Require(!info.GetGlobalRect().Intersects(pilot.GetGlobalRect()), "ayuda tapó el mando de vuelo");
            await Capture("ayuda");
            await Click(help);
            await Click(data);
            await Click(detail);
            Require(info.IsVisibleInTree() && detail.ButtonPressed, "datos completos no accesibles por ratón");
            Require(!info.GetGlobalRect().Intersects(pilot.GetGlobalRect()), "datos taparon el mando de vuelo");
            await Capture("datos");
            await Click(data);
            Require(!info.IsVisibleInTree(), "datos no se cerraron");

            await Down(motor, altered: true);
            await Up(motor, altered: true);
            await Down(motor, doubleClick: true);
            await Up(motor);
            await Down(motor, index: MouseButton.Right);
            await Up(motor, index: MouseButton.Right);
            await Down(motor);
            await Up(motor, altered: true);
            await Down(motor);
            var outside = view.GetCenter() + new Vector2(70, 50);
            await Move(outside);
            Send(outside, false);
            await Frames();
            Require(_sim.Mode == FlightMode.Landed && !On(), "un gesto inválido despegó o encendió");
            await Down(more);
            await Frames(85);
            await Up(more);
            Require(_throttle >= .9 && _sim.Mode == FlightMode.Landed && !On() && Warp.Index == 0, "preselección de acelerador acoplada a motor o reloj");
            double launchHeight = _sim.Altitude;
            double initialFuel = _vessel.FuelMass;
            await Click(motor);
            await Frames(10);
            Require(_sim.Mode == FlightMode.Physics && On() && _sim.Altitude > launchHeight && _vessel.FuelMass < initialFuel, "no hubo despegue, ascenso y consumo reales");
            Require(_vessel.Parts.All(p => p.StageIndex <= _vessel.ActiveStageIndex || !p.EngineOn), "encendió etapa futura");
            await Capture("despegue");
            if (sceneAudit)
            {
                await Frames(21);
                Require(_renderer.LaunchSiteVisible && _renderer.LaunchPlumeSamples > 1
                    && _sim.Altitude > launchHeight && _sim.MotorFuelRate > 0 && !info.Visible,
                    "el ascenso no reunió plataforma, estela, consumo y HUD plegado");
                await Capture("ascenso");
            }
            await Down(left);
            await Frames(5);
            Require(_sim.TurnAxis > 0, "el giro por ratón no llegó a la nave");
            tree.Root.EmitSignal(Window.SignalName.FocusExited);
            await Frames();
            Require(_sim.TurnAxis == 0, "perder foco no canceló el giro");
            await Up(left);
            tree.Root.EmitSignal(Window.SignalName.FocusEntered);
            await Frames();
            Require(_sim.TurnAxis == 0, "recuperar foco reactivó un gesto anterior");
            await Down(left);
            await Move(outside);
            Send(outside, false);
            await Frames();
            Require(_sim.TurnAxis == 0, "soltar fuera no canceló el giro");
            await Down(left);
            await KeyPress(Key.Escape);
            Require(_paused && _sim.TurnAxis == 0 && !pilot.IsVisibleInTree(), "pausa no bloqueó cabina y giro");
            await Up(left);
            await KeyPress(Key.Escape);
            Require(!_paused && _sim.TurnAxis == 0 && pilot.IsVisibleInTree(), "reanudar restauró una orden vieja");
            await Down(left);
            await KeyPress(FixedKey(KeyBindings.Fixed.Map));
            Require(_renderer.MapMode && _sim.TurnAxis == 0 && !pilot.IsVisibleInTree(), "el mapa no aisló el mando de vuelo");
            await Up(left);
            await KeyPress(FixedKey(KeyBindings.Fixed.Map));
            Require(!_renderer.MapMode && _sim.TurnAxis == 0, "el retorno de mapa reactivó el giro");
            await Click(motor);
            Require(!On(), "el corte explícito por ratón no apagó el motor");
            if (sceneAudit)
            {
                Require(_sim.MotorFuelRate == 0 && _renderer.LaunchPlumeSamples > 0 && !info.Visible,
                    "el corte no dejó consumo cero, estela residual y HUD plegado");
                await Capture("corte");
                GD.Print($"DESPEGUE INTEGRADO OK {mode} rampa=True humo=True corte=True HUDPlegado=True");
            }
            double retained = _throttle;
            var clockMore = Find<Button>("FlightClockMore");
            Require(!clockMore.Disabled, "el reloj no ofreció un paso físico");
            await Click(clockMore);
            Require(Warp.Index > 0 && _throttle == retained && !On(), "el reloj alteró el acelerador o motor");
            await Click(Find<Button>("FlightClock"));
            Require(Warp.Index == 0 && _throttle == retained && !On(), "tiempo real alteró el acelerador o motor");
            var damaged = _vessel.Parts.First(p => p.Attached);
            damaged.Integrity = .5; // escenario de presentación, no prueba de impacto
            await Frames();
            var warning = Find<Label>("FlightPriority");
            Require(warning.IsVisibleInTree() && warning.Text.Contains("50"), "el estado plegado escondió daño crítico");
            await Capture("alerta");
            GD.Print($"CABINA VUELO PASS {mode} ventana={size.X}x{size.Y} mouse=real foco=señal despegue=real reloj=independiente");

            bool On() => _vessel.Parts.Any(p => p.Attached && p.IsEngine && p.EngineOn);
            T Find<T>(string name) where T : Node => _hud.FindChild(name, true, false) as T
                ?? throw new InvalidOperationException($"falta {name}");
            async Task Frames(int count = 4)
            {
                for (int i = 0; i < count; ++i) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            async Task KeyPress(Key key)
            {
                foreach (bool pressed in new[] { true, false })
                {
                    Input.ParseInputEvent(new InputEventKey { Keycode = key, Pressed = pressed });
                    Input.FlushBufferedEvents();
                    await Frames();
                }
            }
            async Task Move(Vector2 local)
            {
                var point = GetViewport().GetFinalTransform() * local;
                Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                Input.FlushBufferedEvents();
                await Frames(2);
            }
            void Send(Vector2 local, bool pressed, bool altered = false, bool doubleClick = false, MouseButton index = MouseButton.Left)
            {
                var point = GetViewport().GetFinalTransform() * local;
                Input.ParseInputEvent(new InputEventMouseButton { Position = point, GlobalPosition = point, Pressed = pressed,
                    ButtonIndex = index, ShiftPressed = altered, DoubleClick = doubleClick });
                Input.FlushBufferedEvents();
            }
            async Task Down(Control button, bool altered = false, bool doubleClick = false, MouseButton index = MouseButton.Left)
            {
                var local = button.GetGlobalRect().GetCenter();
                await Move(local);
                Send(local, true, altered, doubleClick, index);
                await Frames();
            }
            async Task Up(Control button, bool altered = false, MouseButton index = MouseButton.Left)
            {
                Send(button.GetGlobalRect().GetCenter(), false, altered, index: index);
                await Frames();
            }
            async Task Click(Control button) { await Down(button); await Up(button); }
            async Task Capture(string name)
            {
                if (string.IsNullOrEmpty(directory)) return;
                await Frames();
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                var shot = tree.Root.GetTexture().GetImage();
                Require(shot is not null && shot.GetSize() == size && shot.SavePng(Path.Combine(directory, $"{mode}-{name}.png")) == Error.Ok,
                    $"captura nativa inválida: {name}");
            }
            static void Require(bool good, string description)
            {
                if (!good) throw new InvalidOperationException(description);
            }
        }
        catch (Exception ex)
        {
            GD.PushError($"CABINA VUELO FAIL {ex.Message}");
            result = 1;
        }
        SetProcess(false);
        foreach (var audio in GetChildren().OfType<AudioSystem>())
            foreach (var player in audio.GetChildren().OfType<AudioStreamPlayer>()) { player.Stop(); player.Stream = null; }
        ulong deadline = Time.GetTicksMsec() + 100;
        while (Time.GetTicksMsec() < deadline) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        tree.Quit(result);
    }
}
