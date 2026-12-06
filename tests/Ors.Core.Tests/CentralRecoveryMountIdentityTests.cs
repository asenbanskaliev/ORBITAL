using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

public sealed class CentralRecoveryMountIdentityTests
{
    [Theory]
    [InlineData("capsule_small", true)]
    [InlineData("capsule_small_variant", false)]
    [InlineData("CAPSULE_SMALL", false)]
    [InlineData("probe_core", false)]
    public void LaCapacidadNoSeDeduceDelPrefijoNiDeLaCategoria(string id, bool expected)
    {
        var vessel = new Vessel("Banco de identidad del montaje");
        var template = PartCatalog.Require("capsule_small");
        var capsule = vessel.AddPart(template with { Id = id }, -1, 0);

        Assert.Equal(expected, CentralRecoveryModule.Fits(-1, capsule.Definition.Height, 0, capsule));
    }

    [Fact]
    public void UnaNaveGuardadaResuelveElMontajePorLasIdentidadesDelCatalogo()
    {
        var vessel = new Vessel("Banco de plano con tapa central");
        var capsule = vessel.AddPart(PartCatalog.Require("capsule_small"), -1, 0);
        vessel.AddPart(PartCatalog.Require(CentralRecoveryModule.Id), -1, capsule.Definition.Height);

        string json = VesselDesignStore.ToJson(vessel);
        Assert.DoesNotContain("capabilit", json, System.StringComparison.OrdinalIgnoreCase);
        var recovered = VesselDesignStore.FromJson(json);
        var recoveredCapsule = Assert.Single(recovered.Parts, p => p.Definition.Id == "capsule_small");
        var recoveredModule = Assert.Single(recovered.Parts, p => p.Definition.Id == CentralRecoveryModule.Id);
        Assert.True(CentralRecoveryModule.Fits(recoveredModule, recoveredCapsule));
        Assert.Equal(json, VesselDesignStore.ToJson(recovered));
    }
}
