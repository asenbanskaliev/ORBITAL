using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.Tutorials;

namespace Ors.Game;

public partial class Menu
{
    private async void RunC22FlightTutorial()
    {
        SceneTree tree = GetTree();
        try
        {
            string? phase = System.Environment.GetEnvironmentVariable("ORS_CI_C22_FLIGHT_TUTORIAL");
            C22RequireReopen(phase is "flight" or "resume", "Fase de tutorial de vuelo invalida");
            bool resume = phase == "resume";
            Editor.C22ValidateProfile(fresh: !resume);
            string? saved = resume ? File.ReadAllText(GameFlow.SavePath) : null;
            C22RequireReopen(resume
                ? SaveGameService.ReadTutorials(saved!).IsCompleted(FlightTutorial.TutorialId)
                : !File.Exists(GameFlow.SavePath),
                "La reapertura debe usar una partida real guardada por el jugador");

            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22ClickMenuButton(resume ? "menu.continue" : "menu.build");
            for (int frames = 0; frames < 180
                && (resume ? tree.CurrentScene is not Main : tree.CurrentScene is not Editor); frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            if (resume)
            {
                C22RequireReopen(tree.CurrentScene is Main, "Continuar no abrio el vuelo guardado");
                var flight = (Main)tree.CurrentScene!;
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22RequireReopen(flight.C22FlightTutorialRestored()
                    && File.ReadAllText(GameFlow.SavePath) == saved,
                    "Continuar no conservo ambos tutoriales o volvio a mostrar la guia");
                GD.Print($"C22FLIGHTTUTORIALTST REOPEN OK tutorial=flight build=True pid={System.Environment.ProcessId}");
            }
            else
            {
                C22RequireReopen(tree.CurrentScene is Editor, "Construir no abrio el editor");
                await ((Editor)tree.CurrentScene!).C22BuildStagedTutorialShip(tree);
            }
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.PrintErr("C22BUILDTST FAILED flight tutorial: " + error.Message);
            tree.Quit(1);
        }
    }
}

public partial class Editor
{
    internal async Task C22BuildStagedTutorialShip(SceneTree tree)
    {
        C22Assert(_vessel.Parts.Count == 0 && !GameFlow.Tutorials.IsCompleted(FlightTutorial.TutorialId),
            "La guia de vuelo debe partir de un perfil vacio");
        if (_symmetry)
            C22Key(Key.X);
        var staging = UpgradeTree.Find("upgrade_staging")
            ?? throw new InvalidOperationException("Falta la mejora de etapas en la tienda");
        C22Key(Key.F7);
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        string offer = string.Format(Localization.Get("shop.offer"), UpgradeText.Name(staging), staging.Cost);
        Button button = _shop.FindChildren("*", "Button", true, false).OfType<Button>()
            .Single(item => item.IsVisibleInTree() && item.Text == offer);
        C22Assert(_shop.IsOpen, "F7 no mostro la tienda de etapas");
        Click(button.GetGlobalRect().GetCenter());
        C22Assert(CareerRules.IsUnlocked(_career, "decoupler_2x1"), "El clic no compro el separador");
        C22Key(Key.F7);
        C22Assert(!_shop.IsOpen && !_symmetry, "La tienda no se cerro o la simetria sigue activa");
        await C22PlaceByInput(tree, "engine_hawk", -1, 0, 1);
        await C22PlaceByInput(tree, "tank_2x4", -1, 2, 2);
        await C22PlaceByInput(tree, "decoupler_2x1", -1, 6, 3);
        await C22PlaceByInput(tree, "capsule_small", -1, 7, 4);
        await C22PlaceByInput(tree, "parachute_2x1", -1, 9, 5);
        C22Assert(_vessel.Validate().IsValid && _vessel.Stages.Count == 2
            && _career.Funds == 1200 - staging.Cost - CareerRules.PriceOf("engine_hawk") - CareerRules.PriceOf("tank_2x4"),
            "El montaje no tiene dos etapas validas con compras reales");

        C22Key(Key.Enter);
        for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        C22Assert(tree.CurrentScene is Main, "Enter no lanzo la nave de dos etapas");
        await ((Main)tree.CurrentScene!).C22FollowFlightTutorial(tree);
    }
}

public partial class Main
{
    private static readonly string[] C22FlightTutorialOrder = { "launch", "altitude", "stage", "landed" };

    internal async Task C22FollowFlightTutorial(SceneTree tree)
    {
        FlightSimulator flight = _sim;
        void Expect(int count)
        {
            C22RequireFlight(_flightTutorial.CompletedStepIds.SequenceEqual(C22FlightTutorialOrder.Take(count))
                && (count == C22FlightTutorialOrder.Length
                    ? _flightTutorial.IsComplete && _hud.TutorialText.Length == 0
                    : _flightTutorial.Current is { } step && step.Id == C22FlightTutorialOrder[count]
                        && _hud.TutorialText.Contains(step.Title, StringComparison.Ordinal)),
                $"Paso esperado={count}, actual={string.Join(",", _flightTutorial.CompletedStepIds)}; {C22RepeatState(flight)}");
        }

        for (int frames = 0; frames < 180 && flight.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        C22RequireFlight(flight.Mode == FlightMode.Landed && flight.Vessel.ActiveStageIndex == 0
            && !GameFlow.Tutorials.IsCompleted(FlightTutorial.TutorialId),
            "El tutorial debe iniciar sobre la plataforma real");
        Expect(0);
        await C22Hold(this, tree, Key.W, 50);
        Expect(0);
        C22TapFlightKey(Key.Enter);
        C22RequireFlight(flight.Mode == FlightMode.Physics, "Enter no dio paso al vuelo");

        Key? steer = null;
        bool launch = false;
        try
        {
            for (int frames = 0; frames < 3000 && flight.Mode == FlightMode.Physics
                && flight.Altitude <= FlightTutorial.MinimumAltitude; frames++)
            {
                C22SteerForAscent(flight, ref steer);
                await C22Wait(tree, 1);
                if (!launch && _flightTutorial.CompletedStepIds.Contains("launch"))
                {
                    C22RequireFlight(flight.Altitude > 0, "El despegue no fue fisico");
                    Expect(1);
                    launch = true;
                    GD.Print(FormattableString.Invariant($"C22FLIGHTTUTORIALTST LAUNCH OK height={flight.Altitude:F3}"));
                }
            }
        }
        finally
        {
            if (steer is Key held)
                C22Press(held, false);
        }
        C22RequireFlight(launch && flight.Mode == FlightMode.Physics && flight.Altitude > FlightTutorial.MinimumAltitude
            && flight.Vessel.ActiveStageIndex == 0, $"No hubo ascenso sin separacion hasta 1000 m: {C22RepeatState(flight)}");
        Expect(2);
        GD.Print(FormattableString.Invariant(
            $"C22FLIGHTTUTORIALTST ALTITUDE OK height={flight.Altitude:F3}"));

        await C22Hold(this, tree, Key.S, 80);
        C22RequireFlight(C22Near(flight.Throttle, 0), "S no cerro el acelerador");
        var firstEngine = flight.Vessel.Parts.Single(p => p.Definition.Id == "engine_hawk");
        C22TapFlightKey(Key.Space);
        await C22Wait(tree, 1);
        C22RequireFlight(flight.Vessel.ActiveStageIndex == 1 && !firstEngine.Attached
            && flight.Vessel.Parts.Any(part => part.Attached && part.Definition.Id == "capsule_small"),
            "Espacio no separo la etapa real y la capsula");
        Expect(3);
        GD.Print("C22FLIGHTTUTORIALTST STAGE OK index=1 detached=engine_hawk");

        for (int frames = 0; frames < 5400 && flight.Mode == FlightMode.Physics
            && !(flight.Altitude <= 2_000 && flight.VerticalSpeed < -10
                && ParachuteRules.CanDeploy(flight).CanDeploy); frames++)
            await C22Wait(tree, 1);
        C22RequireFlight(ParachuteRules.CanDeploy(flight).CanDeploy, $"F no fue posible: {C22RepeatState(flight)}");
        C22TapFlightKey(Key.F);
        C22RequireFlight(flight.Vessel.DeployedParachuteArea > 0, "F no abrio el paracaidas");
        for (int frames = 0; frames < 9000 && flight.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        C22RequireFlight(_sim == flight && (flight.Mode is FlightMode.Landed or FlightMode.Splashed)
            && flight.LastImpactSpeed > 0 && GameFlow.Tutorials.IsCompleted(FlightTutorial.TutorialId),
            $"No hubo regreso real con tutorial completo: {C22RepeatState(flight)}");
        Expect(4);
        GD.Print(FormattableString.Invariant(
            $"C22FLIGHTTUTORIALTST LANDING OK mode={flight.Mode} impact={flight.LastImpactSpeed:F3}"));
        C22TapFlightKey(Key.F5);
        var saved = SaveGameService.ReadTutorials(File.ReadAllText(GameFlow.SavePath));
        C22RequireFlight(saved.IsCompleted(FlightTutorial.TutorialId) && saved.IsCompleted(BuildTutorial.TutorialId),
            "F5 no guardo ambos tutoriales completados");
        GD.Print($"C22FLIGHTTUTORIALTST SAVE OK tutorial=flight build=True pid={System.Environment.ProcessId}");
    }

    internal bool C22FlightTutorialRestored()
        => GameFlow.Tutorials.IsCompleted(BuildTutorial.TutorialId)
            && GameFlow.Tutorials.IsCompleted(FlightTutorial.TutorialId) && _hud.TutorialText.Length == 0;
}
