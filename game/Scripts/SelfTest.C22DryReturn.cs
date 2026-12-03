using System;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    private static bool C22DryReturnEnabled =>
        System.Environment.GetEnvironmentVariable("ORS_CI_C22_DRY_RETURN") == "1";

    private async Task C22WaitForDryPass(SceneTree tree, FlightSimulator flight)
    {
        ConicOrbit orbit = flight.CurrentOrbit
            ?? throw new InvalidOperationException("No hay trayectoria para buscar terreno seco");
        var earth = flight.CurrentBody;
        C22RequireFlight(orbit.IsClosed && earth.CodeName == "Earth" && orbit.Period > 0,
            "Hace falta la orbita real de Earth");
        double direction = System.Math.Sign(Vec2d.Cross(flight.RigidBody.Position, flight.RigidBody.Velocity));
        double atmosphere = earth.AtmosphereHeight;
        double chosenTime = double.NaN;
        double entryAngle = double.NaN;
        double chosenScore = double.NegativeInfinity;
        double now = flight.Time;
        double targetPeriapsis = earth.Radius + 14_000;

        // Proyeccion de terreno a partir de una lectura de la orbita actual.
        // Las conicas hipoteticas no se aplican al vuelo ni cuentan como
        // resultado: solo el contacto del juego decide el caso.
        for (double delay = 12; delay < orbit.Period; delay += 20)
        {
            OrbitalState state = orbit.StateAt(now + delay);
            if (state.Position.Magnitude < earth.Radius + 52_000)
                continue;
            double low = 0;
            double high = 0.28 * state.Velocity.Magnitude;
            ConicOrbit? planned = null;
            for (int i = 0; i < 22; i++)
            {
                double retro = (low + high) * 0.5;
                var velocity = state.Velocity - state.Velocity.Normalized * retro;
                ConicOrbit? test = ConicOrbit.TryCreate(new OrbitalState(state.Time, state.Position, velocity), earth.Mass);
                if (test is null || !test.IsClosed || test.Periapsis > targetPeriapsis)
                {
                    low = retro;
                }
                else
                {
                    high = retro;
                    planned = test;
                }
            }
            if (planned is not { IsClosed: true })
                continue;

            double entry = double.NaN;
            for (double dt = 2; dt < planned.Period && dt < 2_000; dt += 4)
            {
                Vec2d predicted = planned.PositionAt(state.Time + dt);
                if (predicted.Magnitude < earth.Radius + atmosphere - 1_000)
                {
                    entry = predicted.AngleRadians;
                    break;
                }
            }
            if (!double.IsFinite(entry))
                continue;

            double score = 0;
            for (int i = 0; i <= 16; i++)
            {
                double offset = 0.12 + i * 0.045;
                double sample = entry + direction * offset;
                if (!_system.IsWaterAt(earth, sample))
                    score += 1 + (offset is >= 0.28 and <= 0.67 ? 2 : 0);
            }
            // A igualdad de terreno, evita una espera innecesaria.
            score -= delay * 0.0001;
            if (score > chosenScore)
            {
                chosenScore = score;
                chosenTime = state.Time;
                entryAngle = entry;
            }
        }
        C22RequireFlight(double.IsFinite(chosenTime) && chosenScore >= 19.0,
            $"No se encontro una franja seca razonable desde esta orbita: {chosenScore:F2}");
        GD.Print(FormattableString.Invariant(
            $"C22DRYTST PLAN delay={chosenTime - now:F1} entryForecast={entryAngle:F6} score={chosenScore:F2}"));

        // El jugador puede avanzar la costa con T; se usan solo los pasos
        // de fisica y R vuelve a tiempo real antes de usar los motores.
        for (int i = 0; i < System.Math.Min(3, flight.Warp.MaxPhysicsIndex); i++)
            C22TapFlightKey(Key.T);
        C22RequireFlight(flight.Warp.IsPhysicsMode && flight.Warp.Speed > 1,
            "T no activo la aceleracion fisica prevista");
        for (int frames = 0; frames < 35_000 && flight.Mode == FlightMode.Physics
            && flight.Time < chosenTime; frames++)
            await C22Wait(tree, 1);
        C22TapFlightKey(Key.R);
        await C22Wait(tree, 1);
        C22RequireFlight(flight.Mode == FlightMode.Physics && flight.Warp.Index == 0
            && flight.Time >= chosenTime && flight.Time - chosenTime < 1.0
            && flight.AltitudeAboveSeaLevel > 50_000 && flight.CurrentOrbit is { IsClosed: true },
            "El paso elegido no se alcanzo en orbita real y a tiempo normal");
        GD.Print(FormattableString.Invariant(
            $"C22DRYTST BURN WINDOW OK longitude={flight.RigidBody.Position.AngleRadians:F6} height={flight.AltitudeAboveSeaLevel:F3}"));
    }
}
