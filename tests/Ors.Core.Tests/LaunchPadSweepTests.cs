using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

public sealed class LaunchPadSweepTests
{
    private static LaunchPadFootprint Tank(double angle = 0)
    {
        var vessel = new Vessel("Banco de barrido 2D");
        vessel.AddPart(PartCatalog.Require("tank_2x4"), -1, 0);
        return LaunchPadFootprint.Project(vessel.Parts, Vec2d.Zero, vessel.CenterOfMass,
            vessel.CenterOfMass.Rotate(angle), Math.PI / 2, angle);
    }

    [Theory]
    [InlineData(-3.0, 6.0)]
    [InlineData(2.0, -6.0)]
    public void DosExtremosLibresNoPruebanQueElRecorridoEsteLibre(double start, double dx)
    {
        var footprint = Tank();
        var arm = new GridRect(start, 1, start + 0.5, 2);
        Assert.False(footprint.Overlaps(arm));
        Assert.False(footprint.Overlaps(new GridRect(start + dx, 1, start + dx + 0.5, 2)));
        Assert.True(footprint.SweepOverlaps(arm, new Vec2d(dx, 0)));
    }

    [Fact]
    public void LaCajaEnvolventeDelRecorridoNoBastaParaUnaDiagonal()
    {
        var footprint = Tank();
        var arm = new GridRect(-2.2, 1.8, -2.0, 2.0);
        // Su envolvente toca el tanque, pero al llegar a x=-1 ya está por encima.
        Assert.False(footprint.SweepOverlaps(arm, new Vec2d(2, 6)));
        Assert.True(footprint.SweepOverlaps(arm, new Vec2d(2, 2)));
    }

    [Fact]
    public void ElRocePermitidoNoEsIgualQuePenetrarUnaMilesima()
    {
        var footprint = Tank();
        Assert.False(footprint.SweepOverlaps(new GridRect(-3, -1, -2, 0), new Vec2d(6, 0)));
        Assert.True(footprint.SweepOverlaps(new GridRect(-3, -1, -2, 0.001), new Vec2d(6, 0)));
    }

    [Fact]
    public void RecorridoNuloCoincideConContactoEstaticoInclusoConLaNaveGirando()
    {
        var footprint = Tank(Math.PI / 4);
        foreach (var box in new[] { new GridRect(-.2, .5, .2, 1), new GridRect(3, 5, 4, 6) })
            Assert.Equal(footprint.Overlaps(box), footprint.SweepOverlaps(box, Vec2d.Zero));
    }

    [Fact]
    public void UnRecorridoNoFinitoNoPuedeContarComoDespejado()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Tank().SweepOverlaps(new GridRect(-2, 1, -1, 2),
            new Vec2d(double.NaN, 0)));
    }
}
