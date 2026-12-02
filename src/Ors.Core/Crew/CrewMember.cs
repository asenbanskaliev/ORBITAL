using Ors.Core.Numerics;

namespace Ors.Core.Crew;

/// <summary>Estado de un tripulante respecto de su nave.</summary>
public enum CrewState
{
    /// <summary>
    /// Dentro de la nave. No tiene posición ni velocidad propias: las toma de la
    /// nave, así que no se guarda ninguna copia que pueda quedar desfasada.
    /// </summary>
    Inside,

    /// <summary>Afuera, en actividad extravehicular. Tiene posición y velocidad propias.</summary>
    OnEva,

    /// <summary>
    /// Perdido: se quedó sin oxígeno. No vuelve a usarse; deja de tener posición
    /// propia, porque no queda cuerpo que seguir.
    /// </summary>
    Lost,
}

/// <summary>
/// Un tripulante de la nave.
///
/// Sólo existe en dos lugares: adentro, donde la posición es la de la nave y no
/// se guarda nada, o afuera, donde la posición, la velocidad y la actitud son
/// suyas y las integra <see cref="EvaRules.Advance"/>. Afuera gasta dos reservas:
/// el oxígeno, que al agotarse lo pierde, y la propulsión de la mochila, que al
/// agotarse sólo lo deja sin empuje ni giro. Adentro ambas las aporta la nave.
///
/// Las transiciones no validan condiciones de vuelo. Eso es trabajo de
/// <see cref="EvaRules"/>, igual que <see cref="Ors.Core.Parts.Vessel.DeployParachutes"/>
/// contra <see cref="Ors.Core.Parts.Vessel.TryDeployParachutes"/>.
/// </summary>
public sealed class CrewMember
{
    /// <summary>
    /// Reserva de oxígeno por defecto, en segundos. Alcanza para una salida
    /// cómoda; es un número de balance y no una ley física.
    /// </summary>
    public const double DefaultOxygenSeconds = 600.0;

    /// <summary>
    /// Propulsión por defecto de la mochila, en unidades, y también su
    /// capacidad máxima. Con el consumo de <see cref="EvaRules.PropellantBurnRate"/>
    /// rinde veinte segundos de empuje continuo: es un número de balance.
    /// </summary>
    public const double DefaultPropellant = 100.0;

    private static int _nextId;

    public CrewMember(
        string name,
        double oxygenSeconds = DefaultOxygenSeconds,
        double propellant = DefaultPropellant,
        double maxPropellant = DefaultPropellant)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (!(oxygenSeconds >= 0))
        {
            throw new ArgumentOutOfRangeException(
                nameof(oxygenSeconds),
                oxygenSeconds,
                "La reserva de oxígeno no puede ser negativa.");
        }

        if (!(maxPropellant >= 0))
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxPropellant),
                maxPropellant,
                "La capacidad de la mochila no puede ser negativa.");
        }

        if (!(propellant >= 0))
        {
            throw new ArgumentOutOfRangeException(
                nameof(propellant),
                propellant,
                "La propulsión de la mochila no puede ser negativa.");
        }

        Id = Interlocked.Increment(ref _nextId);
        Name = name;
        OxygenSeconds = oxygenSeconds;
        MaxPropellant = maxPropellant;
        Propellant = System.Math.Min(propellant, maxPropellant);
    }

    /// <summary>Identificador único del tripulante.</summary>
    public int Id { get; }

    /// <summary>Nombre visible en la interfaz.</summary>
    public string Name { get; }

    public CrewState State { get; private set; } = CrewState.Inside;

    /// <summary>
    /// Posición en el mundo, en metros. Sólo tiene sentido afuera; adentro y
    /// perdido vale cero.
    /// </summary>
    public Vec2d Position { get; private set; }

    /// <summary>
    /// Velocidad en el mundo, en m/s. Sólo tiene sentido afuera; adentro y
    /// perdido vale cero.
    /// </summary>
    public Vec2d Velocity { get; private set; }

    /// <summary>
    /// Orientación en el mundo, en radianes, normalizada a (-π, π]. Sólo tiene
    /// sentido afuera; adentro y perdido vale cero. La integra
    /// <see cref="EvaRules.Advance"/> y la mueve el par de
    /// <see cref="EvaRules.Torque"/>.
    /// </summary>
    public double Angle { get; private set; }

    /// <summary>
    /// Velocidad angular en rad/s, positiva en sentido antihorario. Sólo tiene
    /// sentido afuera; adentro y perdido vale cero.
    /// </summary>
    public double AngularVelocity { get; private set; }

    /// <summary>Oxígeno restante de la reserva de la actividad extravehicular, en segundos.</summary>
    public double OxygenSeconds { get; private set; }

    /// <summary>
    /// Propulsión restante de la mochila, en unidades. Sólo se gasta afuera,
    /// empujando o girando; adentro la nave repone la mochila.
    /// </summary>
    public double Propellant { get; private set; }

    /// <summary>Capacidad máxima de la mochila, en unidades.</summary>
    public double MaxPropellant { get; }

    /// <summary>Indica si queda propulsión para empujar o girar.</summary>
    public bool HasPropellant => Propellant > 0.0;

    /// <summary>Indica si sigue en la misión, es decir, si no está perdido.</summary>
    public bool IsUsable => State != CrewState.Lost;

    /// <summary>Indica si está afuera y por lo tanto tiene posición propia.</summary>
    /// <remarks>Se queda; el HUD de EVA debe consultarla en vez de comparar contra <c>CrewRoster.Outside</c>.</remarks>
    public bool HasOwnPosition => State == CrewState.OnEva;

    /// <summary>
    /// Lo deja afuera en la posición y con la velocidad indicadas. Falla si no
    /// está adentro: la salida se resuelve una sola vez y un tripulante perdido
    /// no vuelve a salir.
    /// </summary>
    /// <param name="position">Posición de la escotilla en el mundo, en metros.</param>
    /// <param name="velocity">Velocidad heredada de la nave en ese punto, en m/s.</param>
    public bool LeaveShip(Vec2d position, Vec2d velocity)
    {
        if (State != CrewState.Inside)
        {
            return false;
        }

        State = CrewState.OnEva;
        Position = position;
        Velocity = velocity;

        // Sale mirando hacia el eje X del mundo: la actitud de la escotilla no
        // forma parte de la regla de salida, así que no se hereda nada.
        Angle = 0.0;
        AngularVelocity = 0.0;
        return true;
    }

    /// <summary>
    /// Lo devuelve adentro. Falla si no está afuera, y al volver deja de tener
    /// posición propia.
    /// </summary>
    public bool BoardShip()
    {
        if (State != CrewState.OnEva)
        {
            return false;
        }

        State = CrewState.Inside;
        Position = Vec2d.Zero;
        Velocity = Vec2d.Zero;
        Angle = 0.0;
        AngularVelocity = 0.0;
        return true;
    }

    /// <summary>
    /// Devuelve al tripulante al estado que tenia al guardar la partida:
    /// adentro, afuera en el punto y con la actitud indicados, o perdido.
    ///
    /// Es la unica puerta de escritura del estado completo, igual que
    /// <see cref="LeaveShip"/> lo es de la salida y <see cref="BoardShip"/> del
    /// regreso. El oxigeno y la mochila no se tocan aca: entran por el
    /// constructor, que es su unica puerta. Como las demas transiciones, no
    /// valida condiciones de vuelo; solo mantiene el invariante de que adentro y
    /// perdido no tienen posicion propia.
    /// </summary>
    /// <param name="state">Estado guardado del tripulante.</param>
    /// <param name="position">Posicion guardada, en metros; solo se usa afuera.</param>
    /// <param name="velocity">Velocidad guardada, en m/s; solo se usa afuera.</param>
    /// <param name="angle">Actitud guardada, en radianes; solo se usa afuera.</param>
    /// <param name="angularVelocity">Velocidad angular guardada, en rad/s; solo se usa afuera.</param>
    public void RestoreState(
        CrewState state,
        Vec2d position,
        Vec2d velocity,
        double angle,
        double angularVelocity)
    {
        if (!Enum.IsDefined(state))
        {
            throw new ArgumentOutOfRangeException(
                nameof(state),
                state,
                "El estado del tripulante no existe.");
        }

        State = state;

        if (state != CrewState.OnEva)
        {
            Position = Vec2d.Zero;
            Velocity = Vec2d.Zero;
            Angle = 0.0;
            AngularVelocity = 0.0;
            return;
        }

        Position = position;
        Velocity = velocity;
        Angle = MathUtil.NormalizeAngle(angle);
        AngularVelocity = angularVelocity;
    }

    /// <summary>
    /// Actualiza posición y velocidad durante la actividad extravehicular. No
    /// hace nada si no está afuera: adentro la posición la marca la nave.
    /// </summary>
    public void MoveOnEva(Vec2d position, Vec2d velocity)
    {
        if (State != CrewState.OnEva)
        {
            return;
        }

        Position = position;
        Velocity = velocity;
    }

    /// <summary>
    /// Escribe la actitud como un par: el ángulo se normaliza al rango
    /// (-π, π] y la velocidad angular queda tal cual. No hace nada si no está
    /// afuera: adentro y perdido no tienen actitud propia.
    ///
    /// Es la única puerta de escritura de la actitud, igual que
    /// <see cref="MoveOnEva"/> lo es de la traslación: el par de
    /// <see cref="EvaRules.Torque"/> y la integración de
    /// <see cref="EvaRules.Advance"/> pasan por acá.
    /// </summary>
    /// <param name="angle">Orientación en el mundo, en radianes.</param>
    /// <param name="angularVelocity">Velocidad angular, en rad/s.</param>
    public void SetAttitude(double angle, double angularVelocity)
    {
        if (State != CrewState.OnEva)
        {
            return;
        }

        Angle = MathUtil.NormalizeAngle(angle);
        AngularVelocity = angularVelocity;
    }

    /// <summary>
    /// Suma velocidad durante la actividad extravehicular, que es como actúa el
    /// empuje de la mochila. No hace nada si no está afuera: adentro la
    /// velocidad la marca la nave.
    /// </summary>
    /// <param name="deltaVelocity">Cambio de velocidad, en m/s.</param>
    public bool AddVelocity(Vec2d deltaVelocity)
    {
        if (State != CrewState.OnEva)
        {
            return false;
        }

        Velocity += deltaVelocity;
        return true;
    }

    /// <summary>
    /// Consume propulsión durante la actividad extravehicular y devuelve lo
    /// consumido. A diferencia del oxígeno, agotar la mochila no pierde al
    /// tripulante: sólo se queda sin empuje.
    /// </summary>
    /// <param name="units">Propulsión pedida, en unidades.</param>
    public double ConsumePropellant(double units)
    {
        // La comparación rechaza también NaN y valores negativos.
        if (State != CrewState.OnEva || !(units > 0))
        {
            return 0.0;
        }

        double consumed = System.Math.Min(Propellant, units);
        Propellant -= consumed;

        if (Propellant <= 0.0)
        {
            Propellant = 0.0;
        }

        return consumed;
    }

    /// <summary>
    /// Rellena la mochila hasta su capacidad máxima. No hace nada con un
    /// tripulante perdido: no queda cuerpo al que reponerle nada.
    /// </summary>
    public bool RefillPropellant()
    {
        if (!IsUsable)
        {
            return false;
        }

        Propellant = MaxPropellant;
        return true;
    }

    /// <summary>
    /// Consume oxígeno durante los segundos indicados y devuelve lo consumido.
    ///
    /// Al agotarse la reserva el tripulante queda <see cref="CrewState.Lost"/>:
    /// no hay rescate ni reingreso posible desde el estado perdido.
    /// </summary>
    /// <param name="seconds">Segundos de actividad extravehicular transcurridos.</param>
    public double ConsumeOxygen(double seconds)
    {
        // La comparación rechaza también NaN y valores negativos.
        if (State != CrewState.OnEva || !(seconds > 0))
        {
            return 0.0;
        }

        double consumed = System.Math.Min(OxygenSeconds, seconds);
        OxygenSeconds -= consumed;

        if (OxygenSeconds <= 0.0)
        {
            OxygenSeconds = 0.0;
            State = CrewState.Lost;
            Position = Vec2d.Zero;
            Velocity = Vec2d.Zero;
            Angle = 0.0;
            AngularVelocity = 0.0;
        }

        return consumed;
    }

    public override string ToString() => $"{Name}#{Id} ({State})";
}
