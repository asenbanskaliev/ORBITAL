using Ors.Core.Text;

namespace Ors.Core.Tutorials;

/// <summary>
/// Paso de un tutorial: identificador estable, título corto y la indicación que
/// ve el jugador. El orden lo fija la lista del tutorial, no el paso.
///
/// El texto no se guarda acá: el paso guarda la clave de la tabla y la resuelve
/// al leerla. Así un cambio de idioma se ve en el renglón siguiente sin volver a
/// armar el tutorial, y el mismo paso no puede mostrar dos redacciones.
/// </summary>
public sealed record TutorialStep
{
    /// <summary>Identificador estable, sin espacios. Es lo que se completa.</summary>
    public required string Id { get; init; }

    /// <summary>Clave de la tabla del título corto.</summary>
    public required string TitleKey { get; init; }

    /// <summary>Clave de la tabla de lo que tiene que hacer el jugador.</summary>
    public required string HintKey { get; init; }

    /// <summary>Título corto en el idioma activo.</summary>
    public string Title => Localization.Get(TitleKey);

    /// <summary>
    /// Qué tiene que hacer el jugador para cumplir el paso, en el idioma activo.
    /// </summary>
    public string Hint => Localization.Get(HintKey);

    /// <summary>
    /// Paso de un tutorial con sus dos claves derivadas del identificador:
    /// <c>tutorial.&lt;tutorial&gt;.&lt;paso&gt;.title</c> y
    /// <c>tutorial.&lt;tutorial&gt;.&lt;paso&gt;.help</c>.
    ///
    /// Es el único sitio que arma ese esquema. Si cada tutorial escribiera sus
    /// claves a mano, un paso nuevo podría quedar sin fila en la tabla y el
    /// jugador leería la clave en pantalla.
    /// </summary>
    public static TutorialStep For(string tutorialId, string stepId) => new()
    {
        Id = stepId,
        TitleKey = $"tutorial.{tutorialId}.{stepId}.title",
        HintKey = $"tutorial.{tutorialId}.{stepId}.help",
    };
}
