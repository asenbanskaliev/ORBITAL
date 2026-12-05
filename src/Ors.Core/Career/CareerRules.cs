using System.Linq;
using Ors.Core.Parts;

namespace Ors.Core.Career;

/// <summary>
/// Resultado de intentar comprar una pieza. <see cref="Success"/> indica si el
/// desbloqueo ocurrió y <see cref="Rejection"/> explica el motivo cuando no.
///
/// Tiene la misma forma que <see cref="TransferResult"/>: una compra imposible
/// se describe en el resultado, no se lanza como excepción, porque el jugador
/// puede intentarla desde la interfaz en cualquier momento.
/// </summary>
public readonly record struct UnlockResult(bool Success, string? Rejection);

/// <summary>
/// Reglas de la economia de carrera: precio de cada pieza, desbloqueo con
/// fondos y premios de mision.
///
/// El editor consulta <see cref="IsUnlocked"/> y <see cref="Buy"/> pieza por
/// pieza, que es lo que necesita la paleta para colocar y comprar.
/// <see cref="CanBuild"/> valida un disenio entero de una vez y el editor lo
/// consulta al lanzar, cuando un diseno cargado del disco pudo traer piezas que
/// la carrera no compro.
///
/// Todas las reglas viven fuera de <see cref="Vessel"/> y de
/// <see cref="PartCatalog"/>: el catálogo describe qué es una pieza y la
/// carrera decide qué puede usar el jugador. Separarlo permite jugar en modo
/// libre ignorando estas reglas.
///
/// Cómo se consigue una pieza, en tres escalones que no se solapan:
/// <list type="number">
/// <item>Las de <see cref="StarterParts"/> vienen desbloqueadas en una carrera
/// nueva y no se pagan.</item>
/// <item>Las que declara <see cref="UpgradeTree"/> en
/// <see cref="CareerUpgrade.UnlockedParts"/> exigen comprar su mejora; no hay
/// forma de comprarlas por separado.</item>
/// <item>El resto del catálogo, que es la mayoría, se compra pieza por pieza
/// con <see cref="Buy"/> al precio de <see cref="PriceOf"/> y no depende de
/// ninguna mejora. Las piezas que ORS venía sumando (booster sólido, tubería,
/// rueda, torre de escape y globo) están en este escalón: entran al juego con
/// sus créditos y no con una mejora nueva, porque el árbol agrupa capacidades
/// (RCS, térmico, etapas, atraque, aterrizaje, energía) y no hardware suelto.
/// </item>
/// </list>
/// </summary>
public static class CareerRules
{
    /// <summary>
    /// Fondos con los que arranca una carrera nueva, en créditos.
    /// Decisión de diseño: alcanza para un par de desbloqueos chicos o un motor
    /// mediano, no para la pieza más cara del catálogo.
    /// </summary>
    public const double StartingFunds = 1200.0;

    /// <summary>
    /// Créditos que agrega cada tonelada de masa seca al precio de una pieza.
    /// Ver <see cref="PriceOf"/>.
    /// </summary>
    public const double MassPriceFactor = 10.0;

    /// <summary>
    /// Piezas con las que arranca una carrera nueva: lo mínimo para armar un
    /// cohete de una etapa que despegue, orbite y vuelva.
    /// </summary>
    private static readonly string[] StarterParts =
    {
        "capsule_small",
        "tank_1x2",
        "engine_kolibri",
        "parachute_2x1",
        "fin_small",
    };

    /// <summary>
    /// Crea el estado con el que arranca un jugador nuevo.
    ///
    /// El conjunto inicial y los fondos son una decisión de diseño, no datos
    /// extraídos dla obra de referencia: cápsula, tanque chico, motor chico,
    /// paracaídas y aleta son las cinco piezas que necesita un cohete capaz de
    /// despegar, alcanzar órbita baja y volver, y los fondos iniciales dejan
    /// saldo para la primera compra sin regalar la progresión.
    /// </summary>
    public static CareerState NewCareer()
    {
        var career = new CareerState
        {
            Version = CareerState.CurrentVersion,
            Funds = StartingFunds,
        };

        foreach (string partId in StarterParts)
        {
            career.Unlock(partId);
        }

        return career;
    }

    /// <summary>
    /// Precio en créditos de una pieza.
    ///
    /// El catálogo no trae precios y la obra de referencia no publica una tabla
    /// verificable, así que el precio es una calibración propia y no un dato
    /// extraído: categoría base + 10 créditos por tonelada de masa seca. El
    /// término por masa separa a los motores grandes de los chicos dentro de la
    /// misma categoría sin necesitar una tabla pieza por pieza.
    ///
    /// Base por categoría, en créditos:
    ///   Command 500, FuelTank 80, Engine 400, Structural 40, Aerodynamic 120,
    ///   Utility 100, Separator 250, Docking 300, Rcs 150.
    ///
    /// El resultado se redondea al entero más cercano, con el punto medio
    /// alejándose de cero.
    /// </summary>
    /// <exception cref="KeyNotFoundException">El identificador no corresponde a ninguna pieza.</exception>
    public static int PriceOf(string partId)
    {
        PartDefinition part = PartCatalog.Require(partId);
        double raw = BasePrice(part.Category) + MassPriceFactor * part.DryMass;
        return (int)System.Math.Round(raw, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Indica si el jugador puede usar la pieza. Una pieza que no existe en el
    /// catálogo nunca está desbloqueada.
    /// </summary>
    public static bool IsUnlocked(CareerState career, string partId)
    {
        ArgumentNullException.ThrowIfNull(career);
        return career.IsUnlocked(partId);
    }

    /// <summary>
    /// Intenta comprar una pieza: valida que exista en el catálogo, que no esté
    /// ya desbloqueada, que ninguna mejora del árbol la entregue (esas se
    /// desbloquean comprando la mejora y no se compran sueltas) y que los fondos
    /// alcancen. Cuando la compra se rechaza, el estado queda intacto.
    /// </summary>
    public static UnlockResult Buy(CareerState career, string partId)
    {
        ArgumentNullException.ThrowIfNull(career);

        PartDefinition? part = Find(partId, out string? rejection);
        if (part is null)
        {
            return new UnlockResult(false, rejection);
        }

        if (career.IsUnlocked(part.Id))
        {
            return new UnlockResult(false, $"la pieza '{part.Id}' ya está desbloqueada");
        }

        // Segundo escalón del árbol: la pieza viaja dentro de una mejora y no se
        // compra por separado, aunque los fondos alcancen.
        CareerUpgrade? upgrade = UpgradeTree.UpgradeForPart(part.Id);
        if (upgrade is not null)
        {
            return new UnlockResult(
                false,
                $"la pieza '{part.Id}' se obtiene con la mejora '{upgrade.Name}' ({upgrade.Id}); no se compra por separado");
        }

        int price = PriceOf(part.Id);
        if (!career.TrySpend(price))
        {
            return new UnlockResult(
                false,
                $"fondos insuficientes para '{part.Id}': cuesta {price} y hay {career.Funds}");
        }

        career.Unlock(part.Id);
        return new UnlockResult(true, null);
    }

    /// <summary>
    /// Créditos que paga un vuelo que vuelve a posarse entero.
    ///
    /// La cifra sale del catálogo y no de una constante elegida aparte: es el
    /// precio promedio de las piezas que una carrera nueva todavía no tiene, así
    /// que un vuelo paga, en promedio, una pieza de las que faltan en la
    /// progresión base (las piezas opcionales no recalibran este promedio). Con los
    /// precios vigentes son 198 créditos (01/12/2026, ítem 627), y si un precio
    /// cambia, el premio se recalcula solo y no deja piezas inalcanzables.
    ///
    /// Cubrir el catálogo no es la suma de los precios de las piezas: las que
    /// declara <see cref="UpgradeTree"/> no se compran sueltas (ver
    /// <see cref="Buy"/>), así que se pagan con el costo de su mejora. El total
    /// es piezas sueltas más mejoras: hoy 3222 (16 piezas) + 2900 (6 mejoras) =
    /// 6122 créditos, que menos los 1200 de <see cref="StartingFunds"/> dejan
    /// 4922 por pagar, o sea 25 aterrizajes a 198 por vuelo (24,86 redondeado
    /// hacia arriba). Quedarse con los precios de pieza da 4951 y una cuenta
    /// optimista de 19 vuelos, porque deja sin pagar las seis mejoras que abren
    /// las nueve piezas restantes.
    ///
    /// Devuelve cero sólo en el caso degenerado de un catálogo sin piezas
    /// pagables; <see cref="Award"/> rechaza los montos no positivos y quien
    /// llama no paga nada en ese caso.
    /// </summary>
    public static double MissionReward
    {
        get
        {
            CareerState starter = NewCareer();
            PartDefinition[] payable = PartCatalog.All
                // Las incorporaciones opcionales no recalibran el premio
                // de todas las misiones de las carreras existentes.
                .Where(part => part.Id != CentralRecoveryModule.Id && part.Id != FixedSolarPanel.Id
                    && !starter.IsUnlocked(part.Id))
                .ToArray();

            if (payable.Length == 0)
            {
                return 0.0;
            }

            return System.Math.Round(
                payable.Average(part => (double)PriceOf(part.Id)),
                MidpointRounding.AwayFromZero);
        }
    }

    /// <summary>
    /// Acredita el premio de una misión completada y suma uno al contador de
    /// misiones.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">El premio no es un monto finito y positivo.</exception>
    public static void Award(CareerState career, double amount)
    {
        ArgumentNullException.ThrowIfNull(career);

        if (double.IsNaN(amount) || double.IsInfinity(amount) || amount <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount), amount, "El premio de una misión debe ser un monto positivo.");
        }

        career.AddFunds(amount);
        career.CountMission();
    }

    /// <summary>
    /// Regla de construccion: la nave se puede construir solo si todas sus
    /// piezas estan desbloqueadas. Cuando falta alguna, <paramref name="rejection"/>
    /// nombra la pieza que bloquea la construccion.
    ///
    /// Es una consulta y no una compra: no gasta fondos ni desbloquea nada. Una
    /// pieza bloqueada se rechaza aunque los fondos alcancen, porque comprarla
    /// es decision de <see cref="Buy"/>. Tampoco mira si el disenio es armable:
    /// eso lo decide <see cref="Vessel.Validate"/>.
    /// </summary>
    /// <param name="career">Estado de carrera que aporta los desbloqueos.</param>
    /// <param name="partIds">Piezas de la nave que se intenta construir.</param>
    /// <param name="rejection">Motivo del rechazo; cadena vacía cuando se puede construir.</param>
    public static bool CanBuild(CareerState career, IEnumerable<string> partIds, out string rejection)
    {
        ArgumentNullException.ThrowIfNull(career);
        ArgumentNullException.ThrowIfNull(partIds);

        foreach (string? partId in partIds)
        {
            PartDefinition? part = Find(partId, out string? error);
            if (part is null)
            {
                rejection = error ?? "la pieza no es válida";
                return false;
            }

            if (!career.IsUnlocked(part.Id))
            {
                rejection = $"la pieza '{part.Id}' no está desbloqueada";
                return false;
            }
        }

        rejection = string.Empty;
        return true;
    }

    /// <summary>
    /// Precio base de una categoría, en créditos. El <c>switch</c> cubre todas
    /// las categorías a propósito: agregar una nueva sin precio rompe la
    /// compilación en lugar de regalarla.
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
        _ => throw new ArgumentOutOfRangeException(
            nameof(category), category, "La categoría no tiene precio base definido."),
    };

    /// <summary>
    /// Busca la pieza y devuelve el motivo cuando el identificador no sirve,
    /// para que <see cref="Buy"/> y <see cref="CanBuild"/> informen lo mismo.
    /// </summary>
    private static PartDefinition? Find(string? partId, out string? rejection)
    {
        rejection = null;

        if (string.IsNullOrWhiteSpace(partId))
        {
            rejection = "la pieza no tiene identificador";
            return null;
        }

        PartDefinition? part = PartCatalog.Find(partId);
        if (part is null)
        {
            rejection = $"la pieza '{partId}' no existe en el catálogo";
        }

        return part;
    }
}
