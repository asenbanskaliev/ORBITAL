using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

public sealed class CatalogoInvariantesBalanceTests
{
    // Serializar el ID, no el record, permite ejecutar cada ficha por separado.
    public static IEnumerable<object[]> Ids() =>
        PartCatalog.All.Select(piece => new object[] { piece.Id });

    [Fact]
    public void IdentidadesUnicasIncluyenElModuloAdicionalSinReemplazarElParacaidas()
    {
        Assert.Equal(31, PartCatalog.All.Count);
        Assert.True(PartCatalog.All.Select(p => p.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()
            == PartCatalog.All.Count, "Hay identificadores duplicados sin distinguir mayúsculas.");
        Assert.Contains(PartCatalog.All, p => p.Id == "parachute_2x1");
        Assert.Contains(PartCatalog.All, p => p.Id == "recovery_cluster_central_2x1");
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void LaFichaTieneIdentidadHuellaYMasasValidas(string id)
    {
        PartDefinition p = PartCatalog.Require(id);
        Assert.False(string.IsNullOrWhiteSpace(p.Id));
        Assert.False(string.IsNullOrWhiteSpace(p.DisplayName));
        Assert.Equal(p.Id.Trim(), p.Id);
        Assert.True(Enum.IsDefined(p.Category), $"{id}: categoría no válida");
        Positivo(p.Width, nameof(p.Width));
        Positivo(p.Height, nameof(p.Height));
        Positivo(p.Volume, nameof(p.Volume));
        Positivo(p.DryMass, nameof(p.DryMass));
        Positivo(p.WetMass, nameof(p.WetMass));
        Assert.True(p.WetMass >= p.DryMass, $"{id}: masa llena menor que seca");
        NoNegativo(p.FuelCapacity, nameof(p.FuelCapacity));
        NoNegativo(p.Thrust, nameof(p.Thrust));
        NoNegativo(p.Isp, nameof(p.Isp));
        if (p.IsEngine)
            Positivo(p.Isp, nameof(p.Isp));

        void Positivo(double value, string field) =>
            Assert.True(double.IsFinite(value) && value > 0, $"{id}: {field}={value}, se exige finito y positivo");

        void NoNegativo(double value, string field) =>
            Assert.True(double.IsFinite(value) && value >= 0, $"{id}: {field}={value}, se exige finito y no negativo");
    }
}
