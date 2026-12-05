using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ors.Core.Physics;
using Ors.Core.Tutorials;
using Ors.Core.World;

namespace Ors.Core.Persistence;

public sealed record FlightArchiveSummary(Guid Id, string Name, DateTimeOffset SavedAtUtc, int VesselCount,
    string Body, double MissionSeconds, bool Automatic);
public sealed record FlightArchive(FlightArchiveSummary Summary, string FlightJson, bool FromBackup);
public sealed record FlightArchiveList(IReadOnlyList<FlightArchiveSummary> Entries, int UnreadableCount);

public sealed class FlightArchiveBusyException : IOException
{
    internal FlightArchiveBusyException() : base("La ranura se está guardando. Vuelve a intentarlo en un momento.") { }
}

/// <summary>
/// Ranuras independientes del guardado rápido. Cada archivo incluye nombre,
/// fecha y vuelo completo bajo una comprobación SHA-256. La carrera y los
/// desafíos globales no retroceden al abrir una ranura de vuelo.
/// </summary>
public static class FlightArchiveStore
{
    private const int Version = 1;
    public static bool IsValidName(string? name) => NamedVesselDesignStore.IsValidName(name);

    public static FlightArchiveSummary SaveManual(string directory, string name, FlightSimulator simulator,
        VesselFleet? fleet, TutorialProgress? tutorials = null, int? careerMissions = null)
        => Save(directory, Guid.NewGuid(), name, simulator, fleet, tutorials, careerMissions);

    public static FlightArchiveSummary SaveAutomatic(string directory, FlightSimulator simulator,
        VesselFleet? fleet, TutorialProgress? tutorials = null, int? careerMissions = null)
        => Save(directory, Guid.Empty, "Auto", simulator, fleet, tutorials, careerMissions);

    /// <summary>
    /// Captura y valida en el hilo del llamador. El trabajador sólo recibe
    /// texto inmutable y una ruta absoluta, nunca objetos del vuelo ni de Godot.
    /// </summary>
    public static Task<FlightArchiveSummary> SaveAutomaticAsync(string directory, FlightSimulator simulator,
        VesselFleet? fleet, TutorialProgress? tutorials = null, int? careerMissions = null)
    {
        var prepared = Prepare(Path.GetFullPath(directory), Guid.Empty, "Auto", simulator, fleet, tutorials, careerMissions);
        return Task.Run(() => Publish(prepared));
    }

    private sealed record PreparedWrite(string Path, string Envelope, FlightArchiveSummary Summary);

    private static FlightArchiveSummary Save(string directory, Guid id, string name, FlightSimulator simulator,
        VesselFleet? fleet, TutorialProgress? tutorials, int? careerMissions)
        => Publish(Prepare(directory, id, name, simulator, fleet, tutorials, careerMissions));

    private static PreparedWrite Prepare(string directory, Guid id, string name, FlightSimulator simulator,
        VesselFleet? fleet, TutorialProgress? tutorials, int? careerMissions)
    {
        if (!IsValidName(name)) throw new ArgumentException("El nombre de la partida no es válido.", nameof(name));
        ArgumentNullException.ThrowIfNull(simulator);
        string flight = SaveSlotService.CaptureJson(simulator, fleet, tutorials, careerMissions);
        _ = FleetSaveService.Restore(FleetSaveService.FromJson(flight), simulator.World);
        using var document = JsonDocument.Parse(flight);
        string body = JsonSerializer.Serialize(new
        {
            Name = name.Trim(), SavedAtUtc = DateTimeOffset.UtcNow, Flight = document.RootElement,
        });
        string envelope = "{\"Version\":1,\"Sha256\":\"" + Hash(body) + "\",\"Body\":" + body + "}";
        FlightArchive archive = Decode(id, envelope);
        return new(PathFor(directory, id), envelope, archive.Summary);
    }

    private static FlightArchiveSummary Publish(PreparedWrite prepared)
    {
        if (prepared.Summary.Id != Guid.Empty && File.Exists(prepared.Path))
            throw new IOException("La ranura ya existe.");
        PlayerFile.Write(prepared.Path, prepared.Envelope);
        return prepared.Summary;
    }

    public static FlightArchive Open(string directory, Guid id)
    {
        var archive = PlayerFile.ReadFlightArchive(PathFor(directory, id), json => Decode(id, json), out bool backup);
        return archive with { FromBackup = backup };
    }

    public static FlightArchiveList List(string directory)
    {
        var entries = new List<FlightArchiveSummary>();
        int unreadable = 0;
        if (!Directory.Exists(directory)) return new(entries, 0);
        foreach (string path in Directory.EnumerateFiles(directory, "*.json", SearchOption.TopDirectoryOnly))
        {
            if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out Guid id)) continue;
            try
            {
                // La lista no modifica el perfil. Una copia dañada sólo se
                // recupera al abrirla expresamente.
                FlightArchive archive;
                try { archive = Decode(id, ReadLimited(path, allowReplace: true)); }
                catch (Exception error) when (IsReadError(error))
                {
                    archive = Decode(id, ReadLimited(path + PlayerFile.BackupSuffix, allowReplace: true));
                }
                entries.Add(archive.Summary);
            }
            catch (Exception error) when (IsReadError(error)) { unreadable++; }
        }
        return new(entries.OrderByDescending(entry => entry.Automatic)
            .ThenByDescending(entry => entry.SavedAtUtc).ThenBy(entry => entry.Id).ToArray(), unreadable);
    }

    /// <summary>Importa una copia nueva después de validar el vuelo con el mundo elegido.</summary>
    public static FlightArchiveSummary Import(string directory, string source, Func<WorldSettings, SolarSystem> worldFactory)
    {
        ArgumentNullException.ThrowIfNull(worldFactory);
        string text = ReadLimited(source);
        Guid id = Guid.NewGuid();
        FlightArchive archive = Decode(id, text);
        var world = worldFactory(SaveGameService.ReadWorld(archive.FlightJson));
        _ = FleetSaveService.Restore(FleetSaveService.FromJson(archive.FlightJson), world);
        string path = PathFor(directory, id);
        if (File.Exists(path)) throw new IOException("La ranura ya existe.");
        PlayerFile.Write(path, text);
        return archive.Summary;
    }

    /// <summary>Exporta la copia validada sin sobrescribir ningún archivo del usuario.</summary>
    public static void Export(string directory, Guid id, string destination)
    {
        string path = PathFor(directory, id);
        string text = PlayerFile.ReadFlightArchive(path, json =>
        {
            _ = Decode(id, json);
            return json;
        }, out _);
        WriteNewFile(destination, text);
    }

    internal static void WriteNewFile(string destination, string text)
    {
        string target = Path.GetFullPath(destination);
        string temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                4096, FileOptions.WriteThrough))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, target);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    internal static string ReadLimited(string path, bool allowReplace = false)
    {
        // La lista no registra LastGood ni modifica el perfil. Una lectura
        // abierta sigue viendo la misma generación mientras rota su nombre.
        FileShare sharing = allowReplace ? FileShare.Read | FileShare.Delete : FileShare.Read;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, sharing);
        if (stream.Length > PlayerFile.MaxFileBytes)
            throw new PlayerFileTooLargeException(path, stream.Length, PlayerFile.MaxFileBytes);
        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        return reader.ReadToEnd();
    }

    private static FlightArchive Decode(Guid id, string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("Version", out var version)
                || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int number) || number != Version)
                throw new IOException("Versión de ranura no soportada.");
            if (!root.TryGetProperty("Body", out var body) || body.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("Sha256", out var sha) || sha.ValueKind != JsonValueKind.String
                || !string.Equals(sha.GetString(), Hash(body.GetRawText()), StringComparison.Ordinal))
                throw new IOException("La ranura no supera la comprobación de integridad.");
            if (!body.TryGetProperty("Name", out var name) || name.ValueKind != JsonValueKind.String
                || !IsValidName(name.GetString()) || !body.TryGetProperty("SavedAtUtc", out var date)
                || date.ValueKind != JsonValueKind.String || !date.TryGetDateTimeOffset(out var savedAt)
                || savedAt.Offset != TimeSpan.Zero || !body.TryGetProperty("Flight", out var flight))
                throw new IOException("Los metadatos de la ranura no son válidos.");
            string flightJson = flight.GetRawText();
            var file = FleetSaveService.FromJson(flightJson);
            var first = file.Vessels[file.ActiveIndex];
            if (!double.IsFinite(first.Time) || first.Time < 0 || string.IsNullOrWhiteSpace(first.BodyCodeName))
                throw new IOException("La ranura no tiene un resumen de vuelo válido.");
            return new(new(id, name.GetString()!, savedAt, file.Vessels.Count,
                first.BodyCodeName, first.Time, id == Guid.Empty), flightJson, false);
        }
        catch (JsonException error)
        {
            throw new IOException("La ranura no contiene JSON válido.", error);
        }
    }

    private static bool IsReadError(Exception error)
        => error is IOException or UnauthorizedAccessException or FleetSaveException or SaveGameException;
    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    private static string PathFor(string directory, Guid id) => Path.Combine(directory, $"{id:N}.json");
}
