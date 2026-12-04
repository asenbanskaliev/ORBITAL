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
                Vessel v = VesselDesignStore.LoadFile(file, out bool recovered);
                if (recovered)
                    unreadable++;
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
