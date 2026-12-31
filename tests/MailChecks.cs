using System.Text.Json;
using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelCore.UI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    private static void MailChecks(AtkUldPartsList* list,NativeAtlas.Plate* plates)
    {
        int start=checks;
        static void Text(AtkTextNode* label,uint id,ushort width,ushort height,uint colour)
        {
            *label=default;
            var node=(AtkResNode*)label;
            node->NodeId=id;
            node->NodeFlags=NodeFlags.Visible;
            node->Type=NodeType.Text;
            node->Width=width;
            node->Height=height;
            node->Color.RGBA=0xffdadada;
            node->Alpha_2=255;
            node->AddRed=-20;
            node->MultiplyGreen=42;
            node->MultiplyBlue_2=10;
            label->TextColor.RGBA=colour;
            label->EdgeColor.RGBA=0xffeeeeee;
        }
        var obsidian=Finish.Find("Obsidian")!.Style() with { Enabled=true };
        var background=Grid(list,2,548,430);
        var originalBackground=background;
        AtkResNode root=new(){NodeFlags=NodeFlags.Visible,Type=NodeType.Res,Width=548,Height=430};
        AtkUnitBase unit=default;
        unit.RootNode=&root;
        var labels=stackalloc AtkTextNode[9];
        Text(labels,5,214,24,0xff222222); // sender and subject shape
        Text(labels+1,6,81,18,0xff252525); // timestamp
        Text(labels+2,7,24,12,0xff282828); // gil and attachments
        Text(labels+3,8,432,725,0xff1b3041); // long letter
        Text(labels+4,9,442,86,0xff2424f2); // warning
        Text(labels+5,10,124,18,0xffee8c08); // link
        Text(labels+6,11,400,290,0xff323232); // compose or reply
        Text(labels+7,12,380,24,0xff121212); // disabled control
        Text(labels+8,13,405,22,0x00303030); // hidden
        labels[6].BackgroundColor.RGBA=0xff333333;
        labels[6].SelectStart=2;labels[6].SelectEnd=7;
        var originals=stackalloc AtkTextNode[9];
        for(int i=0;i<9;i++) originals[i]=labels[i];

        var nodes=stackalloc AtkResNode*[13];
        nodes[0]=(AtkResNode*)&background;
        for(int i=0;i<6;i++)nodes[i+1]=(AtkResNode*)(labels+i);
        AtkComponentNode container=default,editor=default,disabled=default;
        AtkComponentBase baseBox=default;
        AtkComponentTextInput field=default;
        AtkComponentButton button=default;
        AtkUldComponentInfo boxType=new(){ComponentType=ComponentType.Base};
        AtkUldComponentInfo fieldType=new(){ComponentType=ComponentType.TextInput};
        AtkUldComponentInfo buttonType=new(){ComponentType=ComponentType.Button};
        nodes[7]=(AtkResNode*)&container;
        nodes[8]=(AtkResNode*)&disabled;
        nodes[9]=(AtkResNode*)(labels+8);
        nodes[10]=(AtkResNode*)&editor;
        nodes[11]=(AtkResNode*)(labels+6);
        nodes[12]=(AtkResNode*)(labels+7);
        Component(&editor,(AtkComponentBase*)&field,&fieldType,nodes+11,1,21);
        Component(&container,&baseBox,&boxType,nodes+10,1,20);
        Component(&disabled,(AtkComponentBase*)&button,&buttonType,nodes+12,1,22);
        nodes[8]->NodeFlags &= ~NodeFlags.Enabled;
        Manager(&unit.UldManager,nodes,10);
        var draw=new NativeDraw();
        var group=Group("LetterViewer");
        foreach (string name in group.Addons)
        foreach (var theme in ThemeSpec.BuiltIns)
        foreach (int opacity in new[]{40,75,100})
        {
            var style=new Finish().WithPalette(theme).Style() with {Enabled=true,Opacity=opacity/100f};
            draw.Begin(&unit,group,style,plates,1,name);
            Check(draw.AdjustedInk>=6 && draw.Headings>=6,"Letter fields and nested editor · "+name);
            Check((labels[3].TextFlags & TextFlags.Edge)!=0 && nodes[4]->MultiplyBlue_2==100,"Body contrast and modulation");
            Check(Same(labels+4,originals+4) && Same(labels+5,originals+5) && Same(labels+8,originals+8),
                "Keep mail warnings, coloured links and transparent labels");
            Check(labels[6].TextColor.RGBA==0xffffffff && labels[6].SelectStart==2 && labels[6].SelectEnd==7 &&
                labels[6].BackgroundColor.RGBA==0xff505e24,"Preserve selection and adjust populated highlight");
            Check(labels[0].TextColor.RGBA!=labels[7].TextColor.RGBA &&
                (nodes[8]->NodeFlags & NodeFlags.Enabled)==0,"Disabled mail buttons remain distinct");
            draw.Restore();
            for(int i=0;i<9;i++)Check(Same(labels+i,originals+i),"Mail rollback");
            Check(Same(&background,&originalBackground) && draw.Conflicts==0 && !draw.Detached,"Restore mail frame");
        }
        draw.Begin(&unit,group,obsidian,plates,2,"LetterViewer");
        Check(labels[3].TextColor.RGBA==0xfff7f5f2 && labels[0].TextColor.RGBA==0xffffffff &&
            labels[1].TextColor.RGBA==0xffd6cdc4 && labels[7].TextColor.RGBA==0xff9f9389,"Obsidian mail colours");
        draw.Restore();
        var bright=obsidian with { Tint=System.Numerics.Vector3.One,Contrast=0,Opacity=1 };
        draw.Begin(&unit,group,bright,plates,3,"LetterViewer");
        Check(labels[3].TextColor.R<32 && labels[0].TextColor.R<32,"Dark mail ink on a bright plate");
        draw.Restore();
        foreach (var style in new[]{obsidian with {Enabled=false},obsidian with {PackOnly=true},obsidian with {ReadableText=false}})
        {
            draw.Begin(&unit,group,style,plates,4,"LetterEditor");
            for (int i=0;i<9;i++) Check(Same(labels+i,originals+i),"Mail opt-out");
            draw.Restore();
        }
        draw.Begin(&unit,group,obsidian,null,4,"LetterEditor");
        Check(Same(labels+3,originals+3),"No full letter recolour without an owned material");
        draw.Restore();

        Manager(&unit.UldManager,nodes,1);
        draw.Begin(&unit,group,obsidian,plates,5,"LetterViewer");
        Check(draw.AdjustedInk==0,"Empty message");
        draw.Restore();
        Manager(&unit.UldManager,nodes,10);
        nodes[4]->Y=-494;
        draw.Begin(&unit,group,obsidian,plates,6,"LetterViewer");
        Check(labels[3].TextColor.RGBA==0xfff7f5f2 && nodes[4]->Y==-494,"Delayed body and scrolled position");
        labels[6].BackgroundColor.RGBA=0xff112233;
        draw.Restore();
        Check(labels[6].BackgroundColor.RGBA==0xff112233 && draw.Conflicts==1,"Newer highlight wins");
        labels[6]=originals[6];
        nodes[4]->Y=0;
        for(int i=0;i<60;i++) {draw.Begin(&unit,group,obsidian,plates,i,"LetterViewer"); draw.Restore();}
        long before=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<500;i++) {draw.Begin(&unit,group,obsidian,plates,i,"LetterViewer"); draw.Restore();}
        Check(before==GC.GetAllocatedBytesForCurrentThread(),"Letter draw allocated");
        Check(NativePrism.SameArtwork(obsidian,obsidian with {ReadableText=false,StrongText=true,IntervalMs=950}) &&
            !NativePrism.SameArtwork(obsidian,bright),"Rebuild artwork only for material changes");
        var pending=NativePrism.OnExistingMaterial(bright with { Buttons=false },obsidian);
        Check(!pending.Buttons && pending.Tint==obsidian.Tint && pending.Contrast==obsidian.Contrast &&
            pending.Opacity==obsidian.Opacity,"Pair foreground with current plates during throttling");
        Check(UiHealth.Coverage(0,true,false,0,false)==0 &&
            UiHealth.Coverage(2,false,false,0,false)==1 && UiHealth.Coverage(2,true,false,1,false)==1 &&
            UiHealth.Coverage(2,true,false,0,true)==1 && UiHealth.Coverage(2,true,false,0,false)==2,"Health classification");
        var settings=new Settings {Enabled=false};
        using var f=new Feature(settings,()=>{});
        using var doc=JsonDocument.Parse(f.HealthJson());
        Check(doc.RootElement.GetProperty("Schema").GetInt32()==1 && !doc.RootElement.GetProperty("Enabled").GetBoolean() &&
            doc.RootElement.EnumerateObject().Count()==11,"Bounded diagnostics schema");
        Console.WriteLine($"Prism Delivery Moogle and live diagnostics · {checks-start} checks passed");
    }
}
