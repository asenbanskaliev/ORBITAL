using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Challenges;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Menu
{
    private async void RunC22OrderNegative()
    {
        SceneTree tree = GetTree();
        try
        {
            Editor.C22ValidateProfile(fresh: false);
            string profile = System.Environment.GetEnvironmentVariable("ORS_CI_C22_PROFILE")!;
            C22RequireReopen(File.Exists(GameFlow.SavePath) && File.Exists(GameFlow.ChallengePath),
                "La preparacion N10 debe haber guardado una orbita real");
            string[] baseline = Main.C22ProfileSnapshot(profile);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            string? contactCase = System.Environment.GetEnvironmentVariable("ORS_CI_C22_N9_CASE");
            if (contactCase is "hard" or "unprotected" or "soft")
            {
                byte[] progressBefore = File.ReadAllBytes(GameFlow.ChallengePath);
                byte[] slotBefore = File.ReadAllBytes(GameFlow.SavePath);
                C22ClickMenuButton("menu.build");
                for (int frames = 0; frames < 180 && tree.CurrentScene is not Editor; frames++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22RequireReopen(tree.CurrentScene is Editor, "Construir no abrió el editor real");
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                ((Editor)tree.CurrentScene!).C22LaunchSavedN9Design();
                for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                C22RequireReopen(tree.CurrentScene is Main, "Enter no abrió el vuelo nuevo");
                await ((Main)tree.CurrentScene!).C22CheckHardContact(tree, unprotected: contactCase == "unprotected", softControl: contactCase == "soft");
                C22RequireReopen(progressBefore.SequenceEqual(File.ReadAllBytes(GameFlow.ChallengePath))
                    && slotBefore.SequenceEqual(File.ReadAllBytes(GameFlow.SavePath)),
                    "El contacto cambió el guardado de desafío/partida sin F5");
                GD.Print($"C22N9TST PROFILE OK case={contactCase} pid={System.Environment.ProcessId}");
                tree.Quit(0);
                return;
            }
            // Inicio rapido carga un vuelo nuevo, pero conserva el archivo
            // independiente de desafios que el vuelo anterior guardo con F5.
            C22ClickMenuButton("menu.quick");
            for (int frames = 0; frames < 180 && tree.CurrentScene is not Main; frames++)
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            C22RequireReopen(tree.CurrentScene is Main, "Inicio rapido no abrio un vuelo nuevo");
            await ((Main)tree.CurrentScene!).C22CheckOrderNegative(tree, profile, baseline);
            tree.Quit(0);
        }
        catch (Exception error)
        {
            GD.PrintErr("C22BUILDTST FAILED order: " + error.Message);
            tree.Quit(1);
        }
    }
}

public partial class Main
{
    private void C22SaveOrderPrerequisites(FlightSimulator flight)
    {
        C22RequireFlight(_sim == flight && flight.CurrentOrbit is { IsClosed: true }
            && _challenge.Id == "challenge_return" && _challenge.CompletedStepCount == 0,
            "N10 no se preparo desde el relevo orbital real");
        C22TapFlightKey(Key.F5);
        C22RequireFlight(File.Exists(GameFlow.SavePath) && File.Exists(GameFlow.ChallengePath),
            "F5 no guardo la orbita y los desafios previos");
        ChallengeProgress saved = ChallengeProgress.FromJson(File.ReadAllText(GameFlow.ChallengePath));
        C22RequireFlight(saved.IsCompleted(C22ChallengeId) && saved.IsCompleted("challenge_orbit")
            && saved.CompletedSteps("challenge_return") == 0,
            "F5 no dejo el regreso pendiente al guardar los dos retos reales");
        GD.Print($"C22ORDERTST PREPARE OK orbit=True returnSteps=0 pid={System.Environment.ProcessId}");
    }

    internal async Task C22CheckOrderNegative(SceneTree tree, string profile, string[] baseline)
    {
        FlightSimulator flight = _sim;
        C22RequireFlight(flight.Time < 2 && flight.Altitude < 1_000.0
            && _challengeProgress.IsCompleted(C22ChallengeId) && _challengeProgress.IsCompleted("challenge_orbit")
            && _challenge.Id == "challenge_return" && _challenge.CompletedStepCount == 0,
            "Inicio rapido no presento el regreso legitimo pendiente en un vuelo nuevo");
        for (int frames = 0; frames < 180 && flight.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        Challenge active = _challenge;
        ChallengeStep launch = active.Steps.Single(step => step.Id == "step_takeoff");
        ChallengeStep landing = active.Steps.Single(step => step.Id == "step_landing");
        ChallengeStep soft = active.Steps.Single(step => step.Id == "step_soft_touch");
        C22RequireFlight(flight.CurrentBody.CodeName == "Earth" && flight.Mode == FlightMode.Landed
            && flight.LastImpactSpeed > 0 && !launch.IsMet(flight) && landing.IsMet(flight),
            $"No hubo contacto terrestre real que cumpliera el paso posterior: {C22RepeatState(flight)}");

        // Leer la condicion posterior no modifica el progreso. El juego ya
        // actualizo el desafio por fotograma durante el contacto natural.
        bool softMet = soft.IsMet(flight);
        for (int frames = 0; frames < 30; frames++)
        {
            C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Landed
                && _challenge.Id == "challenge_return" && _challenge.NextStep?.Id == "step_takeoff"
                && _challenge.CompletedStepCount == 0 && _challengeProgress.CompletedSteps("challenge_return") == 0
                && !flight.LandingPaid && _income?.Career.CompletedMissions == 0,
                "El juego ordeno mal los pasos posteriores o pago en la plataforma");
            await C22Wait(tree, 1);
        }
        C22RequireFlight(baseline.SequenceEqual(C22ProfileSnapshot(profile)),
            "El contacto fuera de orden escribio el progreso o la carrera");
        GD.Print(FormattableString.Invariant(
            $"C22ORDERTST BLOCKED OK launch=False landing=True soft={softMet} impact={flight.LastImpactSpeed:F3} active={_challenge.NextStep?.Id} progress=0 pid={System.Environment.ProcessId}"));
    }
}
