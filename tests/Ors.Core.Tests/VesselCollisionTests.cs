using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el choque entre naves de la flota: deteccion en dos fases, impulso
/// inelastico con conservacion del momento y correccion de posicion para que dos
/// naves no queden encimadas, y la guarda que impide resolver un contacto sobre
/// una nave en rieles.
/// </summary>
public class VesselCollisionTests
{
    private const double Radius = 100_000.0;

    private const double Gravity = 9.8;

    /// <summary>Cuerpo unico sin agua ni atmosfera: no hay contacto con el terreno.</summary>
    private static SolarSystem FlatWorld()
    {
        var system = new SolarSystem { Name = "Prueba" };
        system.Add("Suelo", Radius, Gravity);
        system.Seal();
        return system;
    }

    /// <summary>
    /// Simulador en fisica con el centro de masa en la posicion indicada. La
    /// posicion del cuerpo rigido ES el centro de masa, asi que el punto que se
    /// pasa es el que usan la normal y el impulso.
    /// </summary>
    private static FlightSimulator At(SolarSystem system, Vessel vessel, Vec2d position, Vec2d velocity)
        => new(system, vessel, system.Require("Suelo"), new OrbitalState(0, position, velocity));

    private static Vessel SinglePart(string name, string partId)
    {
        var vessel = new Vessel(name);
        vessel.AddPart(PartCatalog.Require(partId), 0, 0);
        return vessel;
    }

    [Fact]
    public void DosNavesSeparadas_NoColisionan()
    {
        var system = FlatWorld();

        var first = At(system, SinglePart("Primera", "capsule_small"), new Vec2d(Radius + 1000, 0), Vec2d.Zero);
        var second = At(system, SinglePart("Segunda", "capsule_small"), new Vec2d(Radius + 1050, 0), Vec2d.Zero);

        Assert.False(VesselCollision.Overlaps(first, second), "50 m de separacion no son un choque");

        var outcome = VesselCollision.Resolve(first, second);

        Assert.False(outcome.Collided);
        Assert.Equal(0.0, outcome.Penetration);
        Assert.Equal(Vec2d.Zero, outcome.Normal);
    }

    [Fact]
    public void NavesQueSeAlejan_NoRecibenImpulso()
    {
        var system = FlatWorld();
        var velocityFirst = new Vec2d(-2, 0);
        var velocitySecond = new Vec2d(2, 0);

        // Superpuestas 1 m, pero alejandose: el contacto existe y el impulso no.
        var first = At(system, SinglePart("Primera", "capsule_small"), new Vec2d(Radius + 1000, 0), velocityFirst);
        var second = At(system, SinglePart("Segunda", "capsule_small"), new Vec2d(Radius + 1001, 0), velocitySecond);

        Assert.True(VesselCollision.Overlaps(first, second), "las capsulas estan encimadas");

        var outcome = VesselCollision.Resolve(first, second);

        Assert.True(outcome.Collided);
        Assert.Equal(1.0, outcome.Penetration, 9);
        Assert.True(Vec2d.Dot(velocitySecond - velocityFirst, outcome.Normal) > 0,
            $"la velocidad relativa sobre la normal tiene que ser positiva: {outcome.Normal}");

        // Se separan: no se aplica impulso y las velocidades quedan intactas.
        Assert.Equal(velocityFirst, first.RigidBody.Velocity);
        Assert.Equal(velocitySecond, second.RigidBody.Velocity);
    }

    [Fact]
    public void DosNavesQueSeCruzan_ConservanElMomentoTotal()
    {
        var system = FlatWorld();

        // Masa 20:1: el tanque grande cargado pesa 80 t y la capsula 4 t.
        var heavy = SinglePart("Pesada", "tank_4x8");
        var light = SinglePart("Liviana", "capsule_small");

        Assert.Equal(20.0, heavy.TotalMass / light.TotalMass, 6);

        var heavyVelocity = new Vec2d(5, 0);
        var lightVelocity = new Vec2d(-5, 0);

        var first = At(system, heavy, new Vec2d(Radius + 1000, 0), heavyVelocity);
        var second = At(system, light, new Vec2d(Radius + 1002, 0), lightVelocity);

        double massFirst = first.RigidBody.Mass;
        double massSecond = second.RigidBody.Mass;
        Vec2d momentumBefore = massFirst * heavyVelocity + massSecond * lightVelocity;

        var outcome = VesselCollision.Resolve(first, second);

        Assert.True(outcome.Collided);
        Assert.True(outcome.Penetration > 0.0);

        Vec2d momentumAfter = massFirst * first.RigidBody.Velocity + massSecond * second.RigidBody.Velocity;

        Assert.Equal(momentumBefore.X, momentumAfter.X, 6);
        Assert.Equal(momentumBefore.Y, momentumAfter.Y, 6);

        // El choque intercambia momento: la pesada frena y la liviana se acelera.
        Assert.True(first.RigidBody.Velocity.X < heavyVelocity.X);
        Assert.True(second.RigidBody.Velocity.X > lightVelocity.X);
    }

    /// <summary>
    /// Un choque de frente disipa: la velocidad relativa sobre la normal del
    /// contacto es menor después que antes, y el momento total se conserva.
    ///
    /// Conservar el momento no alcanza como regla: un choque elástico perfecto
    /// también lo conserva y devolvería la velocidad relativa intacta. Los dos
    /// hechos juntos distinguen el impulso inelástico (restitución 0) de
    /// cualquier rebote.
    /// </summary>
    [Fact]
    public void ChoqueDeFrente_DisipaLaVelocidadRelativaYConservaElMomento()
    {
        var system = FlatWorld();

        // Masa 20:1 y velocidades opuestas: el choque es frontal y el momento
        // total no es cero, así que conservarlo exige que la cuenta sea exacta.
        var heavy = SinglePart("Pesada", "tank_4x8");
        var light = SinglePart("Liviana", "capsule_small");

        var heavyVelocity = new Vec2d(5, 0);
        var lightVelocity = new Vec2d(-5, 0);

        var first = At(system, heavy, new Vec2d(Radius + 1000, 0), heavyVelocity);
        var second = At(system, light, new Vec2d(Radius + 1002, 0), lightVelocity);

        double massFirst = first.RigidBody.Mass;
        double massSecond = second.RigidBody.Mass;
        Vec2d momentumBefore = massFirst * heavyVelocity + massSecond * lightVelocity;

        var outcome = VesselCollision.Resolve(first, second);

        Assert.True(outcome.Collided, "las dos naves se tocan");

        // Velocidad relativa medida sobre la normal del contacto: negativa
        // antes del choque porque las naves se acercan.
        double relativeBefore = Vec2d.Dot(lightVelocity - heavyVelocity, outcome.Normal);
        double relativeAfter = Vec2d.Dot(
            second.RigidBody.Velocity - first.RigidBody.Velocity, outcome.Normal);

        Assert.True(relativeBefore < 0.0, $"antes del choque se acercan: {relativeBefore}");

        double approachBefore = System.Math.Abs(relativeBefore);
        double approachAfter = System.Math.Abs(relativeAfter);

        Assert.True(
            approachAfter < 0.5 * approachBefore,
            $"el choque tiene que disipar: la velocidad relativa pasa de {approachBefore:0.###} m/s " +
            $"a {approachAfter:0.###} m/s; si no baja, el impulso rebota en vez de frenar");

        Vec2d momentumAfter = massFirst * first.RigidBody.Velocity + massSecond * second.RigidBody.Velocity;

        Assert.Equal(momentumBefore.X, momentumAfter.X, 6);
        Assert.Equal(momentumBefore.Y, momentumAfter.Y, 6);
    }

    [Fact]
    public void NavesSuperpuestas_SeSeparanSinQuedarEncimadas()
    {
        var system = FlatWorld();

        // Dos capsulas a 1 m entre centros: 1 m de penetracion sobre 2 m de ancho.
        var first = At(system, SinglePart("Primera", "capsule_small"), new Vec2d(Radius + 1000, 0), Vec2d.Zero);
        var second = At(system, SinglePart("Segunda", "capsule_small"), new Vec2d(Radius + 1001, 0), Vec2d.Zero);

        Assert.True(VesselCollision.Overlaps(first, second));

        var outcome = VesselCollision.Resolve(first, second);

        Assert.True(outcome.Collided);
        Assert.Equal(1.0, outcome.Penetration, 9);
        Assert.False(VesselCollision.Overlaps(first, second),
            "despues de resolver, la correccion de posicion tiene que separarlas");
    }

    [Fact]
    public void UnaNaveEnRieles_NoSeResuelve()
    {
        var system = FlatWorld();

        var first = At(system, SinglePart("Primera", "capsule_small"), new Vec2d(Radius + 200_000, 0), Vec2d.Zero);
        var second = At(system, SinglePart("Segunda", "capsule_small"), new Vec2d(Radius + 250_000, 0), Vec2d.Zero);

        // Poner la segunda nave en rieles con un salto de tiempo acelerado.
        second.SetOrbit(50_000.0);
        second.Warp.SetIndex(second.Warp.MaxPhysicsIndex + 1);
        second.Advance(60.0);

        Assert.Equal(FlightMode.OnRails, second.Mode);

        // Encimarlas: el unico motivo para no resolver es el modo de la segunda.
        first.RigidBody.Position = second.RigidBody.Position;

        Vec2d velocityFirst = first.RigidBody.Velocity;
        Vec2d velocitySecond = second.RigidBody.Velocity;

        Assert.False(VesselCollision.Overlaps(first, second));
        Assert.False(VesselCollision.Resolve(first, second).Collided);

        // Las velocidades quedan intactas: no se toco ningun cuerpo.
        Assert.Equal(velocityFirst, first.RigidBody.Velocity);
        Assert.Equal(velocitySecond, second.RigidBody.Velocity);
    }
}
