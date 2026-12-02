namespace Ors.Core.Parts;

/// <summary>
/// Reglas del booster de combustible sólido.
///
/// El booster es la mecánica dla obra de referencia que más cambia el diseño de
/// un cohete, porque rompe las dos libertades que da un motor líquido: no se
/// modula y no se apaga. Su <c>modulo de motor de refuerzo</c> declara una carga, una duración
/// y un empuje; al activarlo enciende una sola vez, entrega el empuje completo
/// sin mirar el acelerador y sigue empujando hasta agotar la carga, aunque el
/// piloto pida apagarlo.
///
/// Diferencia con la referencia: allá la ignición la disparan las acciones del
/// módulo (`Fire`, `Fire_Instantly`, `TryIgnite`) y `CanUseBooster` rechaza tres
/// casos: el booster cubierto, el que ya está encendido y el que se quedó sin
/// recurso. Acá la ignición es encender el motor de la pieza
/// (<see cref="PartInstance.EngineOn"/>); <see cref="CanIgnite"/> rechaza el
/// que no es un booster sólido, el que no está unido, el que se quedó sin
/// carga, el ya encendido y el que no declara empuje ni duración; la cobertura
/// la resuelve la nave en <see cref="Vessel.SetEngines"/>, que es la única que
/// conoce las demás piezas. La carga vive en el combustible de la
/// propia pieza, que es el único lugar donde el resto del núcleo ya mide
/// combustible y masa. No hay una segunda copia del dato: el tiempo quemado se
/// deriva de lo que queda en el tanque.
///
/// Unidades: masa en toneladas, tiempo en segundos, empuje en toneladas-fuerza.
/// </summary>
public static class BoosterRules
{
    /// <summary>
    /// Indica si el booster ya encendió. Una vez encendido no vuelve a
    /// apagarse: ni el piloto ni el agotamiento de la carga le quitan la marca,
    /// sólo deja de empujar cuando se queda sin combustible.
    /// </summary>
    public static bool Ignited(PartInstance part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return part.Definition.SolidFuel && part.EngineOn;
    }

    /// <summary>
    /// Tiempo quemado del booster, en segundos, de cero a
    /// <see cref="PartDefinition.BurnSeconds"/>.
    ///
    /// Sale del combustible que falta en la pieza, no de un contador aparte: la
    /// carga se consume a ritmo constante, así que la fracción consumida es la
    /// fracción de la duración declarada.
    /// </summary>
    public static double Burned(PartInstance part)
    {
        ArgumentNullException.ThrowIfNull(part);

        double capacity = part.Definition.FuelCapacity;
        double seconds = part.Definition.BurnSeconds;
        if (!(capacity > 0) || !(seconds > 0))
        {
            return 0.0;
        }

        double remaining = System.Math.Clamp(part.Fuel, 0.0, capacity);
        return (capacity - remaining) * seconds / capacity;
    }

    /// <summary>
    /// Indica si el booster está empujando en este instante: encendió y todavía
    /// le queda carga.
    /// </summary>
    public static bool IsBurning(PartInstance part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return Ignited(part) && part.Fuel > 0 && part.Definition.Thrust > 0;
    }

    /// <summary>
    /// Empuje que entrega el booster en este instante, en toneladas-fuerza. Es
    /// el empuje completo o nada: no hay acelerador que lo module.
    /// </summary>
    public static double Thrust(PartInstance part)
        => IsBurning(part) ? part.Definition.Thrust : 0.0;

    /// <summary>
    /// Indica si el booster puede encender ahora y, si no, por qué.
    ///
    /// La ignición es única e irreversible, así que se rechaza el booster que ya
    /// encendió, el que no tiene carga (nunca cargado o ya quemado) y el que no
    /// está unido a la nave. La cobertura la decide <see cref="Vessel"/>, que es
    /// quien conoce las demás piezas: acá sólo se mira la pieza.
    /// </summary>
    /// <param name="part">Pieza que se intenta encender.</param>
    /// <param name="reason">Motivo del rechazo; vacío cuando puede encender.</param>
    public static bool CanIgnite(PartInstance part, out string reason)
    {
        ArgumentNullException.ThrowIfNull(part);

        PartDefinition definition = part.Definition;

        if (!definition.SolidFuel)
        {
            reason = $"La pieza '{definition.Id}' no es un booster de combustible sólido.";
            return false;
        }

        if (!part.Attached)
        {
            reason = $"El booster '{definition.Id}' no está unido a la nave.";
            return false;
        }

        if (!(part.Fuel > 0))
        {
            reason = $"El booster '{definition.Id}' no tiene carga: no puede encender.";
            return false;
        }

        if (part.EngineOn)
        {
            reason = $"El booster '{definition.Id}' ya está encendido: la ignición es única.";
            return false;
        }

        if (!(definition.Thrust > 0) || !(definition.BurnSeconds > 0))
        {
            reason = $"El booster '{definition.Id}' no declara empuje y duración.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Enciende el booster si puede. No lanza: un booster que no puede encender
    /// queda como estaba, porque encender es una orden que se repite cada vez
    /// que la nave recibe "motores encendidos" y no un error del jugador.
    /// </summary>
    public static void Ignite(PartInstance part)
    {
        ArgumentNullException.ThrowIfNull(part);

        if (!CanIgnite(part, out _))
        {
            return;
        }

        part.EngineOn = true;
    }

    /// <summary>
    /// Consume la carga del booster durante un paso y devuelve la masa
    /// consumida, en toneladas.
    ///
    /// El ritmo es constante y sale de la carga y la duración declaradas, no de
    /// empuje e ISP: así el booster se agota exactamente en
    /// <see cref="PartDefinition.BurnSeconds"/> aunque se aplique el empuje en
    /// pasos irregulares. Nunca consume más de lo que queda.
    /// </summary>
    /// <param name="part">Pieza que se avanza.</param>
    /// <param name="deltaTime">Duración del paso, en segundos.</param>
    public static double Consume(PartInstance part, double deltaTime)
    {
        ArgumentNullException.ThrowIfNull(part);

        if (!(deltaTime > 0) || !IsBurning(part))
        {
            return 0.0;
        }

        double capacity = part.Definition.FuelCapacity;
        double seconds = part.Definition.BurnSeconds;
        if (!(capacity > 0) || !(seconds > 0))
        {
            return 0.0;
        }

        double required = capacity / seconds * deltaTime;
        double available = part.Fuel;
        double take = System.Math.Min(available, required);
        part.Fuel = available - take;

        return take;
    }
}
