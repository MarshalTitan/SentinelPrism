using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    private bool SupportDesk { get; set; }

    // Slot captions come from a separate one-line tooltip, even when an item
    // comparison is also open. Never identify a slot by reading localized text.
    private bool CompactTip => GroupId == "item" &&
        name is ("Tooltip" or "ToolTip" or "Description" or "HelpWindow" or "MultipleHelpWindow") &&
        unit != null && unit->RootNode != null && unit->RootNode->Width <= 512 && unit->RootNode->Height <= 52;

    // The generic 48-pixel menu threshold excludes short slot captions.
    // Match the popup's own full-size backing instead. The original node and
    // native text offset supply padding and position at every game UI scale.
    private bool SlotBacking(AtkResNode* n)
    {
        if (!Visible(n) || n->Color.A == 0 || n->Width is < 16 or > 512 ||
            n->Height is < 12 or > 52 || n->Type is not (NodeType.NineGrid or NodeType.Image))
            return false;
        var root = unit->RootNode;
        if (n->Width + 8 < root->Width || n->Height + 8 < root->Height ||
            root->Width != 0 && n->Width > root->Width + 8 ||
            root->Height != 0 && n->Height > root->Height + 8) return false;
        var source = Resource(n);
        return source != null && source->IconId is (0 or uint.MaxValue) &&
            (n->Type == NodeType.NineGrid || Sheet(n) is Asset.Tip or Asset.Shell or Asset.List);
    }

    private static bool DeskStrip(AtkResNode* n)
    {
        if (n->Width is < 60 or > 1600 || n->Height is < 10 or > 48 || n->Width < n->Height * 3) return false;
        var texture = Resource(n);
        return texture != null && texture->IconId is (0 or uint.MaxValue) &&
            (n->Type == NodeType.NineGrid || Sheet(n) is Asset.Strip or Asset.List);
    }

    // Notices, FAQ and reply lists can contain their own rows, search fields
    // and scrollbars. Walk the same checked owner chain used for rollback.
    private bool SupportPart(MenuPath* path, int index, AtkResNode* n, uint hash,
        NativeStyle style, NativeAtlas.Plate* plates, long now)
    {
        int depth = path->Depth - 1;
        var current = path->Steps[depth];
        var parent = depth == 0 ? default : path->Steps[depth - 1];
        var role = current.Type;
        if (parent.Type == ComponentType.ScrollBar || Divider(n,hash))
            return DetailPart(path,index,n,hash,style,plates,now);

        bool grid = n->Type == NodeType.NineGrid;
        var owner = (AtkResNode*)current.Owner;
        bool focused = (owner->NodeFlags & NodeFlags.Enabled) != 0 &&
            (owner == unit->CursorTarget || owner == unit->FocusNode || owner == unit->ComponentFocusNode ||
             n == unit->CursorTarget || n == unit->FocusNode);
        Surface kind;
        if (role == ComponentType.TextInput && style.Panels && n->Width >= 32 &&
            n->Height is >= 12 and <= 768 && (grid || SharedSheets.GetValueOrDefault(hash) == "input") &&
            n->Width >= owner->Width * .65f && n->Height >= owner->Height * .65f)
            kind = focused ? Surface.Button : Surface.Inactive;
        else if (style.Panels && role is (ComponentType.ListItemRenderer or ComponentType.Base) && DeskStrip(n))
        {
            bool selected = false;
            if (role == ComponentType.ListItemRenderer && parent.Type is ComponentType.List or ComponentType.TreeList)
            {
                var list = (AtkComponentList*)parent.Component;
                int item = ((AtkComponentListItemRenderer*)current.Component)->ListItemIndex;
                selected = list->SelectedItemIndex >= 0 && item == list->SelectedItemIndex;
                focused |= list->HoveredItemIndex >= 0 && item == list->HoveredItemIndex &&
                    (owner->NodeFlags & NodeFlags.Enabled) != 0;
            }
            kind = selected ? Surface.Selected : focused ? Surface.Button : Surface.Row;
        }
        else if (role is ComponentType.CheckBox or ComponentType.Button or ComponentType.Tab or ComponentType.RadioButton)
        {
            bool tab = role is ComponentType.Tab or ComponentType.RadioButton;
            bool heading = role == ComponentType.CheckBox;
            if (tab ? !style.Tabs : heading ? !style.Panels : !style.Buttons) return false;
            var control = (AtkComponentButton*)current.Component;
            // Expand arrows, link glyphs and message icons remain native.
            if (n->Width < 28 || n->Height is < 10 or > 64 || n->Width <= n->Height ||
                n->Width < owner->Width * .65f || (!grid && Sheet(n) is not (Asset.Strip or Asset.Button or Asset.Tab)) ||
                n != control->ButtonBGNode && !tab && !DeskStrip(n)) return false;
            kind = (tab || heading) && control->IsChecked ? Surface.Selected :
                focused ? Surface.Button : tab ? Surface.Inactive : heading ? Surface.Row : Surface.Button;
        }
        else return false;

        float glow = focused ? motion.Sample(unit->Id,owner->NodeId,now,true,style) * .55f : 0;
        PaintGrid(-1,index,kind,style,plates,glow,path:path,leaf:n);
        return true;
    }
}
