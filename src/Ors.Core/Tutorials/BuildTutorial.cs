using Ors.Core.Parts;

namespace Ors.Core.Tutorials;

/// <summary>
/// Tutorial de construcción: guía al jugador nuevo desde una nave vacía hasta
/// una nave válida.
///
/// Cada paso se evalúa contra la nave y sólo avanza el actual, así que el
/// tutorial no se puede adelantar. <see cref="Evaluate"/> completa en orden
/// todos los pasos que ya se cumplen, de modo que el tutorial avanza solo
/// mientras el jugador construye.
/// </summary>
public static class BuildTutorial
{
    /// <summary>Identificador estable del tutorial de construcción.</summary>
    public const string TutorialId = "build";

    /// <summary>Crea el tutorial con los cinco pasos de construcción.</summary>
    public static Tutorial Create() => new(new[]
    {
        TutorialStep.For(TutorialId, "command"),
        TutorialStep.For(TutorialId, "tank"),
        TutorialStep.For(TutorialId, "engine"),
        TutorialStep.For(TutorialId, "parachute"),
        TutorialStep.For(TutorialId, "valid"),
    });

    /// <summary>
    /// Completa en orden todos los pasos que la nave ya cumple y devuelve el
    /// mismo tutorial actualizado. Se detiene en el primer paso pendiente, así
    /// que un paso posterior nunca se completa antes que uno anterior.
    /// </summary>
    public static Tutorial Evaluate(Tutorial tutorial, Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(tutorial);
        ArgumentNullException.ThrowIfNull(vessel);

        while (tutorial.Current is { } step && IsSatisfied(step.Id, vessel))
        {
            if (!tutorial.TryComplete(step.Id))
            {
                break;
            }
        }

        return tutorial;
    }

    private static bool IsSatisfied(string stepId, Vessel vessel) => stepId switch
    {
        "command" => HasCategory(vessel, PartCategory.Command),
        "tank" => HasCategory(vessel, PartCategory.FuelTank),
        "engine" => HasCategory(vessel, PartCategory.Engine),
        "parachute" => vessel.Parts.Any(p => p.Attached && p.Definition.HasParachute),
        "valid" => vessel.Validate().IsValid,
        _ => false,
    };

    private static bool HasCategory(Vessel vessel, PartCategory category)
        => vessel.Parts.Any(part => part.Attached && part.Definition.Category == category);
}
