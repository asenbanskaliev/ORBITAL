using System;
using Ors.Core.Career;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Cierra las ramas de la economía de carrera que la suite no vigilaba: el monto
/// del premio, el identificador en blanco, el desbloqueo repetido en el archivo,
/// la búsqueda de la pieza que entrega una mejora, y el borde de los fondos
/// justos al listar y al comprar una mejora.
///
/// Cada método falla con la mutación concreta que se anota en
/// <c>analisis/PRUEBAS-DIENTES-CARRERA.md</c>: no son pruebas de cobertura, son
/// el clavo que fija la regla que la mutación mueve.
/// </summary>
public class CareerEconomyGuardTests
{
    // Mejora raíz: no exige nada y cuesta 250 créditos.
    private const string RootUpgrade = "upgrade_rcs";

    // Mejora de la segunda capa: exige RootUpgrade y cuesta 700 créditos.
    private const string GatedUpgrade = "upgrade_docking";

    /// <summary>
    /// El premio de una misión tiene que ser un monto finito y positivo. Ni el
    /// cero ni un valor negativo ni un no finito se acreditan, y el estado queda
    /// intacto: no hay fondos de regalo ni misión contada.
    /// </summary>
    [Fact]
    public void UnPremioQueNoEsPositivoYFinito_SeRechazaSinTocarElEstado()
    {
        var career = CareerRules.NewCareer();
        double fundsBefore = career.Funds;

        foreach (double amount in new[] { 0.0, -1.0, double.NaN, double.PositiveInfinity })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CareerRules.Award(career, amount));
        }

        Assert.Equal(fundsBefore, career.Funds, 6);
        Assert.Equal(0, career.CompletedMissions);
    }

    /// <summary>
    /// Una pieza sin identificador se rechaza con su propio motivo, distinto del
    /// de una pieza que no existe: el mensaje dice que falta el identificador y
    /// no inventa un nombre de pieza vacío. Vale para la compra y para la
    /// consulta de construcción, que comparten el motivo.
    /// </summary>
    [Fact]
    public void UnaPiezaSinIdentificador_SeRechazaConSuPropioMotivo()
    {
        var career = CareerRules.NewCareer();
        double fundsBefore = career.Funds;
        int unlockedBefore = career.UnlockedParts.Count;

        UnlockResult result = CareerRules.Buy(career, "   ");

        Assert.False(result.Success);
        Assert.Contains("identificador", result.Rejection);
        Assert.Equal(fundsBefore, career.Funds, 6);
        Assert.Equal(unlockedBefore, career.UnlockedParts.Count);

        Assert.False(CareerRules.CanBuild(career, new[] { "   " }, out string buildRejection));
        Assert.Contains("identificador", buildRejection);
    }

    /// <summary>
    /// Un archivo de carrera que repite una pieza desbloqueada se lee con una
    /// sola entrada: el desbloqueo pasa por la misma puerta que la compra y no
    /// acumula duplicados.
    /// </summary>
    [Fact]
    public void UnDesbloqueoRepetidoEnElArchivo_SeLeeUnaSolaVez()
    {
        const string json = """
            {
              "Version": 1,
              "Funds": 1200,
              "UnlockedParts": [ "capsule_small", "capsule_small" ],
              "CompletedMissions": 0
            }
            """;

        CareerState loaded = CareerState.FromJson(json);

        Assert.Single(loaded.UnlockedParts);
        Assert.Equal("capsule_small", loaded.UnlockedParts[0]);
        Assert.True(CareerRules.IsUnlocked(loaded, "capsule_small"));
    }

    /// <summary>
    /// La búsqueda de la pieza que entrega una mejora ignora mayúsculas y
    /// minúsculas, como el resto de las búsquedas por identificador del árbol y
    /// del catálogo: la escena puede consultar con el identificador que tenga a
    /// mano y la respuesta es la misma.
    /// </summary>
    [Fact]
    public void LaPiezaDeUnaMejora_SeReconoceSinDistinguirMayusculas()
    {
        CareerUpgrade? canonical = UpgradeTree.UpgradeForPart("rcs_thruster");
        CareerUpgrade? variant = UpgradeTree.UpgradeForPart("RCS_Thruster");

        Assert.NotNull(canonical);
        Assert.Equal(RootUpgrade, canonical.Id);
        Assert.NotNull(variant);
        Assert.Equal(RootUpgrade, variant.Id);
        Assert.Same(canonical, variant);
    }

    /// <summary>
    /// Los fondos justos alcanzan. Una mejora que cuesta exactamente el saldo
    /// disponible aparece en las siguientes y se puede comprar, dejando el saldo
    /// en cero: el borde es "alcanza", no "sobra".
    /// </summary>
    [Fact]
    public void UnaMejoraConLosFondosJustos_SeOfreceYSeCompra()
    {
        var career = CareerRules.NewCareer();
        career.Funds = 10_000;
        Assert.True(UpgradeRules.Buy(career, UpgradeTree.Find(RootUpgrade)!));

        CareerUpgrade gated = UpgradeTree.Find(GatedUpgrade)!;
        career.Funds = gated.Cost;

        Assert.Contains(gated, UpgradeTree.Next(career));
        Assert.True(UpgradeRules.CanBuy(career, gated, out string rejection));
        Assert.Equal(string.Empty, rejection);

        Assert.True(UpgradeRules.Buy(career, gated));
        Assert.Equal(0.0, career.Funds, 6);
        Assert.True(CareerUpgrades.IsPurchased(career, GatedUpgrade));
    }
}
