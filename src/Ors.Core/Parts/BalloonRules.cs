using Ors.Core.Numerics;

namespace Ors.Core.Parts;

/// <summary>
/// Reglas del globo aerostático: sustentación en atmósfera y reserva de gas.
///
/// Regla de referencia: <c>modulo de globo</c>
/// . Lo que ese
/// módulo dice, y que acá manda:
///
/// - <b>La sustentación depende de la densidad del aire, no de la velocidad ni
///   del acelerador.</b> En <c>FixedUpdate</c> () toma la altura,
///   la densidad atmosférica y la gravedad del cuerpo y aplica
///   <c>empuje = densidad * areaToVolume * PI * radio² * gravedad *
///   buoyantMultiplier</c>, con <c>areaToVolume = 20</c> y
///   <c>buoyantMultiplier = 0.4</c> (). Donde no hay atmósfera la
///   densidad es cero y el empuje también: es el mismo mecanismo que acá se
///   reproduce.
/// - <b>Sin atmósfera no se puede inflar.</b> <c>DeployBalloon</c> rechaza el
///   despliegue con el mensaje "Cannot inflate balloon in vacuum" cuando el
///   cuerpo no tiene atmósfera física o la nave supera el 90 % de su altura
///   (). La densidad cero de la fórmula ya cubre el comportamiento:
///   el globo adjunto a la nave no empuja en el vacío.
/// - <b>La referencia NO modela un consumible.</b> El globo queda inflado
///   (<c>state = 2</c>) hasta que el jugador lo desinfla (), sin
///   gas ni duración declarados en el módulo. La reserva que se implementa acá
///   es ELECCIÓN DECLARADA: es lo que pide el requisito del proyecto ("el globo
///   se desinfla al usarlo") y no hay dato de la referencia que copiar.
/// - <b>Inflar y desinflar son acciones de vuelo.</b> La referencia las recibe en
///   <c>DeployBalloon</c> y en la purga del módulo; acá las ofrece la zona de
///   activación de la pieza (ver <see cref="ActivationZones"/>) con
///   <see cref="TryInflate"/> y <see cref="TryDeflate"/>. El globo nace
///   inflado, como antes de que existiera la acción, y desinflarlo purga la
///   bolsa sin tocar el gas: la reserva se conserva y el globo se puede volver
///   a inflar mientras le quede.
///
/// La reserva vive en <see cref="PartInstance.GasRemaining"/> y no en una tabla
/// lateral: es estado de la pieza, así que una copia conserva lo que le quedaba
/// y el guardado la vuelca al archivo como campo opcional (ver
/// <see cref="Ors.Core.Persistence.PartSave"/>). Las partidas escritas antes de
/// que ese campo existiera se abren con el globo lleno.
///
/// Fórmula propia, con motivo. El empuje es el de Arquímedes, igual que el del
/// agua en <see cref="Ors.Core.Physics.Buoyancy"/>:
///
/// <code>empuje[kN] = densidad_aire[t/m³] * volumen_desalojado[m³] *
/// gravedad[m/s²] * buoyantMultiplier</code>
///
/// Es la misma forma que la de la referencia, ya en las unidades del dominio
/// (masa en toneladas, longitud en metros), de modo que la fuerza queda en kN,
/// que es lo que espera <see cref="Ors.Core.Physics.RigidBody2D"/>. Se aplica
/// en el centro de masa: la gravedad ya resta el peso del globo y de su carga
/// al integrar el paso, así que el resultado neto es empuje menos peso sin
/// duplicar la cuenta. El <c>buoyantMultiplier</c> de la referencia (0,4) se
/// conserva porque recorta el volumen geométrico a la fracción que de verdad
/// desplaza un globo no esférico y evita que una pieza chica levante un cohete
/// entero. El volumen desalojado no es el de la bolsa plegada de 2×2: el globo
/// se infla hasta un múltiplo de su tamaño de reja, que es lo observable.
/// </summary>
public static class BalloonRules
{
    /// <summary>
    /// Prefijo de los identificadores de globo del catálogo. Se reconoce por el
    /// id porque <see cref="PartDefinition"/> no declara un campo propio para
    /// marcarlo: el id es el dato que ya viaja al archivo de piezas y al
    /// guardado sin agregar formato, igual que en
    /// <see cref="TractionRules"/>.
    /// </summary>
    public const string IdPrefix = "balloon_";

    /// <summary>
    /// Factor de área a volumen de la referencia, <c>modulo de globo.areaToVolume</c>
    /// (línea 19). Multiplica la superficie del disco del globo para obtener el
    /// volumen que desplaza: <c>volumen = areaToVolume * PI * radio²</c>.
    /// </summary>
    public const double AreaToVolume = 20.0;

    /// <summary>
    /// Cuánto se infla el globo respecto de su tamaño plegado: el radio de la
    /// bolsa es <c>InflationRatio * max(ancho, alto) / 2</c>.
    ///
    /// Es ELECCIÓN DECLARADA: la referencia guarda el radio en un
    /// <c>Float_Reference</c> del prefab y el referencia no lo trae. Con 4, el
    /// globo de 2×2 se infla a un diámetro de 8 m, que es el tamaño de un globo
    /// sonda y deja la pieza útil sin volverla un ascensor: 1005 m³ de
    /// volumen y 19,7 kN de empuje en la superficie de la Tierra del sistema
    /// por defecto.
    /// </summary>
    public const double InflationRatio = 4.0;

    /// <summary>
    /// Fracción del empuje geométrico que aporta el globo. Es el
    /// <c>buoyantMultiplier = 0.4</c> de la referencia (línea 21).
    /// </summary>
    public const double BuoyantMultiplier = 0.4;

    /// <summary>
    /// Reserva de gas medida en segundos de sustentación, desde la pieza llena
    /// hasta el globo desinflado.
    ///
    /// Es ELECCIÓN DECLARADA: la referencia no tiene consumible. Con 90 s, un
    /// globo del catálogo mantiene la nave en el aire el tiempo de un descenso
    /// o de una ascensión corta y después la suelta; el número es la perilla de
    /// balance, no una ley física.
    /// </summary>
    public const double InflationSeconds = 90.0;

    /// <summary>
    /// Densidad mínima del aire para que el globo sustente, en las unidades de
    /// densidad del juego. Es el mismo umbral que usa el paracaídas
    /// (<see cref="Ors.Core.Physics.ParachuteRules.MinDensity"/>): por debajo el
    /// aire es prácticamente vacío y el empuje no alcanza para nada observable.
    /// </summary>
    public const double MinDensity = 1e-5;

    /// <summary>
    /// Motivo con el que se rechaza inflar un globo donde el aire no existe o
    /// es demasiado tenue. Es el mensaje "Cannot inflate balloon in vacuum" del
    /// original, ya en el idioma del jugador.
    /// </summary>
    public const string VacuumReason = "no se puede inflar el globo en el vacío";

    /// <summary>
    /// Motivo con el que se rechaza inflar un globo al que se le acabó la
    /// reserva: sin gas la bolsa no se llena.
    /// </summary>
    public const string NoGasReason = "el globo no tiene gas para inflarse";

    /// <summary>Motivo con el que se rechaza inflar un globo que ya está lleno.</summary>
    public const string AlreadyInflatedReason = "el globo ya está inflado";

    /// <summary>Motivo con el que se rechaza desinflar un globo que ya está plegado.</summary>
    public const string AlreadyPackedReason = "el globo no está inflado";

    /// <summary>Motivo con el que se rechaza la acción sobre una pieza que no es un globo.</summary>
    public const string NotBalloonReason = "la pieza no es un globo";

    /// <summary>
    /// Indica si la definición es un globo: categoría de utilidad y prefijo de
    /// id, igual que la rueda se reconoce por categoría y prefijo.
    /// </summary>
    public static bool IsBalloon(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return definition.Category == PartCategory.Utility
               && definition.Id.StartsWith(IdPrefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Volumen que desplaza el globo inflado, en metros cúbicos. Es la fórmula
    /// de la referencia con el radio derivado de la pieza:
    /// <c>areaToVolume * PI * radio²</c>.
    /// </summary>
    public static double EnvelopeVolume(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        double radius = InflatedRadius(definition);
        double volume = AreaToVolume * System.Math.PI * radius * radius;
        return MathUtil.IsFinite(volume) ? System.Math.Max(0.0, volume) : 0.0;
    }

    /// <summary>Radio del globo inflado, en metros: el tamaño plegado por <see cref="InflationRatio"/>.</summary>
    public static double InflatedRadius(PartDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        double footprint = System.Math.Max(definition.Width, definition.Height);
        return System.Math.Max(0.0, footprint / 2.0 * InflationRatio);
    }

    /// <summary>
    /// Gas que le queda a la pieza, en segundos de sustentación. Cero para una
    /// pieza que no es globo.
    /// </summary>
    public static double RemainingGas(PartInstance part)
    {
        ArgumentNullException.ThrowIfNull(part);

        return IsBalloon(part.Definition) ? part.GasRemaining : 0.0;
    }

    /// <summary>
    /// Indica si el globo está inflado: le queda gas y la bolsa no fue purgada.
    ///
    /// Es la condición que separa las dos acciones de la zona de vuelo. Un globo
    /// recién construido nace inflado, porque la reserva arranca llena; plegarlo
    /// sólo marca <see cref="PartInstance.BalloonVented"/> y deja el gas intacto,
    /// así que sigue siendo inflable.
    /// </summary>
    public static bool IsInflated(PartInstance part)
    {
        ArgumentNullException.ThrowIfNull(part);

        return !part.BalloonVented && RemainingGas(part) > 0.0;
    }

    /// <summary>
    /// Infla el globo si la regla lo permite: la pieza es un globo, la bolsa
    /// está plegada, queda reserva y el aire donde está tiene densidad
    /// suficiente. Devuelve el motivo del rechazo y no toca nada cuando no se
    /// puede. Inflar no gasta ni repone gas: reabre la misma reserva.
    /// </summary>
    /// <param name="part">Pieza que se quiere inflar.</param>
    /// <param name="airDensity">Densidad del aire en la posición del globo, en t/m³.</param>
    /// <param name="reason">Motivo del rechazo; vacío si el globo quedó inflado.</param>
    public static bool TryInflate(PartInstance part, double airDensity, out string reason)
    {
        ArgumentNullException.ThrowIfNull(part);

        if (!IsBalloon(part.Definition))
        {
            reason = NotBalloonReason;
            return false;
        }

        if (IsInflated(part))
        {
            reason = AlreadyInflatedReason;
            return false;
        }

        // El gas se mira antes que el aire: a un globo agotado no se lo infla ni
        // en atmósfera, y el motivo útil es que no le queda reserva. El orden
        // fija el mensaje que ve el jugador cuando falla todo a la vez.
        if (!(RemainingGas(part) > 0.0))
        {
            reason = NoGasReason;
            return false;
        }

        if (!(airDensity > MinDensity) || !MathUtil.IsFinite(airDensity))
        {
            reason = VacuumReason;
            return false;
        }

        part.BalloonVented = false;
        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Desinfla el globo: purga la bolsa y lo deja sin sustentación, pero
    /// conserva la reserva para que pueda volver a inflarse. Sólo se desinfla
    /// un globo que esté inflado; si no, se devuelve el motivo y nada cambia.
    /// </summary>
    /// <param name="part">Pieza que se quiere desinflar.</param>
    /// <param name="reason">Motivo del rechazo; vacío si el globo quedó plegado.</param>
    public static bool TryDeflate(PartInstance part, out string reason)
    {
        ArgumentNullException.ThrowIfNull(part);

        if (!IsBalloon(part.Definition))
        {
            reason = NotBalloonReason;
            return false;
        }

        if (!IsInflated(part))
        {
            reason = AlreadyPackedReason;
            return false;
        }

        part.BalloonVented = true;
        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Indica si el globo está sustentando en este instante: está unido a la
    /// nave, está inflado (con gas y sin purgar) y el aire donde está tiene
    /// densidad suficiente.
    /// </summary>
    public static bool Sustains(PartInstance part, double airDensity)
    {
        ArgumentNullException.ThrowIfNull(part);

        return part.Attached
               && IsBalloon(part.Definition)
               && IsInflated(part)
               && airDensity > MinDensity
               && MathUtil.IsFinite(airDensity);
    }

    /// <summary>
    /// Empuje que aporta un globo, en kN, con la densidad y la gravedad dadas:
    /// <c>volumen * densidad * gravedad * buoyantMultiplier</c>. Cero si el
    /// globo no sustenta o si los datos no son utilizables.
    /// </summary>
    public static double Lift(PartInstance part, double airDensity, double gravity)
    {
        ArgumentNullException.ThrowIfNull(part);

        if (!Sustains(part, airDensity) || !(gravity > 0.0) || !MathUtil.IsFinite(gravity))
        {
            return 0.0;
        }

        double lift = EnvelopeVolume(part.Definition) * airDensity * gravity * BuoyantMultiplier;
        return MathUtil.IsFinite(lift) ? lift : 0.0;
    }

    /// <summary>
    /// Empuje total de todos los globos unidos de la nave, en kN, en la
    /// dirección <paramref name="up"/>. Se aplica en el centro de masa, así que
    /// no genera torque: el empuje es simétrico y no cabecea la nave.
    ///
    /// Devuelve el vector cero cuando no hay aire, cuando la gravedad no es
    /// positiva o cuando ningún globo sustenta.
    /// </summary>
    /// <param name="vessel">Nave que lleva los globos.</param>
    /// <param name="up">Dirección de la gravedad hacia arriba (la radial del cuerpo).</param>
    /// <param name="airDensity">Densidad del aire en la posición de la nave, en t/m³.</param>
    /// <param name="gravity">Magnitud de la gravedad local, en m/s².</param>
    public static Vec2d Force(Vessel vessel, Vec2d up, double airDensity, double gravity)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        if (!(airDensity > MinDensity) || !(gravity > 0.0) || !MathUtil.IsFinite(airDensity) || !MathUtil.IsFinite(gravity))
        {
            return Vec2d.Zero;
        }

        Vec2d direction = up.Normalized;
        if (direction == Vec2d.Zero)
        {
            return Vec2d.Zero;
        }

        double magnitude = 0.0;
        foreach (PartInstance part in vessel.Parts)
        {
            magnitude += Lift(part, airDensity, gravity);
        }

        return MathUtil.IsFinite(magnitude) ? direction * magnitude : Vec2d.Zero;
    }

    /// <summary>
    /// Gasta gas de los globos que están sustentando durante un paso y devuelve
    /// los segundos de gas consumidos.
    ///
    /// Se consume sólo mientras el globo sustenta: en el vacío no se gasta
    /// nada, porque no hay sustentación que mantener. El ritmo es fijo, un
    /// segundo de reserva por segundo de vuelo, sin importar la densidad: el
    /// gas es "tiempo de inflado", no una masa que se calcule a partir del
    /// empuje. Nunca deja la reserva en negativo.
    /// </summary>
    /// <param name="vessel">Nave cuyos globos se avanzan.</param>
    /// <param name="airDensity">Densidad del aire en la posición de la nave, en t/m³.</param>
    /// <param name="gravity">Magnitud de la gravedad local, en m/s².</param>
    /// <param name="deltaTime">Duración del paso, en segundos.</param>
    public static double Consume(Vessel vessel, double airDensity, double gravity, double deltaTime)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        if (!(deltaTime > 0.0) || !(gravity > 0.0) || !MathUtil.IsFinite(deltaTime))
        {
            return 0.0;
        }

        double spent = 0.0;
        foreach (PartInstance part in vessel.Parts)
        {
            if (!Sustains(part, airDensity))
            {
                continue;
            }

            double take = System.Math.Min(part.GasRemaining, deltaTime);
            part.GasRemaining -= take;
            spent += take;
        }

        return spent;
    }
}
