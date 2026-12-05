using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class GroundImpactBagTests
{
    [Fact]
    public void MismoDescensoTerreno_ConsumoUnaVezYMenosDanoSinCambiarLaVelocidadMedida()
    {
        var world = new SolarSystem { Name = "Prueba de contacto seco" };
        var body = world.Add("Suelo", 100_000, 9.8);
        world.Seal();
        var armed = new GroundImpactBag();
        var deployed = new GroundImpactBag();
        Assert.True(deployed.TryDeploy());
        var baseline = Drop(world, body, 0, null);
        var folded = Drop(world, body, 0, armed);
        var cushioned = Drop(world, body, 0, deployed);
        Assert.Equal(FlightMode.Landed, baseline.Mode);
        Assert.Equal(FlightMode.Landed, cushioned.Mode);
        Assert.Equal(baseline.LastImpactSpeed, cushioned.LastImpactSpeed, 9);
        Assert.Equal(baseline.RigidBody.Position, cushioned.RigidBody.Position);
        Assert.Equal(Vec2d.Zero, cushioned.RigidBody.Velocity);
        Assert.Equal(baseline.Vessel.Parts.Single().Integrity, folded.Vessel.Parts.Single().Integrity);
        Assert.True(cushioned.Vessel.Parts.Single().Integrity > baseline.Vessel.Parts.Single().Integrity);
        Assert.Equal(GroundImpactBagState.Armed, armed.State);
        Assert.Equal(GroundImpactBagState.Spent, deployed.State);
        Assert.False(deployed.TryDeploy());
        var second = Drop(world, body, 0, deployed);
        Assert.Equal(baseline.Vessel.Parts.Single().Integrity, second.Vessel.Parts.Single().Integrity);
    }

    [Fact]
    public void MismaCapsulaEnAgua_NoConsumeNiAmortigua()
    {
        var world = DefaultSolarSystem.Create();
        var body = world.Require("Earth");
        double longitude = Enumerable.Range(0, 720).Select(i => i * Math.Tau / 720)
            .First(angle => world.IsWaterAt(body, angle));
        var bag = new GroundImpactBag();
        Assert.True(bag.TryDeploy());
        var baseline = Drop(world, body, longitude, null);
        var withBag = Drop(world, body, longitude, bag);
        Assert.Equal(FlightMode.Splashed, baseline.Mode);
        Assert.Equal(FlightMode.Splashed, withBag.Mode);
        Assert.Equal(baseline.LastImpactSpeed, withBag.LastImpactSpeed, 9);
        Assert.Equal(baseline.RigidBody.Position, withBag.RigidBody.Position);
        Assert.Equal(baseline.RigidBody.Velocity, withBag.RigidBody.Velocity);
        Assert.Equal(baseline.OceanImmersion, withBag.OceanImmersion);
        Assert.Equal(GroundImpactBagState.Deployed, bag.State);
    }

    [Fact]
    public void NarizContraSueloOContactoSaliente_NoConsume()
    {
        var bag = new GroundImpactBag();
        Assert.True(bag.TryDeploy());
        var normal = new Vec2d(1, 0);
        Assert.False(bag.TryConsume(false, normal, -normal, -normal));
        Assert.False(bag.TryConsume(false, normal, normal, normal));
        Assert.False(bag.TryConsume(false, normal, normal, new Vec2d(0, 7)));
        Assert.Equal(GroundImpactBagState.Deployed, bag.State);
        Assert.Equal(new Vec2d(-3, 7), GroundImpactBag.CushionedVelocity(new Vec2d(-5, 7), normal));
    }

    private static FlightSimulator Drop(SolarSystem world, CelestialBody body, double angle, GroundImpactBag? bag)
    {
        var vessel = new Vessel("Cápsula de banco");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        double radius = world.SurfaceRadiusAt(body, angle);
        Vec2d position = Vec2d.FromAngle(angle, radius + .05);
        var sim = new FlightSimulator(world, vessel, body, new OrbitalState(0, position,
            TestVessels.SurfaceVelocity(body, position) - Vec2d.FromAngle(angle, 4)));
        sim.ImpactBagForAudit = bag;
        sim.RigidBody.Angle = angle - Math.PI / 2;
        for (int step = 0; step < 60 && sim.LastContact is null; step++)
            sim.AdvancePhysics(1.0 / 60);
        return sim;
    }
}
