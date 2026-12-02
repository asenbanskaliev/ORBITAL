using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el primer incremento del modelo de recursos: el combustible es una
/// cantidad de la tabla tipada de la pieza, no un escalar aparte. La regla
/// central es que no exista una segunda copia del mismo dato.
/// </summary>
public class ResourceModelTests
{
    [Fact]
    public void Combustible_YRecurso_CompartenLaMismaCantidad()
    {
        var part = new PartInstance(1, PartCatalog.Require("tank_2x4"), 0, 0);

        Assert.Equal(part.Fuel, part.Amount(ResourceId.Fuel), 9);

        part.Fuel = 1.5;
        Assert.Equal(1.5, part.Amount(ResourceId.Fuel), 9);

        part.SetAmount(ResourceId.Fuel, 0.75);
        Assert.Equal(0.75, part.Fuel, 9);
    }

    [Fact]
    public void UnTanque_ArrancaLleno_YUnaPiezaSinTanqueDaCero()
    {
        PartDefinition tank = PartCatalog.Require("tank_2x4");
        var part = new PartInstance(1, tank, 0, 0);
        var strut = new PartInstance(2, PartCatalog.Require("strut_1x1"), 0, 0);

        Assert.Equal(tank.ResourceCapacity(ResourceId.Fuel), part.Amount(ResourceId.Fuel), 9);
        Assert.Equal(18.0, part.Amount(ResourceId.Fuel), 9);
        Assert.Equal(0.0, strut.Amount(ResourceId.Fuel), 9);
    }

    [Fact]
    public void Clonar_ConservaLaCantidadPorRecurso()
    {
        var original = new PartInstance(1, PartCatalog.Require("tank_2x4"), 0, 0);
        original.SetAmount(ResourceId.Fuel, 1.0);

        PartInstance clone = original.Clone();

        Assert.Equal(1.0, clone.Amount(ResourceId.Fuel), 9);

        // El clon es independiente: vaciarlo no toca al original.
        clone.SetAmount(ResourceId.Fuel, 0.0);
        Assert.Equal(1.0, original.Amount(ResourceId.Fuel), 9);
    }
}
