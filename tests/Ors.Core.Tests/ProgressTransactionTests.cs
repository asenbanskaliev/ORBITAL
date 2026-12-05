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
        var old = Career(100);
        ProgressTransaction.Save(_root, old, new ChallengeProgress());
        byte[] before = File.ReadAllBytes(CareerPath);
        var next = Career(200);
        ProgressTransaction.AppliedHook = count =>
        {
            if (count == stopAfter) throw new IOException("Interrupción inyectada");
        };
        try
        {
            Assert.Throws<IOException>(() => ProgressTransaction.Save(_root, next, new ChallengeProgress()));
        }
        finally { ProgressTransaction.AppliedHook = null; }

        Assert.True(File.Exists(Journal));
        Assert.Equal(200, CareerState.LoadFile(CareerPath, out _).Funds);
        Assert.False(File.Exists(Journal));
        Assert.Equal(CareerUpgrades.ToJson(next), File.ReadAllText(UpgradePath));
        Assert.Equal(new ChallengeProgress().ToJson(), File.ReadAllText(ChallengePath));
        Assert.Equal(before, File.ReadAllBytes(CareerPath + PlayerFile.BackupSuffix));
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
}
