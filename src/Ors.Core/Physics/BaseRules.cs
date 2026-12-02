using System.Globalization;
using Ors.Core.Numerics;
using Ors.Core.Parts;

namespace Ors.Core.Physics;

/// <summary>
/// Resultado de intentar anclar una nave como base.
/// <see cref="Anchored"/> indica si la bandera quedó encendida y
/// <see cref="Rejection"/> explica el motivo cuando no se ancló nada.
///
/// Tiene la misma forma que <see cref="TransferResult"/> y
/// <see cref="AbortResult"/>: un anclaje imposible se describe en el resultado y
/// deja la nave intacta, porque el jugador puede intentarlo desde la interfaz en
/// cualquier momento.
/// </summary>
public readonly record struct AnchorResult(bool Anchored, string? Rejection);

/// <summary>
/// Resultado de una reparación en una base.
///
/// <see cref="IntegrityRepaired"/> es la integridad total devuelta a las piezas
/// de la nave visitante, de 0 a 1 (0.2 es un quinto de pieza entera), y
/// <see cref="PowerSpent"/> son las unidades de batería que pagó la base.
/// <see cref="Rejection"/> explica el motivo cuando no se reparó nada, con la
/// misma forma que <see cref="TransferResult"/>.
/// </summary>
public readonly record struct RepairResult(
    double IntegrityRepaired,
    double PowerSpent,
    string? Rejection);

/// <summary>
/// Reglas de una base planetaria.
///
/// Una base no es un objeto nuevo del mundo: es la misma <see cref="Vessel"/> de
/// siempre, apoyada en el suelo (<see cref="FlightMode.Landed"/>), con un módulo
/// de base unido y con la bandera <see cref="Vessel.IsAnchored"/> encendida
/// (diseño en <c>analisis/DISENO-BASES.md</c>). Por eso acá no hay física nueva:
/// cuerpo rígido, rejilla, apoyo y persistencia ya existen y la base los usa
/// tal como están.
///
/// Esta unidad implementa el anclaje y el servicio por cercanía: la base es un
/// punto de servicio, no un puerto de atraque, porque <see cref="DockingRules"/>
/// exige los ejes a π y dos naves apoyadas y derechas nunca lo cumplen. La
/// reparación con batería (<see cref="Repair"/>) completa el servicio de la
/// unidad 6 del plan.
///
/// No hay módulo dla obra de referencia que copiar: la referencia no tiene
/// bases. Las condiciones y los números son elección declarada.
/// </summary>
public static class BaseRules
{
    /// <summary>
    /// Prefijo de los identificadores de módulo de base del catálogo.
    ///
    /// La pieza se reconoce por su id y su categoría, no por una tabla lateral:
    /// el id es el dato que viaja al archivo de piezas y al guardado sin agregar
    /// formato, igual que en <see cref="AbortRules.IsEscapeSystem"/> y
    /// <see cref="TractionRules.IsWheel"/>.
    /// </summary>
    public const string IdPrefix = "base_core_";

    /// <summary>Indica si la definición es un módulo de base.</summary>
    /// <remarks>
    /// Se exige además la categoría <see cref="PartCategory.Utility"/>: un id
    /// que empiece con el prefijo en otra categoría no es un módulo de base.
    /// </remarks>
    public static bool IsBaseModule(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return definition.Category == PartCategory.Utility
               && definition.Id.StartsWith(IdPrefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Indica si la nave tiene al menos un módulo de base unido e intacto.
    ///
    /// Un módulo desprendido quedó fuera de la nave y uno con integridad cero
    /// está roto: ninguno de los dos sostiene una base.
    /// </summary>
    public static bool HasIntactBaseModule(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        return vessel.Parts.Any(part => part.Attached
                                        && part.Integrity > 0.0
                                        && IsBaseModule(part.Definition));
    }

    /// <summary>
    /// Indica si la nave puede anclarse ahora y, si no, por qué.
    ///
    /// Las condiciones, en el orden en que se evalúan:
    /// <list type="number">
    /// <item>No estar en el agua.</item>
    /// <item>Estar apoyada en el suelo (<see cref="FlightMode.Landed"/>).</item>
    /// <item>Tener al menos un módulo de base unido e intacto.</item>
    /// <item>Tener al menos un módulo de mando unido.</item>
    /// </list>
    ///
    /// El agua se evalúa antes que el modo a propósito: una nave en el agua está
    /// en <see cref="FlightMode.Splashed"/>, no en <see cref="FlightMode.Landed"/>,
    /// y el jugador tiene que leer el motivo del agua y no el del apoyo. El modo
    /// se mira antes que las piezas porque el apoyo no depende de la estructura.
    ///
    /// No se valida el caso de una nave ya anclada: <see cref="Anchor"/> es
    /// idempotente y volver a anclar no cambia nada.
    /// </summary>
    /// <param name="simulator">Vuelo que aporta el modo, el cuerpo y la posición.</param>
    /// <param name="reason">Motivo del rechazo; vacío cuando puede anclarse.</param>
    public static bool CanAnchor(FlightSimulator simulator, out string reason)
    {
        ArgumentNullException.ThrowIfNull(simulator);

        Vessel vessel = simulator.Vessel;

        // La posición del cuerpo rígido es la de la nave; el ángulo decide si
        // el punto cae sobre mar o sobre terreno firme.
        double angle = MathUtil.PositiveAngle(simulator.RigidBody.Position.AngleRadians);

        if (simulator.World.IsWaterAt(simulator.CurrentBody, angle))
        {
            reason = "una base no se ancla en el agua";
            return false;
        }

        if (simulator.Mode != FlightMode.Landed)
        {
            reason = "la nave tiene que estar apoyada en el suelo para anclarse";
            return false;
        }

        if (!HasIntactBaseModule(vessel))
        {
            reason = "hace falta un módulo de base unido e intacto";
            return false;
        }

        if (!vessel.Parts.Any(part => part.Attached
                                      && part.Definition.Category == PartCategory.Command))
        {
            reason = "la estructura no tiene módulo de mando";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Ancla la nave del vuelo como base.
    ///
    /// Primero valida con <see cref="CanAnchor"/> y sólo después enciende la
    /// bandera, igual que una transferencia de recurso: un rechazo deja la nave
    /// exactamente como estaba. No cobra créditos ni combustible; el coste de
    /// una base es la pieza y el vuelo que la llevó hasta allí.
    ///
    /// Todavía no hay llamador en el juego: la acción de anclar en vuelo es la
    /// unidad 3 del plan y entra por <see cref="ActivationZones.TryActivate"/>
    /// con una zona ofrecida por el módulo de base.
    /// </summary>
    /// <param name="simulator">Vuelo cuya nave se ancla.</param>
    public static AnchorResult Anchor(FlightSimulator simulator)
    {
        ArgumentNullException.ThrowIfNull(simulator);

        if (!CanAnchor(simulator, out string reason))
        {
            return new AnchorResult(false, reason);
        }

        simulator.Vessel.IsAnchored = true;
        return new AnchorResult(true, null);
    }

    /// <summary>
    /// Suelta el anclaje de una nave.
    ///
    /// Es la vuelta de la misma bandera y no valida nada: soltar una base es una
    /// orden del jugador y una nave que ya estaba suelta queda igual. No mueve
    /// la nave ni la saca del apoyo; sólo deja de ser base.
    /// </summary>
    public static void Release(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        vessel.IsAnchored = false;
    }

    /// <summary>
    /// Indica si la nave tiene al menos una pieza unida con integridad menor que
    /// 1, es decir, si hay algo que reparar.
    ///
    /// Es el predicado que decide <see cref="Repair"/> y también el que elige
    /// entre reparar y reabastecer en la zona del módulo de base
    /// (<c>ActivationZones</c>). Vive acá y no duplicado para que las dos
    /// lecturas no puedan divergir: una pieza desprendida ya no está en la nave
    /// y no cuenta como daño reparable.
    /// </summary>
    public static bool HasDamagedParts(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        return DamagedParts(vessel).Any();
    }

    /// <summary>Piezas unidas con integridad menor que 1.</summary>
    private static IEnumerable<PartInstance> DamagedParts(Vessel vessel)
        => vessel.Parts.Where(part => part.Attached && part.Integrity < 1.0);

    /// <summary>
    /// Distancia máxima entre centros de masa para que la base atienda, en
    /// metros.
    ///
    /// Es una perilla de balance declarada, como <see cref="DockingRules.MaxDistance"/>,
    /// no una ley física. Con las dos naves apoyadas sobre el mismo cuerpo, las
    /// dos están a la misma altura de la superficie, así que la distancia entre
    /// centros de masa es puramente horizontal y el número significa la
    /// separación sobre el suelo.
    /// </summary>
    public const double MaxServiceDistance = 5.0;

    /// <summary>
    /// Indica si la base puede atender a la nave visitante ahora y, si no, por
    /// qué.
    ///
    /// Las condiciones, en el orden en que se evalúan:
    /// <list type="number">
    /// <item>La base está anclada (<see cref="Vessel.IsAnchored"/>).</item>
    /// <item>La visitante está en el mismo cuerpo central.</item>
    /// <item>La visitante está apoyada en el suelo (<see cref="FlightMode.Landed"/>).</item>
    /// <item>Los centros de masa están a lo sumo a <see cref="MaxServiceDistance"/>.</item>
    /// </list>
    ///
    /// El anclaje se mira primero porque es lo que define a la base: una nave
    /// cualquiera a cinco metros no presta servicio. El cuerpo va antes que el
    /// apoyo y la distancia porque una nave en otro cuerpo no está «lejos»: está
    /// en otro mundo, y ese es el motivo que el jugador tiene que leer.
    ///
    /// La posición del cuerpo rígido es el centro de masa
    /// (<see cref="RigidBody2D.WorldCenterOfMass"/>), así que no hay que buscar
    /// la pieza que lo representa.
    /// </summary>
    /// <param name="baseSimulator">Vuelo de la base: anclaje, cuerpo y posición.</param>
    /// <param name="clientSimulator">Vuelo de la nave que pide servicio.</param>
    /// <param name="reason">Motivo del rechazo; vacío cuando puede atender.</param>
    public static bool CanServe(
        FlightSimulator baseSimulator,
        FlightSimulator clientSimulator,
        out string reason)
    {
        ArgumentNullException.ThrowIfNull(baseSimulator);
        ArgumentNullException.ThrowIfNull(clientSimulator);

        if (!baseSimulator.Vessel.IsAnchored)
        {
            reason = "la base no está anclada";
            return false;
        }

        if (!ReferenceEquals(baseSimulator.CurrentBody, clientSimulator.CurrentBody))
        {
            reason = "la nave visitante está en otro cuerpo";
            return false;
        }

        if (clientSimulator.Mode != FlightMode.Landed)
        {
            reason = "la nave visitante no está apoyada en el suelo";
            return false;
        }

        double distance = (clientSimulator.RigidBody.Position - baseSimulator.RigidBody.Position).Magnitude;

        if (distance > MaxServiceDistance)
        {
            // El número se formatea con cultura invariante para que el motivo sea
            // el mismo en cualquier equipo y coincida con el texto del diseño
            // («está a 6.0 m y el máximo es 5 m»), no «6,0» en un sistema en
            // español.
            reason = $"está a {distance.ToString("0.0", CultureInfo.InvariantCulture)} m y el máximo es "
                     + $"{MaxServiceDistance.ToString("0.#", CultureInfo.InvariantCulture)} m";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Reabastece a la nave visitante con el combustible de la base.
    ///
    /// Primero valida el servicio con <see cref="CanServe"/> y sólo después
    /// mueve: sin servicio no se toca ningún tanque, ni el de la base ni el de
    /// la visitante. El movimiento es <see cref="DockedTransfer.Move"/>, que ya
    /// recorta la cantidad al combustible disponible y al hueco del destino y
    /// recalcula la masa de las dos naves. Acá no hay una segunda cuenta: repetir
    /// ese cálculo es la vía por la que una base reabastece con la masa vieja.
    ///
    /// El sentido inverso (la visitante entrega combustible a la base) no tiene
    /// envoltorio propio todavía: es la misma primitiva con los dos órdenes
    /// cambiados, <c>Move(visitante, base, ...)</c>, después de
    /// <see cref="CanServe"/>. Se agrega cuando una acción del juego lo pida.
    /// </summary>
    /// <param name="baseSimulator">Vuelo de la base que entrega.</param>
    /// <param name="clientSimulator">Vuelo de la nave que recibe.</param>
    /// <param name="amount">Cantidad pedida en toneladas; se recorta a lo disponible.</param>
    public static TransferResult Refuel(
        FlightSimulator baseSimulator,
        FlightSimulator clientSimulator,
        double amount)
    {
        ArgumentNullException.ThrowIfNull(baseSimulator);
        ArgumentNullException.ThrowIfNull(clientSimulator);

        if (!CanServe(baseSimulator, clientSimulator, out string reason))
        {
            return new TransferResult(0, reason);
        }

        return DockedTransfer.Move(
            baseSimulator.Vessel,
            clientSimulator.Vessel,
            ResourceId.Fuel,
            amount);
    }

    /// <summary>
    /// Integridad que devuelve la base por segundo de servicio, de 0 a 1.
    ///
    /// Es una perilla de balance declarada, como <see cref="MaxServiceDistance"/>,
    /// no una ley física. El criterio 4 del diseño la fija con un caso
    /// observable: 10 s de servicio devuelven 0.2 de integridad.
    /// </summary>
    public const double RepairIntegrityPerSecond = 0.02;

    /// <summary>
    /// Unidades de batería que cuesta devolver 1.0 de integridad.
    ///
    /// Perilla de balance declarada. Con el valor 10, el caso del criterio 4
    /// (0.2 de integridad) cuesta exactamente 2 unidades, y una batería llena
    /// de <c>battery_1x1</c> (120 unidades) alcanza para 12 piezas enteras.
    /// </summary>
    public const double RepairPowerPerIntegrity = 10.0;

    /// <summary>
    /// Repara las piezas unidas de la nave visitante con la batería de la base.
    ///
    /// Condiciones, en el orden en que se evalúan:
    /// <list type="number">
    /// <item>Hay servicio: <see cref="CanServe"/>.</item>
    /// <item>El tiempo pedido es positivo.</item>
    /// <item>La nave visitante tiene alguna pieza unida con integridad menor que 1.</item>
    /// <item>La base tiene energía almacenada.</item>
    /// </list>
    ///
    /// Cómo se reparte la reparación:
    /// <list type="bullet">
    /// <item>El presupuesto de una llamada es
    /// <see cref="RepairIntegrityPerSecond"/> por <paramref name="seconds"/>, de
    /// integridad total, no por pieza.</item>
    /// <item>Se gasta primero en la pieza <b>más dañada</b> y se sigue con la
    /// siguiente; el orden desempata por <see cref="PartInstance.Id"/> para que
    /// dos piezas igual de dañadas den siempre el mismo resultado.</item>
    /// <item>Sólo se reparan piezas <see cref="PartInstance.Attached"/>: una
    /// pieza desprendida ya no está en la nave y no se resucita.</item>
    /// <item>El presupuesto se recorta a lo que la batería puede pagar
    /// (<see cref="Vessel.PowerStored"/> dividido por
    /// <see cref="RepairPowerPerIntegrity"/>) y a la integridad que falta; una
    /// pieza no pasa de 1.0.</item>
    /// <item>Se cobra sólo lo que se reparó, así que una nave entera no gasta
    /// nada. La batería de la base se descuenta con <see cref="Vessel.DrainPower"/>,
    /// que ya reparte el consumo entre sus baterías unidas.</item>
    /// </list>
    ///
    /// Un rechazo deja las dos naves exactamente como estaban, igual que
    /// <see cref="Refuel"/> y <see cref="DockedTransfer.Move"/>: primero se
    /// valida, después se calcula y recién entonces se muta.
    ///
    /// Se invoca desde la acción de vuelo de la zona del módulo de base
    /// (<c>ActivationZones.TryActivate</c>), no desde
    /// <see cref="FlightSimulator.Advance"/>, para que la reparación sea una
    /// orden del jugador y no un proceso automático del paso de simulación.
    /// </summary>
    /// <param name="baseSimulator">Vuelo de la base que paga y repara.</param>
    /// <param name="clientSimulator">Vuelo de la nave que recibe la reparación.</param>
    /// <param name="seconds">Duración del servicio en segundos de juego.</param>
    public static RepairResult Repair(
        FlightSimulator baseSimulator,
        FlightSimulator clientSimulator,
        double seconds)
    {
        ArgumentNullException.ThrowIfNull(baseSimulator);
        ArgumentNullException.ThrowIfNull(clientSimulator);

        if (!CanServe(baseSimulator, clientSimulator, out string reason))
        {
            return new RepairResult(0, 0, reason);
        }

        if (!(seconds > 0))
        {
            return new RepairResult(0, 0, "el tiempo de reparación tiene que ser positivo");
        }

        Vessel baseVessel = baseSimulator.Vessel;
        Vessel client = clientSimulator.Vessel;

        if (!HasDamagedParts(client))
        {
            return new RepairResult(0, 0, "la nave no tiene piezas unidas dañadas");
        }

        // De la más dañada a la menos dañada; el Id desempata para que el
        // resultado no dependa del orden en que se armaron las piezas.
        PartInstance[] damaged = DamagedParts(client)
            .OrderBy(part => part.Integrity)
            .ThenBy(part => part.Id)
            .ToArray();

        if (!(baseVessel.PowerStored > 0))
        {
            return new RepairResult(0, 0, "la base no tiene energía");
        }

        double missing = damaged.Sum(part => 1.0 - part.Integrity);
        double affordable = baseVessel.PowerStored / RepairPowerPerIntegrity;
        double budget = System.Math.Min(RepairIntegrityPerSecond * seconds, affordable);
        double toRepair = System.Math.Min(budget, missing);

        // Se cobra antes de entregar: si la batería no cubre el presupuesto,
        // DrainPower devuelve lo que tenía y acá no se cobra de menos.
        double powerSpent = baseVessel.DrainPower(toRepair * RepairPowerPerIntegrity);

        double remaining = toRepair;
        foreach (PartInstance part in damaged)
        {
            if (!(remaining > 0))
            {
                break;
            }

            double room = 1.0 - part.Integrity;
            double applied = System.Math.Min(room, remaining);
            part.Integrity += applied;
            remaining -= applied;
        }

        return new RepairResult(toRepair - remaining, powerSpent, null);
    }
}
