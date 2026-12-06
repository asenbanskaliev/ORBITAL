using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class SurfaceSpeedReadoutTests
{
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(3, -4, 5)]
    public void LaLecturaEnElAguaNoIncluyeLaCorrotacion(double slip, double radial, double expected)
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        double lon = Enumerable.Range(0, 720).Select(i => i * Math.Tau / 720)
            .First(angle => system.IsWaterAt(earth, angle));
        Vec2d normal = Vec2d.FromAngle(lon);
        Vec2d position = normal * system.SurfaceRadiusAt(earth, lon);
        Vec2d velocity = CoRotation.VelocityAt(earth, position) + normal * radial + normal.Perpendicular * slip;
        var sim = new FlightSimulator(system, TestVessels.SingleStage(), earth, new OrbitalState(0, position, velocity));
        sim.RestoreState(0, position, velocity, lon, FlightMode.Splashed, 0);

        Assert.Equal(expected, sim.SpeedRelativeToSurface, 8);
        Assert.Equal(velocity.Magnitude, sim.Speed, 8);
        Assert.True(sim.Speed > 30);
        Assert.Equal(velocity, sim.RigidBody.Velocity);
    }

    [Fact]
    public void EnTierraLaVelocidadDeRodaduraYaEstaReferidaAlSuelo()
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        Vec2d p = new(earth.Radius, 0);
        Vec2d rolling = new(0, 3.25);
        var sim = new FlightSimulator(system, TestVessels.SingleStage(), earth, new OrbitalState(0, p, rolling));
        sim.RestoreState(0, p, rolling, 0, FlightMode.Landed, 0);
        Assert.Equal(3.25, sim.SpeedRelativeToSurface, 8);
    }
}
