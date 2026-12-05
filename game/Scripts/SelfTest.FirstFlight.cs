using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Tutorials;

namespace Ors.Game;

public partial class Menu
{
    private async void RunFirstFlightAudit(Button quick)
    {
        SceneTree tree = GetTree();
        int exitCode = 0;
        try
        {
            // El perfil se aísla en el lanzador antes incluso de iniciar el menú.
            Main.FirstFlightNeed(!GameFlow.HasSavedFlight(), "Se requiere un perfil sin partida.");
            await Main.FirstFlightWait(tree, 8);
            Main.FirstFlightNeed(quick.IsVisibleInTree() && !quick.Disabled, "No hay Partida rápida.");
            Main.FirstFlightMouse(tree, quick, true);
            Main.FirstFlightMouse(tree, quick, false);
            await Main.FirstFlightWait(tree, 8);
            Main.FirstFlightNeed(tree.CurrentScene is Main, "El botón no entró al vuelo.");
            await ((Main)tree.CurrentScene).AuditFirstFlight(tree);
        }
        catch (Exception error)
        {
            GD.PushError("PRIMERVUELO ERROR " + error);
            exitCode = 1;
        }

        // Como en el banco de cabina, deja que el mezclador consuma el cierre
        // real de sus playbacks antes de salir, incluso con driver Dummy.
        if (tree.CurrentScene is Main main)
        {
            main.SetProcess(false);
            foreach (var audio in main.GetChildren().OfType<AudioSystem>())
            foreach (var player in audio.GetChildren().OfType<AudioStreamPlayer>())
            {
                player.Stop();
                player.Stream = null;
            }
            ulong deadline = Time.GetTicksMsec() + 100;
            while (Time.GetTicksMsec() < deadline) await Main.FirstFlightWait(tree, 1);
        }
        tree.Quit(exitCode);
    }
}

public partial class Main
{
    internal async Task AuditFirstFlight(SceneTree tree)
    {
        string output = System.Environment.GetEnvironmentVariable("ORS_FIRST_FLIGHT_OUT")
            ?? throw new InvalidOperationException("Falta la carpeta de evidencias.");
        bool headless = DisplayServer.GetName() == "headless";
        FirstFlightNeed(!headless || SelfTest.HasFlag("--primer-vuelo-sin-capturas"),
            "Se requiere una ventana para la puerta de aceptación.");
        var priority = FindChild("FlightPriority", true, false) as Label
            ?? throw new InvalidOperationException("No se encontró la pista de cabina.");
        var details = FindChild("FlightReadoutInfo", true, false) as Control
            ?? throw new InvalidOperationException("No se encontró el panel Datos.");
        Button FindButton(string id) => FindChild(id, true, false) as Button
            ?? throw new InvalidOperationException("No se encontró " + id);
        var motor = FindButton("FlightPilotMotor");
        var more = FindButton("FlightPilotMore");
        await FirstFlightWait(tree, 45);
        CheckStep("launch", "1/4");
        FirstFlightNeed(_sim.Mode == FlightMode.Landed && _sim.CurrentBody.CodeName == "Earth",
            "El primer vuelo no empezó apoyado en Tierra.");
        await Capture("01-guia-antes-de-despegar");

        // El guardado sirve de punto de retorno del jugador, no modifica el vuelo.
        Tap(Key.F5);
        await FirstFlightWait(tree, 3);
        FirstFlightNeed(File.Exists(GameFlow.SavePath), "F5 sin punto de retorno.");
        await Launch();
        await Until(() => _flightTutorial.Current?.Id == "stage", 2400, "No se alcanzaron 1000 m.");
        FirstFlightNeed(_vessel.ActiveStageIndex == 0, "Se avanzó una etapa sin orden.");
        await Capture("02-altura-cumplida");
        Click(motor); // Error deliberado: sin motor ni separación, deja caer la nave.
        await Until(() => _sim.Mode == FlightMode.Destroyed, 5100,
            "El vuelo sin maniobra de recuperación no se perdió.");
        FirstFlightNeed(_sim.LastContact?.Outcome == FlightMode.Destroyed && _sim.LastImpactSpeed > 0
            && _flightTutorial.Current?.Id == "stage"
            && !GameFlow.Tutorials.IsCompleted(FlightTutorial.TutorialId),
            "El impacto no conserva el paso pendiente o acredita un regreso imposible.");
        double impact = _sim.LastImpactSpeed;
        FirstFlightNeed(!priority.Text.Contains("3/4", StringComparison.Ordinal),
            "La guía sigue insistiendo en accionar un control tras perder la nave.");
        await Capture("03-impacto-sin-objetivo");

        Tap(Key.F9);
        await FirstFlightWait(tree, 6);
        CheckStep("launch", "1/4");
        FirstFlightNeed(_sim.Mode == FlightMode.Landed && _vessel.ActiveStageIndex == 0,
            "F9 no recuperó la nave de despegue.");
        await Launch();
        await Capture("04-reintento-ascenso");
        FirstFlightNeed(!GameFlow.Tutorials.IsCompleted(FlightTutorial.TutorialId),
            "Reintentar acreditó el tutorial completo.");
        GD.Print(FormattableString.Invariant(
            $"PRIMERVUELO OK resolucion={tree.Root.Size.X}x{tree.Root.Size.Y} impacto={impact:F3} perfil_nuevo=True regreso_falso=False reintento=True"));

        void CheckStep(string id, string index)
        {
            FirstFlightNeed(_flightTutorial.Current?.Id == id && priority.IsVisibleInTree()
                && priority.Text.Contains(index, StringComparison.Ordinal)
                && priority.Text.Contains(_flightTutorial.Current.Hint, StringComparison.Ordinal)
                && !details.IsVisibleInTree(),
                $"No se encontró el paso {id} en cabina con Datos cerrado: {priority.Text}");
            var rect = new Rect2(Vector2.Zero, tree.Root.GetVisibleRect().Size);
            FirstFlightNeed(rect.Encloses(priority.GetGlobalRect()), "La pista queda fuera del área visible.");
        }
        void Click(Button button)
        {
            FirstFlightNeed(button.IsVisibleInTree() && !button.Disabled, "Control no disponible: " + button.Name);
            FirstFlightMouse(tree, button, true);
            FirstFlightMouse(tree, button, false);
        }
        async Task Launch()
        {
            FirstFlightNeed(more.IsVisibleInTree() && !more.Disabled, "Acelerador no disponible.");
            FirstFlightMouse(tree, more, true);
            await FirstFlightWait(tree, 110);
            FirstFlightMouse(tree, more, false);
            Click(motor);
            await Until(() => _sim.Mode == FlightMode.Physics && _sim.Altitude > 15,
                420, "El motor no produjo un despegue real.");
            CheckStep("altitude", "2/4");
        }
        async Task Until(Func<bool> condition, int limit, string failure)
        {
            for (int i = 0; i < limit && !condition(); i++)
                await FirstFlightWait(tree, 1);
            FirstFlightNeed(condition(), failure + $" modo={_sim.Mode} altura={_sim.Altitude:F1} tiempo={_sim.Time:F1}");
        }
        async Task Capture(string name)
        {
            await FirstFlightWait(tree, 3);
            if (headless) return;
            await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using Image image = tree.Root.GetTexture().GetImage();
            FirstFlightNeed(!image.IsEmpty() && image.SavePng(Path.Combine(output, name + ".png")) == Error.Ok,
                "No se pudo capturar " + name);
        }
    }

    private static void Tap(Key key)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false });
        Input.FlushBufferedEvents();
    }

    internal static async Task FirstFlightWait(SceneTree tree, int frames)
    {
        for (int i = 0; i < frames; i++) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    internal static void FirstFlightMouse(SceneTree tree, Control target, bool pressed)
    {
        Vector2 position = target.GetGlobalRect().GetCenter();
        if (pressed)
            tree.Root.PushInput(new InputEventMouseMotion { Position = position, GlobalPosition = position }, true);
        tree.Root.PushInput(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, ButtonMask = pressed ? MouseButtonMask.Left : 0,
            Position = position, GlobalPosition = position, Pressed = pressed,
        }, true);
    }

    internal static void FirstFlightNeed(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
