using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    private static void RealParts(AtkUnitBase* unit, AtkUldPartsList* list, NativeAtlas.Plate* plates)
    {
        var resource = list->Parts->UldAsset->AtkTexture.Resource;
        var frame = new NativeDraw();
        AtkImageNode image = new() { PartsList = list, WrapMode = 1 };
        var n = (AtkResNode*)&image;
        *n = new AtkResNode { Type = NodeType.Image, NodeId = 25, NodeFlags = NodeFlags.Visible, Width = 24, Height = 24 };
        n->Color.A = n->Alpha_2 = 255;
        n->AddGreen = 18;
        var original = image;
        AtkResNode** nodes = stackalloc AtkResNode*[1];
        nodes[0] = n;
        Manager(&unit->UldManager, nodes, 1);
        NativeAtlas.Plate* icons = stackalloc NativeAtlas.Plate[IconArt.Count];
        new Span<NativeAtlas.Plate>(icons, IconArt.Count).Clear();
        resource->IconId = 62119;
        frame.Begin(unit, Group("CharacterClass"), Style, plates, 90, "CharacterClass", icons);
        Check(frame.RequestedIcons == (1UL << 19) && Same(&image, &original), "Use stock art during deferred upload");
        frame.Restore();
        for (int id = 1; id <= 42; id++)
        {
            icons[id].Part.UldAsset = &icons[id].Asset;
            icons[id].Part.Width = icons[id].Part.Height = IconArt.Size;
            icons[id].List.Parts = &icons[id].Part;
            icons[id].List.PartCount = 1;
        }
        frame.Begin(unit, Group("CharacterClass"), Style, plates, 100, "CharacterClass", icons);
        Check(frame.SymbolsDrawn == 1 && image.PartsList == &icons[19].List && image.PartId == 0 &&
            image.WrapMode == 2 && n->AddGreen == 0, "Job image uses one stretched standalone texture");
        frame.Restore();
        Check(Same(&image, &original), "Restore the original image part, wrap and tint exactly");
        frame.Begin(unit, Group("CharacterClass"), Style with { Icons = false }, plates, 200, "CharacterClass", icons);
        Check(frame.Count == 0 && Same(&image, &original), "Icon opt-out");
        frame.Restore();
        frame.Begin(unit, Group("PvPCharacter"), Style with { JobIcons = false }, plates, 206, "PvPCharacter", icons);
        Check(frame.Count == 0 && frame.RequestedIcons == 0 && Same(&image, &original), "Independent class icon switch");
        frame.Restore();
        image.Flags = ImageNodeFlags.AutoFit;
        var fitted = image;
        for (int id = 1; id <= 42; id++)
        {
            resource->IconId = (uint)(62000+id);
            frame.Begin(unit, Group("PvPCharacter"), Style, plates, 207, "PvPCharacter", icons);
            Check(image.PartsList == &icons[id].List && image.PartsList->PartCount == 1 &&
                image.PartId == 0 && image.PartsList->Parts->U == 0 && image.PartsList->Parts->V == 0 &&
                image.PartsList->Parts->UldAsset == &icons[id].Asset, "Auto-fit can only show one job");
            frame.Restore();
            Check(Same(&image, &fitted), "Auto-fit fully restored");
        }
        image = original;
        frame.Begin(unit, Group("Inventory"), Style, plates, 210, "Inventory", icons);
        Check(frame.Count == 0 && Same(&image, &original), "No inventory item substitution");
        frame.Restore();
        frame.Begin(unit, Group("CharacterClass"), Style, plates, 220, "CharacterClass", icons);
        AtkUldPartsList other = *list;
        image.PartsList = &other;
        frame.Restore();
        Check(frame.Detached && image.PartsList == &other && frame.Conflicts == 1, "Do not free borrowed images on conflict");
        image = original;
        resource->IconId = 0;
        n->Width = 310; n->Height = 295;
        resource->TexPathHash = IconArt.PathHash("ui/uld/Journal_Frame_hr1.tex");
        frame.Begin(unit, Group("Achievement"), Style, plates, 300, "Achievement");
        Check(image.PartsList == &plates[(int)Surface.Paper].List, "Eligible book image is replaced");
        frame.Restore();
        resource->TexPathHash = IconArt.PathHash("ui/uld/Portrait.tex");
        frame.Begin(unit, Group("Achievement"), Style, plates, 310, "Achievement");
        Check(image.PartsList == list && frame.Count == 0, "Same-sized illustration preserved");
        frame.Restore();

        AtkComponentWindow window = default;
        AtkComponentNode owner = default;
        AtkUldComponentInfo type = new() { ComponentType = ComponentType.Window };
        var stock = Grid(list, 34);
        AtkResNode** children = stackalloc AtkResNode*[2];
        children[0] = (AtkResNode*)&stock;
        children[1] = n;
        nodes[0] = (AtkResNode*)&owner;
        Component(&owner, (AtkComponentBase*)&window, &type, children, 2, 42);
        resource->TexPathHash = IconArt.PathHash("ui/uld/WindowA_Gradation.tex");
        frame.Begin(unit, Group("Inventory"), Style, plates, 320, "Inventory");
        Check(frame.Framed && frame.Hidden == 1 && n->Color.A == 0 && n->Alpha_2 == 0, "No old gradation over new frame");
        frame.Restore();
        Check(n->Color.A == 255 && n->Alpha_2 == 255 && n->AddGreen == 18, "Gradation restored");
        // The same layer can be owned by the root instead of the window.
        AtkResNode** outer = stackalloc AtkResNode*[2];
        outer[0] = nodes[0]; outer[1] = n;
        Manager(&unit->UldManager, outer, 2);
        Manager(&((AtkComponentBase*)&window)->UldManager, children, 1, &type);
        frame.Begin(unit, Group("Inventory"), Style, plates, 330, "Inventory");
        Check(frame.Framed && frame.Hidden == 1 && n->Color.A == 0, "Root gradient removed with confirmed frame");
        frame.Restore();
        Check(n->Color.A == 255, "Root gradient restored");
        resource->TexPathHash = 0;

        // A configuration page can host another component's tab strip.
        AtkComponentTab tab = default;
        AtkComponentNode sub = default;
        AtkUldComponentInfo tabType = new() { ComponentType = ComponentType.Tab };
        var face = Grid(list, 82, 150, 20);
        var previous = face;
        AtkResNode** faces = stackalloc AtkResNode*[1];
        faces[0] = (AtkResNode*)&face;
        Component(&sub, (AtkComponentBase*)&tab, &tabType, faces, 1, 83);
        ((AtkComponentButton*)&tab)->Flags = 1u << 18;
        children[1] = (AtkResNode*)&sub;
        Manager(&((AtkComponentBase*)&window)->UldManager, children, 2, &type);
        Manager(&unit->UldManager, outer, 1);
        frame.Begin(unit, Group("ConfigCharacter"), Style, plates, 340, "ConfigCharacter");
        Check(frame.ActiveTabs == 1 && face.PartsList == &plates[(int)Surface.Selected].List, "Nested tab");
        frame.Restore();
        Check(Same(&face, &previous), "Nested tab restoration");
        frame.Begin(unit, Group("ConfigCharacter"), Style with { Tabs = false }, plates, 350, "ConfigCharacter");
        Check(frame.TabsDrawn == 0 && Same(&face, &previous), "Nested tab opt-out");
        frame.Restore();
    }

    private static void ReusedRows(AtkUnitBase* unit, AtkUldPartsList* parts, NativeAtlas.Plate* plates)
    {
        AtkComponentList list = default;
        AtkComponentListItemRenderer row = default;
        AtkComponentNode owner = default, child = default;
        AtkUldComponentInfo listType = new() { ComponentType = ComponentType.TreeList };
        AtkUldComponentInfo rowType = new() { ComponentType = ComponentType.ListItemRenderer };
        var heading = Grid(parts, 71, 242, 21);
        var original = heading;
        AtkResNode label = new() { NodeFlags = NodeFlags.Visible, Type = NodeType.Text };
        AtkResNode** nodes = stackalloc AtkResNode*[3];
        nodes[0] = (AtkResNode*)&owner;
        nodes[1] = &label;
        nodes[2] = (AtkResNode*)&heading;
        Manager(&unit->UldManager, nodes, 1);
        Component(&owner, (AtkComponentBase*)&list, &listType, nodes + 1, 1, 92);
        Component(&child, (AtkComponentBase*)&row, &rowType, nodes + 2, 1, 93);
        list.ListLength = list.AllocatedItemRendererListLength = 1;
        list.SelectedItemIndex = -1;
        AtkComponentList.ListItem item = new() { AtkComponentListItemRenderer = &row };
        list.ItemRendererList = &item;
        var frame = new NativeDraw();
        var group = Group("FishingNote");
        frame.Begin(unit, group, Style, plates, 400, "FishingNote");
        Check(frame.Headings == 1 && heading.PartsList == &plates[(int)Surface.Row].List, "Virtualized row");
        frame.Restore();
        Check(Same(&heading, &original), "Virtual row restoration");
        list.AllocatedItemRendererListLength = 0;
        frame.Begin(unit, group, Style, plates, 410, "FishingNote");
        Check(frame.Count == 0, "Unallocated rows are untouched");
        frame.Restore();
        AtkComponentList.CategoryItem category = new() { AtkComponentListItemRenderer = &row };
        list.NumCategoryRenderers = 1;
        list.CategoryItemRendererList = &category;
        frame.Begin(unit, group, Style, plates, 420, "FishingNote");
        Check(frame.Headings == 1 && heading.PartsList == &plates[(int)Surface.Row].List, "Virtual category");
        list.NumCategoryRenderers = 0;
        frame.Restore();
        Check(frame.Detached && frame.Conflicts == 1, "Renderer disappeared during draw");
    }

    private static void Palettes()
    {
        foreach (var f in Finish.Themes)
        for (int q = 0; q < 4; q++)
        {
            var style = f.Style() with { Quality = q };
            int middle = 4 * (16 * 64 + 32);
            var selected = GlassAtlas.Render(style,64,32,Surface.Selected);
            var inactive = GlassAtlas.Render(style,64,32,Surface.Inactive);
            int y(byte[] p) => (p[middle]*21 + p[middle+1]*72 + p[middle+2]*7)/100;
            Check(y(selected) > y(inactive) + 28, "Selected brighter than hovered inactive " + f.Theme);
            int underline = 4 * (30 * 64 + 32);
            Check(selected[underline] > 210 && inactive[underline] < 140, "High contrast underline " + f.Theme);
        }
    }
}
