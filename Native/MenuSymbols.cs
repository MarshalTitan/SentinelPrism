using System.Runtime.CompilerServices;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    // A command can live below a recycled list row, its drag target and its Icon.
    // Retain the precise route for one draw only. Restore walks the same chain
    // from the root and never uses a component after its owner has changed.
    private const int MenuDepth = 6;
    private enum Link : byte { Slot, Row, Drag, Icon, ClassSlot, ClassTabs }
    private struct Hop
    {
        public AtkComponentNode* Owner;
        public AtkComponentBase* Component;
        public int Key;
        public ComponentType Type;
        public Link Via;
    }
    [InlineArray(MenuDepth)]
    private struct Route { private Hop first; }
    private struct MenuPath
    {
        public Route Steps;
        public int Depth;
        public bool IconImage;
    }

    private static AtkComponentNode* Linked(AtkComponentBase* cm, ComponentType type, Link via, int key)
    {
        if (via == Link.Row) return (AtkComponentNode*)Renderer(cm,key);
        AtkComponentBase* next = null;
        if (via == Link.Drag && type == ComponentType.ListItemRenderer)
            next = (AtkComponentBase*)((AtkComponentListItemRenderer*)cm)->DragDropComponent;
        if (via == Link.Icon && type == ComponentType.DragDrop)
            next = (AtkComponentBase*)((AtkComponentDragDrop*)cm)->AtkComponentIcon;
        if (next == null || next->OwnerNode == null || next->OwnerNode->Component != next) return null;
        return next->OwnerNode;
    }

    private bool MenuFound(in Undo change)
    {
        var m = &unit->UldManager;
        AtkComponentBase* cm = null;
        ComponentType type = default;
        for (int i = 0; i < change.Menu.Depth; i++)
        {
            ref readonly var hop = ref change.Menu.Steps[i];
            if (hop.Via == Link.Slot)
            {
                if (!Present(m, hop.Key, (AtkResNode*)hop.Owner)) return false;
            }
            else if (hop.Via == Link.ClassTabs)
            {
                if (i != 0 || !ClassPageReady() ||
                    ((AddonCharacterClass*)unit)->TabsNode != (AtkComponentButton*)hop.Component ||
                    hop.Component->OwnerNode != hop.Owner) return false;
            }
            else if (hop.Via == Link.ClassSlot)
            {
                if (i != 0 || !ClassPageReady()) return false;
                var slots = ((AddonCharacterClass*)unit)->ClassComponents;
                if ((uint)hop.Key >= (uint)slots.Length || slots[hop.Key].Value != hop.Component ||
                    hop.Component->OwnerNode != hop.Owner) return false;
            }
            else if (cm == null || Linked(cm, type, hop.Via, hop.Key) != hop.Owner) return false;
            // A recycled slot can still point to the same owner while the
            // component is being unloaded or its ULD manager is rebuilt.
            if (!IsComponent((AtkResNode*)hop.Owner) || hop.Owner->Component != hop.Component ||
                !Ready(hop.Component, hop.Owner)) return false;
            cm = hop.Component;
            m = &cm->UldManager;
            if (((AtkUldComponentInfo*)m->Objects)->ComponentType != hop.Type) return false;
            type = hop.Type;
        }
        bool owned = change.Menu.IconImage
            ? cm != null && type == ComponentType.Icon && ((AtkComponentIcon*)cm)->IconImage == (AtkImageNode*)change.Node
            : Present(m, change.NodeIndex, change.Node);
        return owned && change.Node->Type == change.Type && change.Node->NodeId == change.NodeId;
    }

    private bool ClassPageReady() =>
        name=="CharacterClass" && unit->IsReady && sizeof(AddonCharacterClass)==0x8D8 &&
        unit->Name[..15].SequenceEqual("CharacterClass\0"u8);

    // The crafting buttons and other job rows need not be immediate children
    // of the root list. Use each live row only as a route to its images. The
    // texture or Icon foreground must still identify a known class or job.
    private void ClassSymbols(NativeStyle style)
    {
        if (!ClassPageReady()) return;
        var slots = ((AddonCharacterClass*)unit)->ClassComponents;
        MenuPath path = default;
        for (int i=0; i<slots.Length && Count<undo.Length; ++i)
        {
            var cm = slots[i].Value;
            if (cm==null || cm->OwnerNode==null || cm->OwnerNode->Component!=cm) continue;
            // One large row cannot exhaust the allowance for the next row.
            int budget = 64;
            MenuBranch(cm->OwnerNode,Link.ClassSlot,i,&path,style,ref budget);
        }
    }

    private void MenuSymbols(NativeStyle style)
    {
        int budget = 4096;
        MenuPath path = default;
        var root = &unit->UldManager;
        for (int i = 0; i < root->NodeListCount && budget-- > 0 && Count < undo.Length; ++i)
        {
            var n = root->NodeList[i];
            if (!Visible(n)) continue;
            if (n->Type == NodeType.Image) Symbol(-1, i, null, n, style);
            else if (IsComponent(n)) MenuBranch((AtkComponentNode*)n, Link.Slot, i, &path, style, ref budget);
        }
    }

    private void MenuBranch(AtkComponentNode* owner, Link via, int key, MenuPath* path, NativeStyle style, ref int budget)
    {
        if (path->Depth >= MenuDepth || budget-- <= 0 || Count >= undo.Length ||
            !Visible((AtkResNode*)owner) || !IsComponent((AtkResNode*)owner)) return;
        var cm = owner->Component;
        if (!Ready(cm, owner)) return;
        for (int i = 0; i < path->Depth; i++)
            if (path->Steps[i].Component == cm) return;
        var m = &cm->UldManager;
        var type = ((AtkUldComponentInfo*)m->Objects)->ComponentType;
        if (via != Link.ClassSlot && type is not (ComponentType.Base or ComponentType.Button or ComponentType.RadioButton or
            ComponentType.Tab or ComponentType.CheckBox or ComponentType.Icon or ComponentType.IconText or
            ComponentType.DragDrop or ComponentType.List or ComponentType.TreeList or ComponentType.ListItemRenderer or
            ComponentType.Multipurpose or ComponentType.Window or ComponentType.DropDownList)) return;
        int depth = path->Depth++;
        path->Steps[depth] = new Hop { Owner=owner, Component=cm, Key=key, Via=via, Type=type };

        if (type == ComponentType.Icon && ((AtkComponentIcon*)cm)->IconImage != null)
        {
            // This is the only image on the icon we want. Its frame, count,
            // combo border, cooldown and other indicators are separate nodes.
            path->IconImage = true;
            MenuImage((AtkResNode*)((AtkComponentIcon*)cm)->IconImage, cm, -1, path, style);
            path->IconImage = false;
        }
        else
        {
            Link edge = type == ComponentType.ListItemRenderer ? Link.Drag :
                type == ComponentType.DragDrop ? Link.Icon : Link.Slot;
            var linked = edge == Link.Slot ? null : Linked(cm, type, edge, -1);
            bool included = false;
            for (int j = 0; j < m->NodeListCount && budget-- > 0 && Count < undo.Length; j++)
            {
                var n = m->NodeList[j];
                if (!Visible(n)) continue;
                if (n->Type == NodeType.Image) MenuImage(n, cm, j, path, style);
                else if (IsComponent(n))
                {
                    if (n == (AtkResNode*)linked) included = true;
                    MenuBranch((AtkComponentNode*)n, Link.Slot, j, path, style, ref budget);
                }
            }
            if (!included && linked != null) MenuBranch(linked, edge, -1, path, style, ref budget);
            if (type is ComponentType.List or ComponentType.TreeList)
            {
                var list = (AtkComponentList*)cm;
                int start = Math.Max(0, list->FirstVisibleItemIndex);
                int end = Math.Min(Math.Min(list->ListLength, list->AllocatedItemRendererListLength),65536);
                for (int slot = start; slot < end && slot - start < 80 && budget-- > 0; slot++)
                    MenuBranch(Linked(cm, type, Link.Row, -2-slot), Link.Row, -2-slot, path, style, ref budget);
                for (int slot = 0; slot < list->NumCategoryRenderers && slot < 64 && budget-- > 0; slot++)
                    MenuBranch(Linked(cm, type, Link.Row, CategoryBase-slot), Link.Row, CategoryBase-slot, path, style, ref budget);
            }
        }
        path->Steps[depth] = default;
        path->Depth--;
    }

    private void MenuImage(AtkResNode* node, AtkComponentBase* cm, int index, MenuPath* trail, NativeStyle style)
    {
        if (!Visible(node) || node->Type != NodeType.Image || Count >= undo.Length) return;
        int cell = IconArt.Match(name, (AtkImageNode*)node, cm, unit);
        if (trail->Steps[0].Via==Link.ClassSlot && !IconArt.IsJob(cell)) return;
        if (cell < 0 || cell >= IconArt.Drawn || cell >= IconArt.Count || iconSheet == null ||
            !style.JobIcons && IconArt.IsJob(cell)) return;
        if (iconSheet[cell].List.PartCount == 0)
        {
            requestedIcons.Add(cell);
            return;
        }
        PaintGrid(-1, index, Surface.Button, style, null, 0, symbol:cell, path:trail, leaf:node);
    }
}
