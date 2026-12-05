using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class SystemFlightPathTests
{
    [Fact]
    public void TiempoAvanzado_RecortaLoPasadoSinAlterarLaPrediccion()
    {
        var world = DefaultSolarSystem.Create();
        var earth = world.Require("Earth");
        var circular = ConicOrbit.Circular(earth.Radius + 100_000, earth.Mass);
        var segment = Assert.Single(TrajectoryPredictor.Predict(world, earth, circular.Origin));
        double now = (segment.StartTime + segment.EndTime) * .5;
        Assert.True(SystemFlightPath.TrySlice(segment, now, out var slice));
        Assert.Equal(now, slice.Start);
        Assert.Equal(segment.EndTime, slice.End);
        Assert.True(SystemFlightPath.PositionInFocus(slice, earth, now).IsApproximately(segment.Orbit.PositionAt(now), .01));
        Assert.Null(SystemFlightPath.NextInfluence(slice));
        Assert.False(SystemFlightPath.TrySlice(segment, segment.EndTime, out _));
    }

    [Fact]
    public void InfluenciaLunar_UsaElMismoInstanteYUneDosMarcos()
    {
        var world = DefaultSolarSystem.Create();
        var earth = world.Require("Earth");
        var moon = world.Require("Moon");
        const double now = 0;
        var state = new OrbitalState(now,
            moon.SolarSystemPosition(now) - earth.SolarSystemPosition(now) + new Vec2d(moon.SphereOfInfluence * 1.05, 0),
            moon.SolarSystemVelocity(now) - earth.SolarSystemVelocity(now) - new Vec2d(2000, 0));
        var segments = TrajectoryPredictor.Predict(world, earth, state);
        Assert.True(segments.Count >= 2);
        Assert.True(SystemFlightPath.TrySlice(segments[0], now, out var before));
        Assert.True(SystemFlightPath.TrySlice(segments[1], now, out var after));
        var marker = SystemFlightPath.NextInfluence(before);
        Assert.NotNull(marker);
        var (nextBody, eventTime) = marker.Value;
        Assert.Same(moon, nextBody);
        Assert.Equal(after.Start, eventTime, 6);
        Assert.True(SystemFlightPath.PositionInFocus(before, earth, eventTime)
            .IsApproximately(SystemFlightPath.PositionInFocus(after, earth, eventTime), .1));
        var moonFocus = SystemFlightPath.PositionInFocus(before, moon, eventTime);
        Assert.Equal(moon.SphereOfInfluence * CelestialBody.SphereOfInfluenceEntryMargin, moonFocus.Magnitude, 2);
    }

    [Fact]
    public void Movimiento_SeExpresaRespectoAlFocoYNoAlMorro()
    {
        var world = DefaultSolarSystem.Create();
        var earth = world.Require("Earth");
        var moon = world.Require("Moon");
        const double now = 108_000;
        var local = new Vec2d(145, -212);
        Assert.Equal(local, SystemFlightPath.VelocityInFocus(moon, moon, local, now));
        Assert.True(SystemFlightPath.VelocityInFocus(moon, earth, local, now)
            .IsApproximately(moon.SolarSystemVelocity(now) - earth.SolarSystemVelocity(now) + local));
        Assert.NotEqual(local, SystemFlightPath.VelocityInFocus(moon, earth, local, now));
    }
}
