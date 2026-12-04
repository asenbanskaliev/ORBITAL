using System.Text.Json;
using System.Text.Json.Serialization;
using Ors.Core.Persistence;

namespace Ors.Core.Parts;

/// <summary>Una pieza dentro de un archivo de biblioteca.</summary>
/// <remarks>
/// Los campos de valor son anulables a propósito: ausente significa "usar el
/// valor por defecto de <see cref="PartDefinition"/>". Así un archivo puede
/// declarar solo lo que distingue a la pieza y sigue siendo legible a mano.
/// Solo <see cref="Id"/> es obligatorio.
/// </remarks>
public sealed class PartFile
{
    public string Id { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public PartCategory? Category { get; set; }

    public double? Width { get; set; }

    public double? Height { get; set; }

    public double? DryMass { get; set; }

    public double? FuelCapacity { get; set; }

    public double? Thrust { get; set; }

    public double? Isp { get; set; }

    public bool? HasGimbal { get; set; }

    public double? GimbalRange { get; set; }

    public double? HeatTolerance { get; set; }

    public bool? IsDecoupler { get; set; }

    public double? SeparationImpulse { get; set; }

    public double? CrashTolerance { get; set; }

    public double? PowerStorage { get; set; }

    public double? PowerGeneration { get; set; }

    public double? PowerConsumption { get; set; }

    public int? CrewCapacity { get; set; }

    public double? ParachuteArea { get; set; }

    /// <summary>
    /// Indica si la pieza es un booster de combustible sólido. Ausente significa
    /// motor líquido, que es el valor por defecto de <see cref="PartDefinition"/>.
    /// </summary>
    public bool? SolidFuel { get; set; }

    /// <summary>
    /// Duración de la combustión de un booster sólido, en segundos. Ausente
    /// significa cero.
    /// </summary>
    public double? BurnSeconds { get; set; }
}

/// <summary>Biblioteca de piezas completa en un archivo.</summary>
public sealed class PartLibraryFile
{
    public int Version { get; set; } = PartLibraryLoader.CurrentVersion;

    public string Name { get; set; } = "Piezas";

    public List<PartFile> Parts { get; set; } = new();
}

/// <summary>Causa por la que una biblioteca de piezas no se puede cargar.</summary>
public sealed class PartLibraryException : Exception
{
    public PartLibraryException(string message) : base(message)
    {
    }

    public PartLibraryException(string message, Exception inner) : base(message, inner)
    {
    }
}

/// <summary>
/// Carga y guarda bibliotecas de piezas desde un archivo de datos.
///
/// Sirve para balancear las piezas desde datos y no desde codigo. Hoy lo usan
/// las pruebas: el juego sigue tomando las piezas de <see cref="PartCatalog"/>,
/// y no hay un editor de piezas que lo consuma. Toda la validación vive acá para
/// que <see cref="PartLibrary"/> solo tenga que cuidar sus invariantes de
/// búsqueda.
/// </summary>
public static class PartLibraryLoader
{
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        // La categoría se guarda por nombre: un archivo pensado para editarse a
        // mano no debería exigir recordar el orden del enum.
        Converters = { new JsonStringEnumConverter() },
    };

    public static string ToJson(PartLibraryFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return JsonSerializer.Serialize(file, Options);
    }

    public static PartLibraryFile FromLibrary(PartLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);

        var file = new PartLibraryFile { Version = CurrentVersion };

        foreach (PartDefinition part in library.All)
        {
            file.Parts.Add(ToFile(part));
        }

        return file;
    }

    public static string ToJson(PartLibrary library) => ToJson(FromLibrary(library));

    public static PartLibrary FromFile(PartLibraryFile file)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (file.Version != CurrentVersion)
        {
            throw new PartLibraryException(
                $"Version de piezas {file.Version} no soportada (se esperaba {CurrentVersion}).");
        }

        if (file.Parts is null || file.Parts.Count == 0)
        {
            throw new PartLibraryException("La biblioteca no tiene piezas.");
        }

        var parts = new List<PartDefinition>(file.Parts.Count);

        foreach (PartFile? entry in file.Parts)
        {
            if (entry is null)
            {
                throw new PartLibraryException("La biblioteca tiene una pieza vacia.");
            }

            if (string.IsNullOrWhiteSpace(entry.Id))
            {
                throw new PartLibraryException("La biblioteca tiene una pieza sin id.");
            }

            // Un valor no finito no describe una pieza: +infinito satisface
            // cualquier comparacion con cero y NaN la esquiva, asi que se
            // rechaza en el origen y en todos los campos numericos, no solo en
            // las dimensiones.
            RequireFinite(entry);

            // Se compara con !(x > 0) y no con x <= 0 para que un NaN tampoco pase.
            if (entry.Width is double width && !(width > 0))
            {
                throw new PartLibraryException($"La pieza '{entry.Id}' tiene dimensiones invalidas.");
            }

            if (entry.Height is double height && !(height > 0))
            {
                throw new PartLibraryException($"La pieza '{entry.Id}' tiene dimensiones invalidas.");
            }

            if (!((entry.DryMass ?? 0) >= 0))
            {
                throw new PartLibraryException($"La pieza '{entry.Id}' tiene masa seca negativa.");
            }

            if (!((entry.FuelCapacity ?? 0) >= 0))
            {
                throw new PartLibraryException(
                    $"La pieza '{entry.Id}' tiene capacidad de combustible negativa.");
            }

            // Las demas magnitudes son capacidades, tolerancias o consumos: un
            // negativo no describe ninguna. La misma regla que la masa y el
            // combustible, y por el mismo motivo: un valor imposible tiene que
            // frenar en la puerta y no dentro del vuelo.
            RequireNonNegative(entry, "el rango de vectorizacion", entry.GimbalRange);
            RequireNonNegative(entry, "la tolerancia termica", entry.HeatTolerance);
            RequireNonNegative(entry, "el impulso de separacion", entry.SeparationImpulse);
            RequireNonNegative(entry, "la tolerancia de impacto", entry.CrashTolerance);
            RequireNonNegative(entry, "el area de paracaidas", entry.ParachuteArea);
            RequireNonNegative(entry, "la duracion de combustion", entry.BurnSeconds);
            RequireNonNegative(entry, "el almacenamiento de energia", entry.PowerStorage);
            RequireNonNegative(entry, "la generacion de energia", entry.PowerGeneration);
            RequireNonNegative(entry, "el consumo de energia", entry.PowerConsumption);
            RequireNonNegative(entry, "la tripulacion", entry.CrewCapacity);

            // Un motor sin ISP no tiene flujo másico ni delta-v: el vuelo fallaría
            // en silencio, así que se rechaza al cargar y no al despegar.
            if ((entry.Thrust ?? 0) > 0 && !((entry.Isp ?? 0) > 0))
            {
                throw new PartLibraryException($"La pieza '{entry.Id}' es un motor y no tiene ISP.");
            }

            // Un booster sin duración sería una pieza que empuja para siempre:
            // no es un booster con valores por defecto, es un archivo inválido.
            if (entry.SolidFuel == true && !((entry.BurnSeconds ?? 0) > 0))
            {
                throw new PartLibraryException(
                    $"La pieza '{entry.Id}' es un booster sólido y no tiene duración de combustión.");
            }

            parts.Add(ToDefinition(entry));
        }

        // El constructor detecta los ids repetidos: una sola regla y un solo mensaje.
        return new PartLibrary(parts);
    }

    public static PartLibrary FromJson(string json)
    {
        PartLibraryFile? file;

        try
        {
            file = JsonSerializer.Deserialize<PartLibraryFile>(json, Options);
        }
        catch (JsonException error)
        {
            throw new PartLibraryException("El archivo de piezas no es JSON valido.", error);
        }

        if (file is null)
        {
            throw new PartLibraryException("El archivo de piezas esta vacio.");
        }

        return FromFile(file);
    }

    public static void Save(PartLibrary library, string path)
    {
        PlayerFile.Write(path, ToJson(library));
    }

    public static PartLibrary LoadFile(string path) => LoadFile(path, out _);

    /// <summary>
    /// Lee el archivo de piezas y avisa si hubo que usar el respaldo (item 709).
    /// La recuperacion la decide <see cref="PlayerFile.Read"/> con
    /// <see cref="FromJson"/> como validador.
    /// </summary>
    public static PartLibrary LoadFile(string path, out bool fromBackup)
        => PlayerFile.Read(path, FromJson, out fromBackup);

    /// <summary>
    /// Rechaza cualquier campo numerico no finito de una pieza.
    ///
    /// Se comprueba la finitud aparte de las reglas de dominio (positivo, no
    /// negativo) porque cada una sola deja un hueco: +infinito es mayor que
    /// cero y NaN no lo es, pero tampoco es menor. El mensaje nombra el campo y
    /// la pieza para que un archivo largo diga cual falla.
    /// </summary>
    private static void RequireFinite(PartFile part)
    {
        ThrowIfNotFinite(part, "el ancho", part.Width);
        ThrowIfNotFinite(part, "el alto", part.Height);
        ThrowIfNotFinite(part, "la masa seca", part.DryMass);
        ThrowIfNotFinite(part, "la capacidad de combustible", part.FuelCapacity);
        ThrowIfNotFinite(part, "el empuje", part.Thrust);
        ThrowIfNotFinite(part, "el ISP", part.Isp);
        ThrowIfNotFinite(part, "el rango de vectorizacion", part.GimbalRange);
        ThrowIfNotFinite(part, "la tolerancia termica", part.HeatTolerance);
        ThrowIfNotFinite(part, "el impulso de separacion", part.SeparationImpulse);
        ThrowIfNotFinite(part, "la tolerancia de impacto", part.CrashTolerance);
        ThrowIfNotFinite(part, "el almacenamiento de energia", part.PowerStorage);
        ThrowIfNotFinite(part, "la generacion de energia", part.PowerGeneration);
        ThrowIfNotFinite(part, "el consumo de energia", part.PowerConsumption);
        ThrowIfNotFinite(part, "el area de paracaidas", part.ParachuteArea);
        ThrowIfNotFinite(part, "la duracion de combustion", part.BurnSeconds);
    }

    private static void ThrowIfNotFinite(PartFile part, string field, double? value)
    {
        if (value is double number && !double.IsFinite(number))
        {
            throw new PartLibraryException(
                $"La pieza '{part.Id}' tiene un valor no finito en {field}.");
        }
    }

    /// <summary>
    /// Rechaza una magnitud negativa: una capacidad, una tolerancia o un consumo
    /// no describe ninguna pieza. Se compara con <c>!(value &gt;= 0)</c> para que
    /// un NaN tampoco pase, igual que las dimensiones.
    /// </summary>
    private static void RequireNonNegative(PartFile part, string field, double? value)
    {
        if (value is double number && !(number >= 0.0))
        {
            throw new PartLibraryException($"La pieza '{part.Id}' tiene {field} negativa.");
        }
    }

    /// <summary>Rechaza una capacidad entera negativa, como la tripulación.</summary>
    private static void RequireNonNegative(PartFile part, string field, int? value)
    {
        if (value is int number && number < 0)
        {
            throw new PartLibraryException($"La pieza '{part.Id}' tiene {field} negativa.");
        }
    }

    private static PartFile ToFile(PartDefinition part) => new()
    {
        Id = part.Id,
        DisplayName = part.StableDisplayName,
        Category = part.Category,
        Width = part.Width,
        Height = part.Height,
        DryMass = part.DryMass,
        FuelCapacity = part.FuelCapacity,
        Thrust = part.Thrust,
        Isp = part.Isp,
        HasGimbal = part.HasGimbal,
        GimbalRange = part.GimbalRange,
        HeatTolerance = part.HeatTolerance,
        IsDecoupler = part.IsDecoupler,
        SeparationImpulse = part.SeparationImpulse,
        CrashTolerance = part.CrashTolerance,
        PowerStorage = part.PowerStorage,
        PowerGeneration = part.PowerGeneration,
        PowerConsumption = part.PowerConsumption,
        CrewCapacity = part.CrewCapacity,
        ParachuteArea = part.ParachuteArea,
        SolidFuel = part.SolidFuel,
        BurnSeconds = part.BurnSeconds,
    };

    private static PartDefinition ToDefinition(PartFile file) => new()
    {
        Id = file.Id,
        // Un nombre visible vacío dejaría una pieza sin etiqueta en el editor.
        DisplayName = string.IsNullOrWhiteSpace(file.DisplayName) ? file.Id : file.DisplayName,
        // Los valores por defecto replican los de PartDefinition; el archivo puede omitirlos.
        Category = file.Category ?? PartCategory.Structural,
        Width = file.Width ?? 1.0,
        Height = file.Height ?? 1.0,
        DryMass = file.DryMass ?? 0,
        FuelCapacity = file.FuelCapacity ?? 0,
        Thrust = file.Thrust ?? 0,
        Isp = file.Isp ?? 0,
        HasGimbal = file.HasGimbal ?? false,
        GimbalRange = file.GimbalRange ?? 4.0 * System.Math.PI / 180.0,
        HeatTolerance = file.HeatTolerance ?? 400.0,
        IsDecoupler = file.IsDecoupler ?? false,
        SeparationImpulse = file.SeparationImpulse ?? 2.0,
        CrashTolerance = file.CrashTolerance ?? 12.0,
        PowerStorage = file.PowerStorage ?? 0,
        PowerGeneration = file.PowerGeneration ?? 0,
        PowerConsumption = file.PowerConsumption ?? 0,
        CrewCapacity = file.CrewCapacity ?? 0,
        ParachuteArea = file.ParachuteArea ?? 0,
        SolidFuel = file.SolidFuel ?? false,
        BurnSeconds = file.BurnSeconds ?? 0,
    };
}
