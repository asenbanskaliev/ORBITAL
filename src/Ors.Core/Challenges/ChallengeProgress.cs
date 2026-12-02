using System.Text.Json;
using System.Text.Json.Serialization;
using Ors.Core.Persistence;
using Ors.Core.Physics;

namespace Ors.Core.Challenges;

/// <summary>Causa por la que un progreso de desafíos no se puede cargar o guardar.</summary>
public sealed class ChallengeException : Exception
{
    public ChallengeException(string message) : base(message)
    {
    }

    public ChallengeException(string message, Exception inner) : base(message, inner)
    {
    }
}

/// <summary>
/// Progreso persistente de los desafíos: qué pasos se cumplieron en cada uno y
/// si terminó cumplido o fallido.
///
/// Sigue la disciplina de <c>CareerUpgrades</c>: el archivo se valida entero
/// contra el catálogo antes de tocar nada, los identificadores se guardan en su
/// forma canónica y lo que se rechaza no deja el progreso a medio aplicar.
///
/// El invariante central es el orden. Cada entrada guarda los pasos cumplidos
/// como una lista que tiene que ser el prefijo exacto de los pasos del desafío:
/// el archivo no puede decir que se cumplió el tercer paso sin el primero y el
/// segundo, ni saltarse uno intermedio. Además, "completo" exige todos los pasos
/// y falla si el archivo dice lo contrario en cualquiera de las dos direcciones.
/// </summary>
public sealed class ChallengeProgress
{
    /// <summary>Versión del formato. Cambia cuando el formato deja de ser compatible.</summary>
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    /// <summary>Versión del formato guardado.</summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>Una entrada por desafío empezado, en el orden en que se empezaron.</summary>
    public List<Entry> Challenges { get; set; } = new();

    /// <summary>Serializa el progreso completo a JSON indentado.</summary>
    public string ToJson()
    {
        // Se escribe la versión vigente aunque el objeto venga de un archivo
        // viejo: lo que se guarda es el formato actual, no el que se leyó.
        var file = new ChallengeProgress
        {
            Version = CurrentVersion,
            Challenges = Challenges,
        };

        return JsonSerializer.Serialize(file, Options);
    }

    /// <summary>
    /// Reconstruye el progreso desde JSON, validando versión, identificadores,
    /// duplicados y el orden de los pasos cumplidos.
    /// </summary>
    /// <param name="json">Texto del archivo de progreso.</param>
    /// <exception cref="ChallengeException">El archivo no es válido o contradice el catálogo.</exception>
    public static ChallengeProgress FromJson(string json)
    {
        ChallengeProgress? stored;
        try
        {
            stored = JsonSerializer.Deserialize<ChallengeProgress>(json, Options);
        }
        catch (JsonException error)
        {
            throw new ChallengeException("El progreso de desafíos no es JSON válido.", error);
        }

        if (stored is null)
        {
            throw new ChallengeException("El progreso de desafíos está vacío.");
        }

        if (stored.Version != CurrentVersion)
        {
            throw new ChallengeException(
                $"Versión de progreso de desafíos {stored.Version} no soportada (se esperaba {CurrentVersion}).");
        }

        if (stored.Challenges is null)
        {
            throw new ChallengeException("El progreso de desafíos no tiene lista de desafíos.");
        }

        // Se arma un progreso nuevo en lugar de completar el deserializado: si
        // una entrada falla a mitad, no queda un objeto a medio validar.
        var progress = new ChallengeProgress { Version = CurrentVersion };

        foreach (Entry? entry in stored.Challenges)
        {
            if (entry is null)
            {
                throw new ChallengeException("El progreso de desafíos tiene una entrada vacía.");
            }

            if (string.IsNullOrWhiteSpace(entry.ChallengeId))
            {
                throw new ChallengeException("El progreso de desafíos tiene una entrada sin identificador de desafío.");
            }

            if (progress.Find(entry.ChallengeId) is not null)
            {
                throw new ChallengeException(
                    $"El progreso de desafíos repite el desafío '{entry.ChallengeId}'.");
            }

            progress.Challenges.Add(BuildEntry(entry.ChallengeId, entry.CompletedSteps, entry.Completed, entry.Failed));
        }

        return progress;
    }

    /// <summary>
    /// Reconstruye el progreso desde el archivo, avisando si hubo que usar el
    /// respaldo (item 709). La recuperacion la decide
    /// <see cref="PlayerFile.Read"/> con <see cref="FromJson"/> como validador.
    /// </summary>
    public static ChallengeProgress LoadFile(string path, out bool fromBackup)
        => PlayerFile.Read(path, FromJson, out fromBackup);

    /// <summary>Entrada del desafío, o nulo si nunca se empezó. Ignora mayúsculas y minúsculas.</summary>
    public Entry? Find(string? challengeId)
    {
        if (string.IsNullOrWhiteSpace(challengeId))
        {
            return null;
        }

        return Challenges.FirstOrDefault(entry =>
            string.Equals(entry.ChallengeId, challengeId, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Indica si el desafío está marcado como cumplido.</summary>
    /// <remarks>Se queda; la pantalla de desafíos debe leer el progreso guardado en vez de <c>Challenge.Completed</c>.</remarks>
    public bool IsCompleted(string? challengeId) => Find(challengeId) is { Completed: true };

    /// <summary>Indica si el desafío está marcado como fallido.</summary>
    /// <remarks>Se queda; la pantalla de desafíos debe leer el progreso guardado en vez de <c>Challenge.Failed</c>.</remarks>
    public bool IsFailed(string? challengeId) => Find(challengeId) is { Failed: true };

    /// <summary>Cantidad de pasos cumplidos del desafío; cero si no se empezó.</summary>
    public int CompletedSteps(string? challengeId) => Find(challengeId)?.CompletedSteps?.Count ?? 0;

    /// <summary>
    /// Avanza un desafío contra el vuelo y guarda su estado en el progreso.
    /// Devuelve verdadero sólo si el desafío cambió en esta llamada, igual que
    /// <see cref="Challenge.Update"/>.
    ///
    /// La entrada se reescribe siempre desde el estado del desafío, nunca al
    /// revés: el archivo no puede desviarse del vuelo. El desafío tiene que ser
    /// del catálogo, porque la validación al cargar exige que todo lo guardado
    /// se pueda volver a resolver contra él.
    /// </summary>
    /// <exception cref="ArgumentNullException">El desafío o el vuelo son nulos.</exception>
    /// <exception cref="ChallengeException">El desafío no existe en el catálogo.</exception>
    public bool Track(Challenge challenge, FlightSimulator flight)
    {
        ArgumentNullException.ThrowIfNull(challenge);
        ArgumentNullException.ThrowIfNull(flight);

        bool advanced = challenge.Update(flight);
        Challenge canonical = Canonical(challenge.Id);
        Entry entry = BuildEntry(canonical, challenge.CompletedStepIds, challenge.Completed, challenge.Failed);

        int index = Challenges.FindIndex(stored =>
            string.Equals(stored.ChallengeId, entry.ChallengeId, StringComparison.OrdinalIgnoreCase));

        if (index < 0)
        {
            Challenges.Add(entry);
        }
        else
        {
            Challenges[index] = entry;
        }

        return advanced;
    }

    private static Challenge Canonical(string challengeId)
    {
        try
        {
            return ChallengeCatalog.Require(challengeId);
        }
        catch (KeyNotFoundException error)
        {
            throw new ChallengeException(
                $"El progreso de desafíos nombra el desafío '{challengeId}', que no existe.", error);
        }
    }

    private static Entry BuildEntry(
        string challengeId,
        IReadOnlyList<string>? stepIds,
        bool completed,
        bool failed)
        => BuildEntry(Canonical(challengeId), stepIds, completed, failed);

    private static Entry BuildEntry(
        Challenge challenge,
        IReadOnlyList<string>? stepIds,
        bool completed,
        bool failed)
    {
        if (stepIds is null)
        {
            throw new ChallengeException(
                $"El progreso del desafío '{challenge.Id}' no tiene lista de pasos cumplidos.");
        }

        if (completed && failed)
        {
            throw new ChallengeException(
                $"El progreso del desafío '{challenge.Id}' está cumplido y fallido a la vez.");
        }

        var validated = new List<string>(stepIds.Count);

        for (int index = 0; index < stepIds.Count; index++)
        {
            string? stepId = stepIds[index];

            if (string.IsNullOrWhiteSpace(stepId))
            {
                throw new ChallengeException(
                    $"El progreso del desafío '{challenge.Id}' tiene un paso sin identificador.");
            }

            // El orden es el invariante del archivo: el paso de la posición i
            // sólo puede estar cumplido si es el paso i del desafío. Un archivo
            // retocado a mano no puede adelantar un paso ni saltear uno
            // intermedio, igual que el vuelo no puede.
            if (index >= challenge.Steps.Count
                || !string.Equals(challenge.Steps[index].Id, stepId, StringComparison.OrdinalIgnoreCase))
            {
                throw new ChallengeException(
                    $"El progreso del desafío '{challenge.Id}' cumple el paso '{stepId}' fuera de orden.");
            }

            validated.Add(challenge.Steps[index].Id);
        }

        // La marca de completo tiene que coincidir con los pasos: si no, el
        // archivo estaría afirmando dos cosas distintas a la vez.
        if (completed && validated.Count != challenge.Steps.Count)
        {
            throw new ChallengeException(
                $"El progreso del desafío '{challenge.Id}' está cumplido con {validated.Count} de {challenge.Steps.Count} pasos.");
        }

        if (!completed && validated.Count == challenge.Steps.Count)
        {
            throw new ChallengeException(
                $"El progreso del desafío '{challenge.Id}' cumple todos sus pasos pero no está marcado como cumplido.");
        }

        return new Entry
        {
            ChallengeId = challenge.Id,
            CompletedSteps = validated,
            Completed = completed,
            Failed = failed,
        };
    }

    /// <summary>
    /// Estado guardado de un desafío. Es público porque es lo que se serializa,
    /// pero sólo se construye validado desde <see cref="FromJson"/> y
    /// <see cref="Track"/>.
    /// </summary>
    public sealed class Entry
    {
        /// <summary>Identificador canónico del desafío.</summary>
        public string ChallengeId { get; set; } = "";

        /// <summary>Identificadores de los pasos cumplidos, en orden y sin huecos.</summary>
        public List<string>? CompletedSteps { get; set; } = new();

        /// <summary>Indica que se cumplieron todos los pasos.</summary>
        public bool Completed { get; set; }

        /// <summary>Indica que la nave se destruyó antes de terminar.</summary>
        public bool Failed { get; set; }
    }
}
