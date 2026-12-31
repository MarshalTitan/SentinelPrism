using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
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
        public bool Full, Foreground;
        public float Left;
    }

    private struct Selector
    {
        public SelectorPart Left, Right;
        public bool Ambiguous, Bound;
        public SelectorPart* Layers;
        public int Count;
        public AtkResNode* Backing;
        public int Side;

        public void Capture(ref SelectorPart part,int slot,AtkResNode* node,MenuPath* path)
        {
            if (part.Node!=null && part.Node!=node) { Ambiguous=true; return; }
            part=new SelectorPart { Node=node,Slot=slot,Path=*path };
        }
    }

    // Prefer the game's actual control. It can be linked directly through the addon
    // even when a wrapper does not expose it in the root ULD node list.
    private void DisciplineSwitch(NativeStyle style,NativeAtlas.Plate* plates,long now)
    {
        var page=ClassPageReady() ? (AddonCharacterClass*)unit : null;
        var typed=page==null ? null : (AtkComponentBase*)page->TabsNode;
        MenuPath path=default, match=default;
        int budget=1536;
        FindDiscipline(&unit->UldManager,&path,&match,typed,0,0,ref budget);
        if (typed!=null && (match.Depth==0 || match.Steps[match.Depth-1].Component!=typed))
        {
            var linked=typed->OwnerNode;
            var node=(AtkResNode*)linked;
            if (Visible(node) && IsComponent(node) && linked->Component==typed && Ready(typed,linked))
            {
                var hop=DisciplineHop(linked,-1);
                if (hop.Type is ComponentType.Button or ComponentType.Tab or ComponentType.RadioButton)
                {
                    hop.Via=Link.ClassTabs;
                    match=default;
                    match.Steps[match.Depth++]=hop;
                    ReserveStrip(node,node,0,0);
                }
            }
        }
        var owner=disciplineOwner;
        if (name=="CharacterClass" || stripWidth!=0)
            DisciplineStatus=stripWidth==0 ? "Selector not identified" : owner==null ? "Native · no verified control" :
                !style.Tabs ? "Native · styling off" : plates==null ? "Native · awaiting artwork" :
                "Native · control unavailable";
        if (owner==null || match.Depth==0 || budget<=0 || !style.Tabs || plates==null ||
            (owner->NodeFlags & NodeFlags.Enabled)==0 || owner->Color.A<64 || owner->Alpha_2 is >0 and <64 ||
            owner->Width is <180 or >1100 || owner->Height is <12 or >64 ||
            typed!=null && match.Steps[match.Depth-1].Component!=typed) return;

        // TabIndex defines the active page even when there is no separate thumb.
        // A geometry-only match must still prove that it has two captions and a selection.
        SelectorPart* layers=stackalloc SelectorPart[12];
        Selector selector=new() { Layers=layers, Bound=typed!=null && page->TabIndex is 0 or 1,
            Side=typed==null ? -1 : page->TabIndex, Backing=typed==null ? null : page->TabsNode->ButtonBGNode };
        if (!selector.Bound && !readable) return;
        int headings=Headings;
        DisciplineParts(&match,&selector,0,0,style,ref budget);
        match.Depth--;
        var m=match.Depth==0 ? &unit->UldManager : &match.Steps[match.Depth-1].Component->UldManager;
        for (int i=0;i<m->NodeListCount && budget-- >0;i++)
        {
            var n=m->NodeList[i];
            if (!Visible(n) || n->Type!=NodeType.Text) continue;
            if (n->ParentNode==owner) DisciplineLabel(&selector,i,n,&match,n->X,n->Y,true);
            else if (n->ParentNode==owner->ParentNode || selector.Bound && ((AtkTextNode*)n)->TextId is 1080 or 1081)
                DisciplineLabel(&selector,i,n,&match,n->X-owner->X,n->Y-owner->Y,false);
        }
        int white=Headings-headings;
        AdjustedInk+=white;
        if (budget<=0 || selector.Ambiguous || Count>undo.Length-selector.Count-2)
        {
            DisciplineStatus="Selector · ambiguous layout";
            return;
        }
        if (!selector.Bound && (selector.Left.Node==null || selector.Right.Node==null ||
            selector.Left.Node==selector.Right.Node))
        {
            DisciplineStatus="Native · no separate pair of labels";
            return;
        }

        // Pick one backing below the glyphs. Never turn the transparent frame
        // or hover trim above the labels into a second opaque glass plate.
        int track=-1, thumb=-1;
        for (int i=0;i<selector.Count;i++)
        {
            ref var part=ref layers[i];
            if (part.Foreground) continue;
            if (part.Full)
            {
                if (track<0 || part.Node==selector.Backing) track=i;
            }
            else if (thumb<0 || Math.Abs(part.Left-selector.Side*stripWidth*.5f) <
                                 Math.Abs(layers[thumb].Left-selector.Side*stripWidth*.5f)) thumb=i;
        }
        if (!selector.Bound && (track<0 || thumb<0 || selector.Count!=2))
        {
            DisciplineStatus="Native · no separate selection";
            return;
        }
        if (selector.Count==0)
        {
            DisciplineStatus=white>0 ? "White labels · no verified backing" : "Native · no verified backing";
            return;
        }
        bool focus=unit->FocusNode==owner || unit->CursorTarget==owner || unit->ComponentFocusNode==owner ||
            thumb>=0 && unit->CursorTarget==layers[thumb].Node || track>=0 && unit->CursorTarget==layers[track].Node;
        float glow=motion.Sample(unit->Id,owner->NodeId,now,focus,style)*.35f;
        int keep=Count, prior=Replaced;
        if (!selector.Bound)
        {
            ApplyDisciplineLabel(selector.Left.Slot,selector.Left.Node,&selector.Left.Path);
            ApplyDisciplineLabel(selector.Right.Slot,selector.Right.Node,&selector.Right.Path);
        }
        for (int i=0;i<selector.Count;i++)
        {
            var part=layers+i;
            Surface kind=part->Foreground ? Surface.DisciplineRim :
                i==track ? thumb>=0 ? Surface.Inactive : selector.Side==0 ? Surface.DisciplineCombat : Surface.DisciplineTrade :
                i==thumb ? Surface.Selected :
                !part->Full && thumb>=0 && Math.Abs(part->Left-layers[thumb].Left)>stripWidth*.3f
                    ? Surface.Inactive : Surface.Clear;
            PaintGrid(-1,part->Slot,kind,style,plates,glow,path:&part->Path,leaf:part->Node,discipline:true);
        }
        if (Replaced!=prior+selector.Count || !selector.Bound && Headings!=headings+2)
        {
            Rollback(keep);
            Replaced=prior;
            Headings=headings+white;
            DisciplineStatus="Selector · artwork unavailable";
            return;
        }
        if (!selector.Bound) AdjustedInk+=2;
        DisciplineStatus=track<0 && thumb<0 ? "Prism · transparent frame" :
            !readable ? "Prism · text contrast off" : Headings-headings>=2 ?
            "Prism · both labels and selection" : "Prism · native caption layers";
        TabsDrawn+=2;
        if (track>=0 || thumb>=0) ActiveTabs++;
    }

    // ULD list indices are lookup slots, not painter order. Walk only verified
    // siblings behind this layer. A foreground frame must keep a clear centre.
    private static bool InFrontOfCaption(AtkUldManager* m,AtkResNode* n)
    {
        var below=n->NextSiblingNode;
        for (int i=0;i<32 && below!=null && below!=n;i++)
        {
            if (!Present(m,-1,below) || below->ParentNode!=n->ParentNode) break;
            if (Visible(below) && below->Color.A!=0 &&
                (below->Type==NodeType.Text || below->Type==NodeType.Image && below->Width is >=8 and <=32 ||
                 IsComponent(below) && below->Width>=36)) return true;
            below=below->NextSiblingNode;
        }
        return false;
    }

    private void DisciplineParts(MenuPath* path,Selector* selector,float x,float y,NativeStyle style,ref int budget)
    {
        var cm=path->Steps[path->Depth-1].Component;
        var m=&cm->UldManager;
        for (int i=0;i<m->NodeListCount && budget-- >0;i++)
        {
            var n=m->NodeList[i];
            if (!Visible(n) || n->Color.A==0) continue;
            float left=x+n->X, top=y+n->Y;
            if (n->Type==NodeType.Text) { DisciplineLabel(selector,i,n,path,left,top,true); continue; }
            if (n->Type is NodeType.Image or NodeType.NineGrid)
            {
                if (n->Width<=40)
                {
                    if (hasSymbols && n->Type==NodeType.Image && Sheet(n)==Asset.Split)
                        MenuImage(n,cm,i,path,style);
                    continue;
                }
                if (n->Type==NodeType.Image && !SwitchFaceImage(n) ||
                    n->Type==NodeType.NineGrid && ((AtkNineGridNode*)n)->BlendMode!=0 ||
                    n->Color.A<64 || n->Alpha_2 is >0 and <64 || n->Height<stripHeight*.55f ||
                    n->Height>stripHeight+8 || Math.Abs(top+(n->Height-stripHeight)*.5f)>stripHeight*.5f) continue;
                var resource=Resource(n);
                if (resource==null || resource->IconId is not (0 or uint.MaxValue) ||
                    !selector->Bound && Sheet(n)!=Asset.Split) continue;
                bool full=Math.Abs(n->Width-stripWidth)<=16 && Math.Abs(left)<=12;
                bool half=Math.Abs(n->Width-stripWidth*.5f)<=14 &&
                    (selector->Bound || Math.Abs(left)<=10 || Math.Abs(left+n->Width-stripWidth)<=10);
                if (!full && !half) continue;
                if (selector->Count>=12) { selector->Ambiguous=true; return; }
                selector->Layers[selector->Count++]=new SelectorPart { Node=n,Slot=i,Path=*path,Left=left,
                    Full=full,Foreground=InFrontOfCaption(m,n) };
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
            DisciplineParts(path,selector,left,top,style,ref budget);
            path->Depth--;
        }
    }

    private void DisciplineLabel(Selector* selector,int slot,AtkResNode* n,MenuPath* path,float x,float y,bool inside)
    {
        if (!readable || !Caption(n,disciplineOwner) || n->Color.A<32 || n->Alpha_2 is >0 and <32 ||
            ((AtkTextNode*)n)->TextColor.A<32) return;
        uint id=((AtkTextNode*)n)->TextId;
        bool aligned=Math.Abs(y+(n->Height-stripHeight)*.5f)<=Math.Max(4,stripHeight*.28f) &&
                     x>=-4 && x+n->Width<=stripWidth+4;
        if (selector->Bound)
        {
            // A caption may be aligned by the game, translated by a resource
            // parent, duplicated for hover or wider than its visible text.
            if (inside || aligned || id is 1080 or 1081) ApplyDisciplineLabel(slot,n,path);
            return;
        }
        if (!aligned) return;
        if (id==1080 || id!=1081 && x+n->Width<=stripWidth*.5f+4)
            selector->Capture(ref selector->Left,slot,n,path);
        else if (id==1081 || x>=stripWidth*.5f-4)
            selector->Capture(ref selector->Right,slot,n,path);
    }

    private void ApplyDisciplineLabel(int slot,AtkResNode* n,MenuPath* path)
    {
        byte floor=InkAlpha(n)<200 ? (byte)228 : (byte)0;
        HeadingInk(-1,-1,slot,n,path,contrastEdge:true,custom:0xffffff,discipline:true,alphaFloor:floor);
    }
}
