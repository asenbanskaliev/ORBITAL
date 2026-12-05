using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

public sealed class PropulsionOrientationAuditTests
{
    [Theory]
    [InlineData("engine_hawk", 0, 0, 1)]
    [InlineData("engine_hawk", 1, -1, 0)]
    [InlineData("engine_hawk", 2, 0, -1)]
    [InlineData("engine_hawk", 3, 1, 0)]
    [InlineData("booster_solid_1x2", 0, 0, 1)]
    [InlineData("booster_solid_1x2", 1, -1, 0)]
    [InlineData("booster_solid_1x2", 2, 0, -1)]
    [InlineData("booster_solid_1x2", 3, 1, 0)]
    public void CuartosDeGiro_MantienenElContratoNormalYSeAplicanEnElBanco(
        string partId, int quarter, int x, int y)
    {
        Vessel vessel = new("Banco de orientación");
        var engine = vessel.AddPart(PartCatalog.Require(partId), 0, 0, quarter);
        double tankY = GridRect.Of(engine).MaxY;
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, tankY);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, tankY + 4);
        vessel.SetEngines(true);
        Assert.True(engine.EngineOn);

        RigidBody2D body = Body(vessel);
        vessel.ApplyThrust(body, 1);
        double force = body.AccumulatedForce.Magnitude;
        Assert.True(force > 0);
        Assert.Equal(0d, body.AccumulatedForce.X, 8);
        Assert.Equal(force, body.AccumulatedForce.Y, 8);
        body.ClearForces();
        body.Angle = .41;
        vessel.ApplyThrust(body, 1, 0, respectPartRotation: true);
        AssertVector(new Vec2d(x * force, y * force).Rotate(body.Angle), body.AccumulatedForce);
        Assert.Equal(0d, engine.GimbalAngle, 8);
        Assert.Equal(quarter, engine.Rotation);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void CardanLocal_SumaParIncrementalEnElSentidoSolicitado(int quarter)
    {
        Vessel vessel = new("Banco del cardán");
        var engine = vessel.AddPart(PartCatalog.Require("engine_hawk"), -1, 0, quarter);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
        vessel.SetEngines(true);
        Assert.True(engine.EngineOn);
        Assert.True(engine.Definition.HasGimbal);

        RigidBody2D body = Body(vessel);
        vessel.ApplyThrust(body, 1, 0, respectPartRotation: true);
        double neutral = body.AccumulatedTorque;
        body.ClearForces();
        vessel.ApplyThrust(body, 1, .1, respectPartRotation: true);
        Assert.True(body.AccumulatedTorque > neutral);
        Assert.InRange(System.Math.Abs(engine.GimbalAngle), 1e-8, engine.Definition.GimbalRange);
        body.ClearForces();
        vessel.ApplyThrust(body, 1, -.1, respectPartRotation: true);
        Assert.True(body.AccumulatedTorque < neutral);
    }

    [Fact]
    public void MotoresEnEspejo_CancelanComponenteLateralYPar()
    {
        Vessel vessel = new("Banco simétrico");
        var hawk = PartCatalog.Require("engine_hawk");
        vessel.AddPart(hawk, -2, 0, 1);
        vessel.AddPart(hawk, 0, 0, 3);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 2);
        vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 6);
        vessel.SetEngines(true);

        RigidBody2D body = Body(vessel);
        vessel.ApplyThrust(body, 1);
        Assert.True(body.AccumulatedForce.Y > 0);
        body.ClearForces();
        vessel.ApplyThrust(body, 1, 0, respectPartRotation: true);
        AssertVector(Vec2d.Zero, body.AccumulatedForce);
        Assert.Equal(0d, body.AccumulatedTorque, 8);
    }

    private static RigidBody2D Body(Vessel vessel) =>
        new(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia)
        { LocalCenterOfMass = vessel.CenterOfMass };

    private static void AssertVector(Vec2d expected, Vec2d actual)
    {
        Assert.Equal(expected.X, actual.X, 8);
        Assert.Equal(expected.Y, actual.Y, 8);
    }
}
