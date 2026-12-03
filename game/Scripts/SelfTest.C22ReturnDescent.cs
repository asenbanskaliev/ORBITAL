using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private async Task C22CheckReturnDescent(
        SceneTree tree, FlightSimulator flight, FlightIncome income, string profile, string[] initialFiles)
    {
        const string id = "challenge_return";
        bool softReturn = System.Environment.GetEnvironmentVariable("ORS_CI_C22_SOFT_RETURN") == "1";
        double funds = income.Career.Funds;
        int missions = income.Career.CompletedMissions;
        C22RequireFlight(_sim == flight && flight.CurrentOrbit is { IsClosed: true }
            && _challenge.Id == id && _guidance is not null,
            "El regreso no inicio tras completar el desafio orbital real");
        C22TapFlightKey(Key.P);
        C22RequireFlight(!Piloting, "P no devolvio los mandos al jugador");
        await C22Wait(tree, 1);

        C22RequireFlight(_challenge.CompletedStepIds.SequenceEqual(new[] { "step_takeoff" }),
            "El desafio de regreso no registro la altura inicial de la nave orbital");
        double origin = flight.RigidBody.Position.AngleRadians;
        for (int frames = 0; frames < 600 && flight.Mode == FlightMode.Physics
            && _challenge.CompletedStepCount == 1; frames++)
            await C22Wait(tree, 1);
        double swept = System.Math.Abs(MathUtil.NormalizeAngle(flight.RigidBody.Position.AngleRadians - origin));
        double travelled = swept * flight.CurrentBody.Radius;
        C22RequireFlight(travelled >= 2_000.0
            && _challenge.CompletedStepIds.SequenceEqual(new[] { "step_takeoff", "step_downrange" }),
            $"No se cubrio el arco real antes del siguiente paso: arco={travelled:F3}");
        GD.Print(FormattableString.Invariant(
            $"C22RETURNTST ARC OK distance={travelled:F3} steps=2 altitude={flight.Altitude:F3}"));
        double? dryPeriapsis = C22DryReturnCandidateEnabled ? await C22PreflightOneDryCandidate(tree, flight) : null;

        static double PeriapsisAltitude(FlightSimulator sim) =>
            (sim.CurrentOrbit?.Periapsis ?? double.NaN) - sim.CurrentBody.Radius;
        static double RetrogradeError(FlightSimulator sim) =>
            MathUtil.NormalizeAngle(sim.RigidBody.Velocity.AngleRadians + System.Math.PI / 2.0 - sim.RigidBody.Angle);

        double periapsisBefore = PeriapsisAltitude(flight);
        double fuelBefore = flight.Vessel.FuelMass;
        C22RequireFlight(periapsisBefore > (flight.CurrentBody.Atmosphere?.Height ?? 0)
            && fuelBefore > 0.5 && C22Near(flight.Throttle, 0),
            "No hay orbita atmosfericamente segura, acelerador cerrado o reserva para el regreso");

        // Para el vuelo de contacto, entrar mas raso deja que el aire frene
        // antes de que la nave penetre en las capas mas densas.
        double targetPeriapsis = dryPeriapsis ?? (softReturn ? 22_000 : -5_000);
        Key? steering = null;
        bool throttlePressed = false;
        async Task AimOneFrame()
        {
            double error = RetrogradeError(flight) - 0.45 * flight.RigidBody.AngularVelocity;
            Key? next = error > 0.025 ? Key.A : error < -0.025 ? Key.D : null;
            if (next != steering)
            {
                if (steering is Key released)
                    C22Press(released, false);
                if (next is Key pressed)
                    C22Press(pressed, true);
                steering = next;
            }

            await C22Wait(tree, 1);
        }

        try
        {
            for (int frames = 0; frames < 960 && flight.Mode == FlightMode.Physics
                && (System.Math.Abs(RetrogradeError(flight)) > 0.045
                    || System.Math.Abs(flight.RigidBody.AngularVelocity) > 0.16); frames++)
                await AimOneFrame();
            C22RequireFlight(System.Math.Abs(RetrogradeError(flight)) <= 0.045
                && System.Math.Abs(flight.RigidBody.AngularVelocity) <= 0.16,
                $"A/D no alineo la nave al rumbo contrario: error={RetrogradeError(flight):F3}");

            C22Press(Key.W, true);
            throttlePressed = true;
            if (dryPeriapsis is not null)
            {
                // Una pulsacion corta deja el acelerador bajo para no
                // pasarse de la trayectoria al soltarlo con S.
                for (int frames = 0; frames < 6; frames++)
                    await AimOneFrame();
                C22Press(Key.W, false);
                throttlePressed = false;
            }

            for (int frames = 0; frames < (dryPeriapsis is null ? 420 : 1800)
                && flight.Mode == FlightMode.Physics && PeriapsisAltitude(flight) > targetPeriapsis; frames++)
                await AimOneFrame();
            C22Press(Key.W, false);
            throttlePressed = false;
            C22RequireFlight(PeriapsisAltitude(flight) <= targetPeriapsis
                && fuelBefore > flight.Vessel.FuelMass,
                $"El mando retrogrado no bajo el periapsis: peri={PeriapsisAltitude(flight):F3}; {C22RepeatState(flight)}");

            C22Press(Key.S, true);
            for (int frames = 0; frames < 80; frames++)
                await AimOneFrame();
            C22Press(Key.S, false);
        }
        finally
        {
            if (steering is Key held)
                C22Press(held, false);
            if (throttlePressed)
                C22Press(Key.W, false);
            C22Press(Key.S, false);
        }

        C22RequireFlight(C22Near(flight.Throttle, 0)
            && PeriapsisAltitude(flight) < (softReturn ? flight.CurrentBody.AtmosphereHeight : 0)
            && flight.AltitudeAboveSeaLevel > flight.CurrentBody.AtmosphereHeight,
            "El regreso no quedo en trayectoria de descenso atmosferico sin empuje");
        if (dryPeriapsis is not null)
            C22RequireFlight(PeriapsisAltitude(flight) >= dryPeriapsis.Value - 700
                && PeriapsisAltitude(flight) <= dryPeriapsis.Value && flight.Vessel.FuelMass >= 3.15,
                $"El periapsis/reserva se salió de la calibración: {PeriapsisAltitude(flight):F3}, fuel={flight.Vessel.FuelMass:F3}");
        GD.Print(FormattableString.Invariant(
            $"C22RETURNTST DEORBIT OK periBefore={periapsisBefore:F3} periAfter={PeriapsisAltitude(flight):F3} fuelBefore={fuelBefore:F3} fuelAfter={flight.Vessel.FuelMass:F3}"));

        double entryHeight = flight.CurrentBody.AtmosphereHeight - 1_000.0;
        for (int frames = 0; frames < 42_000 && flight.Mode == FlightMode.Physics
            && (flight.AltitudeAboveSeaLevel > entryHeight || flight.VerticalSpeed >= -10); frames++)
            await C22Wait(tree, 1);

        C22RequireFlight(_sim == flight && flight.Mode == FlightMode.Physics
            && flight.AltitudeAboveSeaLevel <= entryHeight && flight.VerticalSpeed < -10
            && _challenge.Id == id && _challenge.CompletedStepCount == 2
            && !_challengeProgress.IsCompleted(id) && !flight.LandingPaid
            && income.Career.Funds == funds && income.Career.CompletedMissions == missions
            && initialFiles.SequenceEqual(C22ProfileSnapshot(profile)),
            $"No se verifico el descenso atmosferico sin aterrizaje ni pago: {C22RepeatState(flight)}");
        GD.Print(FormattableString.Invariant(
            $"C22RETURNTST ENTRY OK height={flight.AltitudeAboveSeaLevel:F3} vertical={flight.VerticalSpeed:F3} steps=2 funds={funds:F0} missions={missions}"));
        if (softReturn)
            await C22CheckSoftReturn(tree, flight, income);
    }
}
