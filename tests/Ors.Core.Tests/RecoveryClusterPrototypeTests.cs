using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class RecoveryClusterPrototypeTests
{
    [Fact]
    public void NoSeAgregaAlCatalogoBaseNiSeConvierteLaPiezaEstandar()
    {
        var simple = PartCatalog.Require("parachute_2x1");
        var cluster = RecoveryClusterPrototype.Create();
        Assert.Equal(0.4, simple.DryMass);
        Assert.Equal(6d, simple.ParachuteArea);
        Assert.Null(PartCatalog.Find(cluster.Id));
        Assert.DoesNotContain(PartCatalog.All, p => p.Id == cluster.Id);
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
        var prototype = RecoveryClusterPrototype.Create();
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
        var moon = Setup("Moon", 250, 30, RecoveryClusterPrototype.Create());
        var fast = Setup("Earth", 250, 260, RecoveryClusterPrototype.Create());
        Assert.False(moon.Vessel.TryDeployParachutes(moon, out _));
        Assert.False(fast.Vessel.TryDeployParachutes(fast, out _));
        Assert.Equal(0, ParachuteRules.EffectiveDeployedArea(moon));
        Assert.Equal(0, ParachuteRules.EffectiveDeployedArea(fast));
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
