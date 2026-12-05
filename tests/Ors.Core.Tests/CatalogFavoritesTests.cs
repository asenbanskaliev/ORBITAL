using Ors.Core.Parts;
using Ors.Core.Persistence;
using Xunit;

namespace Ors.Core.Tests;

public sealed class CatalogFavoritesTests
{
    [Fact]
    public void Favoritos_NoDuplicanNiCambianLaNave()
    {
        var ship = new Vessel("Prueba");
        ship.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        string before = VesselDesignStore.ToJson(ship);
        var favorites = new CatalogFavorites();
        Assert.True(favorites.Toggle("engine_hawk"));
        Assert.True(favorites.Contains("engine_hawk"));
        Assert.False(favorites.Toggle("pieza-inexistente"));
        Assert.Equal(1, favorites.Count);
        Assert.True(favorites.Toggle("capsule_small"));
        var restored = CatalogFavorites.FromJson(favorites.ToJson());
        Assert.Equal(favorites.ToJson(), restored.ToJson());
        Assert.False(restored.Toggle("engine_hawk"));
        Assert.Equal(1, restored.Count);
        Assert.Equal(before, VesselDesignStore.ToJson(ship));
    }

    [Fact]
    public void Favoritos_RechazaVersionDesconocidaYConservaRespaldo()
    {
        string folder = Path.Combine(Path.GetTempPath(), "ors-favoritos-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(folder, "favoritos.json");
        try
        {
            var f = CatalogFavorites.Load(path, out bool recovered);
            Assert.False(recovered);
            f.Toggle("engine_hawk");
            f.Save(path);
            f.Toggle("capsule_small");
            f.Save(path);
            Assert.Equal(2, CatalogFavorites.Load(path, out _).Count);
            File.WriteAllText(path, "{\"Version\":99,\"Ids\":[]}");
            var restored = CatalogFavorites.Load(path, out recovered);
            Assert.True(recovered);
            Assert.Equal(1, restored.Count);
            Assert.True(restored.Contains("engine_hawk"));
            Assert.Throws<InvalidDataException>(() => CatalogFavorites.FromJson("{\"Version\":99,\"Ids\":[]}"));
            restored.Toggle("capsule_small");
            restored.Save(path);
            Assert.True(File.Exists(path + PlayerFile.RescuedSuffix));
            Assert.Equal(2, CatalogFavorites.Load(path, out recovered).Count);
            Assert.False(recovered);
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    [Fact]
    public void PreferenciasAntiguas_NoDuplicanNiExponenIdsDesconocidos()
    {
        var f = CatalogFavorites.FromJson("{\"Version\":1,\"Ids\":[\"engine_hawk\",\"engine_hawk\",\"retirada\"]}");
        Assert.Equal(1, f.Count);
        Assert.True(f.Contains("engine_hawk"));
    }
}
