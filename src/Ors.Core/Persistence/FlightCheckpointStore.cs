using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;

namespace Ors.Core.Persistence;

public sealed class FlightCheckpointException : Exception
{
    internal FlightCheckpointException(string message) : base(message) { }
    internal FlightCheckpointException(string message, Exception cause) : base(message, cause) { }
}

public sealed record RestoredFlightCheckpoint(
    string Name, WorldSettings World, SolarSystem System, VesselFleet Fleet, TutorialProgress Tutorials, int CareerMissionsAtCapture);

/// <summary>
/// Checkpoints intermedios con nombre. Archivo independiente de partida, respaldo y
/// carrera. Las lecturas no reparan archivos ni cambian el vuelo vivo; quien llama
/// recibe una flota nueva y decide si la instala. P0 sólo acepta mundos de fábrica.
/// El llamador mantiene quieta la simulación mientras captura.
/// </summary>
public sealed class FlightCheckpointStore
{
    public const string HistoryFileName = "flight-checkpoints.json";
    public const int MaxEntries = 8;
    public const int MaxHistoryBytes = 4 * 1024 * 1024;
    public const int MaxCheckpointBytes = 768 * 1024;
    private const int MaxVessels = 64;
    private const int MaxParts = 4_096;
    private const int Format = 1;

    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static readonly JsonSerializerOptions Strict = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 32,
    };

    private readonly string _directory;
    private readonly string _history;

    public FlightCheckpointStore(string profileDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileDirectory);
        _directory = Path.GetFullPath(profileDirectory);
        _history = Path.Combine(_directory, HistoryFileName);
    }

    /// <summary>Nombres en orden de captura. Nunca repara ni limpia historial.</summary>
    public IReadOnlyList<string> ListNames() => ReadHistory().Select(entry => entry.Name).ToArray();

    /// <summary>
    /// Captura nueva sin reemplazar nombres ni expulsar entradas. Un error,
    /// límite o bloqueo deja intacta la última historia confirmada.
    /// </summary>
    /// <remarks>
    /// Optional player-controlled simulator. Some load paths select the seat
    /// independently of VesselFleet.Active; capture can name it without changing
    /// the live fleet's selection.
    /// </remarks>
    public void Capture(string name, VesselFleet fleet, TutorialProgress tutorials, int currentCareerMissions,
        FlightSimulator? controlledVessel = null)
    {
        name = NormalizeName(name);
        ArgumentNullException.ThrowIfNull(fleet);
        ArgumentNullException.ThrowIfNull(tutorials);
        ArgumentOutOfRangeException.ThrowIfNegative(currentCareerMissions);

        FlightSimulator active = controlledVessel ?? fleet.Active
            ?? throw new FlightCheckpointException("La flota no tiene nave activa.");
        if (!fleet.Vessels.Any(sim => ReferenceEquals(sim, active)))
        {
            throw new FlightCheckpointException("La nave controlada no pertenece a la flota.");
        }
        if (fleet.Vessels.Count is < 1 or > MaxVessels || fleet.Vessels.Sum(sim => (long)sim.Vessel.Parts.Count) > MaxParts ||
            fleet.Vessels.Any(sim => !ReferenceEquals(sim.World, active.World) || sim.Sandbox != fleet.Sandbox))
        {
            throw new FlightCheckpointException("Flota demasiado grande o estado de mundo incoherente.");
        }

        string worldFingerprint = Digest(SolarSystemLoader.ToJson(active.World));
        if (!active.World.Settings.DifficultyScalesBodies ||
            worldFingerprint != Digest(SolarSystemLoader.ToJson(DefaultSolarSystem.Create(active.World.Settings))))
        {
            throw new FlightCheckpointException("Los checkpoints P0 sólo admiten mundos de fábrica sin cambios.");
        }

        var fleetJson = FleetSaveService.ToJson(FleetSaveService.Capture(fleet, tutorials, currentCareerMissions, active));
        var payload = new Payload(fleetJson, worldFingerprint, currentCareerMissions, fleet.Difficulty, fleet.Warp.Index, fleet.Warp.MaxPhysicsIndex);
        string body = JsonSerializer.Serialize(payload, Strict);
        if (Utf8.GetByteCount(body) > MaxCheckpointBytes)
        {
            throw new FlightCheckpointException("La captura supera el tamaño máximo.");
        }

        var entry = new Entry(name, body, Digest(body));
        // Reusar la misma validación que aplica Restore evita confirmar una
        // fotografía que el lector actual no pueda reconstruir.
        _ = RestoreEntry(entry, currentCareerMissions);

        Directory.CreateDirectory(_directory);
        using var writer = new FileStream(_history + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        List<Entry> entries = ReadHistory();
        if (entries.Any(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new FlightCheckpointException("Ya existe un checkpoint con ese nombre.");
        }

        if (entries.Count >= MaxEntries)
        {
            throw new FlightCheckpointException("El historial alcanzó el máximo de checkpoints.");
        }

        entries.Add(entry);
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new History(Format, entries), Strict);
        if (bytes.Length > MaxHistoryBytes)
        {
            throw new FlightCheckpointException("El historial supera el tamaño máximo.");
        }

        string pending = _history + ".pending";
        bool ownPending = false;
        try
        {
            // Nombre fijo: incluso una caída no crea temporales ilimitados.
            // No se recupera, pisa ni borra un temporal ajeno/interrumpido.
            using (var stream = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                ownPending = true;
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            File.Move(pending, _history, overwrite: true);
            ownPending = false;
        }
        finally
        {
            if (ownPending)
            {
                File.Delete(pending);
            }
        }
    }

    /// <summary>
    /// Restaura una copia desconectada. La economía no se rebobina: entregar el
    /// contador actual del perfil, nunca el guardado en el checkpoint. Si avanzó,
    /// se conservan los cobros y no se regala otro al aterrizar un tramo
    /// restaurado. La marca es conservadora para todas las naves en el aire,
    /// puesto que el formato actual no identifica qué misión produjo el pago.
    /// </summary>
    public RestoredFlightCheckpoint Restore(string name, int currentCareerMissions)
    {
        name = NormalizeName(name);
        ArgumentOutOfRangeException.ThrowIfNegative(currentCareerMissions);
        Entry entry = ReadHistory().FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase))
            ?? throw new FlightCheckpointException("Ese checkpoint no existe.");
        return RestoreEntry(entry, currentCareerMissions);
    }

    private List<Entry> ReadHistory()
    {
        try
        {
            using var stream = new FileStream(_history, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            long length = stream.Length;
            if (length is <= 0 or > MaxHistoryBytes)
            {
                throw new FlightCheckpointException("Tamaño del historial no válido.");
            }
            byte[] bytes = new byte[(int)length];
            stream.ReadExactly(bytes);
            if (stream.ReadByte() != -1)
            {
                throw new FlightCheckpointException("El historial cambió mientras se leía.");
            }

            var file = JsonSerializer.Deserialize<History>(bytes, Strict);
            if (file is null || file.Version != Format || file.Entries is null || file.Entries.Count is < 1 or > MaxEntries)
            {
                throw new FlightCheckpointException("Formato o número de entradas no válido.");
            }

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Entry entry in file.Entries)
            {
                if (entry is null || NormalizeName(entry.Name) != entry.Name || !names.Add(entry.Name))
                {
                    throw new FlightCheckpointException("Nombre de checkpoint inválido o repetido.");
                }

                var payload = ReadPayload(entry);
                _ = RestorePayload(entry.Name, payload, payload.CareerMissions);
            }

            return file.Entries;
        }
        catch (FileNotFoundException) { return []; }
        catch (DirectoryNotFoundException) { return []; }
        catch (Exception error) when (error is JsonException or EndOfStreamException or ArgumentException)
        {
            throw new FlightCheckpointException("El historial está incompleto o dañado.", error);
        }
    }

    private static Payload ReadPayload(Entry entry)
    {
        if (string.IsNullOrEmpty(entry.Payload) || Utf8.GetByteCount(entry.Payload) > MaxCheckpointBytes ||
            !string.Equals(entry.Sha256, Digest(entry.Payload), StringComparison.Ordinal))
        {
            throw new FlightCheckpointException("La huella del checkpoint no coincide.");
        }

        try
        {
            return JsonSerializer.Deserialize<Payload>(entry.Payload, Strict)
                ?? throw new FlightCheckpointException("El checkpoint está incompleto.");
        }
        catch (JsonException error)
        {
            throw new FlightCheckpointException("El checkpoint está incompleto.", error);
        }
    }

    private static RestoredFlightCheckpoint RestoreEntry(Entry entry, int currentCareerMissions)
        => RestorePayload(entry.Name, ReadPayload(entry), currentCareerMissions);

    private static RestoredFlightCheckpoint RestorePayload(string name, Payload payload, int currentCareerMissions)
    {
        if (payload.CareerMissions < 0 || currentCareerMissions < payload.CareerMissions)
        {
            throw new FlightCheckpointException("La carrera actual es anterior al checkpoint.");
        }

        if (string.IsNullOrWhiteSpace(payload.FleetJson) ||
            !Positive(payload.Difficulty.HeatMultiplier) || !Positive(payload.Difficulty.ParachuteMultiplier) ||
            !Positive(payload.Difficulty.LandingToleranceMultiplier) ||
            payload.MaxPhysicsIndex < 0 || payload.MaxPhysicsIndex >= TimeWarpController.PhysicsSpeeds.Length ||
            payload.WarpIndex < 0 || payload.WarpIndex > new TimeWarpController(payload.MaxPhysicsIndex).MaxIndex)
        {
            throw new FlightCheckpointException("Ajustes de vuelo incompletos o inválidos.");
        }

        try
        {
            ValidateFleetShape(payload.FleetJson);
            FleetSaveFile saved = FleetSaveService.FromJson(payload.FleetJson);
            if (saved.World is null || saved.Vessels.Count > MaxVessels ||
                saved.Vessels.Any(vessel => !SaveGameService.IsCheckpointVersion(vessel.Version) ||
                    vessel.CareerMissions != payload.CareerMissions))
            {
                throw new FlightCheckpointException("Faltan datos modernos coherentes de flota, mundo o carrera.");
            }

            WorldSettings settings = SaveGameService.ReadWorld(payload.FleetJson);
            SolarSystem system = DefaultSolarSystem.Create(settings);
            if (Digest(SolarSystemLoader.ToJson(system)) != payload.WorldFingerprint)
            {
                throw new FlightCheckpointException("El mundo de fábrica ya no coincide con el checkpoint.");
            }

            var fleet = new VesselFleet(system) { Sandbox = settings.Sandbox, Difficulty = payload.Difficulty };
            foreach (FlightSimulator simulator in FleetSaveService.Restore(saved, system))
            {
                if (currentCareerMissions > payload.CareerMissions &&
                    simulator.Mode is (FlightMode.Physics or FlightMode.OnRails))
                {
                    simulator.LandingPaid = true;
                }
                fleet.Adopt(simulator);
            }

            fleet.SetActive(saved.ActiveVesselIndex ?? 0);
            fleet.Warp.SetMaxPhysicsIndex(payload.MaxPhysicsIndex);
            fleet.Warp.SetIndex(payload.WarpIndex);
            return new RestoredFlightCheckpoint(name, settings, system, fleet,
                SaveGameService.ReadTutorials(payload.FleetJson), payload.CareerMissions);
        }
        catch (Exception error) when (error is JsonException or FleetSaveException or SaveGameException)
        {
            throw new FlightCheckpointException("No se pudo reconstruir el checkpoint.", error);
        }
    }

    private static void ValidateFleetShape(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("World", out var world) ||
            world.ValueKind != JsonValueKind.Object || !world.TryGetProperty("Difficulty", out _) ||
            !world.TryGetProperty("TerrainSeed", out _) || !root.TryGetProperty("Vessels", out var vessels) ||
            vessels.ValueKind != JsonValueKind.Array || vessels.GetArrayLength() is < 1 or > MaxVessels)
        {
            throw new FlightCheckpointException("Faltan el mundo o las naves del checkpoint.");
        }

        string[] required = ["Version", "Time", "BodyCodeName", "PositionX", "PositionY", "VelocityX", "VelocityY",
            "Angle", "Mode", "WarpIndex", "CareerMissions", "Vessel"];
        int parts = 0;
        foreach (var vessel in vessels.EnumerateArray())
        {
            if (vessel.ValueKind != JsonValueKind.Object || required.Any(key => !vessel.TryGetProperty(key, out _)) ||
                !vessel.TryGetProperty("Vessel", out var body) || body.ValueKind != JsonValueKind.Object ||
                !body.TryGetProperty("Parts", out var entries) || entries.ValueKind != JsonValueKind.Array)
            {
                throw new FlightCheckpointException("Una nave guardada está incompleta.");
            }

            foreach (var part in entries.EnumerateArray())
            {
                if (part.ValueKind != JsonValueKind.Object || !part.TryGetProperty("DefinitionId", out _) ||
                    !part.TryGetProperty("Resources", out var resources) || resources.ValueKind != JsonValueKind.Object)
                {
                    throw new FlightCheckpointException("Faltan las piezas o los recursos guardados.");
                }
            }

            parts += entries.GetArrayLength();
            if (parts > MaxParts)
            {
                throw new FlightCheckpointException("El checkpoint supera el máximo de piezas.");
            }
        }
    }

    private static string NormalizeName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string value = name.Trim().Normalize(NormalizationForm.FormC);
        if (value.Length is < 1 or > 48 || !char.IsLetterOrDigit(value[0]) ||
            value.Any(c => !char.IsLetterOrDigit(c) && c is not (' ' or '-' or '_')))
        {
            throw new FlightCheckpointException("Nombre inválido (hasta 48 letras, números, espacios, guiones o subrayados).");
        }

        return value;
    }

    private static bool Positive(double value) => double.IsFinite(value) && value > 0;
    private static string Digest(string text) => Convert.ToHexString(SHA256.HashData(Utf8.GetBytes(text)));

    private sealed record History([property: JsonRequired] int Version, [property: JsonRequired] List<Entry> Entries);
    private sealed record Entry([property: JsonRequired] string Name, [property: JsonRequired] string Payload,
        [property: JsonRequired] string Sha256);
    private sealed record Payload([property: JsonRequired] string FleetJson, [property: JsonRequired] string WorldFingerprint,
        [property: JsonRequired] int CareerMissions,
        [property: JsonRequired] FlightDifficulty Difficulty, [property: JsonRequired] int WarpIndex,
        [property: JsonRequired] int MaxPhysicsIndex);
}
