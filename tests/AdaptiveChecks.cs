using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

// Never call a client function. All the native structures in this test are
// independent, inert stack fixtures. No game or user assets are required.
internal static unsafe class AdaptiveChecks
{
    private const string Name = "FutureExchangeWindow";
    private static readonly NativeGroup Group = new("adaptive", "Auto", false);
    private static int checks;

    private static void Check(bool ok, string condition)
    {
        if (!ok) throw new InvalidOperationException("Adaptive controls · " + condition);
        checks++;
    }

    private static uint Hash(string sheet) => IconArt.PathHash("ui/uld/" + sheet + ".tex");

    private static void Bind(AtkUldAsset* asset, AtkTextureResource* res, AtkUldPart* part,
        AtkUldPartsList* list, string sheet)
    {
        res->TexPathHash = Hash(sheet);
        asset->AtkTexture.TextureType = TextureType.Resource;
        asset->AtkTexture.Resource = res;
        *part = new AtkUldPart { UldAsset = asset, Width = 32, Height = 32 };
        *list = new AtkUldPartsList { Parts = part, PartCount = 1 };
    }

    private static AtkResNode Node(uint id, NodeType type, ushort width, ushort height)
    {
        AtkResNode node = new() { NodeId=id, Type=type, Width=width, Height=height,
            NodeFlags=NodeFlags.Visible|NodeFlags.Enabled, AddRed=19, MultiplyGreen=44 };
        node.Color.A=221;
        node.Alpha_2=172;
        return node;
    }

    private static AtkNineGridNode Grid(uint id, AtkUldPartsList* list, ushort width, ushort height)
    {
        AtkNineGridNode grid = new() { PartsList=list, TopOffset=2, RightOffset=4, BottomOffset=6, LeftOffset=8 };
        *(AtkResNode*)&grid = Node(id,NodeType.NineGrid,width,height);
        return grid;
    }

    private static void Set(AtkUldManager* manager, AtkResNode** nodes, ushort count, AtkUldComponentInfo* kind=null)
    {
        manager->BaseType = kind == null ? AtkUldManagerBaseType.Widget : AtkUldManagerBaseType.Component;
        manager->LoadedState = AtkLoadState.Loaded;
        manager->Objects = (AtkUldObjectInfo*)kind;
        manager->NodeListCount = manager->NodeListSize = count;
        manager->NodeList = nodes;
    }

    private static bool Same(AtkNineGridNode* actual, AtkNineGridNode* before) =>
        new ReadOnlySpan<byte>(actual,sizeof(AtkNineGridNode)).SequenceEqual(
            new ReadOnlySpan<byte>(before,sizeof(AtkNineGridNode)));

    public static void Run()
    {
        checks=0;
        Check(Recognition.Candidate(Name) && !Recognition.Candidate("_NaviMap") &&
            !Recognition.Candidate("LoginDialog") && !Recognition.Candidate("a/../../b") &&
            !Recognition.Candidate("OtherImGuiPanel"), "reject protected or non-native candidates");
        Settings settings = new() { Mode=1, Notify=true };
        Recognition engine = new(settings,"fixture1");
        var frame = new NativeDraw();
        var style = new NativeStyle { Enabled=true, ReducedMotion=true };

        AtkUldAsset windowAsset=default, controlAsset=default, otherAsset=default;
        AtkTextureResource windowRes=default, controlRes=default, otherRes=default;
        AtkUldPart windowPart=default, controlPart=default, otherPart=default;
        AtkUldPartsList window=default, control=default, other=default;
        Bind(&windowAsset,&windowRes,&windowPart,&window,"WindowA_BgNormal_Corner");
        Bind(&controlAsset,&controlRes,&controlPart,&control,"ButtonA");
        Bind(&otherAsset,&otherRes,&otherPart,&other,"FutureUnknownPanel");

        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[2*(int)Surface.Count];
        for (int i=0; i<2*(int)Surface.Count; ++i)
            plates[i] = new NativeAtlas.Plate { List=window, Slice=10 };
        AtkResNode root = Node(1,NodeType.Res,360,300);
        var shell = Grid(2,&window,360,300);
        var face = Grid(3,&control,120,22);
        var extra = Grid(4,&other,36,26);
        var originalShell = shell;
        var originalFace = face;
        var originalExtra = extra;
        AtkResNode label = Node(5,NodeType.Text,48,20);
        AtkUnitBase unit = default;
        unit.RootNode=&root;
        AtkComponentNode owner = default;
        *(AtkResNode*)&owner = Node(6,NodeType.Component,120,22);
        AtkComponentButton button = default;
        var cm = (AtkComponentBase*)&button;
        owner.Component=cm;
        cm->OwnerNode=&owner;
        AtkUldComponentInfo type = new() { ComponentType=ComponentType.Button };
        AtkResNode** nodes = stackalloc AtkResNode*[5];
        nodes[0]=(AtkResNode*)&shell;
        nodes[1]=(AtkResNode*)&owner;
        nodes[2]=&label;
        nodes[3]=(AtkResNode*)&extra;
        nodes[4]=(AtkResNode*)&face;
        Set(&unit.UldManager,nodes,3);
        Set(&cm->UldManager,nodes+4,1,&type);

        // Select different atlas storage without changing the stock resources.
        for (int i=0; i<32; ++i)
        {
            var atlas = plates + (i%2)*(int)Surface.Count;
            frame.Begin(&unit,Group,style,atlas,100+i,Name,null,engine);
            Check(frame.AutomaticCount==2 && frame.Verified==2 && frame.Compatible==0 &&
                shell.PartsList==&atlas[(int)Surface.Window].List &&
                face.PartsList==&atlas[(int)Surface.Button].List, "new native window and its owned control");
            engine.Record(frame,Name,100+i);
            Check(label.AddRed==19 && label.Color.A==221 && owner.Component==cm && cm->OwnerNode==&owner,
                "no change to label or ownership");
            frame.Restore();
            Check(!frame.Detached && Same(&shell,&originalShell) && Same(&face,&originalFace),
                "exact restoration on every draw and theme change");
        }
        var row = engine.Windows[Name];
        uint otherHash = otherRes.TexPathHash;
        Check(row.Dynamic && row.Auto==2 && row.Unsupported==0 && row.Changes==0 &&
            engine.Windows.Count==1 && engine.Cached==2 && engine.Reused>=62, "stable cache reuse");

        Set(&unit.UldManager,nodes,4);
        frame.Begin(&unit,Group,style,plates,200,Name,null,engine);
        engine.Record(frame,Name,200);
        Check(frame.Count==2 && Same(&extra,&originalExtra) && row.Unsupported==1 &&
            row.Changes==1 && row.History.Parts.Any(x=>x.Node==4 && x.Result=="stock" &&
                x.Sheet==otherHash), "dynamic partial with a small unknown surface");
        frame.Restore();
        settings.Partial=false;
        frame.Begin(&unit,Group,style,plates,210,Name,null,engine);
        Check(frame.Count==0 && frame.Withheld && Same(&face,&originalFace) && Same(&shell,&originalShell) &&
            Same(&extra,&originalExtra), "partial disabled rolls back recognized parts too");
        frame.Restore();
        settings.Partial=true;
        Set(&unit.UldManager,nodes,3);

        controlRes.TexPathHash=Hash("UnrecognizedButton");
        frame.Begin(&unit,Group,style,plates,220,Name,null,engine);
        engine.Record(frame,Name,320);
        Check(frame.Count==1 && Same(&face,&originalFace) && row.Unsupported>0 && engine.Cached==2,
            "shape alone cannot authorize a texture after resource changes");
        frame.Restore();
        controlRes.TexPathHash=Hash("ButtonA");
        cm->OwnerNode=null;
        frame.Begin(&unit,Group,style,plates,230,Name,null,engine);
        Check(frame.Count==1 && Same(&face,&originalFace), "stale ownership on a cached control");
        frame.Restore();
        cm->OwnerNode=&owner;
        controlRes.IconId=1;
        frame.Begin(&unit,Group,style,plates,240,Name,null,engine);
        engine.Record(frame,Name,440);
        Check(frame.Count==1 && Same(&face,&originalFace) && row.Preserved>0, "gameplay icon stays stock");
        frame.Restore();
        controlRes.IconId=0;

        settings.Mode=2;
        frame.Begin(&unit,Group,style,plates,12000,Name,null,engine);
        engine.Record(frame,Name,12000);
        Check(frame.Count==0 && row.Pending && frame.Potential==2 && row.Unsupported==0,
            "manual review leaves both surfaces unchanged");
        frame.Restore();
        settings.ApprovedWindows=[Name];
        frame.Begin(&unit,Group,style,plates,12100,Name,null,engine);
        engine.Record(frame,Name,12100);
        Check(!row.Pending && frame.Count==2, "approved manual-review window");
        frame.Restore();
        settings.Mode=0;
        ((AtkResNode*)&face)->Height=44;
        ((AtkResNode*)&owner)->Height=44;
        frame.Begin(&unit,Group,style,plates,12200,Name,null,engine);
        Check(frame.Count==1 && frame.Compatible==1 && face.PartsList==&control, "conservative size variation");
        frame.Restore();
        settings.Mode=1;
        frame.Begin(&unit,Group,style,plates,12300,Name,null,engine);
        Check(frame.Count==2 && frame.Compatible==1, "balanced accepted variation");
        frame.Restore();
        settings.Variations=false;
        frame.Begin(&unit,Group,style,plates,12400,Name,null,engine);
        Check(frame.Count==1 && face.PartsList==&control, "variation opt-out");
        frame.Restore();
        settings.Variations=true;
        ((AtkResNode*)&face)->Height=22;
        ((AtkResNode*)&owner)->Height=22;

        settings.DisabledRules=["button"];
        frame.Begin(&unit,Group,style,plates,12500,Name,null,engine);
        Check(frame.Count==1 && Same(&face,&originalFace), "per-rule opt-out");
        frame.Restore();
        settings.DisabledRules=[];
        settings.Textures=false;
        frame.Begin(&unit,Group,style,plates,12600,Name,null,engine);
        Check(frame.Count==1 && Same(&shell,&originalShell), "texture opt-out");
        frame.Restore();
        settings.Textures=true;
        settings.Controls=false;
        frame.Begin(&unit,Group,style,plates,12700,Name,null,engine);
        Check(frame.Count==1 && Same(&face,&originalFace), "control opt-out");
        frame.Restore();
        settings.Controls=true;
        settings.Automatic=false;
        frame.Begin(&unit,Group,style,plates,12800,Name,null,engine);
        Check(frame.Count==0 && Same(&shell,&originalShell) && Same(&face,&originalFace), "automatic off");
        frame.Restore();
        frame.Begin(&unit,new NativeGroup("frames","Catalog",false),style,plates,12900,Name,null,engine);
        Check(frame.Count==1 && frame.AutomaticCount==0 && shell.PartsList!=&window,
            "automatic off retains catalog styling");
        frame.Restore();

        settings.Discovery=false;
        Check(engine.Observe("AnotherWindow","adaptive")==null && engine.Windows.Count==1, "discovery off");
        settings.Discovery=true;
        engine.Paused=true;
        Check(engine.Observe("YetAnotherWindow","adaptive")==null, "pause discovery");
        engine.Paused=false;
        settings.Automatic=true;
        settings.ReportUnsupported=false;
        Set(&unit.UldManager,nodes+3,1);
        frame.Begin(&unit,Group,style,plates,13000,"FutureUnknown",null,engine);
        engine.Record(frame,"FutureUnknown",13000);
        var unknown = engine.Windows["FutureUnknown"];
        Check(frame.Count==0 && unknown.Unsupported==1 && unknown.History.Parts.Count==0,
            "unknown-only window and diagnostics opt-out");
        frame.Restore();
        settings.ReportUnsupported=true;

        // A truncated inventory must never imply complete coverage.
        AtkResNode** large = stackalloc AtkResNode*[4096];
        for (int i=0;i<4096;i++) large[i]=&label;
        large[0]=(AtkResNode*)&owner;
        large[4095]=(AtkResNode*)&extra;
        Set(&unit.UldManager,large,4096);
        settings.Partial=false;
        frame.Begin(&unit,Group,style,plates,14000,Name,null,engine);
        Check(frame.Count==0 && frame.Withheld && Same(&face,&originalFace),
            "resource budget truncation fails closed");
        frame.Restore();

        settings.Partial=true;
        Cache(engine);
        Console.WriteLine($"PASS {checks} adaptive native and recognition checks");
    }

    private static void Cache(Recognition engine)
    {
        var key = new Fit(Hash("ButtonA"),0,0,32,32,120,22,120,22,
            (int)ComponentType.Button,(int)NodeType.NineGrid,(int)Surface.Button,-1);
        Check(engine.Resolve(key)==Confidence.Verified &&
            engine.Resolve(key with { Height=320 })==Confidence.Uncertain &&
            engine.Resolve(key with { Width=0 })==Confidence.Uncertain &&
            engine.Resolve(key with { U=8192 })==Confidence.Uncertain &&
            engine.Resolve(key with { ParentW=18 })==Confidence.Uncertain &&
            engine.Resolve(key with { Sheet=Hash("Unknown") })==Confidence.Unknown, "validate every key");
        engine.Clear(false);
        Check(engine.Cached==0 && engine.Windows.Count>0 && engine.Reused==0, "revalidate preserves inventory");
        engine.Clear(true);
        Check(engine.Windows.Count==0, "clear all");
        string folder=Path.Combine(Path.GetTempPath(),"PrismAdaptive-"+Guid.NewGuid().ToString("N"));
        try
        {
            var options = engine.Options;
            var a = new Recognition(options,"fixture1",folder);
            a.Resolve(key);
            a.Flush(1,true);
            a.Flush(2,true);
            Check(a.Writes==1 && a.Bytes is >0 and <524288, "compact cache, unchanged flush skipped");
            var b = new Recognition(new Settings(),"fixture1",folder);
            Check(b.Cached==1 && b.Resolve(key)==Confidence.Verified && b.Reused==1, "second instance revalidation");
            Check(new Recognition(new Settings { Remember=false },"fixture1",folder).Cached==0,
                "do not load cache when disabled");
            var c = new Recognition(options,"fixture2",folder);
            Check(c.Cached==0 && options.ApprovedWindows.Length==0, "new game version invalidates cache and approvals");
            string file = Directory.GetFiles(folder,"*.json").Single();
            File.WriteAllText(file,"{invalid");
            var bad = new Recognition(new Settings(),"fixture1",folder);
            Check(bad.Cached==0 && bad.Resolve(key)==Confidence.Verified, "corrupt cache recovers with live rules");
            bad.Clear(true);
            Check(!File.Exists(file), "clear persisted recognition");
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder,true); }
    }
}
