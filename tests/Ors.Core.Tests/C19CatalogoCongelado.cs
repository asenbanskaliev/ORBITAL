using Ors.Core.World;

namespace Ors.Core.Tests;

/// <summary>
/// Una fila de la tabla congelada del catálogo por defecto: código del cuerpo,
/// código de su padre, semieje mayor y excentricidad con los que el catálogo
/// construye la órbita, sentido de giro y la línea de
/// <c>src/Ors.Core/World/DefaultSolarSystem.cs</c> donde están esos literales.
/// </summary>
/// <param name="Code">Código estable del cuerpo en el catálogo.</param>
/// <param name="Parent">Código del cuerpo central.</param>
/// <param name="A">Semieje mayor con el que se construye la órbita, en metros.</param>
/// <param name="E">Excentricidad con la que se construye la órbita.</param>
/// <param name="Direction">Sentido de giro: +1 directo, -1 retrógrado.</param>
/// <param name="Where">Línea del catálogo de la que salen estos literales.</param>
internal readonly record struct C19Cuerpo(
    string Code,
    string Parent,
    double A,
    double E,
    int Direction,
    string Where);

/// <summary>
/// Tabla congelada del catálogo por defecto para las campañas C19-B1 (C-02,
/// C-03 y C-04 de la tanda, riesgos R02, R03 y R04).
///
/// Es una **copia deliberada** del dato, no una lectura del sistema en tiempo de
/// ejecución: una campaña de conformidad tiene que fallar cuando el catálogo
/// cambia, y para eso el valor esperado no puede salir del mismo árbol que se
/// está midiendo. El precio está declarado en <c>C19-CAMPANAS.md</c> §7: un
/// cambio de catálogo produce 39 rojos, no uno, y se revisan a mano.
///
/// Vive en un archivo propio porque la usan las tres campañas: dos copias de la
/// misma tabla podían separarse en silencio sin que ninguna prueba lo dijera.
///
/// Los literales son los de <see cref="DefaultSolarSystem"/>. Cada cuerpo aporta
/// su <c>a</c> y su <c>e</c>; el parámetro gravitacional no está en la tabla
/// porque no es un dato del cuerpo que orbita sino de su padre, y se deriva con
/// <c>mu = g · R²</c> de los literales del padre del mismo modo que lo hace
/// <see cref="CelestialBody"/> (no se lee <see cref="CelestialBody.Mass"/>).
/// </summary>
internal static class C19CatalogoCongelado
{
    /// <summary>
    /// Los 39 cuerpos que orbitan en el sistema por defecto, con la línea del
    /// catálogo de la que sale cada par (a, e). El Sol queda fuera: es la raíz y
    /// no tiene órbita.
    /// </summary>
    public static readonly C19Cuerpo[] Cuerpos =
    {
        // --- Planetas alrededor del Sol -----------------------------------
        new("Earth", "Sun", 7_480_000_000.0, 0.0, 1, "DefaultSolarSystem.cs:164"),
        new("Venus", "Sun", 5_410_000_000.0, 0.0, 1, "DefaultSolarSystem.cs:170"),
        new("Mercury", "Sun", 2_895_000_000.0, 0.20, 1, "DefaultSolarSystem.cs:175"),
        new("Mars", "Sun", 11_395_000_000.0, 0.10, 1, "DefaultSolarSystem.cs:179"),
        new("Jupiter", "Sun", 38_930_000_000.0, 0.0, 1, "DefaultSolarSystem.cs:192"),
        new("Saturn", "Sun", 71_676_500_000.0, 0.05, 1, "DefaultSolarSystem.cs:201"),
        new("Uranus", "Sun", 143_548_581_600.0, 0.04, 1, "DefaultSolarSystem.cs:210"),
        new("Neptune", "Sun", 224_920_500_000.0, 0.0, 1, "DefaultSolarSystem.cs:219"),
        new("Pluto", "Sun", 295_321_156_550.0, 0.24, 1, "DefaultSolarSystem.cs:228"),
        new("Ceres", "Sun", 20_700_000_000.0, 0.07, 1, "DefaultSolarSystem.cs:232"),

        // --- Lunas de la Tierra -------------------------------------------
        new("Moon", "Earth", 11_200_000.0, 0.055, 1, "DefaultSolarSystem.cs:237"),
        new("Near_Earth_Asteroid", "Earth", 37_200_000.0, 0.37, 1, "DefaultSolarSystem.cs:241"),

        // --- Lunas de Marte -----------------------------------------------
        new("Phobos", "Mars", 469_000.0, 0.0, 1, "DefaultSolarSystem.cs:246"),
        new("Deimos", "Mars", 1_173_000.0, 0.0, 1, "DefaultSolarSystem.cs:250"),

        // --- Lunas de Júpiter ---------------------------------------------
        new("Io", "Jupiter", 16_868_000.0, 0.0, 1, "DefaultSolarSystem.cs:255"),
        new("Europa", "Jupiter", 26_836_000.0, 0.0, 1, "DefaultSolarSystem.cs:259"),
        new("Ganymede", "Jupiter", 42_816_000.0, 0.0, 1, "DefaultSolarSystem.cs:263"),
        new("Callisto", "Jupiter", 75_200_000.0, 0.0, 1, "DefaultSolarSystem.cs:267"),
        new("Thebe", "Jupiter", 8_875_560.0, 0.01, 1, "DefaultSolarSystem.cs:271"),

        // --- Lunas de Saturno ---------------------------------------------
        new("Mimas", "Saturn", 7_421_560.0, 0.0, 1, "DefaultSolarSystem.cs:276"),
        new("Enceladus", "Saturn", 9_521_480.0, 0.0, 1, "DefaultSolarSystem.cs:280"),
        new("Tethys", "Saturn", 11_784_760.0, 0.0, 1, "DefaultSolarSystem.cs:284"),
        new("Dione", "Saturn", 15_095_840.0, 0.0, 1, "DefaultSolarSystem.cs:288"),
        new("Rhea", "Saturn", 21_081_600.0, 0.0, 1, "DefaultSolarSystem.cs:292"),
        new("Titan", "Saturn", 48_874_800.0, 0.0, 1, "DefaultSolarSystem.cs:296"),
        new("Iapetus", "Saturn", 142_432_800.0, 0.02, 1, "DefaultSolarSystem.cs:302"),
        new("Pan", "Saturn", 6_329_600.0, 0.0, 1, "DefaultSolarSystem.cs:306"),

        // --- Lunas de Urano -----------------------------------------------
        new("Miranda", "Uranus", 5_175_600.0, 0.0, 1, "DefaultSolarSystem.cs:311"),
        new("Ariel", "Uranus", 7_636_000.0, 0.0, 1, "DefaultSolarSystem.cs:315"),
        new("Umbriel", "Uranus", 10_640_000.0, 0.0, 1, "DefaultSolarSystem.cs:319"),
        new("Titania", "Uranus", 17_436_400.0, 0.0, 1, "DefaultSolarSystem.cs:323"),
        new("Oberon", "Uranus", 23_340_800.0, 0.0, 1, "DefaultSolarSystem.cs:327"),
        new("Puck", "Uranus", 3_440_160.0, 0.0, 1, "DefaultSolarSystem.cs:331"),

        // --- Lunas de Neptuno ---------------------------------------------
        new("Triton", "Neptune", 14_190_360.0, 0.0, -1, "DefaultSolarSystem.cs:336"),
        new("Proteus", "Neptune", 4_705_880.0, 0.0, 1, "DefaultSolarSystem.cs:340"),
        new("Naiad", "Neptune", 1_928_976.0, 0.0, 1, "DefaultSolarSystem.cs:344"),

        // --- Lunas de Plutón ----------------------------------------------
        new("Charon", "Pluto", 701_440.0, 0.0, 1, "DefaultSolarSystem.cs:349"),
        new("Nix", "Pluto", 1_947_760.0, 0.002, 1, "DefaultSolarSystem.cs:353"),
        new("Hydra", "Pluto", 2_589_520.0, 0.005, 1, "DefaultSolarSystem.cs:357"),
    };

    /// <summary>
    /// Las 12 órbitas del catálogo con <c>e &gt; 0</c>, que son las únicas donde
    /// la ecuación de Kepler se puede invertir por residuo: la deducción divide
    /// por la excentricidad y en las 27 circulares no tiene sentido.
    /// </summary>
    public static IEnumerable<C19Cuerpo> Excentricos =>
        Cuerpos.Where(cuerpo => cuerpo.E > 0.0);

    /// <summary>
    /// Gravedad de superficie y radio del padre, con los literales del catálogo,
    /// más la línea de donde salen. Es la fuente del <c>mu</c> de la campaña: no
    /// se lee <see cref="CelestialBody.Mass"/>.
    /// </summary>
    public static (double Gravity, double Radius, string Where) Padre(string code) => code switch
    {
        "Sun" => (247.0, 34_817_000.0, "DefaultSolarSystem.cs:149"),
        "Earth" => (9.8, 314_970.0, "DefaultSolarSystem.cs:164"),
        "Mars" => (3.61, 169_500.0, "DefaultSolarSystem.cs:179"),
        "Jupiter" => (24.8, 3_500_000.0, "DefaultSolarSystem.cs:192"),
        "Saturn" => (10.44, 2_911_600.0, "DefaultSolarSystem.cs:201"),
        "Uranus" => (8.69, 1_268_100.0, "DefaultSolarSystem.cs:210"),
        "Neptune" => (11.15, 1_238_200.0, "DefaultSolarSystem.cs:219"),
        "Pluto" => (0.62, 59_400.0, "DefaultSolarSystem.cs:228"),
        _ => throw new KeyNotFoundException($"El padre '{code}' no está en la tabla congelada."),
    };

    /// <summary>
    /// Parámetro gravitacional del padre, <c>mu = g · R²</c>, con los literales
    /// del catálogo: la misma definición que usa el cuerpo para derivar su masa
    /// (no la constante del sistema solar real).
    /// </summary>
    public static double Mu(C19Cuerpo cuerpo)
    {
        (double gravity, double radius, _) = Padre(cuerpo.Parent);
        return gravity * radius * radius;
    }

    /// <summary>
    /// Período de la tercera ley de Kepler, <c>T = 2π · sqrt(a³ / mu)</c>, con el
    /// semieje de la tabla y el <c>mu</c> del padre.
    /// </summary>
    public static double Periodo(C19Cuerpo cuerpo)
    {
        double a = cuerpo.A;
        return System.Math.Tau * System.Math.Sqrt(a * a * a / Mu(cuerpo));
    }

    /// <summary>
    /// Semilatus rectum, <c>p = a · (1 − e²)</c>, con los literales de la tabla.
    /// </summary>
    public static double SemiLatusRectum(C19Cuerpo cuerpo)
        => cuerpo.A * (1.0 - cuerpo.E * cuerpo.E);
}
