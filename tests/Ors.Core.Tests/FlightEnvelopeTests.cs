using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class FlightEnvelopeTests
{
    [Theory]
    [InlineData(20, 12, 2, 20)]
    [InlineData(40, 12, 2, 80)]
    [InlineData(20, 12, 7, 40)]
    [InlineData(0, 0, 2, 0)]
    public void Frenado_IgualALaSolucionAnalitica(double speed, double thrust, double gravity, double expected)
        => Assert.Equal(expected, FlightEnvelope.IdealBrakingDistance(speed, thrust, gravity)!.Value, 10);

    [Theory]
    [InlineData(20, 2, 2)]
    [InlineData(20, 1, 2)]
    [InlineData(-20, 12, 2)]
    [InlineData(20, double.PositiveInfinity, 2)]
    [InlineData(20, 12, double.NaN)]
    public void Frenado_NoPrometeUnFrenadoImposible(double speed, double thrust, double gravity)
        => Assert.Null(FlightEnvelope.IdealBrakingDistance(speed, thrust, gravity));

    [Fact]
    public void PresionDinamica_UsaVelocidadRelativaYNoLaRotacionDelSuelo()
    {
        var world = DefaultSolarSystem.Create();
        var body = world.Require("Earth");
        var position = new Vec2d(body.Radius + 1000, 0);
        var wind = CoRotation.VelocityAt(body, position);
        var sim = new FlightSimulator(world, TestVessels.SingleStage(), body,
            new OrbitalState(0, position, wind));
        Assert.True(sim.AirDensity > 0);
        Assert.Equal(0d, FlightEnvelope.DynamicPressureKPa(sim)!.Value, 10);
        sim.RigidBody.Velocity = wind + new Vec2d(100, 0);
        Assert.Equal(5000 * sim.AirDensity, FlightEnvelope.DynamicPressureKPa(sim)!.Value, 9);
        sim.RigidBody.Velocity = wind + new Vec2d(200, 0);
        Assert.Equal(20000 * sim.AirDensity, FlightEnvelope.DynamicPressureKPa(sim)!.Value, 9);
    }

    [Fact]
    public void Ascenso_ElLimiteOpcionalDePresionReduceEmpujeSinForzarLaPose()
    {
        var world = DefaultSolarSystem.Create();
        var earth = world.Require("Earth");
        var position = new Vec2d(earth.Radius + 2000, 0);
        var velocity = CoRotation.VelocityAt(earth, position) + new Vec2d(100, 0);
        FlightSimulator Make() => new(world, TestVessels.SingleStage(), earth,
            new OrbitalState(0, position, velocity));
        var control = Make();
        var limited = Make();
        double pressure = FlightEnvelope.DynamicPressureKPa(control)!.Value;
        Assert.True(pressure > 0);
        var normal = new AscentGuidance();
        var bounded = new AscentGuidance { MaxDynamicPressureKPa = pressure / 2 };
        normal.Update(control);
        bounded.Update(limited);
        Assert.Equal(1d, control.Throttle, 9);
        Assert.Equal(.5, limited.Throttle, 9);
        Assert.Equal(control.RigidBody.Angle, limited.RigidBody.Angle, 9);
        Assert.Equal(0d, limited.Time);
        Assert.Equal(position, limited.RigidBody.Position);
        Assert.Equal(velocity, limited.RigidBody.Velocity);
    }

    [Fact]
    public void Luna_SinAirePeroConMotorTieneEstimacionDeFrenado()
    {
        var world = DefaultSolarSystem.Create();
        var moon = world.Require("Moon");
        var position = new Vec2d(moon.Radius + 3000, 0);
        var vessel = TestVessels.SingleStage();
        var sim = new FlightSimulator(world, vessel, moon, new OrbitalState(0, position, new Vec2d(-30, 0)));
        Assert.Equal(0d, FlightEnvelope.DynamicPressureKPa(sim)!.Value);
        Assert.True(FlightEnvelope.IdealBrakingDistance(sim) is > 0);
        vessel.SetEngines(false);
        Assert.Null(FlightEnvelope.IdealBrakingDistance(sim));
    }
}
