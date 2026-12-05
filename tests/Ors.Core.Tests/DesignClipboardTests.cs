using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

public sealed class DesignClipboardTests
{
    [Fact]
    public void Grupo_ConservaGeometriaColorYDefinicionSinCambiarOriginal()
    {
        var vessel = new Vessel("Banco");
        var pair = vessel.AddMirrored(PartCatalog.Require("tank_1x2"), 2, 1, 0, 0);
        pair.First.CustomColor = PartColorPalette.Next(null);
        string before = VesselDesignStore.ToJson(vessel);
        var clipboard = Assert.IsType<DesignClipboard>(DesignClipboard.Capture(vessel, new[] { pair.First.Id, pair.Second.Id }));
        Assert.Equal(2, clipboard.Count);
        Assert.Equal(GroupPasteResult.Ready, clipboard.Paste(vessel, -3, 5, _ => true,
            new GridRect(-6, -2, 6, 26), out var pasted, out var ids));
        Assert.NotNull(pasted);
        Assert.Equal(4, pasted!.Parts.Count);
        Assert.Equal(2, ids.Distinct().Count());
        Assert.Equal(before, VesselDesignStore.ToJson(vessel));
        var first = pasted.FindPart(ids[0])!;
        var second = pasted.FindPart(ids[1])!;
        Assert.Same(pair.First.Definition, first.Definition);
        Assert.Equal(pair.First.CustomColor, first.CustomColor);
        Assert.Equal(pair.First.GridX - pair.Second.GridX, first.GridX - second.GridX);
        Assert.Equal(pair.First.Rotation, first.Rotation);
        var history = new DesignHistory();
        history.RecordBefore(vessel);
        var undo = Assert.IsType<Vessel>(history.Undo(pasted));
        Assert.Equal(before, VesselDesignStore.ToJson(undo));
        Assert.Equal(VesselDesignStore.ToJson(pasted), VesselDesignStore.ToJson(history.Redo(undo)!));
    }

    [Fact]
    public void Grupo_RechazosNoMutanNiInsertanParcialmente()
    {
        var vessel = new Vessel("Banco");
        var part = vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);
        var clipboard = Assert.IsType<DesignClipboard>(DesignClipboard.Capture(vessel, new[] { part.Id }));
        var bounds = new GridRect(-6, -2, 6, 26);
        string before = VesselDesignStore.ToJson(vessel);
        Check(GroupPasteResult.Overlap, 0, 0, _ => true);
        Check(GroupPasteResult.Locked, 0, 3, _ => false);
        Check(GroupPasteResult.OutOfBounds, 6, 0, _ => true);
        Check(GroupPasteResult.InvalidGeometry, double.NaN, 0, _ => true);
        Assert.Null(DesignClipboard.Capture(vessel, new[] { int.MaxValue }));
        void Check(GroupPasteResult expected, double x, double y, Func<string, bool> allowed)
        {
            Assert.Equal(expected, clipboard.Paste(vessel, x, y, allowed, bounds, out var result, out var ids));
            Assert.Null(result);
            Assert.Empty(ids);
            Assert.Equal(before, VesselDesignStore.ToJson(vessel));
        }
    }

    [Fact]
    public void ModuloCentral_SoloSeCopiaEnUnMorroValido()
    {
        var vessel = new Vessel("Banco");
        var capsule = vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        var module = vessel.AddPart(PartCatalog.Require(CentralRecoveryModule.Id), 0, capsule.Definition.Height);
        var one = Assert.IsType<DesignClipboard>(DesignClipboard.Capture(vessel, new[] { module.Id }));
        Assert.Equal(GroupPasteResult.InvalidRecovery, one.Paste(vessel, 4, 4, _ => true, null, out _, out _));
        var pair = Assert.IsType<DesignClipboard>(DesignClipboard.Capture(vessel, new[] { capsule.Id, module.Id }));
        Assert.Equal(GroupPasteResult.Ready, pair.Paste(vessel, 4, 4, _ => true, null, out var copied, out var ids));
        Assert.True(CentralRecoveryModule.Fits(copied!.FindPart(ids[1])!, copied.FindPart(ids[0])!));
    }
}
