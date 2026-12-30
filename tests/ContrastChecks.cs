using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface=SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    private static void ContrastChecks()
    {
        int start=checks;
        AtkTextureResource res=new(){TexPathHash=IconArt.PathHash("ui/uld/WindowA_BgNormal_Corner.tex")};
        AtkUldAsset asset=default;
        asset.AtkTexture.TextureType=TextureType.Resource;
        asset.AtkTexture.Resource=&res;
        AtkUldPart part=new(){UldAsset=&asset,Width=32,Height=64};
        AtkUldPartsList list=new(){Parts=&part,PartCount=1};
        var plates=stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for(int i=0;i<(int)Surface.Count;i++) plates[i]=new(){List=list,Slice=6};
        var frame=Grid(&list,1,690,430);
        var face=Grid(&list,2,320,20);
        var oldFace=face;
        AtkResNode root=new(){Type=NodeType.Res,NodeFlags=NodeFlags.Visible,Width=690,Height=430};
        AtkUnitBase unit=default;
        unit.RootNode=&root;
        AtkComponentBase box=default;
        AtkComponentButton button=default;
        AtkComponentNode container=default,owner=default;
        AtkUldComponentInfo boxType=new(){ComponentType=ComponentType.Base};
        AtkUldComponentInfo buttonType=new(){ComponentType=ComponentType.Button};
        var children=stackalloc AtkResNode*[9];
        var labels=stackalloc AtkTextNode[5];
        for(int i=0;i<5;i++)
        {
            labels[i]=default;
            var n=(AtkResNode*)(labels+i);
            n->NodeFlags=NodeFlags.Visible;
            n->NodeId=(uint)(20+i);
            n->Type=NodeType.Text;
            n->Color.RGBA=0xee1b1b1b;
            n->Alpha_2=222;
            n->Width=(ushort)(i==3?8:128);
            n->Height=18;
            n->AddRed=-29;
            n->MultiplyBlue=29;
            labels[i].TextColor.RGBA=i==4 ? 0xff3030ffu : 0xff13111bu;
            labels[i].EdgeColor.RGBA=0xffeeeeee;
        }
        var baseline=labels[0];
        var warning=labels[4];
        children[0]=(AtkResNode*)&frame;
        children[1]=(AtkResNode*)&container;
        children[2]=(AtkResNode*)labels; // column header
        children[3]=(AtkResNode*)&owner;
        children[4]=(AtkResNode*)(labels+1); // second header or sibling key
        children[5]=(AtkResNode*)&face;
        for(int i=2;i<5;i++)children[4+i]=(AtkResNode*)(labels+i);
        button.ButtonBGNode=children[5];
        Component(&owner,(AtkComponentBase*)&button,&buttonType,children+5,4,4);
        Component(&container,&box,&boxType,children+3,2,3);
        Manager(&unit.UldManager,children,3);
        var draw=new NativeDraw();
        foreach(string name in new[]{"ConfigKeybind","SupportDesk","SupportDeskList","SupportDeskView","SupportDeskEdit"})
        foreach (var theme in Finish.Themes)
        foreach (int opacity in new[]{40,75,100})
        foreach (int state in new[]{0,1,2})
        {
            var style=theme.Style() with {Enabled=true,Opacity=opacity/100f};
            unit.CursorTarget=state==1?children[3]:null;
            unit.FocusNode=state==2?children[3]:null;
            draw.Begin(&unit,Group(name),style,plates,10,name);
            for(int i=0;i<4;i++)
                Check(labels[i].TextColor.G>=240 && labels[i].TextColor.A==255 &&
                    ((AtkResNode*)(labels+i))->Alpha_2==222 &&
                    ((AtkResNode*)(labels+i))->Color.A==238,"Neutral header, shortcut or empty slot");
            Check(Same(&warning,labels+4),"Preserve semantic colour");
            Check(unit.CursorTarget==(state==1?children[3]:null) && unit.FocusNode==(state==2?children[3]:null),
                "Native keyboard and mouse targets");
            draw.Restore();
            Check(Same(&baseline,labels) && Same(&face,&oldFace) && labels[3].TextColor.RGBA==baseline.TextColor.RGBA &&
                labels[2].TextFlags==baseline.TextFlags && draw.Conflicts==0 && !draw.Detached,"Exact restore including nested text");
        }
        draw.Begin(&unit,Group("ConfigKeybind"),Style with {ReadableText=false},plates,15,"ConfigKeybind");
        Check(Same(&baseline,labels) && labels[2].TextColor.RGBA==baseline.TextColor.RGBA,"Text adjustment opt out");
        draw.Restore();
        draw.Begin(&unit,Group("ConfigKeybind"),Style,plates,20,"ConfigKeybind");
        labels[2].TextColor.RGBA=0xff4090efu;
        draw.Restore();
        Check(labels[2].TextColor.RGBA==0xff4090efu && draw.Conflicts==1,"Later native colour wins");
        labels[2].TextColor.RGBA=baseline.TextColor.RGBA;
        var bright=Style with {Tint=System.Numerics.Vector3.One,Contrast=0,Opacity=1};
        Check(NativeDraw.BrightWindow(bright) && !NativeDraw.BrightWindow(bright with {Opacity=.4f}) &&
            !NativeDraw.BrightWindow(Style),"Only opaque bright windows permit dark ink");
        draw.Begin(&unit,Group("ConfigSystem"),bright,plates,21,"ConfigSystem");
        Check(labels[0].TextColor.G<50,"Dark text on a bright window");
        draw.Restore();
        Check(Same(&baseline,labels),"Bright appearance restores native ink");
        // No allocations from repeated normal draws after cached initialization.
        var group=Group("ConfigKeybind");
        for(int i=0;i<50;i++){draw.Begin(&unit,group,Style,plates,i,"ConfigKeybind");draw.Restore();}
        long before=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<500;i++){draw.Begin(&unit,group,Style,plates,i,"ConfigKeybind");draw.Restore();}
        Check(GC.GetAllocatedBytesForCurrentThread()==before,"Caption scan allocated on a warm draw");
        Console.WriteLine($"Prism caption, Keybind and Support Desk checks · {checks-start} passed");
    }
}
