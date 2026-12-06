using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Text;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

public sealed class PropulsionDisplayNamesTests
{
    [Theory]
    [InlineData("engine_kolibri", "ORB-M15 · Maniobra ligera", "ORB-M15 · Light maneuver", "Kolibri engine")]
    [InlineData("engine_hawk", "ORB-A120 · Ascenso medio", "ORB-A120 · Medium ascent", "Hawk engine")]
    [InlineData("engine_valiant", "ORB-I40 · Inserción orbital", "ORB-I40 · Orbital insertion", "Valiant engine")]
    [InlineData("engine_frontier", "ORB-V100 · Transferencia eficiente", "ORB-V100 · Efficient transfer", "Frontier engine")]
    [InlineData("engine_titan", "ORB-D400 · Despegue pesado", "ORB-D400 · Heavy launch", "Titan engine")]
    [InlineData("booster_solid_1x2", "ORB-S60 · Impulso sólido", "ORB-S60 · Solid booster", "Solid booster 1×2")]
    public void RótuloDeFábricaSinReinterpretarUnaPiezaPersonalizada(string id, string es, string en, string alias)
    {
        var stock = PartCatalog.Require(id);
        Assert.Equal(es, PartDisplayNames.StockPropulsion(stock, Language.Spanish));
        Assert.Equal(en, PartDisplayNames.StockPropulsion(stock, Language.English));
        Assert.StartsWith(es.Split(' ')[0], PartDisplayNames.StockPropulsion(stock, Language.Spanish, compact: true));
        Assert.Equal(alias, PartDisplayNames.HistoricalSearchAlias(stock));
        var renamed = stock with { DisplayName = "Motor de Ana" };
        Assert.Null(PartDisplayNames.StockPropulsion(renamed, Language.English));
        Assert.Equal("Motor de Ana", PartDisplayNames.InCurrentLanguage(renamed));
        Assert.Empty(PartDisplayNames.HistoricalSearchAlias(renamed));
    }

    [Fact]
    public void UnaBibliotecaExportadaMantieneElNombreCanónicoYRcSNoCambia()
    {
        var rcs = PartCatalog.Require("rcs_thruster");
        Assert.Null(PartDisplayNames.StockPropulsion(rcs, Language.English));
        Assert.Equal(rcs.DisplayName, PartDisplayNames.InCurrentLanguage(rcs));
        string library = PartLibraryLoader.ToJson(PartLibraryLoader.FromLibrary(PartCatalog.Default));
        Assert.Contains("Motor Hawk", library);
        Assert.DoesNotContain("ORB-A120", library);
    }

    [Fact]
    public void ReabrirPlanoV1YVueloV2ConservaIdsCoordenadasYNombreDelJugador()
    {
        const string plan = """
            {"Version":1,"Name":"Mi nave Hawk","Parts":[
                {"DefinitionId":"capsule_small","GridX":0,"GridY":2},
                {"DefinitionId":"engine_hawk","GridX":0,"GridY":0}]}
            """;
        const string flight = """
            {"Version":2,"BodyCodeName":"Earth","PositionX":7000000,"PositionY":0,"Mode":"Physics",
             "Vessel":{"Name":"Mi nave Hawk","Parts":[
                {"DefinitionId":"capsule_small","GridY":2},{"DefinitionId":"engine_hawk"}]}}
            """;
        var design = VesselDesignStore.FromJson(plan);
        var sim = SaveGameService.Load(flight, DefaultSolarSystem.Create());
        string written = VesselDesignStore.ToJson(design);
        string captured = SaveGameService.ToJson(SaveGameService.Capture(sim));
        Assert.Equal("Mi nave Hawk", design.Name);
        Assert.Equal("Mi nave Hawk", sim.Vessel.Name);
        Assert.Equal(design.Parts.Select(p => p.Definition.Id), sim.Vessel.Parts.Select(p => p.Definition.Id));
        Assert.Equal("engine_hawk", sim.Vessel.Parts[1].Definition.Id);
        Assert.Equal("ORB-A120 · Ascenso medio", PartDisplayNames.StockPropulsion(
            design.Parts[1].Definition, Language.Spanish));
        Assert.Equal("ORB-A120 · Medium ascent", PartDisplayNames.StockPropulsion(
            sim.Vessel.Parts[1].Definition, Language.English));
        Assert.Contains("engine_hawk", written);
        Assert.Contains("engine_hawk", captured);
        Assert.DoesNotContain("ORB-A120", written);
        Assert.DoesNotContain("ORB-A120", captured);
        Assert.Equal(written, VesselDesignStore.ToJson(VesselDesignStore.FromJson(written)));
        Assert.Equal(captured, SaveGameService.ToJson(SaveGameService.Capture(sim)));
    }
}
