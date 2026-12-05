using Ors.Core.Numerics;
using Xunit;

namespace Ors.Core.Tests;

public sealed class MapCurveSamplerTests
{
    [Theory]
    [InlineData(12)]
    [InlineData(120)]
    [InlineData(1200)]
    public void Curvatura_AumentaDetalleSinSuperarPresupuesto(double radius)
    {
        var segments = new List<(Vec2d A, Vec2d B)>();
        var report = MapCurveSampler.Draw(0, Math.Tau, t => Vec2d.FromAngle(t, radius),
            new(-2000, -2000), new(2000, 2000), (a, b) => segments.Add((a, b)));
        Assert.False(report.Limited);
        Assert.InRange(report.Samples, 1, MapCurveSampler.MaxSamples);
        Assert.Equal(segments.Count, report.Segments);
        Assert.All(segments, s =>
        {
            double length = (s.B - s.A).Magnitude;
            double sagitta = radius - Math.Sqrt(Math.Max(0, radius * radius - length * length / 4));
            Assert.InRange(sagitta, 0, MapCurveSampler.ChordTolerancePixels + 1e-8);
            Assert.InRange(length, 0, MapCurveSampler.MaxChordPixels + 1e-8);
        });
        if (radius >= 1200) Assert.True(segments.Count > 64);
    }

    [Fact]
    public void RectaConDosExtremosFuera_NoDesapareceAlCruzarElMapa()
    {
        var segments = new List<(Vec2d A, Vec2d B)>();
        var report = MapCurveSampler.Draw(0, 1, t => new Vec2d(-100 + t * 300, 50),
            Vec2d.Zero, new(100, 100), (a, b) => segments.Add((a, b)));
        Assert.True(report.Segments > 0);
        Assert.Equal(new Vec2d(0, 50), segments.First().A);
        Assert.Equal(new Vec2d(100, 50), segments.Last().B);
        Assert.All(segments, s => { Assert.InRange(s.A.X, -1e-8, 100 + 1e-8); Assert.InRange(s.B.X, -1e-8, 100 + 1e-8); });
    }

    [Fact]
    public void ProyeccionInterrumpida_NoUneTramosSinDatos()
    {
        var segments = new List<(Vec2d A, Vec2d B)>();
        MapCurveSampler.Draw(0, 1, t => t is > .4 and < .6 ? null : new Vec2d(t * 100, 50),
            Vec2d.Zero, new(100, 100), (a, b) => segments.Add((a, b)));
        Assert.Contains(segments, s => s.B.X <= 40);
        Assert.Contains(segments, s => s.A.X >= 60);
        Assert.All(segments, s => Assert.True(s.B.X <= 40 || s.A.X >= 60));
    }

    [Fact]
    public void ZoomExtremo_DeclaraLimiteSinBucleNiCoordenadasFuera()
    {
        var report = MapCurveSampler.Draw(0, Math.Tau, t => Vec2d.FromAngle(t, 1e8),
            new(-1e9, -1e9), new(1e9, 1e9), (_, _) => { });
        Assert.True(report.Limited);
        Assert.Equal(MapCurveSampler.MaxSamples, report.Samples);
        Assert.InRange(report.Segments, 1, MapCurveSampler.SeedSegments * (1 << MapCurveSampler.MaxDepth));
    }
}
