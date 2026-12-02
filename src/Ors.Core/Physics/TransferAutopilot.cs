using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.World;

namespace Ors.Core.Physics;

/// <summary>Fase de una transferencia automatica.</summary>
public enum TransferPhase
{
    /// <summary>Esperando la ventana de salida.</summary>
    WaitWindow,

    /// <summary>Quemando la salida.</summary>
    Departure,

    /// <summary>Costeando hacia el destino.</summary>
    Coast,

    /// <summary>Subiendo el periapsis para no impactar.</summary>
    Targeting,

    /// <summary>Frenando en el periapsis para quedar en orbita.</summary>
    Capture,

    /// <summary>Llegada completada en orbita cerrada.</summary>
    Done,

    /// <summary>No se pudo completar.</summary>
    Aborted,
}

/// <summary>
/// Ejecuta una transferencia completa: espera la ventana, quema la salida,
/// costea, apunta el periapsis del destino y frena para quedar en orbita.
///
/// La parte que no es obvia es la captura. Una transferencia bien apuntada llega
/// al centro del destino, asi que la nave impactaria antes de poder frenar. Por
/// eso primero se sube el periapsis con una quema transversal y recien despues
/// se frena ahi.
/// </summary>
public sealed class TransferAutopilot
{
    /// <summary>Altitud de captura por defecto sobre la superficie del destino.</summary>
    public const double DefaultCaptureAltitude = 200_000.0;

    private readonly TransferPlan _plan;
    private readonly CelestialBody _target;
    private readonly double _captureAltitude;
    private readonly double _deadline;

    private BurnAutopilot? _burn;

    public TransferAutopilot(
        TransferPlan plan,
        ConicOrbit shipOrbit,
        Vessel vessel,
        CelestialBody target,
        double captureAltitude = DefaultCaptureAltitude)
    {
        _plan = plan ?? throw new ArgumentNullException(nameof(plan));
        _target = target ?? throw new ArgumentNullException(nameof(target));
        _captureAltitude = captureAltitude;

        // Holgura generosa: si en tres veces el tiempo previsto no llego, algo
        // salio mal y conviene abortar en vez de esperar para siempre.
        _deadline = plan.NextWindowTime + plan.TransferTime * 3.0 + 3_600.0;

        var departureNode = new ManoeuvreNode(shipOrbit, plan.NextWindowTime, plan.DepartureDeltaV, 0);
        _burn = StartBurn(departureNode, vessel);

        Phase = _burn is null ? TransferPhase.Aborted : TransferPhase.WaitWindow;
    }

    /// <summary>Fase actual.</summary>
    public TransferPhase Phase { get; private set; }

    /// <summary>Indica si la transferencia termino, bien o mal.</summary>
    public bool IsFinished => Phase is TransferPhase.Done or TransferPhase.Aborted;

    /// <summary>Hay que forzar tiempo real cuando alguna quema lo pide.</summary>
    public bool WantsRealtime => _burn?.WantsRealtime ?? false;

    /// <summary>Instante al que conviene acelerar, si se esta esperando.</summary>
    public double? WarpTargetTime
        => _burn is { Phase: BurnPhase.Waiting } burn ? burn.StartTime : null;

    /// <summary>Destino de la transferencia.</summary>
    public CelestialBody Target => _target;

    /// <summary>
    /// Avanza un paso. Debe llamarse antes de <see cref="FlightSimulator.Advance"/>.
    /// </summary>
    public void Update(FlightSimulator sim)
    {
        if (IsFinished)
        {
            return;
        }

        switch (Phase)
        {
            case TransferPhase.WaitWindow:
            case TransferPhase.Departure:
                UpdateBurn(sim, onDone: () => Phase = TransferPhase.Coast);
                return;

            case TransferPhase.Coast:
                if (sim.CurrentBody == _target)
                {
                    BeginCapture(sim);
                    return;
                }

                if (sim.Time > _deadline)
                {
                    Phase = TransferPhase.Aborted;
                }

                return;

            case TransferPhase.Targeting:
                UpdateBurn(sim, onDone: () => BeginCircularization(sim));
                return;

            case TransferPhase.Capture:
                UpdateBurn(sim, onDone: () => VerifyCapture(sim));
                return;
        }
    }

    /// <summary>
    /// Escalon de aceleracion sugerido para el momento actual.
    /// Durante una quema pide tiempo real; esperando una quema acelera justo
    /// hasta ella; y costeando acelera lo maximo sin saltarse la llegada.
    /// </summary>
    /// <param name="sim">Simulador.</param>
    /// <param name="frameSeconds">Duracion del fotograma real, para no pasarse.</param>
    public int SuggestedWarpIndex(FlightSimulator sim, double frameSeconds)
    {
        if (WantsRealtime)
        {
            return 0;
        }

        if (WarpTargetTime is double target)
        {
            return sim.Warp.IndexThatDoesNotOvershoot(target - sim.Time, frameSeconds * 5.0);
        }

        // Costeando: el cruce de una esfera de influencia dura miles de
        // segundos, asi que conviene no avanzar mas de un par de cientos por
        // fotograma o la nave se salta la llegada.
        const double maxCoastStep = 200.0;

        for (int index = sim.Warp.MaxIndex; index > 0; index--)
        {
            if (sim.Warp.SpeedAt(index) * frameSeconds <= maxCoastStep)
            {
                return index;
            }
        }

        return 0;
    }

    private void UpdateBurn(FlightSimulator sim, Action onDone)
    {
        if (_burn is null)
        {
            Phase = TransferPhase.Aborted;
            return;
        }

        _burn.Update(sim);

        if (_burn.Phase == BurnPhase.Aborted)
        {
            Phase = TransferPhase.Aborted;
            return;
        }

        if (_burn.Phase != BurnPhase.Done)
        {
            // Reflejar espera o quema en la fase publica.
            if (Phase is TransferPhase.WaitWindow or TransferPhase.Departure)
            {
                Phase = _burn.Phase == BurnPhase.Waiting ? TransferPhase.WaitWindow : TransferPhase.Departure;
            }

            return;
        }

        onDone();
    }

    /// <summary>Al entrar en la esfera del destino: apuntar y capturar.</summary>
    private void BeginCapture(FlightSimulator sim)
    {
        ConicOrbit? orbit = sim.CurrentOrbit;

        if (orbit is null)
        {
            Phase = TransferPhase.Aborted;
            return;
        }

        if (orbit.IsClosed)
        {
            Phase = TransferPhase.Done;
            return;
        }

        ManoeuvreNode? targeting = CapturePlanner.PlanPeriapsisTargeting(
            orbit,
            sim.Time,
            _target.Radius + _captureAltitude);

        if (targeting is not null)
        {
            BurnAutopilot? burn = StartBurn(targeting, sim.Vessel);
            if (burn is null)
            {
                Phase = TransferPhase.Aborted;
                return;
            }

            _burn = burn;
            Phase = TransferPhase.Targeting;
            return;
        }

        BeginCircularization(sim);
    }

    /// <summary>Frenar en el periapsis para cerrar la orbita.</summary>
    private void BeginCircularization(FlightSimulator sim)
    {
        ConicOrbit? orbit = sim.CurrentOrbit;

        if (orbit is null)
        {
            Phase = TransferPhase.Aborted;
            return;
        }

        if (orbit.IsClosed)
        {
            Phase = TransferPhase.Done;
            return;
        }

        ManoeuvreNode? capture = CapturePlanner.PlanCircularization(orbit, sim.Time);
        if (capture is null)
        {
            Phase = TransferPhase.Aborted;
            return;
        }

        BurnAutopilot? burn = StartBurn(capture, sim.Vessel);
        if (burn is null)
        {
            Phase = TransferPhase.Aborted;
            return;
        }

        _burn = burn;
        Phase = TransferPhase.Capture;
    }

    private void VerifyCapture(FlightSimulator sim)
    {
        Phase = sim.CurrentOrbit?.IsClosed == true ? TransferPhase.Done : TransferPhase.Aborted;
    }

    private static BurnAutopilot? StartBurn(ManoeuvreNode node, Vessel vessel)
    {
        double duration = node.BurnDuration(vessel.EffectiveIsp, vessel.MassFlow, vessel.TotalMass);

        if (!MathUtil.IsFinite(duration))
        {
            return null;
        }

        return new BurnAutopilot(node, duration);
    }

    public override string ToString()
        => $"transferencia a {_target.CodeName}: {Phase} ({_plan.TotalDeltaV:0} m/s previstos)";
}
