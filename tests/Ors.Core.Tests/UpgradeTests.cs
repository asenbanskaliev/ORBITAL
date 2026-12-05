using Ors.Core.Career;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica el árbol de mejoras de carrera: una mejora sin fondos no se puede
/// comprar, una compra descuenta y desbloquea, una mejora ya comprada no se
/// repite, una mejora con requisito no aparece hasta comprar el anterior, y el
/// progreso sobrevive al viaje por JSON.
/// </summary>
public class UpgradeTests
{
    // Mejora raíz del árbol: no exige nada y cuesta 250 créditos.
    private const string RootUpgrade = "upgrade_rcs";

    // Mejora de la segunda capa: exige RootUpgrade comprada.
    private const string GatedUpgrade = "upgrade_docking";

    // Pieza que viaja dentro de RootUpgrade.
    private const string BundledPart = "rcs_thruster";

    [Fact]
    public void LaLicenciaSolarAnteriorDesbloqueaElPanelSinRecomprarNiDuplicar()
    {
        const string oldUpgrades = """
            {
              "Version": 1,
              "PurchasedUpgrades": ["upgrade_staging", "upgrade_solar"]
            }
            """;
        var career = CareerRules.NewCareer();
        Assert.False(CareerRules.IsUnlocked(career, FixedSolarPanel.Id));
        double funds = career.Funds;

        CareerUpgrades.FromJson(oldUpgrades, career);
        CareerUpgrades.FromJson(oldUpgrades, career);

        Assert.Single(career.UnlockedParts, id => id == FixedSolarPanel.Id);
        Assert.True(CareerRules.CanBuild(career, new[] { FixedSolarPanel.Id }, out _));
        Assert.Equal(funds, career.Funds);
        Assert.Equal(198, CareerRules.MissionReward);
    }

    [Fact]
    public void SinFondos_NoSePuedeComprarUnaMejora()
    {
        var career = new CareerState { Funds = 10 };
        CareerUpgrade upgrade = UpgradeTree.Find(RootUpgrade)!;

        bool canBuy = UpgradeRules.CanBuy(career, upgrade, out string rejection);

        Assert.False(canBuy);
        Assert.Contains("fondos", rejection);
        Assert.False(UpgradeRules.Buy(career, upgrade));
        Assert.False(CareerUpgrades.IsPurchased(career, RootUpgrade));
        Assert.False(UpgradeRules.HasFeature(career, UpgradeFeature.Rcs));
        Assert.Equal(10, career.Funds, 6);
        Assert.DoesNotContain(upgrade, UpgradeTree.Next(career));
    }

    [Fact]
    public void ConFondos_ComprarDescuentaYDesbloquea()
    {
        var career = CareerRules.NewCareer();
        CareerUpgrade upgrade = UpgradeTree.Find(RootUpgrade)!;
        double fundsBefore = career.Funds;
        Assert.True(fundsBefore >= upgrade.Cost);

        bool canBuy = UpgradeRules.CanBuy(career, upgrade, out string rejection);
        Assert.True(canBuy);
        Assert.Equal(string.Empty, rejection);

        Assert.True(UpgradeRules.Buy(career, upgrade));

        Assert.Equal(fundsBefore - upgrade.Cost, career.Funds, 6);
        Assert.True(CareerUpgrades.IsPurchased(career, RootUpgrade));
        Assert.True(UpgradeRules.HasFeature(career, UpgradeFeature.Rcs));
        Assert.True(CareerRules.IsUnlocked(career, BundledPart));
    }

    [Fact]
    public void UnaMejoraComprada_NoSeCompraDosVeces()
    {
        var career = CareerRules.NewCareer();
        career.Funds = 10_000;
        CareerUpgrade upgrade = UpgradeTree.Find(RootUpgrade)!;
        Assert.True(UpgradeRules.Buy(career, upgrade));
        double fundsAfterFirst = career.Funds;

        bool canBuy = UpgradeRules.CanBuy(career, upgrade, out string rejection);

        Assert.False(canBuy);
        Assert.Contains("ya está comprada", rejection);
        Assert.False(UpgradeRules.Buy(career, upgrade));
        Assert.Equal(fundsAfterFirst, career.Funds, 6);
        Assert.DoesNotContain(upgrade, UpgradeTree.Next(career));
    }

    [Fact]
    public void UnaMejoraBloqueadaPorOtra_NoApareceEnLasSiguientes()
    {
        var career = CareerRules.NewCareer();
        career.Funds = 10_000;
        CareerUpgrade gated = UpgradeTree.Find(GatedUpgrade)!;

        Assert.DoesNotContain(gated, UpgradeTree.Next(career));
        Assert.False(UpgradeRules.CanBuy(career, gated, out string rejection));
        Assert.Contains("requiere", rejection);
        Assert.False(UpgradeRules.Buy(career, gated));
        Assert.False(CareerUpgrades.IsPurchased(career, GatedUpgrade));
        Assert.Equal(10_000, career.Funds, 6);

        Assert.True(UpgradeRules.Buy(career, UpgradeTree.Find(RootUpgrade)!));

        Assert.Contains(gated, UpgradeTree.Next(career));
        Assert.True(UpgradeRules.CanBuy(career, gated, out string afterPurchase));
        Assert.Equal(string.Empty, afterPurchase);
    }

    [Fact]
    public void ElProgresoDeMejoras_SeGuardaYCarga()
    {
        var career = CareerRules.NewCareer();
        career.Funds = 10_000;
        Assert.True(UpgradeRules.Buy(career, UpgradeTree.Find(RootUpgrade)!));
        Assert.True(UpgradeRules.Buy(career, UpgradeTree.Find(GatedUpgrade)!));
        double fundsBeforeSave = career.Funds;

        string json = CareerUpgrades.ToJson(career);

        Assert.Contains("\n", json);
        Assert.Contains("PurchasedUpgrades", json);
        Assert.Equal(fundsBeforeSave, career.Funds, 6);

        var loaded = CareerRules.NewCareer();
        double fundsBeforeLoad = loaded.Funds;

        CareerUpgrades.FromJson(json, loaded);

        Assert.True(CareerUpgrades.IsPurchased(loaded, RootUpgrade));
        Assert.True(CareerUpgrades.IsPurchased(loaded, GatedUpgrade));
        Assert.True(UpgradeRules.HasFeature(loaded, UpgradeFeature.Docking));
        Assert.False(CareerUpgrades.IsPurchased(loaded, "upgrade_solar"));
        Assert.Equal(2, CareerUpgrades.Ids(loaded).Count);

        // Este archivo restaura mejoras; los fondos y las piezas siguen siendo
        // responsabilidad del archivo de CareerState.
        Assert.Equal(fundsBeforeLoad, loaded.Funds, 6);
        Assert.False(CareerRules.IsUnlocked(loaded, BundledPart));
    }
}
