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
    }
}
