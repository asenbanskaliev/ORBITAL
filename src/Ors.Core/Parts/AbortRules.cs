using Ors.Core.Text;

namespace Ors.Core.Parts;

/// <summary>
/// Resultado de un aborto de lanzamiento.
///
/// <see cref="Detached"/> son las piezas que dejaron la nave: la torre de
/// escape gastada y todo lo que quedaba debajo de la cápsula. El vuelo las
/// convierte en escombros con cuerpo propio por el mismo camino que ya usa para
/// las piezas perdidas por impacto o por separación de etapa, así que acá sólo
/// se marca el desprendimiento. <see cref="Rejection"/> explica el motivo
/// cuando el aborto no se ejecutó y deja la nave como estaba; la frase sale de
/// la tabla (`hud.telemetry.tower.reason.*`), en el idioma activo, y no de una
/// copia dentro del núcleo.
///
/// <see cref="EscapeDeltaV"/> es la velocidad de separación que gana la nave que
/// queda, en m/s, ya repartida por su masa: es lo que el vuelo tiene que sumarle
/// a la velocidad del cuerpo rígido, en el eje del morro. Cero cuando el aborto
/// no se ejecutó o cuando el sistema de escape no declara impulso.
/// </summary>
public readonly record struct AbortResult(
    bool Aborted,
    IReadOnlyList<PartInstance> Detached,
    string? Rejection,
    double EscapeDeltaV);

/// <summary>
/// Motivo por el que el aborto de lanzamiento se rechaza.
///
/// Es un dato del núcleo y no una frase: la regla de <see cref="AbortRules"/>
/// sabe cuál de sus guardas rechazó la orden, y el texto que lo nombra es de
/// quien lo publica. <see cref="AbortRules.ReasonKey"/> es la única traducción
/// del motivo: el HUD elige con esta la clave de la tercera celda de la torre y
/// el aviso de vuelo de <see cref="AbortResult.Rejection"/> lee la misma clave.
/// Así la frase vive una sola vez, en la tabla (`hud.telemetry.tower.reason.*`).
/// </summary>
public enum AbortRejection
{
    /// <summary>La nave puede abortar.</summary>
    None,

    /// <summary>La nave no lleva torre de escape.</summary>
    EscapeMissing,

    /// <summary>
    /// La torre existe en la lista de piezas pero ya no está unida: el aborto ya
    /// se usó o la torre se perdió.
    /// </summary>
    EscapeLost,

    /// <summary>La nave no responde a los controles.</summary>
    NoControl,

    /// <summary>No hay cápsula que desprender.</summary>
    NoCapsule,
}

/// <summary>
/// Reglas del sistema de escape de lanzamiento (LES) y del aborto.
///
/// Regla de referencia: <c>modulo de escape de lanzamiento</c> (la referencia de
/// analisis del comportamiento en ).
/// Ese módulo es la pieza de escape en sí y hace tres cosas, en este orden:
///
/// - <b>Respeta un interruptor.</b> <c>Activate</c> sale sin hacer nada si el
///   <c>autoDetach</c> de la pieza está apagado (<c>modulo de escape de lanzamiento.cs</c>, líneas
///   43-48). Es el "Auto Detach Capsule" que el jugador ve en el editor y en
///   vuelo (que lo dibujan con <c>settings.build ||
///   settings.game</c> en la línea 20; el texto está en
///   <c>traduccion de la interfaz.cs</c>, línea 617).
/// - <b>Apaga los motores.</b> Antes de separar nada, recorre todos los
///   <c>modulo de motor</c> de la nave y los apaga
///   (<c>modulo de escape de lanzamiento.cs</c>). No separa por etapa: apaga todo.
/// - <b>Separa la cápsula.</b> Baja por las uniones desde la pieza del LES
///   hasta la primera pieza que lleva un <c>modulo de separacion</c> marcado con
///   <c>activatedByLES</c> y ejecuta ese desprendimiento
///   (<c>modulo de escape de lanzamiento.cs</c>sobre todo 84-99), repetido hasta
///   que no quede ninguno (de <c>Activate</c>). El
///   <c>modulo de separacion</c> corta las uniones de su superficie de separación, saca
///   a la pieza de abajo como otra nave y le pasa el control al lado que
///   corresponde (<c>modulo de separacion.cs</c>; el corte y el
///   <c>SetPlayerToBestControllable</c> están en 126 y 147). O sea: lo de abajo
///   deja de ser la nave y queda como objeto aparte.
///
/// <b>El uso único también es derivado en la referencia.</b> <c>modulo de escape de lanzamiento</c> no
/// tiene bandera de "ya usado": el uso único es una <b>inferencia</b> del
/// efecto de dos piezas ajenas, no un dato declarado. <c>modulo de separacion</c>
/// destruye la unión al separar (<c>modulo de separacion.cs</c>, línea 126), así que el
/// <c>modulo de separacion</c> marcado queda del otro lado y el recorrido de
/// <c>modulo de escape de lanzamiento.Detach</c> ya no encuentra punto de desprendimiento; además
/// <c>gestor de etapas</c> saca de la etapa la pieza que se usó
/// (<c>gestor de etapas.cs</c>). El bucle de <c>Activate</c>
/// (<c>modulo de escape de lanzamiento.cs</c>) sólo repite <c>Detach</c> hasta que no
/// encuentra nada, y no demuestra por sí solo el uso único. Acá pasa lo mismo:
/// no hay campo de estado en
/// <see cref="Vessel"/>; el aborto se lleva la torre con los escombros y
/// <see cref="CanAbort"/> lo deduce de que la pieza existe pero ya no está
/// unida. Ese dato es el <see cref="PartInstance.Attached"/> que el guardado ya
/// persiste, así que el uso único sobrevive a cargar la partida sin agregar un
/// campo ni una versión de formato.
///
/// <b>El impulso de escape sí se aplica, y es el del motor de la torre.</b> En
/// la referencia el empuje lo entrega un <c>modulo de motor de refuerzo</c> que la pieza del LES
/// trae junto al <c>modulo de escape de lanzamiento</c>
/// módulos en la misma pieza): suma <c>thrustVector * 9.8</c> en cada paso de
/// física mientras le quede carga, con el acelerador fijo en 1 desde
/// <c>Ignite</c> (<c>modulo de motor de refuerzo.cs</c>), y la
/// duración sale de la carga y el ISP (línea 65). Como la torre sigue unida a la
/// cápsula (ver la diferencia declarada más abajo), el empuje <b>no se corta en
/// el desprendimiento</b>: sigue hasta agotar el grano. Lo que mueve a la cápsula
/// es entonces el impulso total del grano, no el instante del corte.
///
/// Diferencias con la referencia, declaradas:
///
/// - La referencia apaga todos los motores de la nave; acá el aborto apaga los
///   motores líquidos de la etapa activa, que es lo que hace
///   <see cref="Vessel.SetEngines"/> en este núcleo. Un booster sólido
///   encendido no se apaga: sigue quemando su carga hasta el final.
/// - <b>La referencia no desprende la torre.</b> El recorrido de
///   <c>modulo de escape de lanzamiento.Detach</c> arranca en la propia pieza del LES y la marca como
///   visitada antes de mirar nada (<c>modulo de escape de lanzamiento.cs</c>), y
///   después sólo mira las piezas vecinas () para disparar el
///   <c>modulo de separacion</c> de otra (); la pieza del LES no lleva
///   ninguno propio
///   `Detach`). Por eso —y es inferencia, no una línea: el referencia no dice qué
///   separador trae `activatedByLES`— la torre sigue montada sobre la cápsula
///   después del aborto: nada del módulo la vuelve a tocar, y sacarla exige que
///   el jugador dispare un separador propio (
///   461-464). Acá la torre se va con los escombros porque ya disparó su escape,
///   y de ahí sale el uso único sin contador.
/// - <b>El impulso se entrega de una vez y no como empuje sostenido.</b> Como la
///   torre deja la nave en el mismo paso que el aborto, un empuje que siguiera
///   quemando no tendría pieza que lo sostuviera: habría que inventar un
///   contador de quema que sobreviva al guardado y que el jugador podría
///   guardar a mitad de camino. El impulso total del grano produce sobre la
///   cápsula la misma velocidad final, y es lo que el vuelo aplica al separar.
/// - En la referencia de piezas no trae empuje ni ISP del LES
///   (<c>
///   motor queda en «—»), así que la magnitud es una calibración propia: el
///   grano se deriva de la masa seca con la proporción de la referencia y la
///   velocidad de escape efectiva se elige para que la cápsula se aleje a una
///   velocidad que se note, sin convertir el aborto en un salto orbital. Ver
///   <see cref="EscapeImpulse"/>.
///
/// Unidades: masa en toneladas, longitudes en metros de rejilla, impulso en
/// t·m/s y velocidad en m/s.
/// </summary>
public static class AbortRules
{
    /// <summary>
    /// Fracción de la masa seca de la torre que es grano de escape.
    ///
    /// Sale de la referencia: la pieza declara 2 t de masa húmeda y un 75 % de masa
    /// seca (<c>dryMassPercent = 0.75</c>,
    /// 192), así que el propelente es el 25 % restante, 0,5 t, sobre 1,5 t de
    /// masa seca: un tercio. Como acá el grano no se modela como recurso, esta
    /// proporción es la que lo recupera a partir del único dato que la torre sí
    /// declara.
    /// </summary>
    private const double GrainFraction = 1.0 / 3.0;

    /// <summary>
    /// Velocidad de escape efectiva del grano, en m/s.
    ///
    /// En la referencia no trae el ISP del LES, así que el valor es una elección
    /// declarada, no un dato de la referencia: con el grano de la torre del catálogo
    /// (0,5 t) da un impulso de 20 t·m/s, que sobre la cápsula de 4 t de este
    /// núcleo son 5 m/s de separación. Alcanza para que la etapa quede atrás a
    /// la vista y no para lanzar la cápsula a órbita desde la rampa. El impulso
    /// es momento, no velocidad: si cambia la masa de la cápsula, cambia la
    /// separación en la misma proporción.
    /// </summary>
    private const double ExhaustSpeed = 40.0;

    /// <summary>
    /// Prefijo de los identificadores de la torre de escape del catálogo. La
    /// pieza se reconoce por su id porque <see cref="PartDefinition"/> no
    /// declara hoy un campo propio para marcarla: el id es el dato que viaja al
    /// archivo de piezas y al guardado sin agregar formato, igual que en
    /// <see cref="TractionRules.IsWheel"/>.
    /// </summary>
    public const string IdPrefix = "escape_tower_";

    /// <summary>Indica si la definición es una torre de escape.</summary>
    /// <remarks>
    /// Se exige además la categoría <see cref="PartCategory.Structural"/>: un
    /// id que empiece con el prefijo en otra categoría no es la torre y no se
    /// toma por sistema de escape.
    /// </remarks>
    public static bool IsEscapeSystem(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return definition.Category == PartCategory.Structural
               && definition.Id.StartsWith(IdPrefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Indica si la nave tiene el sistema de escape unido.</summary>
    public static bool HasEscapeSystem(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        return vessel.Parts.Any(p => p.Attached && IsEscapeSystem(p.Definition));
    }

    /// <summary>
    /// Impulso total del motor de escape de una torre, en t·m/s.
    ///
    /// Es el impulso que el <c>modulo de motor de refuerzo</c> de la referencia entrega a lo largo
    /// de toda su quema, no el de un instante: grano por velocidad de escape
    /// efectiva. El grano no se modela como recurso, así que se deriva de la
    /// masa seca de la torre con la proporción de la referencia
    /// (<see cref="GrainFraction"/>), y la velocidad de escape efectiva es la
    /// calibración declarada en <see cref="ExhaustSpeed"/>.
    ///
    /// Dividido por la masa de lo que queda volando da la velocidad de
    /// separación, que es lo que <see cref="Abort"/> informa. Una pieza que no
    /// es torre de escape, o una torre sin masa, no aporta impulso.
    /// </summary>
    public static double EscapeImpulse(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (!IsEscapeSystem(definition) || !(definition.DryMass > 0))
        {
            return 0.0;
        }

        return definition.DryMass * GrainFraction * ExhaustSpeed;
    }

    /// <summary>
    /// Indica si la nave puede abortar ahora y, si no, por qué.
    ///
    /// Se rechaza la nave sin sistema de escape, la que no responde a los
    /// controles (sin control no hay orden que llegue al sistema, igual que a
    /// los motores), la que no tiene cápsula que desprender y la que ya
    /// abortó. El aborto ya usado se deduce del
    /// estado: la torre sigue en la lista de piezas pero ya no está unida, que
    /// es lo que deja el aborto (y también perderla por calor o separar esa
    /// etapa). No hay contador que pueda desincronizarse.
    /// </summary>
    /// <param name="vessel">Nave que se intenta abortar.</param>
    /// <param name="rejection">
    /// Motivo del rechazo, o <see cref="AbortRejection.None"/> cuando puede
    /// abortar. La frase que lo nombra la pone quien lo publica.
    /// </param>
    public static bool CanAbort(Vessel vessel, out AbortRejection rejection)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        if (!HasEscapeSystem(vessel))
        {
            rejection = vessel.Parts.Any(p => IsEscapeSystem(p.Definition))
                ? AbortRejection.EscapeLost
                : AbortRejection.EscapeMissing;
            return false;
        }

        if (!vessel.HasControl)
        {
            rejection = AbortRejection.NoControl;
            return false;
        }

        if (CapsuleOf(vessel) is null)
        {
            rejection = AbortRejection.NoCapsule;
            return false;
        }

        rejection = AbortRejection.None;
        return true;
    }

    /// <summary>
    /// Clave de la tabla con la frase que nombra el motivo. Es la única
    /// traducción del rechazo: el aviso de vuelo de
    /// <see cref="AbortResult.Rejection"/> y la tercera celda de la torre del HUD
    /// leen esta misma clave, así que la frase no tiene copia en el núcleo.
    /// </summary>
    public static string ReasonKey(AbortRejection rejection) => rejection switch
    {
        AbortRejection.EscapeLost => "hud.telemetry.tower.reason.escapeLost",
        AbortRejection.EscapeMissing => "hud.telemetry.tower.reason.escapeMissing",
        AbortRejection.NoControl => "hud.telemetry.tower.reason.noControl",
        AbortRejection.NoCapsule => "hud.telemetry.tower.reason.noCapsule",
        _ => string.Empty,
    };

    /// <summary>
    /// Frase del motivo para el aviso de vuelo, en el idioma activo. Sale de la
    /// tabla por <see cref="ReasonKey"/>, la misma que usa el HUD.
    /// </summary>
    private static string RejectionText(AbortRejection rejection)
        => Localization.Get(ReasonKey(rejection));

    /// <summary>
    /// Ejecuta el aborto de lanzamiento.
    ///
    /// Primero apaga los motores líquidos de la etapa activa, que es el orden
    /// de la referencia: la etapa que se queda abajo no puede seguir empujando. Un
    /// booster sólido encendido no se apaga; si queda por debajo del corte, el
    /// desprendimiento lo deja sin empuje. Después separa la cápsula: corta la
    /// nave en la base de la cápsula, de modo que lo que estaba debajo pierde la
    /// conexión y se va como escombro, y lo que está encima sigue con ella. La torre de escape también se va: ya cumplió.
    ///
    /// Al final reparte el impulso de las torres que se fueron sobre la masa que
    /// queda volando, y lo informa en <see cref="AbortResult.EscapeDeltaV"/>:
    /// aplicarlo es trabajo del vuelo, que es el único que tiene el cuerpo
    /// rígido. Así el aborto no deja a la cápsula flotando al lado de la etapa
    /// que abandonó.
    ///
    /// No lanza cuando no se puede abortar: devuelve el motivo y deja la nave
    /// intacta, porque el aborto es una orden del jugador y no un error de
    /// programación.
    /// </summary>
    /// <param name="vessel">Nave que aborta.</param>
    /// <returns>
    /// Si abortó, las piezas desprendidas y la velocidad de separación que gana
    /// lo que queda; si no, el motivo del rechazo.
    /// </returns>
    public static AbortResult Abort(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        if (!CanAbort(vessel, out AbortRejection rejection))
        {
            return new AbortResult(false, Array.Empty<PartInstance>(), RejectionText(rejection), 0.0);
        }

        PartInstance capsule = CapsuleOf(vessel)!;

        // Los motores se apagan antes de cortar, como en la referencia: si se
        // cortara primero, la etapa que se va quedaría empujando.
        vessel.SetEngines(false);

        var lost = new List<PartInstance>();

        // Impulso del escape: varias torres son varios motores, así que se
        // suman. Se lee de la definición y no de la pieza, así que da igual que
        // la torre esté por desprenderse en este mismo paso.
        double escapeImpulse = 0.0;

        // La torre ya disparó su escape: se va con los escombros. Es lo que
        // deja el uso único sin campo de estado (ver el comentario de la clase).
        foreach (PartInstance tower in vessel.Parts
                     .Where(p => p.Attached && IsEscapeSystem(p.Definition))
                     .ToList())
        {
            escapeImpulse += EscapeImpulse(tower.Definition);
            Detach(tower, lost);
        }

        // El corte es la base de la cápsula: lo que queda por debajo pierde la
        // unión con ella y deja de ser nave. Lo que está encima (un cono, un
        // puerto de atraque) sigue con la cápsula.
        double capsuleBase = GridRect.Of(capsule).MinY - 1e-9;

        var above = vessel.Parts
            .Where(p => p.Attached && GridRect.Of(p).MinY >= capsuleBase)
            .ToList();

        HashSet<int> keep = PartStructure.ConnectedTo(above, capsule);

        foreach (PartInstance part in vessel.Parts.Where(p => p.Attached).ToList())
        {
            if (!keep.Contains(part.Id))
            {
                Detach(part, lost);
            }
        }

        // La etapa activa no puede quedar apuntando a una etapa que ya no
        // existe en la nave: la cápsula vuela su propia etapa desde ahora.
        vessel.EnsureActiveStageHasParts();
        vessel.RecalculateMassProperties();

        // Más masa que arrastrar, menos velocidad para el mismo impulso.
        double deltaV = vessel.TotalMass > 0.0 ? escapeImpulse / vessel.TotalMass : 0.0;

        return new AbortResult(true, lost, null, deltaV);
    }

    /// <summary>
    /// Deja la pieza fuera de la nave con el mismo estado que
    /// <see cref="Vessel.TryDetach"/>: desprendida y con el motor apagado, para
    /// que una etapa cortada no siga empujando.
    /// </summary>
    private static void Detach(PartInstance part, List<PartInstance> lost)
    {
        part.Attached = false;
        part.EngineOn = false;
        lost.Add(part);
    }

    /// <summary>
    /// Pieza de mando que hace de cápsula. Se prefiere la que exige tripulación
    /// (la cápsula propiamente dicha) y, si no hay, se toma cualquier pieza de
    /// mando, como el núcleo de sonda: el aborto lo desprende igual.
    /// </summary>
    private static PartInstance? CapsuleOf(Vessel vessel)
    {
        PartInstance? crewed = vessel.Parts.FirstOrDefault(p => p.Attached
                                                               && p.Definition.Category == PartCategory.Command
                                                               && p.Definition.CrewCapacity > 0);

        return crewed ?? vessel.Parts.FirstOrDefault(p => p.Attached
                                                          && p.Definition.Category == PartCategory.Command);
    }
}
