using Ors.Core.Parts;

namespace Ors.Core.Career;

/// <summary>
/// Nivel de dificultad de la partida.
///
/// Normal, Difícil y Realista son los tres presets dla obra de referencia.
/// Fácil no existe en la referencia: se agrega como elección propia para partidas
/// introductorias.
/// </summary>
public enum Difficulty
{
    Easy,
    Normal,
    Hard,
    Realistic,
}

/// <summary>
/// Preset de dificultad: qué escala de las piezas y qué escala del sistema.
///
/// Un preset no toca el catálogo: <see cref="Apply"/> devuelve una copia escalada
/// de la definición y deja intacta la original, que es compartida por todas las
/// partidas. Así el jugador puede cambiar de dificultad sin reiniciar el juego ni
/// rearmar <see cref="PartCatalog"/>.
///
/// Tampoco toca un sistema solar ya construido: las escalas de sistema
/// (<see cref="SystemScale"/>, <see cref="AtmosphereScale"/> y
/// <see cref="AtmosphereCurveScale"/>) se aplican al construirlo, en
/// <see cref="World.DefaultSolarSystem.Create(DifficultyPreset)"/>.
///
/// Cada multiplicador indica si su valor está transcripto de la referencia o es una
/// calibración propia; ver <see cref="DifficultyPresets"/>.
/// </summary>
public sealed record DifficultyPreset
{
    /// <summary>Nivel que describe este preset.</summary>
    public required Difficulty Difficulty { get; init; }

    /// <summary>
    /// Multiplicador del ISP de los motores. Mayor que 1 regala eficiencia al
    /// jugador; 1.0 deja el ISP del catálogo.
    /// </summary>
    public double IspMultiplier { get; init; } = 1.0;

    /// <summary>
    /// Multiplicador de la masa seca de los tanques. Menor que 1 aligera el
    /// tanque y regala delta-v.
    /// </summary>
    public double DryMassMultiplier { get; init; } = 1.0;

    /// <summary>
    /// Multiplicador de la masa seca de los motores. Menor que 1 aligera el motor.
    /// </summary>
    public double EngineMassMultiplier { get; init; } = 1.0;

    /// <summary>
    /// Multiplicador de la velocidad de reingreso a la que empieza el
    /// calentamiento. Mayor que 1 tolera más calor antes de quemarse; menor que 1
    /// lo vuelve más castigador. 1.0 es la dificultad térmica neutra de
    /// <see cref="Settings.GameSettings.HeatDifficulty"/>.
    /// </summary>
    public double HeatVelocityMultiplier { get; init; } = 1.0;

    /// <summary>
    /// Multiplicador del área efectiva de los paracaídas. Mayor que 1 los hace más
    /// eficaces al frenar; menor que 1 exige más margen al aterrizar.
    /// </summary>
    public double ParachuteMultiplier { get; init; } = 1.0;

    /// <summary>
    /// Escala geométrica del sistema solar: el radio de cada cuerpo y la
    /// distancia orbital de cada satélite. 1.0 deja el sistema tal como está
    /// descrito en <see cref="World.DefaultSolarSystem"/>.
    ///
    /// Se aplica al construir el sistema, no al catálogo de piezas: las piezas
    /// se quedan del mismo tamaño y el mundo que las rodea cambia. Ver
    /// <see cref="World.DefaultSolarSystem.Create(DifficultyPreset)"/> para las
    /// magnitudes que se conservan y las que no.
    /// </summary>
    public double SystemScale { get; init; } = 1.0;

    /// <summary>
    /// Escala de la altura de las atmósferas. No sigue a
    /// <see cref="SystemScale"/>: en la referencia el planeta crece mucho más que
    /// su atmósfera, y esa asimetría es parte de la dificultad (la atmósfera
    /// queda relativamente más fina sobre un cuerpo más grande).
    /// </summary>
    public double AtmosphereScale { get; init; } = 1.0;

    /// <summary>
    /// Escala de <see cref="World.AtmosphereModel.Curve"/>, la rapidez con la que
    /// la densidad cae dentro de la atmósfera. Junto con
    /// <see cref="AtmosphereScale"/> define el perfil de densidad, no solo el
    /// borde superior.
    /// </summary>
    public double AtmosphereCurveScale { get; init; } = 1.0;

    /// <summary>
    /// Escalas que algunos cuerpos declaran por su cuenta y que reemplazan a las
    /// globales de este preset. Ver <see cref="BodyScaleOverrides"/> para los
    /// datos transcriptos de la referencia y el motivo de que sean un reemplazo y no
    /// un producto.
    /// </summary>
    public BodyScaleOverrides BodyOverrides { get; init; } = BodyScaleOverrides.None;

    /// <summary>
    /// Devuelve la definición escalada según este preset.
    ///
    /// Aplica el ISP a cualquier pieza (las que no son motor tienen ISP cero y
    /// queda en cero) y la masa seca según el rol de la pieza: el multiplicador de
    /// motor a los motores, el de tanque a los tanques y ningún factor al resto.
    /// La definición devuelta es una copia nueva: el argumento no se modifica.
    /// </summary>
    /// <exception cref="ArgumentNullException">La pieza es nula.</exception>
    public PartDefinition Apply(PartDefinition part)
    {
        ArgumentNullException.ThrowIfNull(part);

        double dryMass = part switch
        {
            { IsEngine: true } => part.DryMass * EngineMassMultiplier,
            { IsTank: true } => part.DryMass * DryMassMultiplier,
            _ => part.DryMass,
        };

        return part with
        {
            Isp = part.Isp * IspMultiplier,
            DryMass = dryMass,
        };
    }
}

/// <summary>
/// Escalas que un cuerpo declara por su cuenta, en lugar de usar la escala
/// global del preset.
///
/// La referencia guarda en cada cuerpo dos tablas indexadas por dificultad:
/// <c>radiusDifficultyScale</c> y <c>gravityDifficultyScale</c>.
/// <c>Difficulty.RadiusScale</c>  devuelve la
/// entrada del cuerpo si existe y, si no, <c>DefaultRadiusScale</c>;
/// <c>Difficulty.GravityScale</c>  devuelve la
/// entrada o 1.0. Es decir, un override REEMPLAZA a la escala global, no se
/// multiplica con ella, y la gravedad de superficie se conserva salvo que el
/// cuerpo declare otra cosa.
///
/// Los datos están transcriptos de <c>
///
/// | Cuerpos                                                     | Radio N/D/R | Gravedad N/D/R |
/// | ----------------------------------------------------------- | ----------- | -------------- |
/// | Deimos, Mimas, Miranda, Phobos                              | 1 / 2 / 11  | —              |
/// | Hydra, Naiad, Near_Earth_Asteroid, Nix, Pan, Proteus, Puck, | 1 / 1 / 1   | —              |
/// | Thebe                                                       |             |                |
/// | Moon                                                        | —           | 1 / 1 / 1.141  |
///
/// Solo se transcriben las entradas que cambian algún valor. Las demás
/// declaraciones de gravedad de la referencia valen 1.0, que es la escala global de
/// gravedad, y no aportan información.
///
/// Normal no aplica overrides: sus tres columnas de radio valen 1.0, igual que
/// la escala global de Normal, así que no cambian ningún valor. Fácil es una
/// dificultad propia que la referencia no tiene: tampoco declara overrides y usa
/// la escala global. Quedan Difícil y Realista, que sí tienen una columna con
/// información.
/// </summary>
public sealed class BodyScaleOverrides
{
    /// <summary>Sin overrides: cada cuerpo usa la escala global del preset.</summary>
    public static BodyScaleOverrides None { get; } = new(
        new Dictionary<string, double>(StringComparer.Ordinal),
        new Dictionary<string, double>(StringComparer.Ordinal));

    /// <summary>
    /// Escala de radio declarada por cada cuerpo, en las tres dificultades del
    /// original. La del medio es Difícil y la última Realista.
    /// </summary>
    private static readonly Dictionary<string, Declared> RadiusScales = new(StringComparer.Ordinal)
    {
        ["Deimos"] = new(1.0, 2.0, 11.0),
        ["Mimas"] = new(1.0, 2.0, 11.0),
        ["Miranda"] = new(1.0, 2.0, 11.0),
        ["Phobos"] = new(1.0, 2.0, 11.0),
        ["Hydra"] = new(1.0, 1.0, 1.0),
        ["Naiad"] = new(1.0, 1.0, 1.0),
        ["Near_Earth_Asteroid"] = new(1.0, 1.0, 1.0),
        ["Nix"] = new(1.0, 1.0, 1.0),
        ["Pan"] = new(1.0, 1.0, 1.0),
        ["Proteus"] = new(1.0, 1.0, 1.0),
        ["Puck"] = new(1.0, 1.0, 1.0),
        ["Thebe"] = new(1.0, 1.0, 1.0),
    };

    /// <summary>
    /// Escala de gravedad de superficie declarada por cada cuerpo. Luna es el
    /// único cuerpo de la referencia cuya entrada no es 1.0.
    /// </summary>
    private static readonly Dictionary<string, Declared> GravityScales = new(StringComparer.Ordinal)
    {
        ["Moon"] = new(1.0, 1.0, 1.141),
    };

    private readonly IReadOnlyDictionary<string, double> _radius;
    private readonly IReadOnlyDictionary<string, double> _gravity;

    private BodyScaleOverrides(
        IReadOnlyDictionary<string, double> radius,
        IReadOnlyDictionary<string, double> gravity)
    {
        _radius = radius;
        _gravity = gravity;
    }

    /// <summary>
    /// Escalas declaradas para la dificultad pedida. Normal y Fácil devuelven
    /// <see cref="None"/>: no hay ningún valor que aplicar.
    /// </summary>
    public static BodyScaleOverrides For(Difficulty difficulty)
    {
        if (difficulty is not (Difficulty.Hard or Difficulty.Realistic))
        {
            return None;
        }

        return new BodyScaleOverrides(
            SelectColumn(RadiusScales, difficulty),
            SelectColumn(GravityScales, difficulty));
    }

    /// <summary>Escala de radio del cuerpo, si la declara.</summary>
    public bool TryGetRadiusScale(string codeName, out double scale)
        => _radius.TryGetValue(codeName, out scale);

    /// <summary>Escala de gravedad de superficie del cuerpo, si la declara.</summary>
    public bool TryGetGravityScale(string codeName, out double scale)
        => _gravity.TryGetValue(codeName, out scale);

    private static Dictionary<string, double> SelectColumn(
        Dictionary<string, Declared> table,
        Difficulty difficulty)
    {
        var selected = new Dictionary<string, double>(StringComparer.Ordinal);

        foreach ((string codeName, Declared declared) in table)
        {
            selected[codeName] = difficulty switch
            {
                Difficulty.Hard => declared.Hard,
                Difficulty.Realistic => declared.Realistic,
                _ => declared.Normal,
            };
        }

        return selected;
    }

    /// <summary>
    /// Las tres columnas de una tabla de la referencia. La referencia solo tiene
    /// Normal, Difícil y Realista; Fácil es una dificultad propia y no aparece.
    /// </summary>
    private readonly record struct Declared(double Normal, double Hard, double Realistic);
}

/// <summary>
/// Presets de dificultad con sus multiplicadores.
///
/// Los tres multiplicadores de pieza (ISP, fracción seca de tanques y masa de
/// motor) están transcriptos de la referencia, `/31/33`
/// (Career/DifficultyPreset.cs):
///
/// | Magnitud      | Fácil  | Normal | Difícil | Realista |
/// | ------------- | ------ | ------ | ------- | -------- |
/// | ISP           | 1.2    | 1.0    | 1.0     | 1.5      |
/// | Masa tanque   | 0.8    | 1.0    | 1.0     | 0.25     |
/// | Masa motor    | 0.8    | 1.0    | 1.0     | 0.5      |
///
/// Las escalas del sistema solar están transcriptas de las tablas por defecto
/// del mismo archivo, `/23/25`:
///
/// | Magnitud            | Fácil | Normal | Difícil   | Realista  |
/// | ------------------- | ----- | ------ | --------- | --------- |
/// | Radio y distancia   | 0.8   | 1.0    | 2.0       | 20.0      |
/// | Altura de atmósfera | 0.8   | 1.0    | 1.6666667 | 3.3333333 |
/// | Curva de atmósfera  | 1.0   | 1.0    | 1.5       | 3.0       |
///
/// En la referencia Difícil conserva los tres multiplicadores de pieza en 1.0: su
/// dureza viene de las escalas de planeta y atmósfera, que son justamente las de
/// esta segunda tabla.
///
/// Además de las escalas globales, algunos cuerpos declaran su propia escala de
/// radio y de gravedad (``); ver
/// <see cref="BodyScaleOverrides"/> para la tabla transcripta de
///
///
/// La referencia no publica multiplicadores de calor ni de paracaídas, y tampoco
/// tiene un preset Fácil: esos valores son elección propia y están marcados así
/// en cada preset. La escala de sistema de Fácil también es elección propia; su
/// motivo está en ese preset.
/// </summary>
public static class DifficultyPresets
{
    private static readonly DifficultyPreset Easy = new()
    {
        Difficulty = Difficulty.Easy,

        // Elección propia: la referencia no tiene preset Fácil.
        IspMultiplier = 1.2,
        DryMassMultiplier = 0.8,
        EngineMassMultiplier = 0.8,
        // Elección propia: tolera más calor y frena mejor, para no castigar al
        // jugador que recién aprende el reingreso.
        HeatVelocityMultiplier = 1.5,
        ParachuteMultiplier = 1.5,
        // Elección propia: un sistema 20% más chico pide menos delta-v y deja
        // más margen para el primer lanzamiento. Se achica con el mismo factor
        // la distancia orbital para que la jerarquía de lunas no cambie.
        SystemScale = 0.8,
        AtmosphereScale = 0.8,
        AtmosphereCurveScale = 1.0,
    };

    private static readonly DifficultyPreset Normal = new()
    {
        Difficulty = Difficulty.Normal,

        // Datos de la referencia : Normal es el preset neutro.
        IspMultiplier = 1.0,
        DryMassMultiplier = 1.0,
        EngineMassMultiplier = 1.0,
        // Elección propia: la referencia no publica estos dos multiplicadores. 1.0
        // coincide con la dificultad térmica neutra de GameSettings.
        HeatVelocityMultiplier = 1.0,
        ParachuteMultiplier = 1.0,
        // Datos de la referencia (/23/25): Normal no escala el
        // sistema; es el sistema tal como está descrito.
        SystemScale = 1.0,
        AtmosphereScale = 1.0,
        AtmosphereCurveScale = 1.0,
    };

    private static readonly DifficultyPreset Hard = new()
    {
        Difficulty = Difficulty.Hard,

        // Datos de la referencia : Difícil conserva las piezas iguales
        // que Normal; la dureza real de la referencia está en planeta y atmósfera.
        IspMultiplier = 1.0,
        DryMassMultiplier = 1.0,
        EngineMassMultiplier = 1.0,
        // Elección propia: la referencia no publica estos dos multiplicadores.
        HeatVelocityMultiplier = 0.8,
        ParachuteMultiplier = 0.85,
        // Datos de la referencia (/23/25): planeta al doble.
        SystemScale = 2.0,
        AtmosphereScale = 1.6666667,
        AtmosphereCurveScale = 1.5,
        // Datos de la referencia : los cuerpos chicos
        // declaran su propio radio. Ocho de ellos lo dejan en 1.0, así que no
        // crecen con el planeta.
        BodyOverrides = BodyScaleOverrides.For(Difficulty.Hard),
    };

    private static readonly DifficultyPreset Realistic = new()
    {
        Difficulty = Difficulty.Realistic,

        // Datos de la referencia (/31/33): 1.5 / 0.25 / 0.5.
        IspMultiplier = 1.5,
        DryMassMultiplier = 0.25,
        EngineMassMultiplier = 0.5,
        // Elección propia: la referencia no publica estos dos multiplicadores.
        HeatVelocityMultiplier = 1.0,
        ParachuteMultiplier = 1.0,
        // Datos de la referencia (/23/25): el planeta crece veinte
        // veces por lado, la atmósfera solo 3.33 y su curva 3.
        SystemScale = 20.0,
        AtmosphereScale = 3.3333333,
        AtmosphereCurveScale = 3.0,
        // Datos de la referencia : cuatro cuerpos chicos
        // declaran radio 11, ocho lo dejan en 1.0 y la Luna declara gravedad
        // 1.141.
        BodyOverrides = BodyScaleOverrides.For(Difficulty.Realistic),
    };

    /// <summary>
    /// Devuelve el preset del nivel pedido. El <c>switch</c> cubre todos los
    /// niveles a propósito: agregar uno sin preset rompe la compilación en lugar
    /// de devolver valores neutros por accidente.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">El nivel no tiene preset.</exception>
    public static DifficultyPreset For(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => Easy,
        Difficulty.Normal => Normal,
        Difficulty.Hard => Hard,
        Difficulty.Realistic => Realistic,
        _ => throw new ArgumentOutOfRangeException(
            nameof(difficulty), difficulty, "La dificultad no tiene preset definido."),
    };
}
