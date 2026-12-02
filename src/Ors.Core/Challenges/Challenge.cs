using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Core.Challenges;

/// <summary>Situación de un desafío en una partida.</summary>
public enum ChallengeState
{
    /// <summary>Empezó y todavía no se cumplió ni falló.</summary>
    InProgress,

    /// <summary>Todos los pasos se cumplieron en orden.</summary>
    Completed,

    /// <summary>La nave se destruyó antes de terminar.</summary>
    Failed,
}

/// <summary>
/// Desafío por pasos: una lista ordenada de condiciones medibles sobre el vuelo.
///
/// Se completa al cumplir todos los pasos en orden y falla si la nave se
/// destruye antes de terminar. El orden no es decorativo: un paso posterior no
/// se da por cumplido aunque la condición ya sea cierta, porque el desafío sólo
/// evalúa el paso pendiente más antiguo. Así "volver a la superficie" no se
/// cumple con una nave que nunca despegó, aunque esté apoyada en el suelo.
///
/// La instancia lleva el avance en memoria. Para persistirlo se usa
/// <see cref="ChallengeProgress"/>, y <see cref="ChallengeCatalog"/> entrega
/// instancias nuevas en cada llamada para que el avance de una partida no se
/// filtre a la siguiente.
/// </summary>
public sealed class Challenge
{
    private readonly ChallengeStep[] _steps;
    private int _nextStep;

    /// <param name="id">Identificador estable, sin espacios. Es la clave del progreso.</param>
    /// <param name="name">
    /// Clave de la tabla del nombre visible, en el idioma activo. El catálogo la
    /// deriva del identificador (<c>challenge.&lt;id&gt;.name</c>); si la clave no
    /// existe se devuelve el texto tal cual.
    /// </param>
    /// <param name="steps">Pasos en el orden en que hay que cumplirlos.</param>
    /// <param name="description">Clave de la tabla del resumen para el jugador.</param>
    public Challenge(string id, string name, IEnumerable<ChallengeStep> steps, string description = "")
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("El desafío necesita un identificador.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException($"El desafío '{id}' necesita un nombre visible.", nameof(name));
        }

        ArgumentNullException.ThrowIfNull(steps);

        ChallengeStep[] ordered = steps.ToArray();

        // Un desafío sin pasos se completaría solo con existir, y uno con pasos
        // repetidos no podría distinguir el avance guardado entre dos de ellos.
        if (ordered.Length == 0)
        {
            throw new ArgumentException($"El desafío '{id}' no tiene pasos que medir.", nameof(steps));
        }

        if (ordered.Any(step => step is null))
        {
            throw new ArgumentException($"El desafío '{id}' tiene un paso nulo.", nameof(steps));
        }

        if (ordered.Select(step => step.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != ordered.Length)
        {
            throw new ArgumentException($"El desafío '{id}' repite el identificador de un paso.", nameof(steps));
        }

        Id = id.Trim();
        NameKey = name.Trim();
        DescriptionKey = description.Trim();
        _steps = ordered;
    }

    /// <summary>Identificador estable del desafío.</summary>
    public string Id { get; }

    /// <summary>Clave de la tabla del nombre visible.</summary>
    public string NameKey { get; }

    /// <summary>Nombre visible en el idioma activo.</summary>
    public string Name => Localization.Get(NameKey);

    /// <summary>Clave de la tabla del resumen del objetivo.</summary>
    public string DescriptionKey { get; }

    /// <summary>Resumen del objetivo para el jugador, en el idioma activo.</summary>
    public string Description => Localization.Get(DescriptionKey);

    /// <summary>Pasos en el orden en que hay que cumplirlos.</summary>
    public IReadOnlyList<ChallengeStep> Steps => _steps;

    /// <summary>Situación actual del desafío.</summary>
    public ChallengeState State { get; private set; } = ChallengeState.InProgress;

    /// <summary>Cantidad de pasos cumplidos en orden desde el principio.</summary>
    public int CompletedStepCount => _nextStep;

    /// <summary>
    /// Identificadores de los pasos cumplidos, en orden. Es lo que se guarda en
    /// el progreso y lo que permite validar el orden al cargar un archivo.
    /// </summary>
    public IReadOnlyList<string> CompletedStepIds
        => _steps.Take(_nextStep).Select(step => step.Id).ToArray();

    /// <summary>
    /// Paso que falta cumplir, o nulo si el desafío ya terminó. Es el único paso
    /// que se evalúa en el siguiente <see cref="Update"/>.
    /// </summary>
    public ChallengeStep? NextStep
        => State is ChallengeState.InProgress && _nextStep < _steps.Length ? _steps[_nextStep] : null;

    /// <summary>Indica que se cumplieron todos los pasos en orden.</summary>
    public bool Completed => State is ChallengeState.Completed;

    /// <summary>Indica que la nave se destruyó antes de terminar.</summary>
    public bool Failed => State is ChallengeState.Failed;

    /// <summary>
    /// Siembra los pasos que ya venían cumplidos de un progreso guardado.
    ///
    /// Sólo acepta el prefijo exacto del catálogo: el paso de la posición i
    /// tiene que ser el paso i del desafío, igual que al validar
    /// <see cref="ChallengeProgress"/>. Un identificador ajeno, un paso
    /// salteado o una lista más larga que el desafío se rechazan enteros, sin
    /// dejar pasos a medio sembrar.
    ///
    /// Sembrar no revive un desafío terminado ni hace retroceder uno ya
    /// avanzado: el avance en memoria sólo crece. Devuelve verdadero cuando el
    /// desafío queda con los pasos sembrados, y cuando la lista completa el
    /// desafío lo marca como cumplido, que es lo que el HUD informa.
    /// </summary>
    /// <param name="completedStepIds">Pasos cumplidos en orden, desde el primero.</param>
    /// <exception cref="ArgumentNullException">La lista de pasos es nula.</exception>
    public bool TryRestore(IEnumerable<string> completedStepIds)
    {
        ArgumentNullException.ThrowIfNull(completedStepIds);

        string[] stored = completedStepIds.ToArray();

        if (stored.Length > _steps.Length)
        {
            return false;
        }

        for (int index = 0; index < stored.Length; index++)
        {
            if (!string.Equals(_steps[index].Id, stored[index], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        if (State is not ChallengeState.InProgress || stored.Length < _nextStep)
        {
            return false;
        }

        _nextStep = stored.Length;

        if (_nextStep == _steps.Length)
        {
            State = ChallengeState.Completed;
        }

        return true;
    }

    /// <summary>
    /// Mira el vuelo y avanza el desafío. Devuelve verdadero sólo si el estado
    /// cambió en esta llamada.
    ///
    /// Reglas: un desafío terminado (cumplido o fallido) ya no cambia, así que
    /// una nave que explota después de cumplir la misión no la arruina. La
    /// destrucción se revisa antes que los pasos, porque una nave destruida no
    /// puede terminar ningún objetivo. Y el avance es de a un paso por vez, en
    /// orden: un paso posterior nunca se consulta antes de que el anterior esté
    /// cumplido.
    /// </summary>
    /// <exception cref="ArgumentNullException">El vuelo es nulo.</exception>
    public bool Update(FlightSimulator flight)
    {
        ArgumentNullException.ThrowIfNull(flight);

        if (State is not ChallengeState.InProgress)
        {
            return false;
        }

        if (flight.Mode is FlightMode.Destroyed)
        {
            State = ChallengeState.Failed;
            return true;
        }

        bool changed = false;

        // El bucle sólo sirve para un vuelo que ya cumple dos pasos en el mismo
        // instante: se resuelven seguidos en vez de esperar un cuadro más. La
        // condición se sigue consultando en orden, así que el paso siguiente
        // jamás se da por cumplido antes que su anterior.
        while (_nextStep < _steps.Length && _steps[_nextStep].IsMet(flight))
        {
            _nextStep++;
            changed = true;
        }

        if (changed && _nextStep == _steps.Length)
        {
            State = ChallengeState.Completed;
        }

        return changed;
    }
}
