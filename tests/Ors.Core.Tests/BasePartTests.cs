using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la pieza de base en el catálogo y en la carrera (unidad 1 del
/// diseño de bases): es una Utility de 2×2, entra al precio que ya tiene esa
/// categoría y la cobertura documentada no cambia.
///
/// La pieza es propia del proyecto: no existe en el referencia del juego de
/// referencia, así que sus valores son elección declarada y esta prueba los
/// fija para que un ajuste silencioso se vea como un cambio de balance.
/// </summary>
public class BasePartTests
{
    private const string BasePart = "base_core_2x2";

    [Fact]
    public void LaPiezaExisteYSePagaComoUtility()
    {
        PartDefinition part = PartCatalog.Require(BasePart);

        Assert.Equal(PartCategory.Utility, part.Category);
        Assert.Equal(2.0, part.Width, 9);
        Assert.Equal(2.0, part.Height, 9);
        Assert.Equal(1.8, part.DryMass, 9);
        Assert.Equal(400.0, part.HeatTolerance, 9);
        Assert.Equal(12.5, part.CrashTolerance, 9);

        // La pieza se reconoce por su definición y no por una tabla lateral.
        Assert.True(BaseRules.IsBaseModule(part));

        // Utility: 100 de base + 10 por tonelada seca × 1,8 t = 118 créditos.
        Assert.Equal(118, CareerRules.PriceOf(BasePart));

        // Un crédito menos no alcanza, no se descuenta nada y sigue bloqueada.
        var poor = new CareerState { Funds = 117 };
        UnlockResult rejected = CareerRules.Buy(poor, BasePart);

        Assert.False(rejected.Success);
        Assert.Contains("fondos", rejected.Rejection);
        Assert.Equal(117.0, poor.Funds, 6);
        Assert.False(CareerRules.IsUnlocked(poor, BasePart));

        // Con los fondos de una carrera nueva entra y descuenta su precio.
        var career = new CareerState { Funds = CareerRules.StartingFunds };
        UnlockResult bought = CareerRules.Buy(career, BasePart);

        Assert.True(bought.Success);
        Assert.Null(bought.Rejection);
        Assert.True(CareerRules.IsUnlocked(career, BasePart));
        Assert.Equal(CareerRules.StartingFunds - 118.0, career.Funds, 6);
    }

    [Fact]
    public void LaBaseEncimaDeUnMotor_LoDejaSinEncender()
    {
        var vessel = new Vessel("Tapada");
        PartInstance motor = vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        PartInstance basePart = vessel.AddPart(PartCatalog.Require(BasePart), 0, 2);

        // La cobertura no se exceptúa: una pieza sólida de 2×2 encima de la
        // tobera tapa de verdad, y el criterio 6 del diseño fija ese
        // comportamiento a propósito.
        Assert.True(CoverageRules.IsCovered(vessel, motor));

        string? reason = CoverageRules.WhyCovered(vessel, motor);
        Assert.NotNull(reason);
        Assert.Contains(basePart.Definition.DisplayName, reason);

        vessel.SetEngines(true);

        Assert.False(motor.EngineOn);
        Assert.Equal(0.0, motor.EffectiveThrust(1.0), 9);
    }
}
