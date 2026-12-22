using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

// A draw transaction never owns game memory. Only existing typed, visible
// backgrounds are considered, never text, icons, collisions, children of list
// renderers, gauge fills, progress values, node geometry or input handlers.
internal sealed unsafe class NativeDraw
{
    private struct Undo
    {
        public AtkResNode* Owner;
        public AtkComponentBase* Component;
        public AtkResNode* Node;
        public int OwnerIndex, NodeIndex;
        public uint NodeId;
        public Slice Before;
        public AtkUldPartsList* Borrowed;
        public Paint Original, Applied;
    }

    private readonly struct Slice(AtkNineGridNode* grid)
    {
        private readonly AtkUldPartsList* list = grid->PartsList;
        private readonly uint id = grid->PartId;
        private readonly short top = grid->TopOffset, bottom = grid->BottomOffset,
            left = grid->LeftOffset, right = grid->RightOffset;
        private readonly byte partsType = grid->PartsTypeRenderType;

        internal void Restore(AtkNineGridNode* grid)
        {
            grid->TopOffset = top;
            grid->BottomOffset = bottom;
            grid->LeftOffset = left;
            grid->RightOffset = right;
            grid->PartsTypeRenderType = partsType;
            grid->PartId = id;
            grid->PartsList = list;
        }
    }

    private struct Paint
    {
        private short red, green, blue, red2, green2, blue2;
        private byte alpha, alpha2;

        public Paint(AtkResNode* n)
        {
            red = n->AddRed; green = n->AddGreen; blue = n->AddBlue;
            red2 = n->AddRed_2; green2 = n->AddGreen_2; blue2 = n->AddBlue_2;
            alpha = n->Color.A; alpha2 = n->Alpha_2;
        }

        public void Tint(Vector3 v, float opacity)
        {
            static short Add(short x, float a) => (short)Math.Clamp(x + (int)MathF.Round(a), -255, 255);
            red = Add(red, v.X); green = Add(green, v.Y); blue = Add(blue, v.Z);
            red2 = Add(red2, v.X); green2 = Add(green2, v.Y); blue2 = Add(blue2, v.Z);
            alpha = (byte)MathF.Round(alpha * opacity);
            alpha2 = (byte)MathF.Round(alpha2 * opacity);
        }

        // Merge field-by-field. A newer tint or native timeline change wins.
        public readonly bool Replace(AtkResNode* n, Paint expected)
        {
            bool ok = true;
            if (n->AddRed == expected.red) n->AddRed = red; else ok = false;
            if (n->AddGreen == expected.green) n->AddGreen = green; else ok = false;
            if (n->AddBlue == expected.blue) n->AddBlue = blue; else ok = false;
            if (n->AddRed_2 == expected.red2) n->AddRed_2 = red2; else ok = false;
            if (n->AddGreen_2 == expected.green2) n->AddGreen_2 = green2; else ok = false;
            if (n->AddBlue_2 == expected.blue2) n->AddBlue_2 = blue2; else ok = false;
            if (n->Color.A == expected.alpha) n->Color.A = alpha; else ok = false;
            if (n->Alpha_2 == expected.alpha2) n->Alpha_2 = alpha2; else ok = false;
            return ok;
        }
    }

    private readonly Undo[] undo = new Undo[96];
    private readonly HoverMotion motion = new();
    private AtkUnitBase* unit;
    public nint Address => (nint)unit;
    public int Count { get; private set; }
    public int Conflicts { get; private set; }
    public bool Detached { get; private set; }
    public int Depth;
    public string GroupId = "";

    private static bool Valid(AtkUldManager* m) => m->NodeList != null &&
        m->NodeListCount is > 0 and <= 4096 && m->NodeListCount <= m->NodeListSize;

    private static bool Visible(AtkResNode* n) => n != null && (n->NodeFlags & NodeFlags.Visible) != 0;
    private static bool IsComponent(AtkResNode* n) => (ushort)n->Type >= 1000;
    private static bool Backing(AtkResNode* n, int w, int h) =>
        Visible(n) && n->Type == NodeType.NineGrid && n->Width >= w && n->Height >= h &&
        n->Width <= 8192 && n->Height <= 8192 && n->Color.A > 0;

    public void Begin(AtkUnitBase* addon, NativeGroup group, NativeStyle style, NativeAtlas.Plate* plates, long now)
    {
        if (unit != null) throw new InvalidOperationException("Nested use of one native transaction");
        Conflicts = 0;
        Detached = false;
        Depth = 0;
        GroupId = group.Id;
        if (addon == null || !style.Enabled) return;
        unit = addon;
        var manager = &unit->UldManager;
        if (!Visible(unit->RootNode) || manager->LoadedState != AtkLoadState.Loaded ||
            !Valid(manager) || manager->BaseType != AtkUldManagerBaseType.Widget)
            return;

        bool broadHud = group.Id is "party" or "alliance" or "hotbars" or "cross" or "tracker" or "chat" or "notify" or "map";
        int largest = -1;
        long best = 0;
        int budget = 4096;
        for (int i = 0; i < manager->NodeListCount && Count < undo.Length && budget > 0; ++i)
        {
            var n = manager->NodeList[i];
            if (!Visible(n)) continue;
            if (IsComponent(n))
            {
                Component(i, group, style, plates, now, ref budget);
                continue;
            }

            if ((group.Hud && !broadHud) || !Backing(n, 76, 30)) continue;
            long area = (long)n->Width * n->Height;
            // HUD never replaces the artwork, and only a broad plate spanning
            // most of the root qualifies. Skip cells, cooldowns and status rows.
            var root = unit->RootNode;
            if (group.Hud && (root->Width == 0 || root->Height == 0 ||
                n->Width < root->Width * .72f || n->Height < root->Height * .72f)) continue;
            if (area > best) { largest = i; best = area; }
        }

        if (largest < 0) return;
        bool standalone = unit->WindowNode == null || group.Id == "item";
        if (standalone || style.Panels)
            PaintGrid(-1, largest, group.Id == "item" ? Surface.Tooltip : standalone ? Surface.Window : Surface.Panel,
                style, group.Hud ? null : plates, 0);
        if (group.Hud || !style.Panels) return;
        for (int i = 0; i < manager->NodeListCount && Count < undo.Length; i++)
        {
            var n = manager->NodeList[i];
            if (i != largest && Backing(n, 96, 56) && (long)n->Width * n->Height < best * .90)
                PaintGrid(-1, i, Surface.Panel, style, plates, 0);
        }
    }

    private void Component(int parent, NativeGroup group, NativeStyle style, NativeAtlas.Plate* plates, long now, ref int budget)
    {
        var owner = (AtkComponentNode*)unit->UldManager.NodeList[parent];
        var component = owner->Component;
        if (component == null || component->OwnerNode != owner) return;
        var m = &component->UldManager;
        if (m->BaseType != AtkUldManagerBaseType.Component || m->Objects == null || !Valid(m)) return;
        if (m->LoadedState != AtkLoadState.Loaded && (component->ComponentFlags & 1) == 0) return;
        var type = ((AtkUldComponentInfo*)m->Objects)->ComponentType;
        bool tab = type is ComponentType.Tab or ComponentType.RadioButton;
        bool button = type == ComponentType.Button || tab;
        bool border = type == ComponentType.GaugeBar;
        bool window = type == ComponentType.Window;
        bool input = type is ComponentType.TextInput or ComponentType.NumericInput;
        if (group.Hud && !border && !(tab && group.Id == "chat")) return;
        if (!(button || window || border || input) || (input || border) && !style.Panels ||
            tab && !style.Tabs || type == ComponentType.Button && !style.Buttons) return;

        bool focus = false, selected = false;
        AtkResNode* exact = null;
        if (button)
        {
            var b = (AtkComponentButton*)component;
            exact = b->ButtonBGNode;
            if (exact == null) return;
            selected = tab && (b->Flags & (1u << 18)) != 0;
            focus = unit->FocusNode == (AtkResNode*)owner || unit->ComponentFocusNode == (AtkResNode*)owner;
        }
        else if (border)
        {
            exact = (AtkResNode*)((AtkComponentGaugeBar*)component)->BorderNineGridNode;
            if (exact == null) return;
        }

        long area = 0;
        int background = -1;
        for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
        {
            var n = m->NodeList[j];
            if (n == null) continue;
            if (button && (unit->CursorTarget == n || unit->FocusNode == n)) focus = true;
            if (exact != null && n != exact || !Backing(n, window ? 64 : 32, border ? 4 : 14)) continue;
            long size = (long)n->Width * n->Height;
            if (size > area) { area = size; background = j; }
        }
        if (background < 0) return;
        float glow = 0;
        if (button && (((AtkResNode*)owner)->NodeFlags & NodeFlags.Enabled) != 0)
            glow = motion.Sample(unit->Id, ((AtkResNode*)owner)->NodeId, now, focus, style);
        var kind = selected ? Surface.Selected : button ? Surface.Button : window ? Surface.Window : Surface.Panel;
        PaintGrid(parent, background, kind, style, border || group.Hud ? null : plates, glow);
    }

    private void PaintGrid(int parent, int index, Surface kind, NativeStyle style, NativeAtlas.Plate* plates, float glow)
    {
        if (Count >= undo.Length) return;
        AtkResNode* owner = parent < 0 ? null : unit->UldManager.NodeList[parent];
        var cm = owner == null ? null : ((AtkComponentNode*)owner)->Component;
        var n = cm == null ? unit->UldManager.NodeList[index] : cm->UldManager.NodeList[index];
        for (int i = 0; i < Count; ++i) if (undo[i].Node == n) return;
        var grid = (AtkNineGridNode*)n;
        var list = grid->PartsList;
        if (list == null || list->Parts == null || list->PartCount is 0 or > 4096 || grid->PartId >= list->PartCount)
            return;
        var asset = list->Parts[grid->PartId].UldAsset;
        // A kernel/crest texture already installed by another provider is not ours.
        if (asset == null || asset->AtkTexture.TextureType != TextureType.Resource || asset->AtkTexture.Resource == null)
        {
            Conflicts++;
            return;
        }

        ref var change = ref undo[Count];
        change = new Undo
        {
            Owner = owner, OwnerIndex = parent, Component = cm, Node = n, NodeIndex = index,
            NodeId = n->NodeId, Original = new Paint(n), Before = new Slice(grid)
        };
        var plate = plates == null ? null : plates + (int)kind;
        if (plate != null && plate->List.PartCount == 1 && grid->BlendMode == 0)
            change.Borrowed = &plate->List;
        var tint = GlassAtlas.Color(kind == Surface.Selected ? style.Accent : style.Tint);
        var addition = GlassAtlas.Color(style.Accent) * glow * 53f;
        var opacity = 1f;
        if (change.Borrowed == null)
        {
            addition += tint * (69f - GlassAtlas.Clamp(style.Contrast) * 36f);
            opacity = Math.Max(.5f, GlassAtlas.Clamp(style.Opacity, .85f));
        }
        change.Applied = change.Original;
        change.Applied.Tint(addition, opacity);
        // The undo entry is live before the first field changes.
        Count++;
        if (change.Borrowed != null)
        {
            short slice = (short)Math.Min((int)plate->Slice, (Math.Min((int)n->Width, n->Height) - 1) / 2);
            grid->PartId = 0;
            grid->PartsTypeRenderType = 0;
            grid->TopOffset = grid->BottomOffset = grid->LeftOffset = grid->RightOffset = slice;
            grid->PartsList = change.Borrowed;
        }
        change.Applied.Replace(n, change.Original);
    }

    // Check the live owner's list before dereferencing an earlier node address.
    // A reordered list is fine. A removed node must not be dereferenced.
    private static bool Present(AtkUldManager* m, int index, AtkResNode* node)
    {
        if (!Valid(m)) return false;
        if (index >= 0 && index < m->NodeListCount && m->NodeList[index] == node) return true;
        for (int i = 0; i < m->NodeListCount; ++i)
            if (m->NodeList[i] == node) return true;
        return false;
    }

    private bool Found(in Undo change)
    {
        var m = &unit->UldManager;
        if (change.Owner != null)
        {
            if (!Present(m, change.OwnerIndex, change.Owner) || !IsComponent(change.Owner) ||
                ((AtkComponentNode*)change.Owner)->Component != change.Component) return false;
            m = &change.Component->UldManager;
        }
        return Present(m, change.NodeIndex, change.Node) &&
            change.Node->Type == NodeType.NineGrid && change.Node->NodeId == change.NodeId;
    }

    public void Restore()
    {
        while (Count > 0)
        {
            ref var change = ref undo[--Count];
            if (!Found(in change))
            {
                Conflicts++;
                if (change.Borrowed != null) Detached = true;
                change = default;
                continue;
            }
            var grid = (AtkNineGridNode*)change.Node;
            if (change.Borrowed != null)
            {
                if (grid->PartsList == change.Borrowed) change.Before.Restore(grid);
                else
                {
                    // Another listener may restore its snapshot (our borrowed
                    // pointer) after this callback. Do not release the atlas.
                    Conflicts++;
                    Detached = true;
                }
            }
            if (!change.Original.Replace(change.Node, change.Applied)) Conflicts++;
            change = default;
        }
        unit = null;
        Depth = 0;
    }
}

// Fixed-size state keyed by native IDs, never by a retained pointer.
internal sealed class HoverMotion
{
    private struct Slot { public ulong Key; public float Amount; public long Time; }
    private readonly Slot[] samples = new Slot[256];

    internal float Sample(ushort id, uint nodeId, long now, bool focused, NativeStyle style)
    {
        float target = focused ? GlassAtlas.Clamp(style.Hover) : 0;
        if (style.ReducedMotion || style.Quality == 0) return target;
        ulong key = ((ulong)id << 32) | nodeId;
        ref var slot = ref samples[(int)((id * 197u + nodeId) & 255)];
        if (slot.Key != key || now < slot.Time || now - slot.Time > 500)
            slot = new Slot { Key = key, Time = now - 16 };
        var elapsed = Math.Clamp(now - slot.Time, 0, 100);
        float speed = float.IsFinite(style.Speed) ? Math.Clamp(style.Speed, .25f, 3) : 1;
        slot.Amount += (target - slot.Amount) * (1 - MathF.Exp(-elapsed * speed / 67f));
        slot.Time = now;
        return slot.Amount;
    }
}
