using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    private bool Notice => name is "RecommendList" or "AchievementInfo" or "AchievementSetting";
    private bool Toolbar => GroupId == "chat" && name is "ChatLog" or "ChatLogPanel_0" or "ChatLogPanel_1" or "ChatLogPanel_2" or "ChatLogPanel_3";

    // Typed fields establish ownership. They are compared to nodes in the verified live hierarchy,
    // never followed to outside components. Unknown layouts fall back to shared skins.
    private AddonChatLog* ChatLayout => name == "ChatLog" && sizeof(AddonChatLog) == 0x638 &&
        unit->IsReady && unit->Name[..8].SequenceEqual("ChatLog\0"u8) ? (AddonChatLog*)unit : null;

    private AddonChatLogPanel* DetachedChat => Toolbar && name != "ChatLog" &&
        sizeof(AddonChatLogPanel) == 0x3E8 && unit->IsReady && unit->Name[..13].SequenceEqual("ChatLogPanel_"u8)
        && unit->Name[13] == name[13] && unit->Name[14] == 0 ? (AddonChatLogPanel*)unit : null;

    private static bool Divider(AtkResNode* n, uint hash) =>
        n->Height is >= 1 and <= 8 && n->Width is >= 60 and <= 1400 &&
        SharedSheets.GetValueOrDefault(hash) == "separator";

    // The normal title frame and paper surfaces run afterwards. Only draw wide backing
    // strips, exact tab bookends and separator skins here. Art and medals stay native.
    private void DetailRoot(int i, AtkResNode* n, NativeStyle style, NativeAtlas.Plate* plates)
    {
        if (n->Color.A == 0 || n->Type is not (NodeType.Image or NodeType.NineGrid)) return;
        var res = Resource(n);
        if (res == null || res->IconId is not (0 or uint.MaxValue)) return;
        if (Notice && style.Panels)
        {
            if (Divider(n,res->TexPathHash))
                PaintGrid(-1,i,Surface.Panel,style,null,0,tint:TintOnly.Detail);
            else if (n->Width is >= 84 and <= 1280 && n->Height is >= 12 and <= 48 && n->Width >= n->Height*3 &&
                Sheet(n) is Asset.List or Asset.Strip)
                PaintGrid(-1,i,Surface.Row,style,plates,0);
        }
        if (!Toolbar || !style.Tabs || n->Height is < 10 or > 54) return;
        var log = ChatLayout;
        var panel = DetachedChat;
        bool end = log != null && ((AtkResNode*)log->TabBarEndImageNode == n || (AtkResNode*)log->TabBarStartImageNode == n)
                || panel != null && (AtkResNode*)panel->TabStartImageNode == n;
        if (end && n->Width is > 0 and <= 56 || Sheet(n) == Asset.Chat &&
            n->Type == NodeType.NineGrid && n->Width is > 0 and < 12)
            PaintGrid(-1,i,Surface.Inactive,style,plates,0);
    }

    private bool DetailPart(MenuPath* route, int index, AtkResNode* n, uint hash,
        NativeStyle style, NativeAtlas.Plate* plates, long now)
    {
        var depth = route->Depth - 1;
        var here = route->Steps[depth];
        var parent = depth == 0 ? default : route->Steps[depth-1];
        var owner = (AtkResNode*)here.Owner;
        var role = here.Type;
        bool enabled = (owner->NodeFlags & NodeFlags.Enabled) != 0;
        bool focus = enabled && (unit->FocusNode == owner || unit->ComponentFocusNode == owner ||
             unit->CursorTarget == owner || unit->CursorTarget == n || unit->FocusNode == n);
        float glow = focus ? motion.Sample(unit->Id,owner->NodeId,now,true,style) * .55f : 0;
        var source = SharedSheets.GetValueOrDefault(hash);
        bool grid = n->Type == NodeType.NineGrid;
        bool small = n->Width is >= 5 and <= 40 && n->Height is >= 5 and <= 40;
        bool wide = n->Width is >= 64 and <= 1400 && n->Height is >= 10 and <= 58 && n->Width > n->Height*2;
        var sheet = Sheet(n);
        var button = role is ComponentType.CheckBox or ComponentType.Button or ComponentType.RadioButton or ComponentType.Tab
            ? (AtkComponentButton*)here.Component : null;
        bool exact = button != null && button->ButtonBGNode == n;
        var dropdown = role == ComponentType.DropDownList ? (AtkComponentDropDownList*)here.Component :
            parent.Type == ComponentType.DropDownList ? (AtkComponentDropDownList*)parent.Component : null;
        bool field = dropdown != null && (role == ComponentType.DropDownList ||
            role == ComponentType.CheckBox && (AtkComponentBase*)dropdown->Checkbox == here.Component);
        bool skin = DropDownSkins.TryGetValue(hash, out var face) && face == Surface.Button;
        if (style.Buttons && (field || skin && role == ComponentType.CheckBox))
        {
            if (wide && (skin || exact) || Toolbar && small && grid && exact)
            {
                bool selected = dropdown != null ? dropdown->IsOpen : button != null && button->IsChecked;
                PaintGrid(-1,index,selected ? Surface.Selected : Surface.Button,style,plates,glow,path:route,leaf:n);
                return true;
            }
            if (small && !grid && !exact && (skin || Toolbar && sheet == Asset.Chat))
            {
                // Keep the native arrow, flip and animation frames. Chat's selector can contain a speech bubble.
                PaintGrid(-1,index,Surface.Selected,style,null,0,tint:TintOnly.Detail,path:route,leaf:n);
                return true;
            }
        }
        if (Toolbar)
        {
            if (style.Tabs && role is ComponentType.Tab or ComponentType.RadioButton &&
                n->Height is >= 10 and <= 56 && n->Width is > 0 and <= 560 &&
                (grid && (exact || sheet is Asset.Chat or Asset.Tab || n->Width >= 30) ||
                    !grid && sheet is Asset.Chat or Asset.Tab && (n->Width >= 30 || n->Width <= 9)))
            {
                bool selected = button->IsChecked;
                int before = Count;
                PaintGrid(-1,index,selected ? Surface.Selected : Surface.Inactive,style,plates,glow,path:route,leaf:n);
                if (Count > before) { TabsDrawn++; if (selected) ActiveTabs++; }
                return true;
            }
            if (!style.Buttons || !small || role is not (ComponentType.Button or ComponentType.CheckBox or ComponentType.Base)) return false;
            var log = ChatLayout;
            int cell = log != null && here.Owner == log->AddTabComponentNode ? IconArt.Plus :
                log != null && here.Owner == log->SettingsComponentNode ? IconArt.Cog : -1;
            if (grid && (exact || sheet is Asset.Chat or Asset.Button))
            {
                PaintGrid(-1,index,ChatFaceKind(n,here.Component),style,plates,glow,path:route,leaf:n);
                return true;
            }
            if (grid || !style.Icons || role == ComponentType.Base && cell < 0) return false;
            // A whole CircleButtons cell can itself be the button background.
            // Require a known source crop before replacing such combined art.
            if (cell < 0 || exact) cell = CommonGlyph(n);
            if (cell >= 0 && iconSheet != null && cell < IconArt.Drawn && Math.Abs(n->Width-n->Height) <= 4)
            {
                cell = IconArt.ChatCell(cell,Math.Max(n->Width,n->Height));
                if (exact && cell < IconArt.Count) return false;
                if (iconSheet[cell].List.PartCount > 0)
                    PaintGrid(-1,index,Surface.Button,style,null,cell >= IconArt.Count ? glow : 0,symbol:cell,path:route,leaf:n);
                else requestedIcons.Add(cell);
                return true;
            }
            if (sheet == Asset.Chat || exact && sheet == Asset.Button)
            {
                PaintGrid(-1,index,Surface.Button,style,null,0,tint:TintOnly.Detail,path:route,leaf:n);
                return true;
            }
            return false;
        }
        if (style.Panels && Divider(n,hash))
        {
            PaintGrid(-1,index,Surface.Panel,style,null,0,tint:TintOnly.Detail,path:route,leaf:n);
            return true;
        }
        if (style.Checks && role == ComponentType.CheckBox && small && !field && (exact || source=="check"))
        {
            // The native checkmark may be on the very same image as the square.
            bool selected = button->IsChecked;
            PaintGrid(-1,index,selected ? Surface.Selected : Surface.Button,style,grid && exact ? plates : null,glow,
                tint:grid && exact ? TintOnly.No : selected ? TintOnly.Detail : TintOnly.CheckFace,path:route,leaf:n);
            return true;
        }
        if (style.Rails && role == ComponentType.Button && parent.Type == ComponentType.ScrollBar &&
            n->Width is >= 2 and <= 32 && n->Height is >= 4 and <= 2000 && (exact || source=="rail"))
        {
            var bar = (AtkComponentScrollBar*)parent.Component;
            bool thumb = bar->ThumbNode == here.Owner && bar->ThumbButton == button;
            bool track = bar->TrackNode == here.Owner && bar->TrackButton == button;
            if (thumb == track) return false;
            PaintGrid(-1,index,thumb ? Surface.Selected : Surface.Panel,style,plates,glow,path:route,leaf:n);
            return true;
        }
        if (style.Panels && wide && (role is ComponentType.ListItemRenderer or ComponentType.RadioButton or ComponentType.Button
            || role == ComponentType.Base && sheet is Asset.Strip or Asset.List) &&
            (grid || sheet is Asset.Strip or Asset.List || exact && sheet is Asset.Button))
        {
            bool selected = button != null && button->IsChecked;
            if (role == ComponentType.ListItemRenderer && parent.Type is ComponentType.List or ComponentType.TreeList)
            {
                var list = (AtkComponentList*)parent.Component;
                selected = list->SelectedItemIndex >= 0 && list->SelectedItemIndex == ((AtkComponentListItemRenderer*)here.Component)->ListItemIndex;
            }
            PaintGrid(-1,index,selected ? Surface.Selected : focus ? Surface.Button : Surface.Row,style,plates,glow,path:route,leaf:n);
            return true;
        }
        return false;
    }
}
