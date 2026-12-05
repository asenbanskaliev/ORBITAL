using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public class DescentTelemetryTests
{
    private static FlightSimulator Scenario(string worldCode, double altitude, double flightAngle,
        double thrustAngle, double throttle)
    {
        var world = DefaultSolarSystem.Create();
        var body = world.Require(worldCode);
        var position = new Vec2d(body.Radius + altitude, 0);
        var relativeVelocity = new Vec2d(-120 * System.Math.Cos(flightAngle), 120 * System.Math.Sin(flightAngle));
        var simulator = new FlightSimulator(world, TestVessels.SingleStage(), body,
            new OrbitalState(0, position, relativeVelocity + TestVessels.SurfaceVelocity(body, position)));
        // La tobera apunta en sentido opuesto al empuje. El ángulo del
        // casco no es el que describe la trayectoria respecto al horizonte.
        simulator.RigidBody.Angle = thrustAngle - System.Math.PI / 2;
        simulator.Throttle = throttle;
        return simulator;
    }

    [Theory]
    [InlineData("Earth", 3000, 0)]
    [InlineData("Earth", 3000, 0.4)]
    [InlineData("Earth", 200000, 0)]
    [InlineData("Earth", 200000, 0.4)]
    [InlineData("Moon", 3000, 0)]
    [InlineData("Moon", 3000, 0.4)]
    public void SepararTrayectoriaOrientacionYEmpuje(string body, double altitude, double angle)
    {
        const double dt = 0.02;
        const double tilt = 0.52;
        var coast = Scenario(body, altitude, angle, 0, 0);
        var straight = Scenario(body, altitude, angle, 0, 0.35);
        var coastTilt = Scenario(body, altitude, angle, tilt, 0);
        var inclined = Scenario(body, altitude, angle, tilt, 0.35);
        coast.AdvancePhysics(dt);
        straight.AdvancePhysics(dt);
        coastTilt.AdvancePhysics(dt);
        inclined.AdvancePhysics(dt);

        // Al sustraer el control sin motor con la misma actitud, la
        // diferencia del primer paso aísla el impulso de gravedad y aire.
        Vec2d straightDelta = straight.RigidBody.Velocity - coast.RigidBody.Velocity;
        Vec2d tiltedDelta = inclined.RigidBody.Velocity - coastTilt.RigidBody.Velocity;
        Assert.True(straightDelta.X > tiltedDelta.X && tiltedDelta.X > 0);
        Assert.Equal(0, straightDelta.Y, 7);
        Assert.True(tiltedDelta.Y > 0);
        Assert.Equal(System.Math.Cos(tilt), tiltedDelta.X / straightDelta.X, 7);
        Assert.Equal(System.Math.Sin(tilt), tiltedDelta.Y / straightDelta.X, 7);
        Assert.Equal(0, coast.MotorFuelRate);
        Assert.Equal(straight.MotorFuelRate, inclined.MotorFuelRate, 9);
        Assert.Equal(body == "Earth" && altitude < 10000, straight.AirDensity > 0);
    }

    [Fact]
    public void ConsumoMideDepositoYGastoYNoSoloAcelerador()
    {
        const double dt = 0.02;
        var sim = Scenario("Earth", 200000, 0.4, 0.52, 0.35);
        double initial = sim.Vessel.FuelMass;
        Assert.Equal(0, sim.MotorFuelRate);
        sim.AdvancePhysics(dt);
        double partial = sim.MotorFuelRate;
        Assert.True(partial > 0);
        Assert.Equal(initial - sim.Vessel.FuelMass, partial * dt, 10);

        sim.Throttle = 1;
        sim.AdvancePhysics(dt);
        Assert.Equal(partial / 0.35, sim.MotorFuelRate, 9);

        sim.Throttle = 0;
        double beforeCut = sim.Vessel.FuelMass;
        sim.AdvancePhysics(dt);
        Assert.Equal(0, sim.MotorFuelRate);
        Assert.Equal(beforeCut, sim.Vessel.FuelMass);
    }

    [Fact]
    public void RielesYCombustibleInfinitoNoFalseanElGasto()
    {
        const double dt = 0.02;
        var sim = Scenario("Earth", 200000, 0.4, 0.52, 1);
        sim.SetOrbit(200000);
        sim.AdvancePhysics(dt);
        Assert.True(sim.MotorFuelRate > 0);
        sim.Warp.SetIndex(4);
        sim.Advance(dt);
        Assert.Equal(FlightMode.OnRails, sim.Mode);
        Assert.Equal(0, sim.MotorFuelRate);

        sim.Warp.Reset();
        sim.Sandbox = new SandboxOptions(InfiniteFuel: true);
        double initial = sim.Vessel.FuelMass;
        sim.Advance(dt);
        Assert.Equal(initial, sim.Vessel.FuelMass);
        Assert.Equal(0, sim.MotorFuelRate);
    }
}
