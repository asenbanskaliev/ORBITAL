using System.Text;
using Ors.Core.Parts;

namespace Ors.Core.Persistence;

public interface INamedVesselDesignReader
{
    NamedVesselPreviewIndex List();
    NamedVesselPreview ReadPreview(Guid id);
}

public enum NamedVesselPreviewStatus { Available, Missing, Unreadable }

public sealed record NamedVesselPreviewIndex(IReadOnlyList<NamedVesselDesign> Entries, int UnreadableCount, bool CanReadLibrary);
public sealed record NamedVesselPreview(NamedVesselPreviewStatus Status, IReadOnlyList<NamedVesselPreviewBox> Boxes);
public readonly record struct NamedVesselPreviewBox(double X, double Y, double Width, double Height);

/// <summary>Consulta planos explícitamente sin recuperar respaldos, modificar archivos ni entregar una nave mutable.</summary>
public sealed class NamedVesselDesignReader(string directory) : INamedVesselDesignReader
{
    private const int MaximumPreviewParts = 160;

    public NamedVesselPreviewIndex List()
    {
        List<NamedVesselDesign> entries = [];
        int unreadable = 0;
        try
        {
            if (IsReparsePoint(directory))
                return new NamedVesselPreviewIndex(Array.Empty<NamedVesselDesign>(), 0, false);
            foreach (string file in Directory.EnumerateFiles(directory, "*.json", SearchOption.TopDirectoryOnly))
            {
                if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(file), "N", out Guid id))
                    continue;
                try
                {
                    Vessel plan = ReadVessel(file);
                    entries.Add(new NamedVesselDesign(id, plan.Name, plan.Parts.Count));
                }
                catch (Exception error) when (error is DesignException or IOException or UnauthorizedAccessException)
                {
                    unreadable++;
                }
            }
        }
        catch (DirectoryNotFoundException)
        {
            // Biblioteca todavía vacía; no crear nada al consultarla.
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new NamedVesselPreviewIndex(Array.AsReadOnly(entries.ToArray()), unreadable, false);
        }
        return new NamedVesselPreviewIndex(Array.AsReadOnly(entries
            .OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase).ThenBy(v => v.Id).ToArray()), unreadable, true);
    }

    public NamedVesselPreview ReadPreview(Guid id)
    {
        try
        {
            if (IsReparsePoint(directory))
                return Result(NamedVesselPreviewStatus.Unreadable);
            Vessel plan = ReadVessel(Path.Combine(directory, $"{id:N}.json"));
            GridRect[] boxes = plan.Parts.Select(GridRect.Of).ToArray();
            double minX = boxes.Min(b => b.MinX), maxY = boxes.Max(b => b.MaxY);
            double size = Math.Max(boxes.Max(b => b.MaxX) - minX, maxY - boxes.Min(b => b.MinY));
            if (size <= 0 || !double.IsFinite(size))
                return Result(NamedVesselPreviewStatus.Unreadable);
            var view = boxes.Take(MaximumPreviewParts)
                .Select(b => new NamedVesselPreviewBox(
                    (b.MinX - minX) / size, (maxY - b.MaxY) / size,
                    (b.MaxX - b.MinX) / size, (b.MaxY - b.MinY) / size)).ToArray();
            return new NamedVesselPreview(NamedVesselPreviewStatus.Available, Array.AsReadOnly(view));
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return Result(NamedVesselPreviewStatus.Missing);
        }
        catch (Exception error) when (error is DesignException or IOException or UnauthorizedAccessException)
        {
            return Result(NamedVesselPreviewStatus.Unreadable);
        }
    }

    private static Vessel ReadVessel(string path)
    {
        if (IsReparsePoint(path))
            throw new IOException("No se consultan enlaces desde Mis planos.");
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > PlayerFile.MaxFileBytes)
            throw new PlayerFileTooLargeException(path, stream.Length, PlayerFile.MaxFileBytes);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        Vessel vessel = VesselDesignStore.FromJson(reader.ReadToEnd());
        if (!NamedVesselDesignStore.IsValidName(vessel.Name))
            throw new DesignException("El plano no tiene un nombre válido para el catálogo.");
        return vessel;
    }

    private static bool IsReparsePoint(string path)
    {
        try
        {
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return false;
        }
    }

    private static NamedVesselPreview Result(NamedVesselPreviewStatus status)
        => new(status, Array.Empty<NamedVesselPreviewBox>());
}
