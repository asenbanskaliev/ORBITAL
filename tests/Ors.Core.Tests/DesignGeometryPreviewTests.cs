using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

public sealed class DesignGeometryPreviewTests
{
    [Fact]
    public void CursorSinEdicion_NoRepiteAnalisisDeCientosDePiezas()
    {
        var vessel = new Vessel("Banco");
        for (int i = 0; i < 240; i++)
            vessel.AddPart(PartCatalog.Require("strut_1x1"), i % 12, i / 12);
        var preview = new DesignGeometryPreview();
        Assert.True(preview.Refresh(vessel));
        for (int i = 0; i < 300; i++) Assert.False(preview.Refresh(vessel));
        Assert.Equal(1, preview.RebuildCount);
        Assert.Equal(240, preview.Occupied.Count);
        vessel.Parts[0].GridX = -100;
        Assert.True(preview.Refresh(vessel));
        Compare(vessel, preview);
        vessel.Parts[0].Attached = false;
        Assert.True(preview.Refresh(vessel));
        Compare(vessel, preview);
        var clone = vessel.Clone();
        Assert.True(preview.Refresh(clone));
        Compare(clone, preview);
    }

    [Fact]
    public void EdicionesAleatorias_CoincidenConAnalisisSinCache()
    {
        var random = new Random(20261205);
        var vessel = new Vessel("Banco");
        var history = new DesignHistory();
        var preview = new DesignGeometryPreview();
        for (int i = 0; i < 500; i++)
        {
            switch (random.Next(6))
            {
                case 0:
                    history.RecordBefore(vessel);
                    vessel.AddPart(PartCatalog.Require("strut_1x1"), random.Next(-6, 6), random.Next(12));
                    break;
                case 1 when vessel.Parts.Count > 0:
                    history.RecordBefore(vessel);
                    vessel.RemovePart(vessel.Parts[random.Next(vessel.Parts.Count)].Id);
                    break;
                case 2 when vessel.Parts.Count > 0:
                    history.RecordBefore(vessel);
                    vessel.Parts[0].GridY += 1;
                    vessel.Parts[0].Rotation = random.Next(4);
                    break;
                case 3: vessel = history.Undo(vessel) ?? vessel; break;
                case 4: vessel = history.Redo(vessel) ?? vessel; break;
                case 5 when vessel.Parts.Count > 0:
                    vessel.Parts[0].CustomColor = PartColorPalette.Next(vessel.Parts[0].CustomColor);
                    break;
            }
            preview.Refresh(vessel);
            Compare(vessel, preview);
            Assert.False(preview.Refresh(vessel));
        }
    }

    private static void Compare(Vessel vessel, DesignGeometryPreview preview)
    {
        var report = vessel.Validate();
        Assert.Equal(vessel.Parts.Where(p => p.Attached).Select(GridRect.Of), preview.Occupied);
        foreach (var p in vessel.Parts)
        {
            Assert.Equal(report.DisconnectedPartIds.Contains(p.Id), preview.IsDisconnected(p.Id));
            bool expected = p.Attached && AdaptationRules.CanAdapt(vessel, p, out _);
            Assert.Equal(expected, preview.TryAdaptedWidth(p.Id, out double width));
            if (expected) Assert.Equal(AdaptationRules.AdaptedWidth(vessel, p), width, 9);
        }
    }

    [Fact]
    public void Colocacion_DistingueSolapamientoEspejoPiezaYFaltaDeUnion()
    {
        GridRect anchor = new(-1, 0, 1, 2);
        var occupied = new[] { anchor };
        Assert.Equal(DesignPlacementReason.Fits, DesignPlacement.Assess(occupied, new(-1, 2, 1, 4), null));
        Assert.Equal(DesignPlacementReason.OverlapExisting, DesignPlacement.Assess(occupied, new(0, 1, 2, 3), null));
        Assert.Equal(DesignPlacementReason.OverlapMirror, DesignPlacement.Assess(occupied, new(2, 0, 4, 2), new(3, 0, 5, 2)));
        Assert.Equal(DesignPlacementReason.Unjoined, DesignPlacement.Assess(occupied, new(4, 0, 5, 2), null));
        Assert.Equal(DesignPlacementReason.Fits, DesignPlacement.Assess(occupied, new(1, 0, 2, 2), new(-2, 0, -1, 2)));
        Assert.Equal(new Vec2d(0, 2), DesignPlacement.Contact(anchor, new(-1, 2, 1, 4)));
        Assert.Null(DesignPlacement.Contact(anchor, new(4, 0, 5, 2)));
    }
}
