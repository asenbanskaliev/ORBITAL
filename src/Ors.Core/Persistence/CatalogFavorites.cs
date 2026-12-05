using System.Text.Json;
using Ors.Core.Parts;

namespace Ors.Core.Persistence;

/// <summary>Preferencias del catálogo, independientes de la nave y de la carrera.</summary>
public sealed class CatalogFavorites
{
    private readonly HashSet<string> _ids = new(StringComparer.Ordinal);

    public int Count => _ids.Count;
    public bool Contains(string id) => _ids.Contains(id);
    public bool Toggle(string id)
    {
        if (PartCatalog.Find(id) is null) return false;
        if (_ids.Remove(id)) return false;
        _ids.Add(id);
        return true;
    }

    private sealed record Document(int Version, string[] Ids);

    public string ToJson() => JsonSerializer.Serialize(new Document(1,
        _ids.OrderBy(id => id, StringComparer.Ordinal).ToArray()));

    public static CatalogFavorites FromJson(string json)
    {
        var doc = JsonSerializer.Deserialize<Document>(json);
        if (doc is null || doc.Version != 1 || doc.Ids is null || doc.Ids.Length > 4096
            || doc.Ids.Any(id => string.IsNullOrWhiteSpace(id) || id.Length > 128))
            throw new InvalidDataException("Preferencias de catálogo no válidas o de otra versión.");
        var result = new CatalogFavorites();
        foreach (string id in doc.Ids)
            if (PartCatalog.Find(id) is not null) result._ids.Add(id);
        return result;
    }

    public static CatalogFavorites Load(string path, out bool recovered)
    {
        recovered = false;
        if (!File.Exists(path) && !File.Exists(path + PlayerFile.BackupSuffix))
            return new CatalogFavorites();
        // La puerta de archivos conserva el respaldo y rechaza formatos
        // desconocidos. No se pisa una preferencia que no se pudo leer.
        return PlayerFile.Read(path, FromJson, out recovered);
    }

    public void Save(string path) => PlayerFile.Write(path, ToJson());
}
