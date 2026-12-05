using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

public sealed class DesignHistoryTests
{
    [Fact]
    public void EspejoColorYBorrado_SeRestauranConIdentificadores()
    {
        var v = new Vessel("Prueba");
        var history = new DesignHistory();
        history.RecordBefore(v);
        var pair = v.AddMirrored(PartCatalog.Require("tank_1x2"), 2, 0, 1, 0);
        string both = VesselDesignStore.ToJson(v);
        history.RecordBefore(v);
        pair.First.CustomColor = PartColorPalette.Next(null);
        string painted = VesselDesignStore.ToJson(v);
        int id = pair.Second.Id;
        history.RecordBefore(v);
        Assert.True(v.RemovePart(id));
        v = Assert.IsType<Vessel>(history.Undo(v));
        Assert.Equal(painted, VesselDesignStore.ToJson(v));
        Assert.NotNull(v.FindPart(id));
        v = Assert.IsType<Vessel>(history.Undo(v));
        Assert.Equal(both, VesselDesignStore.ToJson(v));
        Assert.Null(v.FindPart(pair.First.Id)!.CustomColor);
        v = Assert.IsType<Vessel>(history.Undo(v));
        Assert.Empty(v.Parts);
        v = Assert.IsType<Vessel>(history.Redo(v));
        Assert.Equal(both, VesselDesignStore.ToJson(v));
        history.RecordBefore(v);
        v.AddPart(PartCatalog.Require("probe_core"), 0, 5);
        Assert.False(history.CanRedo);
    }

    [Fact]
    public void SecuenciasAleatorias_ConservanBorradoresYElLimite()
    {
        var random = new Random(20261205);
        var history = new DesignHistory();
        var v = new Vessel("Banco");
        var undo = new List<string>();
        var redo = new List<string>();
        for (int i = 0; i < 1200; i++)
        {
            int op = random.Next(5);
            string before = VesselDesignStore.ToJson(v);
            if (op == 0 && undo.Count > 0)
            {
                redo.Add(before);
                v = Assert.IsType<Vessel>(history.Undo(v));
                Assert.Equal(undo[^1], VesselDesignStore.ToJson(v));
                undo.RemoveAt(undo.Count - 1);
            }
            else if (op == 1 && redo.Count > 0)
            {
                undo.Add(before);
                v = Assert.IsType<Vessel>(history.Redo(v));
                Assert.Equal(redo[^1], VesselDesignStore.ToJson(v));
                redo.RemoveAt(redo.Count - 1);
            }
            else if (op >= 2)
            {
                undo.Add(before);
                if (undo.Count > DesignHistory.MaxEntries) undo.RemoveAt(0);
                redo.Clear();
                history.RecordBefore(v);
                if ((op == 2 || v.Parts.Count == 0) && v.Parts.Count < 60)
                    v.AddPart(PartCatalog.Require("tank_1x2"), random.Next(-8, 8), random.Next(0, 16), random.Next(4));
                else if (op == 3 && v.Parts.Count > 0)
                    v.RemovePart(v.Parts[random.Next(v.Parts.Count)].Id);
                else if (v.Parts.Count > 0)
                {
                    var p = v.Parts[random.Next(v.Parts.Count)];
                    p.CustomColor = PartColorPalette.Next(p.CustomColor);
                }
            }
            Assert.Equal(undo.Count, history.UndoCount);
            Assert.Equal(redo.Count, history.RedoCount);
            Assert.InRange(history.UndoCount + history.RedoCount, 0, DesignHistory.MaxEntries);
            Assert.Equal(v.Parts.Count, v.Parts.Select(p => p.Id).Distinct().Count());
            Assert.InRange(Math.Abs(v.TotalMass - v.Parts.Sum(p => p.CurrentMass)), 0, 1e-8);
        }
    }

    [Theory]
    [InlineData("  MOTOR hawk ", true)]
    [InlineData("propulsion", true)]
    [InlineData("mOtOr", true)]
    [InlineData("motor luna", false)]
    [InlineData("engine hawk", true)]
    [InlineData("", true)]
    public void Buscar_AceptaVariosTerminosYDiacriticos(string query, bool expected)
        => Assert.Equal(expected, CatalogSearch.Matches(query, "Motor Hawk", "Propulsión", "engine_hawk"));

    [Fact]
    public void Buscar_NormalizaDimensiones()
        => Assert.True(CatalogSearch.Matches("tank 2x4", "Tank 2×4"));
}
