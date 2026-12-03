using Ors.Core.Numerics;
using Ors.Core.Telemetry;
using Xunit;

namespace Ors.Core.Tests;

public class FpsWarpWindowEvidenceTests
{
    [Fact]
    public void MatchingSamplesAndSimulatedAdvanceQualifyTheSameWindow()
    {
        var witness = Window(true, true, 3.0, 6.0);
        Assert.True(witness.Sustained(2, 2.0, true));
        Assert.False(witness.Sustained(3, 2.0, true));
        Assert.False(witness.Sustained(2, 2.1, true));
        Assert.False(witness.Sustained(2, 2.0, false));
        Assert.Equal(6.0, witness.SimulatedSeconds);
    }

    [Theory]
    [InlineData(false, true, 3.0, 6.0)]
    [InlineData(true, false, 3.0, 6.0)]
    [InlineData(true, true, 3.0, 3.0)]
    [InlineData(true, true, 3.0, 2.0)]
    public void FailedTeleportLostWarpOrFrozenClockCannotQualify(
        bool started, bool initialState, double first, double second)
        => Assert.False(Window(started, initialState, first, second).Sustained(2, 2.0, true));

    [Theory]
    [InlineData(0.0, 1.0, true)]    // circular; v=sqrt(mu/r)=1
    [InlineData(0.0, 0.5, false)]   // bound but periapsis below floor
    [InlineData(0.0, 1.5, false)]   // unbound
    [InlineData(1.0, 0.0, false)]   // purely radial, no viable periapsis
    [InlineData(0.9, 1.0, false)]   // measured radius is high, but orbit dips below floor
    public void OrbitGuardChecksPeriapsisAndBinding(double vx, double vy, bool expected)
        => Assert.Equal(expected, FpsWarpWindowEvidence.ClosedOrbitAbove(new Vec2d(10, 0), new Vec2d(vx, vy), 10, 8));

    private static FpsWarpWindowEvidence Window(bool started, bool initialState, double first, double second)
    {
        var witness = new FpsWarpWindowEvidence(started, 0.0);
        witness.Observe(1.0, first, initialState);
        witness.Observe(1.0, second, true);
        return witness;
    }
}
