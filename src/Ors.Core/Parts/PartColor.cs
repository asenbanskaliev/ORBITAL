namespace Ors.Core.Parts;

/// <summary>
/// Color propio de una pieza, en 8 bits por canal: el mismo valor que el guardado
/// escribe como <c>#RRGGBB</c>. Al no tener mas resolucion que el archivo, el
/// color sobrevive intacto a guardar y cargar.
///
/// Vive en el nucleo y no en la capa Godot porque viaja con la nave: el guardado
/// de la partida y el plano guardado escriben el color de cada pieza. La
/// conversion a color de pantalla la hace el renderizador.
/// </summary>
public readonly record struct PartColor(byte R, byte G, byte B)
{
    /// <summary>
    /// Lee un color escrito como <c>#RRGGBB</c>. Devuelve false si el texto no
    /// tiene esa forma; los guardados lo usan para rechazar un archivo con un
    /// color ilegible en vez de pintar la pieza de un color inventado.
    /// </summary>
    public static bool TryParse(string? hex, out PartColor color)
    {
        color = default;

        if (string.IsNullOrWhiteSpace(hex))
        {
            return false;
        }

        ReadOnlySpan<char> span = hex.AsSpan().Trim();

        if (span.Length != 7 || span[0] != '#')
        {
            return false;
        }

        if (!int.TryParse(
                span.Slice(1, 6),
                System.Globalization.NumberStyles.HexNumber,
                System.Globalization.CultureInfo.InvariantCulture,
                out int value))
        {
            return false;
        }

        color = new PartColor(
            (byte)((value >> 16) & 0xFF),
            (byte)((value >> 8) & 0xFF),
            (byte)(value & 0xFF));
        return true;
    }

    /// <summary>Escribe el color como <c>#RRGGBB</c>.</summary>
    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";
}
