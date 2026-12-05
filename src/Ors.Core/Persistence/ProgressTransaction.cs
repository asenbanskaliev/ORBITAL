using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ors.Core.Career;
using Ors.Core.Challenges;

namespace Ors.Core.Persistence;

/// <summary>
/// Confirmación recuperable de carrera, mejoras y desafíos. El diario es la
/// intención completa y se publica antes de tocar los tres archivos. Si se
/// interrumpe la aplicación, la siguiente operación por PlayerFile la termina
/// bajo el mismo cerrojo. Los archivos individuales siguen siendo compatibles.
/// </summary>
public static class ProgressTransaction
{
    internal const string JournalName = "progress.pending.json";
    private const int Version = 2;
    private const long MaxJournalBytes = 16L * PlayerFile.MaxFileBytes;
    // El diario es un archivo JSON, nunca HTML. Evitar el escape redundante
    // de comillas Unicode reduce la escritura sin cambiar el esquema v2.
    private static readonly JsonSerializerOptions JournalOptions = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
    private static readonly string[] Members = { "carrera.json", "mejoras.json", "desafios.json", "partida.json" };

    [ThreadStatic]
    internal static Action<int>? AppliedHook;

    private sealed record Payload(string? Career, string? Upgrades, string Challenges, string? Flight = null);
    private sealed record Journal(int Version, string Payload, string Sha256);

    internal static T Run<T>(string path, Func<T> operation)
    {
        if (!Members.Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase))
            return operation();
        return WithGate(DirectoryOf(path), () =>
        {
            RecoverCore(DirectoryOf(path));
            return operation();
        });
    }

    /// <summary>Completa una transacción pendiente antes de consultar archivos del perfil.</summary>
    public static bool Recover(string directory)
    {
        string root = Path.GetFullPath(directory);
        return WithGate(root, () => RecoverCore(root));
    }

    public static void Save(string directory, CareerState career, ChallengeProgress challenges)
    {
        ArgumentNullException.ThrowIfNull(career);
        ArgumentNullException.ThrowIfNull(challenges);
        string root = Path.GetFullPath(directory);
        WithGate(root, () =>
        {
            RecoverCore(root);
            Commit(root, new Payload(career.ToJson(), CareerUpgrades.ToJson(career), challenges.ToJson()));
            return true;
        });
    }

    // Comparte el diario y cerrojo con las compras, que también escriben desafíos.
    internal static void SaveFlight(string path, string flight, ChallengeProgress challenges)
    {
        ArgumentNullException.ThrowIfNull(challenges);
        if (!string.Equals(Path.GetFileName(path), Members[3], StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("La transacción de vuelo requiere partida.json.", nameof(path));

        string root = DirectoryOf(path);
        WithGate(root, () =>
        {
            RecoverCore(root);
            Commit(root, new Payload(null, null, challenges.ToJson(), flight));
            return true;
        });
    }

    private static void Commit(string root, Payload payload)
    {
        Validate(payload);
        string body = JsonSerializer.Serialize(payload, JournalOptions);
        string envelope = JsonSerializer.Serialize(new Journal(Version, body, Hash(body)), JournalOptions);
        string journalPath = Path.Combine(root, JournalName);
        // El diario completo se confirma antes de tocar los miembros.
        PlayerFile.WriteCore(journalPath, envelope, MaxJournalBytes);
        Apply(root, payload, recovering: false);
        File.Delete(journalPath);
    }

    private static string DirectoryOf(string path) => Path.GetDirectoryName(Path.GetFullPath(path))!;

    private static T WithGate<T>(string root, Func<T> action)
    {
        using var gate = new Mutex(false, PlayerFile.WriteLockName(Path.Combine(root, JournalName)));
        bool acquired;
        try { acquired = gate.WaitOne(TimeSpan.FromSeconds(30)); }
        catch (AbandonedMutexException) { acquired = true; }
        if (!acquired) throw new IOException("Otra instancia no terminó de guardar el progreso.");
        try { return action(); }
        finally { gate.ReleaseMutex(); }
    }

    private static bool RecoverCore(string root)
    {
        string path = Path.Combine(root, JournalName);
        if (Directory.Exists(path)) throw new IOException("El diario de progreso no es un archivo.");
        // No se recupera un diario anterior desde .bak: podría repetir una compra.
        string json;
        try { json = ReadLimited(path, MaxJournalBytes); }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }

        Payload payload;
        try
        {
            var journal = JsonSerializer.Deserialize<Journal>(json);
            if (journal is null || journal.Version is not (1 or Version) || journal.Payload is null
                || !string.Equals(journal.Sha256, Hash(journal.Payload), StringComparison.Ordinal))
                throw new IOException("El diario de progreso es incompatible o no supera la comprobación de integridad.");
            payload = JsonSerializer.Deserialize<Payload>(journal.Payload)
                ?? throw new IOException("El diario de progreso está vacío.");
            if (journal.Version == 1 && payload.Flight is not null)
                throw new IOException("Un diario de versión 1 no puede incluir un vuelo.");
            Validate(payload);
        }
        catch (Exception error) when (error is JsonException or CareerException or ChallengeException or FleetSaveException or SaveGameException or ArgumentException)
        {
            throw new IOException("No se puede recuperar el progreso pendiente; se conserva el diario.", error);
        }

        Apply(root, payload, recovering: true);
        File.Delete(path);
        return true;
    }

    private static void Validate(Payload payload)
    {
        if (payload.Challenges is null)
            throw new IOException("El diario de progreso está incompleto.");
        CheckSize(Members[2], payload.Challenges);
        _ = ChallengeProgress.FromJson(payload.Challenges);
        if (payload.Flight is not null)
        {
            if (payload.Career is not null || payload.Upgrades is not null)
                throw new IOException("El diario mezcla operaciones incompatibles.");
            CheckSize(Members[3], payload.Flight);
            _ = FleetSaveService.FromJson(payload.Flight);
            return;
        }
        if (payload.Career is null || payload.Upgrades is null)
            throw new IOException("El diario de compra está incompleto.");
        CheckSize(Members[0], payload.Career);
        CheckSize(Members[1], payload.Upgrades);
        var career = CareerState.FromJson(payload.Career);
        CareerUpgrades.FromJson(payload.Upgrades, career);
    }

    private static void Apply(string root, Payload payload, bool recovering)
    {
        var writes = payload.Flight is not null
            ? new[] { (Members[3], payload.Flight), (Members[2], payload.Challenges) }
            : new[] { (Members[0], payload.Career!), (Members[1], payload.Upgrades!), (Members[2], payload.Challenges) };
        AppliedHook?.Invoke(0);
        for (int i = 0; i < writes.Length; i++)
        {
            var (name, content) = writes[i];
            string target = Path.Combine(root, name);
            // La compra normal conserva la rotación histórica de los tres.
            // Repetir tras un cierre no rota otra vez un respaldo ya aplicado.
            string? existing = null;
            if (recovering)
            {
                try { existing = ReadLimited(target); }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
            }
            if (!recovering || !string.Equals(existing, content, StringComparison.Ordinal))
                PlayerFile.WriteCore(target, content);
            AppliedHook?.Invoke(i + 1);
        }
    }

    private static string ReadLimited(string path, long limit = PlayerFile.MaxFileBytes)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > limit)
            throw new PlayerFileTooLargeException(path, stream.Length, limit);
        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        return reader.ReadToEnd();
    }

    private static void CheckSize(string path, string content)
    {
        int bytes = Encoding.UTF8.GetByteCount(content);
        if (bytes > PlayerFile.MaxFileBytes)
            throw new PlayerFileTooLargeException(path, bytes, PlayerFile.MaxFileBytes);
    }

    private static string Hash(string content)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
}
