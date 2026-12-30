using SentinelPrism;
using System.Buffers.Binary;
using System.Text;

internal static class DeepChecks
{
    private static void Check(bool value, string label)
    {
        if (!value) throw new InvalidOperationException("Deep scan · " + label);
    }

    // Small synthetic stock-format fixture. The two text values are opaque
    // identifiers, one button uses a known atlas and one a new resource.
    private static byte[] Fixture(int width = 24)
    {
        byte[] result = new byte[1024];
        void Str(int at, string value) => Encoding.ASCII.GetBytes(value).CopyTo(result,at);
        void I(int at,int value) => BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(at),value);
        void S(int at,int value) => BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(at),(ushort)value);
        void Node(int at,int id,int type)
        {
            I(at,id); I(at+4,1); I(at+20,type); S(at+24,112);
            S(at+48,width); S(at+50,24); result[at+70]=128; result[at+84]=255;
        }
        Str(0,"uldh0100"); I(8,16); I(12,564);
        Str(16,"atkh0100"); I(24,36); I(28,164); I(32,216);
        Str(52,"ashd0101"); I(60,2);
        I(68,1); Str(72,"ui/uld/ButtonA.tex");
        I(124,2); Str(128,"ui/uld/Unseen.tex");
        Str(180,"tphd0100"); I(188,1); I(196,4); I(200,2);
        I(208,1); S(216,24); S(218,24);
        I(220,2); S(228,24); S(230,24);
        Str(232,"cohd0100"); I(240,1);
        I(248,1001); result[255]=1; I(256,2); S(260,240); S(262,16);
        Node(264,5,4); I(352,4);
        Node(376,6,2); I(464,4); I(468,1);
        Str(564,"atkh0100"); I(588,36);
        Str(600,"wdhd0100"); I(608,1); I(616,12); S(628,3); S(630,352);
        Node(632,7,1001);
        Node(744,8,3); I(836,255); Node(856,9,3); I(948,255);
        return result;
    }

    private sealed class Source : IDeepSource
    {
        public byte[] Data = Fixture();
        public byte[]? First;
        public Action<CancellationToken>? OnColours;
        public int Traversals;
        public int Calls, Copies = 1;
        public ulong Hash = 1;
        public bool Exists(string path) { Calls++; return path == "ui/uld/Shop.uld"; }
        public DeepTexture Texture(string key, CancellationToken token) => new(Hash,256,256,false);
        public IReadOnlyDictionary<uint,uint> Colours(CancellationToken token)
        {
            OnColours?.Invoke(token);
            return new Dictionary<uint,uint>();
        }
        public IEnumerable<DeepTarget> Targets(CancellationToken token)
        {
            Traversals++;
            yield return new(1, "Shop", "ui/uld/Shop.uld", ()=>First ?? Data,true);
            for (uint i=1; i<=Copies; i++) yield return new(i,$"ULD_{i:X8}", $"ui/uld/#{i:X8}", ()=>Data,false);
        }
    }
    private static void Complete(DeepScan scan)
    {
        for (int i=0; i<3000 && scan.Running; i++) { scan.Tick(); Thread.Sleep(2); }
        Check(!scan.Running,"bounded completion");
    }

    internal static void Run()
    {
        var legacy=Fixture();
        legacy[8]=0; // original 16-byte header position
        legacy[59]=(byte)'0'; // ashd0100, before the 4-byte theme support field
        Array.Copy(legacy,124,legacy,120,52);
        legacy[608]=0; // UldFile reads the widget regardless of wdhd count
        var reader = new DeepReader(_=>new(1,256,256,false),new Dictionary<uint,uint>());
        Check(reader.Read("Shop","ui/uld/Shop.uld",legacy) is { Nodes:5, Matched:1, Missing:1 },
            "original asset stride, part sources and widget payload");
        // Two UIColor indices, one unavailable. A missing index must
        // not be interpreted as an RGBA value or manufacture a warning.
        var palette=Fixture();
        palette[744+108]=2;
        palette[856+108]=2;
        BinaryPrimitives.WriteUInt32LittleEndian(palette.AsSpan(744+92),61);
        BinaryPrimitives.WriteUInt32LittleEndian(palette.AsSpan(856+92),62);
        var paletteReader=new DeepReader(_=>new(1,256,256,false),
            new Dictionary<uint,uint>{{61,0x171717ff}},panel:0x131313);
        var paletteResult=paletteReader.Read("Shop","ui/uld/Shop.uld",palette);
        Check(paletteResult.ContrastRisks==1 && paletteResult.ContrastExamples.Single().Contains("text 8"),
            "resolve stock UI colour references and skip unknown keys");
        byte[] crossed = Fixture();
        crossed[60]=3;
        bool rejected=false;
        try { new DeepReader(_=>new(1,256,256,false),new Dictionary<uint,uint>())
            .Read("Shop","ui/uld/Shop.uld",crossed); }
        catch (InvalidDataException) { rejected=true; }
        Check(rejected,"malformed asset count cannot run into the parts table");
        string root = Path.Combine(Path.GetTempPath(),"prism-scan-" + Guid.NewGuid().ToString("N"));
        var input = new Source();
        try
        {
            using (var scan = new DeepScan(input,root))
            {
                Check(!scan.Known("../../tmp") && !scan.Known("ULD_1234") && !scan.Known("New") && !scan.Known("New")
                    && scan.Known("Shop") && scan.Known("Shop") && input.Calls == 2,"stock paths only and negative cache");
                scan.Start("a");
                using (var other = new DeepScan(input,root))
                {
                    other.Start("a");
                    Check(!other.Running,"second client does not duplicate active disk scan");
                }
                Complete(scan);
                Check(scan.Layouts.Count == 1 && scan.Layouts.Single() is { Matched:1, Missing:1, Components:1, Nodes:5, Issues:>=4 },
                    "bounded ULD parser, duplicate identity, mixed controls, overlap and contrast");
                Check(scan.Writes == 1 && scan.Bytes < 256 && !scan.NeedsUpdate("a") && scan.NeedsUpdate("b"),"one compact baseline");
                Check(scan.Report("review").Contains("unseen.tex") && !scan.Report("review").Contains("candidate, destination") &&
                    scan.Report("all").Contains("buttona.tex"),"review filters resolved nodes");
                string risks=scan.Report("contrast");
                Check(scan.HasContrastData && scan.Layouts.Single().ContrastRisks==2 &&
                    risks.Contains("Shop · 2 candidates") && risks.Contains("text 9") &&
                    !risks.Contains("unseen.tex") && !risks.Contains("overlap") &&
                    !scan.Report("contrast","Other").Contains("Shop"),"contrast report stays focused and filterable");
                scan.Start("a"); Complete(scan);
                Check(scan.Writes==1 && scan.Changes.Count==0,"unchanged summary does not write again");
                scan.Start("a",panel:0xffffff); Complete(scan);
                Check(scan.HasContrastData && scan.ContrastBackground==0xffffff &&
                    scan.Report("contrast").Contains("0 labels in 0 layouts") &&
                    scan.Layouts.Single().ContrastRisks==0 && scan.Writes==1 && scan.Changes.Count==0,
                    "white panel leaves black labels alone without invalidating a stock baseline");
            }
            using (var scan = new DeepScan(input,root))
            {
                Check(scan.NeedsUpdate("b") && scan.Layouts.Count==1 && !scan.Known("ULD_00000001"),"versioned anonymous cache");
                Check(!scan.HasContrastData && scan.Report("contrast").Contains("Run Deep UI Scan"),
                    "anonymous cache never reports a false zero");
                using var watcher = new DeepScan(input,root);
                input.Data = Fixture(19); input.Copies = 2; input.Hash = 2;
                scan.Start("b"); Complete(scan);
                int before=input.Traversals;
                watcher.Start("b",true,true);
                Check(!watcher.Running && !watcher.NeedsUpdate("b") && watcher.Layouts.Count==2 &&
                    watcher.Writes==0 && input.Traversals==before,"refresh another client's newer baseline under the lease");
                Check(scan.Changes.Count == 2 && scan.Report("changes").Contains("dimensions") &&
                    scan.Report("changes").Contains("textures") && scan.Layouts.Count(x=>x.Added)==1,"update comparisons");
                input.Copies = 1;
                scan.Start("c"); Complete(scan);
                Check(scan.Report("changes").Contains("unavailable"),"removed UI");
                input.Data = Fixture();
                input.Data[60]=255; input.Data[61]=255;
                scan.Start("d"); Complete(scan);
                Check(scan.Layouts.Single().Incomplete && scan.Writes==2 && scan.NeedsUpdate("d"),
                    "malformed ULD cannot overwrite baseline");
                input.First = input.Data; input.Data=Fixture(); input.Copies=2;
                scan.Start("d"); Complete(scan);
                Check(scan.Writes==3 && scan.Layouts.Count(x=>x.Incomplete)==1,
                    "a valid addition is remembered even alongside malformed resources");
                scan.Start("d"); Complete(scan);
                Check(scan.Writes==3,"do not rewrite unchanged partial results");
                using (var restored = new DeepScan(input,root))
                {
                    input.First = Fixture(19);
                    restored.Start("d"); Complete(restored);
                    Check(restored.Layouts.Count==2 && restored.Changes.Count==0 && restored.Writes==0,
                        "first resource retains its last known signature across a malformed update");
                }
                input.First=null;
                scan.Clear();
                Check(scan.Layouts.Count == 0 && scan.Bytes==0,"clear results and cache");
            }
            using (var scan = new DeepScan(input,root))
            {
                input.Copies = 2000; input.Data = Fixture();
                scan.Start("f",false); scan.Pause(true);
                Check(scan.Paused,"pause");
                scan.Pause(false); scan.Stop();
                Check(!scan.Running && scan.Writes==0 && scan.Layouts.Count==0,"cancel retains no partial scan");
            }
            using (var entered = new ManualResetEventSlim())
            using (var finished = new ManualResetEventSlim())
            {
                var waiting = new Source { OnColours = token =>
                {
                    entered.Set();
                    try { token.WaitHandle.WaitOne(3000); }
                    finally { finished.Set(); }
                }};
                using (var scan = new DeepScan(waiting,root))
                {
                    scan.Start("g");
                    Check(entered.Wait(3000),"worker reached colour metadata phase");
                }
                Check(finished.Wait(1000) && waiting.Traversals==0,
                    "disposal cancels the current phase before further data service calls");
            }
            Console.WriteLine("PASS Prism stock ULD reader, changes, partial controls, cache, cancellation and privacy");
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root,true); }
    }
}
