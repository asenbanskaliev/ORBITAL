using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

public class PayloadBayPrototypeTests
{
    private static Vessel Robot(bool wide = false, double offsetX = 0)
    {
        var rover = new Vessel("Robot civil de prueba");
        rover.AddPart(PartCatalog.Require("wheel_1x1"), offsetX, 0);
        rover.AddPart(PartCatalog.Require("wheel_1x1"), offsetX + 1, 0);
        rover.AddPart(PartCatalog.Require("battery_1x1"), offsetX, 1);
        rover.AddPart(PartCatalog.Require("probe_core"), offsetX + 1, 1);
        if (wide)
            rover.AddPart(PartCatalog.Require("wheel_1x1"), offsetX + 2, 0);
        return rover;
    }

    [Fact]
    public void RobotCompacto_ViajaGuardado_AbrirNoSueltaYSoltarNoDuplica()
    {
        var bay = new PayloadBayPrototype();
        var robot = Robot();
        double transportMass = 12.5;

        Assert.Equal(PayloadBayLoadResult.Loaded, bay.TryLoadDesign(robot));
        Assert.Equal(17, transportMass + bay.CargoMass, precision: 9);
        Assert.Equal(PayloadBayLoadResult.Occupied, bay.TryLoadDesign(Robot()));
        Assert.False(bay.TryRelease(out _));
        bay = PayloadBayPrototype.FromJson(bay.ToJson());

        Assert.False(bay.IsOpen);
        Assert.Equal(4.5, bay.CargoMass);
        bay.Open();
        Assert.Equal(17, transportMass + bay.CargoMass, precision: 9);
        bay = PayloadBayPrototype.FromJson(bay.ToJson());
        Assert.True(bay.IsOpen);
        Assert.True(bay.TryRelease(out Vessel? released));
        Assert.NotNull(released);
        Assert.NotSame(robot, released);
        Assert.Equal(4, released.Parts.Count);
        Assert.Equal(120, released.PowerCapacity);
        Assert.Equal(0.5, released.PowerGeneration);
        Assert.Equal(17, transportMass + bay.CargoMass + released.TotalMass, precision: 9);
        Assert.Equal(0, bay.CargoMass);

        bay = PayloadBayPrototype.FromJson(bay.ToJson());
        Assert.False(bay.TryRelease(out _));
        Assert.Equal(PayloadBayLoadResult.AlreadyReleased, bay.TryLoadDesign(Robot()));
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, -0.01)]
    [InlineData(false, 0.01)]
    public void SobrepasarVano_NoOcupaNiSumaMasa(bool wide, double offsetX)
    {
        var bay = new PayloadBayPrototype();
        Assert.Equal(PayloadBayLoadResult.OutsideOpening, bay.TryLoadDesign(Robot(wide, offsetX)));
        Assert.Equal(0, bay.CargoMass);
        bay.Open();
        Assert.False(bay.TryRelease(out _));
    }

    [Fact]
    public void RobotDesconectadoOConSolape_NoPuedeViajar()
    {
        var bay = new PayloadBayPrototype();
        var rover = new Vessel("Robot sin montar");
        rover.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        rover.AddPart(new PartDefinition { Id = "qa_spacer", DisplayName = "Probeta",
            Width = 0.5, Height = 0.5, DryMass = 0.5 }, 0, 1.25);
        Assert.Equal(PayloadBayLoadResult.InvalidStructure, bay.TryLoadDesign(rover));

        rover = Robot();
        rover.AddPart(PartCatalog.Require("wheel_1x1"), 0, 0);
        Assert.Equal(PayloadBayLoadResult.InvalidStructure, bay.TryLoadDesign(rover));
    }

    [Theory]
    [InlineData("""{"Format":"ors-prototype-payload-bay","Version":2,"IsOpen":false}""")]
    [InlineData("""{"Format":"ors-prototype-payload-bay","IsOpen":true}""")]
    [InlineData("""{"Format":"ors-prototype-payload-bay","Version":1,"IsOpen":false,"WasReleased":true}""")]
    [InlineData("""{"Format":"ors-prototype-payload-bay","Version":1,"IsOpen":true,"WasReleased":true,"CargoDesignJson":"duplicado"}""")]
    public void ArchivoInconsistenteOIncompatible_SeRechaza(string json)
        => Assert.Throws<DesignException>(() => PayloadBayPrototype.FromJson(json));

    [Fact]
    public void FormatosExistentes_NoAutoconviertenElEstadoDeBahia()
    {
        string old = VesselDesignStore.ToJson(Robot());
        Assert.Throws<DesignException>(() => PayloadBayPrototype.FromJson(old));
        Assert.Throws<DesignException>(() => VesselDesignStore.FromJson(new PayloadBayPrototype().ToJson()));
        Assert.Equal(4.5, VesselDesignStore.FromJson(old).TotalMass);
    }
}
