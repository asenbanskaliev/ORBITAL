using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

public sealed class NamedVesselDesignReaderTests : IDisposable
{
    private readonly string _library = Path.Combine(Path.GetTempPath(), $"ors-planos-lector-{Guid.NewGuid():N}");

    [Fact]
    public void DirectorioAusenteNoSeCreaAlConsultar()
    {
        INamedVesselDesignReader reader = new NamedVesselDesignReader(_library);
        Assert.True(reader.List().CanReadLibrary);
        Assert.Empty(reader.List().Entries);
        Assert.Equal(NamedVesselPreviewStatus.Missing, reader.ReadPreview(Guid.NewGuid()).Status);
        Assert.False(Directory.Exists(_library));
    }

    [Fact]
    public void DejaElPrincipalRotoYElRespaldoValidoIntactos()
    {
        var good = NamedVesselDesignStore.SaveCopy(_library, "Águila", Build());
        Guid broken = Guid.NewGuid(), missing = Guid.NewGuid();
        string brokenPath = Path.Combine(_library, $"{broken:N}.json");
        string missingPath = Path.Combine(_library, $"{missing:N}.json");
        File.WriteAllText(brokenPath, "{roto");
        File.WriteAllText(brokenPath + PlayerFile.BackupSuffix, VesselDesignStore.ToJson(Build()));
        File.WriteAllText(missingPath + PlayerFile.BackupSuffix, VesselDesignStore.ToJson(Build()));
        var before = Snapshot();
        INamedVesselDesignReader reader = new NamedVesselDesignReader(_library);
        var index = reader.List();
        Assert.True(index.CanReadLibrary);
        Assert.Equal(1, index.UnreadableCount);
        Assert.Equal(good, Assert.Single(index.Entries));
        Assert.Equal(NamedVesselPreviewStatus.Unreadable, reader.ReadPreview(broken).Status);
        Assert.Equal(NamedVesselPreviewStatus.Missing, reader.ReadPreview(missing).Status);
        Assert.Equal(before, Snapshot());
    }

    [Fact]
    public void DevuelveSoloRectangulosNormalizadosYNoUnaNaveMutable()
    {
        var saved = NamedVesselDesignStore.SaveCopy(_library, "Nave", Build());
        var before = Snapshot();
        INamedVesselDesignReader reader = new NamedVesselDesignReader(_library);
        var preview = reader.ReadPreview(saved.Id);
        Assert.Equal(NamedVesselPreviewStatus.Available, preview.Status);
        Assert.All(preview.Boxes, box =>
        {
            Assert.InRange(box.X, 0, 1);
            Assert.InRange(box.Y, 0, 1);
            Assert.InRange(box.X + box.Width, 0, 1);
            Assert.InRange(box.Y + box.Height, 0, 1);
        });
        Assert.Throws<NotSupportedException>(() => ((IList<NamedVesselPreviewBox>)preview.Boxes).Clear());
        Assert.Equal(before, Snapshot());
    }

    private string[] Snapshot() => Directory.EnumerateFiles(_library).OrderBy(f => f, StringComparer.Ordinal)
        .Select(f => $"{Path.GetFileName(f)}:{Convert.ToHexString(File.ReadAllBytes(f))}").ToArray();

    private static Vessel Build()
    {
        var ship = new Vessel("Borrador");
        ship.AddPart(PartCatalog.Require("capsule_small"), 0, 2);
        ship.AddPart(PartCatalog.Require("tank_1x2"), 0, 0);
        return ship;
    }

    public void Dispose()
    {
        if (Directory.Exists(_library))
            Directory.Delete(_library, recursive: true);
    }
}
