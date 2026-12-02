using Ors.Core.Career;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «fondos» de C14 (R23, tarea T-C14-16): comprar y cobrar premios no
/// crea ni destruye creditos. La unica variacion declarada del saldo es un
/// premio acreditado y un gasto cobrado, asi que sobre cualquier secuencia de
/// operaciones vale
/// <code>
///   saldo_final = saldo_inicial + premios - gastos
/// </code>
/// y el saldo nunca queda negativo.
///
/// El oraculo es una cuenta de la prueba, no una lectura del escritor:
/// <list type="bullet">
/// <item>el precio se recalcula con la formula declarada (base por categoria mas
/// diez creditos por tonelada seca, redondeado al entero mas cercano), con la
/// tabla de bases escrita aca;</item>
/// <item>el gasto de una mejora es su <see cref="CareerUpgrade.Cost"/>, que es
/// el dato del arbol y no el resultado de la compra;</item>
/// <item>el conjunto de piezas desbloqueadas y de mejoras compradas lo lleva la
/// propia prueba, asi que la aceptacion de cada operacion se decide con la regla
/// escrita (no desbloqueada, no entregada por una mejora, los fondos alcanzan) y
/// no con lo que devolvio la compra.</item>
/// </list>
/// El premio se acredita con <see cref="CareerRules.Award"/> y la mision cuenta
/// una vez por premio aceptado, que es la segunda mitad del estado economico.
///
/// Dominio y cotas: 100 operaciones, semilla literal <c>20261209</c>, premios en
/// <c>[0.5, 400]</c> creditos, compras de piezas de todo el catalogo y de
/// mejoras de todo el arbol, y una compra de la pieza mas cara cada cuatro
/// operaciones para que el rechazo por fondos caiga dentro de la secuencia. La
/// tolerancia del saldo es <c>1e-9</c> absoluta sobre creditos: la cuenta es una
/// suma de enteros y premios, sin redondeo propio.
/// </summary>
public class PropertyCareerFundsTests
{
    /// <summary>Semilla literal del generador de operaciones.</summary>
    private const int Seed = 20261209;

    /// <summary>Operaciones de la secuencia.</summary>
    private const int Samples = 100;

    /// <summary>Fondos con los que arranca una carrera nueva, en creditos.</summary>
    private const double StartingFunds = 1200.0;

    /// <summary>Piezas que una carrera nueva trae desbloqueadas, sin pagarlas.</summary>
    private static readonly string[] StarterParts =
    {
        "capsule_small",
        "tank_1x2",
        "engine_kolibri",
        "parachute_2x1",
        "fin_small",
    };

    /// <summary>
    /// Precio de una pieza segun la formula declarada: base por categoria mas
    /// diez creditos por tonelada de masa seca, redondeado al entero mas cercano
    /// con el punto medio alejandose de cero.
    /// </summary>
    private static int PriceOf(PartDefinition part)
        => (int)System.Math.Round(
            BasePrice(part.Category) + 10.0 * part.DryMass,
            MidpointRounding.AwayFromZero);

    /// <summary>
    /// Precio base por categoria, en creditos. La tabla se escribe aca a
    /// proposito: leerla del codigo haria que una mutacion de una base moviera
    /// la expectativa junto con el resultado.
    /// </summary>
    private static int BasePrice(PartCategory category) => category switch
    {
        PartCategory.Command => 500,
        PartCategory.FuelTank => 80,
        PartCategory.Engine => 400,
        PartCategory.Structural => 40,
        PartCategory.Aerodynamic => 120,
        PartCategory.Utility => 100,
        PartCategory.Separator => 250,
        PartCategory.Docking => 300,
        PartCategory.Rcs => 150,
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "categoria sin precio"),
    };

    /// <summary>Mejora que entrega cada pieza del arbol, por pieza.</summary>
    private static Dictionary<string, CareerUpgrade> UpgradesByPart()
    {
        var map = new Dictionary<string, CareerUpgrade>(StringComparer.OrdinalIgnoreCase);

        foreach (CareerUpgrade upgrade in UpgradeTree.All)
        {
            foreach (string partId in upgrade.UnlockedParts)
            {
                map[partId] = upgrade;
            }
        }

        return map;
    }

    /// <summary>
    /// R23: sobre una secuencia aleatoria de premios, compras de pieza y compras
    /// de mejora, el saldo despues de cada operacion es el inicial mas los
    /// premios menos los gastos, y nunca es negativo. Una operacion rechazada
    /// deja el saldo y el progreso como estaban.
    /// </summary>
    [Fact]
    public void ComprasYPremios_ConservanLosCreditosYElSaldoNuncaEsNegativo()
    {
        var rng = new Random(Seed);
        CareerState career = CareerRules.NewCareer();

        var unlocked = new HashSet<string>(StarterParts, StringComparer.OrdinalIgnoreCase);
        var purchased = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, CareerUpgrade> upgradesByPart = UpgradesByPart();

        double expectedFunds = StartingFunds;
        double awarded = 0.0;
        double spent = 0.0;
        int missions = 0;
        int accepted = 0;
        int rejected = 0;

        PartDefinition[] catalog = PartCatalog.All.ToArray();
        PartDefinition mostExpensive = catalog.OrderByDescending(PriceOf).First();

        for (int i = 0; i < Samples; i++)
        {
            double fundsBefore = career.Funds;
            string where = $"muestra {i} saldo={fundsBefore:F2} esperado={expectedFunds:F2}";

            bool succeeded;

            switch (i % 4)
            {
                case 0:
                {
                    // Premio de mision: acredita y cuenta una mision.
                    double amount = 0.5 + 399.5 * rng.NextDouble();
                    int missionsBefore = career.CompletedMissions;

                    CareerRules.Award(career, amount);

                    awarded += amount;
                    expectedFunds += amount;
                    missions++;
                    succeeded = true;

                    Assert.Equal(missionsBefore + 1, career.CompletedMissions);
                    break;
                }

                case 3:
                {
                    // La pieza mas cara del catalogo: con el saldo que dejan los
                    // premios de este dominio, este caso ejercita el rechazo por
                    // fondos dentro de la misma secuencia.
                    succeeded = AssertBuy(
                        career, mostExpensive, unlocked, upgradesByPart, ref expectedFunds, ref spent, where);
                    break;
                }

                case 1:
                {
                    PartDefinition part = catalog[rng.Next(catalog.Length)];
                    succeeded = AssertBuy(
                        career, part, unlocked, upgradesByPart, ref expectedFunds, ref spent, where);
                    break;
                }

                default:
                {
                    CareerUpgrade upgrade = UpgradeTree.All[rng.Next(UpgradeTree.All.Count)];
                    succeeded = AssertBuyUpgrade(
                        career, upgrade, purchased, unlocked, ref expectedFunds, ref spent, where);
                    break;
                }
            }

            if (succeeded)
            {
                accepted++;
            }
            else
            {
                rejected++;
            }

            // La conservacion: el saldo es el inicial mas lo acreditado menos lo
            // gastado, sin ningun otro termino.
            Assert.True(
                System.Math.Abs(career.Funds - expectedFunds) <= 1e-9,
                $"el saldo quedo en {career.Funds:F6} y la conservacion pide {expectedFunds:F6} "
                + $"(inicial {StartingFunds} + premios {awarded:F6} - gastos {spent:F6}) en la {where}");

            Assert.True(career.Funds >= 0.0, $"el saldo quedo negativo ({career.Funds:F6}) en la {where}");
            Assert.Equal(missions, career.CompletedMissions);
            Assert.Equal(unlocked.Count, career.UnlockedParts.Count);
        }

        Assert.True(accepted > 0, $"ninguna operacion se acepto de {Samples}");
        Assert.True(rejected > 0, "el dominio no ejercita ningun rechazo: la mitad de la regla queda sin probar");
    }

    /// <summary>
    /// El borde del saldo: una pieza que cuesta exactamente lo disponible se
    /// compra y deja el saldo en cero; un credito menos se rechaza con el motivo
    /// exacto y no toca ni el saldo ni la lista de desbloqueos.
    /// </summary>
    [Fact]
    public void ElPrecioExactoAlcanzaYUnCreditoMenosSeRechazaSinTocarNada()
    {
        PartDefinition part = PartCatalog.Require("engine_hawk");
        int price = PriceOf(part);

        Assert.True(price > 0, "la pieza del borde tiene que costar algo");

        // Fondos justos: la compra entra y el saldo queda en cero.
        CareerState exact = CareerRules.NewCareer();
        exact.Funds = price;

        UnlockResult bought = CareerRules.Buy(exact, part.Id);

        Assert.True(bought.Success, bought.Rejection);
        Assert.Null(bought.Rejection);
        Assert.Equal(0.0, exact.Funds, 9);
        Assert.True(CareerRules.IsUnlocked(exact, part.Id));

        // Un credito menos: se rechaza, el saldo no se toca y la pieza sigue
        // bloqueada.
        CareerState scarce = CareerRules.NewCareer();
        scarce.Funds = price - 1;
        int unlockedBefore = scarce.UnlockedParts.Count;

        UnlockResult refused = CareerRules.Buy(scarce, part.Id);

        Assert.False(refused.Success);
        Assert.Equal(
            $"fondos insuficientes para '{part.Id}': cuesta {price} y hay {scarce.Funds}",
            refused.Rejection);
        Assert.Equal(price - 1, scarce.Funds, 9);
        Assert.False(CareerRules.IsUnlocked(scarce, part.Id));
        Assert.Equal(unlockedBefore, scarce.UnlockedParts.Count);
    }

    /// <summary>
    /// Intenta comprar una pieza y compara el resultado con la regla escrita.
    /// Devuelve si la compra se acepto y deja el oraculo actualizado con el gasto
    /// cuando corresponde.
    /// </summary>
    private static bool AssertBuy(
        CareerState career,
        PartDefinition part,
        HashSet<string> unlocked,
        Dictionary<string, CareerUpgrade> upgradesByPart,
        ref double expectedFunds,
        ref double spent,
        string where)
    {
        int price = PriceOf(part);
        bool alreadyUnlocked = unlocked.Contains(part.Id);
        bool fromUpgrade = upgradesByPart.TryGetValue(part.Id, out CareerUpgrade? upgrade);
        bool affordable = career.Funds >= price;
        bool shouldSucceed = !alreadyUnlocked && !fromUpgrade && affordable;

        double fundsBefore = career.Funds;
        int unlockedBefore = career.UnlockedParts.Count;

        UnlockResult result = CareerRules.Buy(career, part.Id);

        Assert.True(
            result.Success == shouldSucceed,
            $"la compra de '{part.Id}' devolvio {result.Success} y la regla pide {shouldSucceed} "
            + $"(desbloqueada={alreadyUnlocked} mejora={fromUpgrade} precio={price} "
            + $"saldo={fundsBefore:F2}) en la {where}");

        if (shouldSucceed)
        {
            Assert.Null(result.Rejection);
            Assert.True(CareerRules.IsUnlocked(career, part.Id), $"'{part.Id}' no quedo desbloqueada en la {where}");
            Assert.Equal(unlockedBefore + 1, career.UnlockedParts.Count);

            unlocked.Add(part.Id);
            spent += price;
            expectedFunds -= price;
        }
        else
        {
            string expected = alreadyUnlocked
                ? $"la pieza '{part.Id}' ya está desbloqueada"
                : fromUpgrade
                    ? $"la pieza '{part.Id}' se obtiene con la mejora '{upgrade!.Name}' ({upgrade.Id}); "
                      + "no se compra por separado"
                    : $"fondos insuficientes para '{part.Id}': cuesta {price} y hay {fundsBefore}";

            Assert.Equal(expected, result.Rejection);
            Assert.Equal(fundsBefore, career.Funds, 9);
            Assert.Equal(unlockedBefore, career.UnlockedParts.Count);
        }

        return shouldSucceed;
    }

    /// <summary>
    /// Intenta comprar una mejora y compara el resultado con la regla escrita:
    /// no comprada, requisito satisfecho y fondos suficientes.
    /// </summary>
    private static bool AssertBuyUpgrade(
        CareerState career,
        CareerUpgrade upgrade,
        HashSet<string> purchased,
        HashSet<string> unlocked,
        ref double expectedFunds,
        ref double spent,
        string where)
    {
        bool alreadyPurchased = purchased.Contains(upgrade.Id);
        bool requirementMet = upgrade.Requires is null || purchased.Contains(upgrade.Requires);
        bool affordable = career.Funds >= upgrade.Cost;
        bool shouldSucceed = !alreadyPurchased && requirementMet && affordable;

        double fundsBefore = career.Funds;
        int unlockedBefore = career.UnlockedParts.Count;

        bool succeeded = UpgradeRules.Buy(career, upgrade);

        Assert.True(
            succeeded == shouldSucceed,
            $"la compra de la mejora '{upgrade.Id}' devolvio {succeeded} y la regla pide {shouldSucceed} "
            + $"(comprada={alreadyPurchased} requisito={requirementMet} costo={upgrade.Cost} "
            + $"saldo={fundsBefore:F2}) en la {where}");

        if (shouldSucceed)
        {
            Assert.True(CareerUpgrades.IsPurchased(career, upgrade.Id));

            purchased.Add(upgrade.Id);
            spent += upgrade.Cost;
            expectedFunds -= upgrade.Cost;

            foreach (string partId in upgrade.UnlockedParts)
            {
                Assert.True(CareerRules.IsUnlocked(career, partId), $"la mejora no desbloqueo '{partId}' en la {where}");
                unlocked.Add(partId);
            }
        }
        else
        {
            Assert.Equal(fundsBefore, career.Funds, 9);
            Assert.Equal(unlockedBefore, career.UnlockedParts.Count);

            // El rechazo no cambia el progreso: una mejora ya comprada sigue
            // comprada y una que no lo estaba sigue sin estarlo.
            Assert.Equal(alreadyPurchased, CareerUpgrades.IsPurchased(career, upgrade.Id));
        }

        return shouldSucceed;
    }
}
