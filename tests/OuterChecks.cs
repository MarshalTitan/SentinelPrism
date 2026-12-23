using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static class OuterChecks
{
    public static void Run() => SurfaceFixChecks.TestOuterSurfaces();
}

internal static unsafe partial class SurfaceFixChecks
{
    internal static void TestOuterSurfaces()
    {
        int start = checks;
        AtkTextureResource resource = default;
        AtkUldAsset asset = default;
        asset.AtkTexture.TextureType = TextureType.Resource;
        asset.AtkTexture.Resource = &resource;
        AtkUldPart part = new() { UldAsset = &asset, Width = 64, Height = 64 };
        AtkUldPartsList list = new() { Parts = &part, PartCount = 1 };
        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i = 0; i < (int)Surface.Count; i++)
            plates[i] = new NativeAtlas.Plate { List = list, Slice = 10 };
        OuterFrame(&list, plates, false);
        OuterFrame(&list, plates, true);
        foreach (string name in new[] { "PartyMemberList", "GSInfoEmj", "BannerList", "HousingMenu", "MuteList", "NgWordFilterList" })
        {
            OuterButton(&list, plates, name, false);
            OuterButton(&list, plates, name, true);
        }
        OuterRows(&list, plates);
        Console.WriteLine($"Prism outer surface checks: {checks-start} passed (synthetic client layouts)");
    }

    private static AtkImageNode OuterImage(AtkUldPartsList* list, uint id, ushort w, ushort h)
    {
        AtkImageNode image = new() { PartsList = list };
        var node = (AtkResNode*)&image;
        node->NodeId = id;
        node->Type = NodeType.Image;
        node->NodeFlags = NodeFlags.Visible;
        node->Width = w;
        node->Height = h;
        node->Color.A = 245;
        node->Alpha_2 = 221;
        node->X = node->Y = 4;
        return image;
    }

    private static void OuterFrame(AtkUldPartsList* list, NativeAtlas.Plate* plates, bool unsized)
    {
        AtkResNode root = new() { Type = NodeType.Res, Width = 360, Height = 300, NodeFlags = NodeFlags.Visible };
        AtkUnitBase unit = default;
        unit.RootNode = &root;
        AtkComponentWindow window = default;
        window.OwnerUnitBase = &unit;
        AtkComponentNode owner = default;
        AtkUldComponentInfo type = new() { ComponentType = ComponentType.Window };
        var main = Grid(list, 10);
        var inset = OuterImage(list, 11, 352, 284);
        var control = OuterImage(list, 12, 20, 20);
        var rootArt = OuterImage(list, 13, 352, 284);
        var oldMain = main;
        var oldInset = inset;
        var oldControl = control;
        var oldArt = rootArt;
        AtkResNode** parts = stackalloc AtkResNode*[3];
        parts[0] = (AtkResNode*)&main;
        parts[1] = (AtkResNode*)&inset;
        parts[2] = (AtkResNode*)&control;
        Component(&owner, (AtkComponentBase*)&window, &type, parts, 3, 2);
        AtkResNode** nodes = stackalloc AtkResNode*[2];
        nodes[0] = (AtkResNode*)&owner;
        nodes[1] = (AtkResNode*)&rootArt;
        if (unsized) nodes[0]->Width = nodes[0]->Height = 0;
        unit.WindowNode = &owner;
        Manager(&unit.UldManager, nodes, 2);
        var frame = new NativeDraw();
        frame.Begin(&unit, Group("Inventory"), Style, plates, 100, "Inventory");
        Check(main.PartsList == &plates[(int)Surface.Window].List, "Window background replaced");
        Check(inset.PartsList == &plates[(int)Surface.Clear].List && parts[1]->Color.A == 0 && parts[1]->Alpha_2 == 0, "Remove the inset native gradient even on an unsized owner");
        Check(Same(&rootArt, &oldArt) && Same(&control, &oldControl), "Equal geometry root image and small window icon protected");
        frame.Restore();
        Check(!frame.Detached && Same(&main, &oldMain) && Same(&inset, &oldInset), "Window gradient and frame restored");
        frame.Begin(&unit, Group("Inventory"), Style, null, 110, "Inventory");
        Check(main.PartsList == list && Same(&inset, &oldInset) && Same(&rootArt, &oldArt) &&
            Same(&control, &oldControl), "No gradient removal without a replacement");
        frame.Restore();
        Check(Same(&main, &oldMain), "Window tint fallback restored");
    }

    private static void OuterButton(AtkUldPartsList* list, NativeAtlas.Plate* plates, string name, bool nested)
    {
        AtkResNode root = new() { Type = NodeType.Res, Width = 520, Height = 420, NodeFlags = NodeFlags.Visible };
        AtkUnitBase unit = default;
        unit.RootNode = &root;
        AtkComponentButton button = default; // ButtonBGNode deliberately absent.
        AtkComponentBase container = default;
        AtkComponentNode buttonOwner = default, wrapper = default;
        AtkUldComponentInfo type = new() { ComponentType = ComponentType.Button };
        AtkUldComponentInfo parentType = new() { ComponentType = ComponentType.Base };
        var face = Grid(list, 23, 120, 20);
        var symbol = OuterImage(list, 24, 18, 18);
        var oldFace = face;
        var oldSymbol = symbol;
        AtkResNode** nodes = stackalloc AtkResNode*[4];
        nodes[0] = (AtkResNode*)&wrapper;
        nodes[1] = (AtkResNode*)&buttonOwner;
        nodes[2] = (AtkResNode*)&face;
        nodes[3] = (AtkResNode*)&symbol;
        Component(&buttonOwner, (AtkComponentBase*)&button, &type, nodes + 2, 2, 22);
        if (nested) Component(&wrapper, &container, &parentType, nodes + 1, 1, 21);
        Manager(&unit.UldManager, nested ? nodes : nodes + 1, 1);
        var frame = new NativeDraw();
        frame.Begin(&unit, Group(name), Style, plates, 120, name);
        Check(face.PartsList == &plates[(int)Surface.Button].List && button.ButtonBGNode == null,
            $"{name} button fallback (nested {nested})");
        Check(Same(&symbol, &oldSymbol), "Button image protected");
        frame.Restore();
        Check(Same(&face, &oldFace) && !frame.Detached, "Button restoration");
        frame.Begin(&unit, Group(name), Style with { Buttons = false }, plates, 130, name);
        Check(Same(&face, &oldFace) && Same(&symbol, &oldSymbol), "Button opt-out");
        frame.Restore();
    }

    private static void OuterRows(AtkUldPartsList* list, NativeAtlas.Plate* plates)
    {
        AtkResNode root = new() { Type = NodeType.Res, Width = 400, Height = 490, NodeFlags = NodeFlags.Visible };
        AtkUnitBase unit = default;
        unit.RootNode = &root;
        AtkComponentListItemRenderer renderer = default;
        AtkComponentNode rowOwner = default;
        AtkUldComponentInfo rowType = new() { ComponentType = ComponentType.ListItemRenderer };
        var strip = Grid(list, 31, 240, 20);
        var oldStrip = strip;
        AtkResNode** nodes = stackalloc AtkResNode*[2];
        nodes[0] = (AtkResNode*)&rowOwner;
        nodes[1] = (AtkResNode*)&strip;
        Component(&rowOwner, (AtkComponentBase*)&renderer, &rowType, nodes + 1, 1, 30);
        Manager(&unit.UldManager, nodes, 1);
        var frame = new NativeDraw();
        foreach (string name in new[] { "GSInfoCardDeck", "MonsterNote" })
        {
            frame.Begin(&unit, Group(name), Style, plates, 140, name);
            Check(strip.PartsList == &plates[(int)Surface.Row].List, name + " header replaced");
            frame.Restore();
            Check(Same(&strip, &oldStrip), name + " header restored");
        }
        rowType.ComponentType = ComponentType.Base;
        frame.Begin(&unit, Group("MonsterNote"), Style, plates, 141, "MonsterNote");
        Check(strip.PartsList == &plates[(int)Surface.Row].List, "Base component log header");
        frame.Restore();
        frame.Begin(&unit, Group("MonsterNote"), Style with { Panels=false }, plates, 142, "MonsterNote");
        Check(Same(&strip, &oldStrip), "Log header respects inner background opt-out");
        frame.Restore();
        AtkComponentList menu = default;
        AtkComponentNode menuOwner = default;
        AtkUldComponentInfo menuType = new() { ComponentType = ComponentType.List };
        var panel = Grid(list, 41, 150, 262);
        var oldPanel = panel;
        nodes[0] = (AtkResNode*)&menuOwner;
        nodes[1] = (AtkResNode*)&panel;
        Component(&menuOwner, (AtkComponentBase*)&menu, &menuType, nodes + 1, 1, 40);
        frame.Begin(&unit, Group("ContextMenu"), Style, plates, 150, "ContextMenu");
        Check(panel.PartsList == &plates[(int)Surface.Tooltip].List, "Context popup list backplate");
        frame.Restore();
        Check(Same(&panel, &oldPanel) && !frame.Detached, "Context popup restoration");
        frame.Begin(&unit, Group("ContextMenu"), Style with { Panels = false }, plates, 151, "ContextMenu");
        Check(frame.Count == 0 && Same(&panel, &oldPanel), "Popup panel opt-out");
        frame.Restore();

        var title = Grid(list, 88, 190, 20);
        nodes[0] = (AtkResNode*)&title;
        frame.Begin(&unit, Group("AddonContextMenuTitle"), Style, plates, 160, "AddonContextMenuTitle");
        Check(title.PartsList == &plates[(int)Surface.Tooltip].List, "Short separate popup title");
        frame.Restore();
        nodes[0] = (AtkResNode*)&panel;
        foreach (var name in new[] { "MountSpeed", "BannerList", "HousingMenu", "MuteList", "NgWordFilterList",
            "VVDFinder", "Orchestrion" })
        {
            frame.Begin(&unit, Group(name), Style, plates, 165, name);
            var surface = name is "Orchestrion" or "VVDFinder" ? Surface.Paper : Surface.Window;
            Check(panel.PartsList == &plates[(int)surface].List, name + " body");
            frame.Restore();
            Check(Same(&panel,&oldPanel), name + " exact rollback");
        }
    }
}
