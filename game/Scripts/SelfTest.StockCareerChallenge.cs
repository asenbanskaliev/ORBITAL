using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.Settings;
using Ors.Core.World;

namespace Ors.Game;

public partial class Menu
{
    private async void RunStockCareerChallenge()
    {
        var tree = GetTree();
        try
        {
            string? mode = System.Environment.GetEnvironmentVariable("ORS_CI_STOCK_CAREER_PHASE");
            C22RequireReopen(mode is "write" or "read", "fase de carrera no válida");
            bool writer = mode == "write";
            Editor.C22ValidateProfile(fresh: writer);
            string[] paths = { GameFlow.DesignPath, GameFlow.CareerPath, GameFlow.ChallengePath, GameFlow.SavePath };
            if (writer)
                C22RequireReopen(paths.All(p => !File.Exists(p)), "el Hub no se abre desde perfil limpio");
            byte[][]? expected = writer ? null : paths.Select(File.ReadAllBytes).ToArray();
            await StockFrames(tree, 4);
            C22ClickMenuButton("menu.career");
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Hub; frames++)
                await StockFrames(tree, 1);
            var hub = tree.CurrentScene as Hub ?? throw new InvalidOperationException("Carrera no abrió el Hub real");
            await StockFrames(tree, 2);

            Challenge observed = ChallengeCatalog.Require("challenge_10km");
            Challenge next = ChallengeCatalog.Require("challenge_orbit");
            string status = Localization.Get(writer ? "hub.challenge.state.pending" : "hub.challenge.state.completed");
            string row = string.Format(Localization.Get("hub.challenge.row"), observed.Name, status, writer ? 0 : 2, 2);
            string active = string.Format(Localization.Get("hub.challenge.active"), (writer ? observed : next).Name);
            var visible = hub.FindChildren("*", "Label", true, false).OfType<Label>()
                .Where(label => label.IsVisibleInTree())
                .Select(label => label.Text).ToArray();
            C22RequireReopen(visible.Contains(row) && visible.Contains(active) && !LunarPracticeGuide.Enabled,
                $"el Hub no mostró la progresión normal: {row} / {active}");
            if (!writer)
            {
                string funds = string.Format(Localization.Get("hub.header.funds"), Main.StockCareerExpectedFunds);
                string paid = string.Format(Localization.Get("hub.header.missions"), 0);
                C22RequireReopen(visible.Contains(funds) && visible.Contains(paid)
                    && hub.Career.Funds == Main.StockCareerExpectedFunds && hub.Career.CompletedMissions == 0,
                    "el Hub confundió hitos de desafío con un pago");
            }
            GD.Print($"STOCKCAREERTST HUB mode={mode} phase={(writer ? "initial" : "rotated")} visibleSteps={(writer ? "0/2" : "2/2")} pid={System.Environment.ProcessId}");

            string buttonText = Localization.Get(writer ? "hub.action.build" : "hub.action.resume");
            var button = hub.FindChildren("*", "Button", true, false).OfType<Button>()
                .Single(item => item.IsVisibleInTree() && !item.Disabled && item.Text == buttonText);
            Vector2 point = tree.Root.GetFinalTransform() * button.GetGlobalRect().GetCenter();
            Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
            foreach (bool pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed,
                    ButtonMask = pressed ? MouseButtonMask.Left : 0, Position = point, GlobalPosition = point });
            Input.FlushBufferedEvents();
            await StockFrames(tree, 3);
            if (writer)
                return; // El banco habitual monta la nave por la paleta del editor.

            for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
                await StockFrames(tree, 1);
            var flight = tree.CurrentScene as Main ?? throw new InvalidOperationException("Continuar no volvió a vuelo normal");
            await flight.ObserveStockCareerContinued(tree, paths, expected!);
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.Print($"STOCKCAREERTST FAIL {error.GetType().Name}: {error.Message}");
            tree.Quit(1);
        }
    }

    private static async Task StockFrames(SceneTree tree, int frames)
    {
        for (int i = 0; i < frames; i++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }
}

public partial class Main
{
    internal static double StockCareerExpectedFunds
        => CareerRules.NewCareer().Funds - CareerRules.PriceOf("engine_hawk") - CareerRules.PriceOf("tank_2x8");

    private static bool StockCareerChallengeWriter
        => SelfTest.HasFlag("--stock-career-challenge-test")
            && System.Environment.GetEnvironmentVariable("ORS_CI_STOCK_CAREER_PHASE") == "write";

    private void ObserveStockCareerNextStep(bool firstMilestone)
    {
        var expected = ChallengeCatalog.Require(firstMilestone ? "challenge_10km" : "challenge_orbit");
        if (firstMilestone)
            C22RequireFlight(expected.TryRestore(new[] { "step_5km" }), "el catálogo no admite el primer hito");
        string label = Hud.ChallengeLine(expected).Trim();
        string objective = label.Split(':')[0];
        // Godot ya coloca el HUD y recorta el texto según el ancho disponible.
        // Se comprueba el identificador público del objetivo, no una copia sin recorte.
        string? visible = _hud.FindChildren("*", "Label", true, false).OfType<Label>()
            .Where(item => item.IsVisibleInTree())
            .SelectMany(item => item.Text.Split('\n'))
            .FirstOrDefault(line => StockFold(line).StartsWith(StockFold(objective), StringComparison.Ordinal));
        C22RequireFlight(visible is not null,
            $"el objetivo no apareció en el HUD real: {objective}; telemetría={_hud.MeasureTelemetry().Text.Replace('\n', '|')}");
        GD.Print($"STOCKCAREERTST HUD {(firstMilestone ? "first" : "rotated")} text={visible}");
    }

    private static string StockFold(string value)
        => string.Concat(value.Normalize(System.Text.NormalizationForm.FormD)
            .Where(character => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character)
                != System.Globalization.UnicodeCategory.NonSpacingMark));

    private async Task SaveStockCareerChallengeFromPause(SceneTree tree, FlightSimulator flight, double funds, int missions)
    {
        ObserveStockCareerNextStep(firstMilestone: false);
        C22RequireFlight(ReferenceEquals(_sim, flight) && flight.Mode == FlightMode.Physics
            && flight.Altitude >= 10_000 && flight.Altitude < 40_000 && !flight.LandingPaid
            && funds == StockCareerExpectedFunds && missions == 0 && !File.Exists(GameFlow.ChallengePath),
            "la partida no está en el relevo natural antes del siguiente hito");
        byte[] career = File.ReadAllBytes(GameFlow.CareerPath);
        OpenProbePause();
        await MapUiFrames(tree, 5); // Godot debe ubicar los controles recién abiertos.
        string caption = string.Format(Localization.Get("pause.save"), KeyMap.Label(KeyAction.Save));
        var save = _pause.FindChildren("*", "Button", true, false).OfType<Button>()
            .Single(button => button.IsVisibleInTree() && !button.Disabled && button.Text == caption);
        int presses = 0;
        save.Pressed += () => presses++;
        await MapUiClick(tree, save.GetGlobalRect().GetCenter());
        C22RequireFlight(presses == 1 && _paused && File.Exists(GameFlow.SavePath) && File.Exists(GameFlow.ChallengePath)
            && File.ReadAllBytes(GameFlow.CareerPath).SequenceEqual(career),
            $"Guardar en pausa: clics={presses}, zona={save.GetGlobalRect()}, pausa={_paused}, partida={File.Exists(GameFlow.SavePath)}, desafíos={File.Exists(GameFlow.ChallengePath)}, HUD={_hud.MessageText}");
        var disk = ChallengeProgress.LoadFile(GameFlow.ChallengePath, out bool restoredBackup);
        C22RequireFlight(!restoredBackup && disk.IsCompleted("challenge_10km")
            && disk.CompletedSteps("challenge_10km") == 2 && disk.CompletedSteps("challenge_orbit") == 0,
            "el relevo persistido no coincide con lo que vio el jugador");
        GD.Print($"STOCKCAREERTST SAVE OK pauseClick=True completed=2 next=orbit funds={funds:0} missions=0 pid={System.Environment.ProcessId}");
    }

    internal async Task ObserveStockCareerContinued(SceneTree tree, string[] paths, byte[][] expected)
    {
        await MapUiFrames(tree, 8);
        var resumed = _sim;
        var savedFleet = LoadStartVessels(GameFlow.SavePath, _system, out var fromBackup, out var paid, out var active);
        C22RequireFlight(!fromBackup && paid == 0 && savedFleet.Count == 1 && active == 0,
            "el slot de control no es una única nave de carrera sin pagos");
        var saved = savedFleet[active];
        ObserveStockCareerNextStep(firstMilestone: false);
        C22RequireFlight(ReferenceEquals(_hud.Sim, resumed) && resumed.CurrentBody.CodeName == "Earth"
            && resumed.Mode == FlightMode.Physics && resumed.Time >= saved.Time && resumed.Time < saved.Time + 3
            && resumed.Vessel.Parts.Select(part => part.Definition.Id).SequenceEqual(
                saved.Vessel.Parts.Select(part => part.Definition.Id))
            && _challenge.Id == "challenge_orbit" && _challenge.CompletedStepCount == 0
            && _challengeProgress.IsCompleted("challenge_10km") && _challengeProgress.CompletedSteps("challenge_10km") == 2
            && _income?.Career.Funds == StockCareerExpectedFunds && _income?.Career.CompletedMissions == 0,
            "Continuar no conservó la misma nave, dinero o desafío siguiente");
        C22RequireFlight(paths.Select((path, i) => File.ReadAllBytes(path).SequenceEqual(expected[i])).All(same => same),
            "el segundo proceso reescribió plano, carrera, desafíos o partida");
        GD.Print($"STOCKCAREERTST CONTINUE OK stockHub=True sameShip=True completed=2 next=orbit noAdvance=True noWrites=True funds={StockCareerExpectedFunds:0} missions=0 pid={System.Environment.ProcessId}");
    }
}
