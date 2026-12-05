using Ors.Core.Parts;

namespace Ors.Core.Career;

/// <summary>
/// Catálogo del árbol de mejoras de carrera, en el mismo estilo que
/// <see cref="PartCatalog"/>: lista inmutable, búsqueda por identificador sin
/// distinguir mayúsculas y validación de los datos al construirse.
///
/// El árbol es una decisión de diseño propia, no una copia del juego de
/// referencia: ese juego tiene mejoras desbloqueables, pero no publica su tabla
/// y no hay datos verificables. Se armó con tres ramas de primer nivel (control,
/// protección térmica y etapas) y una segunda capa por rama que exige la mejora
/// anterior. La primera capa cuesta 250, 320 y 380 créditos; la segunda, 700,
/// 600 y 650. Los seis caben en los fondos iniciales de
/// <see cref="CareerRules.StartingFunds"/> (1 200): lo que ordena la segunda capa
/// es el requisito, no el precio.
/// </summary>
public static class UpgradeTree
{
    private static readonly Dictionary<string, CareerUpgrade> Map = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Mejoras del árbol, del primer nivel al último.</summary>
    public static IReadOnlyList<CareerUpgrade> All { get; } = BuildAll();

    /// <summary>Busca una mejora por identificador; nulo si no existe.</summary>
    public static CareerUpgrade? Find(string id) => Map.TryGetValue(id, out CareerUpgrade? upgrade) ? upgrade : null;

    /// <summary>
    /// Mejora que declara la pieza en <see cref="CareerUpgrade.UnlockedParts"/>,
    /// o nulo si ninguna la entrega. Es la consulta que usa
    /// <see cref="CareerRules.Buy"/> para rechazar la compra suelta de una pieza
    /// que depende de una mejora.
    /// </summary>
    public static CareerUpgrade? UpgradeForPart(string? partId)
    {
        if (string.IsNullOrWhiteSpace(partId))
        {
            return null;
        }

        return All.FirstOrDefault(upgrade =>
            upgrade.UnlockedParts.Any(id => string.Equals(id, partId, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Mejoras que el jugador puede comprar ahora: no compradas, con su
    /// requisito satisfecho y con fondos alcanzables. Es la vista que necesita
    /// la pantalla de mejoras para no ofrecer una compra imposible.
    /// </summary>
    public static IReadOnlyList<CareerUpgrade> Next(CareerState career)
    {
        ArgumentNullException.ThrowIfNull(career);

        return All
            .Where(upgrade => !CareerUpgrades.IsPurchased(career, upgrade.Id))
            .Where(upgrade => IsRequirementMet(career, upgrade))
            .Where(upgrade => career.Funds >= upgrade.Cost)
            .ToArray();
    }

    /// <summary>
    /// Resuelve la mejora o falla. Lo usan las reglas y la carga de archivos
    /// para trabajar siempre con la instancia canónica del catálogo y no con
    /// una copia que traiga otro costo.
    /// </summary>
    /// <exception cref="KeyNotFoundException">El identificador no corresponde a ninguna mejora.</exception>
    internal static CareerUpgrade Require(string id)
        => Find(id) ?? throw new KeyNotFoundException($"Mejora desconocida: {id}");

    /// <summary>Indica si la mejora tiene su requisito (si lo tiene) ya comprado.</summary>
    internal static bool IsRequirementMet(CareerState career, CareerUpgrade upgrade)
        => upgrade.Requires is null || CareerUpgrades.IsPurchased(career, upgrade.Requires);

    private static CareerUpgrade[] BuildAll()
    {
        var upgrades = new List<CareerUpgrade>
        {
            // ---------------------------------------------------------------
            // Primer nivel: una compra por rama, alcanzable con los fondos
            // iniciales.
            // ---------------------------------------------------------------
            new()
            {
                Id = "upgrade_rcs",
                Name = "Control de actitud RCS",
                Description = "Habilita los propulsores de control para orientar la nave en vuelo.",
                Cost = 250,
                UnlockedParts = new[] { "rcs_thruster" },
                Feature = UpgradeFeature.Rcs,
            },
            new()
            {
                Id = "upgrade_thermal",
                Name = "Protección térmica",
                Description = "Habilita el escudo térmico para sobrevivir al reingreso.",
                Cost = 320,
                UnlockedParts = new[] { "heat_shield_2x1" },
            },
            new()
            {
                Id = "upgrade_staging",
                Name = "Etapas desacoplables",
                Description = "Habilita separadores y refuerzos estructurales para cohetes de varias etapas.",
                Cost = 380,
                UnlockedParts = new[] { "decoupler_2x1", "strut_1x4", "nose_cone_2x2" },
            },

            // ---------------------------------------------------------------
            // Segundo nivel: cada rama exige su mejora anterior y queda fuera
            // del alcance de los fondos iniciales.
            // ---------------------------------------------------------------
            new()
            {
                Id = "upgrade_docking",
                Name = "Atraque orbital",
                Description = "Habilita puertos de atraque y el acople entre naves.",
                Cost = 700,
                Requires = "upgrade_rcs",
                UnlockedParts = new[] { "docking_port_1x1" },
                Feature = UpgradeFeature.Docking,
            },
            new()
            {
                Id = "upgrade_landing",
                Name = "Aterrizaje de precisión",
                Description = "Habilita patas de aterrizaje y el descenso controlado hasta la superficie.",
                Cost = 600,
                Requires = "upgrade_thermal",
                UnlockedParts = new[] { "landing_leg" },
                Feature = UpgradeFeature.PrecisionLanding,
            },
            new()
            {
                Id = "upgrade_solar",
                Name = "Energía solar",
                Description = "Habilita baterías, núcleos de sonda y la operación de etapas superiores no tripuladas.",
                Cost = 650,
                Requires = "upgrade_staging",
                UnlockedParts = new[] { "battery_1x1", "probe_core", FixedSolarPanel.Id },
                Feature = UpgradeFeature.SolarPower,
            },
        };

        foreach (CareerUpgrade upgrade in upgrades)
        {
            if (string.IsNullOrWhiteSpace(upgrade.Id))
            {
                throw new InvalidOperationException("Hay una mejora del árbol sin identificador.");
            }

            if (upgrade.Cost < 0)
            {
                throw new InvalidOperationException($"La mejora '{upgrade.Id}' tiene costo negativo.");
            }

            if (Map.ContainsKey(upgrade.Id))
            {
                throw new InvalidOperationException($"Id de mejora duplicado en el árbol: {upgrade.Id}");
            }

            Map[upgrade.Id] = upgrade;

            // Las piezas se validan al construir el árbol: un identificador
            // inventado rompe la carga del tipo en lugar de aparecer como una
            // mejora que no desbloquea nada.
            foreach (string partId in upgrade.UnlockedParts)
            {
                PartCatalog.Require(partId);
            }
        }

        // Los requisitos se validan después de cargar el mapa para que el orden
        // de la lista no importe.
        foreach (CareerUpgrade upgrade in upgrades)
        {
            if (upgrade.Requires is not null && !Map.ContainsKey(upgrade.Requires))
            {
                throw new InvalidOperationException(
                    $"La mejora '{upgrade.Id}' requiere '{upgrade.Requires}', que no existe en el árbol.");
            }
        }

        return upgrades.ToArray();
    }
}
