using System.Text.Json;
using System.Text.Json.Serialization;
using Ors.Core.Career;
using Ors.Core.Orbital;
using Ors.Core.Persistence;

namespace Ors.Core.World;

/// <summary>Atmosfera dentro de un archivo de sistema.</summary>
public sealed class AtmosphereFile
{
    public double Height { get; set; }

    public double Density { get; set; } = 0.005;

    public double Curve { get; set; } = 10.0;

    /// <summary>
    /// Multiplicador de paracaidas de la atmosfera. Nulo cuando el archivo no
    /// lo trae: ahi vale <see cref="AtmosphereModel.DefaultParachuteMultiplier"/>,
    /// que es el defecto del modelo y no un 1 escrito en este lector. Solo se
    /// escribe cuando el cuerpo declara algo distinto del defecto, asi que los
    /// archivos de sistemas con atmosfera normal no crecen.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? ParachuteMultiplier { get; set; }

    public double UpperAtmosphere { get; set; } = 1.0 / 3.0;

    public double ShockwaveIntensity { get; set; } = 1.0;

    public double MinHeatingVelocityMultiplier { get; set; } = 1.0;
}

/// <summary>Un cuerpo dentro de un archivo de sistema.</summary>
public sealed class BodyFile
{
    public string Code { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public double Radius { get; set; }

    public double Gravity { get; set; }

    /// <summary>Codigo del cuerpo padre. Vacio para la raiz.</summary>
    public string Parent { get; set; } = string.Empty;

    public double SemiMajorAxis { get; set; }

    public double Eccentricity { get; set; }

    /// <summary>Argumento del periapsis, en grados.</summary>
    public double ArgumentOfPeriapsis { get; set; }

    public int Direction { get; set; } = 1;

    /// <summary>
    /// Multiplicador de esfera de influencia del cuerpo, raiz incluida. Nulo
    /// cuando el archivo no lo trae: ahi vale
    /// <see cref="CelestialBody.DefaultSphereOfInfluenceMultiplier"/>, que es el
    /// defecto del modelo y no un 1 escrito en este lector. Solo se escribe
    /// cuando el cuerpo declara algo distinto del defecto, asi que los archivos
    /// de sistemas sin multiplicadores propios no crecen.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? SphereOfInfluenceMultiplier { get; set; }

    public double TimewarpHeight { get; set; } = 25_000.0;

    public double RotationPeriod { get; set; }

    /// <summary>
    /// Angulo de rotacion inicial de la superficie, en radianes. Nulo cuando el
    /// archivo no lo trae: ahi vale
    /// <see cref="CelestialBody.DefaultInitialRotation"/>, que es el defecto del
    /// modelo y no un 0 escrito en este lector. Solo se escribe cuando el cuerpo
    /// declara algo distinto del defecto, asi que los archivos de sistemas sin
    /// rotacion inicial propia no crecen.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? InitialRotation { get; set; }

    public double MaxTerrainHeight { get; set; }

    /// <summary>Altura del nivel del mar sobre el radio base. Nulo si no hay agua.</summary>
    public double? SeaLevel { get; set; }

    /// <summary>
    /// Cuantas veces mas impacto tolera el agua que el terreno firme. Nulo cuando
    /// el archivo no lo trae: ahi vale
    /// <see cref="CelestialBody.DefaultWaterImpactMultiplier"/>, que es el defecto
    /// del modelo y no un 3 escrito en este lector. Solo se escribe cuando el
    /// cuerpo declara algo distinto del defecto, asi que los archivos de sistemas
    /// sin multiplicador propio no crecen.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? WaterImpactMultiplier { get; set; }

    public string Color { get; set; } = "#808080";

    public AtmosphereFile? Atmosphere { get; set; }
}

/// <summary>Sistema solar completo en un archivo.</summary>
public sealed class SolarSystemFile
{
    public int Version { get; set; } = SolarSystemLoader.CurrentVersion;

    public string Name { get; set; } = "Sistema";

    public List<BodyFile> Bodies { get; set; } = new();
}

/// <summary>Causa por la que un archivo de sistema no se puede cargar.</summary>
public sealed class SolarSystemException : Exception
{
    public SolarSystemException(string message) : base(message)
    {
    }

    public SolarSystemException(string message, Exception inner) : base(message, inner)
    {
    }
}

/// <summary>
/// Carga y guarda sistemas solares desde un archivo de datos.
///
/// Es lo que permite jugar un sistema definido en disco sin tocar codigo: el
/// juego carga uno desde su carpeta de usuario si el archivo existe. No hay un
/// editor de planetas que lo consuma todavia; el guardado solo lo ejercitan las
/// pruebas.
///
/// Qué manda cuando hay un archivo (item 467): el archivo manda sobre la
/// geometría del mundo. Los radios, las órbitas, las atmósferas y el relieve
/// máximo son los números que el jugador escribió, y el preset de dificultad no
/// los vuelve a escalar: escalarlos contradiría el archivo y dejaría el relieve
/// declarado por debajo del que genera el simulador (`GetTerrain` deriva la
/// altura del radio ya escalado). Lo que el archivo no declara es la semilla del
/// terreno ni el nivel de dificultad de la partida, así que esos dos ajustes
/// viajan con el mundo sin tocar un cuerpo; ver
/// <see cref="FileWorld"/>.
/// </summary>
public static class SolarSystemLoader
{
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    public static string ToJson(SolarSystemFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return JsonSerializer.Serialize(file, Options);
    }

    public static SolarSystemFile FromSystem(SolarSystem system)
    {
        ArgumentNullException.ThrowIfNull(system);

        var file = new SolarSystemFile { Version = CurrentVersion, Name = system.Name };

        foreach (CelestialBody body in system.Bodies)
        {
            file.Bodies.Add(new BodyFile
            {
                Code = body.CodeName,
                DisplayName = body.DisplayName,
                Radius = body.Radius,
                Gravity = body.SurfaceGravity,
                Parent = body.Parent?.CodeName ?? string.Empty,
                SemiMajorAxis = body.Orbit?.SemiMajorAxis ?? 0,
                Eccentricity = body.Orbit?.Eccentricity ?? 0,
                ArgumentOfPeriapsis = body.Orbit is null ? 0 : body.Orbit.ArgumentOfPeriapsis * 180.0 / System.Math.PI,
                Direction = body.Orbit?.Direction ?? 1,
                SphereOfInfluenceMultiplier =
                    body.SphereOfInfluenceMultiplier == CelestialBody.DefaultSphereOfInfluenceMultiplier
                        ? null
                        : body.SphereOfInfluenceMultiplier,
                TimewarpHeight = body.TimewarpHeight,
                RotationPeriod = body.RotationPeriod,
                InitialRotation = body.InitialRotation == CelestialBody.DefaultInitialRotation
                    ? null
                    : body.InitialRotation,
                MaxTerrainHeight = body.MaxTerrainHeight,
                SeaLevel = body.SeaLevel,
                WaterImpactMultiplier =
                    body.WaterImpactMultiplier == CelestialBody.DefaultWaterImpactMultiplier
                        ? null
                        : body.WaterImpactMultiplier,
                Color = ToHex(body.MapColor),
                Atmosphere = body.Atmosphere is null
                    ? null
                    : new AtmosphereFile
                    {
                        Height = body.Atmosphere.Height,
                        Density = body.Atmosphere.SurfaceDensity,
                        Curve = body.Atmosphere.Curve,
                        ParachuteMultiplier = body.Atmosphere.ParachuteMultiplier == AtmosphereModel.DefaultParachuteMultiplier
                            ? null
                            : body.Atmosphere.ParachuteMultiplier,
                        UpperAtmosphere = body.Atmosphere.UpperAtmosphere,
                        ShockwaveIntensity = body.Atmosphere.ShockwaveIntensity,
                        MinHeatingVelocityMultiplier = body.Atmosphere.MinHeatingVelocityMultiplier,
                    },
            });
        }

        return file;
    }

    public static SolarSystem FromFile(SolarSystemFile file) => FromFile(file, WorldSettings.Default);

    /// <summary>
    /// Construye el sistema del archivo en el mundo indicado.
    ///
    /// El mundo entra por la semilla del terreno y por la dificultad del
    /// balance, sin escalar ningún cuerpo: ver <see cref="FileWorld"/>. Se pasa
    /// por parámetro y no se lee de ningún estado global para que el llamador no
    /// pueda olvidarlo en silencio, que es lo que pasaba antes del item 467: la
    /// escena leía el archivo con los ajustes de la partida en la mano y el
    /// sistema arrancaba siempre en Normal/0.
    /// </summary>
    /// <exception cref="SolarSystemException">El archivo no describe un sistema válido.</exception>
    /// <exception cref="ArgumentNullException">El archivo o el mundo son nulos.</exception>
    public static SolarSystem FromFile(SolarSystemFile file, WorldSettings world)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(world);

        if (file.Version != CurrentVersion)
        {
            throw new SolarSystemException(
                $"Version de sistema {file.Version} no soportada (se esperaba {CurrentVersion}).");
        }

        if (file.Bodies is null || file.Bodies.Count == 0)
        {
            throw new SolarSystemException("El sistema no tiene cuerpos.");
        }

        var system = new SolarSystem
        {
            Name = string.IsNullOrWhiteSpace(file.Name) ? "Sistema" : file.Name,
            Settings = FileWorld(world),
        };

        // Primera pasada: crear todos los cuerpos.
        var created = new Dictionary<string, CelestialBody>(StringComparer.OrdinalIgnoreCase);

        foreach (BodyFile entry in file.Bodies)
        {
            if (entry is null)
            {
                throw new SolarSystemException("El sistema tiene un cuerpo vacio.");
            }

            if (string.IsNullOrWhiteSpace(entry.Code))
            {
                throw new SolarSystemException("El sistema tiene un cuerpo sin codigo.");
            }

            if (created.ContainsKey(entry.Code))
            {
                throw new SolarSystemException($"Codigo de cuerpo repetido: '{entry.Code}'.");
            }

            string subject = $"El cuerpo '{entry.Code}'";

            RequireFinite(subject, "Radius", entry.Radius);
            RequireFinite(subject, "Gravity", entry.Gravity);

            if (!(entry.Radius > 0) || !(entry.Gravity >= 0))
            {
                throw new SolarSystemException(
                    $"El cuerpo '{entry.Code}' tiene radio o gravedad invalidos.");
            }

            CelestialBody body = system.Add(entry.Code, entry.Radius, entry.Gravity);
            body.DisplayName = string.IsNullOrWhiteSpace(entry.DisplayName) ? entry.Code : entry.DisplayName;
            body.TimewarpHeight = RequireFinite(subject, "TimewarpHeight", entry.TimewarpHeight);
            body.RotationPeriod = RequireFinite(subject, "RotationPeriod", entry.RotationPeriod);
            body.InitialRotation = RequireFinite(subject, "InitialRotation", entry.InitialRotation)
                ?? CelestialBody.DefaultInitialRotation;
            body.MaxTerrainHeight = RequireFinite(subject, "MaxTerrainHeight", entry.MaxTerrainHeight);
            body.SeaLevel = RequireFinite(subject, "SeaLevel", entry.SeaLevel);
            body.WaterImpactMultiplier = RequireFinite(subject, "WaterImpactMultiplier", entry.WaterImpactMultiplier)
                ?? CelestialBody.DefaultWaterImpactMultiplier;
            body.MapColor = FromHex(entry.Color);

            // El multiplicador va en esta pasada y no en la de jerarquia: es un
            // dato del cuerpo, no de su orbita, y la raiz no tiene padre que la
            // devuelva. Restaurarlo solo para los hijos le borraba el valor a la
            // estrella al guardar y cargar.
            body.SphereOfInfluenceMultiplier =
                RequireFinite(subject, "SphereOfInfluenceMultiplier", entry.SphereOfInfluenceMultiplier)
                ?? CelestialBody.DefaultSphereOfInfluenceMultiplier;

            if (entry.Atmosphere is not null)
            {
                body.Atmosphere = new AtmosphereModel
                {
                    Height = RequireFinite(subject, "Atmosphere.Height", entry.Atmosphere.Height),
                    SurfaceDensity = RequireFinite(subject, "Atmosphere.Density", entry.Atmosphere.Density),
                    Curve = RequireFinite(subject, "Atmosphere.Curve", entry.Atmosphere.Curve),
                    ParachuteMultiplier = RequireFinite(
                            subject, "Atmosphere.ParachuteMultiplier", entry.Atmosphere.ParachuteMultiplier)
                        ?? AtmosphereModel.DefaultParachuteMultiplier,
                    UpperAtmosphere = RequireFinite(
                        subject, "Atmosphere.UpperAtmosphere", entry.Atmosphere.UpperAtmosphere),
                    ShockwaveIntensity = RequireFinite(
                        subject, "Atmosphere.ShockwaveIntensity", entry.Atmosphere.ShockwaveIntensity),
                    MinHeatingVelocityMultiplier = RequireFinite(
                        subject, "Atmosphere.MinHeatingVelocityMultiplier", entry.Atmosphere.MinHeatingVelocityMultiplier),
                };
            }

            created[entry.Code] = body;
        }

        // Segunda pasada: jerarquia. Los padres se arman en una pasada propia,
        // antes de las orbitas, para rechazar un ciclo sin derivar ninguna
        // orbita de un padre que forma parte de el.
        foreach (BodyFile entry in file.Bodies)
        {
            CelestialBody body = created[entry.Code];

            if (string.IsNullOrWhiteSpace(entry.Parent))
            {
                continue;
            }

            if (!created.TryGetValue(entry.Parent, out CelestialBody? parent))
            {
                throw new SolarSystemException(
                    $"El cuerpo '{entry.Code}' referencia al padre '{entry.Parent}', que no existe.");
            }

            if (!double.IsFinite(entry.SemiMajorAxis) || !(entry.SemiMajorAxis > 0))
            {
                throw new SolarSystemException(
                    $"El cuerpo '{entry.Code}' orbita a su padre pero no tiene un semieje mayor finito y positivo.");
            }

            body.Parent = parent;
        }

        RequireAcyclicHierarchy(system.Bodies);

        // Tercera pasada: orbitas.
        foreach (BodyFile entry in file.Bodies)
        {
            CelestialBody body = created[entry.Code];

            if (body.Parent is not CelestialBody parent)
            {
                continue;
            }

            string subject = $"El cuerpo '{entry.Code}'";
            RequireFinite(subject, "ArgumentOfPeriapsis", entry.ArgumentOfPeriapsis);

            // Un padre sin masa no define orbita: aceptar el hijo dejaria un
            // cuerpo con padre y sin orbita, que la simulacion no sabe dibujar
            // ni resolver. Un cuerpo sin gravedad puede existir como raiz; no
            // como centro de otro.
            if (!double.IsFinite(parent.Mass) || !(parent.Mass > 0))
            {
                throw new SolarSystemException(
                    $"{subject} orbita a '{parent.CodeName}', que no tiene una masa finita y positiva.");
            }

            try
            {
                body.Orbit = ConicOrbit.FromElements(
                    entry.SemiMajorAxis,
                    System.Math.Clamp(entry.Eccentricity, 0.0, 0.99),
                    entry.ArgumentOfPeriapsis * System.Math.PI / 180.0,
                    trueAnomaly: 0.0,
                    gravitationalParameter: parent.Mass,
                    time: 0.0,
                    direction: entry.Direction >= 0 ? 1 : -1);
            }
            catch (InvalidOperationException error)
            {
                throw new SolarSystemException(
                    $"{subject} no tiene una orbita valida alrededor de '{parent.CodeName}': {error.Message}",
                    error);
            }
        }

        try
        {
            system.Seal();
        }
        catch (InvalidOperationException error)
        {
            throw new SolarSystemException(error.Message, error);
        }

        return system;
    }

    public static string ToJson(SolarSystem system) => ToJson(FromSystem(system));

    public static SolarSystem FromJson(string json) => FromJson(json, WorldSettings.Default);

    /// <summary>Lee el sistema del texto en el mundo indicado; ver <see cref="FromFile(SolarSystemFile, WorldSettings)"/>.</summary>
    public static SolarSystem FromJson(string json, WorldSettings world)
    {
        ArgumentNullException.ThrowIfNull(world);
        SolarSystemFile? file;

        try
        {
            file = JsonSerializer.Deserialize<SolarSystemFile>(json, Options);
        }
        catch (JsonException error)
        {
            throw new SolarSystemException("El archivo del sistema no es JSON valido.", error);
        }

        if (file is null)
        {
            throw new SolarSystemException("El archivo del sistema esta vacio.");
        }

        return FromFile(file, world);
    }

    public static void Save(SolarSystem system, string path)
    {
        PlayerFile.Write(path, ToJson(system));
    }

    public static SolarSystem LoadFile(string path) => LoadFile(path, WorldSettings.Default);

    /// <summary>Lee el archivo en el mundo indicado; ver <see cref="FromFile(SolarSystemFile, WorldSettings)"/>.</summary>
    public static SolarSystem LoadFile(string path, WorldSettings world)
        => LoadFile(path, world, out _);

    /// <summary>
    /// Lee el archivo y avisa si hubo que usar el respaldo (item 709). La
    /// recuperacion la decide <see cref="PlayerFile.Read"/>: si el archivo vivo
    /// no pasa <see cref="FromJson"/>, se intenta <c>sistema.json.bak</c> con el
    /// mismo validador.
    /// </summary>
    public static SolarSystem LoadFile(string path, WorldSettings world, out bool fromBackup)
        => PlayerFile.Read(path, json => FromJson(json, world), out fromBackup);

    /// <summary>
    /// Ajustes del mundo que un sistema propio acepta.
    ///
    /// Los dos viajan tal cual, y ninguno de los dos reescribe la geometría:
    ///
    /// 1. La semilla, porque el archivo no la declara: el relieve se genera, no
    ///    se escribe, y dos semillas dan dos relieves sobre los mismos cuerpos.
    /// 2. La dificultad, porque el archivo declara geometría y no balance (item
    ///    467): el preset no escala los radios ni las órbitas, pero la
    ///    dificultad sigue siendo el balance de la partida —calor, paracaídas y
    ///    piezas— y es lo que la partida guardada tiene que devolver. Con este
    ///    campo forzado a Normal, elegir Difícil y guardar dejaba el calor y el
    ///    paracaídas en Normal al continuar (item 481).
    ///
    /// La copia declara las dos cosas que un lector necesita para no confundirlas
    /// (item 493): <see cref="SolarSystem.Scaling"/> sigue siendo la neutra, así
    /// que la dificultad viaja sin mover un cuerpo, y
    /// <see cref="WorldSettings.DifficultyScalesBodies"/> queda en falso, así que
    /// este registro se lee como balance y no como la receta de construcción de
    /// <see cref="DefaultSolarSystem.Create(WorldSettings)"/>. La distinción no
    /// se deduce después: un mundo de fábrica en Normal también tiene la escala
    /// neutra.
    /// </summary>
    private static WorldSettings FileWorld(WorldSettings world)
        => new()
        {
            Difficulty = world.Difficulty,
            TerrainSeed = world.TerrainSeed,
            DifficultyScalesBodies = false,
        };

    /// <summary>
    /// Rechaza una jerarquia con ciclo antes de cerrar el sistema.
    ///
    /// Un cuerpo no puede ser ancestro de si mismo. <see cref="SolarSystem.Seal"/>
    /// solo cuenta cuerpos sin padre, asi que un ciclo con otra raiz pasaba como
    /// sistema valido, y despues <see cref="SolarSystem.Depth"/> y
    /// <see cref="SolarSystem.PathToRoot"/> recorren los padres sin visitados y
    /// no terminan. El recorrido de aca es iterativo y lleva un conjunto de
    /// visitados, asi que un ciclo se corta en la primera vuelta y nunca cuelga.
    /// No hay tope de profundidad: una jerarquia larga y valida se acepta igual.
    /// </summary>
    private static void RequireAcyclicHierarchy(IReadOnlyList<CelestialBody> bodies)
    {
        var visited = new HashSet<CelestialBody>();

        foreach (CelestialBody body in bodies)
        {
            visited.Clear();
            CelestialBody? current = body;

            while (current is not null)
            {
                if (!visited.Add(current))
                {
                    throw new SolarSystemException(
                        $"El cuerpo '{body.CodeName}' tiene un ciclo en su jerarquia de padres.");
                }

                current = current.Parent;
            }
        }
    }

    /// <summary>
    /// Rechaza una magnitud no finita de un cuerpo o de su atmosfera. Un infinito
    /// o un NaN no se puede simular ni volver a escribir —el escritor se niega a
    /// guardarlo—, asi que el archivo no describe un mundo. Devuelve el valor
    /// para usarlo en la misma expresion que lo valida, con la forma de
    /// <c>SaveGame.RequireFinite</c>.
    /// </summary>
    /// <param name="subject">A que cuerpo pertenece el valor, para el mensaje.</param>
    /// <param name="field">Nombre del campo del archivo, para el mensaje.</param>
    /// <param name="value">Valor leido.</param>
    private static double RequireFinite(string subject, string field, double value)
    {
        if (!double.IsFinite(value))
        {
            throw new SolarSystemException($"{subject} tiene un valor no finito en '{field}'.");
        }

        return value;
    }

    /// <summary>Variante para los campos opcionales: el archivo puede omitirlos.</summary>
    private static double? RequireFinite(string subject, string field, double? value)
        => value is double number ? RequireFinite(subject, field, number) : value;

    /// <summary>Lee un color "#RRGGBB". Si no se entiende, devuelve gris.</summary>
    private static (float R, float G, float B) FromHex(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex) || hex.Length < 7 || hex[0] != '#')
        {
            return (0.5f, 0.5f, 0.5f);
        }

        if (int.TryParse(hex.AsSpan(1, 6), System.Globalization.NumberStyles.HexNumber, null, out int value))
        {
            return (((value >> 16) & 0xFF) / 255f, ((value >> 8) & 0xFF) / 255f, (value & 0xFF) / 255f);
        }

        return (0.5f, 0.5f, 0.5f);
    }

    private static string ToHex((float R, float G, float B) color)
    {
        int r = (int)System.Math.Clamp(color.R * 255f, 0f, 255f);
        int g = (int)System.Math.Clamp(color.G * 255f, 0f, 255f);
        int b = (int)System.Math.Clamp(color.B * 255f, 0f, 255f);
        return $"#{r:X2}{g:X2}{b:X2}";
    }
}
