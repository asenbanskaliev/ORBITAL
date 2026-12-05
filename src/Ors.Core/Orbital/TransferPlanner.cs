using Ors.Core.Numerics;

namespace Ors.Core.Orbital;

/// <summary>
/// Plan de transferencia de Hohmann entre dos orbitas del mismo cuerpo central.
///
/// Describe la maniobra completa: cuanto hay que quemar para salir, cuanto para
/// circularizar al llegar, cuanto se tarda, en que angulo tiene que estar el
/// destino al partir y cuando vuelve a darse esa geometria.
/// </summary>
public sealed class TransferPlan
{
    internal TransferPlan(
        double fromRadius,
        double toRadius,
        double departureDeltaV,
        double arrivalDeltaV,
        double transferTime,
        double requiredPhaseAngle,
        double nextWindowTime,
        ConicOrbit transferOrbit)
    {
        FromRadius = fromRadius;
        ToRadius = toRadius;
        DepartureDeltaV = departureDeltaV;
        ArrivalDeltaV = arrivalDeltaV;
        TransferTime = transferTime;
        RequiredPhaseAngle = requiredPhaseAngle;
        NextWindowTime = nextWindowTime;
        TransferOrbit = transferOrbit;
    }

    /// <summary>Radio de la orbita de salida, medido desde el centro del cuerpo.</summary>
    public double FromRadius { get; }

    /// <summary>Radio de la orbita de destino.</summary>
    public double ToRadius { get; }

    /// <summary>
    /// Cambio de velocidad de la quema de salida. Es negativo cuando el destino
    /// esta mas cerca que la nave: hay que frenar, no acelerar.
    /// </summary>
    public double DepartureDeltaV { get; }

    /// <summary>Cambio de velocidad para circularizar al llegar.</summary>
    public double ArrivalDeltaV { get; }

    /// <summary>Delta-v total del viaje, en m/s.</summary>
    public double TotalDeltaV => System.Math.Abs(DepartureDeltaV) + System.Math.Abs(ArrivalDeltaV);

    /// <summary>Duracion de la transferencia, en segundos.</summary>
    public double TransferTime { get; }

    /// <summary>
    /// Angulo que el destino tiene que llevar por delante de la nave en el
    /// momento de partir, en radianes. Positivo significa adelante.
    /// </summary>
    public double RequiredPhaseAngle { get; }

    /// <summary>
    /// Proximo instante en el que se da la geometria de salida.
    /// Infinito si no se encuentra dentro del horizonte de busqueda.
    /// </summary>
    public double NextWindowTime { get; }

    /// <summary>Elipse de transferencia, para dibujarla o propagarla.</summary>
    public ConicOrbit TransferOrbit { get; }

    /// <summary>Espera hasta la proxima ventana, en segundos.</summary>
    public double WaitTime(double now) => NextWindowTime - now;

    /// <summary>Indica si se encontro una ventana de salida.</summary>
    public bool HasWindow => !double.IsInfinity(NextWindowTime) && !double.IsNaN(NextWindowTime);

    public override string ToString()
        => $"Hohmann {FromRadius:0} -> {ToRadius:0} m: dv {TotalDeltaV:0} m/s, " +
           $"tiempo {TransferTime / 3600.0:0.0} h, fase {RequiredPhaseAngle * MathUtil.Rad2Deg:0.0}°";
}

/// <summary>
/// Motivo por el que no hay plan de transferencia.
///
/// Es un dato del núcleo y no una frase: <see cref="TransferPlanner"/> sabe cuál
/// de sus guardas anuló el plan y el texto que lo nombra es de quien lo publica.
/// El HUD elige con esto una clave de la tabla (`hud.telemetry.noPlan.*`) y así
/// el paréntesis de «Destino …: sin plan» se lee en el idioma activo.
/// </summary>
public enum TransferBlock
{
    /// <summary>La nave no está en una órbita: no hay nada que planificar.</summary>
    ShipNotInOrbit,

    /// <summary>El destino no tiene órbita.</summary>
    TargetWithoutOrbit,

    /// <summary>No se conoce la masa del cuerpo central.</summary>
    UnknownCentralMass,

    /// <summary>El radio de la órbita de la nave no es medible.</summary>
    UnmeasurableShipOrbit,

    /// <summary>El destino no tiene una órbita cerrada: no hay Hohmann contra él.</summary>
    OpenTargetOrbit,

    /// <summary>La nave ya está en el radio del destino.</summary>
    SameOrbit,
}

/// <summary>
/// Resultado de planificar una transferencia: el plan, o el motivo por el que
/// no hay ninguno. El motivo lo decide el planificador porque es el unico que
/// sabe cual de sus guardas anulo el plan; quien lo muestra lo traduce.
/// </summary>
public readonly record struct TransferPlanResult(TransferPlan? Plan, TransferBlock? Rejection);

/// <summary>
/// Calculo de transferencias de Hohmann.
///
/// Aproximaciones declaradas: las dos orbitas se tratan como circulares y
/// coplanares, y se parte del radio actual de la nave, no de su apoapsis. Para
/// orbitas casi circulares el error es chico; para una orbita muy excentrica el
/// plan sirve como orientacion, no como verdad.
/// </summary>
public static class TransferPlanner
{
    /// <summary>
    /// Planifica una transferencia entre la orbita de la nave y la del destino.
    /// Ambas tienen que orbitar el mismo cuerpo, cuyo parametro gravitacional es
    /// <paramref name="gravitationalParameter"/>.
    /// Devuelve null si las orbitas son degeneradas o coinciden.
    /// </summary>
    /// <param name="shipOrbit">Orbita actual de la nave.</param>
    /// <param name="targetOrbit">Orbita del destino alrededor del mismo cuerpo.</param>
    /// <param name="gravitationalParameter">Mu del cuerpo central.</param>
    /// <param name="now">Instante desde el que se busca la ventana.</param>
    public static TransferPlan? TryHohmann(
        ConicOrbit shipOrbit,
        ConicOrbit targetOrbit,
        double gravitationalParameter,
        double now)
        => TryPlan(shipOrbit, targetOrbit, gravitationalParameter, now).Plan;

    /// <summary>
    /// Igual que <see cref="TryHohmann"/> pero dice tambien por que no hay plan.
    /// El motivo es el de la primera guarda que lo anula, en este orden: sin
    /// orbita de la nave, sin orbita del destino, sin mu, radio de la nave
    /// inutilizable, destino sin orbita cerrada y destino en el mismo radio.
    /// </summary>
    public static TransferPlanResult TryPlan(
        ConicOrbit? shipOrbit,
        ConicOrbit? targetOrbit,
        double gravitationalParameter,
        double now)
    {
        TransferBlock? rejection = ReasonForNoPlan(shipOrbit, targetOrbit, gravitationalParameter, now, out double r1, out double r2);
        if (rejection is not null)
        {
            return new TransferPlanResult(null, rejection);
        }

        // Desde aca las dos orbitas existen: lo garantiza ReasonForNoPlan.
        ConicOrbit ship = shipOrbit!;
        ConicOrbit target = targetOrbit!;

        int direction = ship.Direction;
        double transferAxis = (r1 + r2) * 0.5;

        // Velocidad circular en cada extremo.
        double v1 = KeplerSolver.CircularVelocity(gravitationalParameter, r1);
        double v2 = KeplerSolver.CircularVelocity(gravitationalParameter, r2);

        // Ecuacion de Hohmann, valida tambien cuando el destino esta mas cerca
        // (en ese caso la quema de salida da negativa: hay que frenar).
        double departureDeltaV = v1 * (System.Math.Sqrt(2.0 * r2 / (r1 + r2)) - 1.0);
        // El delta-v de llegada se mide en el sentido de la transferencia.
        // Si el destino gira en sentido contrario, incluye invertir el giro.
        double arrivalDeltaV = v2 * (direction * target.Direction - Math.Sqrt(2.0 * r1 / (r1 + r2)));

        // Medio periodo de la elipse de transferencia.
        double transferTime = System.Math.PI
                              * System.Math.Sqrt(transferAxis * transferAxis * transferAxis / gravitationalParameter);

        // Movimiento medio del destino, con la aproximacion circular.
        double targetMeanMotion = KeplerSolver.MeanMotion(r2, gravitationalParameter);

        // Al llegar, el destino tiene que estar a 180 grados de la salida. Por lo
        // tanto al partir tiene que ir ese angulo por delante, menos lo que se
        // mueve durante la transferencia.
        double requiredPhase = MathUtil.NormalizeAngle(direction * Math.PI
            - target.Direction * targetMeanMotion * transferTime);
        double nextWindow = FindNextWindow(ship, target, requiredPhase, now);

        double eccentricity = System.Math.Abs(r2 - r1) / (r1 + r2);
        // La elipse dibujada representa la salida de la ventana, no la
        // posición actual de la nave antes de esperar.
        double departureTime = double.IsFinite(nextWindow) ? nextWindow : now;
        double departureAngle = ship.PositionAt(departureTime).AngleRadians;

        // Si subimos, la salida es el periapsis de la elipse; si bajamos, el apoapsis.
        bool outward = r2 > r1;
        double argumentOfPeriapsis = outward ? departureAngle : MathUtil.NormalizeAngle(departureAngle + System.Math.PI);
        double trueAnomaly = outward ? 0.0 : System.Math.PI;

         ConicOrbit transferOrbit = ConicOrbit.FromElements(
            transferAxis,
            eccentricity,
            argumentOfPeriapsis,
            trueAnomaly,
            gravitationalParameter,
            departureTime,
            direction);

        return new TransferPlanResult(
            new TransferPlan(
                r1,
                r2,
                departureDeltaV,
                arrivalDeltaV,
                transferTime,
                requiredPhase,
                nextWindow,
                transferOrbit),
            null);
    }

    /// <summary>
    /// Motivo por el que no hay plan, o null cuando la transferencia si se puede
    /// planificar. No busca ventana: solo recorre las guardas de
    /// <see cref="TryPlan"/>, asi que sirve para preguntarlo cada fotograma.
    /// Devuelve el codigo y no la frase: el texto lo pone la tabla de quien lo
    /// muestra.
    /// </summary>
    public static TransferBlock? NoPlanReason(
        ConicOrbit? shipOrbit,
        ConicOrbit? targetOrbit,
        double gravitationalParameter,
        double now)
        => ReasonForNoPlan(shipOrbit, targetOrbit, gravitationalParameter, now, out _, out _);

    /// <summary>
    /// Recorre las guardas en el orden en que las aplica el planificador y deja
    /// los radios ya medidos para que el camino con plan no los repita. Cada
    /// motivo dice lo que el planificador sabe, y nada mas: el HUD no tiene que
    /// adivinar cual de las guardas anulo el plan.
    /// </summary>
    private static TransferBlock? ReasonForNoPlan(
        ConicOrbit? shipOrbit,
        ConicOrbit? targetOrbit,
        double gravitationalParameter,
        double now,
        out double r1,
        out double r2)
    {
        r1 = 0.0;
        r2 = 0.0;

        // Sin orbita actual no hay nada que planificar: es la unica causa en la
        // que "hace falta estar en orbita" dice la verdad.
        if (shipOrbit is null)
        {
            return TransferBlock.ShipNotInOrbit;
        }

        if (targetOrbit is null)
        {
            return TransferBlock.TargetWithoutOrbit;
        }

        if (gravitationalParameter <= 0 || !MathUtil.IsFinite(gravitationalParameter))
        {
            return TransferBlock.UnknownCentralMass;
        }

        r1 = shipOrbit.PositionAt(now).Magnitude;
        r2 = targetOrbit.SemiMajorAxis;

        if (!double.IsFinite(now) || !MathUtil.IsFinite(r1) || r1 <= 0)
        {
            return TransferBlock.UnmeasurableShipOrbit;
        }

        // Un destino hiperbolico no tiene semieje mayor positivo: no hay
        // Hohmann contra el.
        if (!MathUtil.IsFinite(r2) || r2 <= 0)
        {
            return TransferBlock.OpenTargetOrbit;
        }

        // Si los radios coinciden no hay transferencia que hacer. Esta causa no
        // es la falta de orbita, aunque el aviso anterior la nombrara asi.
        if (System.Math.Abs(r2 - r1) < 1.0 && shipOrbit.Direction == targetOrbit.Direction)
        {
            return TransferBlock.SameOrbit;
        }

        return null;
    }

    /// <summary>Diferencia angular entre el destino y la nave en un instante.</summary>
    public static double PhaseAt(ConicOrbit shipOrbit, ConicOrbit targetOrbit, double time)
        => MathUtil.NormalizeAngle(
            targetOrbit.PositionAt(time).AngleRadians - shipOrbit.PositionAt(time).AngleRadians);

    /// <summary>
    /// Busca el proximo instante en el que la diferencia de fase alcanza el
    /// valor pedido. Muestrea y despues afina por biseccion: es barato, determinista
    /// y no depende de que las orbitas sean circulares.
    /// </summary>
    private static double FindNextWindow(
        ConicOrbit shipOrbit,
        ConicOrbit targetOrbit,
        double requiredPhase,
        double now)
    {
        double shipPeriod = shipOrbit.Period;
        double targetPeriod = targetOrbit.Period;

        if (shipPeriod <= 0 || targetPeriod <= 0)
        {
            return double.PositiveInfinity;
        }

        // Dos círculos tienen una diferencia angular lineal. La ventana
        // puede tardar cientos de órbitas cuando sus radios son cercanos;
        // una búsqueda de tres períodos no basta en ese caso.
        if (shipOrbit.Eccentricity <= 1e-12 && targetOrbit.Eccentricity <= 1e-12)
        {
            double phase = MathUtil.AngleDifference(requiredPhase, PhaseAt(shipOrbit, targetOrbit, now));
            if (Math.Abs(phase) <= 1e-12) return now;
            double relativeRate = Math.Tau * (targetOrbit.Direction / targetPeriod - shipOrbit.Direction / shipPeriod);
            if (!MathUtil.IsFinite(relativeRate) || relativeRate == 0) return double.PositiveInfinity;
            double distance = MathUtil.PositiveAngle(relativeRate > 0 ? -phase : phase);
            double result = now + distance / Math.Abs(relativeRate);
            return MathUtil.IsFinite(result) && result >= now ? result : double.PositiveInfinity;
        }

        // Para el caso excéntrico se conserva la búsqueda aproximada y
        // acotada; no se promete una ventana si no se ha encontrado.
        double horizon = 3.0 * System.Math.Max(shipPeriod, targetPeriod);
        double step = System.Math.Max(horizon / 4000.0, 1.0);

        double previous = MathUtil.AngleDifference(PhaseAt(shipOrbit, targetOrbit, now), requiredPhase);
        if (Math.Abs(previous) <= 1e-12) return now;
        double previousTime = now;

        for (double time = now + step; time <= now + horizon; time += step)
        {
            double current = MathUtil.AngleDifference(PhaseAt(shipOrbit, targetOrbit, time), requiredPhase);

            // Solo vale un cambio de signo sin salto: si la diferencia pego un
            // salto de 2*pi es un cruce del limite, no una ventana.
            bool crossed = previous <= 0 && current >= 0 || previous >= 0 && current <= 0;
            if (crossed && System.Math.Abs(current - previous) < System.Math.PI)
            {
                return Bisect(shipOrbit, targetOrbit, requiredPhase, previousTime, time);
            }

            previous = current;
            previousTime = time;
        }

        return double.PositiveInfinity;
    }

    private static double Bisect(
        ConicOrbit shipOrbit,
        ConicOrbit targetOrbit,
        double requiredPhase,
        double low,
        double high)
    {
        double lowValue = MathUtil.AngleDifference(PhaseAt(shipOrbit, targetOrbit, low), requiredPhase);
        bool lowNegative = lowValue <= 0;

        for (int i = 0; i < 60; i++)
        {
            double middle = (low + high) * 0.5;
            double value = MathUtil.AngleDifference(PhaseAt(shipOrbit, targetOrbit, middle), requiredPhase);
            bool negative = value <= 0;

            if (negative == lowNegative)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return (low + high) * 0.5;
    }
}
