using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Challenges;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private async Task C22CheckCrashOutcome(
        SceneTree tree, FlightSimulator flight, FlightIncome income, string profile,
        string[] initialFiles, bool completedBefore)
    {
        string id = completedBefore ? "challenge_orbit" : C22ChallengeId;
        string[] completed = completedBefore ? new[] { C22ChallengeStepId, "step_10km" } : Array.Empty<string>();
        double baseline = income.Career.Funds;
        int missions = income.Career.CompletedMissions;
        var active = _challenge;
        C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Physics
            && C22Near(flight.Throttle, 0) && flight.Vessel.DeployedParachuteArea == 0
            && active.Id == id && active.State == ChallengeState.InProgress
            && _challengeProgress.IsCompleted(C22ChallengeId) == completedBefore
            && income.HasArmedLanding,
            "El choque necesita una mision armada y el desafio correcto, sin proteccion ni empuje");
        if (completedBefore)
        {
            C22RequireFlight(_challengeProgress.Challenges.Single(entry => entry.ChallengeId == C22ChallengeId)
                    .CompletedSteps!.SequenceEqual(completed),
                "La partida no llega al choque con los dos pasos de 10 km reales");
        }

        // Sin F ni correccion: se deja caer la misma nave fisica. El arnes
        // no destruye la nave, no cambia su estado y no pulsa guardado.
        for (int frames = 0; frames < 14_000 && flight.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);

        C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Destroyed
            && flight.LastDestruction == DestructionCause.Impact && flight.LastImpactSpeed > 5.0
            && _challenge.Id == id && _challenge.State == ChallengeState.Failed
            && _challengeProgress.IsFailed(id) && !_challengeProgress.IsCompleted(id)
            && !flight.LandingPaid && income.Career.Funds == baseline
            && income.Career.CompletedMissions == missions
            && _hud.MessageText != Hud.LandedPaidNotice(198, baseline + 198)
            && initialFiles.SequenceEqual(C22ProfileSnapshot(profile)),
            $"El impacto no destruyo sin pagar/fallar el desafio activo: {_challenge.State}; {C22RepeatState(flight)}");
        if (completedBefore)
        {
            var prior = _challengeProgress.Challenges.Single(entry => entry.ChallengeId == C22ChallengeId);
            C22RequireFlight(prior.Completed && !prior.Failed && prior.CompletedSteps!.SequenceEqual(completed),
                "Destruirse cambio un desafio ya completado");
        }

        GD.Print(FormattableString.Invariant(
            $"C22CRASHTST OUTCOME OK case={(completedBefore ? "completed" : "active")} failed={id} preserved={completedBefore} impact={flight.LastImpactSpeed:F3} funds={baseline:F0} missions={missions}"));
        if (System.Environment.GetEnvironmentVariable("ORS_CI_LOSS_RECOVERY") == "1")
            await CheckLossRecoveryAfterImpact(tree, profile);
    }
}
