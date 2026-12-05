using Ors.Core.Numerics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public class SolarChartEphemerisTests
{
    // JPL Horizons, centros de planeta 199…899 respecto al Sol 500@10,
    // estados geométricos, UA, eclíptica J2000, JD TDB 2461041.5 y 2461071.5.
    // URL base: https://ssd.jpl.nasa.gov/api/horizons.api
    // EPHEM_TYPE=VECTORS; TLIST=2461041.5 2461071.5; REF_PLANE=ECLIPTIC;
    // REF_SYSTEM=ICRF; OUT_UNITS=AU-D; VEC_TABLE=2; CSV_FORMAT=YES; OBJ_DATA=NO.
    // Para «Earth» la tabla aproximada usa el baricentro Tierra-Luna, mientras
    // que el control Horizons usa 399; el margen contempla esa diferencia.
    [Theory]
    [InlineData("Mercury", 0, -0.215201304, -0.409207616, 0.006, 2e-05)]
    [InlineData("Mercury", 30, 0.348439654, -0.166801730, 0.006, 2e-05)]
    [InlineData("Venus", 0, 0.088877250, -0.721762382, 0.006, 4e-05)]
    [InlineData("Venus", 30, 0.591612676, -0.422548359, 0.006, 4e-05)]
    [InlineData("Earth", 0, -0.174281481, 0.967758920, 0.008, 6e-05)]
    [InlineData("Earth", 30, -0.643053052, 0.746341233, 0.008, 6e-05)]
    [InlineData("Mars", 0, 0.340579677, -1.387002016, 0.018, 0.00032)]
    [InlineData("Mars", 30, 0.741797893, -1.188781410, 0.018, 0.00032)]
    [InlineData("Jupiter", 0, -1.694003693, 4.928882359, 0.03, 0.004)]
    [InlineData("Jupiter", 30, -1.909263796, 4.861225774, 0.03, 0.004)]
    [InlineData("Saturn", 0, 9.507341652, 0.257739040, 0.12, 0.004)]
    [InlineData("Saturn", 30, 9.491981658, 0.424628002, 0.12, 0.004)]
    [InlineData("Uranus", 0, 9.880310930, 16.800012124, 0.018, 0.008)]
    [InlineData("Uranus", 30, 9.777342568, 16.854016230, 0.018, 0.008)]
    [InlineData("Neptune", 0, 29.872122359, 0.518938344, 0.017, 0.0035)]
    [InlineData("Neptune", 30, 29.869520073, 0.613644440, 0.017, 0.0035)]
    public void ApproximatePositionsAgreeWithHorizons(
        string body, int day, double x, double y, double angularTolerance, double radialTolerance)
    {
        Assert.True(SolarChartEphemeris.TryPosition(body, day * SolarChartEphemeris.SecondsPerDay, out var actual));
        double expectedAngle = Math.Atan2(y, x);
        double actualAngle = Math.Atan2(actual.Y, actual.X);
        double error = Math.Abs(Math.IEEERemainder(actualAngle - expectedAngle, 2 * Math.PI)) * 180 / Math.PI;
        Assert.InRange(error, 0, angularTolerance);
        double expectedRadius = Math.Sqrt(x * x + y * y);
        double actualRadius = Math.Sqrt(actual.X * actual.X + actual.Y * actual.Y);
        Assert.InRange(Math.Abs(actualRadius - expectedRadius), 0, radialTolerance);
    }

    [Fact]
    public void RangeAndUnsupportedBodiesDoNotFabricatePositions()
    {
        Assert.True(SolarChartEphemeris.TryPosition("Sun", 0, out var sun));
        Assert.Equal(Vec2d.Zero, sun);
        Assert.True(SolarChartEphemeris.TryPosition("Earth", SolarChartEphemeris.MinimumElapsedSeconds, out _));
        Assert.False(SolarChartEphemeris.TryPosition("Earth", SolarChartEphemeris.MinimumElapsedSeconds - 1, out _));
        Assert.False(SolarChartEphemeris.TryPosition("Earth", SolarChartEphemeris.EndElapsedSeconds, out _));
        Assert.False(SolarChartEphemeris.TryPosition("Earth", double.NaN, out _));
        Assert.False(SolarChartEphemeris.TryPosition("Earth", double.PositiveInfinity, out _));
        Assert.False(SolarChartEphemeris.TryPosition("Moon", 0, out _));
        Assert.False(SolarChartEphemeris.TryOrbitPoint("Sun", 0, 0, out _));
        Assert.False(SolarChartEphemeris.TryOrbitPoint("Mars", 0, double.NaN, out _));
    }

    [Fact]
    public void ProjectedOrbitClosesAndHasTheSunAtAFocusBeforeProjection()
    {
        Assert.True(SolarChartEphemeris.TryOrbitPoint("Mercury", 0, 0, out var near));
        Assert.True(SolarChartEphemeris.TryOrbitPoint("Mercury", 0, Math.PI, out var far));
        Assert.True(SolarChartEphemeris.TryOrbitPoint("Mercury", 0, 2 * Math.PI, out var end));
        Assert.True(SolarChartEphemeris.TryPosition("Mercury", 0, out var planet));

        // Los dos ápsides siguen en lados opuestos del Sol tras la proyección lineal.
        Assert.InRange(Math.Abs(near.X * far.Y - near.Y * far.X), 0, 1e-14);
        Assert.True(near.X * far.X + near.Y * far.Y < 0);
        Assert.InRange((near - end).Magnitude, 0, 1e-14);

        // Al muestrear la misma curva, debe haber un punto próximo al planeta.
        double closest = double.PositiveInfinity;
        for (int i = 0; i < 720; i++)
        {
            Assert.True(SolarChartEphemeris.TryOrbitPoint("Mercury", 0, 2 * Math.PI * i / 720, out var p));
            closest = Math.Min(closest, (planet - p).Magnitude);
        }
        Assert.InRange(closest, 0, 0.0018);
    }
}
