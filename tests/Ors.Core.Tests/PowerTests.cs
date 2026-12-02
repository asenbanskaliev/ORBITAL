using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la energía eléctrica: la batería almacena, la generación la carga y
/// el RCS la necesita. Sin batería no hay control de actitud.
/// </summary>
public class PowerTests
{
    private static Vessel WithPower()
    {
        var vessel = new Vessel("Con energía");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("battery_1x1"), 0, 1);
        // El RCS gasta propelente del tanque y energia de la bateria.
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);
        vessel.AddPart(PartCatalog.Require("rcs_thruster"), 0, 4);
        return vessel;
    }

    private static RigidBody2D Body(Vessel vessel)
        => new(Vec2d.Zero, Vec2d.Zero, vessel.TotalMass, vessel.Inertia)
        {
            LocalCenterOfMass = vessel.CenterOfMass,
        };

    [Fact]
    public void UnaBateria_ArrancaCargadaYConCapacidad()
    {
        var vessel = WithPower();

        Assert.Equal(120.0, vessel.PowerCapacity, 6);
        Assert.Equal(120.0, vessel.PowerStored, 6);
    }

    [Fact]
    public void SinBateria_NoHayDondeAlmacenar()
    {
        var vessel = TestVessels.SingleStage();

        Assert.Equal(0.0, vessel.PowerCapacity, 6);
        Assert.Equal(0.0, vessel.PowerStored, 6);
    }

    [Fact]
    public void LaGeneracion_CargaHastaElTope()
    {
        var vessel = WithPower();
        vessel.DrainPower(120.0);
        Assert.Equal(0.0, vessel.PowerStored, 6);

        // El núcleo de sonda genera 0,5 por segundo.
        vessel.UpdatePower(10.0);

        Assert.Equal(5.0, vessel.PowerStored, 6);

        vessel.UpdatePower(1_000.0);
        Assert.Equal(120.0, vessel.PowerStored, 6);
    }

    [Fact]
    public void ElRcs_ConsumeEnergia()
    {
        var vessel = WithPower();
        var body = Body(vessel);

        double before = vessel.PowerStored;
        vessel.ApplyReactionControl(body, 1.0, 2.5, 0.5);
        body.Step(0.05, Vec2d.Zero);

        Assert.True(vessel.PowerStored < before, "girar con RCS tiene que gastar energia");
        Assert.NotEqual(0.0, body.AngularVelocity);
    }

    [Fact]
    public void SinEnergia_ElRcsNoGira()
    {
        var vessel = WithPower();
        vessel.DrainPower(vessel.PowerStored);
        var body = Body(vessel);

        double consumed = vessel.ApplyReactionControl(body, 1.0, 2.5, 0.5);
        body.Step(0.05, Vec2d.Zero);

        Assert.Equal(0.0, consumed, 9);
        Assert.Equal(0.0, body.AngularVelocity, 9);
    }

    [Fact]
    public void LaGeneracionRepone_YPermiteVolverAGirar()
    {
        var vessel = WithPower();
        vessel.DrainPower(vessel.PowerStored);

        var body = Body(vessel);
        vessel.ApplyReactionControl(body, 1.0, 2.5, 0.5);
        body.Step(0.05, Vec2d.Zero);
        Assert.Equal(0.0, body.AngularVelocity, 9);

        vessel.UpdatePower(5.0);
        vessel.ApplyReactionControl(body, 1.0, 2.5, 0.5);
        body.Step(0.05, Vec2d.Zero);

        Assert.NotEqual(0.0, body.AngularVelocity);
    }
}
