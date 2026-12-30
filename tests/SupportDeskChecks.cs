using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    private static void DeskAndSlotLabels()
    {
        int first = checks;
        AtkTextureResource texture = default;
        AtkUldAsset stock = default;
        stock.AtkTexture.TextureType = TextureType.Resource;
        stock.AtkTexture.Resource = &texture;
        AtkUldPart part = new() { UldAsset = &stock, Width = 32, Height = 32 };
        AtkUldPartsList source = new() { PartCount = 1, Parts = &part };
        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i = 0; i < (int)Surface.Count; i++) plates[i] = new() { List = source, Slice = 10 };
        var frame = new NativeDraw();
        AtkResNode root = new() { Type = NodeType.Res, NodeFlags = NodeFlags.Visible };
        AtkUnitBase unit = default;
        unit.RootNode = &root;
        AtkResNode** nodes = stackalloc AtkResNode*[16];
        var glyph = OuterImage(&source,8,12,12);
        var originalGlyph = glyph;
        texture.TexPathHash = IconArt.PathHash("ui/uld/tooltip_hr1.tex");
        foreach (var (slot,width) in new (string,int)[] {
            ("Main Hand",96), ("Off Hand",81), ("Head",52), ("Body",50), ("Hands",61),
            ("Legs",45), ("Feet",42), ("Ears",41), ("Neck",52), ("Wrists",58),
            ("Right Ring",84), ("Left Ring",78), ("Soul Crystal",104)
        })
        foreach (var scale in new[]{.75f,1f,1.5f,2f})
        {
            root.Width = (ushort)Math.Round(width * scale);
            root.Height = (ushort)Math.Round(23 * scale);
            var plate = Grid(&source,2,root.Width,root.Height);
            var original = plate;
            nodes[0] = (AtkResNode*)&plate;
            nodes[1] = (AtkResNode*)&glyph;
            Manager(&unit.UldManager,nodes,2);
            frame.Begin(&unit,Group("Tooltip"),Style with { Opacity=.35f },plates,1,"Tooltip");
            Check(plate.PartsList == &plates[(int)Surface.Tooltip].List && frame.PopupFrames == 1 &&
                Same(&glyph,&originalGlyph) && nodes[0]->Width == root.Width && nodes[0]->Height == root.Height,
                "Independent small label and untouched icon " + slot);
            frame.Restore();
            Check(Same(&plate,&original) && !frame.Detached,"Exact slot restoration " + slot);
        }

        root.Width = 40;
        root.Height = 22;
        var shortFace = Grid(&source,2,40,22);
        var before = shortFace;
        AtkComponentNode owner = default, child = default, container = default;
        AtkComponentBase wrapper = default;
        AtkUldComponentInfo kind = new() { ComponentType = ComponentType.Base };
        nodes[0] = (AtkResNode*)&owner;
        nodes[1] = (AtkResNode*)&shortFace;
        Component(&owner,&wrapper,&kind,nodes+1,1,1);
        Manager(&unit.UldManager,nodes,1);
        frame.Begin(&unit,Group("ToolTip"),Style,plates,2,"ToolTip");
        Check(shortFace.PartsList == &plates[(int)Surface.Tooltip].List,"Nested narrow label");
        frame.Restore();
        Check(Same(&shortFace,&before),"Nested narrow label rollback");
        Manager(&unit.UldManager,nodes+1,1);
        foreach (string name in new[]{"ItemDetail","ItemDetailCompare","ActionDetail","ContextMenu"})
        {
            frame.Begin(&unit,Group(name),Style,plates,3,name);
            Check(Same(&shortFace,&before),"Slot exception never extends to " + name);
            frame.Restore();
        }
        texture.IconId = 955;
        frame.Begin(&unit,Group("Tooltip"),Style,plates,3,"Tooltip");
        Check(Same(&shortFace,&before),"No borrowed slot artwork");
        frame.Restore();
        texture.IconId = 0;

        root.Width = 480;
        root.Height = 440;
        texture.TexPathHash = IconArt.PathHash("ui/uld/listitema.tex");
        var strip = Grid(&source,3,454,13);
        var item = Grid(&source,4,450,19);
        var oldStrip = strip;
        var oldItem = item;
        AtkComponentList rows = default;
        AtkComponentListItemRenderer row = new() { ListItemIndex = 3 };
        kind.ComponentType = ComponentType.List;
        AtkUldComponentInfo sub = new() { ComponentType = ComponentType.ListItemRenderer };
        nodes[0] = (AtkResNode*)&owner;
        nodes[1] = (AtkResNode*)&strip;
        nodes[2] = (AtkResNode*)&child;
        nodes[3] = (AtkResNode*)&item;
        nodes[4] = (AtkResNode*)&glyph;
        Component(&child,(AtkComponentBase*)&row,&sub,nodes+3,2,12);
        Component(&owner,(AtkComponentBase*)&rows,&kind,nodes+2,1,11);
        Manager(&unit.UldManager,nodes,2);
        foreach (string name in new[]{"SupportDesk","SupportDeskEdit","SupportDeskList","SupportDeskView"})
        {
            Check(Group(name).Id=="configuration" && !Coverage.WatchOnly.Contains(name),"Support Desk opt-in route "+name);
            OuterButton(&source,plates,name,true);
            foreach (var (selected,hovered,expected) in new[]{
                (3,3,Surface.Selected), (-1,3,Surface.Button), (-1,-1,Surface.Row) })
            {
                rows.SelectedItemIndex=selected;
                rows.HoveredItemIndex=hovered;
                frame.Begin(&unit,Group(name),Style,plates,5,name);
                Check(strip.PartsList == &plates[(int)Surface.Row].List && item.PartsList == &plates[(int)expected].List &&
                    Same(&glyph,&originalGlyph),"Support header and row states "+name);
                frame.Restore();
                Check(Same(&strip,&oldStrip) && Same(&item,&oldItem) && rows.SelectedItemIndex==selected &&
                    rows.HoveredItemIndex==hovered && !frame.Detached,"Support row rollback "+name);
            }
            frame.Begin(&unit,Group(name),Style with { Panels=false },plates,6,name);
            Check(Same(&strip,&oldStrip) && Same(&item,&oldItem),"Support panel opt-out "+name);
            frame.Restore();
        }

        AtkComponentRadioButton tab = default;
        AtkComponentCheckBox header = default;
        var tabFace = Grid(&source,6,114,18);
        var oldTab = tabFace;
        kind.ComponentType = ComponentType.RadioButton;
        sub.ComponentType = ComponentType.CheckBox;
        nodes[0]=(AtkResNode*)&owner;
        nodes[1]=(AtkResNode*)&child;
        nodes[2]=(AtkResNode*)&tabFace;
        nodes[3]=(AtkResNode*)&strip;
        nodes[4]=(AtkResNode*)&glyph;
        Component(&owner,(AtkComponentBase*)&tab,&kind,nodes+2,1,15);
        Component(&child,(AtkComponentBase*)&header,&sub,nodes+3,2,16);
        ((AtkComponentButton*)&tab)->ButtonBGNode=nodes[2];
        ((AtkComponentButton*)&header)->ButtonBGNode=nodes[3];
        Manager(&unit.UldManager,nodes,2);
        foreach (var caption in new[]{"Information","News","Contact Us","History"})
        foreach (bool active in new[]{false,true})
        {
            uint flag = active ? 1u << 18 : 0;
            ((AtkComponentButton*)&tab)->Flags=flag;
            ((AtkComponentButton*)&header)->Flags=flag;
            frame.Begin(&unit,Group("SupportDesk"),Style,plates,10,"SupportDesk");
            Check(tabFace.PartsList == &plates[(int)(active ? Surface.Selected : Surface.Inactive)].List &&
                strip.PartsList == &plates[(int)(active ? Surface.Selected : Surface.Row)].List &&
                Same(&glyph,&originalGlyph),"Support Desk tab and expandable body "+caption);
            frame.Restore();
            Check(Same(&tabFace,&oldTab) && Same(&strip,&oldStrip) &&
                ((AtkComponentButton*)&tab)->Flags==flag && ((AtkComponentButton*)&header)->Flags==flag,
                "Preserve selection and expansion "+caption);
        }

        // Reply editors may wrap search and scrolling controls in a group box.
        AtkComponentScrollBar bar = default;
        AtkComponentButton thumb = default;
        AtkComponentTextInput input = default;
        AtkComponentNode inputOwner = default;
        AtkUldComponentInfo box = new() { ComponentType = ComponentType.Base };
        AtkUldComponentInfo editor = new() { ComponentType = ComponentType.TextInput };
        kind.ComponentType = ComponentType.ScrollBar;
        sub.ComponentType = ComponentType.Button;
        var handle = Grid(&source,8,7,45);
        var field = Grid(&source,9,322,20);
        var oldHandle=handle;
        var oldField=field;
        nodes[0]=(AtkResNode*)&container;
        nodes[1]=(AtkResNode*)&owner;
        nodes[2]=(AtkResNode*)&inputOwner;
        nodes[3]=(AtkResNode*)&child;
        nodes[4]=(AtkResNode*)&handle;
        nodes[5]=(AtkResNode*)&field;
        thumb.ButtonBGNode=nodes[4];
        bar.ThumbNode=&child;
        bar.ThumbButton=&thumb;
        Component(&child,(AtkComponentBase*)&thumb,&sub,nodes+4,1,13);
        Component(&owner,(AtkComponentBase*)&bar,&kind,nodes+3,1,12);
        Component(&inputOwner,(AtkComponentBase*)&input,&editor,nodes+5,1,14);
        Component(&container,&wrapper,&box,nodes+1,2,11);
        Manager(&unit.UldManager,nodes,1);
        frame.Begin(&unit,Group("SupportDeskEdit"),Style,plates,14,"SupportDeskEdit");
        Check(field.PartsList == &plates[(int)Surface.Inactive].List &&
            handle.PartsList == &plates[(int)Surface.Selected].List,"Nested search and scroll controls");
        frame.Restore();
        Check(Same(&field,&oldField) && Same(&handle,&oldHandle),"Nested search and scroll rollback");
        frame.Begin(&unit,Group("SupportDeskEdit"),Style with { Panels=false,Rails=false },plates,16,"SupportDeskEdit");
        Check(Same(&field,&oldField) && Same(&handle,&oldHandle),"Nested search and scroll opt-out");
        frame.Restore();
        Console.WriteLine($"Prism Support Desk and compact labels · {checks-first} synthetic checks");
    }
}
