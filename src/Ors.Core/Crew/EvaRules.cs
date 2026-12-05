using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Core.Crew;

/// <summary>
/// Reglas de tripulación y actividad extravehicular.
///
/// Salir de la nave tiene consecuencias físicas: con la nave en movimiento el
/// tripulante queda en la escotilla mientras la nave se aleja, y afuera depende
/// de sus propias reservas de oxígeno y de la propulsión de la mochila. Las
/// condiciones viven acá y no en el tripulante porque dependen del vuelo (modo,
/// velocidad, cuerpo, escotilla) y no del tripulante.
///
/// Afuera el tripulante cae con la gravedad del cuerpo actual, se apoya en la
/// superficie en vez de atravesarla, puede empujarse con la mochila y puede
/// girar con ella. El empuje y el giro se aplican antes de integrar: ver
/// <see cref="Thrust"/>, <see cref="Torque"/> y <see cref="Advance"/>.
/// </summary>
public static class EvaRules
{
    /// <summary>
    /// Velocidad máxima de la nave para abrir la escotilla, en m/s. Por encima,
    /// la nave se aleja más rápido de lo que el tripulante puede quedarse cerca.
    /// </summary>
    public const double MaxExitSpeed = 1.0;

    /// <summary>Distancia máxima a la escotilla para volver a entrar, en metros.</summary>
    public const double MaxReturnDistance = 3.0;

    /// <summary>
    /// Aceleración de la mochila propulsora, en m/s². No alcanza para vencer la
    /// gravedad de un cuerpo grande: sirve para maniobrar y corregir, igual que
    /// los propulsores de la referencia, que suman alrededor de un metro por segundo
    /// cuadrado de empuje. Es un número de balance.
    /// </summary>
    public const double ThrustAcceleration = 2.0;

    /// <summary>
    /// Propulsión consumida por segundo de empuje, en unidades. Con la capacidad
    /// por defecto de <see cref="CrewMember.DefaultPropellant"/> rinde veinte
    /// segundos de empuje continuo. Es un número de balance y no una ley física.
    /// </summary>
    public const double PropellantBurnRate = 5.0;

    /// <summary>
    /// Aceleración angular del giro del EVA, en rad/s². Es la mitad de
    /// <see cref="ThrustAcceleration"/> porque el giro se hace con los mismos
    /// propulsores de la referencia usados como par y no con un empuje pleno. En
    /// <c>Astronaut_EVA.RCS</c> el pedido de giro va como mucho a 0.3 de un par
    /// de propulsores (<c>Astronaut_EVA.cs:274</c>), así que el par que puede
    /// dar la mochila es menor que su empuje. Es un número de balance: el
    /// original saca el par de los brazos del prefab, que acá no se reproducen.
    /// </summary>
    public const double AngularAcceleration = 1.0;

    /// <summary>
    /// Propulsión consumida por segundo de giro, en unidades. La referencia cobra
    /// todo propulsor encendido contra el mismo tanque
    /// (<c>Astronaut_EVA.cs:285-300</c>) y el giro enciende como mucho 0.3 de un
    /// par: 2 × 0.2 N × 0.3 = 0.12 N contra los 0.2 N de un empuje lateral pleno,
    /// es decir el 60 % del caudal ordinario
    /// (<c>0.6 × PropellantBurnRate</c>). Es un número de balance.
    /// </summary>
    public const double TorquePropellantBurnRate = 3.0;

    /// <summary>
    /// Tope de la velocidad angular del EVA, en rad/s (≈115 °/s). El modelo no
    /// tiene inercia propia, así que sin tope el par sumaría para siempre y el
    /// giro sería infinito. La referencia apunta a <c>sqrt(|Δángulo|) · 10 °/s</c>
    /// (<c>Astronaut_EVA.cs:273</c>): para un cuarto de vuelta son unos 95 °/s
    /// ≈ 1.7 rad/s, y el tope queda apenas por encima de ese objetivo. Permite
    /// orientarse en alrededor de un segundo sin convertir al tripulante en un
    /// trompo. Es un número de balance.
    /// </summary>
    public const double MaxAngularVelocity = 2.0;

    /// <summary>
    /// Amortiguación del giro, en 1/s: la velocidad angular decae como
    /// <c>exp(-k·dt)</c>. La referencia no tiene arrastre rotacional en el vacío y
    /// deja el giro para siempre; acá es una elección de juego: sin esta
    /// amortiguación un toque de más dejaría al tripulante girando toda la
    /// misión. Con 0.5 la velocidad angular se reduce a la mitad cada 1.4 s, así
    /// que sin propelente el cuerpo se detiene en unos segundos.
    /// </summary>
    public const double AngularDamping = 0.5;

    /// <summary>
    /// Verifica si se puede abrir la escotilla: la nave no está destruida ni en
    /// rieles, lleva tripulación enrolada, no hay nadie afuera, tiene una pieza
    /// de mando con tripulación y está apoyada o a menos de
    /// <see cref="MaxExitSpeed"/> m/s.
    /// </summary>
    /// <param name="simulator">Vuelo que aporta el modo y la velocidad.</param>
    /// <param name="reason">Motivo del rechazo; vacío cuando se puede salir.</param>
    public static bool CanExit(FlightSimulator simulator, out string reason)
    {
        ArgumentNullException.ThrowIfNull(simulator);
        reason = string.Empty;

        if (simulator.Mode == FlightMode.Destroyed)
        {
            reason = "la nave está destruida";
            return false;
        }

        // En rieles no se calculan fuerzas: la nave salta de posición y el
        // tripulante quedaría abandonado en el vacío.
        if (simulator.Mode == FlightMode.OnRails)
        {
            reason = "la nave está en rieles de tiempo acelerado";
            return false;
        }

        Vessel vessel = simulator.Vessel;

        if (CrewCapacity(vessel) <= 0)
        {
            reason = "la nave no tiene tripulación";
            return false;
        }

        CrewRoster roster = CrewRoster.Of(vessel);

        if (roster.IsEmpty)
        {
            reason = "la nave no tiene tripulación";
            return false;
        }

        if (roster.Outside is not null)
        {
            reason = "ya hay un tripulante afuera";
            return false;
        }

        if (!TryGetHatchPosition(simulator, out _))
        {
            reason = "la nave no tiene una escotilla con tripulación";
            return false;
        }

        if (!IsSlowEnough(simulator))
        {
            reason = $"la nave se mueve a {simulator.Speed:0} m/s y la escotilla exige menos de {MaxExitSpeed:0} m/s";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Deja al tripulante afuera, en el punto de la escotilla y con la velocidad
    /// de la nave en ese punto. No hace nada si <see cref="CanExit"/> rechaza la
    /// salida o si el tripulante no está adentro.
    /// </summary>
    /// <param name="simulator">Vuelo del que se sale.</param>
    /// <param name="member">Tripulante que sale; queda enrolado en la nave.</param>
    public static bool Exit(FlightSimulator simulator, CrewMember member)
    {
        ArgumentNullException.ThrowIfNull(simulator);
        ArgumentNullException.ThrowIfNull(member);

        if (!CanExit(simulator, out _))
        {
            return false;
        }

        if (!member.IsUsable)
        {
            return false;
        }

        if (!TryGetHatchPosition(simulator, out Vec2d position))
        {
            return false;
        }

        // La escotilla se mueve con la nave: se hereda la velocidad del punto,
        // con la rotación incluida, no la del centro de masa.
        Vec2d velocity = simulator.RigidBody.VelocityAtPoint(position);

        if (!member.LeaveShip(position, velocity))
        {
            return false;
        }

        CrewRoster.Of(simulator.Vessel).Add(member);
        return true;
    }

    /// <summary>
    /// Verifica si el tripulante puede volver a entrar: está afuera y no
    /// perdido, está a <see cref="MaxReturnDistance"/> metros o menos de la
    /// escotilla, y la nave no está destruida ni en rieles y está apoyada o a
    /// menos de <see cref="MaxExitSpeed"/> m/s.
    /// </summary>
    /// <param name="simulator">Vuelo al que se vuelve.</param>
    /// <param name="member">Tripulante que intenta entrar.</param>
    /// <param name="reason">Motivo del rechazo; vacío cuando puede volver.</param>
    public static bool CanReturn(FlightSimulator simulator, CrewMember member, out string reason)
    {
        ArgumentNullException.ThrowIfNull(simulator);
        ArgumentNullException.ThrowIfNull(member);
        reason = string.Empty;

        // El estado se revisa antes que la distancia: un tripulante perdido no
        // vuelve aunque su última posición haya quedado junto a la escotilla.
        if (member.State == CrewState.Lost)
        {
            reason = "el tripulante está perdido";
            return false;
        }

        if (member.State != CrewState.OnEva)
        {
            reason = "el tripulante no está afuera";
            return false;
        }

        // Estar junto a otra escotilla no transfiere el plantel. Se compara
        // la instancia, no el nombre: puede haber homónimos en la flota.
        if (!CrewRoster.Of(simulator.Vessel).Members.Any(crew => ReferenceEquals(crew, member)))
        {
            reason = "el tripulante pertenece a otra nave";
            return false;
        }

        if (simulator.Mode == FlightMode.Destroyed)
        {
            reason = "la nave está destruida";
            return false;
        }

        if (simulator.Mode == FlightMode.OnRails)
        {
            reason = "la nave está en rieles de tiempo acelerado";
            return false;
        }

        if (!IsSlowEnough(simulator))
        {
            reason = $"la nave se mueve a {simulator.Speed:0} m/s y la escotilla exige menos de {MaxExitSpeed:0} m/s";
            return false;
        }

        if (!TryGetHatchPosition(simulator, out Vec2d hatch))
        {
            reason = "la nave no tiene una escotilla con tripulación";
            return false;
        }

        double distance = (member.Position - hatch).Magnitude;
        if (distance > MaxReturnDistance)
        {
            reason = $"el tripulante está a {distance:0.#} m de la escotilla y el máximo es {MaxReturnDistance:0} m";
            return false;
        }

        // En órbita importa la velocidad respecto a la escotilla, no la
        // velocidad de ambos objetos respecto al planeta.
        if (simulator.Mode == FlightMode.Physics && simulator.InOrbit
            && (member.Velocity - simulator.RigidBody.VelocityAtPoint(hatch)).Magnitude > MaxExitSpeed)
        {
            reason = "la velocidad relativa a la escotilla es demasiado alta";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Devuelve al tripulante adentro y rellena la mochila. No hace nada si
    /// <see cref="CanReturn"/> rechaza el reingreso; al volver deja de tener
    /// posición propia.
    /// </summary>
    /// <param name="simulator">Vuelo al que se vuelve.</param>
    /// <param name="member">Tripulante que vuelve.</param>
    public static bool Return(FlightSimulator simulator, CrewMember member)
    {
        if (!CanReturn(simulator, member, out _))
        {
            return false;
        }

        if (!member.BoardShip())
        {
            return false;
        }

        // El combustible de la mochila lo pone la nave: volver siempre deja la
        // mochila llena.
        Refuel(member);
        return true;
    }

    /// <summary>
    /// Empuja con la mochila en la dirección pedida y devuelve la propulsión
    /// consumida, en unidades.
    ///
    /// La aceleración es <see cref="ThrustAcceleration"/> y sólo cambia la
    /// velocidad: la posición la integra <see cref="Advance"/>, así que el
    /// empuje se pide antes de avanzar. El consumo es
    /// <see cref="PropellantBurnRate"/> por segundo. Si en el paso no queda
    /// propulsión suficiente, el empuje se aplica en la misma proporción que lo
    /// consumido, y no hay aceleración gratuita por las últimas gotas.
    ///
    /// No hace nada si el tripulante no está afuera, si la mochila está vacía
    /// (lo informa en <paramref name="reason"/>) o si la dirección es nula.
    /// </summary>
    /// <param name="member">Tripulante que empuja.</param>
    /// <param name="direction">Dirección del empuje; se normaliza.</param>
    /// <param name="deltaTime">Duración del paso, en segundos.</param>
    /// <param name="reason">Motivo del rechazo; vacío cuando empujó.</param>
    public static double Thrust(CrewMember member, Vec2d direction, double deltaTime, out string reason)
    {
        ArgumentNullException.ThrowIfNull(member);
        reason = string.Empty;

        if (member.State != CrewState.OnEva)
        {
            reason = "el tripulante no está afuera";
            return 0.0;
        }

        if (!(deltaTime > 0))
        {
            reason = "el paso de tiempo no es positivo";
            return 0.0;
        }

        if (!member.HasPropellant)
        {
            reason = "la mochila no tiene propulsión";
            return 0.0;
        }

        Vec2d heading = direction.Normalized;
        if (heading == Vec2d.Zero)
        {
            reason = "la dirección del empuje es nula";
            return 0.0;
        }

        double requested = PropellantBurnRate * deltaTime;
        double consumed = member.ConsumePropellant(requested);

        if (consumed <= 0.0)
        {
            reason = "la mochila no tiene propulsión";
            return 0.0;
        }

        double share = consumed / requested;
        member.AddVelocity(heading * (ThrustAcceleration * deltaTime * share));
        return consumed;
    }

    /// <summary>
    /// Igual que <see cref="Thrust(CrewMember, Vec2d, double, out string)"/> sin
    /// informe del motivo.
    /// </summary>
    public static double Thrust(CrewMember member, Vec2d direction, double deltaTime)
        => Thrust(member, direction, deltaTime, out _);

    /// <summary>
    /// Gira con la mochila en el sentido pedido y devuelve la propulsión
    /// consumida, en unidades.
    ///
    /// Sólo importa el signo de <paramref name="direction"/>: positivo gira en
    /// sentido antihorario y negativo en sentido horario, con la misma
    /// aceleración angular que <see cref="AngularAcceleration"/>, como el empuje
    /// con <see cref="ThrustAcceleration"/>. El par sólo cambia la velocidad
    /// angular: el ángulo lo integra <see cref="Advance"/>, así que el giro se
    /// pide antes de avanzar.
    ///
    /// Sale del mismo tanque que el empuje y cobra
    /// <see cref="TorquePropellantBurnRate"/> por segundo. Si en el paso no
    /// queda propulsión suficiente, el par se aplica en la misma proporción que
    /// lo consumido. La velocidad angular resultante se recorta en
    /// <see cref="MaxAngularVelocity"/>.
    ///
    /// No hace nada si el tripulante no está afuera, si la mochila está vacía
    /// (lo informa en <paramref name="reason"/>) o si el eje es nulo.
    /// </summary>
    /// <param name="member">Tripulante que gira.</param>
    /// <param name="direction">Sentido del giro: sólo cuenta el signo.</param>
    /// <param name="deltaTime">Duración del paso, en segundos.</param>
    /// <param name="reason">Motivo del rechazo; vacío cuando giró.</param>
    public static double Torque(CrewMember member, double direction, double deltaTime, out string reason)
    {
        ArgumentNullException.ThrowIfNull(member);
        reason = string.Empty;

        if (member.State != CrewState.OnEva)
        {
            reason = "el tripulante no está afuera";
            return 0.0;
        }

        if (!(deltaTime > 0))
        {
            reason = "el paso de tiempo no es positivo";
            return 0.0;
        }

        if (!member.HasPropellant)
        {
            reason = "la mochila no tiene propulsión";
            return 0.0;
        }

        // La comparación por igualdad rechaza también NaN; no se usa Math.Sign
        // porque con NaN lanza excepción.
        if (!double.IsFinite(direction) || direction == 0.0)
        {
            reason = "el eje del giro es nulo";
            return 0.0;
        }

        double requested = TorquePropellantBurnRate * deltaTime;
        double consumed = member.ConsumePropellant(requested);

        if (consumed <= 0.0)
        {
            reason = "la mochila no tiene propulsión";
            return 0.0;
        }

        double share = consumed / requested;
        double sign = direction > 0.0 ? 1.0 : -1.0;
        double angular = member.AngularVelocity + sign * AngularAcceleration * deltaTime * share;

        member.SetAttitude(
            member.Angle,
            MathUtil.Clamp(angular, -MaxAngularVelocity, MaxAngularVelocity));
        return consumed;
    }

    /// <summary>
    /// Igual que <see cref="Torque(CrewMember, double, double, out string)"/> sin
    /// informe del motivo.
    /// </summary>
    public static double Torque(CrewMember member, double direction, double deltaTime)
        => Torque(member, direction, deltaTime, out _);

    /// <summary>
    /// Rellena la mochila del tripulante con el combustible de la nave.
    ///
    /// Es una simplificación: la nave no lleva un tanque de EVA propio, así que
    /// reponer la mochila no descuenta nada del combustible de la nave. Tener un
    /// tanque de EVA con su nivel es trabajo de la fase de recursos.
    ///
    /// No hace nada con un tripulante perdido: no queda cuerpo al que reponerle
    /// combustible.
    /// </summary>
    /// <param name="member">Tripulante al que se le repone la mochila.</param>
    public static bool Refuel(CrewMember member)
    {
        ArgumentNullException.ThrowIfNull(member);
        return member.RefillPropellant();
    }

    /// <summary>
    /// Avanza la actividad extravehicular un paso: mueve al tripulante con la
    /// gravedad del cuerpo actual, integra su actitud y consume su oxígeno.
    ///
    /// La integración es la misma del cuerpo rígido (semi-implícita: primero la
    /// velocidad, después la posición). La posición se apoya en la superficie
    /// en lugar de hundirse en el cuerpo. El empuje de la mochila no se calcula
    /// acá: se pide con <see cref="Thrust"/> antes de avanzar, que suma a la
    /// velocidad, y esta integración lo arrastra junto con la gravedad. El giro
    /// tampoco: lo pide <see cref="Torque"/> y acá sólo se integra el ángulo con
    /// la velocidad angular, amortiguada por <see cref="AngularDamping"/>.
    ///
    /// En el suelo la actitud se detiene: al apoyarse se anula la velocidad
    /// angular, igual que la referencia aprieta el cuerpo contra el terreno
    /// (<c>Astronaut_EVA.cs:191</c>). El ángulo ya integrado se conserva: acá no
    /// hay un objetivo de orientación contra el cual enderezarlo. Ni el giro ni
    /// la actitud tocan la caída ni el contacto: la traslación se resuelve
    /// exactamente igual que sin girar.
    ///
    /// Adentro no hace nada, porque ahí la posición la marca la nave y el
    /// oxígeno lo aporta la cabina.
    /// </summary>
    /// <param name="member">Tripulante que avanza.</param>
    /// <param name="simulator">Vuelo que aporta el cuerpo y su gravedad.</param>
    /// <param name="deltaTime">Duración del paso, en segundos.</param>
    public static void Advance(CrewMember member, FlightSimulator simulator, double deltaTime)
    {
        ArgumentNullException.ThrowIfNull(member);
        ArgumentNullException.ThrowIfNull(simulator);

        if (!(deltaTime > 0) || member.State != CrewState.OnEva)
        {
            return;
        }

        Vec2d gravity = simulator.CurrentBody.GravityAt(member.Position);
        Vec2d velocity = member.Velocity + gravity * deltaTime;
        Vec2d nextPosition = member.Position + velocity * deltaTime;

        // La amortiguación es exponencial para que ningún paso, por largo que
        // sea, invierta el signo del giro ni lo amplifique.
        double angularVelocity = member.AngularVelocity * System.Math.Exp(-AngularDamping * deltaTime);

        // Contacto con el suelo: el tripulante se apoya en la superficie en vez
        // de hundirse. Sin esto, caminar sobre el terreno lo hacia atravesar el
        // cuerpo hasta el centro. Se usa la superficie que cuenta el agua, asi
        // que por ahora un tripulante se sostiene sobre el mar en lugar de
        // hundirse; nadar queda fuera de alcance.
        double angle = MathUtil.PositiveAngle(nextPosition.AngleRadians);
        double surface = simulator.World.SurfaceRadiusAt(simulator.CurrentBody, angle);

        if (nextPosition.Magnitude <= surface)
        {
            nextPosition = nextPosition.Normalized * surface;
            velocity = Vec2d.Zero;

            // Apoyado no gira: el cuerpo está sujeto al terreno.
            angularVelocity = 0.0;
        }

        member.MoveOnEva(nextPosition, velocity);
        member.SetAttitude(member.Angle + angularVelocity * deltaTime, angularVelocity);

        // El oxígeno se consume al final: si la reserva se agota, el tripulante
        // queda perdido y su posición se descarta igual que al entrar.
        member.ConsumeOxygen(deltaTime);
    }

    /// <summary>
    /// Posición de la escotilla en el mundo, en metros: el centro de la pieza de
    /// mando con tripulación, proyectado con la actitud actual de la nave.
    /// Devuelve falso si la nave no tiene una pieza así.
    /// </summary>
    public static bool TryGetHatchPosition(FlightSimulator simulator, out Vec2d position)
    {
        ArgumentNullException.ThrowIfNull(simulator);
        position = Vec2d.Zero;

        PartInstance? hatch = HatchOf(simulator.Vessel);
        if (hatch is null)
        {
            return false;
        }

        // Mismo cálculo que usa el simulador para llevar una pieza al mundo: la
        // posición del cuerpo es su centro de masa.
        RigidBody2D body = simulator.RigidBody;
        position = body.LocalPointToWorld(hatch.LocalCenter - body.LocalCenterOfMass);
        return true;
    }

    /// <summary>
    /// Pieza de mando que sirve de escotilla: la primera unida que declara
    /// tripulación. Una sonda tiene mando pero no lleva gente, así que no cuenta.
    /// </summary>
    private static PartInstance? HatchOf(Vessel vessel)
        => vessel.Parts.FirstOrDefault(p =>
            p.Attached
            && p.Definition.Category == PartCategory.Command
            && p.Definition.CrewCapacity > 0);

    /// <summary>Tripulación que la nave puede llevar, sumando las piezas unidas.</summary>
    private static int CrewCapacity(Vessel vessel)
        => vessel.Parts.Where(p => p.Attached).Sum(p => p.Definition.CrewCapacity);

    /// <summary>
    /// Indica si la nave está lo bastante quieta para abrir la escotilla: apoyada
    /// en el suelo o sobre el agua, o a menos de <see cref="MaxExitSpeed"/> m/s.
    /// </summary>
    private static bool IsSlowEnough(FlightSimulator simulator)
    {
        if (simulator.Mode is FlightMode.Landed or FlightMode.Splashed)
        {
            return true;
        }

        // En una órbita estable y sin empuje, el tripulante hereda la velocidad
        // orbital de la escotilla. La velocidad absoluta no impide salir.
        return simulator.Speed < MaxExitSpeed || (simulator.InOrbit && simulator.Throttle == 0);
    }
}
