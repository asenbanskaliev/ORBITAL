using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.Settings;

namespace Ors.Game;

// Escenario de QA: plano preparado, no trayectoria preparada. El reloj
// y los mandos del vuelo siempre los ejecuta Main, ni se restaura ni se teleporta.
public partial class RecoveryMapRouteAudit : Node
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    public override void _Ready() => CallDeferred(nameof(Run));

    private async void Run()
    {
        SceneTree tree = GetTree();
        var keeper = new Node { Name = "RecoveryMapRouteKeeper" };
        tree.Root.AddChild(keeper);
        try
        {
            string outDir = System.Environment.GetEnvironmentVariable("ORS_RECOVERY_MAP_OUT")
                ?? throw new InvalidOperationException("Indique una carpeta temporal vacía.");
            bool native = DisplayServer.GetName() != "headless";
            Need(Path.IsPathFullyQualified(outDir) && Directory.Exists(outDir)
                && !Directory.EnumerateFileSystemEntries(outDir).Any(), "Se exige carpeta nueva para la evidencia.");
            Need(native || System.Environment.GetEnvironmentVariable("ORS_RECOVERY_MAP_HEADLESS") == "1",
                "Se exige ventana real, salvo diagnóstico expresamente sin capturas.");
            string player = Path.Combine(outDir, "perfil");
            Directory.CreateDirectory(player);
            GameFlow.UseUserDataDir(player);
            Need(tree.ChangeSceneToFile("res://Scenes/Editor.tscn") == Error.Ok, "No abre el editor.");
            await keeper.ToSignal(tree, SceneTree.SignalName.SceneChanged);
            var editor = tree.CurrentScene as Editor ?? throw new InvalidOperationException("Editor incorrecto.");
            var design = new Vessel("Banco civil de recuperación");
            var motor = design.AddPart(PartCatalog.Require("engine_hawk"), 0, -2);
            design.AddPart(PartCatalog.Require("tank_2x4"), 0, 0);
            var capsule = design.AddPart(PartCatalog.Require("capsule_small"), 0, 4);
            var module = design.AddPart(PartCatalog.Require(CentralRecoveryModule.Id), 0, 6);
            Need(design.Validate().IsValid, "El plano preparado no es válido.");
            var career = (CareerState)Field(editor, "_career");
            foreach (var piece in design.Parts)
                if (!CareerRules.IsUnlocked(career, piece.Definition.Id))
                    career.UnlockedParts.Add(piece.Definition.Id);
            typeof(Editor).GetField("_vessel", Private)!.SetValue(editor, design);
            Method(editor, "Launch").Invoke(editor, null);
            Need(ReferenceEquals(GameFlow.PendingVessel, design),
                $"El editor no autorizó el vuelo: {Field(editor, "_notice")}");
            await keeper.ToSignal(tree, SceneTree.SignalName.SceneChanged);
            var main = tree.CurrentScene as Main ?? throw new InvalidOperationException("No abrió Main.");
            var flight = (FlightSimulator)Field(main, "_sim");
            var renderer = (WorldRenderer)Field(main, "_renderer");
            var targetSize = new Vector2I(1280, 720);
            if (native)
            {
                // Pedir la resolución en el proceso no garantiza el tamaño
                // efectivo después de cambiar de escena en el runner.
                tree.Root.Mode = Window.ModeEnum.Windowed;
                tree.Root.ContentScaleSize = targetSize;
                tree.Root.Size = targetSize;
                await Frames(8);
                GD.Print($"RECUPERACIONMAPA ventana solicitada={targetSize} real={tree.Root.Size}");
            }
            Need(ReferenceEquals(flight.Vessel, design) && flight.CurrentBody.CodeName == "Earth"
                && !flight.World.IsWaterAt(flight.CurrentBody, flight.RigidBody.Position.AngleRadians),
                "No es el diseño inicial en tierra.");
            await Frames(60);
            Need(flight.Mode == FlightMode.Landed && !motor.EngineOn, "No se alcanzó la plataforma inicial.");
            double fuel = design.FuelMass;
            double start = flight.Time;
            KeyState(Key.W, true);
            await Frames(85);
            KeyState(Key.W, false);
            Tap(KeyMap.KeyFor(KeyAction.Launch));

            bool left = false, right = false, lowering = false, partial = false, complete = false, map = false;
            double max = 0;
            for (int i = 0; i < 22_000 && flight.Mode == FlightMode.Physics; i++)
            {
                double time = flight.Time - start;
                max = Math.Max(max, flight.Altitude);
                double heading = flight.RigidBody.Position.AngleRadians - Math.PI / 2;
                double desired = time < 1 ? heading : heading - .55;
                double order = 2 * MathUtil.NormalizeAngle(desired - flight.RigidBody.Angle)
                    - 1.6 * flight.RigidBody.AngularVelocity;
                SetTurn(order > .025, order < -.025);
                if (time >= 15.4 && !lowering)
                {
                    lowering = true;
                    KeyState(Key.S, true);
                }
                if (!module.ParachuteDeployed && flight.Altitude is > 520 and < 1600
                    && flight.VerticalSpeed < -4 && ParachuteRules.CanDeploy(flight).CanDeploy)
                    Tap(KeyMap.KeyFor(KeyAction.Parachute));
                partial |= module.ParachuteDeployed && ParachuteRules.PhaseOf(flight) == ParachutePhase.Partial;
                complete |= module.ParachuteDeployed && ParachuteRules.PhaseOf(flight) == ParachutePhase.Full;
                if (complete && !map && flight.Altitude < 42)
                {
                    Need(flight.World.IsWaterAt(flight.CurrentBody, flight.RigidBody.Position.AngleRadians),
                        "La trayectoria no llegó por encima del mar.");
                    await Capture("01-vuelo-antes-del-mapa");
                    Tap(Key.M);
                    map = true;
                    Need(renderer.MapMode, "M no abrió el mapa del juego.");
                    await Capture("02-mapa-antes-del-contacto");
                }
                Need(ReferenceEquals(Field(main, "_sim"), flight) && ReferenceEquals(tree.CurrentScene, main),
                    "El vuelo fue sustituido.");
                await Frames(1);
            }
            SetTurn(false, false);
            KeyState(Key.S, false);
            GD.Print(FormattableString.Invariant(
                $"RECUPERACIONMAPA ruta t={flight.Time - start:F3} altFinal={flight.Altitude:F3} altMax={max:F3} consumo={fuel - design.FuelMass:F3} parcial={partial} completa={complete} mapa={map} modo={flight.Mode} impacto={flight.LastImpactSpeed:F3}"));
            Need(map && partial && complete && renderer.MapMode && max > 520
                && design.FuelMass < fuel && design.Parts.All(p => p.Attached)
                && flight.Mode == FlightMode.Splashed && flight.OceanContactTime.HasValue,
                "No completó el mismo vuelo desde la plataforma y con M durante el contacto.");
            double contact = flight.OceanContactTime!.Value;
            while (flight.Time < contact + 1.4) await Frames(1);
            Need(renderer.MapMode && flight.Mode == FlightMode.Splashed, "El juego salió del mapa al tocar el agua.");
            await Capture("03-mapa-tras-contacto");
            Tap(Key.M);
            Need(!renderer.MapMode && !renderer.SystemView, "M no volvió a cabina.");
            await Capture("04-cabina-en-pliegue");
            double elapsed = flight.Time - contact;
            Need(elapsed is >= 1.4 and < 2.3 && RecoveryFloatBags.Inflation(flight, capsule, 0) > 0,
                "No volvió a cabina durante la fase intermedia de recuperación.");
            if (native)
            {
                Need(renderer.RecoveryClusterMarks.Count == 3
                    && renderer.RecoveryClusterMarks.Any(mark => mark.FoldDepth > 0 && mark.Slack > 0)
                    && renderer.RecoveryBagMarks.Count > 0,
                    "La cabina no mostró tela plegada y bolsas en la fase correspondiente.");
            }
            while (flight.Time < contact + 5.0) await Frames(1);
            await Capture("05-cabina-fase-final");
            Need(Enumerable.Range(0, RecoveryFloatBags.Count)
                .All(i => RecoveryFloatBags.Inflation(flight, capsule, i) == 1d),
                "El inflado no se completó después del contacto.");
            Need(!native || (renderer.RecoveryClusterMarks.Count == 0
                && renderer.RecoveryBagMarks.Count == RecoveryFloatBags.Count),
                "La tela reapareció o los flotadores no se completaron.");
            GD.Print($"RECUPERACIONMAPA OK salidaPlataforma=True mismoVuelo=True contactoEnMapa=True cabina=True postContacto={elapsed:F3} imagenes={native}");
            if (native)
            {
                main.SetProcess(false);
                var audio = (AudioSystem)Field(main, "_audio");
                foreach (var audioPlayer in audio.GetChildren().OfType<AudioStreamPlayer>())
                {
                    audioPlayer.Stop();
                    audioPlayer.Stream = null;
                }
                ulong deadline = Time.GetTicksMsec() + 100;
                while (Time.GetTicksMsec() < deadline) await Frames(1);
            }
            tree.Quit();
            async Task Frames(int n)
            {
                for (int i = 0; i < n; i++) await keeper.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            async Task Capture(string name)
            {
                if (!native) return;
                await keeper.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using Image image = tree.Root.GetTexture().GetImage();
                Need(!image.IsEmpty() && image.SavePng(Path.Combine(outDir, name + ".png")) == Error.Ok,
                    "No se pudo capturar " + name);
                GD.Print($"RECUPERACIONMAPA captura={name} png={image.GetWidth()}x{image.GetHeight()} ventana={tree.Root.Size}");
                Need(image.GetWidth() == targetSize.X && image.GetHeight() == targetSize.Y,
                    "Dimensión nativa inesperada en " + name);
            }
            void SetTurn(bool a, bool d)
            {
                if (a != left) KeyState(Key.A, a);
                if (d != right) KeyState(Key.D, d);
                left = a;
                right = d;
            }
        }
        catch (Exception ex)
        {
            GD.PushError("RECUPERACIONMAPA ERROR " + ex);
            tree.Quit(1);
        }
    }

    private static object Field(object obj, string name) => obj.GetType().GetField(name, Private)!.GetValue(obj)!;
    private static MethodInfo Method(object obj, string name) => obj.GetType().GetMethod(name, Private)!;
    private static void Tap(Key key) { KeyState(key, true); KeyState(key, false); }
    private static void KeyState(Key key, bool pressed)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed });
        Input.FlushBufferedEvents();
    }
    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
