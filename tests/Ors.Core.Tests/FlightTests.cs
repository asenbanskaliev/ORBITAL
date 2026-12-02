using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el simulador de vuelo completo: caida libre, aterrizaje, choque,
/// propagacion sobre rieles y un ascenso real a orbita con un cohete de dos
/// etapas. La prueba de ascenso es la que demuestra que el conjunto funciona:
/// no alcanza con que cada formula este bien por separado.
/// </summary>
public class FlightTests
{
    private static SolarSystem Default => DefaultSolarSystem.Create();

    [Fact]
    public void CaidaLibreEnElVacio_AceleraConLaGravedadLocal()
    {
        var system = Default;
        var earth = system.Require("Earth");
        var vessel = TestVessels.SingleStage();

        double radius = earth.Radius + 200_000.0;
        var sim = new FlightSimulator(system, vessel, earth, new OrbitalState(0, new Vec2d(radius, 0), Vec2d.Zero));

        sim.AdvancePhysics(10.0);

        // A 200 km la gravedad es 3.67 m/s^2: en 10 s la velocidad ronda 37 m/s.
        Assert.InRange(sim.Speed, 30.0, 45.0);
        Assert.True(sim.VerticalSpeed < 0, "deberia estar cayendo");
        Assert.True(sim.RigidBody.Position.Magnitude < radius);
    }

    [Fact]
    public void ImpactoAVelocidadAlta_DestruyeLaNave()
    {
        var system = Default;
        var earth = system.Require("Earth");
        var vessel = TestVessels.SingleStage();

        double angle = TestVessels.DryAngle(system, earth);
        double terrain = system.TerrainHeightAt(earth, angle);
        double radius = earth.Radius + terrain + 200.0;
        var sim = new FlightSimulator(system, vessel, earth, new OrbitalState(0, Vec2d.FromAngle(angle, radius), Vec2d.Zero));

        var result = sim.AdvancePhysics(30.0);

        Assert.True(result.Crashed, "una caida de 200 m tiene que destruir la nave");
        Assert.Equal(FlightMode.Destroyed, sim.Mode);
        Assert.True(result.ImpactSpeed > 9.0);
    }

    [Fact]
    public void DescensoSuave_TerminaApoyadaEnElTerreno()
    {
        var system = Default;
        var earth = system.Require("Earth");
        var vessel = TestVessels.SingleStage();

        double angle = TestVessels.DryAngle(system, earth);
        double terrain = system.TerrainHeightAt(earth, angle);
        double radius = earth.Radius + terrain + 1.0;
        Vec2d position = Vec2d.FromAngle(angle, radius);

        // La nave arranca acompañando la rotacion de la Tierra: es un descenso
        // vertical sobre el suelo, no una nave quieta contra un suelo que pasa.
        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, position, TestVessels.SurfaceVelocity(earth, position)));

        var result = sim.AdvancePhysics(10.0);

        Assert.True(result.Landed, "un descenso de 1 m tiene que aterrizar, no destruir");
        Assert.Equal(FlightMode.Landed, sim.Mode);
        Assert.Equal(0.0, sim.Speed, 9);
    }

    [Fact]
    public void OrbitaCircularEnFisica_SeMantieneEstable()
    {
        var system = Default;
        var earth = system.Require("Earth");
        var vessel = TestVessels.SingleStage();
        var sim = new FlightSimulator(system, vessel, earth, new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), Vec2d.Zero));

        sim.SetOrbit(100_000);
        double radius = sim.RigidBody.Position.Magnitude;

        sim.AdvancePhysics(20.0);

        Assert.InRange(sim.RigidBody.Position.Magnitude - radius, -10.0, 10.0);
    }

    [Fact]
    public void Rieles_UnPeriodoCompletoVuelveAlPuntoDePartida()
    {
        var system = Default;
        var earth = system.Require("Earth");
        var vessel = TestVessels.SingleStage();
        var sim = new FlightSimulator(system, vessel, earth, new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), Vec2d.Zero));

        sim.SetOrbit(100_000);
        var start = sim.RigidBody.Position;
        double period = sim.CurrentOrbit!.Period;

        sim.Warp.SetIndex(4); // 5x, primer escalon de rieles
        Assert.False(sim.Warp.IsPhysicsMode);

        sim.Advance(period / 5.0);

        Assert.Equal(start.X, sim.RigidBody.Position.X, 0);
        Assert.Equal(start.Y, sim.RigidBody.Position.Y, 0);
        Assert.Equal(period, sim.Time, 3);
    }

    [Fact]
    public void SepararEnVuelo_ReduceLaMasaDelCuerpoRigido()
    {
        var system = Default;
        var earth = system.Require("Earth");
        var vessel = TestVessels.TwoStage();

        double angle = TestVessels.DryAngle(system, earth);
        double terrain = system.TerrainHeightAt(earth, angle);
        double radius = earth.Radius + terrain + 0.5;
        var sim = new FlightSimulator(system, vessel, earth, new OrbitalState(0, Vec2d.FromAngle(angle, radius), Vec2d.Zero));

        double massBefore = sim.RigidBody.Mass;
        vessel.AdvanceStage();
        sim.RefreshMass();

        Assert.True(sim.RigidBody.Mass < massBefore);
        Assert.Equal(vessel.TotalMass, sim.RigidBody.Mass, 9);
    }

    [Fact]
    public void Ascenso_CoheteDeDosEtapas_AlcanzaOrbita()
    {
        var system = Default;
        var earth = system.Require("Earth");
        var vessel = TestVessels.TwoStage();

        double angle = TestVessels.DryAngle(system, earth);
        double terrain = system.TerrainHeightAt(earth, angle);
        var sim = new FlightSimulator(
            system,
            vessel,
            earth,
            new OrbitalState(0, Vec2d.FromAngle(angle, earth.Radius + terrain + 0.5), Vec2d.Zero));

        const double dt = 0.02;
        double maxAltitude = 0;
        // Con el Hawk real (120 tf) sobre 68,18 t el giro por defecto, que llega
        // a 40 km, todavia deja el ascenso casi vertical cuando se alcanza el
        // apoapsis objetivo: la nave llega al coast con poco avance horizontal
        // y la circularizacion se queda sin combustible en una orbita suborbital
        // muy empinada. Bajar el fin del giro a 20 km conserva el mismo perfil
        // (vertical, giro progresivo, coast, circularizacion) y el cohete entra
        // en orbita con la etapa superior.
        var guidance = new AscentGuidance { TargetAltitude = 100_000.0, TurnEndAltitude = 20_000.0 };

        for (int step = 0; step < 60_000 && !guidance.OrbitReached; step++)
        {
            guidance.Update(sim);
            var result = sim.Advance(dt);

            Assert.False(result.Crashed,
                $"la nave se destruyo a {sim.AltitudeAboveSeaLevel:0} m con {sim.Speed:0} m/s");

            maxAltitude = System.Math.Max(maxAltitude, sim.AltitudeAboveSeaLevel);
        }

        Assert.True(guidance.OrbitReached,
            $"no se alcanzo orbita: fase {guidance.Phase}, altura maxima {maxAltitude:0} m, " +
            $"apoapsis {guidance.LastApoapsis:0} m, periapsis {guidance.LastPeriapsis:0} m, " +
            $"delta-v restante {vessel.DeltaV:0} m/s");

        // La etapa inferior tiene que haberse separado en vuelo.
        Assert.Equal(1, vessel.ActiveStageIndex);

        var orbit = sim.CurrentOrbit;
        Assert.NotNull(orbit);
        Assert.True(orbit!.Periapsis > earth.Radius + 35_000.0,
            $"periapsis dentro de la atmosfera: {orbit.Periapsis - earth.Radius:0} m");
        Assert.True(orbit.Apoapsis < earth.Radius + 600_000.0,
            $"la orbita se fue demasiado alto: {orbit.Apoapsis - earth.Radius:0} m");
    }
}
