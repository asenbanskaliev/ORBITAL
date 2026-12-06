using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

public sealed class NamedVesselDesignTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"ors-planos-{Guid.NewGuid():N}");
    private string Library => Path.Combine(_root, "planos");

    [Fact]
    public void CopiasHomonimasConservanPiezasNombreUnicodeYBorrador()
    {
        Directory.CreateDirectory(_root);
        var original = Build();
        string draft = Path.Combine(_root, "diseno.json");
        VesselDesignStore.Save(original, draft);
        byte[] before = File.ReadAllBytes(draft);
        var first = NamedVesselDesignStore.SaveCopy(Library, " Δ / Órbita ", original);
        original.AddPart(PartCatalog.Require("tank_1x2"), 1, 0, 0);
        var second = NamedVesselDesignStore.SaveCopy(Library, "Δ / Órbita", original);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal("Δ / Órbita", first.Name);
        Assert.Equal(2, NamedVesselDesignStore.List(Library).Entries.Count);
        Assert.Single(NamedVesselDesignStore.OpenCopy(Library, first.Id).Parts);
        Assert.Equal(2, NamedVesselDesignStore.OpenCopy(Library, second.Id).Parts.Count);
        Assert.Equal(before, File.ReadAllBytes(draft));
        var editable = NamedVesselDesignStore.OpenCopy(Library, first.Id);
        editable.AddPart(PartCatalog.Require("tank_1x2"), 0, 0, 1);
        Assert.Single(NamedVesselDesignStore.OpenCopy(Library, first.Id).Parts);
        Assert.All(Directory.EnumerateFiles(Library, "*.json"), p =>
            Assert.True(Guid.TryParseExact(Path.GetFileNameWithoutExtension(p), "N", out _)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("a\nb")]
    [InlineData("123456789012345678901234567890123456789012345678901")]
    public void NombreInvalidoNoCreaArchivos(string name)
    {
        Assert.Throws<ArgumentException>(() => NamedVesselDesignStore.SaveCopy(Library, name, Build()));
        Assert.False(Directory.Exists(Library));
    }

    [Fact]
    public void UnArchivoRotoNoOcultaOtroPlanoNiSeReescribe()
    {
        var valid = NamedVesselDesignStore.SaveCopy(Library, "Gaviota", Build());
        string bad = Path.Combine(Library, $"{Guid.NewGuid():N}.json");
        File.WriteAllText(bad, "{grado:");
        var index = NamedVesselDesignStore.List(Library);
        Assert.Equal(1, index.UnreadableCount);
        Assert.Equal(valid, Assert.Single(index.Entries));
        Assert.Equal("{grado:", File.ReadAllText(bad));
    }

    [Fact]
    public void UnPlanoV1SePuedeAbrirSinMigrarlo()
    {
        Directory.CreateDirectory(Library);
        Guid id = Guid.NewGuid();
        var design = VesselDesignStore.Capture(Build());
        design.Version = 1;
        string original = VesselDesignStore.ToJson(design);
        string file = Path.Combine(Library, $"{id:N}.json");
        File.WriteAllText(file, original);
        Assert.Single(NamedVesselDesignStore.OpenCopy(Library, id).Parts);
        Assert.Equal(original, File.ReadAllText(file));
    }

    [Fact]
    public void Transferencia_ConservaElOriginalYNoSobrescribeElBorrador()
    {
        Directory.CreateDirectory(_root);
        var original = Build();
        string draft = Path.Combine(_root, "diseno.json");
        VesselDesignStore.Save(original, draft);
        byte[] before = File.ReadAllBytes(draft);
        var plan = NamedVesselDesignStore.SaveCopy(Library, "Plano compartido", original);
        string file = Path.Combine(_root, "export.json");
        NamedVesselDesignStore.Export(Library, plan.Id, file);
        byte[] bytes = File.ReadAllBytes(file);
        Assert.ThrowsAny<IOException>(() => NamedVesselDesignStore.Export(Library, plan.Id, file));
        Assert.Equal(bytes, File.ReadAllBytes(file));
        var imported = NamedVesselDesignStore.Import(Library, file);
        Assert.NotEqual(plan.Id, imported.Id);
        Assert.Equal(plan.Name, imported.Name);
        Assert.Equal(plan.PartCount, imported.PartCount);
        Assert.Equal(bytes, File.ReadAllBytes(Path.Combine(Library, $"{imported.Id:N}.json")));
        Assert.Equal(before, File.ReadAllBytes(draft));
    }

    [Fact]
    public void ImportacionCorrupta_NoPublicaUnaCopia()
    {
        Directory.CreateDirectory(_root);
        string file = Path.Combine(_root, "bad.json");
        File.WriteAllText(file, "{ roto");
        Assert.Throws<DesignException>(() => NamedVesselDesignStore.Import(Library, file));
        Assert.False(Directory.Exists(Library));
    }

    [Fact]
    public void BloquePersistenteConservaSeleccionYNoModificaElBorrador()
    {
        var original = Build();
        original.AddPart(PartCatalog.Require("capsule_small"), 4, 2, 1);
        var tank = original.Parts[0];
        var before = VesselDesignStore.ToJson(original);
        var saved = NamedVesselDesignStore.SaveGroup(Library, "Bloque", original, new[] { tank.Id });
        Assert.Equal(1, saved.PartCount);
        Assert.Equal(before, VesselDesignStore.ToJson(original));
        var reopened = NamedVesselDesignStore.OpenGroup(Library, saved.Id);
        Assert.Equal(GroupPasteResult.Locked, reopened.Paste(original, 8, 8, _ => false, null, out _, out _));
        Assert.Equal(GroupPasteResult.Ready, reopened.Paste(original, 8, 8, _ => true, null, out var pasted, out var ids));
        Assert.NotNull(pasted);
        Assert.Single(ids);
        Assert.Equal(3, pasted!.Parts.Count);
        Assert.Equal(before, VesselDesignStore.ToJson(original));
        Assert.Single(NamedVesselDesignStore.OpenCopy(Library, saved.Id).Parts);
        Assert.Throws<ArgumentException>(() => NamedVesselDesignStore.SaveGroup(Library, "Vacío", original, Array.Empty<int>()));
        Assert.Single(NamedVesselDesignStore.List(Library).Entries);
    }

    private static Vessel Build()
    {
        var v = new Vessel("Borrador");
        v.AddPart(PartCatalog.Require("tank_1x2"), 0, 0, 0);
        return v;
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }
}
