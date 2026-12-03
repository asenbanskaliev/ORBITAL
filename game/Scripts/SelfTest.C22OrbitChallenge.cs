using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private async Task C22CheckPlayerOrbitChallenge(
        SceneTree tree, FlightSimulator flight, FlightIncome income, string profile, string[] initialFiles)
    {
        const string id = "challenge_orbit";
        const string heightStep = "step_40km";
        const string orbitStep = "step_orbit";
        const string next = "challenge_return";
        double balance = income.Career.Funds;
        int missions = income.Career.CompletedMissions;
        double first = 0;
        double peak = flight.Altitude;
        C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Physics && !Piloting
            && _challenge.Id == id && _challenge.CompletedStepCount == 0,
            "El desafio orbital debe comenzar con la nave real y sin pasos");

        // P es el control del piloto de ascenso del juego. No se toca el
        // simulador ni se usa salto orbital/warp; se observa la trayectoria.
        C22TapFlightKey(Key.P);
        C22RequireFlight(Piloting && _guidance is not null, "P no activo el piloto normal de ascenso");

        // La costa anterior a circularizar dura mas de 300 s simulados.
        for (int frames = 0; frames < 36_000 && flight.Mode == FlightMode.Physics
            && !_challengeProgress.IsCompleted(id); frames++)
        {
            await C22Wait(tree, 1);
            peak = System.Math.Max(peak, flight.Altitude);
            int steps = _challengeProgress.CompletedSteps(id);
            C22RequireFlight(_sim == flight && income.Career.Funds == balance
                && income.Career.CompletedMissions == missions && !flight.LandingPaid
                && (peak >= 40_000.0 || steps == 0),
                "El ascenso orbital cambio la nave/saldo o adelanto el hito de 40 km");
            if (frames % 600 == 0)
                GD.Print(FormattableString.Invariant(
                    $"C22ORBITTST ASCENT t={flight.Time:F1} phase={_guidance?.Phase} peri={flight.CurrentOrbit?.Periapsis - flight.CurrentBody.Radius:F3} apo={flight.CurrentOrbit?.Apoapsis - flight.CurrentBody.Radius:F3} {C22RepeatState(flight)}"));
            if (first == 0 && steps > 0)
            {
                first = flight.Altitude;
                var entry = _challengeProgress.Challenges.Single(item => item.ChallengeId == id);
                C22RequireFlight(first >= 40_000.0 && entry.CompletedSteps is not null
                    && entry.CompletedSteps[0] == heightStep
                    && initialFiles.SequenceEqual(C22ProfileSnapshot(profile)),
                    "Los 40 km no completaron el primer paso orbital sin escribir la carrera");
                GD.Print(FormattableString.Invariant(
                    $"C22ORBITTST HEIGHT OK height={first:F3} steps={steps} funds={balance:F0} missions={missions}"));
            }
        }

        double clearance = System.Math.Max(1_000.0, flight.CurrentBody.Atmosphere?.Height ?? 0.0);
        double periapsis = (flight.CurrentOrbit?.Periapsis ?? 0) - flight.CurrentBody.Radius;
        var completed = _challengeProgress.Challenges.SingleOrDefault(entry => entry.ChallengeId == id);
        C22RequireFlight(first >= 40_000.0 && flight.CurrentOrbit is { IsClosed: true }
            && periapsis > clearance && completed is { Completed: true, CompletedSteps: not null }
            && completed.CompletedSteps.SequenceEqual(new[] { heightStep, orbitStep })
            && _challenge.Id == next && income.Career.Funds == balance && income.Career.CompletedMissions == missions
            && initialFiles.SequenceEqual(C22ProfileSnapshot(profile)),
            $"No se valido la orbita cerrada sobre la atmosfera: pico={peak:F3}, peri={periapsis:F3}, minimo={clearance:F3}, pasos={_challengeProgress.CompletedSteps(id)}; {C22RepeatState(flight)}");
        GD.Print(FormattableString.Invariant(
            $"C22ORBITTST COMPLETE OK peri={periapsis:F3} min={clearance:F3} next={_challenge.Id} funds={balance:F0} missions={missions}"));
        if (System.Environment.GetEnvironmentVariable("ORS_CI_C22_ORDER_PHASE") == "prepare")
            C22SaveOrderPrerequisites(flight);
        if (System.Environment.GetEnvironmentVariable("ORS_CI_C22_RETURN") == "1")
            await C22CheckReturnDescent(tree, flight, income, profile, initialFiles);
        if (System.Environment.GetEnvironmentVariable("ORS_CI_FIRST_MOON_LEG") == "1")
            await C22ProbeFirstMoonLeg(tree, flight);
    }
}
