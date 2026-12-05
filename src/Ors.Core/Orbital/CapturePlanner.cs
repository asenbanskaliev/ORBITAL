using Ors.Core.Numerics;

namespace Ors.Core.Orbital;

/// <summary>
/// Planificación de la captura alrededor de un cuerpo.
///
/// Una transferencia de Hohmann bien apuntada llega justo al centro del destino,
/// así que la nave impacta antes de poder frenar. Capturar de verdad requiere
/// dos maniobras: una pequeña quema al entrar en la esfera de influencia para
/// subir el periapsis a una altura util, y después el frenado en ese periapsis.
/// Es lo que hace una mision real, y es lo que hace esto.
/// </summary>
public static class CapturePlanner
{
    /// <summary>
    /// Quema prograde en el instante actual para subir el periapsis de una
    /// aproximación hiperbolica hasta el radio pedido.
    ///
    /// Se resuelve por biseccion sobre el delta-v: la relacion entre el empuje
    /// y el periapsis resultante no es lineal, y una busqueda de 60 pasos es
    /// exacta a efectos practicos y siempre converge.
    /// Devuelve null si el periapsis ya es suficientemente alto o si hace falta
    /// mas delta-v del permitido.
    /// </summary>
    public static ManoeuvreNode? PlanPeriapsisTargeting(
        ConicOrbit orbit,
        double now,
        double desiredPeriapsis,
        double maxDeltaV = 2_000.0)
    {
        ArgumentNullException.ThrowIfNull(orbit);

        if (!double.IsFinite(now) || !double.IsFinite(desiredPeriapsis) || !double.IsFinite(maxDeltaV)
            || desiredPeriapsis <= 0 || maxDeltaV <= 0)
        {
            return null;
        }

        if (orbit.Periapsis >= desiredPeriapsis)
        {
            return null;
        }

        OrbitalState state = orbit.StateAt(now);
        if (desiredPeriapsis > state.Radius) return null;
        double mu = orbit.GravitationalParameter;

        double low = 0.0;
        double high = maxDeltaV;

        // La quema va en la direccion transversal: es la que cambia el momento
        // angular y por lo tanto el periapsis. Empujar "prograde" en una
        // aproximacion casi radial empujaria hacia el centro y no serviria.
        Vec2d radial = state.Position.Normalized;
        double angularMomentum = Vec2d.Cross(state.Position, state.Velocity);
        Vec2d transverse = radial.Perpendicular * (angularMomentum >= 0 ? 1.0 : -1.0);

        if (PeriapsisAfter(state, transverse, high, mu) < desiredPeriapsis)
        {
            // Ni con el maximo se llega: no hay maniobra posible.
            return null;
        }

        for (int i = 0; i < 60; i++)
        {
            double middle = (low + high) * 0.5;
            if (PeriapsisAfter(state, transverse, middle, mu) < desiredPeriapsis)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        double deltaV = (low + high) * 0.5;
        return ManoeuvreNode.FromVelocityChange(orbit, now, transverse * deltaV);
    }

    /// <summary>
    /// Quema retrograda en el proximo periapsis para cerrar la orbita.
    /// Devuelve null si la orbita ya esta cerrada o si el periapsis ya paso.
    /// </summary>
    public static ManoeuvreNode? PlanCircularization(ConicOrbit orbit, double now)
    {
        ArgumentNullException.ThrowIfNull(orbit);

        if (orbit.IsClosed || !double.IsFinite(now))
        {
            return null;
        }

        // Ya se descarto la orbita cerrada arriba: solo queda el paso por
        // periapsis de una trayectoria abierta.
        double time = orbit.PeriapsisPassageTime;

        if (!MathUtil.IsFinite(time))
        {
            return null;
        }

        // Si el periapsis ya quedo atras en una trayectoria abierta, no hay
        // segunda oportunidad: se aleja para siempre.
        if (time < now - 1.0)
        {
            return null;
        }

        if (time < now)
        {
            time = now;
        }

        double time2 = time;
        var state = orbit.StateAt(time2);
        double circular = KeplerSolver.CircularVelocity(orbit.GravitationalParameter, state.Radius);

        // La velocidad circular es transversal incluso si el encendido
        // llega ligeramente después del periapsis. Restar sólo magnitudes
        // mantendría una componente radial y una órbita excéntrica.
        Vec2d targetVelocity = state.Position.Normalized.Perpendicular * (orbit.Direction * circular);
        return ManoeuvreNode.FromVelocityChange(orbit, time2, targetVelocity - state.Velocity);
    }

    private static double PeriapsisAfter(OrbitalState state, Vec2d direction, double deltaV, double mu)
    {
        var candidate = ConicOrbit.TryCreate(
            state.WithVelocity(state.Velocity + direction * deltaV),
            mu);

        return candidate?.Periapsis ?? 0.0;
    }
}
