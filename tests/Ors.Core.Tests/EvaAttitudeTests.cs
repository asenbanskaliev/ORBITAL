using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el control de actitud del EVA: el eje pedido gira al tripulante, el
/// giro sale de la misma mochila que el empuje, sin propulsión no gira y el giro
/// tiene tope. El giro no debe tocar la traslación.
/// </summary>
public class EvaAttitudeTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Cuerpo único sin agua: el contacto es siempre terreno.</summary>
    private static SolarSystem FlatWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Suelo", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Deja la nave apoyada en el suelo. La actitud se alinea con la vertical
    /// radial, igual que en las pruebas de integridad: la nave cae sobre su base.
    /// </summary>
    private static FlightSimulator LandedShip(Vessel vessel)
    {
        var system = FlatWorld();
        var body = system.Require("Suelo");
        double surface = system.SurfaceRadiusAt(body, 0.0);

        var simulator = new FlightSimulator(
            system,
            vessel,
            body,
            new OrbitalState(0, new Vec2d(surface + 0.5, 0), Vec2d.Zero));

        simulator.RigidBody.Angle = -System.Math.PI / 2;
        simulator.AdvancePhysics(5.0);

        Assert.Equal(FlightMode.Landed, simulator.Mode);
        return simulator;
    }

    /// <summary>
    /// Nave apoyada con un tripulante enrolado y todavía adentro, con la
    /// propulsión indicada cargada en la mochila.
    /// </summary>
    private static (FlightSimulator Simulator, CrewMember Member) LandedWithCrew(
        double propellant = CrewMember.DefaultPropellant)
    {
        var vessel = TestVessels.SingleStage();
        var simulator = LandedShip(vessel);
        var member = new CrewMember("Ana", propellant: propellant);
        CrewRoster.Of(vessel).Add(member);
        return (simulator, member);
    }

    [Fact]
    public void SinPropelente_ElTripulanteNoGira()
    {
        // La mochila arranca con menos de un segundo de giro: una unidad a razón
        // de tres por segundo. El par aplicado es la fracción que se consume.
        var (simulator, member) = LandedWithCrew(propellant: 1.0);
        Assert.True(EvaRules.Exit(simulator, member));

        Assert.Equal(1.0, EvaRules.Torque(member, 1.0, 1.0), 9);
        Assert.False(member.HasPropellant, "el giro vació la mochila");

        double spun = member.AngularVelocity;
        Assert.True(spun > 0.0, $"el giro dejó velocidad angular: {spun}");

        // Agotada la mochila no hay par: se informa el motivo y no se suma nada.
        Assert.Equal(0.0, EvaRules.Torque(member, 1.0, 1.0, out string reason));
        Assert.Contains("propulsión", reason);
        Assert.Equal(spun, member.AngularVelocity, 12);

        // El giro residual se amortigua hasta detenerse: diez segundos sin par
        // dejan el cuerpo prácticamente quieto.
        EvaRules.Advance(member, simulator, 10.0);
        Assert.True(
            System.Math.Abs(member.AngularVelocity) < spun * 0.01,
            $"el giro sin propelente se detiene: {member.AngularVelocity}");
    }

    [Fact]
    public void ConPropelente_GiraEnElSentidoPedido()
    {
        var (simulator, member) = LandedWithCrew();
        Assert.True(EvaRules.Exit(simulator, member));

        double consumed = EvaRules.Torque(member, 1.0, 1.0, out string reason);
        Assert.Equal(string.Empty, reason);
        Assert.Equal(EvaRules.TorquePropellantBurnRate, consumed, 9);
        Assert.Equal(EvaRules.AngularAcceleration, member.AngularVelocity, 9);

        // El par no integra el giro: sólo cambia la velocidad angular, igual que
        // el empuje no mueve la posición.
        Assert.Equal(0.0, member.Angle, 9);

        EvaRules.Advance(member, simulator, 0.5);
        Assert.True(member.Angle > 0.0, $"el eje pedido gira en positivo: {member.Angle}");

        // El eje opuesto gira al revés.
        var (oppositeSimulator, opposite) = LandedWithCrew();
        Assert.True(EvaRules.Exit(oppositeSimulator, opposite));
        Assert.Equal(EvaRules.TorquePropellantBurnRate, EvaRules.Torque(opposite, -1.0, 1.0), 9);
        Assert.True(opposite.AngularVelocity < 0.0,
            $"el eje negativo deja velocidad angular negativa: {opposite.AngularVelocity}");

        EvaRules.Advance(opposite, oppositeSimulator, 0.5);
        Assert.True(opposite.Angle < 0.0, $"el eje opuesto gira en negativo: {opposite.Angle}");

        // El giro no es infinito: por más que se insista, la velocidad angular
        // queda recortada en el tope.
        for (int step = 0; step < 20; step++)
        {
            EvaRules.Torque(member, 1.0, 0.25);
        }

        // El tope se afirma con el número escrito a mano: contrastarlo contra
        // MaxAngularVelocity deja verde cualquier cambio de esa constante,
        // porque el valor viaja en los dos lados de la comparación. La segunda
        // aserción sólo dice que el recorte aplicado es el declarado.
        Assert.Equal(2.0, member.AngularVelocity, 9);
        Assert.Equal(EvaRules.MaxAngularVelocity, member.AngularVelocity, 9);

        // El recorte es simétrico: el mismo tope vale para el giro negativo.
        for (int step = 0; step < 20; step++)
        {
            EvaRules.Torque(opposite, -1.0, 0.25);
        }

        Assert.Equal(-2.0, opposite.AngularVelocity, 9);
        Assert.Equal(-EvaRules.MaxAngularVelocity, opposite.AngularVelocity, 9);
    }

    [Fact]
    public void ElGiroConsumeMochila()
    {
        var (simulator, member) = LandedWithCrew();
        Assert.True(EvaRules.Exit(simulator, member));
        double full = member.Propellant;

        double consumed = EvaRules.Torque(member, 1.0, 1.0);
        Assert.Equal(EvaRules.TorquePropellantBurnRate, consumed, 9);
        Assert.Equal(full - EvaRules.TorquePropellantBurnRate, member.Propellant, 9);

        // El giro y el empuje salen del mismo tanque: el segundo gasta encima.
        Assert.Equal(EvaRules.PropellantBurnRate, EvaRules.Thrust(member, Vec2d.Up, 1.0), 9);
        Assert.Equal(
            full - EvaRules.TorquePropellantBurnRate - EvaRules.PropellantBurnRate,
            member.Propellant,
            9);

        // Sin propulsión para todo el paso, el par se aplica en la misma
        // proporción que lo consumido: no hay giro gratis por las últimas gotas.
        var (shortSimulator, shortMember) = LandedWithCrew(propellant: 1.5);
        Assert.True(EvaRules.Exit(shortSimulator, shortMember));

        Assert.Equal(1.5, EvaRules.Torque(shortMember, 1.0, 1.0), 9);
        Assert.Equal(0.0, shortMember.Propellant, 9);
        Assert.False(shortMember.HasPropellant);
        Assert.Equal(
            EvaRules.AngularAcceleration * (1.5 / EvaRules.TorquePropellantBurnRate),
            shortMember.AngularVelocity,
            9);
    }

    [Fact]
    public void ElGiroNoAlteraLaTraslacion()
    {
        // Dos tripulantes idénticos en dos naves idénticas: uno sólo empuja y el
        // otro empuja y gira. Sólo puede haber uno afuera por nave.
        var (simulator, pushing) = LandedWithCrew();
        var (turningSimulator, turning) = LandedWithCrew();
        Assert.True(EvaRules.Exit(simulator, pushing));
        Assert.True(EvaRules.Exit(turningSimulator, turning));

        EvaRules.Thrust(pushing, Vec2d.Right, 0.5);
        EvaRules.Thrust(turning, Vec2d.Right, 0.5);
        EvaRules.Torque(turning, 1.0, 0.5);

        Assert.True(turning.AngularVelocity > 0.0, "el tripulante que gira sí gira");
        Assert.Equal(pushing.Velocity.X, turning.Velocity.X, 9);
        Assert.Equal(pushing.Velocity.Y, turning.Velocity.Y, 9);

        // Y en el paso siguiente la posición lineal también coincide: el giro no
        // se filtra a la caída.
        EvaRules.Advance(pushing, simulator, 0.2);
        EvaRules.Advance(turning, turningSimulator, 0.2);

        Assert.True(pushing.Position.IsApproximately(turning.Position),
            $"girar no cambia la posición: {turning.Position} contra {pushing.Position}");
        Assert.NotEqual(pushing.Angle, turning.Angle);
    }
}
