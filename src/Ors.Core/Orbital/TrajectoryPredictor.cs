using Ors.Core.Numerics;
using Ors.Core.World;

namespace Ors.Core.Orbital;

/// <summary>Un tramo de trayectoria alrededor de un cuerpo.</summary>
public sealed class PredictedSegment
{
    internal PredictedSegment(CelestialBody body, ConicOrbit orbit, double startTime, double endTime, CelestialBody? nextBody)
    {
        Body = body;
        Orbit = orbit;
        StartTime = startTime;
        EndTime = endTime;
        NextBody = nextBody;
    }

    /// <summary>Cuerpo central del tramo.</summary>
    public CelestialBody Body { get; }

    /// <summary>Conica que describe el tramo.</summary>
    public ConicOrbit Orbit { get; }

    /// <summary>Instante en el que empieza el tramo.</summary>
    public double StartTime { get; }

    /// <summary>Instante en el que termina: cambia de cuerpo o se cierra la orbita.</summary>
    public double EndTime { get; }

    /// <summary>Cuerpo al que se pasa al terminar, o nulo si el tramo se cierra.</summary>
    public CelestialBody? NextBody { get; }

    /// <summary>Duracion del tramo.</summary>
    public double Duration => EndTime - StartTime;

    public override string ToString()
        => $"{Body.CodeName} {Duration / 3600.0:0.0} h -> {NextBody?.CodeName ?? "cierra"}";
}

/// <summary>
/// Predice la trayectoria por tramos, cambiando de cuerpo cuando corresponde.
///
/// El mapa dibuja una sola conica, pero esa conica deja de ser cierta en cuanto
/// la nave cambia de esfera de influencia. Esto devuelve los tramos encadenados
/// para que el mapa pueda mostrar la verdad: salir de la Tierra, costear por el
/// Sol, entrar en la Luna.
/// </summary>
public static class TrajectoryPredictor
{
    /// <summary>Cuantos tramos como maximo se predicen.</summary>
    public const int DefaultMaxSegments = 3;

    private const int Samples = 2_000;

    /// <summary>Horizonte de busqueda para orbitas abiertas, en segundos.</summary>
    private const double OpenHorizon = 1.0e7;

    /// <summary>
    /// Predice los tramos siguientes. El primero es la orbita actual; cada uno
    /// siguiente empieza donde el anterior cambia de cuerpo.
    /// </summary>
    public static IReadOnlyList<PredictedSegment> Predict(
        SolarSystem system,
        CelestialBody body,
        OrbitalState state,
        int maxSegments = DefaultMaxSegments)
    {
        ArgumentNullException.ThrowIfNull(system);
        ArgumentNullException.ThrowIfNull(body);

        var segments = new List<PredictedSegment>();

        CelestialBody currentBody = body;
        OrbitalState current = state;

        for (int index = 0; index < System.Math.Max(1, maxSegments); index++)
        {
            ConicOrbit? orbit = ConicOrbit.TryCreate(current, currentBody.Mass);
            if (orbit is null)
            {
                break;
            }

            double horizon = orbit.IsClosed ? orbit.Period : OpenHorizon;
            (double Time, CelestialBody? Body) change = FindNextChange(system, currentBody, orbit, current.Time, horizon);

            bool changes = !double.IsNaN(change.Time) && change.Body is not null && change.Body != currentBody;
            double endTime = changes ? change.Time : current.Time + horizon;

            segments.Add(new PredictedSegment(currentBody, orbit, current.Time, endTime, changes ? change.Body : null));

            if (!changes || change.Body is null)
            {
                break;
            }

            // Estado absoluto en el instante del cambio y paso al cuerpo nuevo.
            OrbitalState exitState = orbit.StateAt(change.Time);
            Vec2d absolutePosition = currentBody.SolarSystemPosition(change.Time) + exitState.Position;
            Vec2d absoluteVelocity = currentBody.SolarSystemVelocity(change.Time) + exitState.Velocity;

            currentBody = change.Body;
            current = new OrbitalState(
                change.Time,
                absolutePosition - currentBody.SolarSystemPosition(change.Time),
                absoluteVelocity - currentBody.SolarSystemVelocity(change.Time));
        }

        return segments;
    }

    /// <summary>
    /// Primer cambio de cuerpo: por salida de la esfera actual o por entrada en
    /// la de un hijo. Devuelve tambien el cuerpo destino, porque deducirlo
    /// despues desde el borde de la esfera es ambiguo.
    /// </summary>
    private static (double Time, CelestialBody? Body) FindNextChange(
        SolarSystem system,
        CelestialBody body,
        ConicOrbit orbit,
        double from,
        double horizon)
    {
        (double Time, CelestialBody? Body) best = (double.NaN, null);

        double exit = FindExitTime(body, orbit, from, horizon);
        if (!double.IsNaN(exit))
        {
            Vec2d absolute = body.SolarSystemPosition(exit) + orbit.PositionAt(exit);
            CelestialBody? next = system.GetBodyAt(absolute, exit);

            if (next is not null && next != body)
            {
                best = (exit, next);
            }
        }

        foreach (CelestialBody child in system.Bodies)
        {
            if (child.Parent != body || child.SphereOfInfluence <= 0)
            {
                continue;
            }

            double childHorizon = double.IsNaN(best.Time) ? horizon : Math.Min(horizon, best.Time - from);
            double entry = FindEntryTime(system, body, orbit, child, from, childHorizon);
            if (double.IsNaN(entry))
            {
                continue;
            }

            if (double.IsNaN(best.Time) || entry < best.Time)
            {
                best = (entry, child);
            }
        }

        return best;
    }

    /// <summary>Instante en el que la nave cruza hacia afuera la esfera del cuerpo.</summary>
    private static double FindExitTime(CelestialBody body, ConicOrbit orbit, double from, double horizon)
    {
        double step = horizon / Samples;
        double previous = from;
        double limit = body.SphereOfInfluence;

        for (int i = 1; i <= Samples; i++)
        {
            double time = from + step * i;

            if (orbit.PositionAt(time).Magnitude > limit)
            {
                return BisectOn(body, orbit, previous, time, t => orbit.PositionAt(t).Magnitude > limit);
            }

            previous = time;
        }

        return double.NaN;
    }

    /// <summary>
    /// Busca hasta el final de la órbita o el horizonte de escape. Se evita
    /// recortar un viaje interplanetario por la distancia y velocidad actuales:
    /// la nave y el destino pueden tardar media órbita en encontrarse.
    /// </summary>
    private static double FindEntryTime(
        SolarSystem system,
        CelestialBody body,
        ConicOrbit orbit,
        CelestialBody child,
        double from,
        double horizon)
    {
        _ = system;
        if (!(horizon > 0) || !MathUtil.IsFinite(horizon) || child.Orbit is not { } target)
            return double.NaN;

        double limit = child.SphereOfInfluence * CelestialBody.SphereOfInfluenceEntryMargin;
        if (!(limit > 0) || !MathUtil.IsFinite(limit)) return double.NaN;

        // Si las bandas radiales nunca se tocan, ningún ángulo puede crear
        // un encuentro. Evita recorrer cada planeta en una órbita baja.
        if (orbit.Periapsis > target.Apoapsis + limit
            || target.Periapsis > orbit.Apoapsis + limit)
            return double.NaN;

        // Cota de velocidad en periapsis para cada cónica. Su suma acota
        // cuánto puede reducirse la distancia relativa en cualquier intervalo.
        static double MaxSpeed(ConicOrbit o)
            => Math.Sqrt(o.GravitationalParameter * (1 + o.Eccentricity) / o.Periapsis);
        double speed = MaxSpeed(orbit) + MaxSpeed(target);
        if (!(speed > 0) || !MathUtil.IsFinite(speed)) return double.NaN;

        double Distance(double t)
            => (body.SolarSystemPosition(t) + orbit.PositionAt(t) - child.SolarSystemPosition(t)).Magnitude;
        bool Inside(double t) => Distance(t) < limit;

        double end = from + horizon;
        double previous = from;
        double distance = Distance(previous);
        // Lejos de la esfera no hacen falta pasos pequeños. Cerca se acorta
        // el intervalo; el mínimo permite cruzar el borde sin aproximarse
        // asintóticamente. Los encuentros rasantes siguen siendo aproximados.
        double maxStep = horizon / 400;
        double minStep = Math.Min(maxStep, limit / (16 * speed));
        for (int i = 0; i < 16000 && previous < end; i++)
        {
            if (!MathUtil.IsFinite(distance)) return double.NaN;
            double safeStep = Math.Max(minStep, .8 * (distance - limit) / speed);
            double time = Math.Min(end, previous + Math.Min(maxStep, safeStep));
            if (!(time > previous)) return double.NaN;
            distance = Distance(time);
            if (distance < limit)
                return BisectOn(body, orbit, previous, time, Inside);
            previous = time;
        }
        return double.NaN;
    }

    private static double BisectOn(
        CelestialBody body,
        ConicOrbit orbit,
        double low,
        double high,
        Func<double, bool> predicate)
    {
        _ = body;
        _ = orbit;

        for (int i = 0; i < 40; i++)
        {
            double middle = (low + high) * 0.5;

            if (predicate(middle))
            {
                high = middle;
            }
            else
            {
                low = middle;
            }
        }

        return (low + high) * 0.5;
    }


}
