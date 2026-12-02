using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;

namespace Ors.Core.World;

/// <summary>
/// Teletransporte de la nave a la superficie o a una orbita circular de un
/// cuerpo del sistema, como el menu de teletransporte dla obra de referencia
/// (planeta, longitud, altura y sentido de giro).
///
/// No propaga nada por su cuenta: arma el estado destino y lo entrega a las
/// piezas que ya resuelven el vuelo. La orbita se construye con
/// <see cref="ConicOrbit.Circular"/> y el estado se escribe con
/// <see cref="FlightSimulator.RestoreState"/>; el cambio de cuerpo central usa
/// <see cref="FlightSimulator.EnterSphereOfInfluence"/>, que es la conversion de
/// coordenadas que ya existe en el simulador.
///
/// La longitud se mide en radianes, en el rango (-pi, pi], igual que el resto de
/// los angulos del nucleo. La altura se mide sobre el radio nominal del cuerpo.
/// </summary>
public static class Teleport
{
    private const double LongitudeLimit = System.Math.PI;

    /// <summary>
    /// Altura de la orbita que deja el salto de orbita (<c>F6</c>), en metros
    /// sobre el radio nominal del cuerpo.
    /// </summary>
    /// <remarks>
    /// El aviso del HUD y la franja de controles nombran esta altura, asi que se
    /// redactan con este numero en vez de repetirlo: cambiar el salto sin cambiar
    /// el texto dejaria al jugador leyendo una altura que ya no es.
    /// </remarks>
    public const double DefaultOrbitAltitude = 100_000.0;

    /// <summary>
    /// Deja la nave apoyada en la superficie del cuerpo, en la longitud
    /// indicada, con velocidad nula y en modo <see cref="FlightMode.Landed"/>.
    /// La superficie es la que reporta el mundo: terreno o mar, lo que quede
    /// mas alto.
    ///
    /// Sobre el mar la nave entra en el agua en <see cref="FlightMode.Splashed"/>,
    /// igual que en cualquier amerizaje: el mar no deja una nave congelada
    /// encima como si fuera suelo firme.
    /// </summary>
    /// <returns>Verdadero si el traslado se aplico; falso con el motivo en <paramref name="reason"/>.</returns>
    public static bool TryTeleportToSurface(
        FlightSimulator sim,
        CelestialBody body,
        double longitude,
        out string reason)
    {
        if (!CanTeleport(sim, body, out reason))
        {
            return false;
        }

        if (!IsLongitudeInRange(longitude))
        {
            reason = "La longitud debe estar entre -π y π radianes.";
            return false;
        }

        double radius = sim.World.SurfaceRadiusAt(body, longitude);
        Vec2d position = Vec2d.FromAngle(longitude, radius);

        // La nave queda con la nariz hacia arriba: el frente de la nave apunta
        // en el sentido de angle + pi/2, asi que la longitud exige ese desfase.
        double angle = MathUtil.NormalizeAngle(longitude - System.Math.PI / 2.0);

        // Donde la superficie es agua la nave ameriza y no se apoya: el modo es
        // el que usa el simulador al tocar el agua (FlightSimulator.cs:633-641),
        // para que el empuje de Arquimedes decida si flota o se hunde. Con
        // Landed y sin ruedas el paso de simulacion no consulta el agua y la
        // nave quedaria congelada sobre el mar.
        FlightMode mode = sim.World.IsWaterAt(body, longitude)
            ? FlightMode.Splashed
            : FlightMode.Landed;

        MoveTo(sim, body, position, Vec2d.Zero, angle, mode);
        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Pone la nave en una orbita circular a la altura indicada sobre el radio
    /// del cuerpo, en sentido progrado o retrogrado. Mantiene la longitud
    /// actual de la nave y deja el simulador en modo fisica, igual que
    /// <see cref="FlightSimulator.SetOrbit"/>.
    /// </summary>
    /// <returns>Verdadero si el traslado se aplico; falso con el motivo en <paramref name="reason"/>.</returns>
    public static bool TryTeleportToOrbit(
        FlightSimulator sim,
        CelestialBody body,
        double altitude,
        bool prograde,
        out string reason)
    {
        if (!CanTeleport(sim, body, out reason))
        {
            return false;
        }

        if (!MathUtil.IsFinite(altitude) || altitude < 0)
        {
            reason = "La altura debe ser un número finito mayor o igual a cero.";
            return false;
        }

        // La nave se coloca sobre su longitud actual: teletransportar a orbita
        // no la hace saltar de posicion angular sin motivo.
        double phase = MathUtil.NormalizeAngle(sim.RigidBody.Position.AngleRadians);
        double clearance = Clearance(sim, body, phase);
        double radius = body.Radius + altitude;

        if (radius <= clearance)
        {
            reason = "La altura deja la órbita por debajo de la superficie: "
                     + $"el mínimo es {(clearance - body.Radius):0} m sobre el radio.";
            return false;
        }

        ConicOrbit orbit = ConicOrbit.Circular(radius, body.Mass, sim.Time, phase);

        Vec2d position = orbit.PositionAt(sim.Time);
        Vec2d velocity = orbit.VelocityAt(sim.Time);

        // Circular genera el sentido progrado (antihorario). El retrogrado es
        // el mismo estado con la velocidad invertida.
        if (!prograde)
        {
            velocity = -velocity;
        }

        double angle = MathUtil.NormalizeAngle(velocity.AngleRadians - System.Math.PI / 2.0);

        MoveTo(sim, body, position, velocity, angle, FlightMode.Physics);
        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Radio minimo en el que una orbita no atraviesa el cuerpo: el mayor entre
    /// la superficie en la longitud elegida y el relieve declarado del cuerpo.
    /// Se toma el relieve maximo y no el de un angulo puntual porque la orbita
    /// recorre todas las longitudes.
    /// </summary>
    private static double Clearance(FlightSimulator sim, CelestialBody body, double phase)
    {
        double surface = sim.World.SurfaceRadiusAt(body, phase);

        // El generador conoce el relieve real del cuerpo; MaxTerrainHeight es el
        // valor declarado, que puede faltar en cuerpos armados a mano.
        double relief = System.Math.Max(
            sim.World.GetTerrain(body).MaxHeight,
            body.SeaLevel ?? 0.0);

        return System.Math.Max(surface, body.Radius + relief);
    }

    /// <summary>
    /// Validaciones comunes: simulador utilizable, nave viva y cuerpo que
    /// pertenece al sistema del simulador.
    /// </summary>
    private static bool CanTeleport(FlightSimulator sim, CelestialBody body, out string reason)
    {
        if (sim is null)
        {
            reason = "No hay simulador de vuelo.";
            return false;
        }

        if (sim.Mode == FlightMode.Destroyed)
        {
            reason = "La nave está destruida.";
            return false;
        }

        if (body is null || !sim.World.Bodies.Contains(body))
        {
            reason = "El cuerpo no pertenece al sistema.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    private static bool IsLongitudeInRange(double longitude)
        => MathUtil.IsFinite(longitude)
           && longitude >= -LongitudeLimit
           && longitude <= LongitudeLimit;

    /// <summary>
    /// Aplica el estado destino. Si el cuerpo central cambia, primero se pasa
    /// por la conversion de coordenadas existente; el estado que deja no se usa
    /// porque <see cref="FlightSimulator.RestoreState"/> escribe el destino real
    /// en el marco del nuevo cuerpo.
    /// </summary>
    private static void MoveTo(
        FlightSimulator sim,
        CelestialBody body,
        Vec2d position,
        Vec2d velocity,
        double angle,
        FlightMode mode)
    {
        if (!ReferenceEquals(sim.CurrentBody, body))
        {
            sim.EnterSphereOfInfluence(body);
        }

        // Indice 0 de timewarp: teletransportar mientras el tiempo corre podria
        // atravesar el cuerpo antes del primer paso.
        sim.RestoreState(sim.Time, position, velocity, angle, mode, 0);
    }
}
