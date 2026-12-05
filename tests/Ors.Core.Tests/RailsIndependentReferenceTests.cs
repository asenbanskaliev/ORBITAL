using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public class RailsIndependentReferenceTests
{
    // Referencias generadas con SciPy 1.17.0, solve_ivp/DOP853:
    // rtol=2.3e-14, atol=1e-10, max_step=5 s. Al duplicar el paso
    // máximo la diferencia posicional fue inferior a 4e-8 m.
    // Ecuación independiente: r''=-mu*r/|r|^3; mu=9.8e10.
    [Theory]
    [InlineData(30, 430, 7000, 353939.6316241727, -141675.0095601181, 241.73405988679045, 389.1972315233785)]
    [InlineData(20, -530, 11000, -300773.5903227864, 381950.7458235266, 383.17733743947974, 218.25430255318622)]
    [InlineData(100, 800, 4000, -297852.8802645237, 2235219.580555435, -203.56668209269463, 453.29839900284685)]
    public void Rieles_CoincidenConReferenciaNumericaIndependiente(
        double vx, double vy, double duration, double x, double y, double ex, double ey)
    {
        var world = new SolarSystem();
        var body = world.Add("Mundo", 100_000, 9.8);
        world.Seal();
        var state = new OrbitalState(0, new Vec2d(400_000, 0), new Vec2d(vx, vy));
        var ship = new FlightSimulator(world, TestVessels.SingleStage(), body, state);
        ship.Warp.SetIndex(ship.Warp.MaxIndex);

        ship.Advance(duration / ship.Warp.Speed);

        Assert.Equal(FlightMode.OnRails, ship.Mode);
        Assert.Equal(duration, ship.Time, 6);
        Assert.InRange((ship.RigidBody.Position - new Vec2d(x, y)).Magnitude, 0, .01);
        Assert.InRange((ship.RigidBody.Velocity - new Vec2d(ex, ey)).Magnitude, 0, 1e-5);
    }
}
