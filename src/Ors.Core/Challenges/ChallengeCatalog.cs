namespace Ors.Core.Challenges;

/// <summary>
/// Catálogo de desafíos por pasos, en el estilo de <c>UpgradeTree</c>: lista
/// armada en código, identificadores estables y validación al construir.
///
/// <see cref="Create"/> devuelve desafíos nuevos en cada llamada. No es un
/// detalle de estilo: un desafío lleva su avance y
/// <see cref="DistanceTravelledStep"/> ancla su punto de partida al primer
/// vistazo, así que compartir instancias haría que una partida empezara donde
/// terminó la anterior.
///
/// Los tres desafíos son los objetivos medibles dla obra de referencia
/// (altura, órbita y regreso). No llevan precio ni recompensa: ese juego no
/// publica una economía de moneda verificable y no se inventan cifras.
///
/// El texto visible no vive acá: cada desafío y cada paso reciben la clave de la
/// tabla, derivada de sus identificadores (<c>challenge.&lt;id&gt;.name</c>,
/// <c>challenge.&lt;id&gt;.description</c> y <c>challenge.&lt;id&gt;.&lt;paso&gt;</c>),
/// y el nombre y la condición se resuelven al leerlos. Antes estaban escritos a
/// mano y con la interfaz en inglés el jugador seguía leyéndolos en castellano
/// (ítem 555).
/// </summary>
public static class ChallengeCatalog
{
    private static readonly string[] KnownIds =
    {
        "challenge_10km",
        "challenge_orbit",
        "challenge_return",
    };

    /// <summary>Identificadores de los desafíos del catálogo, en orden.</summary>
    public static IReadOnlyList<string> Ids => KnownIds;

    /// <summary>
    /// Construye los desafíos del catálogo, nuevos y sin avance. Es la única
    /// puerta de entrada: no hay lista compartida que se pueda modificar.
    /// </summary>
    public static IReadOnlyList<Challenge> Create()
        => new Challenge[] { TenKilometres(), Orbit(), Return() };

    /// <summary>Busca un desafío nuevo por identificador; nulo si no existe.</summary>
    public static Challenge? Find(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        return Create().FirstOrDefault(challenge =>
            string.Equals(challenge.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Desafío que toca jugar según el progreso guardado: el primero del
    /// catálogo que todavía no está cumplido, en el orden en que los pasos van
    /// de menor a mayor alcance (altura, órbita, regreso).
    ///
    /// Es lo que le da camino a los tres. Antes el vuelo tomaba siempre el
    /// primero, así que los otros dos sólo se ejercitaban en las pruebas.
    /// Fallar no cuenta como cumplir: un desafío fallido se vuelve a proponer.
    /// Con los tres cumplidos queda el último, que es el que reúne altura,
    /// órbita y regreso, en vez de volver al primero como si el progreso
    /// guardado no existiera.
    /// </summary>
    /// <param name="progress">Progreso validado de los desafíos.</param>
    /// <exception cref="ArgumentNullException">El progreso es nulo.</exception>
    public static Challenge Active(ChallengeProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        IReadOnlyList<Challenge> catalog = Create();

        return catalog.FirstOrDefault(challenge => !progress.IsCompleted(challenge.Id))
               ?? catalog[catalog.Count - 1];
    }

    /// <summary>
    /// Resuelve un desafío del catálogo o falla. Lo usa la carga del progreso
    /// para validar identificadores sin depender de una instancia guardada.
    /// </summary>
    /// <exception cref="KeyNotFoundException">El identificador no corresponde a ningún desafío.</exception>
    public static Challenge Require(string id)
        => Find(id) ?? throw new KeyNotFoundException($"Desafío desconocido: {id}");

    private static Challenge TenKilometres()
    {
        const string id = "challenge_10km";
        string Key(string suffix) => $"challenge.{id}.{suffix}";

        return new(
            id,
            Key("name"),
            new ChallengeStep[]
            {
                new MinimumAltitudeStep("step_5km", Key("step_5km"), 5_000.0),
                new MinimumAltitudeStep("step_10km", Key("step_10km"), 10_000.0),
            },
            Key("description"));
    }

    private static Challenge Orbit()
    {
        const string id = "challenge_orbit";
        string Key(string suffix) => $"challenge.{id}.{suffix}";

        return new(
            id,
            Key("name"),
            new ChallengeStep[]
            {
                new MinimumAltitudeStep("step_40km", Key("step_40km"), 40_000.0),
                new OrbitReachedStep("step_orbit", Key("step_orbit"), 1_000.0),
            },
            Key("description"));
    }

    private static Challenge Return()
    {
        const string id = "challenge_return";
        string Key(string suffix) => $"challenge.{id}.{suffix}";

        return new(
            id,
            Key("name"),
            new ChallengeStep[]
            {
                new MinimumAltitudeStep("step_takeoff", Key("step_takeoff"), 1_000.0),
                new DistanceTravelledStep("step_downrange", Key("step_downrange"), 2_000.0),
                new LandingStep("step_landing", Key("step_landing"), "Earth"),
                // Cinco metros por segundo quedan por debajo de la tolerancia de
                // choque de la pieza más frágil de la nave de prueba (el motor
                // Hawk, 5,5 m/s) y por encima de un descenso de medio metro
                // (3,1 m/s): el golpe que cumple el paso nunca destruye la nave
                // y se alcanza frenando, no cayendo de cualquier manera.
                new ImpactStep("step_soft_touch", Key("step_soft_touch"), 5.0),
            },
            Key("description"));
    }
}
