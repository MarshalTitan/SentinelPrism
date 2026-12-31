using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelCore.UI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    private bool Mogpendium => name == "MoogleCollection";
    private bool RewardBook => name == "MoogleCollectionRewardList";
    private bool bookInk;

    private bool BookSurface()
    {
        for (int i=0;i<Count;i++)
        {
            ref readonly var face=ref undo[i];
            if (face.Borrowed!=null && !face.Symbol && !face.Cleared &&
                face.Kind is Surface.Panel or Surface.Window or Surface.Row) return true;
        }
        return false;
    }

    // The event title, currencies and quantities use dark ink on the original
    // light paper. The objective navigation, instructions and duties below
    // them use similar ink on glass. Use local layout units, never game text
    // or a fixed screen position. A recycled renderer has its own coordinates.
    private void ObjectiveLabel(int slot, AtkResNode* n, NativeStyle style, MenuPath* route)
    {
        if (!PlainLabel(n,objective:true) || n->Width<16 || n->Color.A<96) return;
        var ink=((AtkTextNode*)n)->TextColor;
        if (ink.A<96) return;
        bool row=false, control=false;
        float x=n->X, y=n->Y;
        float? listX=null, listY=null;
        if (route!=null)
        {
            for (int i=0;i<route->Depth;i++)
            {
                var step=route->Steps[i];
                var owner=(AtkResNode*)step.Owner;
                if (step.Type is ComponentType.TextInput or ComponentType.NumericInput or ComponentType.Slider
                    or ComponentType.DropDownList or ComponentType.CheckBox) return;
                if (step.Type is ComponentType.Tab or ComponentType.RadioButton or ComponentType.Button)
                {
                    if ((owner->NodeFlags & NodeFlags.Enabled)==0 ||
                        !(step.Type==ComponentType.Button ? style.Buttons : style.Tabs)) return;
                    control=true;
                }
                if (step.Type==ComponentType.ListItemRenderer)
                {
                    if ((owner->NodeFlags & NodeFlags.Enabled)==0) return;
                    row=true;
                }
                x+=owner->X;
                y+=owner->Y;
                if (step.Type is ComponentType.List or ComponentType.TreeList)
                {
                    listX??=x-n->X;
                    listY??=y-n->Y;
                }
            }
        }
        else if (n->ParentNode!=null && n->ParentNode!=unit->RootNode &&
            Present(&unit->UldManager,-1,n->ParentNode))
        {
            x+=n->ParentNode->X;
            y+=n->ParentNode->Y;
        }

        // Use a recycled row's list origin. Scrolling can put its own local
        // origin above the header. On the two-page layout the duty detail
        // pane starts above the divider, beside the parchment title.
        var width=unit->RootNode->Width;
        var height=unit->RootNode->Height;
        if (row)
        {
            x=listX??x;
            y=listY??y;
        }
        if (height<160 || !float.IsFinite(y) || !float.IsFinite(x) || y>=height || y<0) return;
        if (RewardBook)
        {
            // The exchange popup has no parchment header. Only recognized
            // list renderers qualify for the extra objective colour range.
            if (!row || !listY.HasValue) return;
        }
        else
        {
            bool detail=width>=height*1.5f && x>=width*.585f && x<width;
            if (!detail && y+Math.Min(n->Height*.5f,12)<height*.38f) return;
        }
        HeadingInk(-1,-1,slot,n,route,pale:brightWindow && !control && !row,objective:true);
    }

    internal static uint FaceColour(NativeStyle style,Surface kind=Surface.Panel)
    {
        var tint=GlassAtlas.BaseTint(style,kind);
        if (kind==Surface.Row) tint*=.57f;
        return Finish.Pack(GlassAtlas.Color(tint));
    }

    // A static ULD warning never grants write access. Match a real, borrowed
    // inset or row and its own sibling labels in the current draw. A whole
    // window behind a mixture of artwork and glass is not enough evidence.
    private void PanelLabels(NativeStyle style)
    {
        if ((!readable && recognition==null) || !style.Panels || style.PackOnly || unit==null || Replaced==0 ||
            Withheld || Review || Canvas || paper || popup || Mogpendium ||
            GroupId is "lobby" or "dialogue") return;
        int bound=Count, budget=1536;
        for (int k=0;k<bound && budget>0 && Count<undo.Length;k++)
        {
            ref readonly var face=ref undo[k];
            if (face.Borrowed==null || face.Symbol || face.Cleared ||
                face.Kind is not (Surface.Panel or Surface.Row or Surface.Window)) continue;
            // Newly discovered layouts can only qualify on a real list
            // plate already approved by recognition in this same draw.
            if ((shared || GroupId is "adaptive" or "frames") &&
                Known.GetValueOrDefault(face.SourceSheet)!=Asset.List) continue;
            var back=face.Node;
            if (back->Width<64 || back->Height<12 || back->Color.A<96 ||
                face.Kind!=Surface.Row && Full(back,unit->RootNode)) continue;
            var cm=face.NestedButton!=null ? face.NestedButton : face.Component;
            var trail=face.Menu;
            if (trail.Depth>0) cm=trail.Steps[trail.Depth-1].Component;
            if (cm!=null)
            {
                if (cm->OwnerNode==null || !Ready(cm,cm->OwnerNode)) continue;
                var role=((AtkUldComponentInfo*)cm->UldManager.Objects)->ComponentType;
                if (role is not (ComponentType.Base or ComponentType.List or ComponentType.TreeList
                    or ComponentType.ListItemRenderer)) continue;
                if (role==ComponentType.ListItemRenderer &&
                    (((AtkResNode*)cm->OwnerNode)->NodeFlags & NodeFlags.Enabled)==0) continue;
            }
            var manager=cm==null ? &unit->UldManager : &cm->UldManager;
            uint background=FaceColour(style,face.Kind);
            bool? darkInk=null;
            for (int i=0;i<manager->NodeListCount && budget-->0 && Count<undo.Length;i++)
            {
                var n=manager->NodeList[i];
                if (!PlainLabel(n,mail:true) || n->Color.A<128 || n->Width<20 || n->ParentNode!=back->ParentNode ||
                    !(n->X>=back->X-2 && n->Y>=back->Y-2 && n->X+n->Width<=back->X+back->Width+2 &&
                      n->Y+n->Height<=back->Y+back->Height+2)) continue;
                var ink=((AtkTextNode*)n)->TextColor;
                if (ink.A<128 || !Neutral(ink.R,ink.G,ink.B) ||
                    !Neutral(n->Color.R,n->Color.G,n->Color.B)) continue;
                // The final colour is modulated by the node. White text on
                // a darkened node can otherwise incorrectly pass the check.
                int alpha=InkAlpha(n);
                uint original=CompositeInk(NativeInk(n),background,alpha);
                if (ThemeSpec.Contrast(original,background)>=4.5) continue;
                if (!readable) { ContrastRisks++; continue; }
                darkInk??=ThemeSpec.Contrast(0x0b1119,background)>ThemeSpec.Contrast(0xffffff,background);
                int before=Count;
                HeadingInk(face.OwnerIndex,face.ChildIndex,i,n,trail.Depth==0?null:&trail,
                    pale:darkInk.Value,contrastEdge:true,mail:n->Height>128);
                if (Count>before) AdjustedInk++;
                if (ThemeSpec.Contrast(CompositeInk(NativeInk(n),background,alpha),background)<4.5)
                    ContrastRisks++;
            }
        }

        static bool Neutral(byte r,byte g,byte b) =>
            Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b))<=28;
    }
}
