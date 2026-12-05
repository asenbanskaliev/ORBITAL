using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public class RailsEncounterTests
{
    [Theory]
    [InlineData(2.37)]
    [InlineData(3.43)]
    [InlineData(8.13)]
    public void EncuentroBreveEnContrarrotacion_CortaEnLaPrimeraEsfera(double revolutions)
    {
        var world = new SolarSystem();
        var body = world.Add("Mundo", 100_000, 9.8);
        var child = world.Add("Luna", 10, 1);
        child.Parent = body;
        const double radius = 500_000;
        double speed = Math.Sqrt(body.Mass / radius);
        child.Orbit = ConicOrbit.TryCreate(new OrbitalState(0,
            new Vec2d(-radius, 0), new Vec2d(0, speed)), body.Mass)!;
        world.Seal();
        child.SphereOfInfluence = 500;
        var orbit = ConicOrbit.Circular(radius, body.Mass);
        var sim = new FlightSimulator(world, TestVessels.SingleStage(), body, orbit.Origin);
        sim.Warp.SetIndex(sim.Warp.MaxIndex);

        var result = sim.Advance(orbit.Period * revolutions / sim.Warp.Speed);

        Assert.True(result.SphereOfInfluenceChanged);
        Assert.Same(child, sim.CurrentBody);
        Assert.InRange(sim.Time, orbit.Period * .249, orbit.Period * .25);
        Assert.InRange(sim.RigidBody.Position.Magnitude, 490, 499.5);
    }
}
