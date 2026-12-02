using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el teletransporte a superficie y a órbita: que la nave quede
/// apoyada en la superficie elegida, que la órbita sea circular a la altura
/// pedida, que el sentido retrógrado invierta la velocidad y que una altura
/// imposible se rechace con un motivo sin tocar el vuelo.
/// </summary>
public class TeleportTests
{
    private const double AlturaDePartida = 50_000.0;

    private static SolarSystem Default => DefaultSolarSystem.Create();

    /// <summary>Nave en vuelo sobre el cuerpo indicado, con el simulador en física.</summary>
    private static FlightSimulator EnVuelo(SolarSystem system, CelestialBody body)
    {
        var position = new Vec2d(body.Radius + AlturaDePartida, 0);
        return new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, position, Vec2d.Zero));
    }

    /// <summary>
    /// Longitud seca ya normalizada al rango que acepta el teletransporte. Se
    /// evita el mar para que "apoyada" signifique suelo firme.
    /// </summary>
    private static double LongitudSeca(SolarSystem system, CelestialBody body)
        => MathUtil.NormalizeAngle(TestVessels.DryAngle(system, body));

    /// <summary>
    /// Longitud con agua, normalizada al rango que acepta el teletransporte. La
    /// busca en la misma rejilla que usa la escena para elegir un punto de mar.
    /// </summary>
    private static double LongitudDeMar(SolarSystem system, CelestialBody body)
    {
        for (int i = 0; i < 720; i++)
        {
            double angle = MathUtil.NormalizeAngle(i * System.Math.Tau / 720.0);

            if (system.IsWaterAt(body, angle))
            {
                return angle;
            }
        }

        throw new System.InvalidOperationException($"{body.CodeName} no tiene mar en ninguna longitud.");
    }

    [Fact]
    public void TeletransportarASuperficie_DejaLaNaveApoyada()
    {
        var system = Default;
        var earth = system.Require("Earth");
        double longitude = LongitudSeca(system, earth);
        var sim = EnVuelo(system, earth);

        Assert.True(Teleport.TryTeleportToSurface(sim, earth, longitude, out string reason), reason);
        Assert.Empty(reason);

        Assert.Same(earth, sim.CurrentBody);
        Assert.Equal(FlightMode.Landed, sim.Mode);
        Assert.Equal(system.SurfaceRadiusAt(earth, longitude), sim.RigidBody.Position.Magnitude, 6);
        Assert.Equal(longitude, MathUtil.NormalizeAngle(sim.RigidBody.Position.AngleRadians), 6);
        Assert.Equal(0.0, sim.Speed, 9);
        Assert.Equal(0.0, sim.Altitude, 6);
    }

    /// <summary>
    /// Sobre el mar la superficie es el agua, no el fondo: la nave queda en el
    /// nivel del mar y el primer paso la pasa a amerizaje. Sin esto, "apoyada"
    /// valdría también para una nave congelada sobre el océano como si fuera
    /// suelo firme.
    /// </summary>
    [Fact]
    public void TeletransportarASuperficie_EnElMar_DejaLaNaveEnElNivelDelMar()
    {
        var system = Default;
        var earth = system.Require("Earth");
        double longitude = LongitudDeMar(system, earth);
        var sim = EnVuelo(system, earth);

        Assert.True(system.IsWaterAt(earth, longitude));
        Assert.True(Teleport.TryTeleportToSurface(sim, earth, longitude, out string reason), reason);
        Assert.Empty(reason);

        Assert.Equal(earth.Radius + earth.SeaLevel!.Value, sim.RigidBody.Position.Magnitude, 6);
        Assert.Equal(0.0, sim.Speed, 9);
        Assert.True(sim.Altitude < 1e-6);

        // Sobre el mar la nave ameriza en el acto: no queda apoyada en el agua
        // como si fuera suelo. Una nave sin ruedas no tiene quien la saque de
        // "Landed", porque el paso de rodadura no consulta el agua.
        Assert.Equal(FlightMode.Splashed, sim.Mode);

        // Y el paso de simulacion la mantiene en el agua.
        sim.AdvancePhysics(0.02);
        Assert.Equal(FlightMode.Splashed, sim.Mode);
    }

    [Fact]
    public void TeletransportarAOrbita_DejaOrbitaCircular()
    {
        var system = Default;
        var earth = system.Require("Earth");
        const double altitude = 100_000.0;
        var sim = EnVuelo(system, earth);

        Assert.True(Teleport.TryTeleportToOrbit(sim, earth, altitude, prograde: true, out string reason), reason);
        Assert.Empty(reason);

        ConicOrbit? orbit = sim.CurrentOrbit;

        Assert.NotNull(orbit);
        Assert.Same(earth, sim.CurrentBody);
        Assert.Equal(FlightMode.Physics, sim.Mode);
        Assert.Equal(0.0, orbit!.Eccentricity, 9);
        Assert.Equal(earth.Radius + altitude, orbit.Periapsis, 3);
        Assert.Equal(earth.Radius + altitude, sim.RigidBody.Position.Magnitude, 3);
        Assert.Equal(altitude, sim.AltitudeAboveSeaLevel, 3);
        Assert.Equal(earth.CircularVelocityAt(earth.Radius + altitude), sim.Speed, 6);
        Assert.Equal(1, orbit.Direction);
    }

    [Fact]
    public void Retrogrado_InvierteElSentido()
    {
        var system = Default;
        var earth = system.Require("Earth");
        const double altitude = 80_000.0;
        var prograde = EnVuelo(system, earth);
        var retrograde = EnVuelo(system, earth);

        Assert.True(Teleport.TryTeleportToOrbit(prograde, earth, altitude, prograde: true, out _));
        Assert.True(Teleport.TryTeleportToOrbit(retrograde, earth, altitude, prograde: false, out _));

        Assert.Equal(1, prograde.CurrentOrbit!.Direction);
        Assert.Equal(-1, retrograde.CurrentOrbit!.Direction);

        // Misma altura y misma rapidez: lo único que cambia es el sentido.
        Assert.Equal(prograde.RigidBody.Position.Magnitude, retrograde.RigidBody.Position.Magnitude, 6);
        Assert.Equal(prograde.Speed, retrograde.Speed, 6);
        Assert.Equal(-prograde.RigidBody.Velocity.X, retrograde.RigidBody.Velocity.X, 6);
        Assert.Equal(-prograde.RigidBody.Velocity.Y, retrograde.RigidBody.Velocity.Y, 6);
    }

    [Fact]
    public void UnaAlturaImposible_SeRechazaConMotivo()
    {
        var system = Default;
        var earth = system.Require("Earth");
        var sim = EnVuelo(system, earth);

        Vec2d position = sim.RigidBody.Position;
        double time = sim.Time;
        FlightMode mode = sim.Mode;

        // Altura negativa: no hay órbita debajo del centro del cuerpo.
        Assert.False(Teleport.TryTeleportToOrbit(sim, earth, -1_000.0, prograde: true, out string reason));
        Assert.NotEmpty(reason);

        // El rechazo no toca el vuelo: mismo tiempo, modo y posición.
        Assert.Equal(mode, sim.Mode);
        Assert.Equal(time, sim.Time, 9);
        Assert.True(sim.RigidBody.Position.IsApproximately(position));

        // Altura positiva pero por debajo del relieve más alto del cuerpo.
        Assert.False(Teleport.TryTeleportToOrbit(sim, earth, 1.0, prograde: true, out reason));
        Assert.NotEmpty(reason);

        // Longitud fuera del rango aceptado.
        Assert.False(Teleport.TryTeleportToSurface(sim, earth, 4.0, out reason));
        Assert.NotEmpty(reason);
    }
}
