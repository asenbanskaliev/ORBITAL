using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ors.Core.Persistence;
using Ors.Core.Parts;

namespace Ors.Core.Career;

/// <summary>
/// Progreso de mejoras de una partida de carrera, con guardado y carga propios.
///
/// Por qué no vive dentro de <see cref="CareerState"/>: esa clase está cerrada
/// por diseño y su formato es la versión 1 de un archivo que ya existe en disco.
/// Agregarle un campo obligaría a subir la versión y a rechazar las partidas
/// viejas. En cambio, el progreso de mejoras se guarda en este archivo aparte y
/// se asocia al estado en memoria con una tabla lateral
/// (<see cref="ConditionalWeakTable{TKey,TValue}"/>): una partida que no compró
/// ninguna mejora no necesita el archivo, y la carga de <see cref="CareerState"/>
/// sigue funcionando sin tocarla.
///
/// La tabla es débil: cuando el estado de carrera se descarta, su conjunto de
/// mejoras también, sin que nadie tenga que limpiarlo.
///
/// Las mejoras compradas se guardan en el orden de compra y con el
/// identificador canónico del árbol, igual que <see cref="CareerState.Unlock"/>
/// hace con las piezas. El archivo no guarda fondos ni piezas: eso es
/// responsabilidad de <see cref="CareerState"/>.
/// </summary>
public static class CareerUpgrades
{
    /// <summary>Versión del formato. Cambia cuando el formato deja de ser compatible.</summary>
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    private static readonly ConditionalWeakTable<CareerState, List<string>> Purchased = new();

    /// <summary>Indica si la mejora ya fue comprada. Ignora mayúsculas y minúsculas.</summary>
    public static bool IsPurchased(CareerState career, string upgradeId)
    {
        ArgumentNullException.ThrowIfNull(career);

        if (string.IsNullOrWhiteSpace(upgradeId))
        {
            return false;
        }

        return Purchased.TryGetValue(career, out List<string>? ids)
            && ids.Any(id => string.Equals(id, upgradeId, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Identificadores de las mejoras compradas, en orden de compra.</summary>
    public static IReadOnlyList<string> Ids(CareerState career)
    {
        ArgumentNullException.ThrowIfNull(career);

        return Purchased.TryGetValue(career, out List<string>? ids)
            ? ids.ToArray()
            : Array.Empty<string>();
    }

    /// <summary>
    /// Serializa sólo el progreso de mejoras a JSON indentado, en un archivo
    /// propio que acompaña al de <see cref="CareerState"/>.
    /// </summary>
    public static string ToJson(CareerState career)
    {
        ArgumentNullException.ThrowIfNull(career);

        var file = new CareerUpgradesFile
        {
            Version = CurrentVersion,
            PurchasedUpgrades = Ids(career).ToList(),
        };

        return JsonSerializer.Serialize(file, Options);
    }

    /// <summary>
    /// Reconstruye el progreso de mejoras de un archivo y lo asocia al estado de
    /// carrera indicado, validando versión, identificadores y cierre por
    /// requisitos antes de tocar nada.
    /// </summary>
    /// <param name="json">Texto del archivo de mejoras.</param>
    /// <param name="career">Estado de carrera al que se asocia el progreso.</param>
    /// <exception cref="CareerException">
    /// El archivo no es válido, referencia mejoras inexistentes o compra una
    /// mejora sin su requisito.
    /// </exception>
    public static void FromJson(string json, CareerState career)
    {
        ArgumentNullException.ThrowIfNull(career);

        CareerUpgradesFile? stored;
        try
        {
            stored = JsonSerializer.Deserialize<CareerUpgradesFile>(json, Options);
        }
        catch (JsonException error)
        {
            throw new CareerException("El progreso de mejoras no es JSON válido.", error);
        }

        if (stored is null)
        {
            throw new CareerException("El progreso de mejoras está vacío.");
        }

        if (stored.Version != CurrentVersion)
        {
            throw new CareerException(
                $"Versión de mejoras {stored.Version} no soportada (se esperaba {CurrentVersion}).");
        }

        if (stored.PurchasedUpgrades is null)
        {
            throw new CareerException("El progreso de mejoras no tiene lista de mejoras compradas.");
        }

        // Se arma una lista nueva y validada en lugar de asignarla a medida que
        // se recorre: si el archivo falla a mitad, el estado no cambia.
        var validated = new List<string>();

        foreach (string? upgradeId in stored.PurchasedUpgrades)
        {
            if (string.IsNullOrWhiteSpace(upgradeId))
            {
                throw new CareerException("El progreso de mejoras tiene una compra sin identificador.");
            }

            CareerUpgrade upgrade;
            try
            {
                upgrade = UpgradeTree.Require(upgradeId);
            }
            catch (KeyNotFoundException error)
            {
                throw new CareerException(
                    $"El progreso de mejoras compra '{upgradeId}', que no existe en el árbol.", error);
            }

            if (!validated.Any(id => string.Equals(id, upgrade.Id, StringComparison.OrdinalIgnoreCase)))
            {
                validated.Add(upgrade.Id);
            }
        }

        foreach (string upgradeId in validated)
        {
            CareerUpgrade upgrade = UpgradeTree.Require(upgradeId);

            if (upgrade.Requires is not null
                && !validated.Any(id => string.Equals(id, upgrade.Requires, StringComparison.OrdinalIgnoreCase)))
            {
                throw new CareerException(
                    $"El progreso de mejoras compra '{upgrade.Id}' sin su requisito '{upgrade.Requires}'.");
            }
        }

        Purchased.AddOrUpdate(career, validated);

        // Una licencia solar anterior a esta pieza ya incluye el panel, sin
        // volver a cobrarla ni agregar otro campo al archivo de Carrera.
        if (validated.Contains("upgrade_solar", StringComparer.OrdinalIgnoreCase))
            career.Unlock(FixedSolarPanel.Id);
    }

    /// <summary>
    /// Reconstruye el progreso de mejoras desde el archivo y lo asocia al estado
    /// de carrera indicado, avisando si hubo que usar el respaldo (item 709). La
    /// recuperacion la decide <see cref="PlayerFile.Read"/> con
    /// <see cref="FromJson"/> como validador.
    /// </summary>
    public static void LoadFile(string path, CareerState career, out bool fromBackup)
    {
        ArgumentNullException.ThrowIfNull(career);

        PlayerFile.Read(path, json => Apply(json, career), out fromBackup);
    }

    /// <summary>Valida el texto y lo asocia; apto como validador de la puerta.</summary>
    private static bool Apply(string json, CareerState career)
    {
        FromJson(json, career);
        return true;
    }

    /// <summary>
    /// Registra una mejora ya comprada. Es la única puerta de entrada a la
    /// lista: exige que el identificador exista en el árbol, lo guarda en su
    /// forma canónica y no repite una compra ya presente.
    /// </summary>
    /// <exception cref="KeyNotFoundException">El identificador no corresponde a ninguna mejora.</exception>
    internal static void Record(CareerState career, string upgradeId)
    {
        ArgumentNullException.ThrowIfNull(career);

        CareerUpgrade upgrade = UpgradeTree.Require(upgradeId);
        List<string> ids = Purchased.GetOrCreateValue(career);

        if (!ids.Any(id => string.Equals(id, upgrade.Id, StringComparison.OrdinalIgnoreCase)))
        {
            ids.Add(upgrade.Id);
        }
    }

    /// <summary>Forma del archivo de mejoras. Es privada: sólo esta clase lo serializa.</summary>
    private sealed class CareerUpgradesFile
    {
        public int Version { get; set; } = CurrentVersion;

        public List<string> PurchasedUpgrades { get; set; } = new();
    }
}
