using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Persistence;
using Ors.Core.Settings;

const double oldFunds = 2200;
const double newFunds = 3821;
const string career = "carrera.json";
const string upgrades = "mejoras.json";
const string challenges = "desafios.json";

if (args.Length != 0 && args[0].StartsWith("future-", StringComparison.Ordinal))
{
    FutureBackupProbe.Run(args);
    return;
}

if (args.Length != 0)
{
    if (args.Length != 2)
        throw new ArgumentException("Expected mode and an isolated profile.");
    string profile = Path.GetFullPath(args[1]);
    string sandbox = Path.GetFullPath(Path.GetTempPath());
    // Only profiles our parent created in the current temp directory.
    string rel = Path.GetRelativePath(sandbox, profile);
    Need(rel.Split(Path.DirectorySeparatorChar) is [string tempRoot, "corte" or "control"]
        && tempRoot.StartsWith("ors-c21-", StringComparison.Ordinal), "Perfil de prueba no aislado.");
    switch (args[0])
    {
        case "writer": WriteBatch(profile); return;
        case "reader": Console.WriteLine(JsonSerializer.Serialize(Read(profile))); return;
        default: throw new ArgumentException("Unknown mode.");
    }
}

if (!OperatingSystem.IsWindows())
    throw new PlatformNotSupportedException("C21 comparison is scoped to Windows/NTFS.");
DirectoryInfo scratch = Directory.CreateTempSubdirectory("ors-c21-");
try
{
    ProbeFuture(scratch.FullName, "ajustes.json",
        """{"Version":99,"FutureOnly":{"sentinel":"ors-c21-settings-v99"}}""",
        (path, step) => GameSettingsStore.Save(new GameSettings { MasterVolume = .25 + step * .1 }, path),
        path =>
        {
            var settings = GameSettingsStore.Load(path, out bool fallback);
            Need(!fallback && settings.MasterVolume == GameSettings.Default.MasterVolume,
                "El fixture futuro de ajustes no debe aceptarse como respaldo.");
        });

    ProbeFuture(scratch.FullName, "carrera-futura.json",
        """{"Version":99,"Funds":9500,"UnlockedParts":[],"CompletedMissions":8}""",
        (path, step) => NewCareer(3000 + step).SaveFile(path),
        path =>
        {
            try
            {
                _ = CareerState.LoadFile(path, out _);
                throw new InvalidOperationException("El fixture de carrera futura fue leído.");
            }
            catch (CareerException)
            {
                // La puerta informa el primer error (vivo roto) si tampoco valida el .bak.
            }
        });

    foreach (string label in new[] { "corte", "control" })
    {
        string profile = Directory.CreateDirectory(Path.Combine(scratch.FullName, label)).FullName;
        Seed(profile);
        using var writer = Child("writer", profile);
        try
        {
            WaitForBoundary(writer, Path.Combine(profile, "ready"));
            if (label == "corte")
                writer.Kill(entireProcessTree: true);
            else
                File.WriteAllText(Path.Combine(profile, "continue"), "authorized by test harness");

            Need(writer.WaitForExit(30_000), "El escritor no cerró en plazo.");
            Need(label == "corte" ? writer.ExitCode != 0 : writer.ExitCode == 0,
                $"Salida inesperada del escritor ({label}): {writer.ExitCode} {writer.StandardError.ReadToEnd()}");
            using var reader = Child("reader", profile);
            Need(reader.WaitForExit(30_000), "El lector independiente no cerró en plazo.");
            Need(reader.ExitCode == 0, "Falló el lector independiente: " + reader.StandardError.ReadToEnd());
            string json = reader.StandardOutput.ReadToEnd();
            Snapshot snapshot = JsonSerializer.Deserialize<Snapshot>(json)
                ?? throw new InvalidDataException("El lector no devolvió estado.");
            bool mixed = snapshot.Funds == newFunds && snapshot.Upgrade && snapshot.ChallengeSteps == 0;
            bool allNew = snapshot.Funds == newFunds && snapshot.Upgrade && snapshot.ChallengeSteps == 1;
            bool allOld = snapshot.Funds == oldFunds && !snapshot.Upgrade && snapshot.ChallengeSteps == 0;
            Need(label == "control" ? allNew : mixed || allOld || allNew,
                $"Estado incoherente fuera de las generaciones esperadas: {json}");
            Console.WriteLine($"C21 740 mode={label} writerPid={writer.Id} readerPid={reader.Id} writerExit={writer.ExitCode} mixed={mixed} allOld={allOld} allNew={allNew} {json.Trim()}");
        }
        finally
        {
            if (!writer.HasExited)
            {
                writer.Kill(entireProcessTree: true);
                writer.WaitForExit();
            }
        }
    }
}
finally
{
    scratch.Delete(recursive: true);
}

static void ProbeFuture(string profile, string file, string future, Action<string, int> save, Action<string> readRejected)
{
    string path = Path.Combine(profile, file);
    save(path, 0);
    // Simulate an older game reopening a damaged live file with a backup deposited
    // by a newer writer. Never load or write any actual player profile.
    string backup = path + PlayerFile.BackupSuffix;
    File.WriteAllText(backup, future);
    string futureHash = Digest(backup);
    File.WriteAllText(path, "{ deliberately invalid live fixture");
    readRejected(path);
    string[] initial = Copies(profile, file, futureHash);
    save(path, 1);
    string[] first = Copies(profile, file, futureHash);
    save(path, 2);
    string[] second = Copies(profile, file, futureHash);
    Need(initial.Length == 1 && initial[0] == file + PlayerFile.BackupSuffix,
        "El hash futuro inicial no está sólo en el respaldo preparado.");
    Console.WriteLine($"C21 739 file={file} sha256={futureHash} rejected=True first={first.Length > 0} second={second.Length > 0} firstCopies={string.Join(',', first)} secondCopies={string.Join(',', second)}");
}

static string[] Copies(string profile, string filename, string hash)
    => Directory.EnumerateFiles(profile)
        .Where(file => Path.GetFileName(file).StartsWith(filename, StringComparison.Ordinal)
          && Digest(file) == hash).Select(file => Path.GetFileName(file)!).Order().ToArray();

static string Digest(string path)
{
    using var stream = File.OpenRead(path);
    return Convert.ToHexString(SHA256.HashData(stream));
}

static void Seed(string profile)
{
    CareerState state = NewCareer(oldFunds);
    PlayerFile.Write(Path.Combine(profile, career), state.ToJson());
    PlayerFile.Write(Path.Combine(profile, upgrades), CareerUpgrades.ToJson(state));
    PlayerFile.Write(Path.Combine(profile, challenges), new ChallengeProgress().ToJson());
}

static void WriteBatch(string profile)
{
    CareerUpgrade upgrade = UpgradeTree.All.First(x => x.Requires is null);
    CareerState state = NewCareer(newFunds + upgrade.Cost);
    Need(UpgradeRules.Buy(state, upgrade) && state.Funds == newFunds, "La compra de control no se completó.");
    PlayerFile.Write(Path.Combine(profile, career), state.ToJson());
    PlayerFile.Write(Path.Combine(profile, upgrades), CareerUpgrades.ToJson(state));
    File.WriteAllText(Path.Combine(profile, "ready"), "both writes returned successfully");
    string next = Path.Combine(profile, "continue");
    var watch = Stopwatch.StartNew();
    while (!File.Exists(next))
    {
        Need(watch.ElapsedMilliseconds < 25_000, "No se recibió permiso de continuar el arnés.");
        Thread.Sleep(10);
    }
    ChallengeProgress seen = FirstStep();
    PlayerFile.Write(Path.Combine(profile, challenges), seen.ToJson());
}

static Snapshot Read(string profile)
{
    CareerState state = CareerState.LoadFile(Path.Combine(profile, career), out bool careerBackup);
    CareerUpgrades.LoadFile(Path.Combine(profile, upgrades), state, out bool upgradesBackup);
    ChallengeProgress progress = ChallengeProgress.LoadFile(Path.Combine(profile, challenges), out bool challengeBackup);
    Need(!careerBackup && !upgradesBackup && !challengeBackup, "El lector usó un respaldo inesperado.");
    return new Snapshot(state.Funds, CareerUpgrades.Ids(state).Contains(RootUpgrade()),
        progress.CompletedSteps(ChallengeCatalog.Ids[0]));
}

static CareerState NewCareer(double funds)
{
    var value = CareerRules.NewCareer();
    value.Funds = funds;
    return value;
}

static string RootUpgrade() => UpgradeTree.All.First(x => x.Requires is null).Id;

static ChallengeProgress FirstStep()
{
    Challenge challenge = ChallengeCatalog.Require(ChallengeCatalog.Ids[0]);
    return ChallengeProgress.FromJson(JsonSerializer.Serialize(new
    {
        Version = ChallengeProgress.CurrentVersion,
        Challenges = new[]
        {
            new
            {
                ChallengeId = challenge.Id,
                CompletedSteps = new[] { challenge.Steps[0].Id },
                Completed = challenge.Steps.Count == 1,
                Failed = false,
            },
        },
    }));
}

static Process Child(string mode, string profile)
{
    var info = new ProcessStartInfo("dotnet")
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
    };
    info.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
    info.ArgumentList.Add(mode);
    info.ArgumentList.Add(profile);
    return Process.Start(info) ?? throw new InvalidOperationException("No arrancó proceso hijo.");
}

static void WaitForBoundary(Process child, string marker)
{
    var watch = Stopwatch.StartNew();
    while (!File.Exists(marker))
    {
        Need(!child.HasExited, "El escritor terminó antes del corte.");
        Need(watch.ElapsedMilliseconds < 15_000, "No apareció la frontera entre archivos.");
        Thread.Sleep(10);
    }
}

static void Need(bool condition, string reason)
{
    if (!condition)
        throw new InvalidOperationException(reason);
}

sealed record Snapshot(double Funds, bool Upgrade, int ChallengeSteps);
