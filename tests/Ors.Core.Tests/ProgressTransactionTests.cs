using Ors.Core.Career;
using Ors.Core.Challenges;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

public sealed class ProgressTransactionTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"ors-progress-{Guid.NewGuid():N}");
    private string CareerPath => Path.Combine(_root, "carrera.json");
    private string UpgradePath => Path.Combine(_root, "mejoras.json");
    private string ChallengePath => Path.Combine(_root, "desafios.json");
    private string Journal => Path.Combine(_root, ProgressTransaction.JournalName);

    public ProgressTransactionTests() => Directory.CreateDirectory(_root);
    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static CareerState Career(double funds)
    {
        var career = CareerRules.NewCareer();
        career.Funds = funds;
        return career;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void InterrupcionTrasConfirmar_RecuperaLaMismaGeneracion(int stopAfter)
    {
        var old = Career(450);
        ProgressTransaction.Save(_root, old, new ChallengeProgress());
        var paths = new[] { CareerPath, UpgradePath, ChallengePath };
        var before = paths.Select(File.ReadAllBytes).ToArray();
        var next = Career(450);
        Assert.True(UpgradeRules.Buy(next, UpgradeTree.Find("upgrade_rcs")!));
        var challenge = ChallengeCatalog.Require("challenge_10km");
        var progress = new ChallengeProgress
        {
            Challenges = new()
            {
                new ChallengeProgress.Entry
                {
                    ChallengeId = challenge.Id,
                    CompletedSteps = challenge.Steps.Select(step => step.Id).ToList(),
                    Completed = true,
                },
            },
        };
        ProgressTransaction.AppliedHook = count =>
        {
            if (count == stopAfter) throw new IOException("Interrupción inyectada");
        };
        try
        {
            Assert.Throws<IOException>(() => ProgressTransaction.Save(_root, next, progress));
        }
        finally { ProgressTransaction.AppliedHook = null; }

        Assert.True(File.Exists(Journal));
        Assert.Equal(200d, CareerState.LoadFile(CareerPath, out _).Funds);
        Assert.False(File.Exists(Journal));
        Assert.Equal(CareerUpgrades.ToJson(next), File.ReadAllText(UpgradePath));
        Assert.Equal(progress.ToJson(), File.ReadAllText(ChallengePath));
        Assert.True(ChallengeProgress.LoadFile(ChallengePath, out _).IsCompleted(challenge.Id));
        for (int i = 0; i < paths.Length; i++)
            Assert.Equal(before[i], File.ReadAllBytes(paths[i] + PlayerFile.BackupSuffix));
    }

    [Fact]
    public void FalloAntesDeConfirmar_NoPublicaNingunCambio()
    {
        ProgressTransaction.Save(_root, Career(100), new ChallengeProgress());
        var paths = new[] { CareerPath, UpgradePath, ChallengePath };
        var before = paths.Select(File.ReadAllBytes).ToArray();
        PlayerFile.FlushCompletedHook = temp =>
        {
            if (temp == Journal + PlayerFile.TempSuffix) throw new IOException("Disco lleno");
        };
        try
        {
            Assert.Throws<IOException>(() => ProgressTransaction.Save(_root, Career(200), new ChallengeProgress()));
        }
        finally { PlayerFile.FlushCompletedHook = null; }
        Assert.False(File.Exists(Journal));
        for (int i = 0; i < paths.Length; i++) Assert.Equal(before[i], File.ReadAllBytes(paths[i]));
    }

    [Fact]
    public void DiarioCorrupto_NoPermiteLeerNiSobrescribirUnaGeneracionParcial()
    {
        ProgressTransaction.Save(_root, Career(100), new ChallengeProgress());
        File.WriteAllText(Journal, "{ corrupto");
        Assert.ThrowsAny<IOException>(() => CareerState.LoadFile(CareerPath, out _));
        Assert.ThrowsAny<IOException>(() => PlayerFile.Write(CareerPath, Career(200).ToJson()));
        Assert.Equal(100, CareerState.FromJson(File.ReadAllText(CareerPath)).Funds);
        Assert.Equal("{ corrupto", File.ReadAllText(Journal));
    }

    [Fact]
    public async Task DosComprasConcurrentes_PublicanUnaGeneracionCompleta()
    {
        var first = Career(100);
        var second = Career(200);
        await Task.WhenAll(Task.Run(() => ProgressTransaction.Save(_root, first, new ChallengeProgress())),
            Task.Run(() => ProgressTransaction.Save(_root, second, new ChallengeProgress())));
        double funds = CareerState.LoadFile(CareerPath, out _).Funds;
        Assert.Contains(funds, new[] { 100d, 200d });
        Assert.False(File.Exists(Journal));
        double previous = CareerState.FromJson(File.ReadAllText(CareerPath + PlayerFile.BackupSuffix)).Funds;
        Assert.Equal(300, funds + previous);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    public void VueloYDesafios_SeRecuperanJuntosTrasCadaInterrupcion(int stopAfter, bool fleet)
    {
        var world = Ors.Core.World.DefaultSolarSystem.Create();
        var earth = world.Require("Earth");
        Ors.Core.Physics.FlightSimulator Build(double time)
        {
            var sim = new Ors.Core.Physics.FlightSimulator(world, TestVessels.SingleStage(), earth,
                new Ors.Core.Orbital.OrbitalState(time, new Ors.Core.Numerics.Vec2d(earth.Radius + 100_000, 0),
                    new Ors.Core.Numerics.Vec2d(0, 1500)));
            sim.SetOrbit(100_000);
            sim.AdvancePhysics(1);
            return sim;
        }
        string path = Path.Combine(_root, "partida.json");
        var old = Build(0);
        SaveSlotService.Save(old, null, path, challenges: new ChallengeProgress());
        var previous = new[] { File.ReadAllBytes(path), File.ReadAllBytes(ChallengePath) };
        var current = Build(20);
        Ors.Core.Physics.VesselFleet? vessels = null;
        if (fleet)
        {
            vessels = new Ors.Core.Physics.VesselFleet(world);
            vessels.Adopt(current);
            vessels.Adopt(Build(20));
        }

        var challenge = ChallengeCatalog.Require("challenge_10km");
        var progress = new ChallengeProgress
        {
            Challenges = new()
            {
                new ChallengeProgress.Entry
                {
                    ChallengeId = challenge.Id,
                    CompletedSteps = challenge.Steps.Select(step => step.Id).ToList(),
                    Completed = true,
                },
            },
        };

        ProgressTransaction.AppliedHook = count =>
        {
            if (count == stopAfter) throw new IOException("Interrupción inyectada");
        };
        try
        {
            Assert.Throws<IOException>(() =>
                SaveSlotService.Save(current, vessels, path, challenges: progress));
        }
        finally { ProgressTransaction.AppliedHook = null; }

        Assert.True(File.Exists(Journal));
        Assert.True(PlayerFile.Exists(path));
        var loaded = FleetSaveService.LoadFile(path, world);
        Assert.Equal(fleet ? 2 : 1, loaded.Count);
        Assert.All(loaded, sim => Assert.Equal(current.Time, sim.Time, 6));
        Assert.True(ChallengeProgress.LoadFile(ChallengePath, out _).IsCompleted(challenge.Id));
        Assert.False(File.Exists(Journal));
        Assert.Equal(previous[0], File.ReadAllBytes(path + PlayerFile.BackupSuffix));
        Assert.Equal(previous[1], File.ReadAllBytes(ChallengePath + PlayerFile.BackupSuffix));
    }

    [Fact]
    public void PrimerGuardadoInterrumpido_ApareceTrasConsultarSuExistencia()
    {
        var world = Ors.Core.World.DefaultSolarSystem.Create();
        var earth = world.Require("Earth");
        var sim = new Ors.Core.Physics.FlightSimulator(world, TestVessels.SingleStage(), earth,
            new Ors.Core.Orbital.OrbitalState(0, new Ors.Core.Numerics.Vec2d(earth.Radius + 100_000, 0),
                Ors.Core.Numerics.Vec2d.Zero));
        sim.SetOrbit(100_000);
        string path = Path.Combine(_root, "partida.json");
        ProgressTransaction.AppliedHook = count => { if (count == 0) throw new IOException("Corte"); };
        try
        {
            Assert.Throws<IOException>(() => SaveSlotService.Save(sim, null, path, challenges: new ChallengeProgress()));
        }
        finally { ProgressTransaction.AppliedHook = null; }
        Assert.False(File.Exists(path));
        Assert.True(PlayerFile.Exists(path));
        Assert.Single(FleetSaveService.LoadFile(path, world));
        Assert.False(File.Exists(Journal));
    }

    [Fact]
    public void DiarioCompacto_ConservaContenidoExactoYReduceElTamano()
    {
        var world = Ors.Core.World.DefaultSolarSystem.Create();
        var body = world.Require("Earth");
        var fleet = new Ors.Core.Physics.VesselFleet(world);
        for (int i = 0; i < 10; i++)
        {
            var vessel = TestVessels.SingleStage();
            vessel.Name = $"Nave {i} \"Órbita\" <prueba> \\";
            var sim = fleet.Add(vessel, body, new Ors.Core.Orbital.OrbitalState(0,
                new Ors.Core.Numerics.Vec2d(body.Radius + 100_000, 0), Ors.Core.Numerics.Vec2d.Zero));
            sim.SetOrbit(100_000);
        }
        string path = Path.Combine(_root, "partida.json");
        var progress = new ChallengeProgress();
        string expected = SaveSlotService.CaptureJson(fleet.Active!, fleet, null, null);
        string previousBody = System.Text.Json.JsonSerializer.Serialize(new
        {
            Career = (string?)null, Upgrades = (string?)null, Challenges = progress.ToJson(), Flight = expected
        });
        string previousJournal = System.Text.Json.JsonSerializer.Serialize(new
        {
            Version = 2, Payload = previousBody,
            Sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(previousBody)))
        });
        ProgressTransaction.AppliedHook = count => { if (count == 0) throw new IOException("Corte"); };
        try
        {
            Assert.Throws<IOException>(() => SaveSlotService.Save(fleet.Active!, fleet, path, challenges: progress));
        }
        finally { ProgressTransaction.AppliedHook = null; }
        string journal = File.ReadAllText(Journal);
        int currentBytes = System.Text.Encoding.UTF8.GetByteCount(journal);
        int previousBytes = System.Text.Encoding.UTF8.GetByteCount(previousJournal);
        // Se exige una reducción real; el porcentaje depende del contenido.
        Assert.True(currentBytes < previousBytes, $"Diario actual={currentBytes}, anterior={previousBytes}");
        using var parsed = System.Text.Json.JsonDocument.Parse(journal);
        Assert.Equal(2, parsed.RootElement.GetProperty("Version").GetInt32());
        string payload = parsed.RootElement.GetProperty("Payload").GetString()!;
        using var decoded = System.Text.Json.JsonDocument.Parse(payload);
        Assert.Equal(expected, decoded.RootElement.GetProperty("Flight").GetString());
        Assert.True(ProgressTransaction.Recover(_root));
        Assert.Equal(expected, File.ReadAllText(path));
        Assert.Equal(10, FleetSaveService.LoadFile(path, world).Count);
    }

    [Fact]
    public void DiarioV1_SeRecuperaSinPerderCompatibilidad()
    {
        var career = Career(4321);
        string body = System.Text.Json.JsonSerializer.Serialize(new
        {
            Career = career.ToJson(),
            Upgrades = CareerUpgrades.ToJson(career),
            Challenges = new ChallengeProgress().ToJson(),
        });
        string sha = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(body)));
        File.WriteAllText(Journal, System.Text.Json.JsonSerializer.Serialize(new
        {
            Version = 1, Payload = body, Sha256 = sha,
        }));
        Assert.True(ProgressTransaction.Recover(_root));
        Assert.Equal(4321d, CareerState.LoadFile(CareerPath, out _).Funds);
        Assert.False(File.Exists(Journal));
    }
}
