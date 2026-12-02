using Ors.Core.Numerics;

namespace Ors.Core.Orbital;

/// <summary>
/// Nodo de maniobra: un cambio de velocidad planificado en un instante y lugar
/// concretos de una orbita, con la orbita resultante ya calculada.
///
/// Es la pieza que convierte "creo que con esto llego a la Luna" en "con 850
/// m/s prograde en el apoapsis llego a esta orbita". El nodo no ejecuta nada:
/// describe la maniobra y deja que el jugador la vuele.
/// </summary>
public sealed class ManoeuvreNode
{
    public ManoeuvreNode(
        ConicOrbit referenceOrbit,
        double time,
        double progradeDeltaV,
        double radialDeltaV)
        : this(
            referenceOrbit,
            time,
            referenceOrbit.StateAt(time).Velocity.Normalized * progradeDeltaV
            + referenceOrbit.StateAt(time).Position.Normalized * radialDeltaV)
    {
    }

    /// <summary>
    /// Crea el nodo a partir de un cambio de velocidad en el marco del mundo.
    /// Es la forma correcta cuando la quema no va ni prograde ni radial: por
    /// ejemplo, apuntar el periapsis de una aproximación casi radial, donde
    /// prograde y radial son casi la misma dirección.
    /// </summary>
    public static ManoeuvreNode FromVelocityChange(
        ConicOrbit referenceOrbit,
        double time,
        Vec2d deltaVelocity)
        => new(referenceOrbit, time, deltaVelocity);

    private ManoeuvreNode(ConicOrbit referenceOrbit, double time, Vec2d deltaVelocity)
    {
        ReferenceOrbit = referenceOrbit ?? throw new ArgumentNullException(nameof(referenceOrbit));
        Time = time;

        OrbitalState state = referenceOrbit.StateAt(time);
        NodeState = state;

        ProgradeDirection = state.Velocity.SqrMagnitude > 1e-12
            ? state.Velocity.Normalized
            : Vec2d.Zero;

        RadialDirection = state.Position.SqrMagnitude > 1e-12
            ? state.Position.Normalized
            : Vec2d.Zero;

        TotalDeltaV = deltaVelocity.Magnitude;
        BurnDirection = deltaVelocity.Normalized;

        // Las componentes que se muestran son las proyecciones reales del
        // vector, no los numeros que se pidieron.
        ProgradeDeltaV = Vec2d.Dot(deltaVelocity, ProgradeDirection);
        RadialDeltaV = Vec2d.Dot(deltaVelocity, RadialDirection);

        ResultingOrbit = ConicOrbit.TryCreate(
            state.WithVelocity(state.Velocity + deltaVelocity),
            referenceOrbit.GravitationalParameter);
    }

    /// <summary>Orbita sobre la que se planifica. No cambia mientras el nodo exista.</summary>
    public ConicOrbit ReferenceOrbit { get; }

    /// <summary>Instante del encendido, en tiempo de mision.</summary>
    public double Time { get; }

    /// <summary>Componente del cambio de velocidad en el sentido del avance, en m/s.</summary>
    public double ProgradeDeltaV { get; }

    /// <summary>Componente del cambio de velocidad hacia afuera del cuerpo, en m/s.</summary>
    public double RadialDeltaV { get; }

    /// <summary>Cambio de velocidad total, en m/s.</summary>
    public double TotalDeltaV { get; }

    /// <summary>Direccion unitaria en la que hay que empujar, en el marco del mundo.</summary>
    public Vec2d BurnDirection { get; }

    /// <summary>Direccion prograde en el punto de encendido.</summary>
    public Vec2d ProgradeDirection { get; }

    /// <summary>Direccion radial en el punto de encendido.</summary>
    public Vec2d RadialDirection { get; }

    /// <summary>Estado de la nave en el instante del encendido, antes de la quema.</summary>
    public OrbitalState NodeState { get; }

    /// <summary>Orbita que resulta de aplicar la maniobra. Nula si el estado no es valido.</summary>
    public ConicOrbit? ResultingOrbit { get; }

    /// <summary>Tiempo que falta para el encendido.</summary>
    public double TimeUntil(double now) => Time - now;

    /// <summary>
    /// Duración de la quema a plena potencia.
    /// Se invierte la ecuacion del cohete en lugar de dividir delta-v por una
    /// aceleracion constante, porque la masa baja mientras se quema y la
    /// aceleracion sube.
    /// </summary>
    public double BurnDuration(double isp, double massFlow, double initialMass)
    {
        if (TotalDeltaV <= 0)
        {
            return 0.0;
        }

        if (massFlow <= 0)
        {
            return double.PositiveInfinity;
        }

        // El combustible lo calcula la regla del nodo; el tiempo es ese
        // combustible dividido por el caudal. Sin motor o sin masa inicial,
        // FuelRequired devuelve infinito y el tiempo tambien.
        return FuelRequired(isp, initialMass) / massFlow;
    }

    /// <summary>Combustible necesario para la maniobra, en toneladas.</summary>
    /// <remarks>Se queda: regla de la maniobra; el HUD de nodos debe avisar si el combustible alcanza.</remarks>
    public double FuelRequired(double isp, double initialMass)
    {
        if (TotalDeltaV <= 0)
        {
            return 0.0;
        }

        if (isp <= 0 || initialMass <= 0)
        {
            return double.PositiveInfinity;
        }

        return initialMass - initialMass / System.Math.Exp(TotalDeltaV / (isp * MathUtil.G0));
    }

    public override string ToString()
        => $"nodo t={Time:0} dv={TotalDeltaV:0} m/s (prograde {ProgradeDeltaV:+0;-0;0}, radial {RadialDeltaV:+0;-0;0})";
}
