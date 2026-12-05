using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>Dispersión reproducible de contactos suaves, sin tocar la pose en vuelo.</summary>
public sealed class ContactDispersionTests
{
    [Theory]
    [InlineData("Suelo", false, 27101)]
    [InlineData("Earth", true, 27102)]
    [InlineData("Moon", false, 27103)]
    public void Contactos_128SemillasSeRepitenYPublicanElImpactoReal(string name, bool water, int seed)
    {
        SolarSystem world;
        CelestialBody body;
        if (name == "Moon")
        {
            world = DefaultSolarSystem.Create();
            body = world.Require("Moon");
        }
        else
        {
            world = new SolarSystem();
            body = world.Add(name, 100000, 9.8);
            if (water)
            {
                body.SeaLevel = 720;
                body.RotationPeriod = 86400;
                body.Atmosphere = new AtmosphereModel { Height = 7500, SurfaceDensity = .001 };
            }
            world.Seal();
        }
        double angle = water ? .18 : TestVessels.DryAngle(world, body);
        Assert.Equal(water, world.IsWaterAt(body, angle));
        var random = new Random(seed);
        for (int i = 0; i < 128; i++)
        {
            double height = .4 + 1.2 * random.NextDouble();
            double speed = .1 + 1.1 * random.NextDouble();
            var first = Run(world, body, angle, height, speed, water, seed, i);
            var replay = Run(world, body, angle, height, speed, water, seed, i);
            Assert.Equal(first, replay);
        }
    }

    private static FlightContactReport Run(SolarSystem world, CelestialBody body,
        double angle, double height, double speed, bool water, int seed, int index)
    {
        var vessel = new Vessel("Cápsula de prueba");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        double surface = world.SurfaceRadiusAt(body, angle);
        var position = Vec2d.FromAngle(angle, surface + height);
        var velocity = TestVessels.SurfaceVelocity(body, position) - position.Normalized * speed;
        var sim = new FlightSimulator(world, vessel, body, new OrbitalState(0, position, velocity));
        sim.RigidBody.Angle = angle - Math.PI / 2;
        double nominal = sim.CrashSpeed * (water ? body.WaterImpactMultiplier : 1);
        Assert.Null(sim.LastContact);
        for (int step = 0; step < 500 && sim.Mode == FlightMode.Physics; step++)
            sim.AdvancePhysics(.02);
        FlightMode expected = water ? FlightMode.Splashed : FlightMode.Landed;
        Assert.True(sim.Mode == expected,
            $"semilla={seed} caso={index} altura={height:R} velocidad={speed:R} modo={sim.Mode}");
        var report = Assert.IsType<FlightContactReport>(sim.LastContact);
        Assert.Equal(expected, report.Outcome);
        Assert.Equal(body.CodeName, report.BodyCode);
        Assert.Equal(water, report.IsWater);
        Assert.Equal(nominal, report.NominalTolerance, 10);
        Assert.Equal(nominal * FlightSimulator.CatastrophicImpactFactor, report.CatastrophicTolerance, 10);
        Assert.Equal(sim.LastImpactSpeed, report.ImpactSpeed);
        Assert.False(report.DamageDisabled);
        Assert.InRange(report.ImpactSpeed, .1, 8);
        Assert.InRange(report.Time, 0, sim.Time);
        Assert.True(MathUtil.IsFinite(sim.RigidBody.Position));
        Assert.True(MathUtil.IsFinite(sim.RigidBody.Velocity));
        sim.AdvancePhysics(.02);
        Assert.Equal(report, sim.LastContact);
        sim.RestoreState(sim.Time, sim.RigidBody.Position, sim.RigidBody.Velocity,
            sim.RigidBody.Angle, sim.Mode, 0);
        Assert.Null(sim.LastContact);
        return report;
    }
}
