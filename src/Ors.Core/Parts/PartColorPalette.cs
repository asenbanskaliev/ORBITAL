namespace Ors.Core.Parts;

/// <summary>
/// Colores propios que el editor ofrece por pieza y la regla con la que se
/// recorren.
///
/// El dato ya existia: <see cref="PartInstance.CustomColor"/> viaja en el diseno
/// y en la partida, el renderizador lo usa para pintar y el catalogo queda como
/// color por defecto. Faltaba la autoria: nada le daba al jugador una lista de
/// colores ni una forma de volver al del catalogo. La lista vive en el nucleo,
/// junto al dato, para que el editor, la prueba del nucleo y la de escena no
/// tengan tres copias de la misma paleta.
///
/// El ciclo incluye el color de catalogo como ultimo escalon: recorrer la lista
/// y volver a la pieza sin color propio es la forma de deshacer la eleccion. No
/// hay un segundo control para borrar el color porque no hay nada que borrar: el
/// campo nulo ya significa "sin color propio".
/// </summary>
public static class PartColorPalette
{
    /// <summary>
    /// Colores ofrecidos, en el orden en que los recorre el editor. Son tonos
    /// planos y distinguibles entre si y del color de cualquier categoria del
    /// catalogo, que es lo que hace visible que la pieza lleva color propio.
    /// </summary>
    public static IReadOnlyList<PartColor> Colors { get; } = new[]
    {
        new PartColor(0x3A, 0x6E, 0xBE),
        new PartColor(0xC0, 0x50, 0x4D),
        new PartColor(0x4F, 0x8A, 0x4F),
        new PartColor(0xD8, 0xB5, 0x3A),
        new PartColor(0xE8, 0xE8, 0xE8),
        new PartColor(0x3C, 0x3C, 0x46),
    };

    /// <summary>
    /// Siguiente color del ciclo. Sin color propio devuelve el primero de la
    /// lista; despues del ultimo devuelve <c>null</c>, que es "vuelve al color
    /// del catalogo". Un color que no esta en la lista (un archivo editado a
    /// mano, o una paleta que cambio entre versiones) vuelve al primero en vez de
    /// quedar fuera del ciclo y no poder deshacerse.
    /// </summary>
    public static PartColor? Next(PartColor? current)
    {
        if (current is not PartColor color)
        {
            return Colors[0];
        }

        int index = -1;

        for (int i = 0; i < Colors.Count; i++)
        {
            if (Colors[i] == color)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            return Colors[0];
        }

        return index + 1 < Colors.Count ? Colors[index + 1] : null;
    }
}
