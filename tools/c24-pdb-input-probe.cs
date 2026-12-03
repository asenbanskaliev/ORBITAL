// Diagnostic only. No raw Portable PDB blobs, path strings or compiler command lines leave this process.
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

if (args.Length != 3)
    throw new ArgumentException("Expected publish directory A, publish directory B, JSON output.");

var reports = new List<object>();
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
    var custom = allowed.ToDictionary(e => e.Key, e =>
    {
        byte[]? aa = a.debug.GetValueOrDefault(e.Value);
        byte[]? bb = b.debug.GetValueOrDefault(e.Value);
        bool? equal = aa is null || bb is null ? null : aa.AsSpan().SequenceEqual(bb);
        return new { presentA = aa is not null, presentB = bb is not null, equal };
    });
    reports.Add(new
    {
        assembly,
        dllHashEqual = a.dll == b.dll,
        pdbHashEqual = a.pdb == b.pdb,
        mvidEqual = a.mvid == b.mvid,
        codeViewPathEqual = a.path == b.path,
        codeViewGuidEqual = a.guid == b.guid,
        documentCountA = a.documents.Length,
        documentCountB = b.documents.Length,
        documentPathsEqual = a.documents.Select(d => d.path).SequenceEqual(b.documents.Select(d => d.path)),
        documentChecksumsEqual = a.documents.Select(d => d.hash).SequenceEqual(b.documents.Select(d => d.hash)),
        custom,
    });
}
var report = JsonSerializer.Serialize(reports, new JsonSerializerOptions { WriteIndented = true });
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
