using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Ors.Core.Persistence;

/// <summary>Conserva respaldos futuros de los almacenes inscritos, antes de rotarlos.</summary>
internal static class FutureBackupArchive
{
    internal const string Suffix = ".future-";

    internal static void Preserve(string backup, int currentVersion)
    {
        byte[] bytes;
        try
        {
            using var source = new FileStream(backup, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            if (source.Length > PlayerFile.MaxFileBytes)
            {
                return; // La puerta no clasifica documentos fuera del límite del lector.
            }

            bytes = new byte[checked((int)source.Length)];
            source.ReadExactly(bytes);
        }
        catch (FileNotFoundException)
        {
            return; // No hay respaldo previo que el intercambio pueda desplazar.
        }

        if (!IsFuture(bytes, currentVersion))
        {
            return;
        }

        string archive = backup + Suffix + Convert.ToHexString(SHA256.HashData(bytes));
        if (Matches(archive, bytes))
        {
            return;
        }

        string temp = archive + "." + Guid.NewGuid().ToString("N") + ".tmp";
        bool ownTemp = false;
        try
        {
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 4096, FileOptions.WriteThrough))
            {
                ownTemp = true;
                output.Write(bytes);
                output.Flush(flushToDisk: true);
            }

            try
            {
                File.Move(temp, archive, overwrite: false);
            }
            catch (IOException) when (Matches(archive, bytes))
            {
                // Si ya apareció la misma copia, no se multiplica ni se pisa.
            }

            if (!Matches(archive, bytes))
            {
                throw new IOException("No se pudo verificar el respaldo futuro antes de la rotación.");
            }
        }
        finally
        {
            if (ownTemp)
            {
                try { File.Delete(temp); }
                catch (IOException) { /* El temporal no es el respaldo publicado. */ }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private static bool IsFuture(byte[] bytes, int currentVersion)
    {
        try
        {
            using var data = new MemoryStream(bytes, writable: false);
            using var reader = new StreamReader(data, new UTF8Encoding(false, true),
                detectEncodingFromByteOrderMarks: true);
            using JsonDocument document = JsonDocument.Parse(reader.ReadToEnd());
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            int version = 0;
            bool found = false;
            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                if (!property.NameEquals("Version"))
                {
                    continue;
                }

                if (found || property.Value.ValueKind != JsonValueKind.Number || !property.Value.TryGetInt32(out version))
                {
                    return false; // Sin una declaración única y canónica no hay identificación positiva.
                }

                found = true;
            }

            return found && version > currentVersion;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    private static bool Matches(string path, byte[] expected)
    {
        try
        {
            using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (input.Length != expected.Length)
            {
                return false;
            }

            var bytes = new byte[expected.Length];
            input.ReadExactly(bytes);
            return bytes.AsSpan().SequenceEqual(expected);
        }
        catch (FileNotFoundException)
        {
            return false;
        }
    }
}
