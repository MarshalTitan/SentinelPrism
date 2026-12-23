using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static class DropDownChecks
{
    internal static void Run() => SurfaceFixChecks.TestDropDowns();
}

internal static unsafe partial class SurfaceFixChecks
{
    internal static void TestDropDowns()
    {
        int before = checks;
        Check(sizeof(AtkComponentDropDownList) == 0xE0, "Pinned dropdown size");
        AtkTextureResource resource = default;
        AtkUldAsset stock = default;
        stock.AtkTexture.TextureType = TextureType.Resource;
        stock.AtkTexture.Resource = &resource;
        AtkUldPart part = new() { UldAsset = &stock, Width = 44, Height = 23 };
        AtkUldPartsList list = new() { Parts = &part, PartCount = 1 };
        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i = 0; i < (int)Surface.Count; i++)
            plates[i] = new NativeAtlas.Plate { List = list, Slice = 10 };

        AtkResNode root = new() { Type = NodeType.Res, Width = 480, Height = 440, NodeFlags = NodeFlags.Visible };
        AtkUnitBase unit = default;
        unit.RootNode = &root;
        var button = Grid(&list, 5, 168, 21);
        var backdrop = Grid(&list, 7, 160, 75);
        var highlight = Grid(&list, 8, 148, 21);
        AtkImageNode arrow = new() { PartsList = &list };
        *(AtkResNode*)&arrow = new AtkResNode { NodeId = 6, Type = NodeType.Image, Width = 12, Height = 12,
            NodeFlags = NodeFlags.Visible };
        ((AtkResNode*)&arrow)->Color.A = 255;
        var oldButton = button;
        var oldPopup = backdrop;
        var oldArrow = arrow;
        var oldSelection = highlight;
        AtkResNode** nodes = stackalloc AtkResNode*[8];
        AtkComponentNode owner = default, field = default, popup = default;
        AtkUldComponentInfo controlType = new() { ComponentType = ComponentType.DropDownList };
        AtkUldComponentInfo faceType = new() { ComponentType = ComponentType.CheckBox };
        AtkUldComponentInfo popupType = new() { ComponentType = ComponentType.List };
        AtkComponentCheckBox face = default;
        AtkComponentList choices = new() { SelectedItemIndex = 1 };
        AtkComponentDropDownList control = new() { Checkbox = &face, List = &choices };
        nodes[0] = (AtkResNode*)&owner;
        nodes[1] = (AtkResNode*)&field;
        nodes[2] = (AtkResNode*)&popup;
        nodes[3] = (AtkResNode*)&button;
        nodes[4] = (AtkResNode*)&arrow;
        nodes[5] = (AtkResNode*)&backdrop;
        nodes[6] = (AtkResNode*)&highlight;
        ((AtkComponentButton*)&face)->ButtonBGNode = nodes[3];
        Component(&field, (AtkComponentBase*)&face, &faceType, nodes + 3, 2, 3);
        Component(&popup, (AtkComponentBase*)&choices, &popupType, nodes + 5, 2, 4);
        Component(&owner, (AtkComponentBase*)&control, &controlType, nodes + 1, 2, 2);
        Manager(&unit.UldManager, nodes, 1);
        var frame = new NativeDraw();
        foreach (string name in new[] { "ContentsNote", "MonsterNote", "GatheringNote", "ConfigSystem", "FreeCompanyActivity", "PcSearchDetail", "TeleportSetting", "ShopExchangeCurrency", "Dawn", "RetainerSellList" })
        {
            control.IsOpen = false;
            frame.Begin(&unit, Group(name), Style, plates, 10, name);
            Check(button.PartsList == &plates[(int)Surface.Button].List && Same(&backdrop, &oldPopup),
                "Closed dropdown must only style its field on " + name);
            frame.Restore();
            control.IsOpen = true;
            frame.Begin(&unit, Group(name), Style, plates, 20, name);
            Check(button.PartsList == &plates[(int)Surface.Selected].List &&
                backdrop.PartsList == &plates[(int)Surface.Tooltip].List, "Dropdown field and popup on " + name);
            Check(control.IsOpen && choices.SelectedItemIndex == 1 && Same(&arrow, &oldArrow) &&
                Same(&highlight, &oldSelection), "Keep arrow, selected choice and highlight on " + name);
            frame.Restore();
            Check(Same(&button, &oldButton) && Same(&backdrop, &oldPopup) && !frame.Detached,
                "Restore both dropdown layers on " + name);
        }
        frame.Begin(&unit, Group("ContentsNote"), Style with { Panels = false }, plates, 30, "ContentsNote");
        Check(button.PartsList != &list && Same(&backdrop, &oldPopup), "Disabled popup panels");
        frame.Restore();
        frame.Begin(&unit, Group("ContentsNote"), Style with { Buttons = false }, plates, 40, "ContentsNote");
        Check(Same(&button, &oldButton) && Same(&backdrop, &oldPopup), "Dropdown opt-out");
        frame.Restore();
        control.Checkbox = null;
        popupType.ComponentType = ComponentType.Button;
        frame.Begin(&unit, Group("ContentsNote"), Style, plates, 50, "ContentsNote");
        Check(Same(&button, &oldButton) && Same(&backdrop, &oldPopup), "Reject missing pointer and wrong runtime type");
        frame.Restore();

        Manager(&((AtkComponentBase*)&control)->UldManager, nodes + 3, 2, &controlType);
        resource.TexPathHash = IconArt.PathHash("ui/uld/DropDownA.tex");
        frame.Begin(&unit, Group("ContentsNote"), Style, plates, 60, "ContentsNote");
        Check(button.PartsList != &list && Same(&arrow, &oldArrow), "Recognize direct field skin without changing arrow");
        frame.Restore();
        resource.TexPathHash = 0;
        frame.Begin(&unit, Group("ContentsNote"), Style, plates, 70, "ContentsNote");
        Check(Same(&button, &oldButton), "Ignore unrelated decorations");
        frame.Restore();
        Console.WriteLine($"Prism dropdown checks: {checks-before} passed (synthetic popup and field layouts)");
    }
}
