using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

public class PayloadBayClearanceTests
{
    [Theory]
    [InlineData(0, 2, null, null, true)]
    [InlineData(0, 1, null, null, false)]
    [InlineData(0, 2, 2.25, 0.75, false)]
    [InlineData(0, 2, 2.25, 2d, true)]
    [InlineData(0, 2, 3.75, 0.75, false)]
    [InlineData(0, 2, 4d, 0.75, true)]
    public void PuertaDerecha_CompruebaPasoCompletoYSinSolapes(
        double bottom, double top, double? obstacleX, double? obstacleY, bool expected)
    {
        var rover = new Vessel("Robot civil piloto");
        rover.AddPart(PartCatalog.Require("wheel_1x1"), 0, 0);
        rover.AddPart(PartCatalog.Require("wheel_1x1"), 1, 0);
        rover.AddPart(PartCatalog.Require("battery_1x1"), 0, 1);
        rover.AddPart(PartCatalog.Require("probe_core"), 1, 1);
        var obstacles = obstacleX is double x && obstacleY is double y
            ? new[] { new GridRect(x, y, x + 0.25, y + 0.25) }
            : Array.Empty<GridRect>();
        var bay = PayloadBayPrototype.FromJson(Load(rover).ToJson());
        bay.Open();
        Assert.Equal(expected, PayloadBayClearance.CanExitToRight(rover, new(0, 0, 2, 2), bottom, top, obstacles));

        // El cálculo de espacio no mueve ni suelta la carga.
        Assert.Equal(4.5, bay.CargoMass);
        if (!expected)
            return;

        Assert.True(bay.TryRelease(out var recovered));
        Assert.Equal(4, recovered!.Parts.Count);
        Assert.False(bay.TryRelease(out _));
    }

    private static PayloadBayPrototype Load(Vessel rover)
    {
        var bay = new PayloadBayPrototype();
        Assert.Equal(PayloadBayLoadResult.Loaded, bay.TryLoadDesign(rover));
        return bay;
    }
}
