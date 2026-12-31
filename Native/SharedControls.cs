using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    // Title layouts are explicit routes. Only standard face parts and typed
    // buttons are in scope. Never descend into a character preview or editor.
    private void Lobby(NativeStyle style,NativeAtlas.Plate* plates,long now, NativeGroup group)
    {
        StandardFrames(style,plates);
        int budget = 1024;
        var root = &unit->UldManager;
        for (int i=0; i<root->NodeListCount && budget-- > 0; i++)
        {
            var n = root->NodeList[i];
            if (!Visible(n) || !IsComponent(n)) continue;
            var owner = (AtkComponentNode*)n;
            if (!Ready(owner->Component,owner)) continue;
            var role = ((AtkUldComponentInfo*)owner->Component->UldManager.Objects)->ComponentType;
            if (role == ComponentType.Button && style.Buttons)
                Button(i,-1,owner->Component,style,plates,now,ref budget);
            else if (role == ComponentType.DropDownList && style.Buttons)
                DropDown(i,owner->Component,style,plates,ref budget);
        }
    }

    // Work from neutral or gold label colours only, without loading the text
    // buffer. Keep disabled alpha, rarity, warnings, and preview artwork.
    private void Captions(int parent, AtkUldManager* m, ref int budget)
    {
        if (!readable || !(Framed || CompactTip && PopupFrames>0 || Bindings && Replaced>0) || paper ||
            !(GroupId is "configuration" or "layout" or "confirm" or "glamour" or "workshop" or "auxiliary" or
                "item" || name is "Character" or "CharacterClass" or "AchievementInfo" or "AchievementSetting" or "RecommendList" or "GearSetList")) return;
        for (int i=0; i<m->NodeListCount && budget-- > 0; i++)
        {
            var n = m->NodeList[i];
            if (!PlainLabel(n) || n->Color.A<96 || n->Height>64) continue;
            bool priority=Bindings || CompactTip || SupportDesk;
            var ink=((AtkTextNode*)n)->TextColor;
            if (!priority && (n->Width<20 || ink.R>165 || ink.G>150 || ink.B>158)) continue;
            HeadingInk(parent,-1,i,n,pale:brightWindow && !priority && Framed);
        }
    }

    // Several dialogs nest their fields inside group boxes and recycled list
    // rows. Keep the complete ownership chain for this transaction only.
    private void Supplement(NativeStyle style,NativeAtlas.Plate* plates,long now,bool details=false)
    {
        if (plates == null || Canvas || shared || unit == null || !Visible(unit->RootNode) || style.PackOnly ||
            GroupId is "frames" or "adaptive" or "lobby" || name is "_MainCommand" or "_MainCross" or "ActionMenu") return;
        var m = &unit->UldManager;
        if (!Valid(m) || m->LoadedState != AtkLoadState.Loaded || m->BaseType != AtkUldManagerBaseType.Widget) return;
        int budget = 2048;
        bookInk=(Mogpendium || RewardBook) && readable && style.Panels && !Withheld && !Review && BookSurface();
        mailInk=Mail && readable && !Withheld && !Review && BookSurface();
        Captions(-1,m,ref budget);
        bool deep = CompactTip || details || !Notice && GroupId is "layout" or "configuration" or "shop" or "market" or "retainer" or
            "workshop" or "letters" or "auxiliary" or "repairs" or "glamour" or "equipment" or "character"
            or "activity" or "chat" or "social" or "supply" or "confirm";
        for (int i=0; i<m->NodeListCount && budget-- > 0 && Count < undo.Length; i++)
        {
            var n = m->NodeList[i];
            if (!Visible(n)) continue;
            if (!IsComponent(n))
            {
                if (mailInk && n->Type==NodeType.Text) LetterCaption(i,n,null,style);
                if (bookInk && n->Type==NodeType.Text) ObjectiveLabel(i,n,style,null);
                if (details) DetailRoot(i,n,style,plates);
                continue;
            }
            var owner = (AtkComponentNode*)n;
            var cm = owner->Component;
            if (!Ready(cm,owner)) continue;
            var role = ((AtkUldComponentInfo*)cm->UldManager.Objects)->ComponentType;
            if (role == ComponentType.Window && Framed) Captions(i,&cm->UldManager,ref budget);
            if (!deep) continue;
            MenuPath route = default;
            Branch(&route,owner,Link.Slot,i,style,plates,now,ref budget);
        }
    }

    private void Branch(MenuPath* trail, AtkComponentNode* owner, Link via, int slot,
        NativeStyle style, NativeAtlas.Plate* plates,long now,ref int budget)
    {
        if (trail->Depth >= MenuDepth || !Visible((AtkResNode*)owner) || !IsComponent((AtkResNode*)owner) ||
            !Ready(owner->Component,owner) || budget--<=0) return;
        var cm = owner->Component;
        for (int i=0; i<trail->Depth; i++) if (trail->Steps[i].Component==cm) return;
        var m = &cm->UldManager;
        var role = ((AtkUldComponentInfo*)m->Objects)->ComponentType;
        if (role is not (ComponentType.Base or ComponentType.Window or ComponentType.Button or ComponentType.CheckBox
            or ComponentType.List or ComponentType.TreeList or ComponentType.ListItemRenderer or ComponentType.NumericInput
            or ComponentType.DropDownList or ComponentType.Slider or ComponentType.RadioButton or ComponentType.Tab or ComponentType.TextInput)
            && !((Notice || SupportDesk || Mail) && role == ComponentType.ScrollBar)
            && !(Mail && role is ComponentType.TextNineGrid or ComponentType.IconText)) return;
        if (Toolbar && (role is ComponentType.List or ComponentType.TreeList or ComponentType.ListItemRenderer or
            ComponentType.TextInput or ComponentType.NumericInput or ComponentType.Slider ||
            DetachedChat != null && cm == DetachedChat->ChatComponent)) return;
        int depth = trail->Depth++;
        trail->Steps[depth] = new Hop { Owner=owner, Component=cm, Key=slot, Via=via, Type=role };
        var parent = depth==0 ? default : trail->Steps[depth-1];
        var field = depth>0 && parent.Type==ComponentType.NumericInput ? (AtkComponentNumericInput*)parent.Component : null;
        var button = role==ComponentType.Button ? (AtkComponentButton*)cm : null;
        int sign = -1;
        if (field!=null && button!=null && field->PlusButtonComponent != field->MinusButtonComponent)
            sign = button==field->PlusButtonComponent ? IconArt.StepUp : button==field->MinusButtonComponent ? IconArt.StepDown : -1;
        for (int i=0; i<m->NodeListCount && budget-- > 0 && Count < undo.Length; i++)
        {
            var n = m->NodeList[i];
            if (!Visible(n)) continue;
            if (n->Type==NodeType.Text) { RowCaption(trail,i,n,style); continue; }
            if (IsComponent(n)) { Branch(trail,(AtkComponentNode*)n,Link.Slot,i,style,plates,now,ref budget); continue; }
            if (n->Type is not (NodeType.Image or NodeType.NineGrid) || n->Color.A == 0) continue;
            var texture = Resource(n);
            if (texture==null || texture->IconId is not (0 or uint.MaxValue)) continue;
            if ((SupportDesk || Mail && (role is ComponentType.TextInput or ComponentType.ListItemRenderer ||
                parent.Type==ComponentType.ScrollBar)) && SupportPart(trail,i,n,texture->TexPathHash,style,plates,now))
                continue;
            if ((Notice || Toolbar) && DetailPart(trail,i,n,texture->TexPathHash,style,plates,now))
                continue;
            if (Toolbar) continue;
            string? source = SharedSheets.GetValueOrDefault(texture->TexPathHash);
            bool grid = n->Type==NodeType.NineGrid;
            if (!grid && iconSheet!=null && role is ComponentType.Button or ComponentType.CheckBox or ComponentType.Window)
            {
                int symbol = CommonGlyph(n);
                if (sign>=0 && style.Buttons && (field==null || (((AtkResNode*)parent.Owner)->NodeFlags & NodeFlags.Enabled)!=0) && (((AtkResNode*)owner)->NodeFlags & NodeFlags.Enabled)!=0 && source=="stepper" && button->ButtonTextNode==null &&
                    n->Width is >= 8 and <= 36 && Math.Abs(n->Width-n->Height)<=3) symbol=sign;
                if (symbol>=0 && symbol<IconArt.Drawn)
                {
                    if (iconSheet[symbol].List.PartCount==0) requestedIcons.Add(symbol);
                    else PaintGrid(-1,i,Surface.Button,style,null,0,symbol:symbol,path:trail,leaf:n);
                    continue;
                }
            }
            if (style.Checks && role is ComponentType.CheckBox or ComponentType.RadioButton &&
                source=="check" && n->Width is >= 8 and <= 32 && n->Height is >= 8 and <= 32)
            {
                PaintGrid(-1,i,Surface.Button,style,null,0,tint:TintOnly.MapTrim,path:trail,leaf:n);
                continue;
            }
            if (!grid) continue;
            if (sign >= 0 && button->ButtonBGNode == n && n->Width is >= 12 and <= 48 &&
                Math.Abs(n->Width - n->Height) <= 4)
            {
                if (style.Buttons && (((AtkResNode*)parent.Owner)->NodeFlags & NodeFlags.Enabled) != 0 &&
                    (((AtkResNode*)owner)->NodeFlags & NodeFlags.Enabled) != 0)
                    PaintGrid(-1,i,Surface.Stepper,style,plates,
                        n == unit->FocusNode || (AtkResNode*)owner == unit->CursorTarget ? style.Hover : 0,
                        path:trail,leaf:n);
                continue;
            }
            if (style.Buttons && role is ComponentType.CheckBox or ComponentType.DropDownList &&
                n->Width >= 32 && n->Height is >= 10 and <= 56 && DropDownAsset(n,Surface.Button))
                PaintGrid(-1,i,Surface.Button,style,plates,0,path:trail,leaf:n);
            else if (style.Buttons && depth>=2 && button!=null && button->ButtonBGNode==n &&
                Sheet(n)==Asset.Button && Backing(n,28,10) && n->Height<=64)
                PaintGrid(-1,i,Surface.Button,style,plates,unit->FocusNode==n ? style.Hover : 0,path:trail,leaf:n);
            else if (style.Panels && role is ComponentType.NumericInput or ComponentType.TextInput &&
                source=="input" && n->Height is >= 12 and <= 44 && n->Width>=24)
                PaintGrid(-1,i,Surface.Inactive,style,plates,0,path:trail,leaf:n);
            else if (style.Rails && role==ComponentType.Slider && source=="rail" && n->Width>=36 && n->Height<=14)
                PaintGrid(-1,i,Surface.Panel,style,null,0,tint:TintOnly.Gauge,path:trail,leaf:n);
        }
        if (role is ComponentType.List or ComponentType.TreeList)
        {
            var list=(AtkComponentList*)cm;
            int start=Math.Max(0,list->FirstVisibleItemIndex);
            int end=Math.Min(Math.Min(list->ListLength,list->AllocatedItemRendererListLength),Math.Min(65536,start+32));
            for (int i=start;i<end && budget-->0;i++)
                Branch(trail,(AtkComponentNode*)Renderer(cm,-2-i),Link.Row,-2-i,style,plates,now,ref budget);
            if (SupportDesk || bookInk || mailInk)
                for (int i=0; i<list->NumCategoryRenderers && i<32 && budget-->0; i++)
                    Branch(trail,(AtkComponentNode*)Renderer(cm,CategoryBase-i),Link.Row,CategoryBase-i,style,plates,now,ref budget);
        }
        trail->Steps[depth]=default;
        trail->Depth--;
    }
}
