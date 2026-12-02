using Ors.Core.Numerics;
using Ors.Core.Orbital;

namespace Ors.Core.Physics;

/// <summary>Fase del piloto de maniobra.</summary>
public enum BurnPhase
{
    /// <summary>Esperando el momento del encendido.</summary>
    Waiting,

    /// <summary>Girando la nave para apuntar en la direccion de la quema.</summary>
    Align,

    /// <summary>Quemando.</summary>
    Burn,

    /// <summary>Maniobra completada.</summary>
    Done,

    /// <summary>No se puede ejecutar: sin motor o sin combustible.</summary>
    Aborted,
}

/// <summary>
/// Ejecuta una maniobra planificada.
///
/// Hace lo que hace un piloto: primero orienta la nave hacia la direccion de la
/// quema, y recien cuando esta alineada enciende el motor. La quema se centra en
/// el instante del nodo -se arranca media duracion antes- porque una quema real
/// no es instantanea.
///
/// El delta-v ejecutado se acumula integrando la aceleracion real de cada paso,
/// no contando segundos: asi el corte es correcto aunque la masa baje y la
/// aceleracion suba mientras se quema.
/// </summary>
public sealed class BurnAutopilot
{
    /// <summary>Error angular por debajo del cual se considera alineada, en radianes.</summary>
    public const double DefaultAlignmentTolerance = 0.01;

    /// <summary>Velocidad de giro del piloto, en radianes por segundo.</summary>
    public const double DefaultTurnRate = 0.35;

    /// <summary>Delta-v que se deja sin quemar para no pasarse del objetivo.</summary>
    public const double CutoffDeltaV = 0.5;

    private readonly ManoeuvreNode _node;
    private readonly double _startTime;
    private readonly double _turnRate;
    private readonly double _alignmentTolerance;
    private readonly double _targetAngle;

    private double _lastTime = double.NaN;

    public BurnAutopilot(
        ManoeuvreNode node,
        double estimatedBurnDuration,
        double turnRate = DefaultTurnRate,
        double alignmentTolerance = DefaultAlignmentTolerance)
    {
        _node = node ?? throw new ArgumentNullException(nameof(node));
        _turnRate = turnRate;
        _alignmentTolerance = alignmentTolerance;

        // Centrar la quema en el instante del nodo.
        _startTime = node.Time - estimatedBurnDuration * 0.5;

        _targetAngle = node.BurnDirection.SqrMagnitude > 1e-12
            ? node.BurnDirection.AngleRadians - System.Math.PI / 2.0
            : 0.0;
    }

    /// <summary>Fase actual.</summary>
    public BurnPhase Phase { get; private set; } = BurnPhase.Waiting;

    /// <summary>Delta-v ya aplicado, en m/s.</summary>
    public double ExecutedDeltaV { get; private set; }

    /// <summary>Delta-v que falta aplicar, en m/s.</summary>
    public double RemainingDeltaV => System.Math.Max(0.0, _node.TotalDeltaV - ExecutedDeltaV);

    /// <summary>Error angular respecto de la direccion de la quema, en radianes.</summary>
    public double AlignmentError { get; private set; }

    /// <summary>Indica si la maniobra termino, bien o mal.</summary>
    public bool IsFinished => Phase is BurnPhase.Done or BurnPhase.Aborted;

    /// <summary>
    /// Avanza un paso del piloto. Debe llamarse antes de <see cref="FlightSimulator.Advance"/>.
    ///
    /// El paso se deduce del tiempo simulado que avanzo el simulador, no del
    /// tiempo real del fotograma: con aceleracion temporal los dos no coinciden
    /// y el delta-v acumulado quedaria mal.
    /// </summary>
    public void Update(FlightSimulator sim)
    {
        double deltaTime = double.IsNaN(_lastTime) ? 0.0 : sim.Time - _lastTime;

        // Si el reloj retrocedio —cargar una partida, por ejemplo— el paso es
        // negativo y cualquier calculo con el da resultados absurdos. Se
        // resincroniza y se espera al proximo paso real.
        if (deltaTime < 0)
        {
            _lastTime = sim.Time;
            sim.Throttle = 0;
            return;
        }

        _lastTime = sim.Time;

        if (IsFinished)
        {
            sim.Throttle = 0;
            return;
        }

        if (!sim.Vessel.HasFuelInActiveStage || sim.Vessel.ActiveThrust <= 0)
        {
            Phase = BurnPhase.Aborted;
            sim.Throttle = 0;
            return;
        }

        if (sim.Time < _startTime)
        {
            Phase = BurnPhase.Waiting;
            sim.Throttle = 0;
            Align(sim, deltaTime);
            return;
        }

        if (RemainingDeltaV <= CutoffDeltaV)
        {
            Phase = BurnPhase.Done;
            sim.Throttle = 0;
            return;
        }

        Align(sim, deltaTime);

        if (AlignmentError > _alignmentTolerance)
        {
            Phase = BurnPhase.Align;
            sim.Throttle = 0;
            return;
        }

        Phase = BurnPhase.Burn;
        sim.Throttle = 1.0;

        // Fuerza en kN sobre masa en toneladas da m/s^2 directamente.
        double acceleration = sim.Vessel.CurrentThrust(sim.Throttle) * MathUtil.G0 / sim.RigidBody.Mass;
        ExecutedDeltaV += acceleration * deltaTime;
    }

    /// <summary>
    /// Indica si hay que forzar tiempo real. Girar y quemar con el tiempo
    /// acelerado no tiene sentido: el piloto no veria lo que pasa.
    /// </summary>
    public bool WantsRealtime => Phase is BurnPhase.Align or BurnPhase.Burn;

    /// <summary>Instante en el que debe empezar la quema.</summary>
    public double StartTime => _startTime;

    /// <summary>Tiempo que falta para que empiece la quema.</summary>
    public double TimeUntilStart(double now) => _startTime - now;

    /// <summary>Cancela la maniobra sin quemar mas.</summary>
    public void Cancel()
    {
        if (!IsFinished)
        {
            Phase = BurnPhase.Aborted;
        }
    }

    /// <summary>
    /// Gira la nave hacia la direccion de la quema respetando una velocidad de
    /// giro maxima. Es una simplificacion: en el juego real se usarian RCS o
    /// vectorizacion, aca se mantiene la actitud y se gira a ritmo fijo.
    /// </summary>
    private void Align(FlightSimulator sim, double deltaTime)
    {
        double error = MathUtil.AngleDifference(sim.RigidBody.Angle, _targetAngle);
        double maxStep = _turnRate * deltaTime;
        double step = System.Math.Clamp(error, -maxStep, maxStep);

        sim.RigidBody.Angle = MathUtil.NormalizeAngle(sim.RigidBody.Angle + step);
        sim.RigidBody.AngularVelocity = 0;

        AlignmentError = System.Math.Abs(MathUtil.AngleDifference(sim.RigidBody.Angle, _targetAngle));
    }

    public override string ToString()
        => $"piloto {(Phase == BurnPhase.Burn ? "quemando" : Phase.ToString())}: " +
           $"{ExecutedDeltaV:0}/{_node.TotalDeltaV:0} m/s";
}
