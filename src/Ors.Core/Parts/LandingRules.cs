namespace Ors.Core.Parts;

/// <summary>
/// Reglas de las patas de aterrizaje.
///
/// La pata se reconoce por su identificador y su categoría, no por una tabla
/// lateral: el id es el dato que viaja al archivo de piezas y al guardado, igual
/// que en <see cref="Physics.BaseRules.IsBaseModule"/> y
/// <see cref="Physics.TractionRules.IsWheel"/>.
///
/// Ésta es la única mecánica que tiene la pata: absorber parte del impacto del
/// contacto. Cuando el jugador compra el aterrizaje de precisión, la tolerancia
/// de choque de la pata se escala con <see cref="EffectiveCrashTolerance"/>; el
/// resto de las piezas conserva la suya. Una pata más tolerante no vuelve más
/// frágil al tanque que lleva encima.
/// </summary>
public static class LandingRules
{
    /// <summary>Prefijo de los identificadores de pata de aterrizaje del catálogo.</summary>
    public const string IdPrefix = "landing_";

    /// <summary>Indica si la definición es una pata de aterrizaje.</summary>
    /// <remarks>
    /// Se exige además la categoría <see cref="PartCategory.Utility"/>: un id
    /// que empiece con el prefijo en otra categoría no es una pata.
    /// </remarks>
    public static bool IsLandingGear(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return definition.Category == PartCategory.Utility
               && definition.Id.StartsWith(IdPrefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Tolerancia de choque efectiva de una pieza al aplicarle un multiplicador.
    ///
    /// Sólo las patas de aterrizaje se escalan; cualquier otra pieza devuelve la
    /// tolerancia del catálogo intacta. Un multiplicador igual a 1 deja la
    /// tolerancia nominal de la pata, de modo que sin la mejora el número del
    /// catálogo sigue siendo el que vale.
    /// </summary>
    /// <param name="definition">Pieza que recibe el impacto.</param>
    /// <param name="multiplier">Factor de tolerancia; 1 es la tolerancia nominal.</param>
    public static double EffectiveCrashTolerance(PartDefinition definition, double multiplier)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return IsLandingGear(definition)
            ? definition.CrashTolerance * multiplier
            : definition.CrashTolerance;
    }
}
