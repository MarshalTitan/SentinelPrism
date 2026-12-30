using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface=SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    private static void CheckBookAndPanels(AtkUldPartsList* parts, NativeAtlas.Plate* plates)
    {
        int first=checks;
        const uint ochre=0xff0f5c78, charcoal=0xff252126, warning=0xff2222f0;
        static void Label(AtkTextNode* node,uint id,float x,float y,uint colour,ushort height=18)
        {
            *node=default;
            var n=(AtkResNode*)node;
            n->NodeId=id;
            n->NodeFlags=NodeFlags.Visible;
            n->Type=NodeType.Text;
            n->X=x; n->Y=y;
            n->Width=132; n->Height=height;
            n->Color.RGBA=0xecffffff;
            n->Alpha_2=207;
            node->TextColor.RGBA=colour;
            node->EdgeColor.RGBA=0xffefefef;
        }
        static bool Clear(AtkTextNode* text) => text->TextColor.RGBA==0xffffffff &&
            text->EdgeColor.RGBA==0xff100b08 && (text->TextFlags & TextFlags.Edge)!=0 &&
            ((AtkResNode*)text)->Color.A==236 && ((AtkResNode*)text)->Alpha_2==207;

        AtkResNode root=new(){NodeFlags=NodeFlags.Visible,Type=NodeType.Res,Width=960,Height=490};
        AtkUnitBase unit=default;
        unit.RootNode=&root;
        var frame=Grid(parts,2,960,490);
        // A second WindowA shell is deliberately cleared by Prism. Use
        // a genuine list resource for the inset so it can carry labels.
        AtkTextureResource resource=new(){TexPathHash=IconArt.PathHash("ui/uld/ListA.tex")};
        AtkUldAsset asset=default;
        asset.AtkTexture.TextureType=TextureType.Resource;
        asset.AtkTexture.Resource=&resource;
        AtkUldPart part=new(){UldAsset=&asset,Width=32,Height=64};
        AtkUldPartsList data=new(){Parts=&part,PartCount=1};
        var inset=Grid(&data,3,322,277);
        ((AtkResNode*)&inset)->Y=190;
        ((AtkResNode*)&inset)->X=200;
        var beforeFrame=frame;
        var beforeInset=inset;
        var text=stackalloc AtkTextNode[11];
        Label(text,10,190,97,ochre);         // title on parchment
        Label(text+1,11,225,166,charcoal);   // currency quantity on parchment
        Label(text+2,12,34,192,ochre);       // category header
        Label(text+3,13,205,196,ochre,142);  // wrapping instructions
        Label(text+4,14,604,210,charcoal);   // details
        Label(text+5,15,245,270,warning);
        Label(text+6,16,245,300,0xfffacd26); // semantic blue
        Label(text+7,17,0,0,ochre);          // nested category
        Label(text+8,18,0,0,ochre);          // recycled duty
        Label(text+9,19,0,0,ochre);          // category renderer
        Label(text+10,20,212,405,ochre);
        ((AtkResNode*)(text+10))->Color.A=50;
        var original=stackalloc AtkTextNode[11];
        for (int i=0;i<11;i++) original[i]=text[i];

        var nodes=stackalloc AtkResNode*[13];
        nodes[0]=(AtkResNode*)&frame;
        nodes[1]=(AtkResNode*)&inset;
        for (int i=0;i<7;i++) nodes[2+i]=(AtkResNode*)(text+i);
        nodes[9]=(AtkResNode*)(text+10);
        AtkComponentNode owner=default,rowOwner=default,categoryOwner=default;
        AtkComponentList list=default;
        AtkComponentListItemRenderer row=default,category=default;
        AtkUldComponentInfo tree=new(){ComponentType=ComponentType.TreeList};
        AtkUldComponentInfo renderer=new(){ComponentType=ComponentType.ListItemRenderer};
        nodes[10]=(AtkResNode*)&owner;
        AtkResNode** labels=stackalloc AtkResNode*[3];
        for (int i=0;i<3;i++) labels[i]=(AtkResNode*)(text+7+i);
        Component(&owner,(AtkComponentBase*)&list,&tree,labels,1,61);
        nodes[10]->Y=218;
        Component(&rowOwner,(AtkComponentBase*)&row,&renderer,labels+1,1,62);
        Component(&categoryOwner,(AtkComponentBase*)&category,&renderer,labels+2,1,63);
        AtkComponentList.ListItem item=new(){AtkComponentListItemRenderer=&row};
        AtkComponentList.CategoryItem section=new(){AtkComponentListItemRenderer=&category};
        list.ItemRendererList=&item;
        list.ListLength=list.AllocatedItemRendererListLength=1;
        list.CategoryItemRendererList=&section;
        list.NumCategoryRenderers=1;
        Manager(&unit.UldManager,nodes,11);
        var draw=new NativeDraw();
        const string book="MoogleCollection";
        var group=Group(book);
        foreach (var theme in Finish.Themes)
        foreach (var alpha in new[]{.4f,.8f,1f})
        {
            var style=theme.Style() with {Enabled=true,Opacity=alpha};
            draw.Begin(&unit,group,style,plates,1,book);
            foreach (int i in new[]{0,1,5,6,10})
                Check(Same(text+i,original+i),"Mogpendium header, quantity, warning, semantic or faded label");
            foreach (int i in new[]{2,3,4,7,8,9})
                Check(Clear(text+i),"Mogpendium objective or detail "+i);
            draw.Restore();
            for (int i=0;i<11;i++) Check(Same(text+i,original+i),"Mogpendium exact restore");
            Check(Same(&frame,&beforeFrame) && Same(&inset,&beforeInset) && draw.Conflicts==0,"Mogpendium surfaces restore");
        }
        // The detail page starts beside the title, above the lower pane's
        // divider. Test both hunts' active tabs while the duty list recycles.
        AtkComponentButton huntA=default,huntB=default;
        AtkComponentNode tabA=default,tabB=default;
        AtkUldComponentInfo tabType=new(){ ComponentType=ComponentType.Tab };
        AtkResNode** buttons=stackalloc AtkResNode*[2];
        var faceA=Grid(parts,110,260,22);
        var faceB=Grid(parts,111,260,22);
        buttons[0]=(AtkResNode*)&faceA;
        buttons[1]=(AtkResNode*)&faceB;
        Component(&tabA,(AtkComponentBase*)&huntA,&tabType,buttons,1,66);
        Component(&tabB,(AtkComponentBase*)&huntB,&tabType,buttons+1,1,67);
        huntA.ButtonBGNode=buttons[0];
        huntB.ButtonBGNode=buttons[1];
        nodes[11]=(AtkResNode*)&tabA;
        nodes[12]=(AtkResNode*)&tabB;
        Manager(&unit.UldManager,nodes,13);
        Label(text+4,14,622,41,ochre);
        var topDetail=text[4];
        ((AtkResNode*)&rowOwner)->Y=-92;
        foreach (bool firstHunt in new[]{true,false})
        foreach (var (selected,hovered) in new[]{(0,-1),(-1,0),(-1,-1)})
        {
            huntA.Flags=firstHunt ? 1u<<18 : 0;
            huntB.Flags=firstHunt ? 0 : 1u<<18;
            list.SelectedItemIndex=selected;
            list.HoveredItemIndex=hovered;
            unit.CursorTarget=hovered==0 ? (AtkResNode*)&rowOwner : null;
            draw.Begin(&unit,group,Style,plates,1,book);
            Check(draw.ActiveTabs==1 && draw.TabsDrawn==2 && Clear(text+4) && Clear(text+8) &&
                Same(text,original) && Same(text+1,original+1),"Upper duty pane and scrolled row across both event tabs");
            draw.Restore();
            Check(Same(text+4,&topDetail) && Same(text+8,original+8) &&
                list.SelectedItemIndex==selected && list.HoveredItemIndex==hovered &&
                ((AtkResNode*)&rowOwner)->Y==-92 && draw.Conflicts==0,"Restore event detail and native row state");
        }
        unit.CursorTarget=null;
        Manager(&unit.UldManager,nodes,11);
        ((AtkResNode*)&rowOwner)->Y=0;
        text[4]=original[4];
        ((AtkResNode*)(text+5))->Color.RGBA=0xec2626fa;
        text[5].TextColor.RGBA=0xffffffff;
        var tintWarning=text[5];
        draw.Begin(&unit,group,Style,plates,1,book);
        Check(Same(text+5,&tintWarning),"White text with a warning tint stays native");
        draw.Restore();
        text[5]=original[5];
        const string reward="MoogleCollectionRewardList";
        draw.Begin(&unit,Group(reward),Style,plates,1,reward);
        Check(Clear(text+8) && Same(text+6,original+6),"Reward row correction preserves coloured item captions");
        draw.Restore();
        Check(Same(text+8,original+8),"Restore reward row");
        foreach (var style in new[]{Style with {ReadableText=false},Style with {PackOnly=true},
            Style with {Panels=false},Style with {Enabled=false}})
        {
            draw.Begin(&unit,group,style,plates,1,book);
            for (int i=0;i<11;i++) Check(Same(text+i,original+i),"Book contrast opt-out");
            draw.Restore();
        }
        draw.Begin(&unit,group,Style,null,1,book);
        Check(Same(text+2,original+2),"No verified material");
        draw.Restore();
        nodes[10]->Y=100;
        draw.Begin(&unit,group,Style,plates,1,book);
        Check(Same(text+7,original+7) && Same(text+8,original+8) && Same(text+9,original+9),
            "Currency rows on parchment retain their native colours");
        draw.Restore();
        nodes[10]->Y=218;
        ((AtkResNode*)&rowOwner)->NodeFlags &= ~NodeFlags.Enabled;
        draw.Begin(&unit,group,Style,plates,1,book);
        Check(Same(text+8,original+8) && Clear(text+9),"Disabled duty keeps its original treatment");
        draw.Restore();
        ((AtkResNode*)&rowOwner)->NodeFlags |= NodeFlags.Enabled;
        draw.Begin(&unit,group,Style,plates,1,book);
        list.AllocatedItemRendererListLength=0;
        text[8].TextColor.RGBA=warning;
        draw.Restore();
        Check(draw.Conflicts==1 && text[8].TextColor.RGBA==warning && Same(text+9,original+9),
            "Recycled renderer discarded without touching a new row");
        list.AllocatedItemRendererListLength=1;
        text[8]=original[8];
        for (int i=0;i<30;i++) { draw.Begin(&unit,group,Style,plates,i,book); draw.Restore(); }
        long before=GC.GetAllocatedBytesForCurrentThread();
        for (int i=0;i<500;i++) { draw.Begin(&unit,group,Style,plates,i,book); draw.Restore(); }
        Check(before==GC.GetAllocatedBytesForCurrentThread(),"Mogpendium draw allocated");
        Console.WriteLine($"Prism Mogpendium · {checks-first} checks passed");

        first=checks;
        // The same dark neutral caption sits on a confirmed inset in a
        // range of opted-in windows. Only the book accepts deep ochre.
        Manager(&unit.UldManager,nodes,10);
        Label(text+2,12,218,395,charcoal);
        Label(text+3,13,219,257,ochre);
        Label(text+4,14,211,353,0xffffffff);
        var peer=stackalloc AtkTextNode[7];
        for (int i=0;i<7;i++) peer[i]=text[i];
        foreach (string name in new[]{"Shop","MoogleCollectionRewardList","Inventory","InventoryBuddy","ItemSearch",
            "RetainerList","Teleport","RecipeNote","GatheringNote","ContentsFinder"})
        {
            var other=Group(name);
            draw.Begin(&unit,other,Style,plates,1,name);
            Check(Clear(text+2),"Automatic neutral contrast on a matched inset in "+name);
            foreach (int i in new[]{0,1,3,4,5,6}) Check(Same(text+i,peer+i),"Preserved unrelated caption in "+name);
            draw.Restore();
            for (int i=0;i<7;i++) Check(Same(text+i,peer+i),"Generic exact restore");
        }
        var shop=Group("Shop");
        ((AtkResNode*)(text+4))->Color.RGBA=0xec212121;
        var muted=text[4];
        draw.Begin(&unit,shop,Style,plates,2,"Shop");
        Check(Clear(text+4) && ((AtkResNode*)(text+4))->Color.R==255,"Panel contrast includes native modulation");
        draw.Restore();
        Check(Same(text+4,&muted),"Restore native panel modulation");
        text[4]=peer[4];
        var bright=Style with {Tint=System.Numerics.Vector3.One,Contrast=0,Opacity=1};
        draw.Begin(&unit,shop,bright,plates,2,"Shop");
        Check(Same(text+2,peer+2) && text[4].TextColor.RGBA==0xff19110b,"Bright inset gets dark lettering");
        draw.Restore();
        ((AtkResNode*)(text+2))->ParentNode=&root;
        draw.Begin(&unit,shop,Style,plates,2,"Shop");
        Check(text[2].TextColor.RGBA==charcoal,"Unrelated parent cannot borrow an inset");
        draw.Restore();
        text[2]=peer[2];
        for (int i=0;i<30;i++) { draw.Begin(&unit,shop,Style,plates,i,"Shop"); draw.Restore(); }
        before=GC.GetAllocatedBytesForCurrentThread();
        for (int i=0;i<500;i++) { draw.Begin(&unit,shop,Style,plates,i,"Shop"); draw.Restore(); }
        Check(before==GC.GetAllocatedBytesForCurrentThread(),"Panel check allocated");
        Console.WriteLine($"Prism automatic panel contrast · {checks-first} checks passed");

        // Exercise all non-HUD routing decisions on the same synthetic layout.
        // These counts are about dispatch and protection, not actual game pages.
        first=checks;
        int routes=0, changed=0;
        foreach (var tracked in NativeCatalog.Groups.Where(g=>!g.Hud))
        foreach (var name in tracked.Addons)
        {
            routes++;
            draw.Begin(&unit,tracked,Style,plates,3,name);
            if (text[2].TextColor.RGBA!=charcoal) changed++;
            Check(Same(text+5,peer+5) && Same(text+6,peer+6),"Semantic colours on "+name);
            draw.Restore();
            for (int i=0;i<7;i++) Check(Same(text+i,peer+i),"Catalog label restoration on "+name);
            Check(!draw.Detached && draw.Conflicts==0,"Catalog release on "+name);
            draw.Begin(&unit,tracked,Style with {ReadableText=false},plates,4,name);
            for (int i=0;i<7;i++) Check(Same(text+i,peer+i),"Opt-out respected on "+name);
            draw.Restore();
        }
        Console.WriteLine($"Prism simulated neutral label · {routes} non-HUD routes, {changed} adjusted, {checks-first} checks passed");
    }
}
