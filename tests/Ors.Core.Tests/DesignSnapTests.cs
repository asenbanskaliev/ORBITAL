using Ors.Core.Numerics;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

public sealed class DesignSnapTests
{
    [Fact]
    public void RejillaYLibre_ConservanSusReglasEnCoordenadasNegativas()
    {
        var pointer = new Vec2d(-.2, 1.7);
        Assert.Equal(new Vec2d(-1, 1), DesignSnap.Resolve(pointer, 1, 2, Array.Empty<GridRect>(), DesignPlacementMode.Grid, false));
        Assert.Equal(pointer, DesignSnap.Resolve(pointer, 1, 2, Array.Empty<GridRect>(), DesignPlacementMode.Free, false));
        Assert.Null(DesignSnap.Resolve(new Vec2d(double.NaN, 0), 1, 2, Array.Empty<GridRect>(), DesignPlacementMode.Magnet, false));
    }

    [Fact]
    public void Iman_EncajaAlBordeFraccionarioYSoloDentroDelRadio()
    {
        var occupied = new[] { new GridRect(-.25, 0, .75, 2) };
        var pointer = new Vec2d(-.20, 2.10);
        var placed = Assert.IsType<Vec2d>(DesignSnap.Resolve(pointer, 1, 2, occupied, DesignPlacementMode.Magnet, false));
        Assert.Equal(new Vec2d(-.25, 2), placed);
        Assert.True((placed - pointer).Magnitude <= DesignSnap.Reach);
        Assert.Equal(DesignPlacementReason.Fits, DesignPlacement.Assess(occupied, new GridRect(placed.X, placed.Y, placed.X + 1, placed.Y + 2), null));
        Assert.Equal(new Vec2d(-1, 3), DesignSnap.Resolve(new Vec2d(-.2, 3.2), 1, 2, occupied, DesignPlacementMode.Magnet, false));
    }

    [Fact]
    public void Iman_NoEligeUnContactoQueSuperponeLaPiezaReflejada()
    {
        var occupied = new[] { new GridRect(1, 0, 2, 2), new GridRect(-2, 2, -1, 4) };
        var pointer = new Vec2d(1.05, 2.1);
        var plain = DesignSnap.Resolve(pointer, 1, 2, occupied, DesignPlacementMode.Magnet, false);
        Assert.Equal(new Vec2d(1, 2), plain);
        // El candidato magnético de arriba no es admisible con espejo.
        // Si no hay alternativa cercana, el modo conserva la rejilla y
        // DesignPlacement muestra el aviso de borrador superpuesto.
        var mirrored = DesignSnap.Resolve(pointer, 1, 2, occupied, DesignPlacementMode.Magnet, true);
        Assert.Equal(new Vec2d(1, 2), mirrored);
        Assert.Equal(DesignPlacementReason.OverlapExisting, DesignPlacement.Assess(occupied, new GridRect(1, 2, 2, 4), new GridRect(-2, 2, -1, 4)));
    }
}
