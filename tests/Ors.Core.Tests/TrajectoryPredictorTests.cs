using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la prediccion por tramos: que una orbita cerrada no cambie de
/// cuerpo, que una salida encadene con el cuerpo siguiente y que la entrada en
/// la Luna se anticipe.
/// </summary>
public class TrajectoryPredictorTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    [Fact]
    public void UnaOrbitaCircular_EsUnSoloTramo()
    {
        var earth = World.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), Vec2d.Zero);
        var orbit = ConicOrbit.Circular(earth.Radius + 100_000, earth.Mass);

        var segments = TrajectoryPredictor.Predict(
            World,
            earth,
            new OrbitalState(0, orbit.PositionAt(0), orbit.VelocityAt(0)));

        Assert.Single(segments);
        Assert.Null(segments[0].NextBody);
        Assert.Equal(orbit.Period, segments[0].Duration, 3);
    }

    [Fact]
    public void UnaTrayectoriaDeEscape_EncadenaConElCuerpoPadre()
    {
        var earth = World.Require("Earth");

        // Bien por encima de la velocidad de escape.
        double radius = earth.Radius + 100_000;
        double escape = KeplerSolver.EscapeVelocity(earth.Mass, radius);

        var state = new OrbitalState(0, new Vec2d(radius, 0), new Vec2d(0, escape * 1.3));

        var segments = TrajectoryPredictor.Predict(World, earth, state);

        Assert.True(segments.Count >= 2, $"tramos: {segments.Count}");
        Assert.Equal("Earth", segments[0].Body.CodeName);
        Assert.NotNull(segments[0].NextBody);
        Assert.NotEqual("Earth", segments[0].NextBody!.CodeName);
        Assert.True(segments[0].Duration > 0);
    }

    [Fact]
    public void SalirDeLaLuna_NoPierdeElCrucePorRedondeoEnElBorde()
    {
        var earth = World.Require("Earth");
        var moon = World.Require("Moon");
        for (int i = 0; i < 32; i++)
        {
            double at = i * 173.125;
            var towardEarth = (earth.SolarSystemPosition(at) - moon.SolarSystemPosition(at))
                .Normalized.Rotate((i - 15.5) * 0.0125);
            var state = new OrbitalState(at, towardEarth * (moon.SphereOfInfluence * 0.97), towardEarth.Rotate(0.15) * 700);
            var legs = TrajectoryPredictor.Predict(World, moon, state, maxSegments: 2);
            Assert.True(legs.Count == 2, $"falta la salida de Luna para la muestra {i}");
            Assert.Same(earth, legs[0].NextBody);
            Assert.Same(earth, legs[1].Body);
            Assert.Equal(legs[0].EndTime, legs[1].StartTime);
            var crossing = legs[0].Orbit.PositionAt(legs[0].EndTime);
            Assert.InRange(Math.Abs(crossing.Magnitude - moon.SphereOfInfluence), 0.0, 0.001);
        }
    }

    [Fact]
    public void LosTramos_SonContinuosEnElTiempo()
    {
        var earth = World.Require("Earth");
        double radius = earth.Radius + 100_000;
        double escape = KeplerSolver.EscapeVelocity(earth.Mass, radius);

        var state = new OrbitalState(0, new Vec2d(radius, 0), new Vec2d(0, escape * 1.3));

        var segments = TrajectoryPredictor.Predict(World, earth, state);

        for (int i = 1; i < segments.Count; i++)
        {
            Assert.Equal(segments[i - 1].EndTime, segments[i].StartTime, 6);
            Assert.Equal(segments[i - 1].NextBody!.CodeName, segments[i].Body.CodeName);
        }
    }

    [Fact]
    public void EntrarEnLaEsferaLunar_SeAnticipa()
    {
        var earth = World.Require("Earth");
        var moon = World.Require("Moon");

        // Aproximacion a la Luna desde el marco de la Tierra.
        Vec2d moonPosition = moon.SolarSystemPosition(0);
        Vec2d moonVelocity = moon.SolarSystemVelocity(0);
        Vec2d earthPosition = earth.SolarSystemPosition(0);
        Vec2d earthVelocity = earth.SolarSystemVelocity(0);

        Vec2d offset = new Vec2d(moon.SphereOfInfluence * 1.05, 0);
        var state = new OrbitalState(
            0,
            moonPosition + offset - earthPosition,
            moonVelocity - new Vec2d(2000, 0) - earthVelocity);

        var segments = TrajectoryPredictor.Predict(World, earth, state);

        Assert.True(segments.Count >= 2, $"tramos: {segments.Count}");
        Assert.Equal("Earth", segments[0].Body.CodeName);
        Assert.Equal("Moon", segments[0].NextBody?.CodeName);
        Assert.Equal("Moon", segments[1].Body.CodeName);
    }

    [Fact]
    public void SeRespetaElMaximoDeTramos()
    {
        var earth = World.Require("Earth");
        double radius = earth.Radius + 100_000;
        double escape = KeplerSolver.EscapeVelocity(earth.Mass, radius);

        var state = new OrbitalState(0, new Vec2d(radius, 0), new Vec2d(0, escape * 1.5));

        var segments = TrajectoryPredictor.Predict(World, earth, state, maxSegments: 1);

        Assert.Single(segments);
    }

    [Fact]
    public void UnEstadoDegenerado_NoProduceTramos()
    {
        var earth = World.Require("Earth");

        var segments = TrajectoryPredictor.Predict(
            World,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius, 0), Vec2d.Zero));

        Assert.Empty(segments);
    }

    [Fact]
    public void ElTramoActual_EmpiezaEnElInstanteActual()
    {
        var earth = World.Require("Earth");
        var orbit = ConicOrbit.Circular(earth.Radius + 200_000, earth.Mass);

        var segments = TrajectoryPredictor.Predict(
            World,
            earth,
            new OrbitalState(500, orbit.PositionAt(500), orbit.VelocityAt(500)));

        Assert.Equal(500.0, segments[0].StartTime, 6);
        Assert.True(segments[0].EndTime > segments[0].StartTime);
    }
}
