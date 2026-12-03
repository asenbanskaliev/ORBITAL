using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Challenges;
using Ors.Core.Numerics;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Editor
{
    internal void C22LaunchSavedN9Design()
    {
        C22Assert(_vessel.Validate().IsValid
            && _vessel.Parts.Any(p => p.Definition.Id == "engine_hawk")
            && _vessel.Parts.Any(p => p.Definition.Id == "parachute_2x1"),
            "El editor no reabrió el diseño real guardado al preparar la órbita");
        C22Key(Key.Enter);
    }
}

public partial class Main
{
    internal async Task C22CheckHardContact(SceneTree tree, bool unprotected, bool softControl)
    {
        const string id = "challenge_return";
        const string landingStep = "step_landing";
        const string softStep = "step_soft_touch";
        double chosenPitch = 0.32;
        double descentTarget = softControl ? -3.2 : -8.5;
        FlightSimulator flight = _sim;
        FlightIncome income = _income ?? throw new InvalidOperationException("Falta la carrera real");
        double initialFunds = income.Career.Funds;
        int initialMissions = income.Career.CompletedMissions;
        // Ni F5 ni F9 en este proceso: los retos anteriores vienen del perfil
        // realmente guardado, pero la nave fue lanzada nueva por el editor.
        C22RequireFlight(flight.Time < 2 && flight.Altitude < 1_000
            && _challengeProgress.IsCompleted(C22ChallengeId) && _challengeProgress.IsCompleted("challenge_orbit")
            && _challenge.Id == id && _challenge.CompletedStepCount == 0,
            "El vuelo nuevo no cargó legítimamente Regreso pendiente");
        for (int i = 0; i < 180 && flight.Mode == FlightMode.Physics; i++)
            await C22Wait(tree, 1);
        C22RequireFlight(flight.Mode == FlightMode.Landed && !flight.LandingPaid,
            $"La nave no partió de terreno seco real: {C22RepeatState(flight)}");
        Challenge active = _challenge;
        ChallengeStep soft = active.Steps.Single(x => x.Id == softStep);
        await C22Hold(this, tree, Key.W, 50);
        C22TapFlightKey(Key.Enter);
        C22RequireFlight(flight.Mode == FlightMode.Physics && flight.Throttle >= 0.63,
            "Enter/W no iniciaron un despegue manual");
        Key? steering = null;
        Key? flare = null;
        double? anchor = null;
        double arc = 0;
        double peak = 0;
        async Task Observe(double targetTilt)
        {
            double vertical = flight.RigidBody.Position.AngleRadians - Math.PI / 2;
            double error = MathUtil.NormalizeAngle(flight.RigidBody.Angle - vertical - targetTilt)
                + 0.4 * flight.RigidBody.AngularVelocity;
            Key? next = error < -0.025 ? Key.A : error > 0.025 ? Key.D : null;
            if (next != steering)
            {
                if (steering is Key released) C22Press(released, false);
                if (next is Key pushed) C22Press(pushed, true);
                steering = next;
            }
            await C22Wait(tree, 1);
            C22RequireFlight(_sim == flight, "El recorrido cambió de nave activa");
            peak = Math.Max(peak, flight.Altitude);
            if (anchor is null && active.CompletedStepCount >= 1)
            {
                anchor = flight.RigidBody.Position.AngleRadians;
                GD.Print(FormattableString.Invariant($"C22N9TST TAKEOFF height={flight.Altitude:F3}"));
            }
            if (anchor is double point)
                arc = Math.Max(arc, Math.Abs(MathUtil.NormalizeAngle(flight.RigidBody.Position.AngleRadians - point))
                    * flight.CurrentBody.Radius);
        }

        try
        {
            for (int i = 0; i < 5400 && flight.Mode == FlightMode.Physics
                && flight.Altitude < 1_800; i++)
                await Observe(flight.Altitude > 220 ? chosenPitch : 0);
            C22RequireFlight(flight.Altitude >= 1_800 && flight.Mode == FlightMode.Physics
                && active.CompletedStepCount >= 1,
                $"No llegó a la altura de corte: arc={arc:F2} {C22RepeatState(flight)}");
            C22Press(Key.S, true);
            for (int i = 0; i < 80 && flight.Mode == FlightMode.Physics; i++)
                await Observe(0);
            C22Press(Key.S, false);
            C22RequireFlight(C22Near(flight.Throttle, 0), "S no cortó el empuje");
            bool deployed = false;
            bool priorMeasured = false;
            bool lastApproachDry = false;
            for (int i = 0; i < 12000 && flight.Mode == FlightMode.Physics; i++)
            {
                if (!priorMeasured && active.NextStep?.Id == landingStep)
                {
                    priorMeasured = true;
                    GD.Print(FormattableString.Invariant(
                        $"C22N9TST PRIOR OK arc={arc:F3} height={flight.Altitude:F3} softPending=True"));
                }
                if (!unprotected && !deployed && priorMeasured && flight.VerticalSpeed < -10
                    && flight.Altitude <= 320 && ParachuteRules.CanDeploy(flight).CanDeploy)
                {
                    C22TapFlightKey(Key.F);
                    deployed = flight.Vessel.DeployedParachuteArea > 0;
                    C22RequireFlight(deployed, "F no desplegó el paracaídas del jugador");
                }
                if (!unprotected && deployed && flight.Altitude <= 105)
                {
                    // Frenada manual W/S: el paracaídas solo dio 25 m/s, con
                    // pérdida de la nave. Solo cambia el ritmo de descenso entre
                    // el caso duro y su control, no el umbral del simulador.
                    var body = flight.RigidBody;
                    double gravity = flight.ContactGravityMagnitudeAt(body.Position);
                    double correction = Math.Clamp(1.25 * (descentTarget - flight.VerticalSpeed), -8, 14);
                    double force = flight.Vessel.ActiveThrust * MathUtil.G0;
                    C22RequireFlight(force > 0 && flight.Vessel.HasReachableFuel, "La frenada no dispone del motor del vuelo");
                    double target = Math.Clamp(Math.Max(0, gravity + correction) * body.Mass / force, 0, 0.45);
                    Key? nextFlare = flight.Throttle < target - 0.010 ? Key.W
                        : flight.Throttle > target + 0.010 ? Key.S : null;
                    if (nextFlare != flare)
                    {
                        if (flare is Key previous) C22Press(previous, false);
                        if (nextFlare is Key next) C22Press(next, true);
                        flare = nextFlare;
                    }
                    if (i % 60 == 0)
                        GD.Print(FormattableString.Invariant(
                            $"C22N9TST FLARE altitude={flight.Altitude:F3} vertical={flight.VerticalSpeed:F3} targetThrottle={target:F3} throttle={flight.Throttle:F3}"));
                }
                lastApproachDry = !_system.IsWaterAt(flight.CurrentBody, flight.RigidBody.Position.AngleRadians);
                if (i % 600 == 0)
                    GD.Print(FormattableString.Invariant(
                        $"C22N9TST APPROACH arc={arc:F3} current={active.NextStep?.Id} dry={lastApproachDry} {C22RepeatState(flight)}"));
                await Observe(0);
            }
            await C22Wait(tree, 2);
            bool dry = !_system.IsWaterAt(flight.CurrentBody, flight.RigidBody.Position.AngleRadians);
            C22RequireFlight(priorMeasured && arc >= 2_000 && peak >= 1_000 && flight.CurrentBody.CodeName == "Earth"
                && lastApproachDry && dry && flight.LastImpactSpeed > 0
                && (softControl ? flight.LastImpactSpeed <= 5.0 && soft.IsMet(flight)
                    : flight.LastImpactSpeed > 5.0 && !soft.IsMet(flight) && !_challengeProgress.IsCompleted(id))
                && _challengeProgress.IsCompleted(C22ChallengeId) && _challengeProgress.IsCompleted("challenge_orbit"),
                $"No hay contacto terrestre probado con los pasos previos: dry={dry} arc={arc:F3} peak={peak:F3} steps={string.Join(',', active.CompletedStepIds)}; {C22RepeatState(flight)}");
            if (unprotected)
                C22RequireFlight(flight.Mode == FlightMode.Destroyed && flight.LastDestruction == DestructionCause.Impact
                    && active.State == ChallengeState.Failed && _challengeProgress.IsFailed(id)
                    && !flight.LandingPaid && income.Career.Funds == initialFunds
                    && income.Career.CompletedMissions == initialMissions,
                    $"El choque sin F no destruyó por impacto sin premio: {C22RepeatState(flight)}");
            else if (softControl)
                C22RequireFlight(deployed && flight.Mode == FlightMode.Landed
                    && active.State == ChallengeState.Completed && active.NextStep is null
                    && active.CompletedStepIds.SequenceEqual(new[] { "step_takeoff", "step_downrange", landingStep, softStep })
                    && _challengeProgress.IsCompleted(id) && _challengeProgress.CompletedSteps(id) == 4
                    && flight.LandingPaid && income.Career.Funds == initialFunds + 198
                    && income.Career.CompletedMissions == initialMissions + 1,
                    $"El control no completó Regreso o concedió un premio distinto de la misión ordinaria: {C22RepeatState(flight)}");
            else
                C22RequireFlight(deployed && flight.Mode == FlightMode.Landed
                    && active.State == ChallengeState.InProgress && active.NextStep?.Id == softStep
                    && active.CompletedStepIds.SequenceEqual(new[] { "step_takeoff", "step_downrange", landingStep })
                    && _challengeProgress.CompletedSteps(id) == 3
                    && income.Career.CompletedMissions - initialMissions is 0 or 1,
                    $"El golpe con F no quedó seco con paso suave pendiente: {C22RepeatState(flight)}");
            GD.Print(FormattableString.Invariant(
                $"C22N9TST OUTCOME OK case={(unprotected ? "unprotected" : softControl ? "soft" : "hard")} body=Earth dry=True arc={arc:F3} peak={peak:F3} impact={flight.LastImpactSpeed:F3} mode={flight.Mode} state={active.State} soft={soft.IsMet(flight)} steps={active.CompletedStepCount} funds={initialFunds:F0}->{income.Career.Funds:F0} missions={initialMissions}->{income.Career.CompletedMissions}"));
        }
        finally
        {
            if (steering is Key held) C22Press(held, false);
            if (flare is Key throttle) C22Press(throttle, false);
            C22Press(Key.S, false);
        }
    }
}
