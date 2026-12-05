using Ors.Core.Career;
using Ors.Core.Persistence;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class CentralRecoveryModuleTests
{
    [Fact]
    public void SeRegistraUnaSolaVezSinConvertirLaPiezaEstandar()
    {
        var simple = PartCatalog.Require("parachute_2x1");
        var cluster = PartCatalog.Require(CentralRecoveryModule.Id);
        Assert.Equal(0.4, simple.DryMass);
        Assert.Equal(6d, simple.ParachuteArea);
        Assert.Same(cluster, PartCatalog.Find(cluster.Id));
        Assert.Single(PartCatalog.All, p => p.Id == cluster.Id);
        Assert.Equal(simple.DryMass * 3d, cluster.DryMass);
        Assert.Equal(simple.ParachuteArea * 3d, cluster.ParachuteArea);
        Assert.Equal(simple.Width, cluster.Width);
        Assert.Equal(simple.Height, cluster.Height);
    }

    [Theory]
    [InlineData(250d, ParachutePhase.Full)]
    [InlineData(1000d, ParachutePhase.Partial)]
    public void EquivaleAUnaCargaDeIgualAreaYMasaSinCambiarLaIntegracion(double altitude, ParachutePhase phase)
    {
        var simple = PartCatalog.Require("parachute_2x1");
        var prototype = PartCatalog.Require(CentralRecoveryModule.Id);
        var equivalent = simple with { DryMass = simple.DryMass * 3d, ParachuteArea = simple.ParachuteArea * 3d };
        var experimental = Setup("Earth", altitude, 30, prototype);
        var control = Setup("Earth", altitude, 30, equivalent);
        Assert.True(experimental.Vessel.TryDeployParachutes(experimental, out _));
        Assert.True(control.Vessel.TryDeployParachutes(control, out _));
        Assert.Equal(phase, ParachuteRules.PhaseOf(experimental));
        Assert.Equal(control.Vessel.TotalMass, experimental.Vessel.TotalMass, 9);
        Assert.Equal(ParachuteRules.EffectiveDeployedArea(control), ParachuteRules.EffectiveDeployedArea(experimental), 9);
        for (int i = 0; i < 2800 && experimental.Mode == FlightMode.Physics; i++)
        {
            experimental.AdvancePhysics(.025);
            control.AdvancePhysics(.025);
            Assert.Equal(control.Mode, experimental.Mode);
            Assert.Equal(control.RigidBody.Position.X, experimental.RigidBody.Position.X, 8);
            Assert.Equal(control.RigidBody.Position.Y, experimental.RigidBody.Position.Y, 8);
            Assert.Equal(control.RigidBody.Velocity.X, experimental.RigidBody.Velocity.X, 8);
            Assert.Equal(control.RigidBody.Velocity.Y, experimental.RigidBody.Velocity.Y, 8);
        }
        Assert.Equal(control.Mode, experimental.Mode);
        Assert.Equal(control.LastImpactSpeed, experimental.LastImpactSpeed, 9);
    }

    [Fact]
    public void RespetaVacioYLaMismaVentanaDeDespliegue()
    {
        var moon = Setup("Moon", 250, 30, PartCatalog.Require(CentralRecoveryModule.Id));
        var fast = Setup("Earth", 250, 260, PartCatalog.Require(CentralRecoveryModule.Id));
        Assert.False(moon.Vessel.TryDeployParachutes(moon, out _));
        Assert.False(fast.Vessel.TryDeployParachutes(fast, out _));
        Assert.Equal(0, ParachuteRules.EffectiveDeployedArea(moon));
        Assert.Equal(0, ParachuteRules.EffectiveDeployedArea(fast));
    }

    [Fact]
    public void LaCompraYLaCopiaConservanUnaUnidadYPinturaSinCambiarLaBasica()
    {
        var career = CareerRules.NewCareer();
        Assert.True(CareerRules.IsUnlocked(career, "parachute_2x1"));
        Assert.False(CareerRules.IsUnlocked(career, CentralRecoveryModule.Id));
        double funds = career.Funds;
        Assert.True(CareerRules.Buy(career, CentralRecoveryModule.Id).Success);
        Assert.Equal(funds - CareerRules.PriceOf(CentralRecoveryModule.Id), career.Funds);
        Assert.False(CareerRules.Buy(career, CentralRecoveryModule.Id).Success);
        Assert.Equal(funds - CareerRules.PriceOf(CentralRecoveryModule.Id), career.Funds);

        Vessel original = Setup("Earth", 250, 30, PartCatalog.Require(CentralRecoveryModule.Id)).Vessel;
        PartInstance pack = Assert.Single(original.Parts, p => p.Definition.Id == CentralRecoveryModule.Id);
        pack.CustomColor = new PartColor(74, 112, 150);
        Vessel loaded = VesselDesignStore.FromJson(VesselDesignStore.ToJson(original));
        PartInstance restored = Assert.Single(loaded.Parts, p => p.Definition.Id == CentralRecoveryModule.Id);
        Assert.Equal(pack.CustomColor, restored.CustomColor);
        Assert.Equal(pack.Definition.ParachuteArea, restored.Definition.ParachuteArea);
        Assert.True(loaded.Validate().IsValid);
    }

    [Theory]
    [InlineData(0, 0, 0, true)]
    [InlineData(1, 0, 0, false)]
    [InlineData(0, 1, 0, false)]
    [InlineData(0, 0, 2, false)]
    public void SoloSeValidaElMorroSinDestruirElBorrador(int dx, int dy, int rotation, bool valid)
    {
        var v = new Vessel("Banco civil");
        v.AddPart(PartCatalog.Require("capsule_small"), -1, 0);
        v.AddPart(PartCatalog.Require(CentralRecoveryModule.Id), -1 + dx, 2 + dy, rotation);
        Assert.Equal(valid, v.Validate().IsValid);
        var recovered = VesselDesignStore.FromJson(VesselDesignStore.ToJson(v));
        Assert.Equal(valid, recovered.Validate().IsValid);
        Assert.Equal(2, recovered.Parts.Count);
    }

    [Fact]
    public void LaPartidaDeVueloReabreConElModuloAunUnidoTrasSepararLaEtapa()
    {
        SolarSystem world = DefaultSolarSystem.Create();
        CelestialBody earth = world.Require("Earth");
        Vessel vessel = SampleVessel.TwoStage();
        PartInstance cabin = Assert.Single(vessel.Parts, p => p.Definition.Id == "capsule_small");
        foreach (PartInstance chute in vessel.Parts.Where(p => p.Definition.Id == "parachute_2x1").ToArray())
            vessel.RemovePart(chute.Id);
        var module = vessel.AddPart(PartCatalog.Require(CentralRecoveryModule.Id),
            cabin.GridX, cabin.GridY + cabin.Definition.Height);
        Assert.True(vessel.Validate().IsValid);
        var sim = new FlightSimulator(world, vessel, earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), new Vec2d(0, 1500)));
        Assert.True(sim.SeparateStage().Separated);
        Assert.True(module.Attached);
        FlightSimulator loaded = SaveGameService.Load(
            SaveGameService.ToJson(SaveGameService.Capture(sim)), world);
        PartInstance restoredPack = Assert.Single(loaded.Vessel.Parts, p => p.Definition.Id == CentralRecoveryModule.Id);
        PartInstance restoredCabin = Assert.Single(loaded.Vessel.Parts, p => p.Definition.Id == "capsule_small");
        Assert.True(CentralRecoveryModule.Fits(restoredPack, restoredCabin));
        Assert.Equal(18d, restoredPack.Definition.ParachuteArea);
        Assert.Equal(vessel.ActiveStageIndex, loaded.Vessel.ActiveStageIndex);
        Assert.Equal(vessel.TotalMass, loaded.Vessel.TotalMass, 9);
        Assert.Equal(sim.RigidBody.Position, loaded.RigidBody.Position);
    }

    private static FlightSimulator Setup(string name, double height, double speed, PartDefinition pack)
    {
        var system = DefaultSolarSystem.Create();
        var earth = system.Require("Earth");
        var body = system.Require(name);
        double angle = Enumerable.Range(0, 720).Select(i => i * Math.Tau / 720)
            .First(c => system.IsWaterAt(earth, c));
        var pos = Vec2d.FromAngle(angle, system.SurfaceRadiusAt(body, angle) + height);
        var ship = new Vessel("Banco central de recuperación");
        ship.AddPart(PartCatalog.Require("heat_shield_2x1"), -1, -1);
        ship.AddPart(PartCatalog.Require("capsule_small"), -1, 0);
        ship.AddPart(pack, -1, 2);
        var sim = new FlightSimulator(system, ship, body,
            new OrbitalState(0, pos, CoRotation.VelocityAt(body, pos) + Vec2d.FromAngle(angle, -speed)));
        sim.RigidBody.Angle = angle - Math.PI / 2;
        return sim;
    }
}
