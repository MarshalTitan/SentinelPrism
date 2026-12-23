using System.Buffers.Binary;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina;
using Lumina.Data;
using Lumina.Excel;

namespace SentinelPrism;

internal readonly record struct DeepTarget(uint Key, string Name, string Path, Func<byte[]?> Read, bool Named);

internal interface IDeepSource
{
    bool Exists(string path);
    IEnumerable<DeepTarget> Targets(CancellationToken token);
    IReadOnlyDictionary<uint,uint> Colours();
    DeepTexture Texture(string key);
}

// The indexed data is stock SqPack content only. No directory walking, game
// memory scan, game-window enumeration, mod paths or network lookups.
internal sealed class DeepSource(IDataManager data) : IDeepSource
{
    private long budget;
    internal int Limited { get; private set; }
    internal static bool ValidName(string? name) => name is { Length: >= 1 and <= 64 } &&
        name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
    public bool Exists(string path) => data.FileExists(path);

    private Dictionary<uint,string> Names()
    {
        var names = new Dictionary<uint,string>();
        void Add(string name)
        {
            if (names.Count >= 4096 || !ValidName(name)) return;
            var path = GameData.ParseFilePath($"ui/uld/{name}.uld");
            if (path != null) names.TryAdd(unchecked((uint)path.IndexHash), name);
        }
        foreach (var name in NativeCatalog.Groups.SelectMany(x=>x.Addons).Concat(Coverage.WatchOnly)) Add(name);
        try
        {
            // Use only the resource-name column. Do not load localised Addon text.
            foreach (var row in data.GetExcelSheet<RawRow>(name: "AddonParam").Take(4096))
                Add(row.ReadStringColumn(0).ExtractText());
        }
        catch { /* Mismatched schema. The archive and static names remain usable. */ }
        try
        {
            foreach (var type in typeof(AtkUnitBase).Assembly.GetExportedTypes())
            {
                if (type.Namespace != "FFXIVClientStructs.FFXIV.Client.UI" || !type.Name.StartsWith("Addon",StringComparison.Ordinal)) continue;
                foreach (var attr in type.CustomAttributes)
                {
                    if (attr.AttributeType.FullName != "FFXIVClientStructs.Attributes.AddonAttribute") continue;
                    foreach (var arg in attr.ConstructorArguments)
                    {
                        if (arg.Value is string id) Add(id);
                        else if (arg.Value is IEnumerable<System.Reflection.CustomAttributeTypedArgument> list)
                            foreach (var item in list)
                                if (item.Value is string value) Add(value);
                    }
                }
            }
        }
        catch { /* Attribute metadata is optional. */ }
        // Some HUD widgets use the same stem without the leading underscore.
        // This is a filename hint only. Never substitute aliases in Exists().
        foreach (string name in names.Values.ToArray())
            if (name[0] == '_') Add(name[1..]);
        return names;
    }

    public IReadOnlyDictionary<uint,uint> Colours()
    {
        var colours = new Dictionary<uint,uint>();
        try
        {
            foreach (var row in data.GetExcelSheet<RawRow>(name:"UIColor").Take(4096))
                if (row.ReadColumn(0) is uint rgba) colours[row.RowId] = rgba;
        }
        catch { /* Do not guess colour values if this sheet is unavailable. */ }
        return colours;
    }

    public IEnumerable<DeepTarget> Targets(CancellationToken token)
    {
        budget = 96L * 1024 * 1024;
        Limited = 0;
        var names = Names();
        var found = new HashSet<uint>();
        var folder = GameData.ParseFilePath("ui/uld/window.uld");
        if (folder != null && data.GameData.Repositories.TryGetValue(folder.Repository, out var repo) &&
            Repository.CategoryNameToIdMap.TryGetValue(folder.Category, out var ui) &&
            repo.Categories.TryGetValue(ui, out var categories))
        {
            // Index1 encodes the folder separately. Unknown file IDs, including
            // newly introduced ULDs, can be checked without guessing a filename.
            foreach (var category in categories)
            {
                if (category.IndexHashTableEntries is not { } index) continue;
                foreach (ulong key in index.Keys)
                {
                    token.ThrowIfCancellationRequested();
                    if (key >> 32 != folder.FolderHash) continue;
                    uint id = unchecked((uint)key);
                    if (!found.Add(id)) continue;
                    var label = names.GetValueOrDefault(id);
                    var target = new DeepTarget(id, label ?? $"ULD_{id:X8}",
                        label == null ? $"ui/uld/#{id:X8}" : $"ui/uld/{label}.uld",
                        () => ReadIndexed(category, key), label != null);
                    yield return target;
                }
            }
        }
        // Index2-only repositories have no separable folder key.
        foreach (var (id, name) in names)
        {
            token.ThrowIfCancellationRequested();
            if (found.Contains(id)) continue;
            string path = $"ui/uld/{name}.uld";
            if (data.FileExists(path))
                yield return new(id, name, path, () => ReadNamed(path), true);
        }
    }

    private byte[]? ReadNamed(string path)
    {
        if (data.GameData.GetFileMetadata(path) is not { } info ||
            info.Type != Lumina.Data.Structs.FileType.Standard) return null;
        if (info.RawFileSize is > DeepReader.MaxFile or < 88) { Limited++; return null; }
        return data.GetFile(path)?.Data;
    }

    private byte[]? ReadIndexed(Category category, ulong key)
    {
        if (!category.TryGetFileDatOffset(key, out var file, out var offset) ||
            !category.DatFiles.TryGetValue(file, out var pack)) return null;
        var info = pack.GetFileMetadata(offset);
        if (info.Type != Lumina.Data.Structs.FileType.Standard) return null;
        if (info.RawFileSize is > DeepReader.MaxFile or < 88) { Limited++; return null; }
        return category.GetFile<FileResource>(key)?.Data;
    }

    public DeepTexture Texture(string key)
    {
        // Read at most one bounded asset per stock path. Never request GPU
        // objects. Skip large illustrations and high-resolution duplicates.
        var info = data.GameData.GetFileMetadata(key);
        if (info == null && !key.EndsWith("_hr1.tex", StringComparison.Ordinal))
        {
            key = key[..^4] + "_hr1.tex";
            info = data.GameData.GetFileMetadata(key);
        }
        if (info == null) return new(0, 0, 0, true);
        uint size = info.Value.RawFileSize;
        if (size > 2 * 1024 * 1024 || size > budget)
        {
            Limited++;
            return new(size, 0, 0, false);
        }
        budget -= size;
        var bytes = data.GetFile(key)?.Data;
        if (bytes == null || bytes.Length < 16) return new(0, 0, 0, true);
        return new(DeepReader.Digest(bytes), BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(8)),
            BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(10)), false);
    }
}
