using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    private bool popup, extended;
    internal int ButtonsDrawn { get; private set; }
    internal int PopupFrames { get; private set; }
    internal int Insets { get; private set; }

    private void ConfigureControls()
    {
        ButtonsDrawn = PopupFrames = Insets = 0;
        popup = GroupId is "context" or "item" || name is "SystemMenu" or "CharaCardEditMenu" or
            "HousingSubmenu" or "SelectString" or "SelectIconString";
        // Apply shared nested control rules across opted-in windows.
        // Keep protected canvases out of this path.
        extended = !Canvas;
        paper |= name is "Orchestrion" or "OrchestrionINN" or "OrchestrionFurniture" or "VVDFinder" or "VVDNotebook";
        rows |= popup || paper || GroupId is "social" or "workshop" or "letters" or "layout" or "configuration" or "activity" or "menus" or
            "duties" or "blu" or "collection" or "character" or "equipment" or "progress" or "gather" or "market" or "retainer" or "shop" or "supply" || name is "TelepotTown" or "TeleportSetting";
    }

    // Only inspect an actual image/grid part, never a portrait, crest or
    // external texture. An image's type alone cannot identify its purpose.
    private static AtkTextureResource* Resource(AtkResNode* n)
    {
        if (n == null || n->Type is not (NodeType.Image or NodeType.NineGrid)) return null;
        bool image = n->Type == NodeType.Image;
        var list = image ? ((AtkImageNode*)n)->PartsList : ((AtkNineGridNode*)n)->PartsList;
        uint id = image ? ((AtkImageNode*)n)->PartId : ((AtkNineGridNode*)n)->PartId;
        if (list == null || list->Parts == null || list->PartCount is 0 or > 4096 || id >= list->PartCount)
            return null;
        var asset = list->Parts[id].UldAsset;
        if (asset == null || asset->AtkTexture.TextureType != TextureType.Resource) return null;
        return asset->AtkTexture.Resource;
    }

    // The stock window gradient is an inset *image* with square corners.
    // Alternate theme paths can have an unknown hash. Use the stock layout
    // only inside a verified Window component, never at the addon root.
    private static bool Inset(AtkResNode* layer, AtkResNode* face)
    {
        if (!Visible(layer) || layer->Type != NodeType.Image || face->Width < 90 || face->Height < 55)
            return false;
        // The measured inset can differ slightly when a skin uses a padded
        // border. Only the window's dedicated gradient slot gets that margin.
        int margin = layer->NodeId == 9 ? 4 : 1;
        if (Math.Abs(layer->Width + 8 - face->Width) > margin || Math.Abs(layer->Height + 16 - face->Height) > margin ||
            Math.Abs(layer->X - face->X - 4) > margin || Math.Abs(layer->Y - face->Y - 4) > margin)
            return false;
        var source = Resource(layer);
        // WindowA's inset is node 9. The resource may carry a sentinel ID
        // when loaded by ULD path. Identity also requires the exact geometry.
        return source != null && (source->IconId is 0 or uint.MaxValue || layer->NodeId == 9) &&
            Sheet(layer) is Asset.Gradient or Asset.Unknown;
    }

    private void Button(int parent, int child, AtkComponentBase* cm, NativeStyle style, NativeAtlas.Plate* plates,
        long now, ref int budget)
    {
        var owner = (AtkResNode*)cm->OwnerNode;
        if (SplitControl(parent, child, cm, style, plates, now, ref budget)) return;
        var button = (AtkComponentButton*)cm;
        var m = &cm->UldManager;
        bool focus = unit->FocusNode == owner || unit->ComponentFocusNode == owner || unit->CursorTarget == owner;
        int best = -1, score = -1;
        for (int i = 0; i < m->NodeListCount && budget-- > 0; i++)
        {
            var n = m->NodeList[i];
            if (!Visible(n)) continue;
            if (n == unit->CursorTarget || n == unit->FocusNode) focus = true;
            if (n->Type is not (NodeType.Image or NodeType.NineGrid) || n->Color.A == 0 ||
                n->Width is < 28 or > 2048 || n->Height < 10 || Canvas && n->Height > 48) continue;
            bool exact = button->ButtonBGNode == n;
            bool stock = Sheet(n) == Asset.Button;
            bool wide = n->Height <= 60 && n->Width >= n->Height * 1.6f &&
                (owner->Width == 0 || n->Width >= owner->Width * .65f);
            if (n->Type == NodeType.Image)
            {
                if (!wide || !(stock || extended && exact && button->ButtonTextNode != null)) continue;
                var texture = Resource(n);
                if (texture == null || texture->IconId != 0) continue;
            }
            else if (!exact && !(wide && (stock || extended))) continue;
            int rank = (exact ? 4000000 : 0) + (stock ? 2000000 : 0) + n->Width * Math.Min(512,(int)n->Height);
            if (rank > score) { score = rank; best = i; }
        }
        if (best < 0) return;
        float glow = (owner->NodeFlags & NodeFlags.Enabled) == 0 ? 0 :
            motion.Sample(unit->Id, owner->NodeId, now, focus, style);
        int before = Count;
        PaintGrid(parent, best, Surface.Button, style, plates, glow, child);
        if (Count != before) ButtonsDrawn++;
    }

    // Unlike a regular menu row, the popup backing can be hundreds of
    // pixels high. Change the backing once and leave all row labels,
    // controller selection, disabled states and row hover graphics in place.
    private void Menu(int parent, int child, AtkComponentBase* cm, NativeStyle style,
        NativeAtlas.Plate* plates, ref int budget)
    {
        var m = &cm->UldManager;
        var owner = (AtkResNode*)cm->OwnerNode;
        int found = -1;
        long best = 0;
        for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
        {
            var n = m->NodeList[j];
            if (!Visible(n) || n->Type is not (NodeType.NineGrid or NodeType.Image)) continue;
            if (CompactTip)
            {
                if (!SlotBacking(n)) continue;
            }
            else
            {
                if (n->Width < 48 || n->Height < 14) continue;
                bool known = Sheet(n) == Asset.List || TipBacking(n);
                if (!known && (n->Type != NodeType.NineGrid || n->Height < 32 ||
                    n->Width < owner->Width * .78f || n->Height < owner->Height * .78f)) continue;
            }
            long area = (long)n->Width * n->Height;
            if (area > best) { found = j; best = area; }
        }
        if (found < 0) return;
        int before = Count;
        PaintGrid(parent, found, Surface.Tooltip, style, plates, 0, child);
        if (Count != before) PopupFrames++;
    }

    // The open drop-down list owns its checkbox and rows. Nested fields
    // use the same asset filters when the parent is already one level deep.
    private void NestedField(int parent, int child, AtkComponentBase* cm, NativeStyle style,
        NativeAtlas.Plate* plates, ref int budget)
    {
        var m = &cm->UldManager;
        bool open = ((AtkComponentDropDownList*)cm)->IsOpen;
        for (int i = 0; i < m->NodeListCount && budget-- > 0; i++)
        {
            var n = m->NodeList[i];
            if (!Backing(n,32,10)) continue;
            if (n->Height <= 64 && DropDownAsset(n,Surface.Button))
                PaintGrid(parent,i,open ? Surface.Selected : Surface.Button,style,plates,0,child);
            else if (open && style.Panels && DropDownAsset(n,Surface.Tooltip))
                PaintGrid(parent,i,Surface.Tooltip,style,plates,0,child);
        }
    }
}
