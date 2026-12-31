using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelCore.UI;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    // The two localized legends belong to the same native toggle. Their colours
    // can be blue-black, and their text nodes may live outside its component.
    // Only the verified strip can override the general neutral-colour filter.
    private bool DisciplineCaptions(int parent,int child,AtkComponentBase* cm,NativeStyle style,ref int budget)
    {
        var owner=(AtkResNode*)cm->OwnerNode;
        if (!readable || !style.Tabs || child < -1 || (owner->NodeFlags & NodeFlags.Enabled)==0 ||
            owner->Color.A<64 || owner->Alpha_2 is >0 and <64) return false;
        int initial=Headings;
        var path=new MenuPath();
        var outer=(AtkComponentNode*)unit->UldManager.NodeList[parent];
        if (!Ready(outer->Component,outer)) return false;
        path.Steps[path.Depth++]=DisciplineHop(outer,parent);
        if (child>=0) path.Steps[path.Depth++]=DisciplineHop(cm->OwnerNode,child);

        // Even a light window uses dark inactive tab glass. Use that material,
        // as the native selection indicator slides independently of the text.
        uint plate=Finish.Pack(GlassAtlas.Color(GlassAtlas.InactiveTint(style)));
        DisciplineChildren(&path,owner,plate,ref budget);

        // Some widget versions store the text in the containing ULD list.
        // A sibling must share the switch's coordinate space and fit its band.
        var m=child<0 ? &unit->UldManager : &outer->Component->UldManager;
        path.Depth--;
        for (int i=0;i<m->NodeListCount && budget-- >0 && Count<undo.Length;i++)
        {
            var n=m->NodeList[i];
            if (!Visible(n) || n->Type!=NodeType.Text) continue;
            if (n->ParentNode!=owner &&
                (owner->ParentNode==null || n->ParentNode!=owner->ParentNode ||
                 n->X < owner->X-4 || n->X+n->Width > owner->X+owner->Width+4 ||
                 Math.Abs(n->Y+n->Height*.5f-owner->Y-owner->Height*.5f)>Math.Max(4,owner->Height*.28f))) continue;
            DisciplineLabel(i,n,owner,&path,plate);
        }
        return Headings>initial && budget>0 && Count<undo.Length;
    }

    private static Hop DisciplineHop(AtkComponentNode* owner,int slot)=>new()
    {
        Owner=owner,Component=owner->Component,Via=Link.Slot,Key=slot,
        Type=((AtkUldComponentInfo*)owner->Component->UldManager.Objects)->ComponentType
    };

    private void DisciplineChildren(MenuPath* path,AtkResNode* owner,uint plate,ref int budget)
    {
        var m=&path->Steps[path->Depth-1].Component->UldManager;
        for (int i=0;i<m->NodeListCount && budget-- >0 && Count<undo.Length;i++)
        {
            var n=m->NodeList[i];
            if (!Visible(n)) continue;
            if (n->Type==NodeType.Text) { DisciplineLabel(i,n,owner,path,plate); continue; }
            if (!IsComponent(n) || path->Depth>=MenuDepth || n->Color.A==0) continue;
            var wrapper=(AtkComponentNode*)n;
            if (!Ready(wrapper->Component,wrapper)) continue;
            var next=DisciplineHop(wrapper,i);
            if (next.Type is not (ComponentType.Base or ComponentType.TextNineGrid or ComponentType.IconText)) continue;
            bool cycle=false;
            for(int j=0;j<path->Depth;j++) if(path->Steps[j].Component==next.Component) cycle=true;
            if (cycle) continue;
            path->Steps[path->Depth++]=next;
            DisciplineChildren(path,owner,plate,ref budget);
            path->Depth--;
        }
    }

    private void DisciplineLabel(int slot,AtkResNode* n,AtkResNode* owner,MenuPath* path,uint plate)
    {
        if (!Caption(n,owner) || ((AtkTextNode*)n)->TextColor.A==0) return;
        // Retain actual fades and hidden nodes. Lift low opacity only on
        // legible-state captions of this enabled control, never the parent.
        if (n->Color.A<32 || n->Alpha_2 is >0 and <32 || ((AtkTextNode*)n)->TextColor.A<32) return;
        int keep=Count;
        byte floor=InkAlpha(n)<200 ? (byte)228 : (byte)0;
        uint ink=Legible(0xffffff,plate,Math.Max(200,InkAlpha(n)));
        HeadingInk(-1,-1,slot,n,path,contrastEdge:true,custom:ByteInk(ink),discipline:true,alphaFloor:floor);
        if(Count!=keep) AdjustedInk++;
    }
}
