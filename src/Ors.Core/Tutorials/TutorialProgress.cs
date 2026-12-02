using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ors.Core.Tutorials;

/// <summary>Causa por la que un progreso de tutoriales no se puede cargar.</summary>
public sealed class TutorialException : Exception
{
    public TutorialException(string message) : base(message)
    {
    }

    public TutorialException(string message, Exception inner) : base(message, inner)
    {
    }
}

/// <summary>
/// Progreso persistente de los tutoriales: qué tutoriales se completaron.
///
/// Usa el mismo formato JSON legible que la carrera y las partidas. Al cargar
/// valida la versión y cada identificador contra los tutoriales que existen, de
/// modo que un archivo editado a mano no pueda marcar como completado un
/// tutorial inventado. Los identificadores se guardan en su forma canónica y sin
/// repeticiones.
/// </summary>
public sealed class TutorialProgress
{
    /// <summary>Versión del formato. Cambia cuando el formato deja de ser compatible.</summary>
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    /// <summary>Tutoriales que existen, en su forma canónica.</summary>
    private static readonly string[] KnownTutorials = { BuildTutorial.TutorialId, FlightTutorial.TutorialId };

    /// <summary>Versión del formato guardado.</summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>
    /// Identificadores canónicos de los tutoriales completados. Se serializa
    /// como lista para que el archivo se lea y se edite a mano.
    /// </summary>
    public List<string> CompletedTutorials { get; set; } = new();

    /// <summary>Serializa el progreso completo a JSON indentado.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, Options);

    /// <summary>
    /// Reconstruye el progreso desde JSON, validando versión, lista e
    /// identificadores de tutorial.
    /// </summary>
    /// <param name="json">Texto del archivo de progreso.</param>
    /// <exception cref="TutorialException">El archivo no es válido o nombra un tutorial que no existe.</exception>
    public static TutorialProgress FromJson(string json)
    {
        TutorialProgress? stored;
        try
        {
            stored = JsonSerializer.Deserialize<TutorialProgress>(json, Options);
        }
        catch (JsonException error)
        {
            throw new TutorialException("El progreso de tutoriales no es JSON válido.", error);
        }

        if (stored is null)
        {
            throw new TutorialException("El progreso de tutoriales está vacío.");
        }

        if (stored.Version != CurrentVersion)
        {
            throw new TutorialException(
                $"Versión de progreso de tutoriales {stored.Version} no soportada (se esperaba {CurrentVersion}).");
        }

        if (stored.CompletedTutorials is null)
        {
            throw new TutorialException("El progreso de tutoriales no tiene lista de tutoriales completados.");
        }

        // Se arma un progreso nuevo en lugar de completar el deserializado: si el
        // archivo falla a mitad de la lista, no queda un objeto a medio validar.
        var progress = new TutorialProgress { Version = CurrentVersion };

        foreach (string? tutorialId in stored.CompletedTutorials)
        {
            if (string.IsNullOrWhiteSpace(tutorialId))
            {
                throw new TutorialException("El progreso de tutoriales tiene un tutorial completado sin identificador.");
            }

            try
            {
                progress.Complete(tutorialId);
            }
            catch (TutorialException error)
            {
                throw new TutorialException(
                    $"El progreso de tutoriales marca como completado el tutorial '{tutorialId}', que no existe.",
                    error);
            }
        }

        return progress;
    }

    /// <summary>
    /// Indica si el tutorial está completado. La comparación ignora mayúsculas
    /// y minúsculas porque la entrada del jugador y los archivos viejos pueden
    /// traer otra grafía.
    /// </summary>
    public bool IsCompleted(string? tutorialId)
        => !string.IsNullOrWhiteSpace(tutorialId)
           && CompletedTutorials.Any(id => string.Equals(id, tutorialId, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Marca un tutorial como completado. Es la única puerta de entrada a la
    /// lista: exige que el identificador corresponda a un tutorial existente, lo
    /// guarda en su forma canónica y devuelve falso sin duplicar cuando ya estaba.
    /// </summary>
    /// <exception cref="TutorialException">El identificador no corresponde a ningún tutorial.</exception>
    public bool Complete(string tutorialId)
    {
        string canonical = CanonicalId(tutorialId);

        if (IsCompleted(canonical))
        {
            return false;
        }

        CompletedTutorials.Add(canonical);
        return true;
    }

    private static string CanonicalId(string tutorialId)
    {
        if (string.IsNullOrWhiteSpace(tutorialId))
        {
            throw new TutorialException("El identificador del tutorial está vacío.");
        }

        foreach (string known in KnownTutorials)
        {
            if (string.Equals(known, tutorialId, StringComparison.OrdinalIgnoreCase))
            {
                return known;
            }
        }

        throw new TutorialException($"El tutorial '{tutorialId}' no existe.");
    }
}
