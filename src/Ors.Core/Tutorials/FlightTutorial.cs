using Ors.Core.Physics;

namespace Ors.Core.Tutorials;

/// <summary>
/// Tutorial de vuelo: despegue, ascenso, separación de etapa y regreso.
///
/// El orden de los pasos es lo único que exige haber subido antes de dar el
/// regreso por cumplido: <see cref="Evaluate"/> sólo completa el paso actual,
/// así que <c>landed</c> nunca se evalúa mientras <c>altitude</c> esté
/// pendiente. El paso <c>landed</c> sólo mira si la nave ya está en el suelo.
/// </summary>
public static class FlightTutorial
{
    /// <summary>Identificador estable del tutorial de vuelo.</summary>
    public const string TutorialId = "flight";

    /// <summary>Altura mínima, en metros, que exige el paso de ascenso.</summary>
    public const double MinimumAltitude = 1_000.0;

    // El cohete nuevo se inicializa a 0,5 m para asentarse sobre el suelo.
    private const double LiftOffClearance = 2.0;

    /// <summary>Crea el tutorial con los cuatro pasos de vuelo.</summary>
    public static Tutorial Create() => new(new[]
    {
        TutorialStep.For(TutorialId, "launch"),
        TutorialStep.For(TutorialId, "altitude"),
        TutorialStep.For(TutorialId, "stage"),
        TutorialStep.For(TutorialId, "landed"),
    });

    /// <summary>
    /// Completa en orden todos los pasos que el vuelo ya cumple y devuelve el
    /// mismo tutorial actualizado. Se detiene en el primer paso pendiente.
    /// </summary>
    public static Tutorial Evaluate(Tutorial tutorial, FlightSimulator simulator)
    {
        ArgumentNullException.ThrowIfNull(tutorial);
        ArgumentNullException.ThrowIfNull(simulator);

        if (simulator.Mode == FlightMode.Destroyed)
            return tutorial;

        while (tutorial.Current is { } step && IsSatisfied(step.Id, simulator))
        {
            if (!tutorial.TryComplete(step.Id))
            {
                break;
            }
        }

        return tutorial;
    }

    private static bool IsSatisfied(string stepId, FlightSimulator simulator)
        => stepId switch
        {
            "launch" => simulator.Mode is (FlightMode.Physics or FlightMode.OnRails)
                && simulator.Altitude >= LiftOffClearance,
            "altitude" => simulator.Altitude > MinimumAltitude,
            "stage" => simulator.Vessel.ActiveStageIndex > 0,
            "landed" => simulator.Mode is FlightMode.Landed or FlightMode.Splashed,
            _ => false,
        };
}
