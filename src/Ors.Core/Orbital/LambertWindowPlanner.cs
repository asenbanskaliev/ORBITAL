using Ors.Core.Numerics;

namespace Ors.Core.Orbital;

public readonly record struct LambertWindowCell(
    double DepartureTime, double ArrivalTime,
    double? DepartureDeltaV, double? ArrivalDeltaV, LambertRejection? Rejection)
{
    public double? TotalDeltaV => DepartureDeltaV + ArrivalDeltaV;
}

/// <summary>Malla de fechas coplanares para planificar encuentros, sin mutar el vuelo.</summary>
public static class LambertWindowPlanner
{
    public const int MaxSamplesPerAxis = 32;

    public static IReadOnlyList<LambertWindowCell> Scan(ConicOrbit ship, ConicOrbit target,
        double firstDeparture, double departureStep, int departures,
        double firstDuration, double durationStep, int durations, int direction)
    {
        ArgumentNullException.ThrowIfNull(ship);
        ArgumentNullException.ThrowIfNull(target);
        if (departures is < 1 or > MaxSamplesPerAxis || durations is < 1 or > MaxSamplesPerAxis
            || !double.IsFinite(firstDeparture) || !double.IsFinite(departureStep) || departureStep <= 0
            || !double.IsFinite(firstDuration) || firstDuration <= 0
            || !double.IsFinite(durationStep) || durationStep <= 0 || direction is not (1 or -1)
            || ship.GravitationalParameter != target.GravitationalParameter
            || !double.IsFinite(firstDeparture + (departures - 1) * departureStep
                + firstDuration + (durations - 1) * durationStep))
            throw new ArgumentOutOfRangeException(nameof(departures), "Malla de ventanas inválida o cuerpos centrales distintos.");

        var cells = new List<LambertWindowCell>(departures * durations);
        for (int i = 0; i < departures; i++)
        {
            double departure = firstDeparture + i * departureStep;
            var start = ship.StateAt(departure);
            for (int j = 0; j < durations; j++)
            {
                double duration = firstDuration + j * durationStep;
                double arrival = departure + duration;
                var end = target.StateAt(arrival);
                var result = LambertSolver.Solve(start.Position, end.Position, duration,
                    ship.GravitationalParameter, direction);
                if (result.Solution is { } transfer)
                    cells.Add(new(departure, arrival, (transfer.DepartureVelocity - start.Velocity).Magnitude,
                        (end.Velocity - transfer.ArrivalVelocity).Magnitude, null));
                else
                    cells.Add(new(departure, arrival, null, null, result.Rejection));
            }
        }
        return cells;
    }
}
