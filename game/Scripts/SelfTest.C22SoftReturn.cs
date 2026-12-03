using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Persistence;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private async Task C22CheckSoftReturn(SceneTree tree, FlightSimulator flight, FlightIncome income)
    {
        const string id = "challenge_return";
        double initialFunds = income.Career.Funds;
        int initialMissions = income.Career.CompletedMissions;
        string design = File.ReadAllText(GameFlow.DesignPath);
        string initialCareer = File.ReadAllText(GameFlow.CareerPath);
        string initialChallenge = File.ReadAllText(GameFlow.ChallengePath);
        C22RequireFlight(_challenge.Id == id && _challenge.CompletedStepCount == 2
            && flight.Mode == FlightMode.Physics && flight.Vessel.FuelMass > 0
            && flight.Vessel.Parts.Any(p => p.Attached && p.Definition.Id == "heat_shield_2x1"),
            "No hay entrada real ni reserva para el contacto del regreso");

        // Alinear el escudo con el aire de entrada usando los mandos
        // normales, sin escribir actitud ni temperatura en el simulador.
        Key? heatSteer = null;
        try
        {
            for (int frames = 0; frames < 30_000 && flight.Mode == FlightMode.Physics
                && !(flight.Altitude <= 2_000.0 && flight.VerticalSpeed < -10
                    && ParachuteRules.CanDeploy(flight).CanDeploy); frames++)
            {
                var body = flight.RigidBody;
                Vec2d air = CoRotation.AirRelativeVelocity(flight.CurrentBody, body.Position, body.Velocity);
                double error = MathUtil.NormalizeAngle(air.AngleRadians - System.Math.PI / 2.0 - body.Angle);
                double predict = error - 0.45 * body.AngularVelocity;
                Key? next = predict > 0.014 ? Key.A : predict < -0.014 ? Key.D : null;
                if (next != heatSteer)
                {
                    if (heatSteer is Key released)
                        C22Press(released, false);
                    if (next is Key pressed)
                        C22Press(pressed, true);
                    heatSteer = next;
                }

                await C22Wait(tree, 1);
                if (frames % 900 == 0)
                    GD.Print(FormattableString.Invariant(
                        $"C22SOFTRETURNTST REENTRY t={flight.Time:F1} heat={flight.PeakTemperature:F1} alignment={error:F3} {C22RepeatState(flight)}"));
            }
        }
        finally
        {
            if (heatSteer is Key held)
                C22Press(held, false);
        }
        C22RequireFlight(flight.Mode == FlightMode.Physics && flight.Altitude > 0
            && !(flight.Altitude > 2_000.0) && ParachuteRules.CanDeploy(flight).CanDeploy,
            $"No hubo aproximacion segura para F: calor={flight.PeakTemperature:F1}; {C22RepeatState(flight)}");
        C22TapFlightKey(Key.F);
        C22RequireFlight(flight.Vessel.DeployedParachuteArea > 0,
            "F no abrio el paracaidas durante el retorno");
        GD.Print(FormattableString.Invariant(
            $"C22SOFTRETURNTST CHUTE OK height={flight.Altitude:F3} fuel={flight.Vessel.FuelMass:F3}"));

        Key? turn = null;
        Key? throttle = null;
        static void UseKey(ref Key? previous, Key? next)
        {
            if (previous == next)
                return;
            if (previous is Key released)
                C22Press(released, false);
            if (next is Key pressed)
                C22Press(pressed, true);
            previous = next;
        }

        try
        {
            for (int frames = 0; frames < 24_000 && flight.Mode == FlightMode.Physics; frames++)
            {
                var body = flight.RigidBody;
                Vec2d up = body.Position.Normalized;
                Vec2d right = up.Perpendicular;
                Vec2d air = CoRotation.AirRelativeVelocity(flight.CurrentBody, body.Position, body.Velocity);
                double vertical = Vec2d.Dot(air, up);
                double horizontal = Vec2d.Dot(air, right);
                double height = flight.Altitude;
                double gravity = flight.ContactGravityMagnitudeAt(body.Position);
                double target = -System.Math.Clamp(height * 0.23, 3.3, 15.0);
                double verticalCorrection = System.Math.Clamp(1.15 * (target - vertical), -8.0, 13.0);
                double crossCorrection = System.Math.Clamp(-0.75 * horizontal, -3.5, 3.5);
                Vec2d desired = up * System.Math.Max(2.0, gravity + verticalCorrection) + right * crossCorrection;
                double attitude = height > 160 ? up.AngleRadians : desired.AngleRadians;
                double wantedAngle = attitude - System.Math.PI / 2.0;
                double tilt = MathUtil.NormalizeAngle(wantedAngle - body.Angle);
                double lookAhead = tilt - 0.45 * body.AngularVelocity;
                UseKey(ref turn, lookAhead > 0.018 ? Key.A : lookAhead < -0.018 ? Key.D : null);

                // Throttle through W/S as the player does. Far from contact
                // las campanas frenan; el motor solo actua en la aproximacion.
                double fullForce = flight.Vessel.ActiveThrust * MathUtil.G0;
                double requested =
                    height <= 110 && System.Math.Abs(tilt) <= 0.65 && fullForce > 0
                    ? System.Math.Clamp(desired.Magnitude * body.Mass / fullForce, 0, 0.38)
                    : 0.0;
                UseKey(ref throttle, flight.Throttle < requested - 0.012 ? Key.W
                    : flight.Throttle > requested + 0.012 ? Key.S : null);
                if (frames % 420 == 0 || height < 30 && frames % 60 == 0)
                {
                    bool water = _system.IsWaterAt(flight.CurrentBody, body.Position.AngleRadians);
                    GD.Print(FormattableString.Invariant(
                        $"C22SOFTRETURNTST APPROACH h={height:F3} vertical={vertical:F3} horizontal={horizontal:F3} fuel={flight.Vessel.FuelMass:F3} throttle={flight.Throttle:F3} water={water} longitude={body.Position.AngleRadians:F6}"));
                }
                await C22Wait(tree, 1);
            }
        }
        finally
        {
            UseKey(ref turn, null);
            UseKey(ref throttle, null);
        }

        double contactAngle = flight.RigidBody.Position.AngleRadians;
        bool dryContact = !_system.IsWaterAt(flight.CurrentBody, contactAngle);
        GD.Print(FormattableString.Invariant($"C22DRYONETST CONTACT TERRAIN longitude={contactAngle:F6} dry={dryContact} parts={flight.Vessel.Parts.Count(part => part.Attached)} fuel={flight.Vessel.FuelMass:F3}"));
        var progress = _challengeProgress.Challenges.Single(entry => entry.ChallengeId == id);
        GD.Print(FormattableString.Invariant(
            $"C22SOFTRETURNTST CONTACT mode={flight.Mode} body={flight.CurrentBody.CodeName} impact={flight.LastImpactSpeed:F3} steps={progress.CompletedSteps?.Count} funds={income.Career.Funds:F0} missions={income.Career.CompletedMissions}; {C22RepeatState(flight)}"));
        // El tramo de agua se conserva para N8. El candidato a tierra exige
        // modo y cuatro pasos reales; no equipara el impacto suave en agua.
        string[] steps = C22DryReturnCandidateEnabled
            ? new[] { "step_takeoff", "step_downrange", "step_landing", "step_soft_touch" }
            : new[] { "step_takeoff", "step_downrange" };
        C22RequireFlight(_sim == flight
            && flight.Mode == (C22DryReturnCandidateEnabled ? FlightMode.Landed : FlightMode.Splashed)
            && flight.CurrentBody.CodeName == "Earth" && flight.LastImpactSpeed > 0 && flight.LastImpactSpeed <= 5.0
            && (C22DryReturnCandidateEnabled ? dryContact : _challenge.Id == id)
            && progress.Completed == C22DryReturnCandidateEnabled
            && progress.CompletedSteps is not null && progress.CompletedSteps.SequenceEqual(steps),
            "El contacto no coincide con el terreno y los pasos que exige la ruta");

        const double normalLandingReward = 198;
        var disk = CareerState.FromJson(File.ReadAllText(GameFlow.CareerPath));
        C22RequireFlight(income.Career.Funds == initialFunds + normalLandingReward
            && income.Career.CompletedMissions == initialMissions + 1
            && disk.Funds == income.Career.Funds && disk.CompletedMissions == income.Career.CompletedMissions
            && File.ReadAllText(GameFlow.CareerPath + PlayerFile.BackupSuffix) == initialCareer
            && File.ReadAllText(GameFlow.ChallengePath) == initialChallenge && !File.Exists(GameFlow.SavePath)
            && design == File.ReadAllText(GameFlow.DesignPath),
            "El regreso pago algo distinto del aterrizaje normal o guardo el desafio por su cuenta");
        GD.Print(FormattableString.Invariant(
            $"C22SOFTRETURNTST {(C22DryReturnCandidateEnabled ? "DRY" : "SPLASH")} OK impact={flight.LastImpactSpeed:F3} landingReward={normalLandingReward:F0} challengeReward=0 funds={disk.Funds:F0} missions={disk.CompletedMissions}"));
        if (SelfTest.HasFlag(Menu.Phase1ExportRouteFlag) && C22DryReturnCandidateEnabled)
            GD.Print($"PHASE1EXETST COMPLETE OK pid={System.Environment.ProcessId} start=menu finish=Earth/Landed");
    }
}
