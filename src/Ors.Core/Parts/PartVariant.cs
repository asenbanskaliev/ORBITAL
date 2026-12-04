using Ors.Core.Career;

namespace Ors.Core.Parts;

/// <summary>
/// Una variante concreta de una pieza base: la misma pieza ofrecida en otro
/// tamaño, con su propia masa, capacidad y precio.
///
/// En la obra de referencia cada pieza declara <c>variants[]</c> con un coste
/// propio, y el paquete de piezas vende el mismo tanque en longitudes
/// distintas. Acá la variante es la vista comercial de una
/// <see cref="PartDefinition"/> del catálogo: no agrega datos nuevos, sólo los
/// agrupa y les adjunta el precio.
///
/// Unidades: dimensiones en unidades de rejilla (1 unidad = 1 metro), masa y
/// capacidad de combustible en toneladas, coste en créditos.
/// </summary>
public sealed record PartVariant
{
    /// <summary>Identificador de la variante, igual al de su pieza en el catálogo.</summary>
    public required string Id { get; init; }

    /// <summary>
    /// Identificador de la pieza base de la familia: la variante más chica por
    /// volumen, ya ordenada. Se copia a todas las variantes para nombrar la
    /// familia; la agrupación usa el prefijo del id y la categoría, no este
    /// campo.
    /// </summary>
    public required string BasePartId { get; init; }

    /// <summary>Nombre visible de la variante.</summary>
    public required string DisplayName { get; init; }

    /// <summary>Ancho en unidades de rejilla.</summary>
    public double Width { get; init; } = 1.0;

    /// <summary>Alto en unidades de rejilla.</summary>
    public double Height { get; init; } = 1.0;

    /// <summary>Precio de la variante en créditos. Sale de <see cref="CareerRules.PriceOf"/>.</summary>
    public int Cost { get; init; }

    /// <summary>Masa en seco, sin combustible.</summary>
    public double DryMass { get; init; }

    /// <summary>
    /// Capacidad de combustible en toneladas, o <c>null</c> cuando la pieza no
    /// almacena combustible. Es la diferencia que hace que dos variantes del
    /// mismo tamaño no rindan lo mismo.
    /// </summary>
    public double? FuelCapacity { get; init; }
}

/// <summary>
/// Familias de variantes derivadas del catálogo.
///
/// Criterio de agrupación: dos piezas son variantes de la misma familia cuando
/// comparten el prefijo de su identificador (todo lo anterior al último
/// <c>_</c>, por ejemplo <c>tank_</c> en <c>tank_2x4</c>) <b>y</b> pertenecen a
/// la misma <see cref="PartCategory"/>. Así <c>tank_1x2</c>, <c>tank_2x4</c>,
/// <c>tank_2x8</c> y <c>tank_4x8</c> son cuatro variantes del mismo tanque, con
/// la masa y la capacidad reales de cada una.
///
/// Límites de la heurística, que conviene tener presentes:
/// <list type="bullet">
/// <item>El prefijo es una convención de nombres de este catálogo, no un dato
/// dla obra de referencia: la referencia lo declara explícitamente en
/// <c>variants[]</c>.</item>
/// <item>Una pieza cuyo identificador no lleve <c>_</c> es su propio prefijo y
/// queda como familia de una sola variante.</item>
/// <item>Dos familias distintas que compartieran prefijo quedarían unidas; la
/// categoría evita el caso más probable, pero no todos.</item>
/// <item>El prefijo no distingue subseries: <c>engine_*</c> agrupa motores que
/// no son el mismo motor en otro tamaño, sólo la misma familia comercial.</item>
/// </list>
/// </summary>
public static class PartVariants
{
    /// <summary>
    /// Familias del catálogo de fábrica. Se arma una sola vez: derivarla por
    /// consulta recalcularía el precio de cada pieza en cada búsqueda.
    /// </summary>
    private static readonly IReadOnlyList<IReadOnlyList<PartVariant>> Families =
        Detect(PartCatalog.All, part => CareerRules.PriceOf(part.Id));

    /// <summary>
    /// Todas las familias detectadas en el catálogo, en orden de aparición. Una
    /// pieza sin hermanas aparece como familia de una sola variante.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<PartVariant>> All() => Families;

    /// <summary>
    /// Variantes de la familia a la que pertenece <paramref name="basePartId"/>,
    /// ordenadas de la más chica a la más grande. Acepta cualquier identificador
    /// de la familia, no sólo el de la pieza base.
    /// </summary>
    /// <returns>
    /// La familia, o una lista vacía cuando el identificador no está en el
    /// catálogo: una familia inexistente no es un error, así que se puede
    /// consultar con cualquier id sin validarlo antes.
    /// </returns>
    public static IReadOnlyList<PartVariant> For(string basePartId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(basePartId);

        foreach (IReadOnlyList<PartVariant> family in Families)
        {
            foreach (PartVariant variant in family)
            {
                if (string.Equals(variant.Id, basePartId, StringComparison.OrdinalIgnoreCase))
                {
                    return family;
                }
            }
        }

        return Array.Empty<PartVariant>();
    }

    /// <summary>
    /// Agrupa un conjunto de definiciones en familias de variantes. Es el mismo
    /// criterio que usa el catálogo de fábrica y existe para poder verificarlo
    /// con piezas de prueba, incluidas las de distinta categoría con el mismo
    /// prefijo.
    /// </summary>
    /// <param name="parts">Definiciones a agrupar, en el orden que se quiera conservar.</param>
    /// <param name="costOf">
    /// Precio en créditos de una definición. El catálogo de fábrica pasa
    /// <see cref="CareerRules.PriceOf"/>; una definición que no esté en el
    /// catálogo necesita otra función porque esa regla sólo conoce el catálogo.
    /// </param>
    public static IReadOnlyList<IReadOnlyList<PartVariant>> Detect(
        IEnumerable<PartDefinition> parts,
        Func<PartDefinition, int> costOf)
    {
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(costOf);

        var order = new List<(string Prefix, PartCategory Category)>();
        var groups = new Dictionary<(string Prefix, PartCategory Category), List<PartDefinition>>();

        foreach (PartDefinition part in parts)
        {
            ArgumentNullException.ThrowIfNull(part);

            var key = (PrefixOf(part.Id), part.Category);
            if (!groups.TryGetValue(key, out List<PartDefinition>? members))
            {
                members = new List<PartDefinition>();
                groups.Add(key, members);
                order.Add(key);
            }

            members.Add(part);
        }

        var families = new List<IReadOnlyList<PartVariant>>(order.Count);
        foreach (var key in order)
        {
            List<PartDefinition> members = groups[key];
            members.Sort(CompareBySize);

            string basePartId = members[0].Id;
            var variants = new PartVariant[members.Count];
            for (int i = 0; i < members.Count; i++)
            {
                PartDefinition part = members[i];
                variants[i] = new PartVariant
                {
                    Id = part.Id,
                    BasePartId = basePartId,
                    DisplayName = part.StableDisplayName,
                    Width = part.Width,
                    Height = part.Height,
                    Cost = costOf(part),
                    DryMass = part.DryMass,
                    FuelCapacity = part.FuelCapacity > 0 ? part.FuelCapacity : null,
                };
            }

            families.Add(variants);
        }

        return families;
    }

    /// <summary>
    /// Prefijo de familia de un identificador: todo lo anterior al último
    /// <c>_</c>. Un identificador sin <c>_</c> es su propio prefijo.
    /// </summary>
    private static string PrefixOf(string id)
    {
        int cut = id.LastIndexOf('_');
        return cut <= 0 ? id : id[..cut];
    }

    /// <summary>
    /// Ordena de menor a mayor por volumen de rejilla, con el identificador como
    /// desempate para que el resultado no dependa del orden de entrada.
    /// </summary>
    private static int CompareBySize(PartDefinition a, PartDefinition b)
    {
        int byVolume = a.Volume.CompareTo(b.Volume);
        return byVolume != 0 ? byVolume : string.CompareOrdinal(a.Id, b.Id);
    }
}
