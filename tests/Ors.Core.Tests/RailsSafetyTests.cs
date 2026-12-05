using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que el tiempo acelerado por rieles no permita atravesar la
/// atmosfera ni el terreno.
///
/// El salto solo comprobaba el punto final. Una orbita con el periapsis bajo la
/// superficie podia terminar el salto arriba y la nave pasaba a traves del
/// planeta sin arrastre, sin calor y sin choque.
/// </summary>
public class RailsSafetyTests
{
    private static FlightSimulator EccentricAround(
        SolarSystem system,
        CelestialBody body,
        double apoapsisRadius,
        double periapsisRadius)
    {
        double mu = body.Mass;
        double semiMajor = (apoapsisRadius + periapsisRadius) * 0.5;
        double speed = System.Math.Sqrt(mu * (2.0 / apoapsisRadius - 1.0 / semiMajor));

        return new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, new Vec2d(apoapsisRadius, 0), new Vec2d(0, speed)));
    }

    [Theory]
    [InlineData(1.37)]
    [InlineData(3.43)]
    [InlineData(8.13)]
    public void PasoRasanteConWarp_NoSaltaLaPrimeraEntrada(double revolutions)
    {
        var system = new SolarSystem();
        var body = system.Add("Prueba", 100_000, 9.8);
        body.Atmosphere = new AtmosphereModel { Height = 30_000, SurfaceDensity = .001, Curve = 6 };
        body.MaxTerrainHeight = 0;
        body.TimewarpHeight = 25_000;
        system.Seal();
        double boundary = body.TimewarpRadiusDescend;
        var sim = EccentricAround(system, body, body.Radius + 2_000_000, boundary - 1);
        double period = sim.CurrentOrbit!.Period;
        sim.Warp.SetIndex(sim.Warp.MaxIndex);
        sim.Advance(period * revolutions / sim.Warp.Speed);
        Assert.True(sim.Warp.IsPhysicsMode);
        Assert.Equal(FlightMode.Physics, sim.Mode);
        Assert.InRange(sim.Time, 0, period * .5);
        Assert.InRange(sim.RigidBody.Position.Magnitude, boundary - .1, boundary + .1);
        Assert.True(sim.VerticalSpeed < 0);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void CorteRadial_FuncionaEnAmbosSentidosYNoFrenaOrbitasSeguras(int direction)
    {
        const double mu = 1e12, radius = 130_000;
        var orbit = ConicOrbit.FromElements(500_000, .8, 0, Math.PI, mu, 0, direction);
        double crossing = RailsRadialBoundary.FirstDescendingCrossing(orbit, radius, 0, orbit.Period * 4);
        Assert.InRange(crossing, 0, orbit.Period * .5);
        var state = orbit.StateAt(crossing);
        Assert.InRange(state.Radius, radius - .01, radius + .01);
        Assert.True(Vec2d.Dot(state.Position, state.Velocity) < 0);
        Assert.Equal(double.PositiveInfinity, RailsRadialBoundary.FirstDescendingCrossing(orbit, 50_000, 0, orbit.Period));
        Assert.Equal(double.PositiveInfinity, RailsRadialBoundary.FirstDescendingCrossing(orbit, radius, 0, crossing * .5));
    }

    [Fact]
    public void ElSaltoEnRieles_NoAtraviesaLaAtmosfera()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");

        var sim = EccentricAround(
            system,
            earth,
            earth.Radius + 500_000,
            earth.Radius + 20_000);

        sim.Warp.SetIndex(sim.Warp.MaxIndex);
        Assert.False(sim.Warp.IsPhysicsMode);

        sim.Advance(1.0);

        // El salto tiene que haberse cortado al entrar en la atmosfera.
        Assert.True(sim.Warp.IsPhysicsMode, "deberia haber vuelto a fisica");
        Assert.True(sim.AltitudeAboveSeaLevel <= earth.AtmosphereHeight + 1.0,
            $"quedo a {sim.AltitudeAboveSeaLevel:0} m");
    }

    [Fact]
    public void ElSaltoEnRieles_NoAtraviesaElTerreno()
    {
        var system = DefaultSolarSystem.Create();
        var moon = system.Require("Moon");

        // Cuerpo sin atmosfera: solo el terreno puede frenar la propagacion.
        var sim = EccentricAround(
            system,
            moon,
            moon.Radius + 300_000,
            moon.Radius - 20_000);

        sim.Warp.SetIndex(sim.Warp.MaxIndex);
        sim.Advance(1.0);

        Assert.True(sim.Warp.IsPhysicsMode, "deberia haber vuelto a fisica");
        Assert.True(sim.RigidBody.Position.Magnitude > moon.Radius,
            $"la nave quedo dentro de la Luna: {sim.RigidBody.Position.Magnitude:0} m");
    }

    [Fact]
    public void ElSaltoEnRieles_SeCortaALaAlturaDeDescenso()
    {
        var system = DefaultSolarSystem.Create();
        var moon = system.Require("Moon");

        // Cuerpo sin atmosfera: el unico corte declarado para descender es el
        // radio de timewarp del controlador, no el terreno. La nave baja desde
        // el apoapsis y su periapsis queda bajo la superficie.
        var sim = EccentricAround(
            system,
            moon,
            moon.Radius + 100_000,
            moon.Radius - 20_000);

        double descendAltitude = moon.TimewarpRadiusDescend - moon.Radius;
        Assert.True(descendAltitude > 1_000.0,
            $"el cuerpo tiene que declarar un corte de descenso sobre el suelo: {descendAltitude:0} m");

        sim.Warp.SetIndex(sim.Warp.MaxPhysicsIndex + 1);
        Assert.False(sim.Warp.IsPhysicsMode);

        // Se avanza de a un segundo real hasta que el salto se corta. El salto
        // es de 5x, asi que cada paso cubre cinco segundos simulados.
        int pasos = 0;
        while (!sim.Warp.IsPhysicsMode && pasos < 10_000)
        {
            sim.Advance(1.0);
            pasos++;
        }

        Assert.True(sim.Warp.IsPhysicsMode, "el salto tiene que haber vuelto a fisica");

        // El corte es a la altura de descenso declarada, no en el terreno: cien
        // metros de margen absorben el muestreo del salto y el bisectado.
        Assert.InRange(
            sim.AltitudeAboveSeaLevel,
            descendAltitude - 100.0,
            descendAltitude + 100.0);
    }

    /// <summary>
    /// Pedir rieles por debajo de la altura de timewarp devuelve el vuelo a
    /// fisica, igual que dentro de la atmosfera: el salto no se ejecuta.
    /// </summary>
    [Fact]
    public void NoSeAceleraEnRielesBajoLaAlturaDeTimewarp()
    {
        var system = DefaultSolarSystem.Create();
        var moon = system.Require("Moon");

        // Un kilometro sobre un cuerpo sin atmosfera: por debajo del radio de
        // ascenso y del de descenso. La orbita circular existe, asi que el
        // freno no puede venir de una conica invalida.
        double radius = moon.Radius + 1_000.0;
        double speed = System.Math.Sqrt(moon.Mass / radius);

        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            moon,
            new OrbitalState(0, new Vec2d(radius, 0), new Vec2d(0, speed)));

        sim.Warp.SetIndex(sim.Warp.MaxIndex);
        Assert.False(sim.Warp.IsPhysicsMode);

        sim.Advance(1.0);

        Assert.True(sim.Warp.IsPhysicsMode);
        Assert.Equal(0, sim.Warp.Index);
        Assert.Equal(1.0, sim.Time, 6);
    }

    /// <summary>
    /// El ascenso usa el radio de ascenso, que no incluye el relieve maximo: en
    /// un cuerpo sin atmosfera cuyo relieve declarado supera la altura de
    /// timewarp, subir a una altura intermedia sigue permitiendo rieles.
    /// </summary>
    [Fact]
    public void ElSaltoEnRieles_EnAscenso_NoSeCortaAntesDeTiempo()
    {
        var system = new SolarSystem { Name = "Mundo" };
        system.Add("Mundo", 100_000.0, 9.8);
        system.Seal();

        var body = system.Require("Mundo");
        body.TimewarpHeight = 5_000.0;
        body.MaxTerrainHeight = 20_000.0;

        // Periapsis a 10 km sobre el suelo: por encima del radio de ascenso
        // (5 km) y por debajo del de descenso (20 km), que toma el relieve.
        double periapsis = body.Radius + 10_000.0;
        double apoapsis = body.Radius + 200_000.0;
        double semiMajor = (periapsis + apoapsis) * 0.5;
        double speed = System.Math.Sqrt(body.Mass * (2.0 / periapsis - 1.0 / semiMajor));

        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            body,
            new OrbitalState(0, new Vec2d(periapsis, 0), new Vec2d(0, speed)));

        double ascentLimit = body.TimewarpRadiusAscend - body.Radius;
        double descentLimit = body.TimewarpRadiusDescend - body.Radius;
        Assert.True(ascentLimit < descentLimit, "el escenario necesita los dos radios distintos");

        sim.Warp.SetIndex(sim.Warp.MaxPhysicsIndex + 1);
        Assert.False(sim.Warp.IsPhysicsMode);

        double before = sim.Time;
        sim.Advance(0.5);

        Assert.Equal(FlightMode.OnRails, sim.Mode);
        Assert.False(sim.Warp.IsPhysicsMode);
        Assert.Equal(before + 0.5 * sim.Warp.Speed, sim.Time, 6);
    }

    /// <summary>
    /// Bajo rieles el motor no empuja: el paso propaga la conica y no consulta
    /// el acelerador (<c>AdvanceOnRails</c>, FlightSimulator.cs:1441-1519). Un
    /// pedido de empuje que quede puesto es un acelerador que el jugador ve
    /// encendido y que no acelera ni gasta propelente, y no se le avisa nada
    /// (hallazgo de C19-C, §5).
    ///
    /// La regla que se verifica: entrar en rieles corta el pedido y publica el
    /// motivo, igual que el paso de fisica explica una traccion que no puede
    /// aplicar (item 714).
    /// </summary>
    [Fact]
    public void ElAceleradorPedido_BajoRieles_SeCortaYAvisa()
    {
        var system = DefaultSolarSystem.Create();
        var moon = system.Require("Moon");
        var vessel = TestVessels.SingleStage();
        double radius = moon.Radius + 300_000.0;

        var sim = new FlightSimulator(
            system,
            vessel,
            moon,
            new OrbitalState(
                0,
                new Vec2d(radius, 0),
                new Vec2d(0, System.Math.Sqrt(moon.Mass / radius))));

        sim.Warp.SetIndex(sim.Warp.MaxPhysicsIndex + 1);
        Assert.False(sim.Warp.IsPhysicsMode);

        // El jugador llega a rieles con el motor a fondo.
        sim.Throttle = 1.0;
        double fuelBefore = vessel.FuelMass;
        sim.Advance(0.5);

        Assert.Equal(FlightMode.OnRails, sim.Mode);
        Assert.Equal(0.0, sim.Throttle, 9);
        Assert.Equal("el motor no empuja sobre rieles", sim.ThrottleRejection);
        Assert.Equal(fuelBefore, vessel.FuelMass);

        // Un pedido hecho ya bajo rieles tampoco queda puesto: el pedido no se
        // simula, asi que el estado no puede decir que esta encendido.
        sim.Throttle = 0.5;
        sim.Advance(0.5);

        Assert.Equal(FlightMode.OnRails, sim.Mode);
        Assert.Equal(0.0, sim.Throttle, 9);
        Assert.Equal("el motor no empuja sobre rieles", sim.ThrottleRejection);
        Assert.Equal(fuelBefore, vessel.FuelMass);
    }

    /// <summary>
    /// El corte de arriba es solo de rieles: en vuelo fisico el acelerador
    /// pedido se respeta, gasta propelente y no publica motivo (item 714).
    /// </summary>
    [Fact]
    public void ElAceleradorPedido_EnFisica_EmpujaSinAviso()
    {
        var system = DefaultSolarSystem.Create();
        var moon = system.Require("Moon");
        var vessel = TestVessels.SingleStage();
        double radius = moon.Radius + 300_000.0;

        var sim = new FlightSimulator(
            system,
            vessel,
            moon,
            new OrbitalState(
                0,
                new Vec2d(radius, 0),
                new Vec2d(0, System.Math.Sqrt(moon.Mass / radius))));

        Assert.True(sim.Warp.IsPhysicsMode);

        sim.Throttle = 1.0;
        double fuelBefore = vessel.FuelMass;
        sim.Advance(1.0);

        Assert.Equal(FlightMode.Physics, sim.Mode);
        Assert.Equal(1.0, sim.Throttle, 9);
        Assert.Null(sim.ThrottleRejection);
        Assert.True(vessel.FuelMass < fuelBefore,
            $"el motor tiene que haber gastado propelente: {fuelBefore:0.####} -> {vessel.FuelMass:0.####} t");
    }

    [Fact]
    public void UnSaltoQueNoCruzaNada_SePropagaEntero()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var orbit = ConicOrbit.Circular(earth.Radius + 300_000, earth.Mass);

        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, orbit.PositionAt(0), orbit.VelocityAt(0)));

        sim.SetOrbit(300_000);
        sim.Warp.SetIndex(4);
        double before = sim.Time;

        sim.Advance(2.0);

        Assert.Equal(before + 2.0 * sim.Warp.Speed, sim.Time, 3);
        Assert.False(sim.Warp.IsPhysicsMode || sim.Mode == FlightMode.Landed);
    }
}
