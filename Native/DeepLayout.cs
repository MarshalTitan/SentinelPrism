using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using SentinelCore.UI;
using Kind = Lumina.Data.Parsing.Uld.ComponentData.ComponentType;

namespace SentinelPrism;

// This is a structural *candidate*, never a runtime match, a memory address or a
// visual sign-off. Static references do not authorize any native replacement.
internal sealed record DeepLayout(string Name, string Path, int Nodes, int Components,
    int Matched, int Missing, int Protected, int Issues, string[] Textures, string[] Details,
    bool Added = false, bool Changed = false)
{
    internal ulong LayoutHash, GeometryHash, AssetHash, ControlHash;
    internal int MissingTextures;
    // Diagnostics for this scan only. Keep counts independent of the ten
    // general examples and of the compact, versioned baseline on disk.
    internal int ContrastRisks;
    internal string[] ContrastExamples = [];
    internal uint Identity;
    internal bool Incomplete;
}

// Use the renderer's real resource indices. There is no live access to nodes,
// client services, palette state, configuration or game objects from this code.
internal static unsafe partial class IconArt
{
    internal static bool IsDeepIconSheet(uint key) => Sheets.ContainsKey(key);
}
internal sealed unsafe partial class NativeDraw
{
    internal static string DeepRule(uint key)
    {
        if (StandardParts.ContainsKey(key)) return "standard frame";
        if (DropDownSkins.ContainsKey(key)) return "dropdown";
        if (SharedSheets.TryGetValue(key, out var sharedRole)) return sharedRole;
        if (IconArt.IsDeepIconSheet(key)) return "icon sheet";
        return Known.TryGetValue(key, out var asset) ? asset.ToString() : "";
    }
}

internal readonly record struct DeepTexture(ulong Hash, int W, int H, bool Missing);

// Layout offsets mirror Lumina 7.7.0 UldFile + Data.Parsing.Uld.UldRoot,
// pinned by Dalamud 15.0.4.3. Read only the tables needed for classification.
// Bounds are checked before allocating arrays or walking a count/offset. Never
// walk timelines or decode labels, text IDs, message bodies or editable values.
internal sealed class DeepReader(Func<string, DeepTexture> texture, IReadOnlyDictionary<uint, uint> colours,
    CancellationToken token = default, uint? panel = null)
{
    private readonly record struct Asset(string Name, string Rule, DeepTexture File);
    private readonly record struct Part(uint Asset, int X, int Y, int W, int H);
    private readonly record struct Box(uint Node, int X, int Y, int W, int H);
    internal const int MaxFile = 2 * 1024 * 1024;
    private const int MaxEntries = 16384;
    private readonly Dictionary<uint, Asset> assets = [];
    private readonly Dictionary<uint, Part[]> parts = [];
    private readonly HashSet<uint> controls = [];
    private readonly List<string> examples = [], problems = [], contrastExamples = [];
    private int contrastRisks;
    private readonly HashSet<string> sheets = new(StringComparer.Ordinal);
    private readonly Dictionary<int, Box> siblings = [];
    private ulong geometry, materials, structure;
    private int matched, missing, preserved, issues, absent, nodes;
    private readonly uint background = panel ?? ThemeSpec.LiquidCrystal.Card;

    internal static ulong Digest(ReadOnlySpan<byte> bytes)
    {
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(bytes, hash);
        return BinaryPrimitives.ReadUInt64LittleEndian(hash);
    }

    private static ulong Fold(ulong previous, ulong value) => unchecked((previous ^ value) * 1099511628211UL);
    private static ushort U16(ReadOnlySpan<byte> b, int at) => BinaryPrimitives.ReadUInt16LittleEndian(b[at..]);
    private static uint U32(ReadOnlySpan<byte> b, int at) => BinaryPrimitives.ReadUInt32LittleEndian(b[at..]);
    private static int Count(ReadOnlySpan<byte> b, int at, int maximum)
        => U32(b, at) <= maximum ? (int)U32(b, at) : throw new InvalidDataException();
    private static ReadOnlySpan<byte> Table(ReadOnlySpan<byte> block, int index, ReadOnlySpan<byte> marker, int cap, out int count)
    {
        int offset = Count(block, index, block.Length - 16);
        var table = block[offset..];
        if (offset == 0)
        {
            // Empty optional tables may be omitted entirely.
            count = 0;
            return ReadOnlySpan<byte>.Empty;
        }
        if (offset < 36 || !table.StartsWith(marker)) throw new InvalidDataException();
        // AtkHeader contains relative starts for assets, parts, components,
        // timelines and widgets. A corrupt count must not consume the next table.
        int end = block.Length;
        for (int other=8; other<=24; other+=4)
        {
            uint next=U32(block,other);
            if (next>offset && next<end) end=(int)next;
        }
        if (end-offset<16) throw new InvalidDataException();
        table = table[..(end-offset)];
        count = Count(table, 8, cap);
        return table;
    }

    internal static bool IsLayout(ReadOnlySpan<byte> data) =>
        data.Length is >= 88 and <= MaxFile && data.StartsWith("uldh"u8);

    internal DeepLayout Read(string name, string path, ReadOnlySpan<byte> data)
    {
        token.ThrowIfCancellationRequested();
        if (!IsLayout(data)) throw new InvalidDataException();
        int section = Count(data, 8, data.Length - 36);
        if (section == 0) section = 16; // UldFile reads AtkHeader directly after UldHeader
        int widget = Count(data, 12, data.Length - 36);
        if (section < 16 || widget < section + 36) throw new InvalidDataException();
        var body = data[section..widget];
        var panel = data[widget..];
        if (!body.StartsWith("atkh"u8) || !panel.StartsWith("atkh"u8)) throw new InvalidDataException();
        var assetTable = Table(body, 8, "ashd"u8, 1024, out var total);
        int version = 0;
        foreach (byte digit in assetTable.IsEmpty ? assetTable : assetTable[4..8])
        {
            if (digit is < 48 or > 57) throw new InvalidDataException();
            version = version * 10 + digit - 48;
        }
        int size = version > 100 ? 56 : 52;
        if (total>0 && total>(assetTable.Length-16)/size) throw new InvalidDataException();
        for (int i = 0; i < total; i++)
        {
            token.ThrowIfCancellationRequested();
            var entry = assetTable.Slice(16 + i * size, size);
            uint id = U32(entry, 0), icon = U32(entry, 48);
            var sheet = entry[4..48];
            int end = sheet.IndexOf((byte)0);
            if (end >= 0) sheet = sheet[..end];
            // Ignore dynamic icons, portraits and non-ULD assets. The only
            // strings we emit are validated relative UI texture identifiers.
            if (icon != 0 && icon != uint.MaxValue || !SafeSheet(sheet)) continue;
            string key = Encoding.ASCII.GetString(sheet).ToLowerInvariant();
            var file = texture(key);
            uint sheetHash=IconArt.PathHash(key);
            var rule = NativeDraw.DeepRule(sheetHash);
            assets[id] = new(key, rule, file);
            materials = Fold(Fold(Fold(materials, id), sheetHash), file.Hash);
            if (sheets.Count < 48) sheets.Add(key);
            if (file.Missing)
            {
                absent++;
                Problem($"asset {id} {key} unavailable in stock resources");
            }
        }

        var lists = Table(body, 12, "tphd"u8, 2048, out total);
        if (total > 0) lists = lists[16..];
        int remaining = MaxEntries;
        for (int i = 0; i < total; ++i)
        {
            token.ThrowIfCancellationRequested();
            int count = Count(lists, 4, remaining);
            if (lists.Length<12 || count>(lists.Length-12)/12) throw new InvalidDataException();
            remaining -= count;
            var values = new Part[count];
            parts[U32(lists, 0)] = values;
            lists = lists[12..];
            for (int j = 0; j < count; j++, lists = lists[12..])
                values[j] = new(U32(lists, 0), U16(lists, 4), U16(lists, 6), U16(lists, 8), U16(lists, 10));
        }

        var components = Table(body, 16, "cohd"u8, 1024, out total);
        if (total > 0) components = components[16..];
        // Resolve forward references after collecting all component IDs.
        List<(uint Id, Kind Type, int Start, int Count)> defs = [];
        int cursor = 0;
        for (int i = 0; i < total; i++)
        {
            token.ThrowIfCancellationRequested();
            var current = components[cursor..];
            uint id = U32(current, 0);
            var type = (Kind)current[7];
            int count = Count(current, 8, MaxEntries - nodes);
            int offset = U16(current, 14);
            if (offset < 16 || offset>current.Length || !controls.Add(id)) throw new InvalidDataException();
            structure = Fold(Fold(structure, id), current[7]);
            cursor += offset;
            defs.Add((id, type, cursor, count));
            nodes += count;
            for (int j = 0; j < count; j++) cursor = Next(components, cursor);
        }
        foreach (var def in defs)
        {
            if (!Enum.IsDefined(def.Type) || def.Type is Kind.Custom)
            {
                missing++;
                Problem($"component {def.Id} type {(byte)def.Type} needs structural review");
            }
            Inspect(components[def.Start..], def.Count, def.Id, def.Type);
        }
        var widgets = Table(panel, 24, "wdhd"u8, 32, out int widgetsCount);
        // Lumina always reads a WidgetData immediately after the 16-byte
        // widget header, even if its generic element count is zero.
        if (widgetsCount==0 && widgets.Length>=32) widgetsCount=1;
        if (widgetsCount > 0) widgets = widgets[16..];
        for (int i = 0; i < widgetsCount; i++)
        {
            int count = U16(widgets, 12);
            nodes += count;
            if (nodes > MaxEntries) throw new InvalidDataException();
            uint id = U32(widgets, 0);
            widgets = widgets[16..];
            int span = Inspect(widgets, count, id, null);
            widgets = widgets[span..];
        }
        return new(name, path, nodes, total, matched, missing, preserved, issues,
            sheets.Order(StringComparer.Ordinal).ToArray(), [.. problems, .. examples])
        {
            LayoutHash = Digest(data), GeometryHash = geometry, ControlHash = structure, AssetHash = materials,
            MissingTextures = absent, ContrastRisks = contrastRisks, ContrastExamples = [.. contrastExamples]
        };
    }

    private static bool SafeSheet(ReadOnlySpan<byte> path)
    {
        if (!path.StartsWith("ui/uld/"u8) || !path.EndsWith(".tex"u8) || path.Length < 12 || path.IndexOf("//"u8) >= 0)
            return false;
        foreach (byte b in path[..^4])
            if (b is not (47 or 95 or 45) && !char.IsAsciiLetterOrDigit((char)b)) return false;
        return true;
    }

    private static int Next(ReadOnlySpan<byte> block, int at)
    {
        int length = U16(block, at + 24);
        if (length < 88 || length > block.Length - at) throw new InvalidDataException();
        return at + length;
    }

    private void Problem(string detail)
    {
        issues++;
        if (problems.Count < 10) problems.Add(detail);
    }

    private int Inspect(ReadOnlySpan<byte> data, int count, uint owner, Kind? kind)
    {
        siblings.Clear();
        int offset = 0;
        for (int i = 0; i < count; i++)
        {
            if ((i & 63)==0) token.ThrowIfCancellationRequested();
            int start = offset;
            offset = Next(data, offset);
            var node = data[start..offset];
            int parent = (int)U32(node, 4), type = (int)U32(node, 20);
            uint id = U32(node, 0);
            int x = (short)U16(node, 44), y = (short)U16(node, 46), w = U16(node, 48), h = U16(node, 50);
            geometry = Fold(Fold(geometry, U32(node, 44)), U32(node, 48));
            structure = Fold(Fold(Fold(structure, id), (uint)parent), (uint)type);
            if (type is 1 or 5 or 8 || kind is Kind.Icon or Kind.IconWithText or Kind.DragDrop or
                Kind.Portrait or Kind.Preview or Kind.Map or Kind.LeveCard)
            {
                preserved++;
                continue;
            }
            if (type > 1000 && controls.Contains((uint)type)) continue;
            if (type is not (2 or 3 or 4))
            {
                missing++;
                if (problems.Count < 10) Problem($"owner {owner} node {id} unsupported node type {type}");
                else issues++;
                continue;
            }
            if (type == 3)
            {
                if (node.Length >= 112 && (node[70] & 0x80) != 0 && node[84] > 0 && w > 0 && h > 0)
                {
                    var ink = U32(node, 92);
                    bool fromSheet = (node[108] & 2) != 0;
                    if ((!fromSheet || colours.TryGetValue(ink, out ink)) && (ink & 255) > 0 &&
                        ThemeSpec.Contrast(ink >> 8, background) < 4.5)
                    {
                        contrastRisks++;
                        if (problems.Count<10 || contrastExamples.Count<4)
                        {
                            string detail = $"owner {owner} text {id} {w}x{h} potential low contrast · #{ink>>8:X6} on #{background:X6} before runtime adjustments";
                            if (contrastExamples.Count < 4) contrastExamples.Add(detail);
                            Problem(detail);
                        }
                        else issues++;
                    }
                    if (siblings.TryGetValue(parent, out var last) && Overlaps(last, x, y, w, h))
                        Problem($"owner {owner} text {last.Node}/{id} possible overlap, verify active state");
                    siblings[parent] = new(id, x, y, w, h);
                }
                continue;
            }
            if (node.Length < 96) throw new InvalidDataException();
            uint list = U32(node, 88), index = U32(node, 92);
            if (!parts.TryGetValue(list, out var partList) || index >= partList.Length)
            {
                missing++;
                Problem($"owner {owner} node {id} unresolved part {list}/{index}, possibly dynamic");
                continue;
            }
            var part = partList[index];
            if (!assets.TryGetValue(part.Asset, out var asset))
            {
                preserved++;
                continue;
            }
            var file = asset.File;
            bool unresolved = file.Missing || part.W == 0 || part.H == 0 ||
                file.W > 0 && (part.X + part.W > file.W || part.Y + part.H > file.H);
            bool protectedArt = type == 2 && kind == null && asset.Rule.Length == 0 && w > 80 && h > 64;
            if (protectedArt) { preserved++; continue; }
            bool candidate = !unresolved && asset.Rule.Length > 0 && w > 0 && h > 0;
            if (candidate) matched++; else missing++;
            bool stretched = type == 2 && w is > 0 and <= 64 && h is > 0 and <= 64 &&
                Math.Abs(w * part.H - h * part.W) > (long)w * part.H / 4;
            if (candidate && !stretched && examples.Count >= 3) continue;
            if ((!candidate || stretched) && problems.Count >= 10) { issues++; continue; }
            string scope = kind.HasValue ? $"{kind} {owner}" : $"widget {owner}";
            string label = $"{scope} node {id} parent {parent} {(type == 4 ? "grid" : "image")} {w}x{h} part {list}/{index} {asset.Name} [{part.X},{part.Y},{part.W},{part.H}]";
            if (unresolved) Problem(label + " unresolved texture or UV bounds");
            else if (stretched) Problem(label + " possible aspect mismatch");
            else if (!candidate) Problem(label + " no verified rule or dynamic size");
            else examples.Add(label + $" {asset.Rule} candidate, destination {w}x{h}");
        }
        return offset;
    }

    private static bool Overlaps(Box a, int x, int y, int w, int h)
    {
        long dx = Math.Min(x + w, a.X + a.W) - Math.Max(x, a.X);
        long dy = Math.Min(y + h, a.Y + a.H) - Math.Max(y, a.Y);
        return dx > 0 && dy > 0 && dx * dy * 2 > Math.Min((long)w * h, (long)a.W * a.H);
    }
}
