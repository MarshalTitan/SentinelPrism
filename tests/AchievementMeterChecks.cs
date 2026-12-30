using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    private static void TestAchievementMeters()
    {
        int start = checks;
        static double Luma(byte[] rgba)
        {
            static double Linear(byte channel)
            {
                double v = channel/255d;
                return v <= .04045 ? v/12.92 : Math.Pow((v+.055)/1.055,2.4);
            }
            int i=(7*32+16)*4;
            return Linear(rgba[i])*.2126 + Linear(rgba[i+1])*.7152 + Linear(rgba[i+2])*.0722;
        }
        foreach (var finish in Finish.Themes.Select(theme=>theme.Style()).Append(Style with { Tint=Vector3.One, Accent=Vector3.Zero })
                     .Append(Style with { Tint=Vector3.One, Accent=Vector3.One }))
        foreach (float alpha in new[]{0f,.5f,1f})
        {
            var look=finish with { Opacity=alpha };
            var track = GlassAtlas.Render(look,32,14,Surface.AchievementTrack);
            var fill = GlassAtlas.Render(look,32,14,Surface.AchievementFill);
            Check((Luma(fill)+.05)/(Luma(track)+.05)>=3 && Luma(fill)<.65 &&
                track[(7*32+16)*4+3]==255 && fill[(7*32+16)*4+3]==255,
                "Visible boundary without a bright white track");
        }

        AtkTextureResource resource = new() { TexPathHash = IconArt.PathHash("ui/uld/Achievement.tex") };
        AtkUldAsset asset = default;
        asset.AtkTexture.TextureType = TextureType.Resource;
        asset.AtkTexture.Resource = &resource;
        AtkUldPart part = new() { UldAsset=&asset, Width=64, Height=64 };
        AtkUldPartsList list = new() { Parts=&part, PartCount=1 };
        NativeAtlas.Plate* plates=stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i=0;i<(int)Surface.Count;i++) plates[i]=new() { List=list, Slice=3 };
        AtkResNode root=new() { Type=NodeType.Res, Width=480, Height=520, NodeFlags=NodeFlags.Visible };
        AtkUnitBase unit=default;
        unit.RootNode=&root;
        var backing=OuterImage(&list, 50, 300, 16);
        var progress=Grid(&list,51,138,16);
        var levelChange=Grid(&list,52,200,16);
        var reward=Grid(&list,53,168,22);
        var savedReward=reward;
        var savedBacking=backing;
        var savedChange=levelChange;
        AtkComponentGaugeBar gauge=new() { BackdropImageNode=&backing };
        gauge.PrimaryFill.MainFillNode=&progress;
        gauge.PrimaryFill.IncreaseFillNode=&levelChange;
        AtkComponentListItemRenderer row=default;
        AtkComponentNode owner=default, renderer=default;
        AtkUldComponentInfo gaugeType=new(){ ComponentType=ComponentType.GaugeBar };
        AtkUldComponentInfo rowType=new(){ ComponentType=ComponentType.ListItemRenderer };
        AtkResNode** nodes=stackalloc AtkResNode*[6];
        nodes[0]=(AtkResNode*)&renderer;
        nodes[1]=(AtkResNode*)&owner;
        nodes[2]=(AtkResNode*)&reward;
        nodes[3]=(AtkResNode*)&progress;
        nodes[4]=(AtkResNode*)&backing;
        nodes[5]=(AtkResNode*)&levelChange;
        Component(&owner,(AtkComponentBase*)&gauge,&gaugeType,nodes+3,3,7);
        Component(&renderer,(AtkComponentBase*)&row,&rowType,nodes+1,2,8);
        Manager(&unit.UldManager,nodes,1);
        var original=gauge;
        var frame=new NativeDraw();
        var group=Group("Achievement");
        foreach (ushort amount in new ushort[]{0,1,138,299,300})
        {
            nodes[3]->Width=amount;
            var old=progress;
            frame.Begin(&unit,group,Style,plates,20,"Achievement");
            Check(backing.PartsList==&plates[(int)Surface.AchievementTrack].List &&
                progress.PartsList==(amount==0 ? &list : &plates[(int)Surface.AchievementFill].List) &&
                nodes[3]->Width==amount && nodes[4]->Width==300 && Same(&original,&gauge),
                "Preserve native progress including 138/300");
            Check(Same(&savedReward,&reward) && Same(&savedChange,&levelChange),
                "Preserve badge and transition fill");
            frame.Restore();
            Check(!frame.Detached && Same(&progress,&old) && Same(&backing,&savedBacking),
                "Exact nested gauge rollback");
        }
        nodes[3]->Width=138;
        nodes[3]->X=nodes[4]->X;
        nodes[3]->Y=nodes[4]->Y;
        var savedProgress=progress;
        Manager(&unit.UldManager,nodes+3,2);
        frame.Begin(&unit,group,Style,plates,22,"Achievement");
        Check(backing.PartsList==&plates[(int)Surface.AchievementTrack].List &&
            progress.PartsList==&plates[(int)Surface.AchievementFill].List && nodes[3]->Width==138,
            "Paired log strips keep distinct fill even in reversed ULD order");
        frame.Restore();
        Check(Same(&savedProgress,&progress) && Same(&savedBacking,&backing),"Restore flat meter exactly");
        foreach (var off in new[]{Style with { Panels=false }, Style with { Enabled=false }, Style with { PackOnly=true }})
        {
            frame.Begin(&unit,group,off,plates,23,"Achievement");
            Check(frame.Count==0 && Same(&savedProgress,&progress) && Same(&savedBacking,&backing),"Opt out");
            frame.Restore();
        }
        nodes[3]->Y+=22;
        frame.Begin(&unit,group,Style,plates,24,"Achievement");
        Check(frame.Count==0,"Unrelated badge and separate rows are never progress");
        frame.Restore();
        Console.WriteLine($"Prism achievement meter checks: {checks-start} passed");
    }
}
