using System.Text.Json;
using System.Text.Json.Serialization;
using Ors.Core.Parts;
using Ors.Core.Persistence;

namespace Ors.Core.Career;

/// <summary>Causa por la que un estado de carrera no se puede cargar.</summary>
public sealed class CareerException : Exception
{
    public CareerException(string message) : base(message)
    {
    }

    public CareerException(string message, Exception inner) : base(message, inner)
    {
    }
}

/// <summary>
/// Estado persistente de una partida de carrera: fondos disponibles, piezas
/// desbloqueadas y cantidad de misiones completadas.
///
/// Se guarda el mismo formato legible que las partidas de vuelo. El estado no
/// conoce el catálogo al deserializar, pero sí al cargar: <see cref="FromJson"/>
/// valida que cada desbloqueo corresponda a una pieza existente y lo normaliza
/// al identificador canónico, de modo que un archivo editado a mano no pueda
/// habilitar una pieza inventada.
///
/// Las mutaciones pasan por métodos internos que <see cref="CareerRules"/>
/// reutiliza, para que la lista de desbloqueos no acumule duplicados ni
/// variantes de mayúsculas y los fondos nunca queden en negativo por una compra.
/// </summary>
public sealed class CareerState
{
    /// <summary>Versión del formato. Cambia cuando el formato deja de ser compatible.</summary>
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    /// <summary>Versión del formato guardado.</summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>Fondos disponibles, en créditos. Nunca negativo en un estado válido.</summary>
    public double Funds { get; set; }

    /// <summary>
    /// Identificadores canónicos de las piezas desbloqueadas. Se serializa como
    /// lista para que el archivo se lea y se edite a mano.
    /// </summary>
    public List<string> UnlockedParts { get; set; } = new();

    /// <summary>Misiones completadas; es el contador de progreso de la carrera.</summary>
    public int CompletedMissions { get; set; }

    /// <summary>Serializa el estado completo a JSON indentado.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, Options);

    /// <summary>Guarda la carrera sin perder un respaldo de formato futuro reconocido.</summary>
    public void SaveFile(string path)
        => PlayerFile.WriteVersioned(path, ToJson(), CurrentVersion);

    /// <summary>
    /// Reconstruye un estado de carrera desde JSON, validando versión, fondos,
    /// contador y cada desbloqueo contra el catálogo.
    /// </summary>
    /// <param name="json">Texto del archivo de carrera.</param>
    /// <exception cref="CareerException">El archivo no es válido o referencia piezas que no existen.</exception>
    public static CareerState FromJson(string json)
    {
        CareerState? stored;
        try
        {
            stored = JsonSerializer.Deserialize<CareerState>(json, Options);
        }
        catch (JsonException error)
        {
            throw new CareerException("El estado de carrera no es JSON válido.", error);
        }

        if (stored is null)
        {
            throw new CareerException("El estado de carrera está vacío.");
        }

        if (stored.Version != CurrentVersion)
        {
            throw new CareerException(
                $"Versión de carrera {stored.Version} no soportada (se esperaba {CurrentVersion}).");
        }

        if (double.IsNaN(stored.Funds) || double.IsInfinity(stored.Funds))
        {
            throw new CareerException("El estado de carrera tiene fondos que no son un número válido.");
        }

        if (stored.Funds < 0)
        {
            throw new CareerException(
                $"El estado de carrera tiene fondos negativos ({stored.Funds}), que no son válidos.");
        }

        if (stored.CompletedMissions < 0)
        {
            throw new CareerException(
                $"El estado de carrera tiene un contador de misiones negativo ({stored.CompletedMissions}).");
        }

        if (stored.UnlockedParts is null)
        {
            throw new CareerException("El estado de carrera no tiene lista de piezas desbloqueadas.");
        }

        // Se arma un estado nuevo en lugar de completar el deserializado: si el
        // archivo falla a mitad de la lista, no queda un objeto a medio validar.
        var career = new CareerState
        {
            Version = CurrentVersion,
            Funds = stored.Funds,
            CompletedMissions = stored.CompletedMissions,
        };

        foreach (string? partId in stored.UnlockedParts)
        {
            if (string.IsNullOrWhiteSpace(partId))
            {
                throw new CareerException("El estado de carrera tiene un desbloqueo sin identificador.");
            }

            try
            {
                career.Unlock(partId);
            }
            catch (KeyNotFoundException error)
            {
                throw new CareerException(
                    $"El estado de carrera desbloquea la pieza '{partId}', que no existe en el catálogo.", error);
            }
        }

        return career;
    }

    /// <summary>
    /// Reconstruye un estado de carrera desde el archivo, avisando si hubo que
    /// usar el respaldo (item 709). La recuperacion la decide
    /// <see cref="PlayerFile.Read"/> con <see cref="FromJson"/> como validador.
    /// </summary>
    public static CareerState LoadFile(string path, out bool fromBackup)
        => PlayerFile.Read(path, FromJson, out fromBackup);

    /// <summary>
    /// Indica si la pieza está desbloqueada. La comparación ignora mayúsculas y
    /// minúsculas porque el catálogo también lo hace.
    /// </summary>
    internal bool IsUnlocked(string partId)
        => UnlockedParts.Any(id => string.Equals(id, partId, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Desbloquea una pieza. Es la única puerta de entrada a la lista: exige que
    /// el identificador exista en el catálogo, lo guarda en su forma canónica y
    /// no repite un desbloqueo ya presente.
    /// </summary>
    /// <exception cref="KeyNotFoundException">El identificador no corresponde a ninguna pieza.</exception>
    internal void Unlock(string partId)
    {
        PartDefinition part = PartCatalog.Require(partId);

        if (!IsUnlocked(part.Id))
        {
            UnlockedParts.Add(part.Id);
        }
    }

    /// <summary>
    /// Descuenta fondos si alcanzan. Devuelve falso sin tocar el saldo cuando el
    /// monto supera lo disponible o es negativo.
    /// </summary>
    internal bool TrySpend(double amount)
    {
        if (amount < 0 || Funds < amount)
        {
            return false;
        }

        Funds -= amount;
        return true;
    }

    /// <summary>Suma un premio de misión ya validado por <see cref="CareerRules.Award"/>.</summary>
    internal void AddFunds(double amount) => Funds += amount;

    /// <summary>Cuenta una misión completada.</summary>
    internal void CountMission() => CompletedMissions++;
}
