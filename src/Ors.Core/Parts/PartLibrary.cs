namespace Ors.Core.Parts;

/// <summary>
/// Conjunto de piezas cargado en memoria.
///
/// Es una instancia y no un catálogo estático porque una partida puede jugar
/// con piezas definidas en un archivo: así el motor no depende de una lista
/// global y dos bibliotecas pueden coexistir (por ejemplo, para comparar un
/// balance contra otro).
///
/// Las búsquedas no distinguen mayúsculas, igual que en el catálogo, para que
/// un identificador escrito a mano en un archivo nunca falle por eso.
/// </summary>
public sealed class PartLibrary
{
    private readonly PartDefinition[] _all;
    private readonly Dictionary<string, PartDefinition> _byId;

    /// <summary>
    /// Construye la biblioteca conservando el orden recibido. Un identificador
    /// repetido se rechaza al entrar porque después <see cref="Find"/> y
    /// <see cref="Require"/> devolverían una u otra pieza según el orden, que es
    /// justo el tipo de ambigüedad que no se puede diagnosticar en ejecución.
    /// </summary>
    /// <exception cref="PartLibraryException">Hay una pieza nula, sin id o con un id repetido.</exception>
    public PartLibrary(IEnumerable<PartDefinition> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);

        var list = new List<PartDefinition>();
        var map = new Dictionary<string, PartDefinition>(StringComparer.OrdinalIgnoreCase);

        foreach (PartDefinition part in parts)
        {
            if (part is null)
            {
                throw new PartLibraryException("La biblioteca tiene una pieza vacia.");
            }

            if (string.IsNullOrWhiteSpace(part.Id))
            {
                throw new PartLibraryException("La biblioteca tiene una pieza sin id.");
            }

            if (map.ContainsKey(part.Id))
            {
                throw new PartLibraryException($"Id de pieza duplicado: '{part.Id}'.");
            }

            map[part.Id] = part;
            list.Add(part);
        }

        _all = list.ToArray();
        _byId = map;
    }

    /// <summary>Todas las piezas, en el orden en que se cargaron.</summary>
    public IReadOnlyList<PartDefinition> All => _all;

    /// <summary>Busca una pieza por id sin distinguir mayúsculas; null si no existe.</summary>
    public PartDefinition? Find(string id)
        => id is not null && _byId.TryGetValue(id, out PartDefinition? part) ? part : null;

    /// <summary>Devuelve la pieza o falla: se usa cuando el id viene de datos ya validados.</summary>
    /// <exception cref="KeyNotFoundException">No hay una pieza con ese id.</exception>
    public PartDefinition Require(string id)
        => Find(id) ?? throw new KeyNotFoundException($"Pieza desconocida: {id}");

    /// <summary>Piezas de una categoria, en el orden en que se cargaron.</summary>
    /// <remarks>Se queda: su unico llamador esta en <c>PartLibraryTests</c>; el editor agrupa
    /// con <c>PartCatalog.ByCategory</c>, que es el metodo estatico homonimo.</remarks>
    public IEnumerable<PartDefinition> ByCategory(PartCategory category)
        => _all.Where(p => p.Category == category);
}
