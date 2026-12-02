using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la mochila propulsora del EVA: el empuje acelera en la dirección
/// pedida, la propulsión es finita y se rellena al volver a la nave.
/// </summary>
public class EvaBackpackTests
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
    private static (FlightSimulator Simulator, Vessel Vessel, CrewMember Member) LandedWithCrew(
        double propellant = CrewMember.DefaultPropellant)
    {
        var vessel = TestVessels.SingleStage();
        var simulator = LandedShip(vessel);
        var member = new CrewMember("Ana", propellant: propellant);
        CrewRoster.Of(vessel).Add(member);
        return (simulator, vessel, member);
    }

    /// <summary>Posición de la escotilla en el mundo, con el chequeo incorporado.</summary>
    private static Vec2d Hatch(FlightSimulator simulator)
    {
        Assert.True(EvaRules.TryGetHatchPosition(simulator, out Vec2d hatch),
            "la nave de prueba tiene que tener una escotilla con tripulación");
        return hatch;
    }

    [Fact]
    public void SinPropulsion_ElTripulanteNoSeMuevePorSiSolo()
    {
        var (simulator, _, member) = LandedWithCrew(propellant: 0.0);
        Assert.True(EvaRules.Exit(simulator, member));

        Assert.False(member.HasPropellant);
        Assert.Equal(0.0, member.Propellant, 9);

        // Pedir empuje sin propulsión no acelera y se informa el motivo.
        double consumed = EvaRules.Thrust(member, Vec2d.Right, 1.0, out string reason);
        Assert.Equal(0.0, consumed);
        Assert.Contains("propulsión", reason);
        Assert.True(member.Velocity == Vec2d.Zero,
            $"sin empuje la velocidad no cambia: {member.Velocity}");

        // Y el paso de simulación sólo deja actuar a la gravedad: no aparece
        // impulso hacia arriba ni desplazamiento lateral propio.
        EvaRules.Advance(member, simulator, 1.0);
        Assert.Equal(0.0, member.Velocity.Y, 9);
        Assert.True(member.Velocity.X <= 0.0,
            $"la gravedad tira hacia el centro: {member.Velocity}");
    }

    [Fact]
    public void ConPropulsion_AceleraEnLaDireccionPedida()
    {
        var (simulator, _, member) = LandedWithCrew();
        Assert.True(EvaRules.Exit(simulator, member));
        Assert.True(member.HasPropellant);

        Vec2d start = member.Position;
        double propellantBefore = member.Propellant;

        // La dirección se normaliza: pedir (0, 5) empuja hacia arriba con la
        // misma aceleración que pedir (0, 1).
        double consumed = EvaRules.Thrust(member, new Vec2d(0.0, 5.0), 1.0, out string reason);
        Assert.Equal(string.Empty, reason);

        Assert.Equal(EvaRules.PropellantBurnRate, consumed, 9);
        Assert.Equal(propellantBefore - EvaRules.PropellantBurnRate, member.Propellant, 9);
        Assert.Equal(0.0, member.Velocity.X, 9);
        Assert.Equal(EvaRules.ThrustAcceleration, member.Velocity.Y, 9);

        // El empuje no integra el movimiento: sólo cambia la velocidad.
        Assert.True(member.Position == start,
            $"el empuje no mueve la posición: {member.Position}");
    }

    [Fact]
    public void LaPropulsionSeAgota_YDejaDeEmpujar()
    {
        // La mochila arranca con menos de un segundo de empuje: dos unidades a
        // razón de cinco por segundo.
        var (simulator, _, member) = LandedWithCrew(propellant: 2.0);
        Assert.True(EvaRules.Exit(simulator, member));

        double consumed = EvaRules.Thrust(member, Vec2d.Right, 1.0, out _);
        Assert.Equal(2.0, consumed, 9);
        Assert.Equal(0.0, member.Propellant, 9);
        Assert.False(member.HasPropellant);

        // El empuje aplicado es proporcional a la propulsión disponible: dos
        // quintos del empuje de un paso completo.
        double expected = EvaRules.ThrustAcceleration * (2.0 / EvaRules.PropellantBurnRate);
        Assert.Equal(expected, member.Velocity.X, 9);

        Vec2d afterBurn = member.Velocity;
        Assert.Equal(0.0, EvaRules.Thrust(member, Vec2d.Right, 1.0, out string empty));
        Assert.Contains("propulsión", empty);
        Assert.True(member.Velocity == afterBurn,
            $"agotada la mochila no acelera: {member.Velocity}");
    }

    [Fact]
    public void AlVolverALaNave_SeRellenaLaMochila()
    {
        var (simulator, _, member) = LandedWithCrew();
        Assert.True(EvaRules.Exit(simulator, member));
        Assert.Equal(member.MaxPropellant, member.Propellant, 9);

        EvaRules.Thrust(member, Vec2d.Up, 4.0);
        Assert.True(member.Propellant < member.MaxPropellant, "el empuje gastó propulsión");

        // El repostaje explícito rellena la mochila sin volver a entrar.
        EvaRules.Refuel(member);
        Assert.Equal(member.MaxPropellant, member.Propellant, 9);

        EvaRules.Thrust(member, Vec2d.Up, 3.0);
        Assert.True(member.Propellant < member.MaxPropellant, "el segundo empuje gastó propulsión");

        // Volver a la nave rellena la mochila: el combustible lo pone la nave.
        member.MoveOnEva(Hatch(simulator), Vec2d.Zero);
        Assert.True(EvaRules.Return(simulator, member));

        Assert.Equal(CrewState.Inside, member.State);
        Assert.Equal(member.MaxPropellant, member.Propellant, 9);
        Assert.True(member.HasPropellant);
    }
}
