namespace Ors.Core.Career;

/// <summary>
/// Reglas del aterrizaje de precisión.
///
/// La mejora <c>upgrade_landing</c> promete un descenso controlado hasta la
/// superficie. Su única consecuencia verificable en vuelo es que la pata de
/// aterrizaje absorbe más impacto: el multiplicador escala sólo la tolerancia de
/// choque de las patas, no la de la nave entera.
///
/// El número se aplica al simulador con
/// <see cref="Physics.FlightSimulator.LandingToleranceMultiplier"/>, de modo que
/// el núcleo de vuelo no depende del estado de carrera: la capa de juego lee la
/// compra y le pasa el multiplicador.
/// </summary>
public static class PrecisionLandingRules
{
    /// <summary>
    /// Cuánto se multiplica la tolerancia de choque de la pata cuando la mejora
    /// está comprada.
    ///
    /// 1,5 es elección de balance: al 90 % de la tolerancia nominal la pata deja
    /// de perder casi la mitad de su integridad, y sin la mejora el mismo golpe
    /// la desprende. No se toca el factor de daño general
    /// (<see cref="Physics.FlightSimulator.ImpactDamageFactor"/>) para no
    /// cambiar el significado de las tolerancias del catálogo.
    /// </summary>
    public const double ToleranceBoost = 1.5;

    /// <summary>
    /// Multiplicador de tolerancia de las patas según la carrera: 1,5 si el
    /// jugador compró el aterrizaje de precisión y 1,0 si no.
    /// </summary>
    public static double ToleranceMultiplier(CareerState career)
    {
        ArgumentNullException.ThrowIfNull(career);

        return UpgradeRules.HasFeature(career, UpgradeFeature.PrecisionLanding)
            ? ToleranceBoost
            : 1.0;
    }
}
