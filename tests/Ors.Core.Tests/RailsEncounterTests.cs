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

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void SalidaRasante_EncuentraElPrimerCruceEnAmbosSentidos(int direction)
    {
        const double mu = 1e12, radius = 900_000;
        var orbit = ConicOrbit.FromElements(500_000, .800002, 0, 0, mu, 0, direction);
        double crossing = RailsRadialBoundary.FirstAscendingCrossing(orbit, radius, 0, orbit.Period * 8.13);

        Assert.InRange(crossing, 0, orbit.Period * .5);
        var state = orbit.StateAt(crossing);
        Assert.InRange(state.Radius, radius - .01, radius + .01);
        Assert.True(Vec2d.Dot(state.Position, state.Velocity) > 0);
        Assert.Equal(double.PositiveInfinity,
            RailsRadialBoundary.FirstAscendingCrossing(orbit, radius + 2, 0, orbit.Period * 8.13));
    }
}
