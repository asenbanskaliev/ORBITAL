#:property PublishAot=false
#:property PublishTrimmed=false
#:property JsonSerializerIsReflectionEnabledByDefault=true
// Diagnostic only; uses SDK System.Reflection.Metadata and Godot's unencrypted PCK index.
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

if (args.Length != 2)
    throw new ArgumentException("Expected path to raw export and JSON destination.");

string root = args[0];
string data = Path.Combine(root, "data_Ors.Game_windows_x86_64");
var output = new
{
    pack = ReadPack(Path.Combine(root, "OrbitalRocketSimulator.pck")),
    managed = new[] { "Ors.Core", "Ors.Game" }.ToDictionary(name => name, name => new
    {
        pe = ReadPe(Path.Combine(data, name + ".dll")),
        pdb = ReadPdb(Path.Combine(data, name + ".pdb")),
    }),
};
File.WriteAllText(args[1], JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true }));

static object ReadPack(string path)
{
    using var r = new BinaryReader(File.OpenRead(path), Encoding.UTF8);
    if (r.ReadUInt32() != 0x43504447)
        throw new InvalidDataException("Not a standalone Godot PCK.");
    var version = r.ReadUInt32();
    if (version is not (3 or 4))
        throw new InvalidDataException($"Unsupported PCK format {version}.");
    var engine = new[] { r.ReadUInt32(), r.ReadUInt32(), r.ReadUInt32() };
    uint flags = r.ReadUInt32();
    if ((flags & ~2u) != 0)
        throw new InvalidDataException($"Unsupported PCK flags {flags}.");
    long @base = checked((long)r.ReadUInt64());
    long index = checked((long)r.ReadUInt64());
    if (@base < r.BaseStream.Position || index < @base || index > r.BaseStream.Length - 4)
        throw new InvalidDataException("Invalid PCK directory bounds.");
    r.BaseStream.Position = index;
    uint count = r.ReadUInt32();
    if (count == 0 || count > 10000)
        throw new InvalidDataException("Invalid PCK file count.");
    var entries = new SortedDictionary<string, object>(StringComparer.Ordinal);
    var order = new List<string>();
    for (int i = 0; i < count; i++)
    {
        uint nameSize = r.ReadUInt32();
        if (nameSize == 0 || nameSize > 8192 || nameSize > r.BaseStream.Length - r.BaseStream.Position)
            throw new InvalidDataException("Invalid PCK entry name.");
        string name = new UTF8Encoding(false, true).GetString(r.ReadBytes(checked((int)nameSize))).TrimEnd('\0');
        long offset = checked(@base + (long)r.ReadUInt64());
        int size = checked((int)r.ReadUInt64());
        byte[] expectedMd5 = r.ReadBytes(16);
        uint entryFlags = r.ReadUInt32();
        if (entryFlags != 0 || offset < @base || offset > index || size > index - offset)
            throw new InvalidDataException($"Unsupported or invalid PCK entry {name}.");
        long next = r.BaseStream.Position;
        r.BaseStream.Position = offset;
        byte[] bytes = r.ReadBytes(size);
        r.BaseStream.Position = next;
        if (bytes.Length != size || !MD5.HashData(bytes).SequenceEqual(expectedMd5))
            throw new InvalidDataException($"PCK payload mismatch: {name}");
        entries.Add(name, new { offset, bytes = size, sha256 = Convert.ToHexString(SHA256.HashData(bytes)) });
        order.Add(name);
    }
    return new { version, engine, flags, index, order, entries };
}

static object ReadPe(string path)
{
    using var reader = new PEReader(File.OpenRead(path));
    var meta = reader.GetMetadataReader();
    var module = meta.GetModuleDefinition();
    var methods = new SortedDictionary<string, object>(StringComparer.Ordinal);
    foreach (var handle in meta.MethodDefinitions)
    {
        var definition = meta.GetMethodDefinition(handle);
        if (definition.RelativeVirtualAddress == 0)
            continue;
        var body = reader.GetMethodBody(definition.RelativeVirtualAddress);
        methods.Add(MetadataTokens.GetToken(handle).ToString("X8"), new
        {
            name = meta.GetString(definition.Name),
            signature = Convert.ToHexString(meta.GetBlobBytes(definition.Signature)),
            il = Convert.ToHexString(SHA256.HashData(body.GetILBytes()
                ?? throw new InvalidDataException("Missing method body."))),
        });
    }
    var codeview = reader.ReadDebugDirectory().Where(x => x.Type == DebugDirectoryEntryType.CodeView)
        .Select(x => reader.ReadCodeViewDebugDirectoryData(x))
        .Select(x => new { x.Path, x.Guid, x.Age }).ToArray();
    return new { mvid = meta.GetGuid(module.Mvid), codeview, methods };
}

static object ReadPdb(string path)
{
    using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(path));
    MetadataReader meta = provider.GetMetadataReader();
    return meta.Documents.Select(meta.GetDocument).Select(doc => new
    {
        name = meta.GetString(doc.Name),
        documentChecksum = Convert.ToHexString(meta.GetBlobBytes(doc.Hash)),
    }).ToArray();
}
