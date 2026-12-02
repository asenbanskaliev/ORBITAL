namespace Ors.Core.World;

/// <summary>
/// Reglas de la semilla del terreno que elige el jugador antes de una partida
/// nueva.
///
/// La semilla es un entero que viaja en <see cref="WorldSettings.TerrainSeed"/> y
/// termina en <see cref="TerrainGenerator"/>: dos semillas distintas dan relieve
/// distinto y la misma lo reproduce. Lo unico que agrega esta clase es la regla
/// del texto que el jugador escribe en la pantalla de partida nueva: cuantos
/// digitos entran, hasta que valor y que se considera invalido. Vive en el
/// nucleo para que la pantalla y la prueba compartan la misma validacion y no
/// haya dos criterios sobre el mismo dato.
///
/// El rango es a proposito de seis digitos: una semilla se lee y se dicta a mano
/// entre jugadores, y un entero de diez cifras no se transcribe sin error. El
/// valor 0 es la de fabrica, el terreno que el simulador generaba antes de que la
/// semilla existiera.
///
/// El rango tiene un solo dueno, <see cref="Maximum"/>: la cantidad de digitos
/// que entran sale de ahi (<see cref="MaximumDigits"/>) y la pantalla toma de
/// ahi el largo de su campo. Subir el tope a siete cifras no deja al lector ni
/// al campo rechazando la semilla nueva.
/// </summary>
public static class TerrainSeeds
{
    /// <summary>Semilla maxima que acepta la pantalla; el largo del texto sale de aca.</summary>
    public const int Maximum = 999_999;

    /// <summary>
    /// Cantidad de digitos que entran en el texto: la del tope. La pantalla toma
    /// su <c>MaxLength</c> de aca, asi que cambiar <see cref="Maximum"/> basta.
    /// </summary>
    public static int MaximumDigits => DigitsOf(Maximum);

    /// <summary>
    /// Lee una semilla escrita como digitos. Devuelve false si el texto esta
    /// vacio, lleva algo que no es un digito, o supera <see cref="Maximum"/>; en
    /// ese caso <paramref name="seed"/> queda en cero y la pantalla lo informa en
    /// vez de inventar un valor.
    /// </summary>
    public static bool TryParse(string? text, out int seed)
        => TryParse(text, Maximum, out seed);

    /// <summary>
    /// El mismo lector con otro tope. La cantidad de digitos que acepta sale del
    /// tope que recibe y no de un largo escrito aparte: es la regla que la prueba
    /// usa para comprobar que subir <see cref="Maximum"/> no deja al lector
    /// rechazando la semilla nueva.
    /// </summary>
    public static bool TryParse(string? text, int maximum, out int seed)
    {
        seed = 0;

        if (text is null)
        {
            return false;
        }

        ReadOnlySpan<char> span = text.AsSpan().Trim();

        if (span.Length == 0 || span.Length > DigitsOf(maximum))
        {
            return false;
        }

        // La suma va en long: con un tope de diez cifras el valor acumulado
        // todavia no entra en int y hay que rechazarlo por rango, no por desborde.
        long value = 0;

        foreach (char character in span)
        {
            if (character is < '0' or > '9')
            {
                return false;
            }

            value = value * 10 + (character - '0');
        }

        if (value > maximum)
        {
            return false;
        }

        seed = (int)value;
        return true;
    }

    /// <summary>
    /// Deja una semilla dentro del rango aceptado. La llama <see cref="Format"/>,
    /// que es por donde escriben el campo el boton aleatorio y la reposicion del
    /// valor guardado; el generador de la semilla al azar no la necesita porque
    /// ya la saca del rango de <see cref="Maximum"/>.
    /// </summary>
    public static int Normalize(int seed) => System.Math.Clamp(seed, 0, Maximum);

    /// <summary>Semilla en el formato que la pantalla escribe en su campo.</summary>
    public static string Format(int seed)
        => Normalize(seed).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Cantidad de digitos decimales de un entero no negativo.</summary>
    private static int DigitsOf(int value)
    {
        int digits = 1;

        for (int rest = value; rest >= 10; rest /= 10)
        {
            digits++;
        }

        return digits;
    }
}
