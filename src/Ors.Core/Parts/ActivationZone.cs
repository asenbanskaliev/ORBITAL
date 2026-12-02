using Ors.Core.Physics;

namespace Ors.Core.Parts;

/// <summary>
/// Acción que dispara una zona de activación.
///
/// Son las acciones que el jugador puede tocar directamente sobre una pieza en
/// vuelo: abrir el paracaídas de esa pieza, encender su motor, separar su
/// carenado, poner a girar su anillo de gravedad, inflar y desinflar su globo,
/// anclar y soltar la nave como base, reabastecer con ella a la nave visitante o
/// repararla con la batería de la base.
/// </summary>
public enum ActivationAction
{
    /// <summary>Despliega el paracaídas de la pieza.</summary>
    DeployParachute,

    /// <summary>Enciende el motor de la pieza.</summary>
    ToggleEngine,

    /// <summary>Separa el carenado de la pieza.</summary>
    SplitFairing,

    /// <summary>Pone a girar el anillo de gravedad de la pieza.</summary>
    SpinGravityRing,

    /// <summary>Infla el globo de la pieza sin gastar su reserva de gas.</summary>
    InflateBalloon,

    /// <summary>Purga el globo de la pieza y lo deja sin sustentación.</summary>
    DeflateBalloon,

    /// <summary>Ancla la nave como base sobre el suelo.</summary>
    AnchorBase,

    /// <summary>Suelta el anclaje y devuelve la nave al vuelo libre.</summary>
    ReleaseBase,

    /// <summary>
    /// Reabastece con el combustible de la base a la nave visitante apoyada al
    /// lado. Es la acción que pide <see cref="BaseRules.Refuel"/>.
    /// </summary>
    RefuelFromBase,

    /// <summary>
    /// Repara con la batería de la base las piezas unidas dañadas de la nave
    /// visitante apoyada al lado. Es la acción que pide
    /// <see cref="BaseRules.Repair"/>.
    /// </summary>
    RepairFromBase,
}

/// <summary>
/// Zona clicable de una pieza en vuelo: la pieza tocada, el nombre de la acción
/// y la acción que dispara.
///
/// En la obra de referencia cada pieza declara un polígono
/// (<c>modulo de zona de activacion</c>) y el jugador toca ese polígono en pantalla para
/// accionarla, en lugar de usar un botón de etapa. Acá la zona es la pieza
/// entera: el núcleo no tiene geometría de pantalla ni mallas, solo la rejilla
/// de un metro, así que la capa de presentación traduce el toque sobre el
/// dibujo de la pieza a esta zona. Es la misma simplificación que ya usan
/// <see cref="CoverageRules"/> y la rejilla de construcción: la forma exacta del
/// polígono no cambia el comportamiento observable.
/// </summary>
/// <param name="Part">Pieza que ofrece la zona.</param>
/// <param name="Name">Nombre de la acción, en lenguaje del jugador.</param>
/// <param name="Action">Acción que dispara la zona.</param>
public sealed record ActivationZone(PartInstance Part, string Name, ActivationAction Action)
{
    public override string ToString() => $"{Name} ({Part})";
}

/// <summary>
/// Zonas de activación disponibles en vuelo y la ejecución de su acción.
///
/// Una pieza ofrece zona solo mientras su acción tiene sentido: un paracaídas
/// todavía cerrado, un motor apagado o un carenado unido. Cuando la acción ya
/// ocurrió la zona desaparece, igual que en la referencia la zona deja de
/// responder después de usarse. La excepción es el anillo de gravedad: su giro
/// en curso vive en el simulador, no en la nave, así que la zona se sigue
/// ofreciendo mientras la pieza esté unida y su toque alterna entre encenderlo y
/// detenerlo; la rampa la avanza el paso de vuelo, no el toque. El
/// globo alterna entre inflar y desinflar: siempre ofrece la acción que le
/// falta, también cuando está agotado, para que el jugador reciba el motivo.
///
/// Diferencia con la obra de referencia: la referencia asocia a cada pieza uno o
/// varios polígonos con su propia acción. Acá la zona es la pieza completa
/// (ver <see cref="ActivationZone"/>) y las acciones se resuelven con las reglas
/// que ya existen en el núcleo: el despliegue valida con
/// <see cref="ParachuteRules"/>, el encendido respeta <see cref="CoverageRules"/>,
/// la separación del carenado usa <see cref="FairingSplit"/>, el giro del
/// anillo lo resuelve <see cref="ArtificialGravity"/>, el globo lo resuelven
/// <see cref="BalloonRules.TryInflate"/> y <see cref="BalloonRules.TryDeflate"/>,
/// el anclaje lo resuelven <see cref="BaseRules.CanAnchor"/>,
/// <see cref="BaseRules.Anchor"/> y <see cref="BaseRules.Release"/>, el
/// reabastecimiento lo resuelve <see cref="BaseRules.Refuel"/> y la reparación
/// la resuelve <see cref="BaseRules.Repair"/>.
/// No hay una segunda copia de esas reglas.
///
/// Las acciones que compiten por el mismo toque se ofrecen según el estado, y
/// el motivo del rechazo viaja al jugador tal cual: el Alt+clic lo muestra sin
/// reescribirlo.
/// </summary>
public static class ActivationZones
{
    /// <summary>
    /// Prefijo de identificador con el que se reconoce un anillo de gravedad.
    ///
    /// A diferencia del carenado, que ya se lee de
    /// <see cref="PartDefinition.IsFairing"/>, <see cref="PartDefinition"/> no
    /// expone una bandera para el anillo: se usa la convención de nombre del
    /// identificador. Cuando la definición tenga la bandera, esta detección pasa
    /// a ser una propiedad de la pieza.
    /// </summary>
    private const string GravityRingIdPrefix = "gravity_ring";

    /// <summary>
    /// Gravedad artificial que pide la zona del anillo, en m/s2. Es la misma
    /// gravedad que se siente en la superficie terrestre: el jugador toca el
    /// anillo para tener "un piso de 1 g" en el borde.
    /// </summary>
    private const double GravityRingGravity = 9.8;

    /// <summary>
    /// Nombre con el que el módulo de base ofrece anclarse.
    /// </summary>
    private const string AnchorName = "Anclar base";

    /// <summary>
    /// Nombre con el que el módulo de base ofrece soltar el anclaje.
    /// </summary>
    private const string ReleaseName = "Soltar base";

    /// <summary>
    /// Nombre con el que el módulo de base ofrece reabastecer a la visitante.
    /// </summary>
    private const string RefuelName = "Reabastecer desde base";

    /// <summary>
    /// Nombre con el que el módulo de base ofrece reparar a la visitante.
    /// </summary>
    private const string RepairName = "Reparar desde base";

    /// <summary>
    /// Duración del tramo de servicio que paga cada toque sobre la zona de
    /// reparación, en segundos de juego.
    ///
    /// Es una perilla declarada, igual que el tramo del anillo de gravedad:
    /// con <see cref="BaseRules.RepairIntegrityPerSecond"/> valiendo 0.02, un
    /// toque devuelve 0.2 de integridad (un quinto de pieza) y cuesta 2 unidades
    /// de batería, que es el caso del criterio 4 del diseño de bases. Una
    /// batería de <c>battery_1x1</c> (120 unidades) alcanza para 60 toques: cada toque
    /// gasta 2 unidades, no un punto de integridad.
    /// </summary>
    private const double RepairServiceSeconds = 10.0;

    /// <summary>
    /// Radio interior del anillo de gravedad de la pieza, en metros: la mitad de
    /// su ancho de rejilla.
    ///
    /// Es la única fuente del radio. El giro del anillo lo pide con este valor
    /// (<see cref="TrySpinGravityRing"/>) y la capa de presentación lo lee para
    /// publicar la gravedad que siente el borde; cuando el HUD copiaba la cuenta
    /// (<c>Width / 2.0</c>) cualquier variante de anillo con otro radio habría
    /// publicado en pantalla una gravedad que el núcleo no usa.
    /// </summary>
    /// <param name="definition">Definición de la pieza de anillo.</param>
    public static double GravityRingRadius(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return definition.Width / 2.0;
    }

    /// <summary>
    /// Zonas disponibles en la nave, en el orden en que las piezas fueron
    /// agregadas. Solo cuentan las piezas unidas.
    ///
    /// Sin vuelo ni flota no hay forma de saber si la base tiene una visitante
    /// al lado, así que esta variante deja al módulo de base con el anclaje y
    /// el suelte. La variante con flota es la que ofrece el servicio.
    /// </summary>
    /// <param name="vessel">Nave que se consulta.</param>
    public static IReadOnlyList<ActivationZone> Zones(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        return Collect(vessel, baseSimulator: null, fleet: null);
    }

    /// <summary>
    /// Zonas disponibles en la nave con el vuelo y la flota a la vista.
    ///
    /// La flota es lo único del núcleo que conoce a la base y a la visitante a
    /// la vez, así que es el dato que decide si el módulo de base ofrece el
    /// servicio en lugar de soltar. Sin ella no hay forma honesta de elegir
    /// la nave cliente: el jugador vería el servicio sobre cualquier base y el
    /// motor de reglas no tendría a quién servir.
    /// </summary>
    /// <param name="vessel">Nave que se consulta; es la nave de <paramref name="simulator"/>.</param>
    /// <param name="simulator">Vuelo que aporta cuerpo, modo y posición de la base.</param>
    /// <param name="fleet">Flota que aporta las posibles naves visitantes.</param>
    public static IReadOnlyList<ActivationZone> Zones(
        Vessel vessel,
        FlightSimulator simulator,
        VesselFleet fleet)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        ArgumentNullException.ThrowIfNull(simulator);
        ArgumentNullException.ThrowIfNull(fleet);

        return Collect(vessel, simulator, fleet);
    }

    private static List<ActivationZone> Collect(
        Vessel vessel,
        FlightSimulator? baseSimulator,
        VesselFleet? fleet)
    {
        var zones = new List<ActivationZone>();
        foreach (var part in vessel.Parts)
        {
            if (!part.Attached)
            {
                continue;
            }

            // Una pieza tiene una sola zona a la vez: la acción pendiente más
            // concreta. Ninguna pieza del catálogo es motor y paracaídas a la
            // vez, así que el orden solo documenta la prioridad.
            if (part.Definition.HasParachute && !part.ParachuteDeployed)
            {
                zones.Add(new ActivationZone(part, "Desplegar paracaídas", ActivationAction.DeployParachute));
            }
            else if (part.IsEngine && !part.EngineOn)
            {
                zones.Add(new ActivationZone(part, "Encender motor", ActivationAction.ToggleEngine));
            }
            else if (part.Definition.IsFairing)
            {
                zones.Add(new ActivationZone(part, "Separar carenado", ActivationAction.SplitFairing));
            }
            else if (IsGravityRing(part.Definition))
            {
                // El anillo ofrece la zona siempre que esté unido y su acción
                // alterna: el nombre dice lo que va a pasar con este toque. Sin
                // el vuelo a la vista no hay giro en curso que consultar, así
                // que la variante sin simulador ofrece encenderlo.
                bool turning = baseSimulator is not null && ArtificialGravity.IsEnabled(baseSimulator);

                zones.Add(new ActivationZone(
                    part,
                    turning ? "Detener el anillo" : "Hacer girar el anillo",
                    ActivationAction.SpinGravityRing));
            }
            else if (BalloonRules.IsBalloon(part.Definition))
            {
                // El globo alterna entre las dos acciones que le faltan: inflado
                // se ofrece desinflarlo, plegado se ofrece volver a inflarlo. La
                // zona se ofrece aunque la regla vaya a rechazar (sin aire o sin
                // gas): así el jugador ve el motivo en vez de un silencio.
                zones.Add(BalloonRules.IsInflated(part)
                    ? new ActivationZone(part, "Desinflar globo", ActivationAction.DeflateBalloon)
                    : new ActivationZone(part, "Inflar globo", ActivationAction.InflateBalloon));
            }
            else if (BaseRules.IsBaseModule(part.Definition) && part.Integrity > 0.0)
            {
                // Un módulo de base desprendido o roto no sostiene una base y no
                // ofrece zona.
                zones.Add(BaseZone(vessel, part, baseSimulator, fleet));
            }
        }

        return zones;
    }

    /// <summary>
    /// Zona que ofrece el módulo de base: anclar, reparar, reabastecer o soltar.
    ///
    /// Una pieza ofrece una sola zona a la vez, así que las cuatro acciones
    /// compiten por el mismo toque. El orden es el del estado de la nave y de la
    /// visitante: sin anclar se ofrece anclar; anclada y con una visitante que
    /// <see cref="BaseRules.CanServe"/> acepte ahora se ofrece el servicio que
    /// esa visitante necesita, que es lo que el jugador viene a hacer con una
    /// base ocupada; y anclada sin nadie en condiciones se ofrece soltar, que es
    /// la vuelta atrás.
    ///
    /// Regla de convivencia entre las dos acciones de servicio: reparar gana el
    /// toque cuando la visitante tiene piezas unidas dañadas, porque es el
    /// único servicio que puede hacer algo por ella; si está sana, la zona
    /// ofrece reabastecer. Sin piezas dañadas y con el tanque lleno la zona
    /// sigue ofreciendo reabastecer y la primitiva devuelve su motivo («la nave
    /// de destino no tiene espacio para ese recurso»), porque soltar el anclaje
    /// desde un toque que el jugador dio para pedir servicio sería una acción
    /// destructiva disfrazada de servicio.
    ///
    /// El servicio solo gana el toque cuando hay una visitante que la regla
    /// aceptaría: mismo cuerpo, apoyada y a menos de
    /// <see cref="BaseRules.MaxServiceDistance"/>. Antes bastaba con que
    /// existiera otra nave en la flota, aunque estuviera en otro cuerpo o a
    /// kilómetros, y eso dejaba al jugador sin la única acción que suelta una
    /// base anclada. La regla de servicio no puede costar la salida del anclaje.
    ///
    /// Trade-off declarado de filtrar por <see cref="BaseRules.CanServe"/>: el
    /// jugador ya no recibe el motivo «está a N m y el máximo es 5 m» ni «la
    /// nave visitante está en otro cuerpo» al tocar el módulo, porque en esos
    /// casos la zona ofrece soltar. El motivo sigue disponible para quien llame
    /// a la regla directamente, pero la zona prioriza la acción que el jugador
    /// puede ejecutar. La alternativa de una segunda zona de servicio que no
    /// compitiera con soltar se descartó: <see cref="ActivationZones"/> expone
    /// una zona por pieza y el toque de la escena resuelve con la primera zona
    /// (<c>FirstOrDefault</c>), así que una segunda zona sería inalcanzable sin
    /// tocar la capa de presentación, fuera de la superficie de este arreglo.
    /// </summary>
    private static ActivationZone BaseZone(
        Vessel vessel,
        PartInstance part,
        FlightSimulator? baseSimulator,
        VesselFleet? fleet)
    {
        if (!vessel.IsAnchored)
        {
            return new ActivationZone(part, AnchorName, ActivationAction.AnchorBase);
        }

        FlightSimulator? client = baseSimulator is not null && fleet is not null
            ? ServableVisitor(baseSimulator, fleet)
            : null;

        if (client is not null)
        {
            return BaseRules.HasDamagedParts(client.Vessel)
                ? new ActivationZone(part, RepairName, ActivationAction.RepairFromBase)
                : new ActivationZone(part, RefuelName, ActivationAction.RefuelFromBase);
        }

        return new ActivationZone(part, ReleaseName, ActivationAction.ReleaseBase);
    }

    /// <summary>
    /// Ejecuta la acción de la zona de la pieza indicada.
    ///
    /// Si la pieza no tiene zona disponible se rechaza con un motivo y no se
    /// toca nada. Cuando la acción falla por una regla de vuelo (por ejemplo, un
    /// paracaídas a velocidad excesiva o un motor tapado) también se devuelve el
    /// motivo de esa regla y el estado queda como estaba.
    ///
    /// Esta variante no conoce la flota, así que no puede elegir la nave
    /// visitante y no ofrece el servicio (reabastecer ni reparar): el módulo de
    /// base queda con su anclaje y su suelte. La variante con flota es la del
    /// jugador.
    /// </summary>
    /// <param name="vessel">Nave a la que pertenece la pieza.</param>
    /// <param name="part">Pieza tocada en vuelo.</param>
    /// <param name="simulator">Vuelo que aporta atmósfera, velocidad y estado.</param>
    /// <param name="reason">Motivo del rechazo; vacío si la acción se ejecutó.</param>
    public static bool TryActivate(
        Vessel vessel,
        PartInstance part,
        FlightSimulator simulator,
        out string reason)
        => Activate(vessel, part, simulator, fleet: null, out reason);

    /// <summary>
    /// Ejecuta la acción de la zona de la pieza indicada, con la flota a la
    /// vista.
    ///
    /// La flota es lo que permite resolver la nave cliente de las acciones de
    /// servicio: se elige la visitante más cercana que <see cref="BaseRules.CanServe"/>
    /// acepte ahora. Si no hay ninguna, la zona del módulo de base ofrece soltar
    /// en lugar del servicio, así que este camino no devuelve un motivo de
    /// servicio imposible.
    /// </summary>
    /// <param name="vessel">Nave a la que pertenece la pieza.</param>
    /// <param name="part">Pieza tocada en vuelo.</param>
    /// <param name="simulator">Vuelo que aporta atmósfera, velocidad y estado.</param>
    /// <param name="fleet">Flota que aporta las posibles naves visitantes.</param>
    /// <param name="reason">Motivo del rechazo; vacío si la acción se ejecutó.</param>
    public static bool TryActivate(
        Vessel vessel,
        PartInstance part,
        FlightSimulator simulator,
        VesselFleet fleet,
        out string reason)
    {
        ArgumentNullException.ThrowIfNull(fleet);

        return Activate(vessel, part, simulator, fleet, out reason);
    }

    private static bool Activate(
        Vessel vessel,
        PartInstance part,
        FlightSimulator simulator,
        VesselFleet? fleet,
        out string reason)
    {
        ArgumentNullException.ThrowIfNull(vessel);
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(simulator);

        IReadOnlyList<ActivationZone> zones = fleet is null
            ? Zones(vessel)
            : Zones(vessel, simulator, fleet);

        ActivationZone? zone = zones.FirstOrDefault(z => ReferenceEquals(z.Part, part));
        if (zone is null)
        {
            reason = $"la pieza {Name(part)} no tiene una acción disponible en vuelo";
            return false;
        }

        return zone.Action switch
        {
            ActivationAction.DeployParachute => TryDeployParachute(part, simulator, out reason),
            ActivationAction.ToggleEngine => TryStartEngine(vessel, part, out reason),
            ActivationAction.SplitFairing => TrySplitFairing(part, simulator, out reason),
            ActivationAction.SpinGravityRing => TrySpinGravityRing(part, simulator, out reason),
            ActivationAction.InflateBalloon => TryInflateBalloon(part, simulator, out reason),
            ActivationAction.DeflateBalloon => TryDeflateBalloon(part, out reason),
            ActivationAction.AnchorBase => TryAnchorBase(simulator, out reason),
            ActivationAction.ReleaseBase => TryReleaseBase(simulator, out reason),
            ActivationAction.RefuelFromBase => TryRefuelFromBase(simulator, fleet, out reason),
            ActivationAction.RepairFromBase => TryRepairFromBase(simulator, fleet, out reason),
            _ => RejectUnknown(out reason),
        };
    }

    /// <summary>
    /// Despliega el paracaídas de la pieza.
    ///
    /// Las condiciones de vuelo son las de <see cref="ParachuteRules"/>: la
    /// misma regla que usa <see cref="Vessel.TryDeployParachutes"/>. La
    /// diferencia es el alcance: acá se abre solo el paracaídas tocado, no todos
    /// los de la nave, porque la zona pertenece a una pieza concreta.
    /// </summary>
    private static bool TryDeployParachute(PartInstance part, FlightSimulator simulator, out string reason)
    {
        ParachuteCheck check = ParachuteRules.CanDeploy(simulator);
        if (!check.CanDeploy)
        {
            reason = check.Reason;
            return false;
        }

        part.ParachuteDeployed = true;
        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Enciende el motor de la pieza.
    ///
    /// Reusa <see cref="CoverageRules"/>: un motor tapado por otra pieza no
    /// enciende y se devuelve el motivo que ve el jugador. No se consulta la
    /// etapa activa porque la zona es de la pieza, no del control de etapas: el
    /// empuje solo cuenta cuando esa etapa pasa a estar activa.
    /// </summary>
    private static bool TryStartEngine(Vessel vessel, PartInstance part, out string reason)
    {
        string? covered = CoverageRules.WhyCovered(vessel, part);
        if (covered is not null)
        {
            reason = covered;
            return false;
        }

        part.EngineOn = true;
        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Separa el carenado de la pieza.
    ///
    /// La separación la resuelve <see cref="FairingSplit"/>, que desprende el
    /// carenado y las piezas aerodinámicas que lo tocan y recalcula masa y
    /// etapas. Los fragmentos no desaparecen: los convierte en escombros
    /// <see cref="FlightSimulator.SeparateFairing"/>, que es el único que conoce
    /// el cuerpo rígido y puede darles velocidad de separación. La zona no sabe
    /// de escombros, solo pide la separación y recibe si ocurrió. No pasa por
    /// <see cref="Vessel.TryDetach(PartInstance, DetachCause)"/> porque el
    /// recorte supone que el carenado no era puente entre piezas de otra
    /// categoría: si lo fuera, las piezas que quedaran separadas por su culpa
    /// no se recortarían. La referencia parte el carenado en dos mitades que se
    /// abren; acá alcanza con liberar la pieza, que es el mismo comportamiento
    /// observable sobre la nave que sigue volando.
    /// </summary>
    private static bool TrySplitFairing(PartInstance part, FlightSimulator simulator, out string reason)
    {
        if (!simulator.SeparateFairing(part))
        {
            reason = "El carenado no se pudo separar.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Alterna el interruptor del anillo de gravedad de la pieza: el primer toque
    /// lo enciende y el siguiente lo apaga.
    ///
    /// No reimplementa la física ni avanza la rampa: solo cambia el pedido en
    /// <see cref="ArtificialGravity.Toggle"/>, y es el paso de vuelo
    /// (<see cref="ArtificialGravity.Advance"/>) el que mueve el giro con tiempo
    /// simulado. Arrancar exige nave viva y batería, así que
    /// <see cref="ArtificialGravity.CanSpin"/> rechaza con su motivo y el estado
    /// queda como estaba; frenar no gasta nada y se permite siempre. El radio
    /// sale de <see cref="GravityRingRadius"/>, la misma fuente que lee la capa
    /// de presentación: un anillo más ancho gira con su propio radio.
    /// </summary>
    private static bool TrySpinGravityRing(
        PartInstance part,
        FlightSimulator simulator,
        out string reason)
    {
        bool starting = ArtificialGravity.CanStart(simulator);

        if (starting && !ArtificialGravity.CanSpin(simulator, out reason))
        {
            return false;
        }

        SpinSwitch command = ArtificialGravity.Toggle(
            simulator,
            GravityRingGravity,
            GravityRingRadius(part.Definition));

        if (command == SpinSwitch.Busy)
        {
            reason = "el anillo todavia esta frenando";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Infla el globo de la pieza.
    ///
    /// La regla es la de <see cref="BalloonRules.TryInflate"/>: pide la bolsa
    /// plegada, reserva de gas y aire con densidad suficiente. El aire sale del
    /// vuelo (<see cref="FlightSimulator.AirDensity"/>), así que en el vacío se
    /// rechaza con el motivo de la referencia; el gas no se toca al inflar.
    /// </summary>
    private static bool TryInflateBalloon(PartInstance part, FlightSimulator simulator, out string reason)
        => BalloonRules.TryInflate(part, simulator.AirDensity, out reason);

    /// <summary>
    /// Desinfla el globo de la pieza.
    ///
    /// La regla es la de <see cref="BalloonRules.TryDeflate"/>: purga la bolsa y
    /// deja el gas intacto, así que el globo puede volver a inflarse mientras le
    /// quede reserva. El rechazo deja la pieza como estaba.
    /// </summary>
    private static bool TryDeflateBalloon(PartInstance part, out string reason)
        => BalloonRules.TryDeflate(part, out reason);

    /// <summary>
    /// Ancla la nave del vuelo como base.
    ///
    /// La regla es la de <see cref="BaseRules.Anchor"/>, que valida con
    /// <see cref="BaseRules.CanAnchor"/> antes de encender la bandera. El motivo
    /// del rechazo sale tal cual de la regla: es el texto que el Alt+clic ya
    /// muestra al jugador.
    /// </summary>
    private static bool TryAnchorBase(FlightSimulator simulator, out string reason)
    {
        AnchorResult result = BaseRules.Anchor(simulator);
        reason = result.Rejection ?? string.Empty;
        return result.Anchored;
    }

    /// <summary>
    /// Suelta el anclaje de la nave del vuelo.
    ///
    /// La regla es la de <see cref="BaseRules.Release"/>: apaga la misma bandera
    /// y no valida nada, así que soltar una nave ya suelta no cambia nada.
    /// </summary>
    private static bool TryReleaseBase(FlightSimulator simulator, out string reason)
    {
        BaseRules.Release(simulator.Vessel);
        reason = string.Empty;
        return true;
    }

    private static bool RejectUnknown(out string reason)
    {
        reason = "la acción de la zona no está implementada";
        return false;
    }

    /// <summary>
    /// Reabastece a la nave visitante con el combustible de la base.
    ///
    /// La regla es la de <see cref="BaseRules.Refuel"/>, que valida con
    /// <see cref="BaseRules.CanServe"/> antes de tocar un tanque: el motivo del
    /// rechazo sale tal cual de la regla, es el texto que el Alt+clic ya
    /// muestra. La cantidad pedida es la capacidad de combustible de la
    /// visitante, así que la primitiva la recorta a lo que la base tenga y a lo
    /// que quepa. <see cref="DockedTransfer.Move"/> llena un solo tanque de
    /// destino por llamada, igual que la rampa del anillo avanza un tramo por
    /// toque, y elige el tanque de menor <c>GridY</c>: una visitante con varios
    /// tanques se llena por partes, un toque por tanque. Agotado un lado, el
    /// toque siguiente devuelve el motivo de la primitiva («la nave de destino
    /// no tiene espacio para ese recurso» con el cliente lleno, «la nave de
    /// origen no tiene ese recurso» con la base seca) en lugar de un silencio.
    /// </summary>
    private static bool TryRefuelFromBase(
        FlightSimulator baseSimulator,
        VesselFleet? fleet,
        out string reason)
    {
        if (fleet is null)
        {
            // Defensiva: la zona del servicio solo se ofrece con la flota a la
            // vista, así que este camino no lo alcanza el Alt+clic.
            reason = "hace falta la flota para buscar la nave visitante";
            return false;
        }

        FlightSimulator? client = ServableVisitor(baseSimulator, fleet);
        if (client is null)
        {
            reason = "no hay otra nave a la que reabastecer";
            return false;
        }

        double capacity = client.Vessel.Parts
            .Where(part => part.Attached)
            .Sum(part => part.Definition.FuelCapacity);

        if (!(capacity > 0.0))
        {
            reason = "la nave visitante no tiene tanque de combustible";
            return false;
        }

        TransferResult result = BaseRules.Refuel(baseSimulator, client, capacity);
        reason = result.Rejection ?? string.Empty;
        return result.Moved > 0.0;
    }

    /// <summary>
    /// Repara a la nave visitante con la batería de la base.
    ///
    /// La regla es la de <see cref="BaseRules.Repair"/>, que valida con
    /// <see cref="BaseRules.CanServe"/> antes de tocar una pieza: el motivo del
    /// rechazo sale tal cual de la regla, es el texto que el Alt+clic ya
    /// muestra. La nave cliente se elige con <see cref="ServableVisitor"/>, la
    /// misma que elige el reabastecimiento, así que las dos acciones de servicio
    /// atienden siempre a la misma visitante.
    ///
    /// El tramo de servicio que paga el toque es
    /// <see cref="RepairServiceSeconds"/>: un toque devuelve 0.2 de integridad y
    /// cuesta 2 unidades de batería. Reparar una nave con varias piezas dañadas
    /// pide varios toques, igual que la rampa del anillo de gravedad avanza un
    /// tramo por toque y el reabastecimiento llena un tanque por toque.
    /// </summary>
    private static bool TryRepairFromBase(
        FlightSimulator baseSimulator,
        VesselFleet? fleet,
        out string reason)
    {
        if (fleet is null)
        {
            // Defensiva: la zona de servicio solo se ofrece con la flota a la
            // vista, así que este camino no lo alcanza el Alt+clic.
            reason = "hace falta la flota para buscar la nave visitante";
            return false;
        }

        FlightSimulator? client = ServableVisitor(baseSimulator, fleet);
        if (client is null)
        {
            reason = "no hay otra nave a la que reparar";
            return false;
        }

        RepairResult result = BaseRules.Repair(baseSimulator, client, RepairServiceSeconds);
        reason = result.Rejection ?? string.Empty;
        return result.IntegrityRepaired > 0.0;
    }

    /// <summary>
    /// Nave visitante que la base puede atender ahora, o <c>null</c> si no hay
    /// ninguna.
    ///
    /// Es la intersección entre «hay otra nave en la flota» y «la regla la
    /// aceptaría»: la más cercana que <see cref="BaseRules.CanServe"/> acepte,
    /// es decir, en el mismo cuerpo, apoyada y a menos de
    /// <see cref="BaseRules.MaxServiceDistance"/>. La misma función elige al
    /// cliente de la zona y al de <see cref="BaseRules.Refuel"/> y
    /// <see cref="BaseRules.Repair"/>, así que la acción ofrecida y la nave
    /// servida no pueden divergir.
    ///
    /// Las visitantes que la regla rechaza no se devuelven: antes se elegía la
    /// más cercana del mismo cuerpo (o de cualquier cuerpo) sólo para que el
    /// motivo del rechazo llegara al jugador, pero eso le costaba al módulo la
    /// acción de soltar. La base no se cuenta a sí misma. Los empates los gana
    /// la primera nave en el orden de alta de la flota, así que el resultado es
    /// determinista.
    /// </summary>
    private static FlightSimulator? ServableVisitor(FlightSimulator baseSimulator, VesselFleet fleet)
    {
        FlightSimulator? servable = null;
        double servableDistance = double.PositiveInfinity;

        foreach (FlightSimulator candidate in fleet.Vessels)
        {
            if (ReferenceEquals(candidate, baseSimulator))
            {
                continue;
            }

            double distance = (candidate.RigidBody.Position - baseSimulator.RigidBody.Position).Magnitude;

            if (distance < servableDistance && BaseRules.CanServe(baseSimulator, candidate, out _))
            {
                servableDistance = distance;
                servable = candidate;
            }
        }

        return servable;
    }

    /// <summary>Indica si la definición describe un anillo de gravedad.</summary>
    private static bool IsGravityRing(PartDefinition definition)
        => definition.Id.StartsWith(GravityRingIdPrefix, StringComparison.OrdinalIgnoreCase);

    private static string Name(PartInstance part) => $"{part.Definition.DisplayName}#{part.Id}";
}
