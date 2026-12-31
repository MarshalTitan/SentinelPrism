using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;

internal static unsafe partial class SurfaceFixChecks
{
    internal static void CommandPaths()
    {
        int start = checks;
        AtkTextureResource res = new() { IconId = uint.MaxValue };
        AtkUldAsset asset = default;
        asset.AtkTexture.TextureType = TextureType.Resource;
        asset.AtkTexture.Resource = &res;
        AtkUldPart part = new() { UldAsset=&asset, Width=40, Height=40 };
        AtkUldPartsList list = new() { Parts=&part, PartCount=1 };
        var symbol = OuterImage(&list, 75, 32, 32);
        var rim = OuterImage(&list, 76, 32, 32);
        var before = symbol;
        var beforeRim = rim;
        var icons = stackalloc NativeAtlas.Plate[IconArt.Count];
        new Span<NativeAtlas.Plate>(icons, IconArt.Count).Clear();

        AtkUnitBase unit = default;
        AtkResNode root = new() { Type=NodeType.Res, Width=770, Height=408, NodeFlags=NodeFlags.Visible };
        unit.RootNode = &root;
        AtkResNode unused = new() { Type=NodeType.Res, Width=30, Height=30, NodeFlags=NodeFlags.Visible };
        AtkComponentList rows = default;
        AtkComponentListItemRenderer row = default;
        AtkComponentDragDrop drag = default;
        AtkComponentIcon icon = default;
        AtkComponentNode listOwner=default,rowOwner=default,dragOwner=default,iconOwner=default;
        AtkUldComponentInfo listType = new() { ComponentType=ComponentType.List },
            rowType = new() { ComponentType=ComponentType.ListItemRenderer },
            dragType = new() { ComponentType=ComponentType.DragDrop },
            iconType = new() { ComponentType=ComponentType.Icon };
        AtkResNode** nodes = stackalloc AtkResNode*[8];
        nodes[0]=(AtkResNode*)&listOwner;
        nodes[1]=nodes[2]=nodes[3]=&unused;
        nodes[4]=(AtkResNode*)&rim;
        nodes[5]=(AtkResNode*)&symbol;
        Component(&iconOwner,(AtkComponentBase*)&icon,&iconType,nodes+4,2,110);
        Component(&dragOwner,(AtkComponentBase*)&drag,&dragType,nodes+3,1,111);
        Component(&rowOwner,(AtkComponentBase*)&row,&rowType,nodes+2,1,112);
        Component(&listOwner,(AtkComponentBase*)&rows,&listType,nodes+1,1,113);
        Manager(&unit.UldManager,nodes,1);
        rows.ListLength=rows.AllocatedItemRendererListLength=1;
        rows.SelectedItemIndex=-1;
        AtkComponentList.ListItem slot = new(){ AtkComponentListItemRenderer=&row };
        rows.ItemRendererList=&slot;
        row.DragDropComponent=&drag;
        drag.AtkComponentIcon=&icon;
        icon.IconImage=&symbol;
        icon.FrameIcon=&rim;
        var draw = new NativeDraw();
        var menu = Group("ActionMenu");
        var minimal = Style with { Panels=false, Buttons=false, Tabs=false, JobIcons=false };
        foreach (uint id in new uint[]{4, 16, 90, 96})
        {
            icon.IconId=id;
            int cell = IconArt.Command(id);
            Check(cell >= 0, "Known Main Commands icon");
            draw.Begin(&unit, menu, minimal, null, 1, "ActionMenu", icons);
            var queued = draw.RequestedIcons;
            Check(draw.Count==0 && queued.Take()==cell && queued.Empty, "Deeply nested command requests one upload");
            draw.Restore();
            icons[cell].List=list;
            draw.Begin(&unit, menu, minimal, null, 2, "ActionMenu", icons);
            Check(draw.Count==1 && draw.SymbolsDrawn==1 && symbol.PartsList==&icons[cell].List &&
                Same(&rim,&beforeRim) && icon.IconImage==&symbol && drag.AtkComponentIcon==&icon, "Only foreground command borrows artwork");
            draw.Restore();
            Check(!draw.Detached && draw.Conflicts==0 && Same(&symbol,&before), "Deep command exact restoration");
        }
        icon.IconId=4;
        foreach (var opts in new[]{ minimal with { Icons=false }, minimal with { PackOnly=true }, minimal with { Enabled=false } })
        {
            draw.Begin(&unit,menu,opts,null,3,"ActionMenu",icons);
            Check(draw.Count==0 && Same(&symbol,&before) && draw.RequestedIcons.Empty,"Disable command lookups");
            draw.Restore();
        }
        res.IconId=12345;
        draw.Begin(&unit,menu,minimal,null,4,"ActionMenu",icons);
        Check(draw.Count==0 && draw.RequestedIcons.Empty && Same(&symbol,&before), "Combat icon wins over stale component");
        draw.Restore();
        res.IconId=uint.MaxValue;
        nodes[1]=(AtkResNode*)&rowOwner;
        nodes[2]=(AtkResNode*)&dragOwner;
        nodes[3]=(AtkResNode*)&iconOwner;
        foreach (string id in new[]{"_MainCommand","_MainCross","SystemMenu","ActionMenu"})
        {
            draw.Begin(&unit,Group(id),minimal,null,5,id,icons);
            Check(draw.Count==1 && draw.SymbolsDrawn==1 && Same(&rim,&beforeRim), "Duplicate routes are idempotent " + id);
            draw.Restore();
            Check(Same(&symbol,&before) && !draw.Detached,"Stable slots " + id);
        }
        nodes[1]=nodes[2]=nodes[3]=&unused;
        draw.Begin(&unit,menu,minimal,null,6,"ActionMenu",icons);
        var replacement = before;
        var borrowed = symbol;
        icon.IconImage=&replacement;
        draw.Restore();
        Check(draw.Detached && draw.Conflicts==1 && Same(&replacement,&before) && Same(&symbol,&borrowed),
            "A recycled icon with the same node ID leaves both foregrounds untouched");
        icon.IconImage=&symbol;
        symbol=before;
        draw.Begin(&unit,menu,minimal,null,7,"ActionMenu",icons);
        var dragManager=&((AtkComponentBase*)&drag)->UldManager;
        dragManager->BaseType=AtkUldManagerBaseType.Widget;
        draw.Restore();
        Check(draw.Detached && draw.Conflicts==1 && Same(&symbol,&borrowed),
            "Do not follow typed icon links through a rebuilt component manager");
        dragManager->BaseType=AtkUldManagerBaseType.Component;
        symbol=before;
        draw.Begin(&unit,menu,minimal,null,8,"ActionMenu",icons);
        slot.AtkComponentListItemRenderer=null;
        draw.Restore();
        Check(draw.Detached && draw.Conflicts==1, "Missing list slot never followed");
        symbol=before;
        Console.WriteLine($"Prism nested command checks: {checks-start} passed");
        ClassIconPaths();
    }

    private static void ClassIconPaths()
    {
        int start=checks;
        var style=Style with { Groups=["character"] };
        var warm=NativeAtlas.ClassWarmup(style);
        for (int id=1; id<=42; ++id) Check(warm.Take()==id,"Warm class icon " + id);
        Check(warm.Take()==IconArt.Beastmaster && warm.Empty,"Only known jobs are queued");
        foreach (var off in new[]{style with {Icons=false},style with {JobIcons=false},style with {Groups=["menus"]}})
            Check(NativeAtlas.ClassWarmup(off).Empty,"Warmup respects opt-outs");

        AddonCharacterClass page=default;
        var unit=(AtkUnitBase*)&page;
        "CharacterClass\0"u8.CopyTo(unit->Name);
        unit->Flags1A1=1;
        AtkResNode root=new(){Type=NodeType.Res, NodeFlags=NodeFlags.Visible, Width=300, Height=420};
        unit->RootNode=&root;
        AtkResNode** nodes=stackalloc AtkResNode*[36];
        nodes[34]=&root;
        Manager(&unit->UldManager,nodes+34,1);
        var draw=new NativeDraw();
        var group=Group("CharacterClass");
        var slots=page.ClassComponents;
        int[] jobs=[19,20,21,22,23,24,25,27,28,30,31,32,33,34,35,36,37,38,39,40,41,42,43,
            8,9,10,11,12,13,14,15,16,17,18];
        Check(slots.Length==jobs.Length,"Reviewed CharacterClass row count");
        var cms=stackalloc AtkComponentButton[jobs.Length];
        var owners=stackalloc AtkComponentNode[jobs.Length];
        var art=stackalloc AtkImageNode[jobs.Length];
        var before=stackalloc AtkImageNode[jobs.Length];
        var src=stackalloc AtkTextureResource[jobs.Length];
        var stock=stackalloc NativeAtlas.Plate[jobs.Length];
        var icons=stackalloc NativeAtlas.Plate[IconArt.Count];
        new Span<NativeAtlas.Plate>(icons,IconArt.Count).Clear();
        AtkUldComponentInfo crafter=new(){ComponentType=ComponentType.Button};
        AtkUldComponentInfo other=new(){ComponentType=ComponentType.Base};
        for(int i=0;i<jobs.Length;i++)
        {
            src[i]=new AtkTextureResource { IconId=(uint)(62100+jobs[i]) };
            if(i==33) src[i]=new AtkTextureResource { TexPathHash=IconArt.PathHash("ui/icon/062000/062512_hr1.tex") };
            stock[i]=default;
            stock[i].Asset.AtkTexture.TextureType=TextureType.Resource;
            stock[i].Asset.AtkTexture.Resource=src+i;
            stock[i].Part=new AtkUldPart { UldAsset=&stock[i].Asset, Width=40, Height=40 };
            stock[i].List=new AtkUldPartsList { Parts=&stock[i].Part, PartCount=1 };
            art[i]=before[i]=OuterImage(&stock[i].List,4,20,20);
            nodes[i]=(AtkResNode*)(art+i);
            cms[i]=default;
            owners[i]=default;
            var cm=(AtkComponentBase*)(cms+i);
            Component(owners+i,cm,jobs[i] is >=8 and <=15 ? &crafter : &other,nodes+i,1,(uint)(10+i));
            slots[i]=cm;
        }
        for(int side=0;side<2;side++)
        {
            page.TabIndex=side;
            for(int i=0;i<jobs.Length;i++) ((AtkResNode*)(owners+i))->NodeFlags=
                (side==1)==(i>=23) ? NodeFlags.Visible : default;
            draw.Begin(unit,group,style,null,1,"CharacterClass",icons);
            var requests=draw.RequestedIcons;
            int loaded=0;
            while(!requests.Empty)
            {
                var cell=requests.Take();
                icons[cell].List=stock[0].List;
                ++loaded;
            }
            Check(loaded==(side==0 ? 23 : 11) && draw.SymbolsDrawn==0,"Request the full visible job page");
            draw.Restore();
            draw.Begin(unit,group,style,null,2,"CharacterClass",icons);
            Check(draw.SymbolsDrawn==loaded && draw.RequestedIcons.Empty,"Draw every visible class slot");
            for(int i=0;i<jobs.Length;i++)
            {
                int cell=jobs[i]==43 ? IconArt.Beastmaster : jobs[i];
                Check((side==1)==(i>=23) ? art[i].PartsList==&icons[cell].List : Same(art+i,before+i),
                    "Correct art and untouched inactive page");
            }
            draw.Restore();
            for(int i=0;i<jobs.Length;i++) Check(Same(art+i,before+i),"Restore class image");
            Check(!draw.Detached && draw.Conflicts==0,"Restore via live class owner");
        }
        foreach(var off in new[]{style with {Icons=false},style with {JobIcons=false},style with {PackOnly=true}})
        {
            draw.Begin(unit,group,off,null,3,"CharacterClass",icons);
            Check(draw.Count==0 && draw.RequestedIcons.Empty,"No row substitution with disabled icons");
            draw.Restore();
        }
        // An image anchored under a layout container can have the same local
        // coordinates as the switch. Neither its row nor its art belongs to it.
        var strip=Grid(&stock[0].List,12,292,22);
        nodes[34]=(AtkResNode*)&strip;
        nodes[35]=nodes[33];
        slots[33]=default;
        Manager(&unit->UldManager,nodes+34,2);
        draw.Begin(unit,group,style,null,4,"CharacterClass",icons);
        Check(draw.SymbolsDrawn==11 && art[33].PartsList==&icons[18].List,"Selector bounds never hide a verified job");
        draw.Restore();
        Check(Same(art+33,before+33) && !draw.Detached,"Restore independently of selector");
        Manager(&unit->UldManager,nodes+34,1);
        slots[33]=(AtkComponentBase*)(cms+33);
        src[23].IconId=2301;
        draw.Begin(unit,group,style,null,5,"CharacterClass",icons);
        Check(draw.SymbolsDrawn==10 && Same(art+23,before+23),"Unknown class artwork stays native");
        slots[33]=default;
        draw.Restore();
        Check(draw.Detached && draw.Conflicts==1,"Never restore through an invalidated class slot");
        Console.WriteLine($"Prism class icon paths · {checks-start} checks passed");
    }
}
