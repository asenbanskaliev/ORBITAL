using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Ors.Core.Career;
using Ors.Core.Persistence;
using Ors.Core.Settings;

internal static class FutureBackupProbe
{
    private const string Settings = "ajustes.json";
    private const string Career = "carrera-futura.json";
    private const string Prefix = "ors-c21-739-";
    private const string Backup = ".bak";
    private const string Future = Backup + ".future-";
    private static readonly string[] Names = [Settings, Career];

    internal static void Run(string[] args)
    {
        if (args is ["future-test"])
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            string root = Directory.CreateTempSubdirectory(Prefix).FullName;
            try
            {
                AcrossProcesses(root);
                Concurrent(root);
                ControlsAndFailure(root);
            }
            finally
            {
                Directory.Delete(root, recursive: true);
            }
            return;
        }

        Check(args is ["future-first" or "future-second" or "future-race", _], "Comando hijo inesperado.");
        string profile = Path.GetFullPath(args[1]);
        string segment = Path.GetRelativePath(Path.GetTempPath(), profile);
        Check(segment.Split(Path.DirectorySeparatorChar) is [string rootName, "sequential" or "race"]
            && rootName.StartsWith(Prefix, StringComparison.Ordinal)
            && (File.GetAttributes(profile) & FileAttributes.ReparsePoint) == 0,
            "Perfil hijo no aislado.");

        if (args[0] == "future-race")
        {
            File.WriteAllText(Path.Combine(profile, $"ready-{Environment.ProcessId}"), "");
            Check(SpinWait.SpinUntil(() => File.Exists(Path.Combine(profile, "go")), TimeSpan.FromSeconds(15)),
                "No se alcanzó la barrera de escritores.");
        }

        foreach (string name in Names)
        {
            string path = Path.Combine(profile, name);
            if (args[0] == "future-first")
            {
                Check(ReadValue(path) == SeedValue(name), "No leyó la generación inicial.");
                File.WriteAllText(path, "{ cannot load live fixture");
                CheckReadRejected(path);
            }

            Save(path, args[0] == "future-first" ? 1 : 2);
        }

        Console.WriteLine($"C21739TST CHILD mode={args[0]} pid={Environment.ProcessId}");
    }

    private static void AcrossProcesses(string root)
    {
        string profile = Create(root, "sequential");
        Seed(profile);
        using var a = Child("future-first", profile);
        Finish(a);
        foreach (string name in Names)
        {
            string path = Path.Combine(profile, name);
            Check(File.ReadAllBytes(path + Backup).SequenceEqual(Fixture(name)) && Archives(path).Length == 0,
                $"Primera escritura movió indebidamente el respaldo de {name}.");
            Check(ReadValue(path) == SavedValue(name, 1), $"Primera escritura de {name} ilegible.");
        }

        using var b = Child("future-second", profile);
        Finish(b);
        Check(a.Id != b.Id, "Se requieren dos instancias.");
        foreach (string name in Names)
        {
            string path = Path.Combine(profile, name);
            CheckArchive(path, Fixture(name), 1);
            Check(ReadValue(path) == SavedValue(name, 2), $"Segunda escritura de {name} ilegible.");
            Check(ReadPastGeneration(path) == SavedValue(name, 1), $"Rotación ordinaria perdida en {name}.");
        }

        foreach (string name in Names)
        {
            string path = Path.Combine(profile, name);
            File.WriteAllBytes(path + Backup, Fixture(name));
            Save(path, 3);
            CheckArchive(path, Fixture(name), 1);

            byte[] different = [.. Encoding.UTF8.GetPreamble(), .. Fixture(name), (byte)'\n'];
            File.WriteAllBytes(path + Backup, different);
            Save(path, 4);
            CheckArchive(path, different, 2);
            CheckArchive(path, Fixture(name), 2);

            // Aísla la lectura: un vivo corrupto sin .bak no debe encontrar la copia opaca.
            File.Delete(path + Backup);
            File.WriteAllText(path, "{ bad live");
            CheckReadRejected(path);
            Console.WriteLine($"C21739TST TWO_PROCESS DEDUPE OK file={name} a={a.Id} b={b.Id} sha256={Hash(Fixture(name))}");
        }
    }

    private static void Concurrent(string root)
    {
        string profile = Create(root, "race");
        Seed(profile);
        using var a = Child("future-race", profile);
        using var b = Child("future-race", profile);
        try
        {
            Check(SpinWait.SpinUntil(() => File.Exists(Path.Combine(profile, $"ready-{a.Id}"))
                && File.Exists(Path.Combine(profile, $"ready-{b.Id}")), TimeSpan.FromSeconds(15)),
                "No arrancaron ambos escritores.");
            File.WriteAllText(Path.Combine(profile, "go"), "");
            Finish(a);
            Finish(b);
            foreach (string name in Names)
            {
                string path = Path.Combine(profile, name);
                CheckArchive(path, Fixture(name), 1);
                Check(ReadValue(path) == SavedValue(name, 2), "El escritor concurrente no publicó el vivo.");
            }
            Console.WriteLine($"C21739TST RACE OK a={a.Id} b={b.Id}");
        }
        finally
        {
            Kill(a);
            Kill(b);
        }
    }

    private static void ControlsAndFailure(string root)
    {
        foreach (string name in Names)
        {
            string path = Path.Combine(Create(root, "controls-" + name), name);
            Save(path, 0);
            byte[] initial = File.ReadAllBytes(path);
            File.WriteAllBytes(path + Backup, initial);
            File.WriteAllText(path, "{ bad live");
            Check(ReadValue(path) == SeedValue(name), "Dejó de recuperar un respaldo válido.");
            Save(path, 1);
            foreach (byte[] unknown in new byte[][] {
                Encoding.UTF8.GetBytes("{ corrupt"), Encoding.UTF8.GetBytes("""{"Version":99,"Version":1}"""),
                Encoding.UTF8.GetBytes("""{"Version":"99"}"""), new byte[PlayerFile.MaxFileBytes + 1] })
            {
                File.WriteAllBytes(path + Backup, unknown);
                Save(path, 1);
                Check(Archives(path).Length == 0, "Se archivó un respaldo sin futura versión confirmada.");
            }

            File.WriteAllBytes(path + Backup, Fixture(name));
            byte[] oldLive = File.ReadAllBytes(path);
            string blocked = ArchiveName(path, Fixture(name));
            File.WriteAllText(blocked, "colisión deliberada; no reemplazar");
            try
            {
                Save(path, 2);
                throw new InvalidOperationException("La colisión debía impedir guardar.");
            }
            catch (IOException)
            {
                Check(File.ReadAllBytes(path).SequenceEqual(oldLive), "El vivo cambió tras fallo de preservación.");
                Check(File.ReadAllBytes(path + Backup).SequenceEqual(Fixture(name)), "Se perdió el único original.");
                Check(File.ReadAllText(blocked) == "colisión deliberada; no reemplazar", "El archivo existente fue pisado.");
                Check(!Directory.EnumerateFiles(Path.GetDirectoryName(path)!, "*.tmp").Any(), "Quedó un temporal abandonado.");
            }

            File.Delete(blocked);
            Save(path, 2);
            CheckArchive(path, Fixture(name), 1);
            Console.WriteLine($"C21739TST CONTROLS FAIL_CLOSED OK file={name}");
        }
    }

    private static string Create(string root, string profile)
        => Directory.CreateDirectory(Path.Combine(root, profile)).FullName;

    private static void Seed(string profile)
    {
        foreach (string name in Names)
        {
            string path = Path.Combine(profile, name);
            Save(path, 0);
            File.WriteAllBytes(path + Backup, Fixture(name));
        }
    }

    private static void Save(string path, int step)
    {
        string name = Path.GetFileName(path);
        if (name == Settings)
            GameSettingsStore.Save(new GameSettings { MasterVolume = SavedValue(name, step) }, path);
        else
            new CareerState { Funds = SavedValue(name, step) }.SaveFile(path);
    }

    private static double SeedValue(string name) => SavedValue(name, 0);
    private static double SavedValue(string name, int step)
        => name == Settings ? (step + 1) / 8d : 3000 + step;
    private static double ReadValue(string path) => Path.GetFileName(path) == Settings
        ? GameSettingsStore.Load(path).MasterVolume
        : CareerState.LoadFile(path, out _).Funds;

    private static double ReadPastGeneration(string path)
        => Path.GetFileName(path) == Settings
            ? GameSettingsStore.FromJson(File.ReadAllText(path + Backup)).MasterVolume
            : CareerState.FromJson(File.ReadAllText(path + Backup)).Funds;

    private static void CheckReadRejected(string path)
    {
        if (Path.GetFileName(path) == Settings)
        {
            var value = GameSettingsStore.Load(path, out bool recovered);
            Check(!recovered && value.MasterVolume == GameSettings.Default.MasterVolume,
                "El lector de ajustes aceptó el respaldo opaco.");
            return;
        }

        try
        {
            _ = CareerState.LoadFile(path, out _);
            throw new InvalidOperationException("El lector de carrera aceptó el respaldo opaco.");
        }
        catch (CareerException) { }
    }

    private static byte[] Fixture(string name) => Encoding.UTF8.GetBytes(name == Settings
        ? """{"Version":99,"FutureOnly":{"sentinel":"ors-c21-settings-v99"}}"""
        : """{"Version":99,"Funds":9500,"UnlockedParts":[],"CompletedMissions":8}""");

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static string ArchiveName(string path, byte[] bytes) => path + Future + Hash(bytes);
    private static string[] Archives(string path)
        => Directory.GetFiles(Path.GetDirectoryName(path)!, Path.GetFileName(path) + Future + "*");
    private static void CheckArchive(string path, byte[] original, int total)
    {
        string[] paths = Archives(path);
        Check(paths.Length == total && paths.Contains(ArchiveName(path, original))
            && File.ReadAllBytes(ArchiveName(path, original)).SequenceEqual(original),
            $"Inventario, SHA o bytes difieren en {path} (esperados {total}, encontrados {paths.Length}).");
    }

    private static Process Child(string mode, string profile)
    {
        var info = new ProcessStartInfo("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        info.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        info.ArgumentList.Add(mode);
        info.ArgumentList.Add(profile);
        return Process.Start(info) ?? throw new InvalidOperationException("No arrancó el hijo.");
    }

    private static void Finish(Process child)
    {
        if (!child.WaitForExit(30_000))
        {
            Kill(child);
            throw new TimeoutException("El hijo de la prueba no terminó.");
        }

        string output = child.StandardOutput.ReadToEnd();
        string errors = child.StandardError.ReadToEnd();
        Check(child.ExitCode == 0 && output.Contains("C21739TST CHILD", StringComparison.Ordinal),
            $"Falló hijo: {child.ExitCode} {errors} {output}");
        Console.Write(output);
    }

    private static void Kill(Process child)
    {
        if (child.HasExited)
            return;
        child.Kill(entireProcessTree: true);
        child.WaitForExit();
    }

    private static void Check(bool success, string reason)
    {
        if (!success)
            throw new InvalidOperationException(reason);
    }
}
