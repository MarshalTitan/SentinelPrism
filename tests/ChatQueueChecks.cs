using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using SentinelCore.UI;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    internal static void ChatAndQueue()
    {
        int start = checks;
        AtkTextureResource source = default;
        AtkUldAsset stock = default;
        stock.AtkTexture.TextureType = TextureType.Resource;
        stock.AtkTexture.Resource = &source;
        AtkUldPart part = new() { UldAsset = &stock, Width = 64, Height = 64 };
        AtkUldPartsList list = new() { Parts = &part, PartCount = 1 };
        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i = 0; i < (int)Surface.Count; ++i)
            plates[i] = new NativeAtlas.Plate { List = list, Slice = 12 };

        var frame = new NativeDraw();
        var chat = Style with { Groups = ["chat"] };
        var duties = Style with { Groups = ["duties"] };
        AtkUnitBase unit = default;
        AtkResNode root = new() { Type = NodeType.Res, Width = 360, Height = 120, NodeFlags = NodeFlags.Visible };
        unit.RootNode = &root;
        AtkResNode** nodes = stackalloc AtkResNode*[12];
        var frameFace = Grid(&list, 10, 360, 120);
        var inset = Grid(&list, 11, 344, 76);
        var role = OuterImage(&list, 12, 32, 32);
        AtkTextNode label = default;
        var text = (AtkResNode*)&label;
        text->Type = NodeType.Text;
        text->NodeFlags = NodeFlags.Visible;
        text->Color.A = 207;
        nodes[0] = (AtkResNode*)&frameFace;
        nodes[1] = (AtkResNode*)&inset;
        nodes[1]->X = 8;
        nodes[1]->Y = 32;
        nodes[2] = (AtkResNode*)&role;
        nodes[3] = text;
        var oldFace = frameFace;
        var oldInset = inset;
        var oldRole = role;
        var oldText = label;
        Manager(&unit.UldManager, nodes, 4);
        source.TexPathHash = IconArt.PathHash("ui/uld/contentsfinder_hr1.tex");
        foreach (var name in new[] { "ContentsFinderReady", "ContentsFinderConfirm", "ContentsFinderStatus" })
        {
            var group = Group(name);
            Check(NativeCatalog.Eligible(duties, group) && !NativeCatalog.Eligible(chat, group), name + " duty opt-in");
            frame.Begin(&unit, group, duties, plates, 10, name);
            Check(frameFace.PartsList == &plates[(int)Surface.Window].List &&
                inset.PartsList == &plates[(int)Surface.Panel].List, name + " frame and inset");
            Check(Same(&role, &oldRole) && Same(&label, &oldText), name + " keeps role, progress and captions");
            frame.Restore();
            Check(!frame.Detached && Same(&frameFace, &oldFace) && Same(&inset, &oldInset), name + " exact rollback");
            frame.Begin(&unit, group, duties with { PackOnly = true }, plates, 15, name);
            Check(frame.Count == 0 && Same(&frameFace, &oldFace) && Same(&inset, &oldInset) &&
                Same(&role, &oldRole) && Same(&label, &oldText), name + " pack only");
            frame.Restore();
        }

        source.TexPathHash = IconArt.PathHash("ui/uld/chatlog_hr1.tex");
        root.Width = 668;
        root.Height = 320;
        var backdrop = Grid(&list, 20, 668, 320);
        var field = Grid(&list, 21, 630, 22);
        var previousBackdrop = backdrop;
        var previousField = field;
        AtkComponentTextInput input = default;
        AtkComponentNode inputOwner = default;
        AtkUldComponentInfo inputType = new() { ComponentType = ComponentType.TextInput };
        nodes[0] = (AtkResNode*)&backdrop;
        nodes[1] = (AtkResNode*)&inputOwner;
        nodes[2] = (AtkResNode*)&field;
        nodes[3] = text;
        Component(&inputOwner, (AtkComponentBase*)&input, &inputType, nodes + 2, 2, 22);
        Manager(&unit.UldManager, nodes, 2);
        var beforeInput = input;
        var chatGroup = Group("ChatLog");
        Check(NativeCatalog.Eligible(chat, chatGroup) && !NativeCatalog.Eligible(duties, chatGroup), "ChatLog separate opt-in");
        frame.Begin(&unit, chatGroup, chat, plates, 20, "ChatLog");
        Check(backdrop.PartsList == &plates[(int)Surface.Window].List &&
            field.PartsList == &plates[(int)Surface.Inactive].List, "Chat background and input face");
        Check(Same(&input, &beforeInput) && Same(&label, &oldText), "Keep chat input state and text");
        frame.Restore();
        Check(!frame.Detached && Same(&backdrop, &previousBackdrop) && Same(&field, &previousField), "Chat exact restoration");
        var tinted = HudAppearance.Apply(chat, id => HudStudio.Resolve(
            new() { Background = 0xff0000ffu, Opacity = .3f, Enabled = id == "chat" }, false, true, false));
        frame.Begin(&unit, chatGroup, tinted, plates, 22, "ChatLog");
        Check(nodes[0]->AddRed > 0 && nodes[0]->AddBlue < 0 && nodes[0]->Color.A < ((AtkResNode*)&previousBackdrop)->Color.A &&
            Same(&input, &beforeInput) && Same(&label, &oldText), "Chat tint and fade preserve input and text");
        frame.Restore();
        Check(Same(&backdrop, &previousBackdrop) && Same(&field, &previousField), "Custom chat exact restoration");
        frame.Begin(&unit, chatGroup, chat with { PackOnly = true }, plates, 25, "ChatLog");
        Check(frame.Count == 0 && Same(&backdrop, &previousBackdrop) && Same(&field, &previousField), "Pack-only chat");
        frame.Restore();

        var selected = Grid(&list, 31, 142, 24);
        var idle = Grid(&list, 32, 142, 24);
        var previousSelected = selected;
        var previousIdle = idle;
        AtkComponentBase container = default;
        AtkComponentRadioButton activeTab = default, idleTab = default;
        AtkComponentNode parent = default, left = default, right = default;
        AtkUldComponentInfo baseType = new() { ComponentType = ComponentType.Base };
        AtkUldComponentInfo radioType = new() { ComponentType = ComponentType.RadioButton };
        nodes[1] = (AtkResNode*)&parent;
        nodes[2] = (AtkResNode*)&left;
        nodes[3] = (AtkResNode*)&right;
        nodes[4] = (AtkResNode*)&selected;
        nodes[5] = (AtkResNode*)&idle;
        Component(&left, (AtkComponentBase*)&activeTab, &radioType, nodes + 4, 1, 33);
        Component(&right, (AtkComponentBase*)&idleTab, &radioType, nodes + 5, 1, 34);
        Component(&parent, &container, &baseType, nodes + 2, 2, 35);
        var a = (AtkComponentButton*)&activeTab;
        var b = (AtkComponentButton*)&idleTab;
        a->ButtonBGNode = nodes[4];
        b->ButtonBGNode = nodes[5];
        a->Flags = 1u << 18;
        b->Flags = 0;
        var beforeA = activeTab;
        var beforeB = idleTab;
        for (int i = 0; i < 4; ++i)
        {
            string name = "ChatLogPanel_" + i;
            var group = Group(name);
            Check(NativeCatalog.Eligible(chat, group) && !NativeCatalog.Eligible(duties, group), name + " chat opt-in");
            frame.Begin(&unit, group, chat, plates, 30, name);
            Check(backdrop.PartsList == &plates[(int)Surface.Window].List &&
                selected.PartsList == &plates[(int)Surface.Selected].List &&
                idle.PartsList == &plates[(int)Surface.Inactive].List, name + " background and nested tabs");
            Check(Same(&activeTab, &beforeA) && Same(&idleTab, &beforeB), name + " keep native selection and flags");
            frame.Restore();
            Check(!frame.Detached && Same(&backdrop, &previousBackdrop) &&
                Same(&selected, &previousSelected) && Same(&idle, &previousIdle), name + " exact restoration");
            frame.Begin(&unit, group, chat with { PackOnly = true }, plates, 35, name);
            Check(frame.Count == 0 && Same(&backdrop, &previousBackdrop) &&
                Same(&selected, &previousSelected) && Same(&idle, &previousIdle), name + " pack only");
            frame.Restore();
        }
        Console.WriteLine($"Prism chat and queue: {checks-start} passed (synthetic native layouts)");
    }
}
