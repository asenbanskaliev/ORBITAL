namespace Ors.Core.Tutorials;

/// <summary>
/// Tutorial como lista ordenada de pasos.
///
/// Sólo se puede completar el paso actual, así que el orden no se puede saltar
/// ni desde la interfaz ni con una evaluación sobre el estado del juego. Los
/// pasos completados se guardan por identificador y nunca se vuelven a pedir.
/// </summary>
public sealed class Tutorial
{
    private readonly List<TutorialStep> _steps;
    private readonly HashSet<string> _completed = new(StringComparer.Ordinal);

    /// <summary>
    /// Construye el tutorial con sus pasos en orden. Exige al menos un paso,
    /// identificadores no vacíos, sin espacios y sin repeticiones: los
    /// identificadores son la clave con la que se marca lo completado.
    /// </summary>
    /// <exception cref="ArgumentException">La lista está vacía o un paso tiene un identificador inválido.</exception>
    public Tutorial(IEnumerable<TutorialStep> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);

        _steps = steps.ToList();
        if (_steps.Count == 0)
        {
            throw new ArgumentException("Un tutorial necesita al menos un paso.", nameof(steps));
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (TutorialStep step in _steps)
        {
            if (string.IsNullOrWhiteSpace(step.Id))
            {
                throw new ArgumentException("Hay un paso sin identificador.", nameof(steps));
            }

            if (step.Id.Any(char.IsWhiteSpace))
            {
                throw new ArgumentException(
                    $"El identificador '{step.Id}' no puede tener espacios.", nameof(steps));
            }

            if (!ids.Add(step.Id))
            {
                throw new ArgumentException(
                    $"El identificador '{step.Id}' está repetido.", nameof(steps));
            }
        }
    }

    /// <summary>Pasos en el orden publicado.</summary>
    public IReadOnlyList<TutorialStep> Steps => _steps;

    /// <summary>Primer paso sin completar, o nulo si el tutorial terminó.</summary>
    public TutorialStep? Current => _steps.FirstOrDefault(step => !_completed.Contains(step.Id));

    /// <summary>Indica si todos los pasos están completados.</summary>
    public bool IsComplete => Current is null;

    /// <summary>Identificadores de los pasos ya completados.</summary>
    public IReadOnlyCollection<string> CompletedStepIds => _completed;

    /// <summary>Indica si el paso indicado ya se completó.</summary>
    public bool IsCompleted(string? stepId)
        => stepId is not null && _completed.Contains(stepId);

    /// <summary>
    /// Completa el paso indicado sólo si es el actual. Devuelve falso sin tocar
    /// el tutorial cuando el paso no existe, ya está completado o todavía no es
    /// su turno.
    /// </summary>
    public bool TryComplete(string? stepId)
    {
        TutorialStep? current = Current;
        if (current is null || !string.Equals(current.Id, stepId, StringComparison.Ordinal))
        {
            return false;
        }

        _completed.Add(current.Id);
        return true;
    }
}
