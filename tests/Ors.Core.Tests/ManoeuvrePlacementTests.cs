using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Xunit;

namespace Ors.Core.Tests;

public sealed class ManoeuvrePlacementTests
{
    [Theory]
    [InlineData(0, 1, .7)]
    [InlineData(.8, 1, -2.1)]
    [InlineData(.8, -1, 2.1)]
    [InlineData(.99, -1, .4)]
    public void Colocacion_RespetaLaDireccionFuturaYAmbosSentidos(double e, int direction, double angle)
    {
        var orbit = ConicOrbit.FromElements(100_000, e, 1.1, .4, 1e11, 0, direction);
        var target = Vec2d.FromAngle(angle);
        double now = orbit.Period * 2.3;
        double time = Assert.IsType<double>(ManoeuvrePlacement.NextTime(orbit, target, now));
        Assert.InRange(time, now, now + orbit.Period + 1);
        Assert.InRange((orbit.PositionAt(time).Normalized - target).Magnitude, 0, 1e-6);
        Assert.Null(ManoeuvrePlacement.NextTime(orbit, Vec2d.Zero, now));
        Assert.Null(ManoeuvrePlacement.NextTime(orbit, target, double.NaN));
    }

    [Fact]
    public void EnTrayectoriaAbierta_NoInventaUnaVuelta()
    {
        const double mu = 1e11, radius = 100_000;
        var orbit = ConicOrbit.TryCreate(new OrbitalState(0, new Vec2d(radius, 0),
            new Vec2d(0, KeplerSolver.EscapeVelocity(mu, radius) * 1.2)), mu)!;
        Assert.False(orbit.IsClosed);
        Assert.Null(ManoeuvrePlacement.NextTime(orbit, Vec2d.Up, 0));
    }
}
