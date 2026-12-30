using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    internal static void Catalog()
    {
        DeskAndSlotLabels();
        int first = checks;
        var groups = NativeCatalog.Groups;
        var styled = groups.SelectMany(g => g.Addons).ToHashSet(StringComparer.Ordinal);
        Check(styled.Count == groups.Sum(g => g.Addons.Length) && styled.Count == 803, "All catalog routes distinct");
        Check(!styled.Overlaps(Coverage.WatchOnly) && Coverage.WatchOnlyCount == 260, "Watch-only names never activate drawing");
        foreach (string name in new[]{"Logo","NowLoading","MovieSubtitleOpening","JobHudMCH","_TargetInfoBuffDebuff","PvPMap","CharaMakeDataImport"})
            Check(Coverage.WatchOnly.Contains(name), "Unstyled game surface " + name);
        var extra = groups.Single(g=>g.Id=="frames");
        Check(extra.Addons.Length == 374 && !new Settings().Groups.Contains("frames"), "Standard frames require opt-in");
        var audit = new Coverage();
        audit.Start(100,session:true);
        Check(audit.Active(3_600_100) && audit.Session,"Long audit survives the normal scan interval");
        foreach (string name in Coverage.WatchOnly) audit.Unlisted(name);
        foreach (string name in styled) audit.Disabled(name);
        audit.Stop();
        var report = new System.Text.StringBuilder();
        audit.Append(report);
        Check(!audit.Running && !audit.Session && styled.Concat(Coverage.WatchOnly).All(report.ToString().Contains),
            "Full-name coverage survives stop and fits a session");
        audit.Clear();
        report.Clear();
        audit.Append(report);
        Check(report.Length == 0, "Session results cleared");
        var faces = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        AtkTextureResource backing = default, other = default, wash = default;
        AtkUldAsset stock = default, art = default, grad = default;
        stock.AtkTexture.TextureType=art.AtkTexture.TextureType=grad.AtkTexture.TextureType=TextureType.Resource;
        stock.AtkTexture.Resource=&backing;
        art.AtkTexture.Resource=&other;
        grad.AtkTexture.Resource=&wash;
        var part=new AtkUldPart{UldAsset=&stock,Width=32,Height=96};
        var otherPart=new AtkUldPart{UldAsset=&art,Width=128,Height=128};
        var gradient=new AtkUldPart{UldAsset=&grad,Width=32,Height=28};
        var list=new AtkUldPartsList{Parts=&part,PartCount=1};
        var artList=new AtkUldPartsList{Parts=&otherPart,PartCount=1};
        var gradList=new AtkUldPartsList{Parts=&gradient,PartCount=1};
        for (int i=0; i<(int)Surface.Count; ++i)
            faces[i]=new NativeAtlas.Plate{List=list,Slice=10};
        var root=new AtkResNode{Type=NodeType.Res,Width=360,Height=300,NodeFlags=NodeFlags.Visible};
        var panel=Grid(&list, 2);
        var illustration=OuterImage(&artList, 3, 180, 144);
        var inset=OuterImage(&gradList, 9, 352, 284);
        var panelBefore=panel;
        var artBefore=illustration;
        var insetBefore=inset;
        AtkUnitBase unit=default;
        unit.RootNode=&root;
        AtkComponentWindow window=default;
        AtkComponentNode owner=default;
        var type=new AtkUldComponentInfo{ComponentType=ComponentType.Window};
        AtkResNode** nodes=stackalloc AtkResNode*[4];
        nodes[0]=(AtkResNode*)&owner;
        nodes[1]=(AtkResNode*)&panel;
        nodes[2]=(AtkResNode*)&illustration;
        nodes[3]=(AtkResNode*)&inset;
        Component(&owner,(AtkComponentBase*)&window,&type,nodes+1,3,43);
        Manager(&unit.UldManager,nodes,1);
        var frame=new NativeDraw();
        int exercised=0, swapped=0;
        foreach (var group in groups)
        foreach (var name in group.Addons)
        {
            var enabled=Style with { Groups=[group.Id] };
            Check(NativeCatalog.Eligible(enabled,group) && !NativeCatalog.Eligible(Style,group), "Isolated group "+name);
            backing.TexPathHash=IconArt.PathHash("ui/uld/WindowA_BgNormal_Corner_hr1.tex");
            wash.TexPathHash=IconArt.PathHash("ui/uld/WindowA_Gradation_hr1.tex");
            frame.Begin(&unit,group,enabled,faces,1,name);
            exercised++;
            if (name == "AreaMap")
                Check(panel.PartsList==&faces[(int)Surface.MapEdge].List && frame.Count==1, "Only transparent trim on world map");
            else if (frame.Canvas || group.Hud && group.Id!="chat")
                Check(Same(&panel,&panelBefore), "Canvas or gameplay HUD "+name);
            else
            {
                Check(panel.PartsList!=&list, "Shared frame recognized " + name);
                swapped++;
            }
            Check(Same(&illustration,&artBefore),"Unrelated artwork safe "+name);
            if (group.Id=="frames")
                Check(frame.Framed && frame.Insets==1 && panel.PartsList==&faces[(int)Surface.Window].List,
                    "Control and gradient identity "+name);
            frame.Restore();
            Check(!frame.Detached && frame.Conflicts==0 && Same(&panel,&panelBefore) && Same(&inset,&insetBefore),
                "Clean rollback " + name);
            frame.Begin(&unit,group,enabled with { PackOnly=true },faces,2,name);
            Check(frame.Count==0 && Same(&panel,&panelBefore), "Live swaps off "+name);
            frame.Restore();
            if (group.Id != "frames") continue;
            backing.TexPathHash=IconArt.PathHash("ui/uld/UnrelatedImage.tex");
            frame.Begin(&unit,group,enabled,faces,3,name);
            Check(frame.Count==0 && Same(&inset,&insetBefore), "Unknown backing fails closed "+name);
            frame.Restore();
        }
        Manager(&unit.UldManager,nodes+1,3);
        foreach (var (scheme,expect) in new[]{ ("",Surface.Window),("img01/",Surface.Paper),("img02/",Surface.Window),
            ("img03/",Surface.Window),("img04/",Surface.Paper),("img05/",Surface.Window) })
        {
            backing.TexPathHash=IconArt.PathHash("ui/uld/"+scheme+"windowa_bgnormal_corner.tex");
            frame.Begin(&unit,extra,Style,faces,4,"ItemFinder");
            Check(panel.PartsList==&faces[(int)expect].List && Same(&illustration,&artBefore), "Native text contrast "+scheme);
            frame.Restore();
            frame.Begin(&unit,extra,Style,null,5,"ItemFinder");
            Check(frame.Count==0 && Same(&inset,&insetBefore),"No texture, no changes");
            frame.Restore();
        }
        Console.WriteLine($"Prism catalog: {exercised} simulated routes, {swapped} frame matches, {Coverage.WatchOnlyCount} observation-only names, {checks-first} assertions");
    }
}
