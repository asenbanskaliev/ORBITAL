using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class ClosestApproachTests
{
    [Theory]
    [InlineData(0.7)]
    [InlineData(1.9)]
    [InlineData(4.3)]
    public void DosOrbitasCirculares_RecuperaLaConjuncionAnalitica(double phase)
    {
        var world = new SolarSystem();
        var body = world.Add("Centro", 100, 10);
        var target = world.Add("Destino", 1, .01);
        target.Parent = body;
        target.Orbit = ConicOrbit.Circular(2000, body.Mass, 0, phase);
        world.Seal();
        var ship = ConicOrbit.Circular(1000, body.Mass);
        double n1 = Math.Tau / ship.Period;
        double n2 = Math.Tau / target.Orbit.Period;
        double conjunction = phase / (n1 - n2);
        var segment = new PredictedSegment(body, ship, 0, conjunction + ship.Period * .3, null);
        var estimate = Assert.IsType<ApproachEstimate>(ClosestApproach.Estimate(new[] { segment }, target, 0));
        Assert.False(estimate.ResolutionLimited);
        Assert.InRange(Math.Abs(estimate.Time - conjunction), 0, .002 * ship.Period);
        Assert.InRange(Math.Abs(estimate.Distance - 1000), 0, .01);
        double expectedSpeed = Math.Abs(Math.Sqrt(body.Mass / 1000) - Math.Sqrt(body.Mass / 2000));
        Assert.InRange(Math.Abs(estimate.RelativeSpeed - expectedSpeed), 0, .01);
    }

    [Fact]
    public void NoUsaTramosVencidosNiDevuelveInstantesDelPasado()
    {
        var body = new CelestialBody("Centro", 100, 10);
        var target = new CelestialBody("Destino", 1, .01) { Parent = body, Orbit = ConicOrbit.Circular(2000, body.Mass) };
        var ship = ConicOrbit.Circular(1000, body.Mass);
        var segment = new PredictedSegment(body, ship, 0, ship.Period, null);
        Assert.Null(ClosestApproach.Estimate(new[] { segment }, target, ship.Period));
        Assert.Null(ClosestApproach.Estimate(Array.Empty<PredictedSegment>(), target, 0));
        double now = ship.Period * .8;
        var estimate = Assert.IsType<ApproachEstimate>(ClosestApproach.Estimate(new[] { segment }, target, now));
        Assert.InRange(estimate.Time, now, ship.Period);
    }

    [Fact]
    public void HorizonteLargo_DeclaraPresupuestoLimitado()
    {
        var body = new CelestialBody("Centro", 100, 10);
        var ship = ConicOrbit.Circular(1000, body.Mass);
        var target = new CelestialBody("Destino", 1, .01) { Parent = body, Orbit = ConicOrbit.Circular(100, body.Mass) };
        var segment = new PredictedSegment(body, ship, 0, ship.Period * 4, null);
        var estimate = Assert.IsType<ApproachEstimate>(ClosestApproach.Estimate(new[] { segment }, target, 0));
        Assert.True(estimate.ResolutionLimited);
        Assert.InRange(estimate.Distance, 899.99, 900.01);
    }
}
