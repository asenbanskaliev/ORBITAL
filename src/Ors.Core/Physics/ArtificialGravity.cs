using System.Runtime.CompilerServices;
using Ors.Core.Numerics;

namespace Ors.Core.Physics;

/// <summary>
/// Gravedad artificial por rotacion, la mecanica del modulo de anillo
/// centrifugo dla obra de referencia: un anillo que gira empuja todo lo que
/// tiene adentro hacia su borde interior, como si ahi abajo hubiera un piso.
///
/// La fisica es la de un marco en rotacion. Un punto que gira con el anillo a
/// distancia <c>d</c> del eje siente una aceleracion centrifuga
/// <c>omega^2 * d</c> dirigida hacia afuera, de modo que el borde interior es
/// el "piso" y su normal apunta al eje. Para que en el borde la aceleracion
/// valga <c>g</c> hace falta <c>omega = sqrt(g / r)</c>.
///
/// Que se reutiliza del nucleo: <see cref="Vec2d"/> para la geometria,
/// <see cref="MathUtil"/> para las guardas de finitud y <see cref="FlightMode"/>
/// para saber si la nave sigue viva. La bateria es la de la nave:
/// <see cref="Parts.Vessel.PowerStored"/> para consultarla y
/// <see cref="Parts.Vessel.DrainPower"/> para cobrarla, con las mismas unidades
/// que ya usa el RCS. No hay un estado de anillo en ninguna pieza ni en
/// <see cref="FlightSimulator"/>, asi que la rampa y el interruptor en curso se
/// guardan en una tabla debil indexada por simulador: cuando el simulador se
/// libera, su estado desaparece con el. Esa tabla no la ve el guardado de
/// partida, asi que <see cref="CaptureState"/> y <see cref="RestoreState"/> la
/// copian al archivo y de vuelta al simulador cargado.
///
/// Elecciones propias, no leyes fisicas: <see cref="AccelerationPowerDraw"/> es
/// una perilla de balance, porque la referencia no publica su consumo. El tiempo
/// de aceleracion si viene de la referencia, que declara <c>accelerationTime = 2f</c>
/// en su <c>modulo de gravedad artificial</c>: <see cref="SpinUpSeconds"/> vale los mismos
/// 2 s.
/// </summary>
public static class ArtificialGravity
{
    /// <summary>
    /// Tiempo nominal que tarda el anillo en llegar de cero a su velocidad
    /// objetivo, en segundos. Es el de la referencia, que declara
    /// <c>accelerationTime = 2f</c>: la rampa lineal usa
    /// <c>omega_objetivo / SpinUpSeconds</c> como pendiente, hacia arriba al
    /// arrancar y hacia abajo al frenar.
    /// </summary>
    public const double SpinUpSeconds = 2.0;

    /// <summary>
    /// Energia por segundo que consume acelerar el anillo, en las mismas
    /// unidades que almacena una bateria. Una bateria estandar (120 unidades)
    /// alcanza para una rampa completa y sobra; mantener el giro ya estable no
    /// consume, porque el modelo no tiene rozamiento en el eje.
    /// </summary>
    public const double AccelerationPowerDraw = 4.0;

    /// <summary>
    /// Velocidad angular en curso de cada simulador. La clave es debil para no
    /// retener simuladores descartados.
    /// </summary>
    private static readonly ConditionalWeakTable<FlightSimulator, SpinState> States = new();

    /// <summary>
    /// Velocidad angular necesaria para que en el borde del anillo la gravedad
    /// artificial valga <paramref name="targetGravity"/>:
    /// <c>omega = sqrt(g / r)</c>.
    ///
    /// Devuelve cero cuando la gravedad pedida o el radio no son positivos o no
    /// son finitos: sin objetivo valido no hay giro que calcular.
    /// </summary>
    /// <param name="targetGravity">Gravedad artificial buscada en el borde, en m/s2.</param>
    /// <param name="radius">Radio interior del anillo, en metros.</param>
    public static double SpinRate(double targetGravity, double radius)
    {
        if (!(targetGravity > 0.0) || !(radius > 0.0))
        {
            return 0.0;
        }

        if (!MathUtil.IsFinite(targetGravity) || !MathUtil.IsFinite(radius))
        {
            return 0.0;
        }

        return System.Math.Sqrt(targetGravity / radius);
    }

    /// <summary>
    /// Aceleracion centrifuga que siente un punto que gira con el anillo:
    /// <c>omega^2 * d</c> en la direccion radial hacia afuera, donde <c>d</c> es
    /// la distancia del punto al centro del anillo.
    ///
    /// El borde interior es el piso: en el la aceleracion vale
    /// <c>omega^2 * radius</c>, que es la gravedad artificial de ese giro. Un
    /// punto fuera del radio del anillo no gira con el y no siente nada; uno en
    /// el eje tampoco, porque no tiene brazo de giro.
    /// </summary>
    /// <param name="angularVelocity">Velocidad angular del anillo, en rad/s.</param>
    /// <param name="ringCenter">Centro del anillo, en coordenadas de mundo.</param>
    /// <param name="point">Punto donde se mide, en coordenadas de mundo.</param>
    /// <param name="radius">Radio interior del anillo, en metros.</param>
    public static Vec2d AccelerationAt(double angularVelocity, Vec2d ringCenter, Vec2d point, double radius)
    {
        if (!(radius > 0.0)
            || !MathUtil.IsFinite(angularVelocity)
            || !MathUtil.IsFinite(ringCenter)
            || !MathUtil.IsFinite(point)
            || !MathUtil.IsFinite(radius))
        {
            return Vec2d.Zero;
        }

        Vec2d offset = point - ringCenter;
        double distance = offset.Magnitude;

        // Fuera del anillo, o justo en el eje: no hay giro que transmitir.
        if (distance <= 0.0 || distance > radius)
        {
            return Vec2d.Zero;
        }

        return offset.Normalized * (angularVelocity * angularVelocity * distance);
    }

    /// <summary>
    /// Indica si el anillo puede girar ahora mismo y, si no, por que.
    ///
    /// Hacen falta las dos cosas: una nave viva y bateria con carga. Se
    /// comprueba primero la nave, porque una nave destruida no se pone a girar
    /// aunque le queden baterias intactas.
    /// </summary>
    /// <param name="sim">Simulador de la nave que lleva el anillo.</param>
    /// <param name="reason">
    /// Motivo del bloqueo, en espanol; cadena vacia cuando si se puede girar.
    /// </param>
    public static bool CanSpin(FlightSimulator sim, out string reason)
    {
        ArgumentNullException.ThrowIfNull(sim);

        if (sim.Mode == FlightMode.Destroyed)
        {
            reason = "la nave esta destruida";
            return false;
        }

        if (!(sim.Vessel.PowerStored > 0.0))
        {
            reason = "las baterias de la nave estan vacias";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Avanza la rampa de giro del anillo hacia la gravedad pedida, cobrando
    /// bateria mientras acelera.
    ///
    /// La rampa es lineal en el tiempo y no salta al objetivo:
    /// <c>omega(t + dt) = min(omega_objetivo, omega(t) + omega_objetivo / SpinUpSeconds * dt)</c>.
    /// El cobro de energia es proporcional al tramo de rampa efectivamente
    /// aplicado, asi que si la bateria solo alcanza para una parte, el anillo
    /// avanza solo esa parte. Ya en regimen no se sigue consumiendo.
    ///
    /// Si la nave no puede girar (destruida o sin bateria) o el paso no es
    /// positivo, el estado del anillo queda intacto.
    /// </summary>
    /// <param name="sim">Simulador de la nave que lleva el anillo.</param>
    /// <param name="targetGravity">Gravedad artificial buscada en el borde, en m/s2.</param>
    /// <param name="radius">Radio interior del anillo, en metros.</param>
    /// <param name="deltaTime">Paso de simulacion, en segundos.</param>
    public static void Spin(FlightSimulator sim, double targetGravity, double radius, double deltaTime)
    {
        ArgumentNullException.ThrowIfNull(sim);

        if (!CanSpin(sim, out _) || !(deltaTime > 0.0) || !MathUtil.IsFinite(deltaTime))
        {
            return;
        }

        SpinState state = States.GetOrCreateValue(sim);
        double target = SpinRate(targetGravity, radius);

        // Sin objetivo valido el anillo se detiene: el modelo no tiene inercia
        // propia que conservar, solo el estado de la rampa.
        if (target <= 0.0)
        {
            state.AngularVelocity = 0.0;
            return;
        }

        // El pedido queda guardado para que el freno use la misma pendiente.
        state.TargetGravity = targetGravity;
        state.Radius = radius;

        double remaining = target - state.AngularVelocity;

        if (remaining <= 0.0)
        {
            state.AngularVelocity = target;
            return;
        }

        double step = System.Math.Min(remaining, RampStep(target, deltaTime));

        if (step <= 0.0)
        {
            return;
        }

        double energy = AccelerationPowerDraw * deltaTime;
        double drained = sim.Vessel.DrainPower(energy);
        double paid = energy > 0.0 ? MathUtil.Clamp01(drained / energy) : 0.0;

        // La rampa solo avanza en la proporcion que la bateria pudo pagar.
        state.AngularVelocity = System.Math.Min(target, state.AngularVelocity + step * paid);
    }

    /// <summary>
    /// Velocidad angular actual del anillo de la nave, en rad/s. Cero si el
    /// simulador nunca giro su anillo.
    /// </summary>
    public static double AngularVelocity(FlightSimulator sim)
    {
        ArgumentNullException.ThrowIfNull(sim);

        return States.TryGetValue(sim, out SpinState? state) ? state.AngularVelocity : 0.0;
    }

    /// <summary>
    /// Indica si el anillo esta pedido (girando o acelerando hacia su objetivo).
    /// Falso cuando no se toco nunca, cuando se pidio frenar y cuando la rampa
    /// ya llego a cero.
    /// </summary>
    public static bool IsEnabled(FlightSimulator sim)
    {
        ArgumentNullException.ThrowIfNull(sim);

        return States.TryGetValue(sim, out SpinState? state) && state.Enabled;
    }

    /// <summary>
    /// Indica si el anillo esta frenando: se pidio apagarlo y todavia le queda
    /// rampa por bajar.
    /// </summary>
    public static bool IsStopping(FlightSimulator sim)
    {
        ArgumentNullException.ThrowIfNull(sim);

        return States.TryGetValue(sim, out SpinState? state) && state.Stopping;
    }

    /// <summary>
    /// Indica si el proximo toque arrancaria el anillo, en vez de frenarlo o de
    /// caer en el toque que la referencia ignora mientras la rampa baja.
    ///
    /// Un anillo ya frenado a cero cuenta como detenido: si no, un toque que
    /// apago el anillo antes de que girara dejaria el interruptor trabado hasta
    /// el primer paso de vuelo.
    /// </summary>
    public static bool CanStart(FlightSimulator sim)
        => !IsEnabled(sim) && !(IsStopping(sim) && AngularVelocity(sim) > 0.0);

    /// <summary>
    /// Alterna el interruptor del anillo: el primer toque pide arrancar y el
    /// siguiente pide frenar. Mientras la rampa baja, el toque no arranca nada:
    /// la referencia exige no estar girando ni frenando para volver a encenderlo.
    /// </summary>
    /// <param name="sim">Simulador de la nave que lleva el anillo.</param>
    /// <param name="targetGravity">Gravedad artificial buscada en el borde, en m/s2.</param>
    /// <param name="radius">Radio interior del anillo, en metros.</param>
    public static SpinSwitch Toggle(FlightSimulator sim, double targetGravity, double radius)
    {
        ArgumentNullException.ThrowIfNull(sim);

        SpinState state = States.GetOrCreateValue(sim);

        if (CanStart(sim))
        {
            state.Enabled = true;
            state.Stopping = false;
            state.TargetGravity = targetGravity;
            state.Radius = radius;
            return SpinSwitch.Started;
        }

        if (state.Enabled)
        {
            state.Enabled = false;
            state.Stopping = true;
            return SpinSwitch.Stopped;
        }

        return SpinSwitch.Busy;
    }

    /// <summary>
    /// Avanza la rampa del anillo con el paso de vuelo, en el sentido en que la
    /// dejo el interruptor: hacia el objetivo si esta pedido, hacia cero si se
    /// pidio frenar.
    ///
    /// Es la unica via del juego para mover el giro. <see cref="Spin"/> avanza
    /// la rampa cobrando bateria; frenar no acelera nada y no cobra, asi que un
    /// anillo sin bateria igual se puede detener. Un simulador cuyo anillo nunca
    /// se toco no tiene estado y este paso no hace nada.
    /// </summary>
    /// <param name="sim">Simulador de la nave que lleva el anillo.</param>
    /// <param name="deltaTime">Paso de simulacion, en segundos.</param>
    public static void Advance(FlightSimulator sim, double deltaTime)
    {
        ArgumentNullException.ThrowIfNull(sim);

        if (!(deltaTime > 0.0)
            || !MathUtil.IsFinite(deltaTime)
            || !States.TryGetValue(sim, out SpinState? state))
        {
            return;
        }

        if (state.Enabled)
        {
            Spin(sim, state.TargetGravity, state.Radius, deltaTime);
            return;
        }

        if (!state.Stopping)
        {
            return;
        }

        // La pendiente del freno es la misma de la rampa de subida: la referencia
        // usa un solo accelerationTime para las dos.
        double reference = SpinRate(state.TargetGravity, state.Radius);

        if (!(reference > 0.0))
        {
            state.AngularVelocity = 0.0;
            state.Stopping = false;
            return;
        }

        state.AngularVelocity = System.Math.Max(
            0.0,
            state.AngularVelocity - RampStep(reference, deltaTime));

        if (state.AngularVelocity <= 0.0)
        {
            state.AngularVelocity = 0.0;
            state.Stopping = false;
        }
    }

    /// <summary>
    /// Estado de giro del anillo de un simulador: la rampa con su pedido.
    ///
    /// Es la copia que viaja en la partida guardada. Las cinco magnitudes son
    /// las que mueve la fisica del anillo, asi que restaurarlas deja el giro
    /// exactamente donde estaba: no hay una sexta que reconstruir.
    /// </summary>
    public readonly record struct Snapshot(
        double AngularVelocity,
        double TargetGravity,
        double Radius,
        bool Enabled,
        bool Stopping);

    /// <summary>
    /// Copia el estado de giro del anillo para guardarlo, o nulo cuando no hay
    /// nada que conservar.
    ///
    /// No hay nada que conservar en dos casos: un simulador cuyo anillo nunca se
    /// toco (no tiene entrada en la tabla) y uno que ya quedo quieto y sin
    /// pedido. Los dos se comportan despues de cargar igual que un estado de
    /// fabrica, asi que escribir el bloque solo agregaria ruido al archivo.
    /// </summary>
    /// <param name="sim">Simulador de la nave que lleva el anillo.</param>
    public static Snapshot? CaptureState(FlightSimulator sim)
    {
        ArgumentNullException.ThrowIfNull(sim);

        if (!States.TryGetValue(sim, out SpinState? state))
        {
            return null;
        }

        if (!state.Enabled && !state.Stopping && !(state.AngularVelocity > 0.0))
        {
            return null;
        }

        return new Snapshot(
            state.AngularVelocity,
            state.TargetGravity,
            state.Radius,
            state.Enabled,
            state.Stopping);
    }

    /// <summary>
    /// Vuelve a dejar el anillo en el estado que tenia al guardar la partida.
    ///
    /// El simulador cargado es otro, asi que la entrada de la tabla se crea con
    /// los valores guardados: sin esto el anillo cargado arranca detenido. La
    /// validacion de esos valores es de quien lee el archivo, que es el unico
    /// que sabe rechazar una partida rota con un mensaje.
    /// </summary>
    /// <param name="sim">Simulador de la nave que lleva el anillo.</param>
    /// <param name="state">Estado de giro guardado.</param>
    public static void RestoreState(FlightSimulator sim, Snapshot state)
    {
        ArgumentNullException.ThrowIfNull(sim);

        SpinState entry = States.GetOrCreateValue(sim);
        entry.AngularVelocity = state.AngularVelocity;
        entry.TargetGravity = state.TargetGravity;
        entry.Radius = state.Radius;
        entry.Enabled = state.Enabled;
        entry.Stopping = state.Stopping;
    }

    /// <summary>
    /// Tramo de rampa que avanza un paso: <c>referencia / SpinUpSeconds * dt</c>.
    /// La referencia es la velocidad angular hacia la que se rampa; subir y
    /// frenar usan la misma pendiente.
    /// </summary>
    private static double RampStep(double reference, double deltaTime)
        => reference / SpinUpSeconds * deltaTime;

    /// <summary>Estado de giro de un simulador: la rampa de su anillo.</summary>
    private sealed class SpinState
    {
        public double AngularVelocity;

        public double TargetGravity;

        public double Radius;

        public bool Enabled;

        public bool Stopping;
    }
}

/// <summary>
/// Interruptor del anillo: lo que deja un toque sobre su zona de activación.
///
/// <see cref="SpinSwitch.Started"/> y <see cref="SpinSwitch.Stopped"/> son los
/// dos pedidos posibles; <see cref="SpinSwitch.Busy"/> es el toque que llega
/// mientras la rampa baja, que la referencia ignora —su <c>Toggle</c> exige no
/// estar girando ni frenando para arrancar— y que la zona rechaza con su motivo.
/// </summary>
public enum SpinSwitch
{
    Started,
    Stopped,
    Busy,
}
