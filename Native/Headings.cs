using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    private bool HeadingWindow => name is "CharacterClass" or "ConfigKeybind" or "Character" or "MiragePrismMiragePlate" or "ConfigCharacter" or "ContentsFinder" or "ContentsReplaySetting";

    // ToggleButton also contains the discipline emblems. Match the source
    // crop, not just a stretched image's destination rectangle. Unknown or
    // combined art (e.g. an entire label) stays under native control.
    private static bool SwitchFaceImage(AtkResNode* n)
    {
        if (Sheet(n) != Asset.Split) return false;
        var image = (AtkImageNode*)n;
        // Sheet validates the resource and current part index.
        var part = image->PartsList->Parts + image->PartId;
        int w = part->Width, h = part->Height;
        // Standard and double-size crops of the shared switch track.
        if (part->U <= 8 && w is >= 112 and <= 128 && h is >= 22 and <= 32 && part->V < 64 ||
            part->U <= 16 && w is >= 224 and <= 256 && h is >= 44 and <= 64 && part->V < 128) return true;
        // Full toggle plates occupy square cells. Do not enlarge a glyph
        // or convert a wide slice of localized art into an empty rectangle.
        return w is >= 24 and <= 64 && h is >= 22 and <= 64 && w <= h * 1.4f &&
            (part->U <= 4 && part->V <= 68 || part->U is >= 168 and <= 236 && part->V <= 5 ||
             part->U is >= 336 and <= 472 && part->V <= 10);
    }

    // A dark stock label can become nearly invisible when its original
    // background is exchanged for a dark plate. Only touch captions owned
    // by a matched switch. Retain selection, alpha, text, edges and events.
    private static bool Caption(AtkResNode* n, AtkResNode* owner) =>
        sizeof(AtkTextNode) == 0x180 && Visible(n) && n->Type == NodeType.Text && n->Color.A != 0 &&
        n->Width >= 20 && n->Width <= owner->Width + 8 && n->Height >= 8 && n->Height <= owner->Height + 6;

    private bool ContrastHeadings(int parent, int child, AtkComponentBase* cm, ref int budget)
    {
        var owner = (AtkResNode*)cm->OwnerNode;
        if (owner->Width < 60 || owner->Height is < 12 or > 64 || (owner->NodeFlags & NodeFlags.Enabled) == 0) return false;
        if (!readable) return false;
        int before = Headings;
        var m = &cm->UldManager;
        for (int j = 0; j < m->NodeListCount && budget-- > 0; ++j)
        {
            var n = m->NodeList[j];
            if (!Caption(n, owner)) continue;
            HeadingInk(parent, child, j, n);
        }

        // The game may store the text alongside the button in the widget
        // list. Verify the direct parent or sibling alignment on the top
        // discipline strip. Never infer a heading from arbitrary list text.
        if (name != "CharacterClass" || child != -1 || owner->Width < 180) return Headings != before;
        var root = &unit->UldManager;
        for (int i = 0; i < root->NodeListCount && budget-- > 0; i++)
        {
            var n = root->NodeList[i];
            if (!Caption(n, owner)) continue;
            if (n->ParentNode != owner &&
                (owner->ParentNode == null || n->ParentNode != owner->ParentNode ||
                 n->X < owner->X - 2 || n->X + n->Width > owner->X + owner->Width + 2 ||
                 Math.Abs(n->Y + n->Height / 2 - owner->Y - owner->Height / 2) > 4)) continue;
            HeadingInk(-1, -1, i, n);
        }
        return Headings != before;
    }

    private void HeadingInk(int parent,int child,int index,AtkResNode* n,MenuPath* path=null,bool pale=false,
        bool objective=false, bool contrastEdge=false, bool mail=false,uint? custom=null,bool highlight=false,
        bool discipline=false,byte alphaFloor=0)
    {
        if (!readable || Count>=undo.Length || (!discipline && !PlainLabel(n,objective,mail))) return;
        for (int i=0;i<Count;i++) if (undo[i].Node==n) return;
        var container=parent<0 ? null : (AtkComponentNode*)unit->UldManager.NodeList[parent];
        var button=child< -1 ? (AtkComponentNode*)Renderer(container->Component,child) :
            child<0 ? null : (AtkComponentNode*)container->Component->UldManager.NodeList[child];
        if (child!=-1 && button==null) return;
        if (!discipline && InDisciplineStrip(n,(AtkResNode*)container,(AtkResNode*)button,path)) return;
        ref var entry=ref undo[Count];
        entry=new Undo
        {
            Owner=(AtkResNode*)container, OwnerIndex=parent, Component=container==null ? null : container->Component,
            Child=(AtkResNode*)button, ChildIndex=child, NestedButton=button==null ? null : button->Component,
            Node=n, Type=n->Type, NodeId=n->NodeId, NodeIndex=index, Original=new Paint(n)
        };
        if (path!=null) entry.Menu=*path;
        entry.Applied=entry.Original;
        entry.Applied.ClearNativeTint();
        if (discipline) entry.Applied.LiftCaption(alphaFloor);
        bool important=objective || contrastEdge || Bindings || CompactTip || name=="CharacterClass" || name=="Character";
        Count++;
        entry.Ink.Apply(n,pale,important || translucent || strong,important || strong,custom,highlight,alphaFloor);
        entry.Applied.Replace(n,entry.Original);
        Headings++;
    }
}
