using System.Text.Json;
using System.Text.Json.Serialization;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;

namespace Ors.Core.Persistence;

/// <summary>
/// Archivo de una flota completa.
///
/// Cada nave se guarda con el mismo <see cref="SaveGame"/> que usa una partida
/// individual: la flota solo aporta el sobre que las agrupa. Asi el formato de
/// vuelo sigue teniendo un unico duenio, y la version del formato tambien: la
/// declara cada nave con <see cref="SaveGame.Version"/> y el sobre no tiene
/// numero propio.
///
/// Hasta el item 473 el sobre declaraba una version de contenedor mientras cada
/// nave declaraba la de partida, y nada comparaba las dos: la raiz decia 2, las
/// naves decian 3 y ningun archivo en disco las tenia iguales. Una raiz que
/// declare una version se ignora al leer —la forma del documento la decide su
/// estructura, la lista <c>Vessels</c> o una partida suelta— y el contenido se
/// valida por nave en <see cref="FleetSaveService.FromJson"/>. Con un solo
/// duenio, un numero de la raiz no puede rechazar un sobre cuya partida esta
/// compilacion sabe leer.
///
/// Lo que es uno solo para toda la flota —el mundo y el progreso de
/// tutoriales— viaja en el sobre, no repetido en cada nave.
/// </summary>
public sealed class FleetSaveFile
{
    /// <summary>
    /// Ajustes del mundo en el que se jugo la flota: dificultad y semilla del
    /// terreno.
    ///
    /// Es opcional y aditivo, igual que el bloque del mismo nombre en
    /// <see cref="SaveGame"/>: una flota escrita antes de que el mundo existiera
    /// en el formato no lo trae y se abre con <see cref="WorldSettings.Default"/>,
    /// que es el mundo de fabrica. No sube la version del formato porque un
    /// lector viejo ignora el campo desconocido.
    ///
    /// Vive en el sobre y no en cada nave porque la flota comparte un solo
    /// sistema solar: hay una dificultad y una semilla para todas.
    /// <see cref="FleetSaveService.Capture"/> lo escribe aqui y lo quita de cada
    /// nave, asi que el sobre es el unico duenio dentro del archivo. Una flota
    /// vieja que todavia lo lleva escrito por nave se migra al leer:
    /// <see cref="FleetSaveService.FromJson"/> lo mueve al sobre —la primera nave
    /// que lo tenga lo aporta— y anula las copias por nave, de modo que en
    /// memoria el sobre es el unico duenio y el guardado siguiente reescribe el
    /// archivo con el bloque en la raiz. El archivo en disco no se toca hasta
    /// esa reescritura.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WorldSave? World { get; set; }

    /// <summary>Naves guardadas, en el orden en que estaban en la flota.</summary>
    public List<SaveGame> Vessels { get; set; } = new();

    /// <summary>Índice del mando en Vessels. Ausente significa la primera nave.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ActiveVesselIndex { get; set; }

    /// <summary>
    /// Progreso de tutoriales de la flota guardada, con el mismo bloque que una
    /// partida individual.
    ///
    /// Es opcional y aditivo: una flota escrita antes de que el progreso viajara
    /// al archivo no lo trae y al abrirla el tutorial arranca de fábrica. Vive en
    /// el sobre y no en cada nave porque el progreso es uno solo, igual que en la
    /// partida individual.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TutorialSave? Tutorials { get; set; }
}

/// <summary>Causa por la que una flota no se puede cargar.</summary>
public sealed class FleetSaveException : Exception
{
    public FleetSaveException(string message) : base(message)
    {
    }

    public FleetSaveException(string message, Exception inner) : base(message, inner)
    {
    }
}

/// <summary>
/// Guardado y carga de flotas en JSON.
///
/// El contenedor acepta dos formas: la actual, con una lista <c>Vessels</c>, y la
/// anterior, que era un unico <see cref="SaveGame"/> suelto. Distinguirlas por la
/// forma del JSON, y no por un numero, permite que una partida vieja se abra como
/// flota de una nave sin migracion manual.
///
/// La version del formato es una sola y la declara cada nave
/// (<see cref="SaveGame.Version"/>): el sobre no tiene numero propio porque su
/// forma ya se lee de la estructura. Cuando la escribia tambien la raiz, las dos
/// declaraciones podian contradecirse —2 en el sobre, 3 en las naves— y una de
/// ellas rechazaba archivos que la otra aceptaba.
/// </summary>
public static class FleetSaveService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    /// <summary>Extrae el estado actual de todas las naves a un objeto serializable.</summary>
    /// <param name="fleet">Flota de la que se toma la foto.</param>
    /// <param name="tutorials">
    /// Progreso de tutoriales que viaja con la flota. Es opcional: sin él la
    /// flota no escribe el bloque y el tutorial abre de fábrica.
    /// </param>
    /// <param name="careerMissions">
    /// Misiones completadas de la carrera al guardar. Viaja en cada nave, igual
    /// que su marca de aterrizaje cobrado, para que la carga de una nave suelta o
    /// de la flota entera pueda comparar la economía contra el archivo (item
    /// 712). Es una sola cifra para todas: la carrera es una.
    /// </param>
    /// <remarks>
    /// El mundo se toma de la primera nave y se escribe una sola vez, en el
    /// sobre: todas las naves de una flota comparten el sistema solar, así que
    /// repetirlo por nave dejaría dos copias del mismo dato.
    /// </remarks>
    public static FleetSaveFile Capture(
        VesselFleet fleet,
        TutorialProgress? tutorials = null,
        int? careerMissions = null,
        FlightSimulator? activeVessel = null)
    {
        ArgumentNullException.ThrowIfNull(fleet);

        var file = new FleetSaveFile
        {
            Tutorials = SaveGameService.CaptureTutorials(tutorials),
        };

        bool foundActive = activeVessel is null;
        foreach (var simulator in fleet.Vessels)
        {
            if (ReferenceEquals(simulator, activeVessel))
            {
                foundActive = true;
                file.ActiveVesselIndex = file.Vessels.Count == 0 ? null : file.Vessels.Count;
            }

            SaveGame save = SaveGameService.Capture(simulator, null, careerMissions);

            file.World ??= save.World;
            save.World = null;

            file.Vessels.Add(save);
        }

        if (!foundActive)
        {
            throw new FleetSaveException("La nave activa no pertenece a la flota.");
        }

        return file;
    }

    public static string ToJson(FleetSaveFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return JsonSerializer.Serialize(file, Options);
    }

    /// <summary>
    /// Convierte el texto de un archivo de flota en un objeto en memoria.
    ///
    /// Se aceptan la forma actual (lista <c>Vessels</c>) y la anterior (una sola
    /// nave con <c>BodyCodeName</c> en la raiz). La forma se decide por la
    /// estructura del documento, porque un archivo viejo declara <c>Version: 1</c>
    /// y no tiene lista de naves. Un numero <c>Version</c> en la raiz no se lee en
    /// ninguna de las dos formas: la version del formato la declara cada nave y es
    /// la unica que se valida.
    ///
    /// El mundo se migra al sobre al leer: una flota escrita antes de que
    /// viajara alli lo guarda por nave, y esta lectura lo recupera en lugar de
    /// caer en el mundo de fabrica.
    /// </summary>
    public static FleetSaveFile FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new FleetSaveException("La flota guardada esta vacia.");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException error)
        {
            throw new FleetSaveException("La flota guardada no es JSON valido.", error);
        }

        using (document)
        {
            JsonElement root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new FleetSaveException("La flota guardada no tiene un formato reconocido.");
            }

            if (root.TryGetProperty("Vessels", out _))
            {
                return ReadFleetFile(json);
            }

            if (root.TryGetProperty("BodyCodeName", out _))
            {
                return ReadLegacySave(json);
            }

            throw new FleetSaveException("La flota guardada no tiene un formato reconocido.");
        }
    }

    /// <summary>
    /// Reconstruye un simulador por nave. No crea la flota: quien llama decide
    /// como incorporar los simuladores, igual que hace la escena al cargar.
    /// </summary>
    public static List<FlightSimulator> Restore(FleetSaveFile file, SolarSystem system)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(system);

        if (file.Vessels is null)
        {
            throw new FleetSaveException("La flota guardada no tiene lista de naves.");
        }

        if (file.Vessels.Count == 0)
        {
            throw new FleetSaveException("La flota guardada no tiene naves.");
        }

        var simulators = new List<FlightSimulator>(file.Vessels.Count);

        ValidateActiveSelection(file);

        foreach (SaveGame? save in file.Vessels)
        {
            if (save is null)
            {
                throw new FleetSaveException("La flota guardada tiene una nave vacia.");
            }

            try
            {
                simulators.Add(SaveGameService.Load(SaveGameService.ToJson(save), system));
            }
            catch (SaveGameException error)
            {
                throw new FleetSaveException(
                    $"No se pudo reconstruir una nave de la flota: {error.Message}", error);
            }
        }

        return simulators;
    }

    public static void Save(
        VesselFleet fleet,
        string path,
        TutorialProgress? tutorials = null,
        int? careerMissions = null,
        FlightSimulator? activeVessel = null)
    {
        ArgumentNullException.ThrowIfNull(fleet);

        PlayerFile.Write(path, ToJson(Capture(fleet, tutorials, careerMissions, activeVessel)));
    }

    /// <summary>
    /// Carga una flota de <paramref name="path"/>. Es el lector del arranque al
    /// continuar y acepta la partida individual y el sobre. Si el archivo vivo
    /// existe y no valida, usa el respaldo <c>.bak</c> con el mismo validador
    /// (item 626); el archivo que fallo queda intacto.
    /// </summary>
    public static List<FlightSimulator> LoadFile(string path, SolarSystem system)
        => LoadFile(path, system, out _, out _);

    /// <summary>
    /// Igual que <see cref="LoadFile(string, SolarSystem)"/> y ademas informa si
    /// el valor salio del respaldo, que es lo que el llamador necesita para
    /// avisar al jugador con <see cref="PlayerFile.BackupNotice"/>.
    /// </summary>
    public static List<FlightSimulator> LoadFile(string path, SolarSystem system, out bool fromBackup)
        => LoadFile(path, system, out fromBackup, out _);

    /// <summary>
    /// Igual que <see cref="LoadFile(string, SolarSystem, out bool)"/> y ademas
    /// entrega las misiones que la carrera tenia al guardar la partida
    /// (<see cref="SaveGame.CareerMissions"/>).
    ///
    /// Es lo que la escena compara con su carrera para saber si la economia pago
    /// un aterrizaje despues de este archivo: cargar la partida anterior a ese
    /// aterrizaje lo cobraria otra vez (item 712). Una partida anterior al campo,
    /// o una flota sin naves, entrega cero.
    /// </summary>
    public static List<FlightSimulator> LoadFile(
        string path,
        SolarSystem system,
        out bool fromBackup,
        out int? careerMissions)
        => LoadFile(path, system, out fromBackup, out careerMissions, out _);

    /// <summary>Lee el índice del mando sin cambiar el orden de las naves.</summary>
    public static List<FlightSimulator> LoadFile(
        string path,
        SolarSystem system,
        out bool fromBackup,
        out int? careerMissions,
        out int activeVesselIndex)
    {
        int? missions = null;
        int selection = 0;

        List<FlightSimulator> vessels = PlayerFile.Read(
            path,
            json =>
            {
                FleetSaveFile file = FromJson(json);
                List<FlightSimulator> restored = Restore(file, system);
                selection = file.ActiveVesselIndex ?? 0;
                missions = file.Vessels.Count > 0 ? file.Vessels[selection].CareerMissions : null;
                return restored;
            },
            out fromBackup);

        careerMissions = missions;
        activeVesselIndex = selection;
        return vessels;
    }

    private static FleetSaveFile ReadFleetFile(string json)
    {
        FleetSaveFile? file;
        try
        {
            file = JsonSerializer.Deserialize<FleetSaveFile>(json, Options);
        }
        catch (JsonException error)
        {
            throw new FleetSaveException("La flota guardada no es JSON valido.", error);
        }

        if (file is null)
        {
            throw new FleetSaveException("La flota guardada esta vacia.");
        }

        if (file.Vessels is null)
        {
            throw new FleetSaveException("La flota guardada no tiene lista de naves.");
        }

        if (file.Vessels.Count == 0)
        {
            throw new FleetSaveException("La flota guardada no tiene naves.");
        }

        foreach (SaveGame? save in file.Vessels)
        {
            if (save is null)
            {
                throw new FleetSaveException("La flota guardada tiene una nave vacia.");
            }

            // La version es del contenido y su unico duenio es la nave: se valida
            // aca, sobre el archivo entero, para que el mensaje hable de la flota
            // y no de "una nave que no se pudo reconstruir". Un sobre escrito por
            // una compilacion posterior trae todas sus naves en la misma version:
            // no hay una nave culpable a la que atribuirle el rechazo.
            if (save.Version < SaveGameService.FirstSupportedVersion
                || save.Version > SaveGameService.HighestReadableVersion
                || !SaveGameService.HasCompatibleReflectionFields(save))
            {
                throw new FleetSaveException(
                    $"La flota guardada tiene la version de partida {save.Version}, no soportada " +
                    $"(se aceptan de {SaveGameService.FirstSupportedVersion} a " +
                    $"{SaveGameService.CurrentVersion}; v{SaveGameService.ReflectionVersion} solo con marcas visuales válidas).");
            }
        }

        ValidateActiveSelection(file);
        MigrateWorldToEnvelope(file);

        return file;
    }

    private static void ValidateActiveSelection(FleetSaveFile file)
    {
        if (file.ActiveVesselIndex is int index && (index < 0 || index >= file.Vessels.Count))
        {
            throw new FleetSaveException("El índice de la nave activa no pertenece a la flota guardada.");
        }
    }

    /// <summary>
    /// Mueve al sobre el mundo que una flota vieja guardaba por nave.
    ///
    /// La primera nave que tiene el bloque lo aporta y todas las copias se
    /// anulan en memoria, asi el sobre queda como unico duenio y el guardado
    /// siguiente no repite el dato. Un sobre que ya lo trae en la raiz manda
    /// sobre las copias por nave, y sin bloque en ninguna parte queda el mundo
    /// de fabrica. No se valida la dificultad aca: eso lo hace quien construye
    /// el sistema con <see cref="SaveGameService.ReadWorld"/>.
    /// </summary>
    private static void MigrateWorldToEnvelope(FleetSaveFile file)
    {
        foreach (SaveGame save in file.Vessels)
        {
            file.World ??= save.World;
            save.World = null;
        }
    }

    /// <summary>
    /// Lee un archivo de una sola nave y lo envuelve como flota de una.
    ///
    /// No se reutiliza <see cref="SaveGameService.Load"/> porque aqui todavia no
    /// hay sistema solar: la validacion completa ocurre en <see cref="Restore"/>.
    /// </summary>
    private static FleetSaveFile ReadLegacySave(string json)
    {
        SaveGame? save;
        try
        {
            save = JsonSerializer.Deserialize<SaveGame>(json, Options);
        }
        catch (JsonException error)
        {
            throw new FleetSaveException("La flota guardada no es JSON valido.", error);
        }

        if (save is null)
        {
            throw new FleetSaveException("La partida guardada esta vacia.");
        }

        // Un archivo suelto puede venir de una version anterior: se acepta el
        // mismo rango que la carga de una nave, o subir el formato dejaria de
        // abrir partidas viejas por la ruta de flota.
        if (save.Version < SaveGameService.FirstSupportedVersion
            || save.Version > SaveGameService.HighestReadableVersion
            || !SaveGameService.HasCompatibleReflectionFields(save))
        {
            throw new FleetSaveException(
                $"Version de partida {save.Version} no soportada (se esperaba entre " +
                $"{SaveGameService.FirstSupportedVersion} y {SaveGameService.CurrentVersion}; " +
                $"v{SaveGameService.ReflectionVersion} solo con marcas visuales válidas).");
        }

        var file = new FleetSaveFile { World = save.World };
        save.World = null;
        file.Vessels.Add(save);
        return file;
    }

    /// <summary>
    /// Flota con la forma que tenia en disco antes del 439, escrita a mano y no
    /// con el escritor de hoy: el sobre no lleva <c>World</c> en la raiz y cada
    /// nave guarda el suyo con la dificultad y la semilla del mundo.
    ///
    /// Vive en el nucleo para que la prueba y la escena <c>--fleet-test</c> lean
    /// los mismos bytes viejos de un solo duenio. Si cada una armara el archivo
    /// con <see cref="Capture"/>, las dos probarian la forma del escritor actual
    /// y un campo o una version distinta en un archivo real seria invisible
    /// (item 469). Un escritor actual tampoco produce estos valores: su mundo es
    /// el de la flota y no el que traia cada nave, asi que Easy/135791 solo puede
    /// salir de este texto.
    ///
    /// La <c>Version: 2</c> de la raiz es la que tenia el archivo en disco; hoy
    /// el sobre no declara version propia —la forma la decide la estructura— y
    /// esa clave se ignora al leer. Cada nave declara la 3, la version de partida
    /// que introdujo el bloque de mundo.
    ///
    /// Es <c>static readonly</c> y no <c>const</c>: un <c>const</c> se incrusta
    /// en cada ensamblado que lo usa, asi que una escena compilada contra otra
    /// version escribe sus propios bytes viejos y los compara contra si misma.
    /// Leido del nucleo cargado, la diferencia aparece (item 488, hallazgo 10).
    /// </summary>
    public static readonly string LegacyWorldPerVesselJson = """
        {
          "Version": 2,
          "Vessels": [
            {
              "Version": 3,
              "Time": 12.5,
              "BodyCodeName": "Earth",
              "PositionX": 451976.0,
              "PositionY": 0.0,
              "VelocityX": 0.0,
              "VelocityY": 0.0,
              "Angle": 0.0,
              "Mode": "Physics",
              "WarpIndex": 0,
              "Vessel": {
                "Name": "Flota vieja 1",
                "ActiveStageIndex": 0,
                "Parts": [
                  { "DefinitionId": "engine_hawk", "GridX": 0.0, "GridY": 0.0, "Rotation": 0, "Resources": {}, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 },
                  { "DefinitionId": "tank_2x4", "GridX": 0.0, "GridY": 2.0, "Rotation": 0, "Resources": { "Fuel": 12.5 }, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 },
                  { "DefinitionId": "capsule_small", "GridX": 0.0, "GridY": 6.0, "Rotation": 0, "Resources": {}, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 }
                ]
              },
              "World": { "Difficulty": "Easy", "TerrainSeed": 135791 }
            },
            {
              "Version": 3,
              "Time": 20.0,
              "BodyCodeName": "Earth",
              "PositionX": 511976.0,
              "PositionY": 0.0,
              "VelocityX": 0.0,
              "VelocityY": 0.0,
              "Angle": 0.0,
              "Mode": "Physics",
              "WarpIndex": 0,
              "Vessel": {
                "Name": "Flota vieja 2",
                "ActiveStageIndex": 0,
                "Parts": [
                  { "DefinitionId": "engine_hawk", "GridX": 0.0, "GridY": 0.0, "Rotation": 0, "Resources": {}, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 },
                  { "DefinitionId": "tank_2x4", "GridX": 0.0, "GridY": 2.0, "Rotation": 0, "Resources": { "Fuel": 9.0 }, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 },
                  { "DefinitionId": "capsule_small", "GridX": 0.0, "GridY": 6.0, "Rotation": 0, "Resources": {}, "EngineOn": false, "ParachuteDeployed": false, "Attached": true, "StageIndex": 0, "Temperature": 288.15, "Integrity": 1.0 }
                ]
              },
              "World": { "Difficulty": "Easy", "TerrainSeed": 135791 }
            }
          ]
        }
        """;
}
