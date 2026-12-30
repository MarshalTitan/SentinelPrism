using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    internal static void NoticeControls()
    {
        ChatArtworkChecks();
        int first = checks;
        AtkTextureResource source = default;
        AtkUldAsset stock = default;
        stock.AtkTexture.TextureType = TextureType.Resource;
        stock.AtkTexture.Resource = &source;
        AtkUldPart part = new() { UldAsset = &stock, Width = 32, Height = 32 };
        AtkUldPartsList list = new() { Parts = &part, PartCount = 1 };
        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i = 0; i < (int)Surface.Count; i++) plates[i] = new() { List = list, Slice = 8 };

        var frame = new NativeDraw();
        var root = new AtkResNode { Type = NodeType.Res, Width = 320, Height = 280, NodeFlags = NodeFlags.Visible };
        AtkUnitBase unit = default;
        unit.RootNode = &root;
        AtkResNode** nodes = stackalloc AtkResNode*[16];
        AtkComponentNode owner = default, child = default;
        AtkUldComponentInfo kind = new() { ComponentType = ComponentType.DropDownList };
        AtkUldComponentInfo fieldType = new() { ComponentType = ComponentType.CheckBox };
        AtkComponentCheckBox field = default;
        AtkComponentDropDownList drop = new() { Checkbox = &field };
        var button = Grid(&list, 3, 212, 22);
        var arrow = OuterImage(&list, 4, 10, 10);
        var medal = OuterImage(&list, 5, 20, 20);
        var oldButton = button;
        var oldArrow = arrow;
        var oldMedal = medal;
        nodes[0] = (AtkResNode*)&owner;
        nodes[1] = (AtkResNode*)&medal;
        nodes[2] = (AtkResNode*)&child;
        nodes[3] = (AtkResNode*)&button;
        nodes[4] = (AtkResNode*)&arrow;
        Component(&child, (AtkComponentBase*)&field, &fieldType, nodes+3, 2, 2);
        Component(&owner, (AtkComponentBase*)&drop, &kind, nodes+2, 1, 1);
        ((AtkComponentButton*)&field)->ButtonBGNode = nodes[3];
        Manager(&unit.UldManager, nodes, 2);
        source.TexPathHash = IconArt.PathHash("ui/uld/DropDownA_hr1.tex");
        foreach (bool isOpen in new[] { false, true })
        {
            drop.IsOpen = isOpen;
            frame.Begin(&unit,Group("RecommendList"),Style,plates,10,"RecommendList");
            Check(button.PartsList==&plates[(int)(isOpen ? Surface.Selected : Surface.Button)].List &&
                nodes[4]->AddBlue > 0 && arrow.PartsList == &list && drop.IsOpen == isOpen,
                "Recommendations field and native arrow");
            Check(Same(&medal,&oldMedal),"Never style untyped image");
            frame.Restore();
            Check(!frame.Detached && Same(&arrow,&oldArrow) && Same(&button,&oldButton),"Restore arrow and field");
        }

        AtkComponentList rows = new() { SelectedItemIndex = 3 };
        AtkComponentListItemRenderer row = new() { ListItemIndex = 3 };
        kind.ComponentType = ComponentType.List;
        fieldType.ComponentType = ComponentType.ListItemRenderer;
        nodes[4] = (AtkResNode*)&medal;
        source.TexPathHash = IconArt.PathHash("ui/uld/listitema.tex");
        Component(&child,(AtkComponentBase*)&row,&fieldType,nodes+3,2,2);
        Component(&owner,(AtkComponentBase*)&rows,&kind,nodes+2,1,1);
        Manager(&unit.UldManager, nodes, 1);
        foreach (int selected in new[] { 3, -1 })
        {
            rows.SelectedItemIndex = selected;
            frame.Begin(&unit,Group("AchievementInfo"),Style,plates,20,"AchievementInfo");
            Check(button.PartsList==&plates[(int)(selected==3 ? Surface.Selected : Surface.Row)].List &&
                Same(&medal,&oldMedal),"Achievement selection leaves medal artwork intact");
            frame.Restore();
            Check(Same(&button,&oldButton) && row.ListItemIndex==3 && rows.SelectedItemIndex==selected,"Recycled row rollback");
        }

        var square = Grid(&list, 8, 16, 16);
        var oldSquare = square;
        nodes[2] = (AtkResNode*)&square;
        kind.ComponentType = ComponentType.CheckBox;
        Component(&owner,(AtkComponentBase*)&field,&kind,nodes+2,1,1);
        ((AtkComponentButton*)&field)->ButtonBGNode = nodes[2];
        ((AtkComponentButton*)&field)->Flags = 1u << 18;
        source.TexPathHash = IconArt.PathHash("ui/uld/CheckBoxA.tex");
        frame.Begin(&unit,Group("AchievementInfo"),Style,plates,30,"AchievementInfo");
        Check(square.PartsList==&plates[(int)Surface.Selected].List && ((AtkComponentButton*)&field)->IsChecked,
            "Selected notification checkbox keeps native state");
        frame.Restore();
        Check(Same(&square,&oldSquare),"Checkbox rollback");

        AtkComponentButton thumb = default, track = default;
        AtkComponentNode rail = default;
        AtkComponentScrollBar bar = new() { ThumbNode=&child, TrackNode=&rail, ThumbButton=&thumb, TrackButton=&track };
        var handle = Grid(&list,11,6,24);
        var trough = Grid(&list,12,6,104);
        var oldHandle = handle;
        var oldTrough = trough;
        source.TexPathHash = IconArt.PathHash("ui/uld/ScrollBarA.tex");
        nodes[1] = (AtkResNode*)&child;
        nodes[2] = (AtkResNode*)&rail;
        nodes[3] = (AtkResNode*)&handle;
        nodes[4] = (AtkResNode*)&trough;
        thumb.ButtonBGNode = nodes[3];
        track.ButtonBGNode = nodes[4];
        kind.ComponentType = ComponentType.ScrollBar;
        fieldType.ComponentType = ComponentType.Button;
        Component(&child,(AtkComponentBase*)&thumb,&fieldType,nodes+3,1,11);
        Component(&rail,(AtkComponentBase*)&track,&fieldType,nodes+4,1,12);
        Component(&owner,(AtkComponentBase*)&bar,&kind,nodes+1,2,1);
        frame.Begin(&unit,Group("AchievementInfo"),Style,plates,40,"AchievementInfo");
        Check(handle.PartsList==&plates[(int)Surface.Selected].List && trough.PartsList==&plates[(int)Surface.Panel].List,
            "Thumb and track use different faces");
        frame.Restore();
        Check(Same(&handle,&oldHandle) && Same(&trough,&oldTrough),"Rail rollback");

        AddonChatLog chat = default;
        var log = (AtkUnitBase*)&chat;
        log->RootNode = &root;
        log->Flags1A1 = 1;
        "ChatLog\0"u8.CopyTo(log->Name);
        var end = OuterImage(&list, 12, 7, 24);
        var plus = OuterImage(&list, 13, 18, 18);
        var oldEnd = end;
        var oldPlus = plus;
        AtkComponentButton add = default;
        nodes[0] = (AtkResNode*)&end;
        nodes[1] = (AtkResNode*)&child;
        nodes[2] = (AtkResNode*)&square;
        nodes[3] = (AtkResNode*)&plus;
        add.ButtonBGNode = nodes[2];
        Component(&child,(AtkComponentBase*)&add,&fieldType,nodes+2,2,14);
        chat.TabBarEndImageNode = &end;
        chat.AddTabComponentNode = &child;
        Manager(&log->UldManager,nodes,2);
        source.TexPathHash = IconArt.PathHash("ui/uld/chatlog_hr1.tex");
        var group = Group("ChatLog");
        var style = Style with { Groups=["chat"], Opacity=.8f };
        var icons = stackalloc NativeAtlas.Plate[IconArt.LiveCount];
        new Span<NativeAtlas.Plate>(icons, IconArt.LiveCount).Clear();
        int compactPlus = IconArt.ChatCell(IconArt.Plus,18);
        icons[compactPlus] = new() { List=list };
        frame.Begin(log,group,Style,plates,41,"ChatLog",icons);
        Check(frame.Count==0 && Same(&end,&oldEnd) && Same(&plus,&oldPlus),"Unselected chat group stays native");
        frame.Restore();
        for (int i=0;i<4;++i)
        {
            root.Width=(ushort)(300 + i * 60);
            log->CursorTarget = i==1 ? nodes[1] : null;
            frame.Begin(log,group,style,plates,60 + i * 100,"ChatLog",icons);
            Check(end.PartsList==&plates[(int)Surface.Inactive].List && plus.PartsList==&icons[compactPlus].List &&
                square.PartsList!=&list && nodes[3]->Width==18 && nodes[3]->Height==18, "Typed chat toolbar at resized width");
            frame.Restore();
            Check(!frame.Detached && Same(&plus,&oldPlus) && Same(&end,&oldEnd) && Same(&square,&oldSquare),
                "Reopen chat after focus and width changes");
        }
        for(int i=0;i<128;i++){frame.Begin(log,group,style,plates,i,"ChatLog",icons);frame.Restore();}
        var before=GC.GetAllocatedBytesForCurrentThread();
        var start=System.Diagnostics.Stopwatch.GetTimestamp();
        for(int i=0;i<10000;i++){frame.Begin(log,group,style,plates,i,"ChatLog",icons);frame.Restore();}
        var elapsed=System.Diagnostics.Stopwatch.GetElapsedTime(start);
        long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
        Console.WriteLine($"Synthetic toolbar 10,000 draws and restores in {elapsed.TotalMilliseconds:N2} ms, {bytes} managed bytes on test thread");
        Console.WriteLine($"Notice and toolbar checks {checks-first} passed");
    }
}
