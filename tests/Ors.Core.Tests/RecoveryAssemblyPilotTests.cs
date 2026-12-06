using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class RecoveryAssemblyPilotTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void ReopenedAssemblyCompletesDescentAndInflatesOnlyAfterSplash(int gridX)
    {
        var world = DefaultSolarSystem.Create();
        var body = world.Require("Earth");
        double longitude = Enumerable.Range(0, 720).Select(i => i * Math.Tau / 720)
            .First(a => world.IsWaterAt(body, a - .005) && world.IsWaterAt(body, a)
                     && world.IsWaterAt(body, a + .005));

        // Desplazar el conjunto en la rejilla no cambia los acoplamientos.
        var design = new Vessel("Piloto de recuperación V4");
        var capsuleDef = PartCatalog.Require("capsule_small");
        design.AddPart(PartCatalog.Require("heat_shield_2x1"), gridX, -1);
        design.AddPart(capsuleDef, gridX, 0);
        design.AddPart(PartCatalog.Require(CentralRecoveryModule.Id), gridX, capsuleDef.Height);
        Assert.True(design.Validate().IsValid);
        var reopened = VesselDesignStore.FromJson(VesselDesignStore.ToJson(design));
        Assert.True(reopened.Validate().IsValid);
        Assert.Equal(3, reopened.Parts.Count);
        var capsule = Assert.Single(reopened.Parts, p => p.Definition.Id == capsuleDef.Id);
        var shield = Assert.Single(reopened.Parts, p => p.Definition.Id == "heat_shield_2x1");
        var module = Assert.Single(reopened.Parts, p => p.Definition.Id == CentralRecoveryModule.Id);
        Assert.Equal(gridX, capsule.GridX);
        Assert.Equal(capsule.GridX, shield.GridX);
        Assert.Equal(capsule.GridY, shield.GridY + shield.Definition.Height);
        Assert.True(CentralRecoveryModule.Fits(module, capsule));

        var position = Vec2d.FromAngle(longitude, world.SurfaceRadiusAt(body, longitude) + 1_000);
        var velocity = CoRotation.VelocityAt(body, position) - position.Normalized * 30;
        var sim = new FlightSimulator(world, reopened, body, new OrbitalState(0, position, velocity));
        sim.RigidBody.Angle = longitude - Math.PI / 2;

        Assert.Equal(0d, ParachuteRules.EffectiveDeployedArea(sim));
        Assert.True(reopened.TryDeployParachutes(sim, out _));
        Assert.Equal(ParachutePhase.Partial, ParachuteRules.PhaseOf(sim));
        double partialArea = ParachuteRules.EffectiveDeployedArea(sim);
        Assert.True(partialArea > 0);
        bool seenFull = false;
        for (int step = 0; step < 12_000 && sim.Mode == FlightMode.Physics; step++)
        {
            if (ParachuteRules.PhaseOf(sim) == ParachutePhase.Full)
            {
                seenFull = true;
                Assert.True(ParachuteRules.EffectiveDeployedArea(sim) > partialArea);
            }
            Assert.Equal(0d, RecoveryFloatBags.Inflation(sim, capsule, 0));
            sim.AdvancePhysics(.05);
        }

        Assert.True(seenFull);
        Assert.Equal(FlightMode.Splashed, sim.Mode);
        Assert.NotNull(sim.OceanContactTime);
        Assert.True(sim.LastImpactSpeed > 0);
        Assert.True(capsule.Attached);
        Assert.True(shield.Attached);
        Assert.True(module.Attached);
        Assert.True(CentralRecoveryModule.Fits(module, capsule));
        Assert.True(RecoveryFloatBags.NeedsWideSupport(reopened, capsule));

        var bags = Enumerable.Range(0, RecoveryFloatBags.Count).ToArray();
        Assert.All(bags, i => Assert.Equal(0d, RecoveryFloatBags.Inflation(sim, capsule, i)));
        for (int step = 0; step < 26; step++) sim.AdvancePhysics(.05);
        Assert.Equal(FlightMode.Splashed, sim.Mode);
        double first = RecoveryFloatBags.Inflation(sim, capsule, bags[0]);
        double last = RecoveryFloatBags.Inflation(sim, capsule, bags[^1]);
        Assert.InRange(first, .001, .999);
        Assert.InRange(last, .001, .999);
        Assert.True(first > last);
        for (int step = 0; step < 60; step++) sim.AdvancePhysics(.05);
        Assert.All(bags, i => Assert.Equal(1d, RecoveryFloatBags.Inflation(sim, capsule, i)));

        // Al reabrir el vuelo amerizado se conserva el montaje y no se repite el inflado.
        var restored = SaveGameService.Load(
            SaveGameService.ToJson(SaveGameService.Capture(sim)), world);
        Assert.Equal(FlightMode.Splashed, restored.Mode);
        var loadedCapsule = Assert.Single(restored.Vessel.Parts, p => p.Definition.Id == capsuleDef.Id);
        var loadedModule = Assert.Single(restored.Vessel.Parts, p => p.Definition.Id == CentralRecoveryModule.Id);
        var loadedShield = Assert.Single(restored.Vessel.Parts, p => p.Definition.Id == "heat_shield_2x1");
        Assert.True(loadedShield.Attached);
        Assert.True(CentralRecoveryModule.Fits(loadedModule, loadedCapsule));
        Assert.Null(restored.OceanContactTime);
        Assert.All(bags, i => Assert.Equal(1d, RecoveryFloatBags.Inflation(restored, loadedCapsule, i)));
    }
}
