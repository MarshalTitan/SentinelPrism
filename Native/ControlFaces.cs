using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    private bool TipBacking(AtkResNode* n) => GroupId == "item" &&
        n->Type == NodeType.Image && n->Width >= 100 && n->Height >= 38 &&
        Sheet(n) is Asset.Tip or Asset.Shell;

    // The book and the duty description are independent surfaces, even if
    // they share a root with the rest of a window. Never use the dark navigation
    // colour under the dark text of the duty description, or touch its banner.
    private bool SpecialPanel(int parent, int index, AtkResNode* n, NativeStyle style, NativeAtlas.Plate* plates)
    {
        if (!style.Panels || !Visible(n) || n->Color.A == 0 || n->Type is not (NodeType.Image or NodeType.NineGrid) ||
            n->Width < 120 || n->Height < 64 || n->Width > 4096 || n->Height > 4096) return false;
        if (name == "AOZNotebook" && Sheet(n) == Asset.Spellbook)
        {
            PaintGrid(parent, index, Surface.Window, style, plates, 0);
            return true;
        }
        if (name is not ("ContentsFinder" or "RaidFinder")) return false;
        float x = n->X;
        if (parent >= 0) x += unit->UldManager.NodeList[parent]->X;
        var sheet = Sheet(n);
        // The right page may be positioned on a parent container. Only
        // consult a verified member of this widget's own root node list.
        if (parent < 0 && x < 220 && n->ParentNode != null && n->ParentNode != unit->RootNode &&
            Present(&unit->UldManager, -1, n->ParentNode)) x += n->ParentNode->X;
        bool right = x >= 220 && n->Width >= 190 && n->Height >= 90;
        bool detail = sheet == Asset.Duty && n->Width >= 180 && n->Height >= 160;
        if (!detail && !(right && n->Type == NodeType.NineGrid)) return false;
        // A fallback tint would darken the book if the texture upload failed.
        if (plates != null) PaintGrid(parent, index, Surface.Paper, style, plates, 0);
        return true;
    }

    // In these two windows the segmented control is one Button. The wide
    // unselected track and sliding segment are separate visual nodes.
    // Rely on native positioning and visibility, never infer a selection from
    // its left/right order or change either half's hit area.
    private bool SplitControl(int parent, int child, AtkComponentBase* cm, NativeStyle style,
        NativeAtlas.Plate* plates, long now, ref int budget)
    {
        if (Canvas) return false;
        var owner = (AtkResNode*)cm->OwnerNode;
        if (owner->Width is < 68 or > 1100 || owner->Height is < 12 or > 64) return false;
        var m = &cm->UldManager;
        bool typed = unit->IsReady && (
            name == "CharacterClass" && sizeof(AddonCharacterClass) == 0x8D8 &&
            unit->Name[..15].SequenceEqual("CharacterClass\0"u8) && ((AddonCharacterClass*)unit)->TabsNode == (AtkComponentButton*)cm ||
            name == "ContentsFinder" && sizeof(AddonContentsFinder) == 0x1910 &&
            unit->Name[..15].SequenceEqual("ContentsFinder\0"u8) && ((AddonContentsFinder*)unit)->DutyTypeButton == (AtkComponentButton*)cm);
        // Some discipline switches combine the legends and backing in a
        // single texture. Without a visible, independent caption, keep
        // the entire face and prevent the generic Button fallback.
        bool discipline=typed && name=="CharacterClass";
        if (!discipline && name=="CharacterClass" && owner->Width>=180 &&
            unit->Name[..15].SequenceEqual("CharacterClass\0"u8))
        {
            // The addon can populate its TabsNode pointer after its node list.
            // Require the split track itself until that pointer is available.
            for(int j=0;j<m->NodeListCount && budget-- >0;j++)
            {
                var part=m->NodeList[j];
                if (Visible(part) && part->Type is NodeType.Image or NodeType.NineGrid &&
                    part->Width>=owner->Width*.8f && Sheet(part)==Asset.Split)
                { discipline=true; break; }
            }
        }
        int keep=Count, headings=Headings, adjusted=AdjustedInk;
        if (discipline && (plates==null || !DisciplineCaptions(parent,child,cm,style,ref budget)))
        {
            Rollback(keep);
            Headings=headings;
            AdjustedInk=adjusted;
            return true;
        }
        bool found = typed || discipline;
        int prior = Replaced;
        bool focus = unit->FocusNode == owner || unit->CursorTarget == owner || unit->ComponentFocusNode == owner;
        for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
        {
            var n = m->NodeList[j];
            if (!Visible(n) || n->Width < 28 || n->Height is < 10 or > 64 || n->Color.A == 0 ||
                n->Type is not (NodeType.Image or NodeType.NineGrid)) continue;
            var texture = Resource(n);
            if (texture == null || texture->IconId is not (0 or uint.MaxValue) ||
                !typed && Sheet(n) != Asset.Split) continue;
            float ratio = (float)n->Width / owner->Width;
            bool thumb = ratio is >= .40f and <= .60f ||
                name == "RecipeNote" && ratio is >= .26f and <= .38f;
            if (!thumb && (ratio is < .80f or > 1.12f)) continue;
            found = true;
            // A typed owner tells us what this *button* does. It does not
            // make every image inside the button a replaceable background.
            if (n->Type == NodeType.Image && !SwitchFaceImage(n)) continue;
            if (!style.Tabs || plates == null) continue;
            bool enabled = (owner->NodeFlags & NodeFlags.Enabled) != 0;
            float glow = enabled ? motion.Sample(unit->Id, owner->NodeId, now, focus || unit->CursorTarget == n, style) : 0;
            int before = Count;
            PaintGrid(parent, j, thumb ? Surface.Selected : Surface.Inactive, style, plates, glow * .35f, child);
            if (before != Count) { TabsDrawn++; if (thumb) ActiveTabs++; }
        }
        if (discipline)
        {
            if (Replaced==prior)
            {
                Rollback(keep);
                Headings=headings;
                AdjustedInk=adjusted;
            }
        }
        else if (Replaced > prior && HeadingWindow)
            ContrastHeadings(parent, child, cm, ref budget);
        return found;
    }
}
