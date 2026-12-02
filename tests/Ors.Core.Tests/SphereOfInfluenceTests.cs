using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el cambio de cuerpo central en vuelo: entrar en la esfera de
/// influencia de una luna, salir de ella y no oscilar en el borde.
///
/// Es la pieza que hace posible llegar a otro cuerpo. Sin la entrada, la nave
/// pasa de largo junto a la Luna sin que su gravedad haga nada.
/// </summary>
public class SphereOfInfluenceTests
{
    private static SolarSystem World => DefaultSolarSystem.Create();

    /// <summary>
    /// Coloca la nave cerca de la Luna, en el marco de la Tierra, con la
    /// velocidad relativa indicada respecto de la Luna.
    /// </summary>
    private static FlightSimulator NearMoon(
        double soiFactor,
        double relativeSpeed,
        bool outward,
        SolarSystem system,
        CelestialBody earth,
        CelestialBody moon)
    {
        Vec2d moonPosition = moon.SolarSystemPosition(0);
        Vec2d moonVelocity = moon.SolarSystemVelocity(0);
        Vec2d earthPosition = earth.SolarSystemPosition(0);
        Vec2d earthVelocity = earth.SolarSystemVelocity(0);

        Vec2d offset = new Vec2d(moon.SphereOfInfluence * soiFactor, 0);
        Vec2d shipAbsolute = moonPosition + offset;
        Vec2d relativeToMoon = new Vec2d(outward ? relativeSpeed : -relativeSpeed, 0);

        return new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, shipAbsolute - earthPosition, moonVelocity + relativeToMoon - earthVelocity));
    }

    [Fact]
    public void EntrarEnLaEsferaLunar_CambiaElCuerpoCentral()
    {
        var system = World;
        var earth = system.Require("Earth");
        var moon = system.Require("Moon");

        var sim = NearMoon(1.05, 2000, outward: false, system, earth, moon);
        Assert.Equal("Earth", sim.CurrentBody.CodeName);

        for (int i = 0; i < 20_000 && sim.CurrentBody.CodeName != "Moon"; i++)
        {
            sim.AdvancePhysics(0.05);
        }

        Assert.Equal("Moon", sim.CurrentBody.CodeName);
    }

    [Fact]
    public void AlEntrar_LaPosicionEsContinua()
    {
        var system = World;
        var earth = system.Require("Earth");
        var moon = system.Require("Moon");

        var sim = NearMoon(1.05, 2000, outward: false, system, earth, moon);
        Vec2d absoluteBefore = earth.SolarSystemPosition(0) + sim.RigidBody.Position;

        for (int i = 0; i < 20_000 && sim.CurrentBody.CodeName != "Moon"; i++)
        {
            sim.AdvancePhysics(0.05);
        }

        Assert.Equal("Moon", sim.CurrentBody.CodeName);

        Vec2d absoluteAfter = moon.SolarSystemPosition(sim.Time) + sim.RigidBody.Position;
        double jump = (absoluteAfter - absoluteBefore).Magnitude;

        // El salto de marco no puede mover la nave: solo cambia el origen.
        Assert.True(jump < 1.0e6, $"salto de posicion de {jump:0} m");
    }

    [Fact]
    public void SalirDeLaEsferaLunar_VuelveALaTierra()
    {
        var system = World;
        var earth = system.Require("Earth");
        var moon = system.Require("Moon");

        Vec2d moonVelocity = moon.SolarSystemVelocity(0);
        Vec2d offset = new Vec2d(moon.SphereOfInfluence * 0.95, 0);

        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            moon,
            new OrbitalState(0, offset, new Vec2d(2000, 0)));

        Assert.Equal("Moon", sim.CurrentBody.CodeName);

        for (int i = 0; i < 20_000 && sim.CurrentBody.CodeName != "Earth"; i++)
        {
            sim.AdvancePhysics(0.05);
        }

        Assert.Equal("Earth", sim.CurrentBody.CodeName);
    }

    [Fact]
    public void EnElBorde_NoOscilaEntreCuerpos()
    {
        var system = World;
        var earth = system.Require("Earth");
        var moon = system.Require("Moon");

        // Justo por fuera del margen de entrada, acercandose despacio.
        var sim = NearMoon(1.001, 10, outward: false, system, earth, moon);

        int changes = 0;
        string last = sim.CurrentBody.CodeName;

        for (int i = 0; i < 200; i++)
        {
            sim.AdvancePhysics(0.05);
            if (sim.CurrentBody.CodeName != last)
            {
                changes++;
                last = sim.CurrentBody.CodeName;
            }
        }

        // Puede entrar una vez, pero no puede ir y volver en cada paso.
        Assert.True(changes <= 1, $"cambios de cuerpo: {changes}");
    }

    [Fact]
    public void NaveEnElSuelo_PermaneceEnLaTierra()
    {
        var system = World;
        var earth = system.Require("Earth");
        double angle = TestVessels.DryAngle(system, earth);
        double terrain = system.TerrainHeightAt(earth, angle);

        var sim = new FlightSimulator(
            system,
            TestVessels.SingleStage(),
            earth,
            new OrbitalState(0, Vec2d.FromAngle(angle, earth.Radius + terrain + 1.0), Vec2d.Zero));

        sim.AdvancePhysics(2.0);

        Assert.Equal("Earth", sim.CurrentBody.CodeName);
    }
}
