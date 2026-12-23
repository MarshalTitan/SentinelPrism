using System.Text.Json;

namespace SentinelPrism;

// Classification never includes artwork, palette, live addresses or values.
// A hit can only short-circuit classification *after* owner and resource checks.
internal enum Confidence : byte { Unknown, Uncertain, Verified, Compatible, Protected }
internal readonly record struct Fit(uint Sheet, ushort U, ushort V, ushort Width, ushort Height,
    ushort W, ushort H, ushort ParentW, ushort ParentH, int Role, int Type, int Face, int Symbol);
internal sealed class Recognition
{
    internal static readonly string[] Rules = ["frame","panel","button","tab","dropdown","rail",
        "check","input","gauge","symbol","stepper","separator"];
    internal static bool Safe(string? name) => name is { Length: > 0 and <= 48 } &&
        name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
    internal static bool Candidate(string name) => Safe(name) && !name.StartsWith('_') &&
        !Coverage.WatchOnly.Contains(name) &&
        !Protected.Any(x => name.Contains(x,StringComparison.OrdinalIgnoreCase));
    private static readonly string[] Protected = ["Hud","Hotbar","ActionBar","CastBar","Target","NamePlate","Chat",
        "LogPanel","Map","Radar","Camera","Cutscene","Movie","Password","Login","Account","Auth","Lobby",
        "Title","CharaMake","Tooltip","ScreenText","Fade","Player","PartyList","Alliance","Cursor","DTR","ImGui"];

    internal sealed class Window(string group)
    {
        internal readonly string Group = group;
        internal string State = "Observed";
        internal long Next, ChangedAfter;
        internal bool Dynamic, Pending, New, Lost;
        internal int Signature;
        internal readonly HashSet<Coverage.Shape> Unresolved=[];
        internal int Applied, Auto, Unsupported, Conflicts, Preserved, Potential, Exact, Variants, Changes;
        internal readonly Coverage.Sample History = new();
        internal int LastHash;
    }
    internal readonly Dictionary<string,Window> Windows = new(StringComparer.Ordinal);
    internal readonly Settings Options;
    internal bool Paused, Login;
    internal string Notice = "";
    private readonly Dictionary<Fit,Confidence> matches = [];
    private readonly string path, build;
    internal int Writes, Bytes, Reused;
    private bool dirty;
    private long nextWrite;
    private readonly HashSet<uint> layouts=[];
    private sealed record Archive(int Version, string Build, Fit[] Matches, uint[] Layouts);
    internal int Cached => matches.Count;

    internal Recognition(Settings settings, string build, string directory = "")
    {
        Options = settings;
        this.build = build;
        settings.Review(build);
        path = directory.Length == 0 ? "" : Path.Combine(directory,"recognition-v2.json");
        if (!settings.Remember || build.Length == 0 || path == "") return;
        try
        {
            if (new FileInfo(path) is not { Exists:true, Length: > 0 and < 524288 }) return;
            var doc = JsonSerializer.Deserialize<Archive>(File.ReadAllBytes(path));
            if (doc is not {Version:2,Matches.Length:<=1536,Layouts.Length:<=1536} || doc.Build != build) return;
            layouts.UnionWith(doc.Layouts);
            // Disk data is untrusted. Recompute every decision using current
            // rules, and still require exact live identity and ownership.
            foreach (var key in doc.Matches)
            {
                var c = NativeDraw.Classify(key);
                if (c is Confidence.Verified or Confidence.Compatible) matches[key] = c;
            }
            Bytes = (int)new FileInfo(path).Length;
        }
        catch { Notice = "Recognition history unavailable. Using live checks."; }
    }

    internal Confidence Resolve(in Fit key)
    {
        if (matches.TryGetValue(key,out var result)) { if (Reused < int.MaxValue) Reused++; return result; }
        result = NativeDraw.Classify(key);
        if (Options.Discovery && !Paused && matches.Count < 1536 && result is Confidence.Verified or Confidence.Compatible)
        {
            matches.Add(key,result);
            dirty = true;
        }
        return result;
    }

    internal void Flush(long now, bool force = false)
    {
        if (!dirty || !Options.Discovery || Paused || !Options.Remember || path == "" || build == "" || !force && now < nextWrite) return;
        nextWrite = now + 120000;
        string file = path + "." + Environment.ProcessId + ".tmp";
        try
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(new Archive(2,build,matches.Keys.ToArray(),layouts.ToArray()));
            if (bytes.Length >= 524288) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(file, bytes);
            File.Move(file,path,true);
            Writes++;
            Bytes = bytes.Length;
            dirty = false;
        }
        catch { Notice = "Could not save recognition cache. Retrying later."; }
        finally { try { File.Delete(file); } catch {} }
    }
    internal void Clear(bool all)
    {
        matches.Clear();
        layouts.Clear();
        if (all) Windows.Clear();
        else foreach (var row in Windows.Values) row.Next = 0;
        dirty = false;
        Reused = 0;
        try { if (path.Length > 0) File.Delete(path); Bytes = 0; }
        catch { Notice = "Local cache file could not be removed."; }
    }
    internal Window? Observe(string name, string group, string? state = null)
    {
        if (Paused || !Options.Discovery) return null;
        if (!Windows.TryGetValue(name, out var row))
        {
            if (!Safe(name) || Windows.Count >= 1536) return null;
            Windows.Add(name,row = new(group));
            row.New = group == "adaptive" && !layouts.Contains(IconArt.PathHash(name));
            if (Options.Notify && row.New) Notice = "New native layout · " + name;
        }
        if (state != null) { row.State = state; row.Auto = row.Applied = 0; row.Pending = false; }
        return row;
    }

    internal void Record(NativeDraw frame, string name, long now)
    {
        var row = Observe(name,frame.GroupId);
        if (row == null) return;
        row.Dynamic = frame.GroupId == "adaptive";
        if (row.Dynamic && frame.Potential>0 && layouts.Count<1536 && layouts.Add(IconArt.PathHash(name))) dirty=true;
        row.Pending = frame.Review && frame.Potential > 0;
        row.Potential = frame.Potential;
        row.Exact = frame.Verified;
        row.Variants = frame.Compatible;
        row.Auto = frame.AutomaticCount;
        int previous = row.Applied;
        row.Applied = frame.Count;
        row.Conflicts = Math.Max(row.Conflicts,frame.Conflicts);
        if (now >= row.Next || row.LastHash != frame.ShapeHash && now >= row.ChangedAfter)
        {
            if (row.LastHash != 0 && row.LastHash != frame.ShapeHash) row.Changes++;
            row.LastHash = frame.ShapeHash;
            row.ChangedAfter = now + 100;
            row.Next = now + Math.Max(1500,Options.Interval*4);
            frame.Inventory(row,Options.ReportUnsupported);
            // Retain a small distinct issue sample across dynamic pages. Ignore
            // positions and timing and never collect labels or field contents.
            int signature=0;
            foreach (var part in row.History.Parts)
            {
                signature=HashCode.Combine(signature,part.Node,part.Sheet,part.W,part.H,part.Kind);
                if(part.Result=="stock" && row.Unresolved.Count<24)
                    row.Unresolved.Add(part with { X=0, Y=0 });
            }
            if (!Options.ReportUnsupported) row.Unresolved.Clear();
            if (!row.Dynamic && row.Signature!=0 && signature!=row.Signature) row.Changes++;
            if (previous>0 && row.Applied==0 && row.Unsupported>0 && !frame.Review && !frame.Withheld) row.Lost=true;
            row.Signature=signature;
        }
        row.State = row.Pending ? "Awaiting approval" : frame.Withheld ? "Partial disabled" :
            row.Conflicts > 0 ? "Conflict" : row.Applied == 0 ? (row.Unsupported > 0 ? "Unsupported" : "Observed only") :
            row.Unsupported > 0 || frame.Framed && frame.Count - frame.Hidden <= 1 ? "Partial" : "Matched · verify visually";
    }
}
