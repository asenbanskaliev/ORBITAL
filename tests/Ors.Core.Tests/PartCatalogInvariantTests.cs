using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

public sealed class PartCatalogInvariantTests
{
    // El ID se serializa en xUnit: cada fila se puede filtrar y reproducir.
    public static IEnumerable<object[]> PartIds() =>
        PartCatalog.All.Select(piece => new object[] { piece.Id });

    [Fact]
    public void LasIdentidadesDelCatalogoNoSeConfundenPorMayusculas()
    {
        Assert.NotEmpty(PartCatalog.All);
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var piece in PartCatalog.All)
        {
            Assert.True(ids.Add(piece.Id), $"ID repetido: '{piece.Id}'.");
            Assert.Same(piece, PartCatalog.Require(piece.Id));
        }
    }

    [Theory]
    [MemberData(nameof(PartIds))]
    public void LaFichaTieneIdentidadHuellaYMasasValidas(string id)
    {
        var piece = PartCatalog.Require(id);
        Assert.False(string.IsNullOrWhiteSpace(piece.Id));
        Assert.False(string.IsNullOrWhiteSpace(piece.DisplayName));
        Assert.Equal(piece.Id.Trim(), piece.Id);
        Assert.True(Enum.IsDefined(piece.Category), $"{id}: categoría no válida.");

        Positive(piece.Width, nameof(piece.Width));
        Positive(piece.Height, nameof(piece.Height));
        Positive(piece.Volume, nameof(piece.Volume));
        Positive(piece.DryMass, nameof(piece.DryMass));
        Positive(piece.WetMass, nameof(piece.WetMass));
        NonNegative(piece.FuelCapacity, nameof(piece.FuelCapacity));
        Assert.True(piece.WetMass >= piece.DryMass, $"{id}: masa llena menor que seca.");

        NonNegative(piece.Thrust, nameof(piece.Thrust));
        NonNegative(piece.Isp, nameof(piece.Isp));
        // La categoría es independiente del empuje: un cero accidental en una
        // pieza propulsora no debe desactivar su propia comprobación.
        var declaresPropulsion = piece.Category is PartCategory.Engine or PartCategory.Rcs;
        if (declaresPropulsion)
            Positive(piece.Thrust, nameof(piece.Thrust));
        if (declaresPropulsion || piece.IsEngine)
            Positive(piece.Isp, nameof(piece.Isp));

        void Positive(double value, string field) =>
            Assert.True(double.IsFinite(value) && value > 0, $"{id}: {field}={value}, se exige finito y positivo.");

        void NonNegative(double value, string field) =>
            Assert.True(double.IsFinite(value) && value >= 0, $"{id}: {field}={value}, se exige finito y no negativo.");
    }
}
