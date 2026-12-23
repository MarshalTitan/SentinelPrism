using System.Text;

namespace SentinelPrism;

internal sealed partial class Feature
{
    private string reportKind = "all", coverageSearch = "", section = "", expanded = "";
    private int coveragePage;
    private bool byGaps;
    private void SelectReport(string kind)
    {
        reportKind = kind;
        coveragePage=0;
        expanded=section="";
    }
    private static readonly Dictionary<string,string> Routes = NativeCatalog.Groups
        .SelectMany(g=>g.Addons.Select(a=>(Addon:a,Group:g.Name))).ToDictionary(k=>k.Addon,k=>k.Group);
    private static readonly HashSet<string> Watch = new(Coverage.WatchOnly,StringComparer.Ordinal);
    private int KnownCount() => Routes.Keys.Concat(Watch).Concat(Data?.Windows.Keys.AsEnumerable() ?? [])
        .Concat(Deep?.Layouts.Select(x=>x.Name) ?? []).Distinct(StringComparer.Ordinal).Count();
    private string ScanStatus() => $"{Deep?.Summary ?? "Scan unavailable"} · "+
        (Data?.Paused==true ? "paused" : native?.Capture.Running==true ? native.Capture.Summary :
            settings.Discovery && Enabled ? "live discovery" : "monitor idle");
    private string Performance() => $"CPU draw callbacks {Stats.ScanMs:F3} ms · peak {Stats.PeakMs:F3} ms · " +
        $"atlas {Stats.TextureBytes/1048576d:F2} MiB · {native?.Builds??0} builds · {native?.Glyphs??0} icons · {Data?.Cached??0} cached";
    internal string BuildReport(string kind,string filter="")
    {
        var b=new StringBuilder();
        var ledger=Data;
        b.AppendLine($"Prism · {(kind=="review"?"Requires Developer Review":kind)} · game {build.Split('/')[0]}");
        b.AppendLine($"Known identifiers {KnownCount()} · curated {Routes.Count} · observation only {Watch.Count} · runtime {ledger?.Windows.Count??0}");
        b.AppendLine("Stock and runtime samples only. All matches await visual verification. No game text collected.");
        if(kind is "all" or "performance")
        {
            b.AppendLine(Performance());
            b.AppendLine($"Managed heap (whole process) {GC.GetTotalMemory(false)/1048576d:F1} MiB · cache hits {ledger?.Reused??0}");
            b.AppendLine($"Recognition {ledger?.Bytes??0} bytes / {ledger?.Writes??0} writes · exports {exports}, last {reportBytes} bytes · {ScanStatus()}");
            b.AppendLine("Texture bytes are allocated image payloads. Driver overhead and GPU timing unavailable.");
        }
        bool Find(string name)=>name.Contains(filter,StringComparison.OrdinalIgnoreCase);
        if (ledger!=null && kind!="performance")
        {
            foreach (var (name,r) in ledger.Windows.OrderByDescending(p=>p.Value.Conflicts+p.Value.Unsupported))
            {
                if(!Find(name) && !Find(r.Group)) continue;
                if(kind is "review" or "missing" && (r.Conflicts==0 && (r.Unsupported==0 && r.Unresolved.Count==0 || !settings.ReportUnsupported) ||
                    r.State is "Excluded" or "Disabled or reserved" or "Awaiting approval")) continue;
                if(kind=="auto" && r.Auto==0 && r.Potential==0 || kind=="conflicts" && r.Conflicts==0 ||
                   kind=="changes" && r.Changes==0 || kind=="new" && !r.New) continue;
                if(b.Length>320000) { b.AppendLine("Live sample limited. Filter by layout.");break; }
                b.AppendLine($"{name} ({r.Group}) {r.State} · applied {r.Applied}, automatic {r.Auto}, verified {r.Exact}, compatible {r.Variants}, protected {r.Preserved}, unknown/uncertain {r.Unsupported}, conflicts {r.Conflicts}, live changes {r.Changes}");
                if (r.Conflicts>0) b.AppendLine("  Resource or colour changed during draw. Check other UI modifications.");
                if (r.Lost) b.AppendLine("  Match lost. Check for a changed page, replacement failure or incompatible source.");
                foreach(var p in r.History.Parts.Where(p=>p.Result!="stock").Concat(r.Unresolved))
                {
                    bool stock=p.Result=="stock";
                    if(stock && !settings.ReportUnsupported || !stock && kind is "review" or "missing" or "conflicts") continue;
                    var reason=!stock?p.Result:p.Sheet==0?"No safe resource or unsupported hierarchy":
                        NativeDraw.DeepRule(p.Sheet)==""?"Unknown resource":"Uncertain layout, inactive option or incompatible source crop";
                    b.AppendLine($"  {p.Scope}.{p.Node} {p.Kind} {p.Sheet:X8} p{p.Part} [{p.U},{p.V},{p.Width},{p.Height}] {p.W}x{p.H} -> {(stock?"original":$"{p.W}x{p.H}")} · {reason}");
                }
            }
        }
        if(kind=="all")
        {
            if(filter=="") native?.Capture.Append(b);
            foreach(var group in NativeCatalog.Groups)
                b.AppendLine($"{group.Name} · {(settings.Groups.Contains(group.Id)?hud && Settings.Reserved(group.Id)?"reserved":"structural":"off")} · {string.Join(" ",group.Addons.Where(Find))}");
            b.AppendLine("Observation only · "+string.Join(" ",Watch.Where(Find)));
        }
        if(kind!="auto" && (settings.ReportUnsupported || kind is not ("review" or "missing"))) b.Append(Deep?.Report(kind,filter));
        return b.ToString();
    }
    private bool ExportReport(string kind,string text)
    {
        if(directory.Length==0 || !Reports.Contains(kind)) return false;
        try
        {
            string folder=Path.Combine(directory,"Reports");
            Directory.CreateDirectory(folder);
            string path=Path.Combine(folder,"prism-"+kind+".txt");
            File.WriteAllText(path,text);
            reportBytes=Encoding.UTF8.GetByteCount(text);
            exports++;
            note="Saved in Prism → Reports · "+Path.GetFileName(path);
            return true;
        }
        catch { note="Could not save the report. Try Copy."; return false; }
    }
}
