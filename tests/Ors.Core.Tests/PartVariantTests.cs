using Ors.Core.Career;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica que las variantes de una pieza se deriven del catálogo existente:
/// una familia agrupa las piezas que comparten prefijo y categoría, cada
/// variante conserva las dimensiones, la masa seca y la capacidad de su pieza,
/// y el precio sale de <see cref="CareerRules.PriceOf"/> en lugar de una tabla
/// paralela.
/// </summary>
public class PartVariantTests
{
    [Fact]
    public void LosTanquesDelCatalogo_FormanUnaFamilia()
    {
        IReadOnlyList<PartVariant> familia = PartVariants.For("tank_1x2");

        Assert.Equal(
            new[] { "tank_1x2", "tank_2x4", "tank_2x8", "tank_4x8" },
            familia.Select(v => v.Id).ToArray());

        // Una sola pieza base para toda la familia: la variante más chica.
        Assert.All(familia, v => Assert.Equal("tank_1x2", v.BasePartId));

        // Las dimensiones, la masa y la capacidad salen del catálogo.
        PartVariant grande = familia.Single(v => v.Id == "tank_4x8");
        PartDefinition definicion = PartCatalog.Require("tank_4x8");
        Assert.Equal(definicion.Width, grande.Width, 9);
        Assert.Equal(definicion.Height, grande.Height, 9);
        Assert.Equal(definicion.DryMass, grande.DryMass, 9);
        Assert.Equal(definicion.FuelCapacity, grande.FuelCapacity!.Value, 9);

        // Toda pieza del catálogo cae en exactamente una familia.
        int variantes = PartVariants.All().Sum(f => f.Count);
        Assert.Equal(PartCatalog.All.Count, variantes);
    }

    [Fact]
    public void CadaVariante_TieneElCosteDeSuPieza()
    {
        IReadOnlyList<PartVariant> familia = PartVariants.For("tank_1x2");

        foreach (PartVariant variante in familia)
        {
            Assert.Equal(CareerRules.PriceOf(variante.Id), variante.Cost);
        }

        // Precio de la fórmula documentada: base de tanque 80 + 10 por tonelada seca.
        Assert.Equal(85, familia.Single(v => v.Id == "tank_1x2").Cost);
        Assert.Equal(160, familia.Single(v => v.Id == "tank_4x8").Cost);
    }

    [Fact]
    public void PiezasDeDistintaCategoria_NoSeAgrupanAunqueCompartanPrefijo()
    {
        var piezas = new[]
        {
            new PartDefinition
            {
                Id = "tank_prueba_chico",
                DisplayName = "Tanque de prueba chico",
                Category = PartCategory.FuelTank,
                Width = 1, Height = 2,
                DryMass = 0.5,
                FuelCapacity = 4.5,
            },
            new PartDefinition
            {
                Id = "tank_prueba_aleta",
                DisplayName = "Aleta de prueba",
                Category = PartCategory.Aerodynamic,
                Width = 1, Height = 2,
                DryMass = 0.1,
            },
        };

        IReadOnlyList<IReadOnlyList<PartVariant>> familias = PartVariants.Detect(piezas, _ => 0);

        // El prefijo "tank_prueba" es el mismo, pero la categoría no: dos familias.
        Assert.Equal(2, familias.Count);
        Assert.All(familias, familia => Assert.Single(familia));
        Assert.Contains(familias, f => f[0].Id == "tank_prueba_chico");
        Assert.Contains(familias, f => f[0].Id == "tank_prueba_aleta");
    }

    [Fact]
    public void UnaPiezaSinHermanas_TieneUnaSolaVariante()
    {
        IReadOnlyList<PartVariant> familia = PartVariants.For("fin_small");

        PartVariant variante = Assert.Single(familia);
        Assert.Equal("fin_small", variante.Id);
        Assert.Equal("fin_small", variante.BasePartId);
        Assert.Equal(CareerRules.PriceOf("fin_small"), variante.Cost);
        // Una aleta no almacena combustible: la capacidad queda ausente.
        Assert.Null(variante.FuelCapacity);
    }
}
