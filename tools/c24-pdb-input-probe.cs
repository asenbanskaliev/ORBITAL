// Diagnostic only. No raw Portable PDB blobs, path strings or compiler command lines leave this process.
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

if (args.Length is not (3 or 4))
    throw new ArgumentException("Expected publish directories A/B, JSON output, and optionally the expected Source Link file.");
byte[]? expectedSourceLink = args.Length == 4 ? File.ReadAllBytes(args[3]) : null;

using var buffer = new MemoryStream();
using (var json = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
{
    json.WriteStartArray();
    foreach (string assembly in new[] { "Ors.Core", "Ors.Game" })
    {
        var a = Read(args[0], assembly);
        var b = Read(args[1], assembly);
        var allowed = new Dictionary<string, Guid>
        {
            ["CompilationOptions"] = Guid.Parse("b5feec05-8cd0-4a83-96da-466284bb4bd8"),
            ["CompilationMetadataReferences"] = Guid.Parse("7e4d4708-096e-4c5c-aeda-cb10ba6a740d"),
            ["SourceLink"] = Guid.Parse("cc110556-a091-4d38-9fec-25ab9a351a6a"),
        };
        json.WriteStartObject();
        json.WriteString("assembly", assembly);
        json.WriteBoolean("dllHashEqual", a.dll == b.dll);
        json.WriteBoolean("pdbHashEqual", a.pdb == b.pdb);
        json.WriteBoolean("mvidEqual", a.mvid == b.mvid);
        json.WriteBoolean("codeViewPathEqual", a.path == b.path);
        json.WriteBoolean("codeViewGuidEqual", a.guid == b.guid);
        json.WriteNumber("documentCountA", a.documents.Length);
        json.WriteNumber("documentCountB", b.documents.Length);
        json.WriteBoolean("documentPathsEqual", a.documents.Select(d => d.path).SequenceEqual(b.documents.Select(d => d.path)));
        json.WriteBoolean("documentChecksumsEqual", a.documents.Select(d => d.hash).SequenceEqual(b.documents.Select(d => d.hash)));
        json.WriteStartObject("custom");
        foreach (var e in allowed)
        {
            byte[]? aa = a.debug.GetValueOrDefault(e.Value);
            byte[]? bb = b.debug.GetValueOrDefault(e.Value);
            json.WriteStartObject(e.Key);
            json.WriteBoolean("presentA", aa is not null);
            json.WriteBoolean("presentB", bb is not null);
            if (aa is null || bb is null)
                json.WriteNull("equal");
            else
                json.WriteBoolean("equal", aa.AsSpan().SequenceEqual(bb));
            if (e.Key == "SourceLink" && expectedSourceLink is not null)
            {
                bool exactA = aa is not null && aa.AsSpan().SequenceEqual(expectedSourceLink);
                bool exactB = bb is not null && bb.AsSpan().SequenceEqual(expectedSourceLink);
                if (!exactA || !exactB)
                    throw new InvalidOperationException("The same explicit Source Link fixture must be embedded byte-for-byte in both PDBs.");
                json.WriteBoolean("matchesFixtureA", exactA);
                json.WriteBoolean("matchesFixtureB", exactB);
            }
            json.WriteEndObject();
        }
        json.WriteEndObject();
        json.WriteEndObject();
    }
    json.WriteEndArray();
}
var report = Encoding.UTF8.GetString(buffer.ToArray());
File.WriteAllText(args[2], report);
Console.WriteLine(report);

static (string dll, string pdb, Guid mvid, string path, Guid guid, (string path, string hash)[] documents, Dictionary<Guid, byte[]> debug) Read(string root, string assembly)
{
    string dll = Path.Combine(root, assembly + ".dll");
    string pdb = Path.Combine(root, assembly + ".pdb");
    using var dllStream = File.OpenRead(dll);
    using var pdbStream = File.OpenRead(pdb);
    string dllHash = Convert.ToHexString(SHA256.HashData(dllStream));
    string pdbHash = Convert.ToHexString(SHA256.HashData(pdbStream));
    dllStream.Position = 0;
    pdbStream.Position = 0;
    using var pe = new PEReader(dllStream);
    var codeView = pe.ReadDebugDirectory().Where(d => d.Type == DebugDirectoryEntryType.CodeView)
        .Select(pe.ReadCodeViewDebugDirectoryData).Single();
    var dllMeta = pe.GetMetadataReader();
    using var provider = MetadataReaderProvider.FromPortablePdbStream(pdbStream);
    var meta = provider.GetMetadataReader();
    var docs = meta.Documents.Select(h => meta.GetDocument(h))
        .Select(d => (path: meta.GetString(d.Name), hash: Convert.ToHexString(meta.GetBlobBytes(d.Hash)))).ToArray();
    // Portable PDB Module table has one row. Other scopes are out of this diagnostic.
    var custom = meta.GetCustomDebugInformation(MetadataTokens.EntityHandle(0x00000001))
        .Select(meta.GetCustomDebugInformation)
        .ToDictionary(d => meta.GetGuid(d.Kind), d => meta.GetBlobBytes(d.Value));
    return (dllHash, pdbHash, dllMeta.GetGuid(dllMeta.GetModuleDefinition().Mvid),
        codeView.Path, codeView.Guid, docs, custom);
}
