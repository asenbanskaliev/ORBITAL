using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Text;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Menu
{
    private async void RunLunarPracticeUiTest()
    {
        SceneTree tree = GetTree();
        try
        {
            Editor.C22ValidateProfile(fresh: true);
            string profile = System.Environment.GetEnvironmentVariable("ORS_CI_C22_PROFILE")!;
            string[] before = PracticeFiles(profile);
            PracticeRequire(before.Length == 0 && !LunarPracticeGuide.Enabled, "Se exige un perfil vacio y guia optativa");
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22ClickMenuButton("menu.career");
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Hub; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            PracticeRequire(tree.CurrentScene is Hub, "Carrera del menu no abrio el Hub");
            var hub = (Hub)tree.CurrentScene!;
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var button = (Button)hub.FindChild("LunarPracticeToggle", true, false)!;
            var details = (ScrollContainer)hub.FindChild("LunarPracticeDetails", true, false)!;
            var text = (Label)hub.FindChild("LunarPracticeRecipe", true, false)!;
            PracticeRequire(!details.IsVisibleInTree() && !LunarPracticeGuide.Enabled && hub.Career.Funds == 1200
                && hub.Career.CompletedMissions == 0, "La ayuda se activó, o la carrera cambió, sin el clic");
            PracticeClick(hub, button);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Rect2 viewport = hub.GetViewportRect();
            var actions = (Control)hub.FindChild("Actions", true, false)!;
            PracticeRequire(LunarPracticeGuide.Enabled && details.IsVisibleInTree() && text.IsVisibleInTree()
                && viewport.Encloses(details.GetGlobalRect()) && !details.GetGlobalRect().Intersects(actions.GetGlobalRect())
                && text.Text.Contains("1320", StringComparison.Ordinal) && text.Text.Contains("120", StringComparison.Ordinal)
                && text.Text.Contains("20", StringComparison.Ordinal)
                && text.Text.Contains(LunarPracticeGuide.Text("amerizaje", "splashdown"), StringComparison.Ordinal)
                && text.Text.Contains("(0,17)", StringComparison.Ordinal),
                "La tarjeta visible no explica la receta, la compra pendiente y el contacto en agua");
            GD.Print("LUNARPRACTICETST CARD OK parts=20 unlockCost=1320 shortage=120 water=True overlap=False");
            PracticeClick(hub, button);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            PracticeRequire(!LunarPracticeGuide.Enabled && !details.IsVisibleInTree()
                && before.SequenceEqual(PracticeFiles(profile)) && hub.Career.Funds == 1200 && hub.Career.CompletedMissions == 0,
                "Abrir/cerrar la guia alteró carrera, progreso o archivos");
            PracticeClick(hub, button);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            Button build = actions.GetChildren().OfType<Button>().Single(item => item.Text == Localization.Get("hub.action.build"));
            PracticeClick(hub, build);
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Editor; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            PracticeRequire(tree.CurrentScene is Editor && LunarPracticeGuide.Enabled, "Construir normal no conservó la ayuda de sesión");
            await ((Editor)tree.CurrentScene!).BuildStarterForLunarPracticeProbe(tree);
            PracticeRequire(!File.Exists(GameFlow.CareerPath) && !File.Exists(GameFlow.UpgradePath)
                && !File.Exists(GameFlow.SavePath) && !File.Exists(GameFlow.ChallengePath),
                "La guia compró, acreditó o guardó progreso");
            GD.Print("LUNARPRACTICETST NO WRITES OK career=False upgrades=False save=False challenges=False normalDesign=True");
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.PrintErr("LUNARPRACTICETST FAILED " + error.Message);
            tree.Quit(1);
        }
    }

    private static string[] PracticeFiles(string path)
        => Directory.GetFiles(path, "*", SearchOption.AllDirectories).OrderBy(item => item, StringComparer.Ordinal).ToArray();

    private static void PracticeClick(Control scene, Button target)
    {
        Vector2 canvas = target.GetGlobalRect().GetCenter();
        PracticeRequire(target.IsVisibleInTree() && !target.Disabled && scene.GetViewportRect().HasPoint(canvas),
            "No se puede pulsar el boton en vista: " + target.Name);
        Vector2 point = scene.GetViewport().GetFinalTransform() * canvas;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
        foreach (bool pressed in new[] { true, false })
            Input.ParseInputEvent(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Position = point, GlobalPosition = point, Pressed = pressed,
            });
        Input.FlushBufferedEvents();
    }

    private static void PracticeRequire(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

public partial class Editor
{
    internal async Task BuildStarterForLunarPracticeProbe(SceneTree tree)
    {
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        C22Assert(_vessel.Parts.Count == 0 && _rotation == 0, "La tarjeta construyó una nave sin permiso");
        if (_symmetry) C22Key(Key.X);
        await C22PlaceByInput(tree, "engine_kolibri", 0, 0, 1);
        await C22PlaceByInput(tree, "tank_1x2", 0, 1, 2);
        await C22PlaceByInput(tree, "capsule_small", 0, 3, 3);
        await C22PlaceByInput(tree, "parachute_2x1", 0, 5, 4);
        C22Key(Key.Enter);
        for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        C22Assert(tree.CurrentScene is Main && File.Exists(GameFlow.DesignPath), "El vuelo normal no arrancó");
        await ((Main)tree.CurrentScene!).CheckLunarPracticeObservedHud(tree);
    }
}

public partial class Main
{
    internal async Task CheckLunarPracticeObservedHud(SceneTree tree)
    {
        FlightSimulator flight = _sim;
        for (int frames = 0; frames < 180 && flight.Mode == FlightMode.Physics; frames++) await C22Wait(tree, 1);
        bool Visible(string hint) => _hud.FindChildren("*", "Label", true, false).OfType<Label>()
            .Any(label => label.IsVisibleInTree() && label.Text.Contains(hint, StringComparison.Ordinal));
        string ground = LunarPracticeGuide.Text("Práctica: Enter: despega.", "Practice: Enter: launch.");
        string ascent = LunarPracticeGuide.Text("Práctica: Sube y establece una órbita", "Practice: Climb and establish Earth orbit.");
        await C22Wait(tree, 2);
        C22RequireFlight(flight.Mode == FlightMode.Landed && flight.CurrentBody.CodeName == "Earth" && Visible(ground),
            "El HUD no reconoce que la nave real está en plataforma");
        double initialHeight = flight.Altitude;
        await C22Hold(this, tree, Key.W, 80);
        C22RequireFlight(flight.Mode == FlightMode.Landed, "La guia despegó sin el Enter del jugador");
        C22TapFlightKey(Key.Enter);
        await C22Wait(tree, 55);
        C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Physics && flight.Altitude > initialHeight
            && Visible(ascent) && !Visible(ground),
            $"El texto no cambió con el despegue real: {flight.Mode}, {flight.Altitude:F3}");
        GD.Print("LUNARPRACTICETST HUD OK observed=EarthPad,EarthAscent sameVessel=True");
    }
}
