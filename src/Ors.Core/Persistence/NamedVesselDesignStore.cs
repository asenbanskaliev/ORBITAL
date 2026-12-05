using Ors.Core.Parts;

namespace Ors.Core.Persistence;

public sealed record NamedVesselDesign(Guid Id, string Name, int PartCount);
public sealed record NamedVesselDesignList(IReadOnlyList<NamedVesselDesign> Entries, int UnreadableCount);

/// <summary>Copias independientes del borrador y de la partida; la identidad no depende del nombre.</summary>
public static class NamedVesselDesignStore
{
    public const int MaximumNameLength = 48;

    public static bool IsValidName(string? name)
    {
        if (name is null || name.Any(char.IsControl))
            return false;
        int length = name.Trim().Length;
        return length is > 0 and <= MaximumNameLength;
    }

    public static NamedVesselDesign SaveCopy(string directory, string name, Vessel vessel)
    {
        if (!IsValidName(name))
            throw new ArgumentException("El nombre del plano no es válido.", nameof(name));
        var design = VesselDesignStore.Capture(vessel);
        design.Name = name.Trim();
        // La misma validación que aplica al reabrir, antes de guardar una copia.
        VesselDesignStore.Restore(design);
        Directory.CreateDirectory(directory);
        Guid id;
        string path;
        do
        {
            id = Guid.NewGuid();
            path = PathFor(directory, id);
        }
        while (File.Exists(path));
        PlayerFile.Write(path, VesselDesignStore.ToJson(design));
        return new NamedVesselDesign(id, design.Name, design.Parts.Count);
    }

    /// <summary>Importa un plano validado como copia nueva, sin sustituir el borrador.</summary>
    public static NamedVesselDesign Import(string directory, string source)
    {
        string json = FlightArchiveStore.ReadLimited(source);
        Vessel vessel = VesselDesignStore.FromJson(json);
        if (!IsValidName(vessel.Name))
            throw new ArgumentException("El plano importado no tiene un nombre válido.");
        if (vessel.Parts.Count == 0)
            throw new ArgumentException("El plano importado no contiene piezas.");
        Guid id = Guid.NewGuid();
        string path = PathFor(directory, id);
        if (File.Exists(path)) throw new IOException("El identificador del plano ya existe.");
        // Se preserva el documento de origen, incluidos los campos de su versión.
        PlayerFile.Write(path, json);
        return new NamedVesselDesign(id, vessel.Name, vessel.Parts.Count);
    }

    /// <summary>Exporta un plano validado a un archivo nuevo sin sobrescribir.</summary>
    public static void Export(string directory, Guid id, string destination)
    {
        string json = PlayerFile.Read(PathFor(directory, id), text =>
        {
            _ = VesselDesignStore.FromJson(text);
            return text;
        }, out _);
        FlightArchiveStore.WriteNewFile(destination, json);
    }

    /// <summary>Guarda únicamente las piezas seleccionadas como plano reutilizable, sin tocar el borrador.</summary>
    public static NamedVesselDesign SaveGroup(string directory, string name, Vessel vessel, IEnumerable<int> selected)
    {
        var group = DesignClipboard.Capture(vessel, selected);
        if (group is null || group.Paste(new Vessel("Bloque"), 0, 0, _ => true, null,
            out var template, out _) != GroupPasteResult.Ready || template is null)
            throw new ArgumentException("La selección no forma un bloque válido.", nameof(selected));
        return SaveCopy(directory, name, template);
    }

    /// <summary>Carga una copia en el portapapeles; el borrador y la carrera se comprueban al pegar.</summary>
    public static DesignClipboard OpenGroup(string directory, Guid id)
    {
        var copy = OpenCopy(directory, id);
        return DesignClipboard.Capture(copy, copy.Parts.Select(p => p.Id))
            ?? throw new ArgumentException("El plano supera el tamaño admitido para un bloque.", nameof(id));
    }

    public static Vessel OpenCopy(string directory, Guid id)
        => VesselDesignStore.LoadFile(PathFor(directory, id));

    // La miniatura nunca activa la recuperación del archivo; solo Abrir copia puede hacerlo.
    public static Vessel OpenPreview(string directory, Guid id)
    {
        string path = PathFor(directory, id);
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > PlayerFile.MaxFileBytes)
            throw new PlayerFileTooLargeException(path, stream.Length, PlayerFile.MaxFileBytes);
        using var reader = new StreamReader(stream, System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return VesselDesignStore.FromJson(reader.ReadToEnd());
    }

    public static NamedVesselDesignList List(string directory)
    {
        var entries = new List<NamedVesselDesign>();
        int unreadable = 0;
        if (!Directory.Exists(directory))
            return new NamedVesselDesignList(entries.AsReadOnly(), unreadable);
        foreach (string file in Directory.EnumerateFiles(directory, "*.json", SearchOption.TopDirectoryOnly))
        {
            if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(file), "N", out Guid id))
                continue;
            try
            {
                Vessel v = OpenPreview(directory, id);
                entries.Add(new NamedVesselDesign(id, v.Name, v.Parts.Count));
            }
            catch (Exception error) when (error is DesignException or IOException or UnauthorizedAccessException)
            {
                unreadable++;
            }
        }

        return new NamedVesselDesignList(entries
            .OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(v => v.Id).ToArray(), unreadable);
    }

    private static string PathFor(string directory, Guid id) => Path.Combine(directory, $"{id:N}.json");
}
