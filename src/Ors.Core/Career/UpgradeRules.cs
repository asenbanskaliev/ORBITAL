namespace Ors.Core.Career;

/// <summary>Motivo estructurado del rechazo de una compra del árbol.</summary>
/// <remarks>
/// La regla decide el motivo y la capa de presentación pone las palabras: es la
/// misma separación que usan el mapa de teclas y los motivos del HUD. El texto
/// de <see cref="UpgradeRules.CanBuy(CareerState, CareerUpgrade, out string)"/>
/// se conserva para los llamadores que ya lo leían.
/// </remarks>
public enum UpgradeRefusal
{
    /// <summary>La compra se puede hacer.</summary>
    None,

    /// <summary>El identificador no existe en el catálogo.</summary>
    Unknown,

    /// <summary>La mejora ya está comprada.</summary>
    AlreadyOwned,

    /// <summary>Falta la mejora anterior de la rama.</summary>
    RequirementMissing,

    /// <summary>Los fondos no alcanzan para el costo.</summary>
    NotEnoughFunds,
}

/// <summary>
/// Reglas de compra del árbol de mejoras, con la misma forma que
/// <see cref="CareerRules.Buy"/>: una compra imposible se describe en el
/// resultado, no se lanza como excepción, porque el jugador puede intentarla
/// desde la interfaz en cualquier momento.
///
/// Toda compra pasa por la instancia canónica de <see cref="UpgradeTree"/>, así
/// que el costo y las piezas desbloqueadas son siempre los del catálogo y no
/// los de un objeto armado por el llamador.
/// </summary>
public static class UpgradeRules
{
    /// <summary>
    /// Indica si la mejora se puede comprar ahora: que exista en el árbol, que
    /// no esté comprada, que su requisito esté satisfecho y que los fondos
    /// alcancen. No descuenta nada.
    /// </summary>
    /// <param name="career">Estado de carrera con los fondos.</param>
    /// <param name="upgrade">Mejora que se quiere comprar.</param>
    /// <param name="rejection">Motivo del rechazo; cadena vacía cuando se puede comprar.</param>
    public static bool CanBuy(CareerState career, CareerUpgrade upgrade, out string rejection)
    {
        bool canBuy = CanBuy(career, upgrade, out _, out rejection);

        return canBuy;
    }

    /// <summary>
    /// La misma regla, con el motivo como valor: el llamador traduce la frase y
    /// los datos —identificador, costo, requisito y fondos— siguen saliendo del
    /// catálogo y de la carrera. La decisión y el orden de las causas son los
    /// mismos de siempre; lo único nuevo es que se pueden leer sin comparar
    /// texto.
    /// </summary>
    /// <param name="career">Estado de carrera con los fondos.</param>
    /// <param name="upgrade">Mejora que se quiere comprar.</param>
    /// <param name="refusal">Motivo del rechazo; <see cref="UpgradeRefusal.None"/> cuando se puede comprar.</param>
    /// <param name="rejection">Motivo del rechazo ya escrito; cadena vacía cuando se puede comprar.</param>
    public static bool CanBuy(
        CareerState career, CareerUpgrade upgrade, out UpgradeRefusal refusal, out string rejection)
    {
        ArgumentNullException.ThrowIfNull(career);
        ArgumentNullException.ThrowIfNull(upgrade);

        CareerUpgrade? canonical = UpgradeTree.Find(upgrade.Id);
        if (canonical is null)
        {
            refusal = UpgradeRefusal.Unknown;
            rejection = $"la mejora '{upgrade.Id}' no existe en el árbol";
            return false;
        }

        if (CareerUpgrades.IsPurchased(career, canonical.Id))
        {
            refusal = UpgradeRefusal.AlreadyOwned;
            rejection = $"la mejora '{canonical.Id}' ya está comprada";
            return false;
        }

        if (!UpgradeTree.IsRequirementMet(career, canonical))
        {
            refusal = UpgradeRefusal.RequirementMissing;
            rejection = $"la mejora '{canonical.Id}' requiere '{canonical.Requires}'";
            return false;
        }

        if (career.Funds < canonical.Cost)
        {
            refusal = UpgradeRefusal.NotEnoughFunds;
            rejection = $"fondos insuficientes para '{canonical.Id}': cuesta {canonical.Cost} y hay {career.Funds}";
            return false;
        }

        refusal = UpgradeRefusal.None;
        rejection = string.Empty;
        return true;
    }

    /// <summary>
    /// Intenta comprar una mejora: valida con <see cref="CanBuy"/>, descuenta el
    /// costo con la misma puerta de entrada que <see cref="CareerRules"/>, y
    /// desbloquea sus piezas y registra la compra. Cuando la compra se rechaza,
    /// el estado queda intacto.
    /// </summary>
    public static bool Buy(CareerState career, CareerUpgrade upgrade)
    {
        ArgumentNullException.ThrowIfNull(career);
        ArgumentNullException.ThrowIfNull(upgrade);

        if (!CanBuy(career, upgrade, out _))
        {
            return false;
        }

        CareerUpgrade canonical = UpgradeTree.Require(upgrade.Id);

        if (!career.TrySpend(canonical.Cost))
        {
            return false;
        }

        // Se reutiliza la puerta de entrada de CareerState para que la lista de
        // piezas no acumule duplicados ni variantes de mayúsculas.
        foreach (string partId in canonical.UnlockedParts)
        {
            career.Unlock(partId);
        }

        CareerUpgrades.Record(career, canonical.Id);
        return true;
    }

    /// <summary>
    /// Indica si el jugador tiene la capacidad, es decir, si compró alguna
    /// mejora que la habilita.
    /// </summary>
    public static bool HasFeature(CareerState career, UpgradeFeature feature)
    {
        ArgumentNullException.ThrowIfNull(career);

        return UpgradeTree.All.Any(upgrade =>
            upgrade.Feature == feature && CareerUpgrades.IsPurchased(career, upgrade.Id));
    }
}
