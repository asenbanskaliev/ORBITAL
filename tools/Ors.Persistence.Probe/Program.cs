using System.Diagnostics;
using System.Reflection;
using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;

const string ready = "PUNTO_DE_CORTE";

if (args.Length == 4 && args[0] == "--child")
{
    string directory = args[1];
    string kind = args[2];
    int cut = int.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture);
    void Stop()
    {
        Console.WriteLine(ready);
        Console.Out.Flush();
        Thread.Sleep(Timeout.Infinite);
    }

    PlayerFile.FlushCompletedHook = temp =>
    {
        if (cut == -1 && temp == Path.Combine(directory,
                ProgressTransaction.JournalName + PlayerFile.TempSuffix))
            Stop();
    };
    ProgressTransaction.AppliedHook = count => { if (count == cut) Stop(); };
    Write(directory, kind, next: true);
    throw new InvalidOperationException("No se alcanzó el punto de corte.");
}

if (args.Length == 1 && args[0] == "--benchmark") { Benchmark(); return; }

if (args.Length != 0) throw new ArgumentException("La campaña no recibe rutas externas.");
string root = Path.Combine(Path.GetTempPath(), $"ors-crash-probe-{Guid.NewGuid():N}");
Directory.CreateDirectory(root);
try
{
    // Cada caso usa un perfil nuevo y sólo archivos generados por la sonda.
    foreach (var (kind, last) in new[] { ("purchase", 3), ("flight", 2) })
    {
        for (int cut = -1; cut <= last; cut++)
        {
            string directory = Path.Combine(root, $"{kind}-{cut}");
            Directory.CreateDirectory(directory);
            Write(directory, kind, next: false);
            var members = Members(kind);
            var previous = members.Select(name => File.ReadAllBytes(Path.Combine(directory, name))).ToArray();

            await TerminateAt(directory, kind, cut);
            bool committed = cut >= 0;
            Require(ProgressTransaction.Recover(directory) == committed, "Confirmación inesperada");
            Verify(directory, kind, committed);
            Require(!ProgressTransaction.Recover(directory), "La recuperación no es idempotente");
            Require(!File.Exists(Path.Combine(directory, ProgressTransaction.JournalName)), "Diario pendiente");

            for (int i = 0; i < members.Length; i++)
            {
                string path = Path.Combine(directory, members[i]);
                string preserved = committed ? path + PlayerFile.BackupSuffix : path;
                Require(File.ReadAllBytes(preserved).SequenceEqual(previous[i]),
                    $"Se perdieron bytes anteriores de {members[i]}");
            }
            Console.WriteLine($"CORTE_REAL OK operacion={kind} punto={cut} confirmada={committed}");
        }
    }

    string first = Path.Combine(root, "first");
    Directory.CreateDirectory(first);
    await TerminateAt(first, "flight", 0);
    Require(!File.Exists(Path.Combine(first, "partida.json")), "Se escribió antes del punto de corte");
    Require(PlayerFile.Exists(Path.Combine(first, "partida.json")), "No se recuperó la primera partida");
    Verify(first, "flight", true);
    Console.WriteLine("CORTE_REAL OK operacion=primera-partida punto=0 confirmada=True");
    Console.WriteLine("PERSISTENCIA_CORTES OK casos=10 proceso_terminado=True");
}
finally
{
    Directory.Delete(root, recursive: true);
}

async Task TerminateAt(string directory, string kind, int cut)
{
    var info = new ProcessStartInfo("dotnet")
    {
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = false,
        CreateNoWindow = true,
    };
    foreach (string value in new[] { Assembly.GetExecutingAssembly().Location, "--child",
        directory, kind, cut.ToString(System.Globalization.CultureInfo.InvariantCulture) })
        info.ArgumentList.Add(value);
    using var child = Process.Start(info) ?? throw new IOException("No se inició el proceso de prueba.");
    try
    {
        string? line = await child.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(30));
        Require(line == ready && !child.HasExited, "El proceso no llegó al punto de corte.");
        child.Kill(entireProcessTree: true);
        await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
        Require(child.ExitCode != 0, "El proceso terminó normalmente.");
    }
    finally
    {
        if (!child.HasExited)
        {
            child.Kill(entireProcessTree: true);
            await child.WaitForExitAsync();
        }
    }
}

static string[] Members(string kind) => kind == "purchase"
    ? new[] { "carrera.json", "mejoras.json", "desafios.json" }
    : new[] { "partida.json", "desafios.json" };

static ChallengeProgress Challenges(bool next)
{
    var progress = new ChallengeProgress();
    if (next)
    {
        var challenge = ChallengeCatalog.Require("challenge_10km");
        progress.Challenges.Add(new ChallengeProgress.Entry
        {
            ChallengeId = challenge.Id,
            CompletedSteps = challenge.Steps.Select(step => step.Id).ToList(),
            Completed = true,
        });
    }
    return progress;
}

static void Write(string directory, string kind, bool next)
{
    if (kind == "purchase")
    {
        var career = CareerRules.NewCareer();
        career.Funds = 450;
        if (next) Require(UpgradeRules.Buy(career, UpgradeTree.Find("upgrade_rcs")!), "Compra de prueba rechazada.");
        ProgressTransaction.Save(directory, career, Challenges(next));
        return;
    }
    var world = DefaultSolarSystem.Create();
    var earth = world.Require("Earth");
    FlightSimulator Create(string name)
    {
        var vessel = new Vessel(name);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        var sim = new FlightSimulator(world, vessel, earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), Vec2d.Zero));
        sim.SetOrbit(100_000);
        return sim;
    }
    var active = Create(next ? "Nueva" : "Anterior");
    var fleet = new VesselFleet(world);
    fleet.Adopt(active);
    if (next) fleet.Adopt(Create("Segunda"));
    SaveSlotService.Save(active, fleet, Path.Combine(directory, "partida.json"), challenges: Challenges(next));
}

static void Verify(string directory, string kind, bool next)
{
    if (kind == "purchase")
    {
        var career = CareerState.LoadFile(Path.Combine(directory, "carrera.json"), out _);
        CareerUpgrades.LoadFile(Path.Combine(directory, "mejoras.json"), career, out _);
        Require(career.Funds == (next ? 200 : 450), "Saldo mezclado.");
        Require(CareerUpgrades.IsPurchased(career, "upgrade_rcs") == next, "Mejora mezclada.");
    }
    else
    {
        var fleet = FleetSaveService.LoadFile(Path.Combine(directory, "partida.json"), DefaultSolarSystem.Create());
        Require(fleet.Count == (next ? 2 : 1), "Cantidad de naves mezclada.");
        Require(fleet[0].Vessel.Name == (next ? "Nueva" : "Anterior"), "Nave mezclada.");
    }
    var progress = ChallengeProgress.LoadFile(Path.Combine(directory, "desafios.json"), out _);
    Require(progress.IsCompleted("challenge_10km") == next, "Desafíos mezclados.");
}

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static void Benchmark()
{
    const int count = 25, tanks = 20, repetitions = 12;
    string directory = Path.Combine(Path.GetTempPath(), $"ors-save-bench-{Guid.NewGuid():N}");
    Directory.CreateDirectory(directory);
    try
    {
        var world = DefaultSolarSystem.Create();
        var earth = world.Require("Earth");
        var fleet = new VesselFleet(world);
        FlightSimulator? active = null;
        for (int i = 0; i < count; i++)
        {
            var vessel = new Vessel($"Nave {i}");
            vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
            for (int j = 0; j < tanks; j++)
                vessel.AddPart(PartCatalog.Require("tank_1x2"), 0, 3 + j * 2);
            var sim = new FlightSimulator(world, vessel, earth,
                new OrbitalState(0, new Vec2d(earth.Radius + 100_000 + i * 5000, 0), Vec2d.Zero));
            sim.SetOrbit(100_000 + i * 5000);
            fleet.Adopt(sim);
            active ??= sim;
        }
        string path = Path.Combine(directory, "partida.json");
        string slots = Path.Combine(directory, "slots");
        var progress = new ChallengeProgress();
        var samples = new List<double>[4] { new(), new(), new(), new() };
        for (int i = -1; i < repetitions; i++)
        {
            var watch = Stopwatch.StartNew();
            SaveSlotService.Save(active!, fleet, path, challenges: progress);
            Record(0);
            watch.Restart();
            var restored = FleetSaveService.LoadFile(path, world);
            Record(1);
            Require(restored.Count == count, "Flota incompleta");
            watch.Restart();
            var summary = FlightArchiveStore.SaveAutomatic(slots, active!, fleet);
            Record(2);
            watch.Restart();
            var archive = FlightArchiveStore.Open(slots, summary.Id);
            var loaded = FleetSaveService.Restore(FleetSaveService.FromJson(archive.FlightJson), world);
            Record(3);
            Require(loaded.Count == count && summary.VesselCount == count, "Ranura incompleta");
            Require(loaded.Select(v => v.Vessel.Name).SequenceEqual(restored.Select(v => v.Vessel.Name)), "Identidad perdida");
            Require(restored.All(v => v.Vessel.Parts.Count == tanks + 1)
                && loaded.All(v => v.Vessel.Parts.Count == tanks + 1), "Piezas perdidas");
            void Record(int index) { watch.Stop(); if (i >= 0) samples[index].Add(watch.Elapsed.TotalMilliseconds); }
        }
        string[] labels = { "guardar", "cargar", "autoguardar", "abrir_ranura" };
        for (int i = 0; i < labels.Length; i++)
        {
            double[] sorted = samples[i].Order().ToArray();
            Console.WriteLine(FormattableString.Invariant($"RENDIMIENTO {labels[i]} p50_ms={sorted[sorted.Length/2]:F2} p95_ms={sorted[(int)Math.Ceiling(sorted.Length*.95)-1]:F2}"));
        }
        Console.WriteLine($"PERSISTENCIA_RENDIMIENTO OK naves={count} piezas={count*(tanks+1)} muestras={repetitions} partida_bytes={new FileInfo(path).Length} ranura_bytes={new FileInfo(Path.Combine(slots, $"{Guid.Empty:N}.json")).Length}");
    }
    finally { Directory.Delete(directory, recursive: true); }
}
