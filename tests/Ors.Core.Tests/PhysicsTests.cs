using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.World;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el integrador de cuerpo rigido, el modelo de arrastre y la escalera
/// de aceleracion temporal.
/// </summary>
public class PhysicsTests
{
    [Fact]
    public void EulerSemiImplicito_UsaLaVelocidadNuevaParaLaPosicion()
    {
        var body = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, 1.0, 1.0);

        body.Step(0.5, new Vec2d(0, -9.8));

        // v = g*dt = -4.9 y la posicion avanza con esa velocidad: -2.45.
        Assert.Equal(-4.9, body.Velocity.Y, 9);
        Assert.Equal(-2.45, body.Position.Y, 9);
    }

    [Fact]
    public void FuerzaEnElCentroDeMasa_NoGeneraGiro()
    {
        var body = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, 1.0, 10.0);

        body.AddForce(new Vec2d(0, 100));
        body.Step(0.1, Vec2d.Zero);

        Assert.Equal(0.0, body.AngularVelocity, 12);
    }

    [Fact]
    public void FuerzaDescentrada_GeneraTorqueConSignoCorrecto()
    {
        var body = new RigidBody2D(Vec2d.Zero, Vec2d.Zero, 1.0, 10.0);

        // Fuerza hacia +X aplicada por encima del centro de masa: gira horario.
        body.AddForceAtPosition(new Vec2d(100, 0), new Vec2d(0, 2));

        Assert.True(body.AccumulatedTorque < 0, $"torque={body.AccumulatedTorque}");
    }

    [Fact]
    public void VelocidadDeUnPunto_IncluyeLaRotacion()
    {
        var body = new RigidBody2D(Vec2d.Zero, new Vec2d(10, 0), 1.0, 1.0)
        {
            AngularVelocity = 2.0,
        };

        var velocity = body.VelocityAtPoint(new Vec2d(0, 1));

        // v = v_cm + w x r = (10,0) + (-2*1, 0) = (8, 0).
        Assert.Equal(8.0, velocity.X, 9);
        Assert.Equal(0.0, velocity.Y, 9);
    }

    [Fact]
    public void Arrastre_SinAtmosferaNoHayFuerza()
    {
        var result = DragModel.Compute(new Vec2d(500, 0), density: 0, area: 1.0);

        Assert.Equal(0.0, result.Force.Magnitude, 12);
    }

    [Fact]
    public void Arrastre_SeOponeALaVelocidad()
    {
        var velocity = new Vec2d(300, -400);
        var result = DragModel.Compute(velocity, density: 0.001, area: 1.0);

        double dot = Vec2d.Dot(result.Force, velocity);
        Assert.True(dot < 0, "la fuerza de arrastre debe frenar, no acelerar");
        // La direccion es exactamente la opuesta.
        Assert.Equal(0.0, Vec2d.Cross(result.Force, velocity), 6);
    }

    [Fact]
    public void Arrastre_CreceConElCuadradoDeLaVelocidad()
    {
        var lento = DragModel.Compute(new Vec2d(100, 0), 0.001, 1.0);
        var rapido = DragModel.Compute(new Vec2d(200, 0), 0.001, 1.0);

        Assert.Equal(4.0, rapido.Force.Magnitude / lento.Force.Magnitude, 6);
    }

    [Fact]
    public void Arrastre_ElParacaidasAumentaLaFuerza()
    {
        var sinParacaidas = DragModel.Compute(new Vec2d(50, 0), 0.001, 1.0);
        var conParacaidas = DragModel.Compute(new Vec2d(50, 0), 0.001, 1.0, parachuteArea: 6.0);

        Assert.True(conParacaidas.Force.Magnitude > sinParacaidas.Force.Magnitude * 10);
    }

    [Fact]
    public void VelocidadTerminal_EquilibraElPeso()
    {
        double mass = 4.7;
        double gravity = 9.8;
        double density = 0.004;
        double area = 1.0;

        double terminal = DragModel.TerminalVelocity(mass, gravity, density, area);
        var drag = DragModel.Compute(new Vec2d(0, -terminal), density, area);

        double weight = mass * gravity;
        Assert.Equal(weight, drag.Force.Magnitude, 3);
    }

    [Fact]
    public void EscaleraDeFisica_EsUnoDosTresCinco()
    {
        var warp = new TimeWarpController();
        var speeds = new List<double>();

        for (int i = 0; i < 4; i++)
        {
            speeds.Add(warp.Speed);
            Assert.True(warp.IsPhysicsMode);
            warp.Increase();
        }

        Assert.Equal(new[] { 1.0, 2.0, 3.0, 5.0 }, speeds);
        Assert.False(warp.IsPhysicsMode);
    }

    [Fact]
    public void EscaleraDeRieles_EsUnoCincoVeinticincoPorCien()
    {
        var warp = new TimeWarpController();
        warp.SetIndex(4);

        Assert.Equal(5.0, warp.Speed, 6);

        warp.SetIndex(5);
        Assert.Equal(25.0, warp.Speed, 6);

        warp.SetIndex(6);
        Assert.Equal(100.0, warp.Speed, 6);

        warp.SetIndex(7);
        Assert.Equal(500.0, warp.Speed, 6);
    }

    [Fact]
    public void Escalera_NoBajaDeCeroNiSubeDelMaximo()
    {
        var warp = new TimeWarpController();

        Assert.False(warp.Decrease());
        Assert.Equal(0, warp.Index);

        warp.SetIndex(warp.MaxIndex);
        Assert.False(warp.Increase());

        warp.Reset();
        Assert.Equal(1.0, warp.Speed, 6);
    }

    [Fact]
    public void EscalonQueNoSePasa_EligeLaAceleracionMaximaSegura()
    {
        var warp = new TimeWarpController();

        // Con 1000 s por delante y fotogramas de 0.1 s, 10000x todavia entra
        // (1000 s), pero 50000x se pasaria.
        Assert.Equal(9, warp.IndexThatDoesNotOvershoot(1000, 0.1));

        // Con 100 s, el mayor seguro es 500x (50 s).
        Assert.Equal(7, warp.IndexThatDoesNotOvershoot(100, 0.1));

        // Con 1 s, el mayor seguro es 5x (0.5 s); 25x se pasaria (2.5 s).
        Assert.Equal(4, warp.IndexThatDoesNotOvershoot(1, 0.1));

        // Sin margen no se acelera.
        Assert.Equal(0, warp.IndexThatDoesNotOvershoot(0, 0.1));
        Assert.Equal(0, warp.IndexThatDoesNotOvershoot(100, 0));
    }

    [Fact]
    public void ElWarpDeFisica_AvanzaMasTiempoBajoElRadioDeTimewarp()
    {
        var system = DefaultSolarSystem.Create();
        var moon = system.Require("Moon");
        var vessel = TestVessels.SingleStage();

        // Un cuerpo sin atmosfera, a un kilometro del suelo y muy por debajo del
        // corte de altura: la escalera de fisica no es un salto de propagacion,
        // asi que sigue multiplicando el tiempo normalmente.
        double radius = moon.Radius + 1_000.0;
        var sim = new FlightSimulator(
            system,
            vessel,
            moon,
            new OrbitalState(0, new Vec2d(radius, 0), Vec2d.Zero));

        sim.Warp.SetIndex(2);
        Assert.True(sim.Warp.IsPhysicsMode);

        sim.Advance(1.0);

        Assert.Equal(FlightMode.Physics, sim.Mode);
        Assert.True(sim.Warp.IsPhysicsMode);
        Assert.Equal(2, sim.Warp.Index);
        Assert.Equal(3.0, sim.Time, 6);
    }

    [Fact]
    public void NoSeAceleraEnRielesDentroDeLaAtmosfera()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var vessel = TestVessels.SingleStage();

        double radius = earth.Radius + 10_000.0;
        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(radius, 0), new Vec2d(0, 500)));

        sim.Warp.SetIndex(5);
        Assert.False(sim.Warp.IsPhysicsMode);

        var before = sim.RigidBody.Position;
        sim.Advance(1.0);

        // La guarda devuelve el simulador a fisica y a tiempo real, y el avance
        // corresponde a un segundo, no a los veinticinco del escalon de rieles.
        Assert.True(sim.Warp.IsPhysicsMode);
        Assert.Equal(0, sim.Warp.Index);
        Assert.True((sim.RigidBody.Position - before).Magnitude < 2000.0);
    }

    [Fact]
    public void ElCalorSePuedeAjustarSinTocarElModelo()
    {
        var world = DefaultSolarSystem.Create();
        var earth = world.Require("Earth");
        var vessel = TestVessels.SingleStage();

        var sim = new FlightSimulator(
            world,
            vessel,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 20_000, 0), new Vec2d(0, -1200)));

        double normal = ThermalModel.Equilibrium(
            new Vec2d(0, -1200), sim.RigidBody.Position, earth.AtmosphericDensity(20_000));

        sim.HeatMultiplier = 0.5;
        sim.AdvancePhysics(1.0);
        double suave = sim.PeakTemperature;

        Assert.True(normal > 0);
        Assert.True(suave < normal, $"con calor a la mitad deberia calentar menos: {suave:0} vs {normal:0}");
    }

    /// <summary>
    /// La densidad atmosférica, con el número escrito a mano.
    ///
    /// La prueba de calor de arriba arma su expectativa con
    /// <see cref="CelestialBody.AtmosphericDensity"/>, que es exactamente la
    /// función que se está midiendo: si esa función devuelve cero, la
    /// expectativa y el resultado caen juntos y la comparación se sostiene por
    /// vacuidad. Acá la cuenta queda cerrada sin llamar al modelo.
    ///
    /// La Tierra del sistema por defecto usa <c>Height = 30 000 m</c>,
    /// <c>SurfaceDensity = 0,005</c> y <c>Curve = 10</c>
    /// , con la fórmula
    ///
    ///     rho(h) = (exp(-curve * h / H) - exp(-curve)) * rho_0
    ///
    /// A 10 000 m el cociente es 1/3:
    ///
    ///     exp(-10/3) = 0,0356739933
    ///     exp(-10)   = 0,0000453999
    ///     (0,0356739933 - 0,0000453999) * 0,005 = 0,000178143 t/m³
    ///
    /// Devolver cero, o la mitad del valor, se aparta mucho más que la
    /// tolerancia relativa de 1e-6.
    /// </summary>
    [Fact]
    public void DensidadAtmosferica_A10kmSobreLaTierraDaElNumeroEscritoAMano()
    {
        var earth = DefaultSolarSystem.Create().Require("Earth");

        double esperado = 1.7814296709e-4;
        double observado = earth.AtmosphericDensity(10_000);

        Assert.True(
            System.Math.Abs(observado - esperado) <= esperado * 1e-6,
            $"densidad a 10 km: {observado:R} vs {esperado:R}");
    }

    [Fact]
    public void BajarElLimiteDeFisica_RecortaElEscalonActual()
    {
        var warp = new TimeWarpController();
        warp.SetIndex(3);
        Assert.Equal(5.0, warp.Speed, 6);

        warp.SetMaxPhysicsIndex(1);

        Assert.Equal(1, warp.MaxPhysicsIndex);
        Assert.Equal(1, warp.Index);
        Assert.Equal(2.0, warp.Speed, 6);
    }

    [Fact]
    public void AcelerarEnRieles_RequiereEstarFueraDeLaAtmosfera()
    {
        var system = Ors.Core.World.DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var warp = new TimeWarpController();
        warp.SetIndex(5);

        Assert.False(warp.CanWarpAtAltitude(earth, altitude: 5_000, ascending: true));
        Assert.True(warp.CanWarpAtAltitude(earth, altitude: 200_000, ascending: true));

        // En modo fisica siempre se puede, porque no hay salto de propagacion.
        warp.Reset();
        Assert.True(warp.CanWarpAtAltitude(earth, altitude: 10, ascending: true));
    }
}
