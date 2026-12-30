using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    private static void ChatArtworkChecks()
    {
        int first = checks;
        var sheet = IconArt.Render(Style);
        var src = new byte[32*32*4];
        var tile = new byte[src.Length];
        Check(IconArt.LiveCount <= 256, "Dedicated chat slots fit the work queue");
        for (int id=0;id<IconArt.Drawn;id++)
        {
            IconArt.CopyCell(sheet,id,src);
            IconArt.CopyLiveCell(sheet,id,tile);
            Check(src.AsSpan().SequenceEqual(tile),"Unchanged shared artwork outside chat");
        }

        int close = IconArt.Command(26);
        foreach (int source in new[]{ IconArt.Plus,IconArt.Minus,IconArt.Cog,69,78,close })
        foreach (int width in new[]{18,24,28,32,40})
        {
            var slot = IconArt.ChatCell(source,width);
            Check(slot>=IconArt.Count && slot<IconArt.LiveCount, "Isolated chat glyph");
            IconArt.CopyLiveCell(sheet,slot,tile);
            int[] lit = Enumerable.Range(0,1024).Where(i=>tile[i*4+3]>0).ToArray();
            int a = lit.Min(i=>i%32), b = lit.Max(i=>i%32);
            int top = lit.Min(i=>i/32), bottom = lit.Max(i=>i/32);
            Check(a+b==31 && top+bottom==31 && top==a && a==(width<=24 ? 2 : width==28 ? 4 : width==32 ? 6 : 8),
                "Symmetric transparent gutters on all chat signs");
            foreach (float scale in new[]{.75f,1f,1.25f,1.5f,2f})
                Check(MathF.Ceiling((b-a+1)/32f * width*scale) < MathF.Round(24*scale),
                    "Separate chat faces at scaled tab-bar centres");
        }
        foreach (var face in new[]{Surface.ChatButton,Surface.ChatButtonShine})
        {
            var plate=GlassAtlas.Render(Style,32,32,face);
            var body=Enumerable.Range(0,1024).Where(i=>plate[i*4+3]>0).ToArray();
            Check(body.Min(i=>i%32)==5 && body.Max(i=>i%32)==26 &&
                body.Min(i=>i/32)==5 && body.Max(i=>i/32)==26,"Chat backplates stay inset on hover");
        }

        // Typed gear, plus, pin, novice network and close controls. Keep nodes
        // on the stack so exact rollback also covers native event wiring.
        AtkTextureResource texture = new(){ TexPathHash = IconArt.PathHash("ui/uld/CircleButtons.tex") };
        AtkUldAsset asset=default;
        asset.AtkTexture.TextureType=TextureType.Resource;
        asset.AtkTexture.Resource=&texture;
        AtkUldPart crop = new(){ UldAsset=&asset };
        AtkUldPartsList list = new(){ Parts=&crop, PartCount=1 };
        var plates=stackalloc NativeAtlas.Plate[(int)Surface.Count];
        var icons=stackalloc NativeAtlas.Plate[IconArt.LiveCount];
        for (int i=0;i<(int)Surface.Count;i++) plates[i]=new(){ List=list,Slice=9 };
        for (int i=0;i<IconArt.LiveCount;i++) icons[i]=new(){ List=list };
        var draw=new NativeDraw();
        var style=Style with { Groups=["chat"] };
        var group=Group("ChatLog");
        AddonChatLog chat=default;
        var log=(AtkUnitBase*)&chat;
        AtkResNode root=new(){ Type=NodeType.Res, NodeFlags=NodeFlags.Visible, Width=640,Height=260 };
        log->RootNode=&root;
        log->Flags1A1=1;
        "ChatLog\0"u8.CopyTo(log->Name);
        AtkComponentNode owner=default;
        AtkComponentButton button=default;
        AtkUldComponentInfo type=new(){ComponentType=ComponentType.Button};
        var icon=OuterImage(&list,11,28,28);
        var grid=Grid(&list,12,28,28);
        AtkResNode** nodes=stackalloc AtkResNode*[3];
        nodes[0]=(AtkResNode*)&owner;
        nodes[1]=(AtkResNode*)&grid;
        nodes[2]=(AtkResNode*)&icon;
        Component(&owner,(AtkComponentBase*)&button,&type,nodes+1,2,10);
        Manager(&log->UldManager,nodes,1);
        var oldIcon=icon;
        var oldGrid=grid;
        foreach (var (source,x,y,width) in new[]{ (IconArt.Cog,0,0,28),(IconArt.Plus,56,28,28),(69,72,136,24),
            (78,48,112,24),(close,168,56,28),(close,96,136,24) })
        foreach (int density in new[]{1,2})
        foreach (int state in new[]{0,1,2})
        {
            crop.Width=crop.Height=(ushort)(width*density);
            crop.U=(ushort)(x*density);
            crop.V=(ushort)(y*density);
            chat.SettingsComponentNode=source==IconArt.Cog ? &owner : null;
            chat.AddTabComponentNode=source==IconArt.Plus ? &owner : null;
            button.ButtonBGNode=source==close ? nodes[2] : nodes[1];
            button.Flags=state==2 ? 1u<<18 : 0;
            log->CursorTarget=state==1 ? nodes[0] : null;
            log->FocusNode=state==2 ? nodes[0] : null;
            int slot=IconArt.ChatCell(source,28);
            var originalButton=button;
            var originalOwner=owner;
            draw.Begin(log,group,style,plates,20,"ChatLog",icons);
            Check(icon.PartsList==&icons[slot].List && draw.SymbolsDrawn==1 &&
                Same(&owner,&originalOwner) && Same(&button,&originalButton) && nodes[2]->Width==28 && nodes[2]->Height==28,
                "Chat artwork uses its own cell without moving native targets");
            if(source!=close)
                Check(grid.PartsList==&plates[(int)(state==0 ? Surface.ChatButton : Surface.ChatButtonShine)].List,
                    "Compact backing follows focus");
            draw.Restore();
            Check(draw.Conflicts==0 && !draw.Detached && Same(&icon,&oldIcon) && Same(&grid,&oldGrid),
                "Chat timeline and native parts restored");
        }
        var closeCell=IconArt.ChatCell(close,28);
        icons[closeCell]=default;
        draw.Begin(log,group,style,plates,30,"ChatLog",icons);
        var queue=draw.RequestedIcons;
        Check(queue.Take()==closeCell && queue.Empty && Same(&icon,&oldIcon),
            "A cold atlas never falls back to a full-size themed close icon");
        draw.Restore();
        // An unrelated help button has a square backing of exactly the same size.
        crop.Width=crop.Height=28;
        crop.U=84;
        crop.V=0;
        log->FocusNode=null;
        button.ButtonBGNode=nodes[1];
        draw.Begin(log,group,style,plates,40,"ChatLog",icons);
        Check(grid.PartsList==&plates[(int)Surface.Button].List && icon.PartsList==&icons[68].List,
            "A non-toolbar control keeps its original backing and glyph size");
        draw.Restore();
        Console.WriteLine($"Prism chat artwork and interaction checks · {checks-first} passed");
    }
}
