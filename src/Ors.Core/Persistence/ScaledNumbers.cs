using Ors.Core.Parts;

namespace Ors.Core.Persistence;

/// <summary>
/// Cifras propias de una pieza: las que su instancia lleva cuando el catalogo no
/// las describe.
///
/// El editor coloca cada pieza como una copia escalada del catalogo
/// (<see cref="Ors.Core.Career.DifficultyPreset.Apply"/>) y esa copia vive en la
/// instancia, no en el catalogo. El archivo guarda el identificador y, cuando
/// difieren, las dos cifras que un preset cambia: el ISP y la masa seca. Asi una
/// pieza sin escala propia no escribe nada y un plano de Normal o Dificil ocupa
/// los mismos bytes que antes de que este dato existiera.
///
/// Es un unico duenio para las dos rutas que lo escriben y lo leen (el diseno y
/// la partida): si la regla viviera en cada una, un cambio en una dejaria a la
/// otra guardando otra cosa con el mismo nombre de campo.
/// </summary>
internal static class ScaledNumbers
{
    /// <summary>
    /// Cifras propias de la definicion, o <c>(null, null)</c> cuando son las del
    /// catalogo.
    ///
    /// Una definicion que no esta en el catalogo tampoco las escribe: la carga ya
    /// la rechaza por su identificador, y guardar cifras de una pieza que no se
    /// puede reconstruir solo agrandaria el archivo.
    /// </summary>
    public static (double? Isp, double? DryMass) Of(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        PartDefinition? catalog = PartCatalog.Find(definition.Id);

        if (catalog is null)
        {
            return (null, null);
        }

        if (catalog.Isp.Equals(definition.Isp) && catalog.DryMass.Equals(definition.DryMass))
        {
            return (null, null);
        }

        return (definition.Isp, definition.DryMass);
    }

    /// <summary>
    /// Definicion del catalogo con las cifras propias que traia el archivo. Sin
    /// cifras guardadas devuelve la definicion del catalogo tal cual, que es lo
    /// que hacia esta capa antes de que el dato existiera.
    /// </summary>
    public static PartDefinition With(PartDefinition catalog, double? isp, double? dryMass)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        if (isp is null && dryMass is null)
        {
            return catalog;
        }

        return catalog with
        {
            Isp = isp ?? catalog.Isp,
            DryMass = dryMass ?? catalog.DryMass,
        };
    }

    /// <summary>
    /// Motivo por el que las cifras guardadas no se pueden usar, o cadena vacia
    /// cuando son validas.
    ///
    /// Una cifra negativa rompe la masa o el consumo y una no finita contamina el
    /// vuelo para siempre, con el mismo criterio que las cantidades por recurso.
    /// Lo no finito si llega desde un archivo: un desbordamiento como <c>1e400</c>
    /// es un numero JSON valido y el lector lo convierte en infinito. Los
    /// literales <c>NaN</c> e <c>Infinity</c> no llegan hasta aca porque no son
    /// JSON y el lector los rechaza como archivo invalido antes de que exista un
    /// numero que revisar (<c>EscalaPersistidaTests</c> fija las dos salidas).
    /// La regla vive aca y cada lector la convierte a su propia excepcion: el
    /// diseno habla de un plano y la partida de una partida.
    /// </summary>
    public static string ErrorOf(double? isp, double? dryMass)
    {
        if (isp is double storedIsp && (!double.IsFinite(storedIsp) || storedIsp < 0.0))
        {
            return "tiene un ISP propio que no es un numero finito y no negativo";
        }

        if (dryMass is double storedMass && (!double.IsFinite(storedMass) || storedMass < 0.0))
        {
            return "tiene una masa seca propia que no es un numero finito y no negativo";
        }

        return string.Empty;
    }
}
