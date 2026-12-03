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

    private async Task<double> C22WaitForDryPass(SceneTree tree, FlightSimulator flight)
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
        double chosenPeriapsis = double.NaN;

        // Proyeccion de terreno a partir de una lectura de la orbita actual.
        // Las conicas hipoteticas no se aplican al vuelo ni cuentan como
        // resultado: solo el contacto del juego decide el caso.
        for (double delay = 12; delay < orbit.Period; delay += 16)
        {
            OrbitalState state = orbit.StateAt(now + delay);
            if (state.Position.Magnitude < earth.Radius + 36_000)
                continue;
            foreach (double wantedHeight in new[] { -10_000.0, 0.0, 8_000.0, 14_000.0, 20_000.0 })
            {
                double targetPeriapsis = earth.Radius + wantedHeight;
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
                    // La aproximacion medida en Godot avanza 0,866 rad desde
                    // el cruce balistico. Buscar terreno tambien a ambos lados.
                    double offset = 0.58 + i * 0.038;
                    double sample = MathUtil.PositiveAngle(entry + direction * offset);
                    if (!_system.IsWaterAt(earth, sample))
                        score += 1 + (offset is >= 0.78 and <= 0.98 ? 7 : 0);
                }
                // A igualdad de terreno, evita una espera innecesaria.
                score -= delay * 0.0001 + System.Math.Abs(wantedHeight) * 0.0003;
                if (score > chosenScore)
                {
                    chosenScore = score;
                    chosenTime = state.Time;
                    entryAngle = entry;
                    chosenPeriapsis = wantedHeight;
                }
            }
        }
        C22RequireFlight(double.IsFinite(chosenTime) && chosenScore >= 10.0,
            $"No se encontro una franja seca razonable desde esta orbita: {chosenScore:F2}");
        GD.Print(FormattableString.Invariant(
            $"C22DRYTST PLAN delay={chosenTime - now:F1} entryForecast={entryAngle:F6} score={chosenScore:F2} periTarget={chosenPeriapsis:F0}"));

        // El jugador puede avanzar la costa con T; se usan solo los pasos
        // de fisica y R vuelve a tiempo real antes de usar los motores.
        for (int i = 0; i < System.Math.Min(3, Warp.MaxPhysicsIndex); i++)
            C22TapFlightKey(Key.T);
        C22RequireFlight(Warp.IsPhysicsMode && Warp.Speed > 1,
            "T no activo la aceleracion fisica prevista");
        for (int frames = 0; frames < 35_000 && flight.Mode == FlightMode.Physics
            && flight.Time < chosenTime; frames++)
            await C22Wait(tree, 1);
        C22TapFlightKey(Key.R);
        await C22Wait(tree, 1);
        C22RequireFlight(flight.Mode == FlightMode.Physics && Warp.Index == 0
            && flight.Time >= chosenTime && flight.Time - chosenTime < 1.0
            && flight.AltitudeAboveSeaLevel > 35_000 && flight.CurrentOrbit is { IsClosed: true },
            "El paso elegido no se alcanzo en orbita real y a tiempo normal");
        GD.Print(FormattableString.Invariant(
            $"C22DRYTST BURN WINDOW OK longitude={flight.RigidBody.Position.AngleRadians:F6} height={flight.AltitudeAboveSeaLevel:F3}"));
        return chosenPeriapsis;
    }
}
