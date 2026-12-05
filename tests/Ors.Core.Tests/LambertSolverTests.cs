using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Xunit;

namespace Ors.Core.Tests;

public sealed class LambertSolverTests
{
    private const double Mu = 3.986004418e14;
    private const double Radius = 7e6;

    [Theory]
    [InlineData(5, 1)]
    [InlineData(90, 1)]
    [InlineData(175, 1)]
    [InlineData(185, 1)]
    [InlineData(270, 1)]
    [InlineData(90, -1)]
    [InlineData(270, -1)]
    public void Lambert_ReproduceArcosCircularesConAmbosSentidos(double degrees, int direction)
    {
        double angle = degrees * Math.PI / 180;
        double speed = Math.Sqrt(Mu / Radius);
        double seconds = angle * Radius / speed;
        Vec2d start = new(Radius, 0), end = Vec2d.FromAngle(direction * angle, Radius);
        var result = LambertSolver.Solve(start, end, seconds, Mu, direction);
        Assert.Null(result.Rejection);
        var solution = Assert.IsType<LambertSolution>(result.Solution);
        Assert.InRange((solution.DepartureVelocity - start.Normalized.Perpendicular * (direction * speed)).Magnitude, 0, 1e-4);
        Assert.InRange((solution.ArrivalVelocity - end.Normalized.Perpendicular * (direction * speed)).Magnitude, 0, 1e-4);
    }

    [Theory]
    [InlineData(.3, .18, 1)]
    [InlineData(.3, .68, 1)]
    [InlineData(.7, .14, -1)]
    public void Lambert_RecuperaVelocidadesDeUnaElipse(double eccentricity, double fraction, int direction)
    {
        var orbit = ConicOrbit.FromElements(12e6, eccentricity, .6, -.2, Mu, 0, direction);
        var start = orbit.StateAt(0);
        double seconds = fraction * orbit.Period;
        var end = orbit.StateAt(seconds);
        var result = LambertSolver.Solve(start.Position, end.Position, seconds, Mu, direction);
        var solution = Assert.IsType<LambertSolution>(result.Solution);
        Assert.InRange((solution.DepartureVelocity - start.Velocity).Magnitude, 0, 1e-4);
        Assert.InRange((solution.ArrivalVelocity - end.Velocity).Magnitude, 0, 1e-4);
        var propagated = ConicOrbit.TryCreate(start.WithVelocity(solution.DepartureVelocity), Mu)!;
        Assert.InRange((propagated.PositionAt(seconds) - end.Position).Magnitude, 0, .1);
    }

    [Fact]
    public void Lambert_CasosNoAdmitidosNoInventanUnaSolucion()
    {
        Vec2d p = new(Radius, 0), q = new(0, Radius);
        Assert.Equal(LambertRejection.CollinearGeometry, LambertSolver.Solve(p, -p, 1000, Mu, 1).Rejection);
        Assert.Equal(LambertRejection.InvalidInput, LambertSolver.Solve(p, q, 0, Mu, 1).Rejection);
        Assert.Equal(LambertRejection.InvalidInput, LambertSolver.Solve(p, q, 1000, double.NaN, 1).Rejection);
        Assert.Equal(LambertRejection.InvalidInput, LambertSolver.Solve(p, q, 1000, Mu, 0).Rejection);
    }

    [Fact]
    public void MallaDeVentanas_ReproducibleYConPresupuestoPorCelda()
    {
        var ship = ConicOrbit.Circular(Radius, Mu);
        var target = ConicOrbit.Circular(10e6, Mu, phase: .8);
        var a = LambertWindowPlanner.Scan(ship, target, 0, 300, 6, 800, 250, 6, 1);
        var b = LambertWindowPlanner.Scan(ship, target, 0, 300, 6, 800, 250, 6, 1);
        Assert.Equal(36, a.Count);
        Assert.Equal(a.ToArray(), b.ToArray());
        Assert.All(a, cell =>
        {
            Assert.True(cell.ArrivalTime > cell.DepartureTime);
            Assert.Null(cell.Rejection);
            Assert.True(cell.TotalDeltaV is double cost && double.IsFinite(cost) && cost > 0);
        });
    }
}
