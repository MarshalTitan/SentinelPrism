using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    private bool QueuePanel => name is "ContentsFinderConfirm" or "ContentsFinderReady" or "ContentsFinderStatus";

    // The duty status sheet also carries the readiness glyphs. Only the wide
    // backing of the status panel qualifies. Never replace the whole sheet.
    private bool QueueFace(int parent, int index, AtkResNode* n, NativeStyle style, NativeAtlas.Plate* plates)
    {
        if (!QueuePanel || !Visible(n) || n->Color.A == 0 || n->Width < 150 || n->Height < 42 ||
            n->Width > 2048 || n->Height > 1024 || n->Width < unit->RootNode->Width * .65f) return false;
        var source = Resource(n);
        if (source == null || source->IconId is not (0 or uint.MaxValue)) return false;
        if (n->Type == NodeType.Image && Sheet(n) is not (Asset.Queue or Asset.Shell or Asset.Gradient or Asset.List))
            return false;
        bool whole = Full(n, unit->RootNode);
        if (whole && Framed && FrameAsset(n)) Hide(parent, index, style, plates);
        else if (!whole || !Framed)
        {
            int before = Replaced;
            PaintGrid(parent, index, whole ? Surface.Window : Surface.Panel, style, plates, 0);
            if (whole && Replaced > before) Framed = true;
        }
        return true;
    }

    // Chat is separately opt-in. Work only on the skin of visible controls.
    // No traversal into formatted message rows, chat history, links or text.
    private void Chat(NativeStyle style, NativeAtlas.Plate* plates, long now)
    {
        if (plates == null || name is not ("ChatLog" or "ChatLogPanel_0" or "ChatLogPanel_1" or "ChatLogPanel_2" or "ChatLogPanel_3")) return;
        int budget = 2048;
        var m = &unit->UldManager;
        for (int i = 0; i < m->NodeListCount && budget-- > 0; i++)
        {
            var n = m->NodeList[i];
            if (!Visible(n)) continue;
            if (!IsComponent(n))
            {
                ChatFace(-1, i, n, style, plates, false);
                continue;
            }
            var owner = (AtkComponentNode*)n;
            var cm = owner->Component;
            if (!Ready(cm, owner) || DetachedChat != null && cm == DetachedChat->ChatComponent) continue;
            var sub = &cm->UldManager;
            var type = ((AtkUldComponentInfo*)sub->Objects)->ComponentType;
            if (type is ComponentType.Tab or ComponentType.RadioButton)
            {
                if (style.Tabs) Tab(i, cm, style, plates, now, ref budget);
                continue;
            }
            if (type == ComponentType.Button)
            {
                if (style.Buttons) ChatButton(i, -1, cm, style, plates, ref budget);
                continue;
            }
            if (type is not (ComponentType.Base or ComponentType.TextInput or ComponentType.DropDownList or ComponentType.Window)) continue;
            for (int j = 0; j < sub->NodeListCount && budget-- > 0; j++)
            {
                var part = sub->NodeList[j];
                if (!Visible(part)) continue;
                if (!IsComponent(part))
                {
                    ChatFace(i, j, part, style, plates, type == ComponentType.TextInput);
                    continue;
                }
                if (type != ComponentType.Base) continue;
                var child = (AtkComponentNode*)part;
                var nested = child->Component;
                if (!Ready(nested, child)) continue;
                var childType = ((AtkUldComponentInfo*)nested->UldManager.Objects)->ComponentType;
                if (style.Tabs && childType is ComponentType.Tab or ComponentType.RadioButton)
                    Tab(i, nested, style, plates, now, ref budget, j);
                else if (style.Buttons && childType == ComponentType.Button)
                    ChatButton(i, j, nested, style, plates, ref budget);
            }
        }
    }

    private void ChatFace(int parent, int index, AtkResNode* n, NativeStyle style, NativeAtlas.Plate* plates, bool input)
    {
        if (!style.Panels || n->Color.A == 0 || n->Width is < 96 or > 4096 || n->Height is < 12 or > 4096 ||
            n->Type is not (NodeType.NineGrid or NodeType.Image)) return;
        var resource = Resource(n);
        if (resource == null || resource->IconId is not (0 or uint.MaxValue)) return;
        bool skin = Sheet(n) == Asset.Chat;
        if (n->Type == NodeType.Image && !skin) return;
        var root = unit->RootNode;
        if (input || n->Height <= 44)
        {
            if (n->Height <= 44 && (input || skin || parent < 0 && n->Width >= .65f * root->Width))
                PaintGrid(parent, index, Surface.Inactive, style, plates, 0);
            return;
        }
        if (root->Width < 96 || n->Width < .65f * root->Width ||
            n->Height < .45f * root->Height || Framed) return;
        int previous = Replaced;
        PaintGrid(parent, index, Surface.Window, style, plates, 0);
        Framed = Replaced > previous;
    }

    // Compact button backplates must not fill the transparent margin on the
    // icon. Input, tabs, tab bookends and wide buttons retain their own skins.
    private Surface ChatFaceKind(AtkResNode* n, AtkComponentBase* cm)
    {
        if (n->Width is < 10 or > 40 || Math.Abs(n->Width-n->Height)>4) return Surface.Button;
        var log = ChatLayout;
        if (log != null && (log->SettingsComponentNode == cm->OwnerNode || log->AddTabComponentNode == cm->OwnerNode))
            return Surface.ChatButton;
        // The resize handle and unrelated buttons can be just as small. Require
        // a recognized toolbar glyph in this control, in either ULD draw order.
        var m = &cm->UldManager;
        for (int i=0; i<m->NodeListCount && i<16; ++i)
        {
            var part = m->NodeList[i];
            if (!Visible(part) || part->Type != NodeType.Image || Math.Abs(part->Width-part->Height)>4) continue;
            var list = ((AtkImageNode*)part)->PartsList;
            if (iconSheet != null && list != null)
                for (int k=IconArt.Count; k<IconArt.LiveCount; ++k)
                    if (list == &iconSheet[k].List) return Surface.ChatButton;
            if (IconArt.ChatCell(CommonGlyph(part),Math.Max(part->Width,part->Height)) >= IconArt.Count)
                return Surface.ChatButton;
        }
        return Surface.Button;
    }

    private void ChatButton(int parent, int child, AtkComponentBase* cm, NativeStyle style, NativeAtlas.Plate* plates, ref int budget)
    {
        var m = &cm->UldManager;
        for (int i = 0; i < m->NodeListCount && budget-- > 0; ++i)
        {
            var n = m->NodeList[i];
            if (Visible(n) && n->Type == NodeType.Image && iconSheet != null)
            {
                Symbol(parent, i, cm, n, style, child);
                continue;
            }
            if (!Backing(n, 14, 12) || n->Height > 44 || n != ((AtkComponentButton*)cm)->ButtonBGNode) continue;
            var source = Resource(n);
            if (source == null || source->IconId is not (0 or uint.MaxValue)) continue;
            PaintGrid(parent, i, ChatFaceKind(n, cm), style, plates, 0, child);
            return;
        }
    }
}
