using System.Text;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace SentinelPrism;

// One opt-in in-memory sample. Keep only value data from the same framework
// draw, never addon text, path strings, icons, native addresses or player IDs.
internal sealed partial class Coverage
{
    internal readonly record struct Shape(string Scope, uint Node, NodeType Kind, int X, int Y,
        ushort W, ushort H, uint Part, uint Sheet, ushort U, ushort V, ushort Width, ushort Height, string Result);

    internal sealed class Sample
    {
        internal long Next;
        internal int Swaps, Tints, Hidden, Skips, Icons, Headings;
        internal readonly HashSet<Shape> Parts = [];
    }

    private readonly Dictionary<string,Sample> windows = new(StringComparer.Ordinal);
    private readonly HashSet<string> off = new(StringComparer.Ordinal), missing = new(StringComparer.Ordinal);
    private long until;
    private int samples;
    private bool limited;
    internal bool Session => until == long.MaxValue;
    private long pausedAt;
    internal bool Paused => pausedAt != 0;
    internal bool Running => Active(Paused ? pausedAt : Environment.TickCount64);
    internal void Pause(bool pause)
    {
        if (pause && !Paused && Running) pausedAt = Environment.TickCount64;
        if (pause || !Paused) return;
        if (until != 0 && !Session) until += Environment.TickCount64 - pausedAt;
        pausedAt = 0;
    }
    internal bool Active(long now) => until != 0 && now < until;
    internal string Summary => $"{windows.Count} sampled · {missing.Count} unlisted · {off.Count} off";
    internal void Clear()
    {
        pausedAt = until = 0;
        windows.Clear();
        off.Clear();
        missing.Clear();
        samples = 0;
        limited = false;
    }
    internal void Start(long now, bool session = false)
    {
        Clear();
        until = session ? long.MaxValue : now + 15 * 60_000;
    }
    internal void Stop() => pausedAt = until = 0;

    internal void Unlisted(string name)
    {
        if (Other.Contains(name)) missing.Add(name);
    }
    internal void Disabled(string name)
    {
        if (!windows.ContainsKey(name)) off.Add(name);
    }

    internal void Inspect(NativeDraw draw, string name, long now)
    {
        if (!Active(now)) return;
        if (!windows.TryGetValue(name, out var sample))
        {
            if (windows.Count >= 1024) { limited = true; return; }
            windows.Add(name, sample = new());
            off.Remove(name);
        }
        // Preserve short-lived matches even when the gallery switches between
        // pages faster than the more expensive structural sampling interval.
        sample.Icons = Math.Max(sample.Icons, draw.SymbolsDrawn);
        sample.Headings = Math.Max(sample.Headings, draw.Headings);
        sample.Swaps = Math.Max(sample.Swaps, draw.Replaced);
        sample.Tints = Math.Max(sample.Tints, draw.Count - draw.Replaced - draw.Hidden);
        sample.Hidden = Math.Max(sample.Hidden, draw.Hidden);
        sample.Skips = Math.Max(sample.Skips, draw.Conflicts);
        if (now < sample.Next) return;
        sample.Next = now + 1600;
        if (samples >= 720) { limited = true; return; }
        int before = sample.Parts.Count;
        if (before < 18) draw.Describe(sample, Math.Min(18, before + 720 - samples));
        samples += sample.Parts.Count - before;
    }

    internal void Append(StringBuilder text)
    {
        if (windows.Count + off.Count + missing.Count == 0 && !Running) return;
        text.AppendLine($"Coverage v2 | {Summary} | running {Running} | limited {limited}");
        text.AppendLine($"Catalog {NativeCatalog.WindowCount} registered · {WatchOnlyCount} observation only");
        text.AppendLine("Observation only " + string.Join(" ", missing.Order(StringComparer.Ordinal)));
        text.AppendLine("Disabled or reserved " + string.Join(" ", off.Order(StringComparer.Ordinal)));
        text.AppendLine("Per-window peaks. Stock includes protected artwork. Parts are bounded samples.");
        foreach (var (name, s) in windows.OrderBy(x => x.Value.Swaps).ThenBy(x => x.Key, StringComparer.Ordinal))
        {
            text.AppendLine($"{name} swap {s.Swaps} tint {s.Tints} clear {s.Hidden} conflict {s.Skips} icons {s.Icons} headings {s.Headings}");
            foreach (var part in s.Parts)
                text.AppendLine($" {part.Scope}.{part.Node} {part.Kind} {part.X},{part.Y} {part.W}x{part.H} p{part.Part} {part.Sheet:X8} [{part.U},{part.V},{part.Width},{part.Height}] {part.Result}");
        }
    }
}

internal sealed unsafe partial class NativeDraw
{
    // Prefer frame layers in the report, then broad backings and control faces.
    // Only follow the same validated owner links as the renderer. No traversal
    // of arbitrary ancestors or list data, and no dereferences after Restore.
    internal void Describe(Coverage.Sample sample, int limit)
    {
        if (unit == null || Canvas || !Visible(unit->RootNode)) return;
        var root = &unit->UldManager;
        if (!Valid(root) || root->LoadedState != AtkLoadState.Loaded ||
            root->BaseType != AtkUldManagerBaseType.Widget) return;
        int budget = 2048;
        for (int pass = 0; pass < 2; pass++)
        for (int i = 0; i < root->NodeListCount && sample.Parts.Count < limit && budget-- > 0; ++i)
        {
            var node = root->NodeList[i];
            if (!Visible(node)) continue;
            if (!IsComponent(node))
            {
                if (pass == 0 && (node->Width >= 80 || GroupId == "menus" || name is ("Character" or "CharacterClass") && node->Width is >= 12 and <= 28)) DescribePart(sample, node, "root");
                continue;
            }
            var owner = (AtkComponentNode*)node;
            if (!Ready(owner->Component, owner)) continue;
            var m = &owner->Component->UldManager;
            var type = ((AtkUldComponentInfo*)m->Objects)->ComponentType;
            if (pass == 0 ? type != ComponentType.Window :
                type is not (ComponentType.Button or ComponentType.Tab or ComponentType.Base or
                    ComponentType.RadioButton or ComponentType.CheckBox or ComponentType.DropDownList or ComponentType.ListItemRenderer)) continue;
            string scope = $"{type}{node->NodeId}";
            for (int j = 0; j < m->NodeListCount && sample.Parts.Count < limit && budget-- > 0; ++j)
                DescribePart(sample, m->NodeList[j], scope);
        }
    }

    private void DescribePart(Coverage.Sample sample, AtkResNode* n, string scope)
    {
        if (!Visible(n) || n->Type is not (NodeType.Image or NodeType.NineGrid) ||
            n->Width < 12 || n->Height < 8 || n->Width > 8192 || n->Height > 8192) return;
        for (int k = 0; k < Count; k++)
        {
            ref var u = ref undo[k];
            if (u.Node != n) continue;
            if (u.Symbol && GroupId != "menus") return;
            AddShape(sample, n, scope, u.SourcePart, u.SourceSheet, u.U, u.V, u.W, u.H, u.Symbol ? "menu icon" : u.Cleared ? "clear" :
                u.Borrowed == null ? "tint" : u.Kind.ToString());
            return;
        }
        var resource = Resource(n);
        if (resource == null || resource->IconId != 0 && resource->IconId != uint.MaxValue) return;
        uint part = n->Type == NodeType.Image ? ((AtkImageNode*)n)->PartId : ((AtkNineGridNode*)n)->PartId;
        var list = n->Type == NodeType.Image ? ((AtkImageNode*)n)->PartsList : ((AtkNineGridNode*)n)->PartsList;
        var src = list->Parts[part];
        AddShape(sample, n, scope, part, resource->TexPathHash, src.U, src.V, src.Width, src.Height, "stock");
    }

    private static void AddShape(Coverage.Sample sample, AtkResNode* n, string scope, uint part, uint sheet, ushort u, ushort v, ushort w, ushort h, string state)
        => sample.Parts.Add(new(scope, n->NodeId, n->Type, (int)n->X, (int)n->Y, n->Width, n->Height, part, sheet, u, v, w, h, state));
}
