using System.Linq;
using Ors.Core.Career;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Verifica la economía de carrera: una pieza bloqueada no deja construir, una
/// compra descuenta y desbloquea, una compra imposible se rechaza sin tocar el
/// estado, y el estado sobrevive al viaje por JSON.
/// </summary>
public class CareerTests
{
    // La carrera entrega esta pieza desbloqueada al empezar.
    private const string StarterPart = "capsule_small";

    // La carrera no entrega esta pieza: sirve como bloqueada en las pruebas.
    private const string LockedPart = "engine_hawk";

    [Fact]
    public void UnaPiezaBloqueada_NoDejaConstruir()
    {
        var career = CareerRules.NewCareer();
        Assert.True(CareerRules.IsUnlocked(career, StarterPart));
        Assert.False(CareerRules.IsUnlocked(career, LockedPart));
        double fundsBefore = career.Funds;

        bool canBuild = CareerRules.CanBuild(career, new[] { StarterPart, LockedPart }, out string rejection);

        Assert.False(canBuild);
        Assert.Contains(LockedPart, rejection);
        Assert.Contains("desbloqueada", rejection);
        Assert.Equal(fundsBefore, career.Funds, 6);
    }

    /// <summary>
    /// La otra mitad de la regla: una vez comprada la pieza, el mismo disenio se
    /// puede construir. Consultar no gasta: los fondos quedan donde la compra
    /// los dejo.
    /// </summary>
    [Fact]
    public void UnaPiezaComprada_DejaConstruir()
    {
        var career = CareerRules.NewCareer();
        Assert.True(CareerRules.Buy(career, LockedPart).Success);
        double fundsAfterBuy = career.Funds;

        bool canBuild = CareerRules.CanBuild(
            career, new[] { StarterPart, LockedPart }, out string rejection);

        Assert.True(canBuild);
        Assert.Equal(string.Empty, rejection);
        Assert.Equal(fundsAfterBuy, career.Funds, 6);
    }

    [Fact]
    public void ComprarSinFondos_SeRechazaSinCambiarNada()
    {
        var career = new CareerState { Funds = 10 };

        var result = CareerRules.Buy(career, LockedPart);

        Assert.False(result.Success);
        string rejection = result.Rejection ?? string.Empty;
        Assert.Contains("fondos", rejection);
        Assert.Equal(10, career.Funds, 6);
        Assert.False(CareerRules.IsUnlocked(career, LockedPart));
        Assert.Equal(0, career.CompletedMissions);
    }

    [Fact]
    public void ComprarConFondos_DescuentaYDesbloquea()
    {
        var career = CareerRules.NewCareer();
        // Precio fijado por la fórmula documentada: base de motor 400 + 10 × 3,5 t.
        int price = CareerRules.PriceOf(LockedPart);
        Assert.Equal(435, price);
        double fundsBefore = career.Funds;
        Assert.True(fundsBefore >= price);

        var result = CareerRules.Buy(career, LockedPart);

        Assert.True(result.Success);
        Assert.Null(result.Rejection);
        Assert.True(CareerRules.IsUnlocked(career, LockedPart));
        Assert.Equal(fundsBefore - price, career.Funds, 6);
    }

    // La mejora entrega esta pieza; por eso no se compra suelta.
    private const string BundledPart = "rcs_thruster";
    private const string BundlingUpgrade = "upgrade_rcs";

    /// <summary>
    /// Regla del árbol: una pieza que declara una mejora en `UnlockedParts` no
    /// se compra por separado, aunque el jugador tenga fondos. El rechazo nombra
    /// la mejora y el estado queda intacto. Comprar la mejora sí la entrega.
    /// </summary>
    [Fact]
    public void UnaPiezaQueDependeDeUnaMejora_NoSeCompraSuelta()
    {
        var career = CareerRules.NewCareer();
        career.Funds = 10_000;
        double fundsBefore = career.Funds;

        var result = CareerRules.Buy(career, BundledPart);

        Assert.False(result.Success);
        string rejection = result.Rejection ?? string.Empty;
        Assert.Contains(BundledPart, rejection);
        Assert.Contains(BundlingUpgrade, rejection);
        Assert.Equal(fundsBefore, career.Funds, 6);
        Assert.False(CareerRules.IsUnlocked(career, BundledPart));

        // La mejora sí la entrega; ya desbloqueada, la compra suelta se rechaza
        // por el motivo de siempre y no vuelve a cobrar.
        Assert.True(UpgradeRules.Buy(career, UpgradeTree.Find(BundlingUpgrade)!));
        Assert.True(CareerRules.IsUnlocked(career, BundledPart));
        double fundsAfterUpgrade = career.Funds;

        var second = CareerRules.Buy(career, BundledPart);

        Assert.False(second.Success);
        Assert.Contains("ya está desbloqueada", second.Rejection);
        Assert.Equal(fundsAfterUpgrade, career.Funds, 6);
    }

    /// <summary>
    /// La puerta nueva no toca a las piezas sueltas: una que ninguna mejora
    /// entrega se sigue comprando al precio de `PriceOf`.
    /// </summary>
    [Fact]
    public void UnaPiezaSuelta_SigueComprandose()
    {
        // El booster sólido no está en ninguna mejora del árbol.
        const string loose = "booster_solid_1x2";
        Assert.Null(UpgradeTree.UpgradeForPart(loose));

        var career = CareerRules.NewCareer();
        career.Funds = 10_000;
        int price = CareerRules.PriceOf(loose);

        var result = CareerRules.Buy(career, loose);

        Assert.True(result.Success);
        Assert.Null(result.Rejection);
        Assert.Equal(10_000 - price, career.Funds, 6);
        Assert.True(CareerRules.IsUnlocked(career, loose));
    }

    [Fact]
    public void ComprarDosVeces_LaSegundaSeRechaza()
    {
        var career = CareerRules.NewCareer();
        career.Funds = 10_000;
        Assert.True(CareerRules.Buy(career, LockedPart).Success);
        double fundsAfterFirst = career.Funds;

        var second = CareerRules.Buy(career, LockedPart);

        Assert.False(second.Success);
        Assert.Contains("ya está desbloqueada", second.Rejection);
        Assert.Equal(fundsAfterFirst, career.Funds, 6);
    }

    [Fact]
    public void UnaPiezaQueNoExiste_SeRechazaConMensaje()
    {
        var career = CareerRules.NewCareer();
        career.Funds = 10_000;

        var result = CareerRules.Buy(career, "motor_inventado");

        Assert.False(result.Success);
        string rejection = result.Rejection ?? string.Empty;
        Assert.Contains("motor_inventado", rejection);
        Assert.Contains("catálogo", rejection);
        Assert.Equal(10_000, career.Funds, 6);
        Assert.False(CareerRules.IsUnlocked(career, "motor_inventado"));

        // La misma pieza inexistente también impide construir.
        Assert.False(CareerRules.CanBuild(career, new[] { "motor_inventado" }, out string buildRejection));
        Assert.Contains("motor_inventado", buildRejection);
    }

    /// <summary>
    /// El premio de un vuelo sale del catálogo y no de una cifra suelta: es el
    /// precio promedio de las piezas que una carrera nueva todavía no tiene,
    /// redondeado como los precios. Con el catálogo actual son 198 créditos
    /// (eran 196 antes del ítem 398: las once masas corregidas suben el precio,
    /// que hereda la masa seca en CareerRules).
    /// </summary>
    [Fact]
    public void PremioDeMision_EsElPromedioDeLasPiezasQueLaCarreraNoTrae()
    {
        var starter = CareerRules.NewCareer();
        double[] payable = PartCatalog.All
            .Where(part => part.Id != CentralRecoveryModule.Id && part.Id != FixedSolarPanel.Id)
            .Where(part => !CareerRules.IsUnlocked(starter, part.Id))
            .Select(part => (double)CareerRules.PriceOf(part.Id))
            .ToArray();

        Assert.NotEmpty(payable);
        double expected = System.Math.Round(payable.Average(), MidpointRounding.AwayFromZero);
        Assert.Equal(expected, CareerRules.MissionReward, 6);
        Assert.Equal(198.0, CareerRules.MissionReward, 6);
    }

    /// <summary>
    /// El techo de los fondos iniciales se cierra en vuelos finitos: con 1200 al
    /// empezar y el premio vigente (198 tras el ítem 398), el catálogo completo
    /// queda a 25 aterrizajes.
    ///
    /// El costo del catálogo no es la suma de los precios de las 25 piezas no
    /// iniciales (4951): las nueve que entrega una mejora no se compran sueltas,
    /// se pagan con el costo de esa mejora. La cuenta suma las 16 piezas sueltas
    /// (3222 tras las masas del ítem 398) más las 6 mejoras (2900), o sea 6122,
    /// y los 1200 iniciales dejan 4922 por pagar. La prueba fija el número para
    /// que un cambio de precio, de premio o de árbol no vuelva a dejar piezas
    /// inalcanzables en silencio.
    /// </summary>
    [Fact]
    public void PremioDeMision_CubreElCatalogoRestanteEnVuelosFinitos()
    {
        var starter = CareerRules.NewCareer();

        // Sólo las piezas sin mejora se compran sueltas al precio de PriceOf:
        // las demás viajan dentro de una mejora y no tienen compra propia.
        double looseParts = PartCatalog.All
            .Where(part => !CareerRules.IsUnlocked(starter, part.Id))
            .Where(part => UpgradeTree.UpgradeForPart(part.Id) is null)
            .Sum(part => (double)CareerRules.PriceOf(part.Id));

        double upgrades = UpgradeTree.All.Sum(upgrade => (double)upgrade.Cost);

        double remaining = looseParts + upgrades - CareerRules.StartingFunds;
        int flights = (int)System.Math.Ceiling(remaining / CareerRules.MissionReward);

        int optional = CareerRules.PriceOf(CentralRecoveryModule.Id);
        Assert.Equal(3_222.0, looseParts - optional, 6);
        Assert.Equal(2_900.0, upgrades, 6);
        Assert.Equal(4_922.0, remaining - optional, 6);
        Assert.Equal(25, (int)System.Math.Ceiling((remaining - optional) / CareerRules.MissionReward));
        Assert.Equal(26, flights);
    }

    [Fact]
    public void GuardarYCargar_ConservaFondosYDesbloqueos()
    {
        var career = CareerRules.NewCareer();
        CareerRules.Award(career, 850);
        Assert.True(CareerRules.Buy(career, LockedPart).Success);
        double fundsBefore = career.Funds;
        int unlockedBefore = career.UnlockedParts.Count;

        string json = career.ToJson();
        var loaded = CareerState.FromJson(json);

        Assert.Equal(fundsBefore, loaded.Funds, 6);
        Assert.True(CareerRules.IsUnlocked(loaded, LockedPart));
        Assert.Equal(unlockedBefore, loaded.UnlockedParts.Count);
        Assert.Equal(1, loaded.CompletedMissions);
        Assert.Contains("\n", json);
        Assert.Contains("UnlockedParts", json);
    }
}
