using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelCore.UI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    // This selector is sometimes exposed as separate widget layers. Reserve
    // its footprint before Row, Tab, Button or any caption pass can claim it.
    // Only retain a live owner for the duration of the draw transaction.
    internal string DisciplineStatus { get; private set; } = "";
    private AtkResNode* disciplineOwner;
    private float stripX, stripY, stripWidth, stripHeight;

    private bool InDisciplineStrip(AtkResNode* n, AtkResNode* owner, AtkResNode* child, MenuPath* path)
    {
        // A late list entry or an unrecognized wrapper must not fall
        // through to a generic tab/row replacement on the class page.
        if (name=="CharacterClass" && n->Type is (NodeType.NineGrid or NodeType.Image) &&
            n->Width>=180 && n->Height is >=10 and <=64 && Sheet(n)==Asset.Split) return true;
        if (stripWidth==0) return false;
        if (disciplineOwner!=null && (owner==disciplineOwner || child==disciplineOwner || n->ParentNode==disciplineOwner))
            return true;
        float x=n->X, y=n->Y;
        if (path!=null && path->Depth>0)
        {
            for (int i=0;i<path->Depth;i++)
            {
                var ancestor=(AtkResNode*)path->Steps[i].Owner;
                if (ancestor==disciplineOwner) return true;
                x+=ancestor->X;
                y+=ancestor->Y;
            }
        }
        else
        {
            if (owner!=null) { x+=owner->X; y+=owner->Y; }
            if (child!=null) { x+=child->X; y+=child->Y; }
        }
        return n->Height<=stripHeight+8 && x>=stripX-5 && x+n->Width<=stripX+stripWidth+5 &&
            Math.Abs(y+n->Height*.5f-stripY-stripHeight*.5f)<=Math.Max(5,stripHeight*.33f);
    }

    private static Hop DisciplineHop(AtkComponentNode* owner,int slot)=>new()
    {
        Owner=owner,Component=owner->Component,Via=Link.Slot,Key=slot,
        Type=((AtkUldComponentInfo*)owner->Component->UldManager.Objects)->ComponentType
    };

    // ULD-local coordinates, independent of screen position, scale and
    // language. The Character host has a separate row of four primary tabs.
    private bool StripBounds(AtkResNode* n,float x,float y) =>
        n->Width is >=250 and <=340 && n->Height is >=16 and <=32 && x is >=-6 and <=48 &&
        (name=="CharacterClass" && y is >=-6 and <=32 || y is >=46 and <=76);

    private void FindDiscipline(AtkUldManager* m, MenuPath* trail, MenuPath* match, AtkComponentBase* typed,
        float x,float y,ref int budget)
    {
        for (int i=0;i<m->NodeListCount && budget-- >0;i++)
        {
            var n=m->NodeList[i];
            if (!Visible(n)) continue;
            bool bounds=StripBounds(n,x+n->X,y+n->Y);
            if (!IsComponent(n))
            {
                // A bare nine-grid can otherwise be mistaken for a list row.
                // Without an enabled owner, keep all layers in this band stock.
                if (stripWidth!=0 || n->Type is not (NodeType.NineGrid or NodeType.Image)) continue;
                if (bounds) ReserveStrip(null,n,x,y);
                // The verified split resource also covers relocated layouts
                // while the addon is still populating TabsNode.
                if (name=="CharacterClass" && n->Width>=180 && n->Height is >=12 and <=64 && Sheet(n)==Asset.Split)
                {
                    if (trail->Depth!=0 && trail->Steps[trail->Depth-1].Type is
                        ComponentType.Button or ComponentType.Tab or ComponentType.RadioButton)
                    {
                        var controlNode=(AtkResNode*)trail->Steps[trail->Depth-1].Owner;
                        ReserveStrip(controlNode,controlNode,x-controlNode->X,y-controlNode->Y);
                        *match=*trail;
                    }
                    else ReserveStrip(null,n,x,y);
                }
                continue;
            }
            if (trail->Depth>=MenuDepth) continue;
            var owner=(AtkComponentNode*)n;
            if (!Ready(owner->Component,owner)) continue;
            var link=DisciplineHop(owner,i);
            bool control=link.Type is ComponentType.Button or ComponentType.RadioButton or ComponentType.Tab;
            if (!control && link.Type is not (ComponentType.Window or ComponentType.Base)) continue;
            bool cycle=false;
            for(int j=0;j<trail->Depth;j++) if(trail->Steps[j].Component==link.Component) cycle=true;
            if (cycle) continue;
            trail->Steps[trail->Depth++]=link;
            if (control && (typed==link.Component || bounds && disciplineOwner==null))
            {
                ReserveStrip(n,n,x,y);
                *match=*trail;
            }
            // A typed button can be inside another component. Stop as soon
            // as its identity is verified against the live list.
            if (typed!=link.Component)
                FindDiscipline(&link.Component->UldManager,trail,match,typed,x+n->X,y+n->Y,ref budget);
            trail->Depth--;
            if (disciplineOwner!=null && (typed==null || match->Steps[match->Depth-1].Component==typed)) return;
        }
    }

    private void ReserveStrip(AtkResNode* owner, AtkResNode* n,float x,float y)
    {
        disciplineOwner=owner;
        stripX=x+n->X;
        stripY=y+n->Y;
        stripWidth=n->Width;
        stripHeight=n->Height;
    }

    private struct SelectorPart
    {
        public AtkResNode* Node;
        public int Slot;
        public MenuPath Path;
    }

    private struct Selector
    {
        public SelectorPart Left, Right, Track, Thumb;
        public bool Ambiguous;

        public void Capture(ref SelectorPart part,int slot,AtkResNode* node,MenuPath* path)
        {
            if (part.Node!=null && part.Node!=node) { Ambiguous=true; return; }
            part=new SelectorPart { Node=node,Slot=slot,Path=*path };
        }
    }

    // Work only from verified native parts. Neither a button's IsChecked bit
    // nor a single label proves the sliding selection artwork exists.
    private void DisciplineSwitch(NativeStyle style,NativeAtlas.Plate* plates,long now)
    {
        var typed=name=="CharacterClass" && unit->IsReady && sizeof(AddonCharacterClass)==0x8D8 &&
            unit->Name[..15].SequenceEqual("CharacterClass\0"u8)
            ? (AtkComponentBase*)((AddonCharacterClass*)unit)->TabsNode : null;
        MenuPath path=default, match=default;
        int budget=1536;
        FindDiscipline(&unit->UldManager,&path,&match,typed,0,0,ref budget);
        var owner=disciplineOwner;
        if (name=="CharacterClass" || stripWidth!=0)
            DisciplineStatus=stripWidth==0 ? "Selector not identified" : owner==null ? "Native · no verified control" :
                !readable || !style.Tabs ? "Native · styling off" : plates==null ? "Native · awaiting artwork" :
                "Native · control unavailable";
        if (owner==null || match.Depth==0 || budget<=0 || !readable || !style.Tabs || plates==null ||
            (owner->NodeFlags & NodeFlags.Enabled)==0 || owner->Color.A<64 || owner->Alpha_2 is >0 and <64 ||
            owner->Width is <180 or >1100 || owner->Height is <12 or >64 ||
            typed!=null && match.Steps[match.Depth-1].Component!=typed) return;

        Selector selector=default;
        DisciplineParts(&match,&selector,0,0,ref budget);
        // The ULD may put one or both legends alongside the switch.
        match.Depth--;
        var m=match.Depth==0 ? &unit->UldManager : &match.Steps[match.Depth-1].Component->UldManager;
        for (int i=0;i<m->NodeListCount && budget-- >0;i++)
        {
            var n=m->NodeList[i];
            if (!Visible(n) || n->Type!=NodeType.Text) continue;
            if (n->ParentNode==owner) DisciplineLabel(&selector,i,n,&match,n->X,n->Y);
            else if (n->ParentNode==owner->ParentNode)
                DisciplineLabel(&selector,i,n,&match,n->X-owner->X,n->Y-owner->Y);
        }
        if (budget<=0 || selector.Ambiguous || Count>undo.Length-4)
        {
            DisciplineStatus="Native · ambiguous layout";
            return;
        }
        if (selector.Left.Node==null || selector.Right.Node==null || selector.Left.Node==selector.Right.Node)
        {
            DisciplineStatus="Native · no separate pair of labels";
            return;
        }
        if (selector.Track.Node==null || selector.Thumb.Node==null)
        {
            DisciplineStatus="Native · no separate selection";
            return;
        }

        bool focus=unit->FocusNode==owner || unit->CursorTarget==owner || unit->ComponentFocusNode==owner ||
            unit->CursorTarget==selector.Thumb.Node || unit->CursorTarget==selector.Track.Node;
        float glow=motion.Sample(unit->Id,owner->NodeId,now,focus,style)*.35f;
        uint plate=Finish.Pack(GlassAtlas.Color(GlassAtlas.InactiveTint(style)));
        int keep=Count, prior=Replaced, headings=Headings;
        ApplyDisciplineLabel(&selector.Left,plate);
        ApplyDisciplineLabel(&selector.Right,plate);
        PaintGrid(-1,selector.Track.Slot,Surface.Inactive,style,plates,glow,
            path:&selector.Track.Path,leaf:selector.Track.Node,discipline:true);
        PaintGrid(-1,selector.Thumb.Slot,Surface.Selected,style,plates,glow,
            path:&selector.Thumb.Path,leaf:selector.Thumb.Node,discipline:true);
        // Failed uploads and unsupported blend modes can tint a grid without
        // replacing it. Commit only if both legends and both plates succeeded.
        if (Replaced!=prior+2 || Headings!=headings+2)
        {
            Rollback(keep);
            Replaced=prior;
            Headings=headings;
            DisciplineStatus="Native · artwork unavailable";
            return;
        }
        DisciplineStatus="Prism · both labels and selection";
        AdjustedInk+=2;
        TabsDrawn+=2;
        ActiveTabs++;
    }

    private void DisciplineParts(MenuPath* path,Selector* selector,float x,float y,ref int budget)
    {
        var m=&path->Steps[path->Depth-1].Component->UldManager;
        for (int i=0;i<m->NodeListCount && budget-- >0;i++)
        {
            var n=m->NodeList[i];
            if (!Visible(n) || n->Color.A==0) continue;
            float left=x+n->X, top=y+n->Y;
            if (n->Type==NodeType.Text) { DisciplineLabel(selector,i,n,path,left,top); continue; }
            if (n->Type is NodeType.Image or NodeType.NineGrid)
            {
                if (Sheet(n)!=Asset.Split || n->Type==NodeType.Image && !SwitchFaceImage(n) ||
                    n->Color.A<64 || n->Alpha_2 is >0 and <64 || n->Height<stripHeight*.65f ||
                    n->Height>stripHeight+6 || Math.Abs(top+(n->Height-stripHeight)*.5f)>stripHeight*.32f) continue;
                if (Math.Abs(n->Width-stripWidth)<=12 && Math.Abs(left)<=8)
                    selector->Capture(ref selector->Track,i,n,path);
                else if (Math.Abs(n->Width-stripWidth*.5f)<=12 &&
                    (Math.Abs(left)<=10 || Math.Abs(left+n->Width-stripWidth)<=10))
                    selector->Capture(ref selector->Thumb,i,n,path);
                continue;
            }
            if (!IsComponent(n) || path->Depth>=MenuDepth) continue;
            var wrapper=(AtkComponentNode*)n;
            if (!Ready(wrapper->Component,wrapper)) continue;
            var next=DisciplineHop(wrapper,i);
            if (next.Type is not (ComponentType.Base or ComponentType.TextNineGrid or ComponentType.IconText or
                ComponentType.Button or ComponentType.RadioButton or ComponentType.Tab)) continue;
            if (next.Type is ComponentType.Button or ComponentType.RadioButton or ComponentType.Tab &&
                (n->NodeFlags & NodeFlags.Enabled)==0) continue;
            bool cycle=false;
            for(int j=0;j<path->Depth;j++) if(path->Steps[j].Component==next.Component) cycle=true;
            if (cycle) continue;
            path->Steps[path->Depth++]=next;
            DisciplineParts(path,selector,left,top,ref budget);
            path->Depth--;
        }
    }

    private void DisciplineLabel(Selector* selector,int slot,AtkResNode* n,MenuPath* path,float x,float y)
    {
        if (!Caption(n,disciplineOwner) || n->Color.A<32 || n->Alpha_2 is >0 and <32 ||
            ((AtkTextNode*)n)->TextColor.A<32 || Math.Abs(y+(n->Height-stripHeight)*.5f)>Math.Max(4,stripHeight*.28f))
            return;
        // The localized Addon rows also identify full-width, aligned text
        // nodes. TextId is metadata. Never open the text buffer.
        if (x < -4 || x+n->Width>stripWidth+4) return;
        uint id=((AtkTextNode*)n)->TextId;
        if (id==1080 || id!=1081 && x+n->Width<=stripWidth*.5f+4)
            selector->Capture(ref selector->Left,slot,n,path);
        else if (id==1081 || x>=stripWidth*.5f-4)
            selector->Capture(ref selector->Right,slot,n,path);
    }

    private void ApplyDisciplineLabel(SelectorPart* label,uint plate)
    {
        var n=label->Node;
        byte floor=InkAlpha(n)<200 ? (byte)228 : (byte)0;
        uint ink=Legible(0xffffff,plate,Math.Max(200,InkAlpha(n)));
        HeadingInk(-1,-1,label->Slot,n,&label->Path,contrastEdge:true,custom:ByteInk(ink),discipline:true,alphaFloor:floor);
    }
}
