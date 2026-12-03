using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    internal async Task C22CheckTenKilometreChallenge(SceneTree tree)
    {
        const string secondStep = "step_10km";
        const string nextChallenge = "challenge_orbit";
        FlightSimulator flight = _sim;
        FlightIncome income = _income ?? throw new InvalidOperationException("No se cargo la carrera para el desafio");
        string profile = System.Environment.GetEnvironmentVariable("ORS_CI_C22_PROFILE")!;
        string[] initialFiles = C22ProfileSnapshot(profile);
        double initialFunds = income.Career.Funds;
        int initialMissions = income.Career.CompletedMissions;

        for (int frames = 0; frames < 180 && flight.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);
        C22RequireFlight(flight.Mode == FlightMode.Landed && _challenge.Id == C22ChallengeId
            && _challenge.CompletedStepCount == 0 && !income.HasArmedLanding,
            "El desafio debe comenzar sin pasos en la plataforma real");
        bool thermalSetup = System.Environment.GetEnvironmentVariable("ORS_CI_C22_SOFT_RETURN") == "1";
        bool lunarLanding = System.Environment.GetEnvironmentVariable("ORS_CI_MOON_LANDING") == "1";
        C22RequireFlight(initialFunds == (lunarLanding ? 480 : thermalSetup ? 315 : 635) && initialMissions == 0 && File.Exists(GameFlow.CareerPath),
            "La carrera del ascenso no conserva las compras reales del editor");
        await C22Hold(this, tree, Key.W, lunarLanding ? 57 : 50);
        C22RequireFlight(lunarLanding ? flight.Throttle is >= 0.72 and <= 0.81
            : flight.Throttle is >= 0.63 and <= 0.70,
            "W no ajusto el acelerador para dar margen al ascenso");
        int expectedEngines = lunarLanding ? 6
            : System.Environment.GetEnvironmentVariable("ORS_CI_MOON_RESERVE_DESIGN") == "1" ? 2 : 1;
        string expectedEngine = lunarLanding ? "engine_frontier" : "engine_hawk";
        C22TapFlightKey(Key.Enter);
        C22RequireFlight(flight.Mode == FlightMode.Physics
            && flight.Vessel.Parts.Count(part => part.Attached && part.Definition.Id == expectedEngine && part.EngineOn) == expectedEngines,
            "Enter no inicio el ascenso real con el motor centrado");

        Key? steer = null;
        double firstAltitude = 0;
        double peak = flight.Altitude;
        void RequireNoReward()
        {
            C22RequireFlight(income.Career.Funds == initialFunds
                && income.Career.CompletedMissions == initialMissions && !flight.LandingPaid
                && _hud.MessageText != Hud.LandedPaidNotice(198, initialFunds + 198),
                "El desafio adelanto un premio de aterrizaje o cambio el saldo");
        }

        try
        {
            for (int frames = 0; frames < 9000 && flight.Mode == FlightMode.Physics
                && !_challengeProgress.IsCompleted(C22ChallengeId); frames++)
            {
                C22SteerForAscent(flight, ref steer);
                await C22Wait(tree, 1);
                peak = System.Math.Max(peak, flight.Altitude);
                int progress = _challengeProgress.CompletedSteps(C22ChallengeId);
                int expected = peak < 5_000.0 ? 0 : peak < 10_000.0 ? 1 : 2;
                C22RequireFlight(_sim == flight && progress == expected,
                    $"Pasos fuera de orden durante ascenso: alt={flight.Altitude}, pasos={progress}");
                RequireNoReward();
                if (frames % 600 == 0)
                    GD.Print(FormattableString.Invariant(
                        $"C22TENKMTST ASCENT t={flight.Time:F1} throttle={flight.Throttle:F3} {C22RepeatState(flight)}"));
                if (progress == 1 && firstAltitude == 0)
                {
                    firstAltitude = flight.Altitude;
                    C22RequireFlight(C22ChallengeStepInMemory(expected: true)
                        && initialFiles.SequenceEqual(C22ProfileSnapshot(profile)),
                        "5 km no activo solamente el primer paso en memoria");
                    GD.Print(FormattableString.Invariant(
                        $"C22TENKMTST FIRST OK height={firstAltitude:F3} progress={C22ChallengeStepId} funds={income.Career.Funds:F0}"));
                }
            }

            var done = _challengeProgress.Challenges.Single(entry => entry.ChallengeId == C22ChallengeId);
            C22RequireFlight(firstAltitude >= 5_000.0 && firstAltitude < 10_000.0
                && flight.Mode == FlightMode.Physics && flight.Altitude >= 10_000.0
                && done.Completed && done.CompletedSteps is not null
                && done.CompletedSteps.SequenceEqual(new[] { C22ChallengeStepId, secondStep })
                && _challenge.Id == nextChallenge && _challenge.CompletedStepCount == 0,
                $"No se valido el desafio de 10 km ni el relevo; pico={peak:F3}, {C22RepeatState(flight)}");
            double completionAltitude = flight.Altitude;
            if (steer is Key heldAtCompletion)
            {
                C22Press(heldAtCompletion, false);
                steer = null;
            }

            await C22Hold(this, tree, Key.S, 80);
            RequireNoReward();
            C22RequireFlight(initialFiles.SequenceEqual(C22ProfileSnapshot(profile))
                // La compra termica escribe una vez el archivo vacio; el vuelo
                // no puede alterarlo (ya incluido en la huella de initialFiles).
                && (thermalSetup || !File.Exists(GameFlow.ChallengePath)) && income.HasArmedLanding,
                "Completar el desafio escribio la carrera o pago antes de aterrizar");
            GD.Print(FormattableString.Invariant(
                $"C22TENKMTST COMPLETE OK height={completionAltitude:F3} next={_challenge.Id} funds={income.Career.Funds:F0} missions={income.Career.CompletedMissions} persisted=False"));
            if (System.Environment.GetEnvironmentVariable("ORS_CI_C22_CRASH_CASE") == "completed")
                await C22CheckCrashOutcome(tree, flight, income, profile, initialFiles, completedBefore: true);
            if (System.Environment.GetEnvironmentVariable("ORS_CI_C22_ORBIT") == "1")
                await C22CheckPlayerOrbitChallenge(tree, flight, income, profile, initialFiles);
        }
        finally
        {
            if (steer is Key held)
                C22Press(held, false);
        }
    }
}
