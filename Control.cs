using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace SentinelPrism;

internal sealed partial class Feature
{
    private const string ControlAddress = "SentinelPrism.Control.v1";
    private Action? unregisterControl;
    private string directory = "";
    private bool checkedUpdate;
    private long nextFlush;
    private int exports;
    private long reportBytes;
    private Recognition? Data => native?.Ledger;
    private DeepScan? Deep => native?.Deep;
    private uint ScanPanel => NativeDraw.FaceColour(Effective.Style());
    private static readonly JsonSerializerOptions Strict = new()
    {
        AllowDuplicateProperties=false, MaxDepth=5, UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow
    };

    private void RegisterControl(IDalamudPluginInterface pi,IFramework framework)
    {
        directory = pi.GetPluginConfigDirectory();
        try
        {
            var ipc=pi.GetIpcProvider<string,string>(ControlAddress);
            ipc.RegisterFunc(request => !disposed && framework.IsInFrameworkUpdateThread ? Control(request) : "");
            unregisterControl=ipc.UnregisterFunc;
        }
        catch { ipcUnavailable = true; }
    }

    private void MonitorCoverage()
    {
        if (native == null) return;
        var deep = native.Deep;
        deep.Tick(economy.Length>0 || paused);
        long now=Environment.TickCount64;
        if (now < nextFlush) return;
        native.Ledger.Flush(now);
        nextFlush = now + 30000;
        if (!checkedUpdate && settings.AfterUpdate && deep.NeedsUpdate(build))
        {
            checkedUpdate=true;
            deep.Start(build,settings.Remember,ifOutdated:true,panel:ScanPanel);
        }
    }

    // Exact allow-list shared by profile snapshots and two-way Hub controls.
    // Patch a detached object and validate it completely before committing.
    private sealed class Options
    {
        public bool PreLogin { get; set; }
        public bool GlobalBeforeLogin { get; set; }
        public bool CharacterAppearance { get; set; }
        public bool RememberLast { get; set; }
        public bool RestoreGlobal { get; set; }
        public bool BackgroundEconomy { get; set; }
        public bool Preload { get; set; }
        public bool Discovery { get; set; }
        public bool Automatic { get; set; }
        public bool NewWindows { get; set; }
        public bool Controls { get; set; }
        public bool Textures { get; set; }
        public bool Variations { get; set; }
        public bool Partial { get; set; }
        public bool AfterUpdate { get; set; }
        public bool Remember { get; set; }
        public bool Notify { get; set; }
        public bool ReportUnsupported { get; set; }
        public bool Combat { get; set; }
        public bool Crowded { get; set; }
        public bool Buttons { get; set; }
        public bool CrystalIcons { get; set; }
        public bool CrystalJobIcons { get; set; }
        public bool ReadableText { get; set; }
        public bool StrongText { get; set; }
        public bool Tabs { get; set; }
        public bool Rails { get; set; }
        public bool Checks { get; set; }
        public bool Panels { get; set; }
        public bool PackOnly { get; set; }
        public bool Sync { get; set; }
        public int CrowdLimit { get; set; }
        public int Interval { get; set; }
        public int Mode { get; set; }
        public string[] Groups { get; set; } = [];
        public Finish Finish { get; set; } = new();
    }
    private Options Snapshot() => new()
    {
        PreLogin=settings.PreLogin,
        GlobalBeforeLogin=settings.GlobalBeforeLogin,
        CharacterAppearance=settings.CharacterAppearance,
        RememberLast=settings.RememberLast,
        RestoreGlobal=settings.RestoreGlobal,
        BackgroundEconomy=settings.BackgroundEconomy,
        Preload=settings.Preload,
        Discovery=settings.Discovery,
        Automatic=settings.Automatic,
        NewWindows=settings.NewWindows,
        Controls=settings.Controls,
        Textures=settings.Textures,
        Variations=settings.Variations,
        Partial=settings.Partial,
        AfterUpdate=settings.AfterUpdate,
        Remember=settings.Remember,
        Notify=settings.Notify,
        ReportUnsupported=settings.ReportUnsupported,
        Combat=settings.Combat,
        Crowded=settings.Crowded,
        Buttons=settings.Buttons,
        CrystalIcons=settings.CrystalIcons,
        CrystalJobIcons=settings.CrystalJobIcons,
        ReadableText=settings.ReadableText,
        StrongText=settings.StrongText,
        Tabs=settings.Tabs,
        Rails=settings.Rails,
        Checks=settings.Checks,
        Panels=settings.Panels,
        PackOnly=settings.PackOnly,
        Sync=settings.Sync,
        CrowdLimit=settings.CrowdLimit,
        Interval=settings.Interval,
        Mode=settings.Mode,
        Groups=settings.EnabledGroups.Order().ToArray(), Finish=Active
    };

    private bool SetOptions(string json, bool restore)
    {
        if (json.Length is < 2 or > 16384) return false;
        var source=JsonSerializer.Deserialize<JsonElement>(json,Strict);
        if (source.ValueKind!=JsonValueKind.Object || !source.EnumerateObject().Any() ||
            restore && (!source.TryGetProperty("Finish",out _) || !source.TryGetProperty("Groups",out _))) return false;
        var target=JsonSerializer.SerializeToNode(Snapshot(),Strict)!.AsObject();
        bool finish=false;
        foreach(var pair in source.EnumerateObject())
        {
            if(!target.ContainsKey(pair.Name) || pair.Value.ValueKind==JsonValueKind.Null) return false;
            if(pair.Name=="Finish")
            {
                if(pair.Value.ValueKind!=JsonValueKind.Object || !pair.Value.EnumerateObject().Any()) return false;
                var appearance=target["Finish"]!.AsObject();
                foreach(var field in pair.Value.EnumerateObject())
                {
                    if(!appearance.ContainsKey(field.Name) || field.Value.ValueKind==JsonValueKind.Null) return false;
                    appearance[field.Name]=JsonNode.Parse(field.Value.GetRawText());
                }
                finish=true;
            }
            else target[pair.Name]=JsonNode.Parse(pair.Value.GetRawText());
        }
        var o=target.Deserialize<Options>(Strict)!;
        if(!o.Finish.Valid || o.Mode is <0 or >2 || o.Interval is <100 or >2000 ||
            o.CrowdLimit is <10 or >150 || o.Groups.Length>NativeCatalog.Groups.Length ||
            o.Groups.Distinct().Count()!=o.Groups.Length || o.Groups.Any(id=>!NativeCatalog.Groups.Any(g=>g.Id==id))) return false;
        settings.PreLogin=o.PreLogin;
        settings.GlobalBeforeLogin=o.GlobalBeforeLogin;
        settings.CharacterAppearance=o.CharacterAppearance;
        settings.RememberLast=o.RememberLast;
        settings.RestoreGlobal=o.RestoreGlobal;
        settings.BackgroundEconomy=o.BackgroundEconomy;
        settings.Preload=o.Preload;
        settings.Discovery=o.Discovery;
        settings.Automatic=o.Automatic;
        settings.NewWindows=o.NewWindows;
        settings.Controls=o.Controls;
        settings.Textures=o.Textures;
        settings.Variations=o.Variations;
        settings.Partial=o.Partial;
        settings.AfterUpdate=o.AfterUpdate;
        settings.Remember=o.Remember;
        settings.Notify=o.Notify;
        settings.ReportUnsupported=o.ReportUnsupported;
        settings.Combat=o.Combat;
        settings.Crowded=o.Crowded;
        settings.Buttons=o.Buttons;
        settings.CrystalIcons=o.CrystalIcons;
        settings.CrystalJobIcons=o.CrystalJobIcons;
        settings.ReadableText=o.ReadableText;
        settings.StrongText=o.StrongText;
        settings.Tabs=o.Tabs;
        settings.Rails=o.Rails;
        settings.Checks=o.Checks;
        settings.Panels=o.Panels;
        settings.PackOnly=o.PackOnly;
        settings.Sync=o.Sync;
        settings.CrowdLimit=o.CrowdLimit;
        settings.Interval=o.Interval;
        settings.Mode=o.Mode;
        settings.EnabledGroups=o.Groups;
        if (!o.RememberLast) settings.LastFinish=null;
        if(current!=0) SelectCharacter(current,activity);
        if(current==0 && o.RestoreGlobal) manual=null;
        if (finish) Edit(o.Finish);
        Changed();
        return true;
    }

    private static readonly string[] Reports = ["all","missing","new","conflicts","changes","performance","review","auto","contrast"];
    private string StatusJson()
    {
        var records=Data?.Windows.Values.ToArray() ?? [];
        var resources=Deep?.Layouts ?? [];
        return JsonSerializer.Serialize(new
        {
            Options=Snapshot(),Groups=NativeCatalog.Groups.Select(g=>new {g.Id,g.Name,g.Hud,Reserved=false}),
            Known=KnownCount(),Observed=records.Length,AutoWindows=records.Count(r=>r.Auto>0),
            AutoParts=records.Sum(r=>r.Auto),Partial=records.Count(r=>r.State=="Partial"),
            Outstanding=records.Count(r=>r.Unsupported>0 || r.Unresolved.Count>0)+resources.Count(x=>x.Missing>0 || x.Issues>0),
            Conflicts=records.Count(r=>r.Conflicts>0),Cached=Data?.Cached??0,Changes=Deep?.Changes.Count??0,
            Deep=Deep?.Running==true,Session=native?.Capture.Running==true,
            Paused=Data?.Paused==true || Deep?.Paused==true,Done=Deep?.Done??0,Total=Deep?.Total??0,
            Scan=ScanStatus(),Performance=Performance(),Message=note,Excluded=settings.Excluded,
            Rules=Recognition.Rules,DisabledRules=settings.DisabledRules,
            Pending=Data?.Windows.Where(p=>p.Value.Pending).Select(x=>x.Key).Take(512).ToArray()??[],
            Approved=settings.ApprovedWindows,Linked=settings.Links.GetValueOrDefault(character,"")
        });
    }

    internal string Control(string request)
    {
        if (disposed || request is not {Length:>0 and <=16400}) return "";
        try
        {
            var fields=request.Split(':',2);
            string value=fields.Length==2 ? fields[1] : "";
            if (fields.Length==2 && (value=="" || fields[0] is not ("set" or "restore" or "report" or "export" or
                "exclude" or "restorewindow" or "include" or "approve" or "revoke" or "allow" or "block" or "link"))) return "";
            switch(fields[0])
            {
                case "status": break;
                case "capture": return JsonSerializer.Serialize(Snapshot(),Strict);
                case "restore": case "set": if (!SetOptions(value,fields[0]=="restore")) return ""; break;
                case "scan": case "audit": ResumeCoverage(); BeginScan(fields[0]=="audit"); break;
                case "deepscan": if (Deep==null) return ""; ResumeCoverage(); Deep.Start(build,settings.Remember,panel:ScanPanel); note=Deep.Status; break;
                case "pause": PauseCoverage(true); break;
                case "resume": ResumeCoverage(); break;
                case "stopscan": native?.Capture.Stop(); Deep?.Stop(); ResumeCoverage(); note="Scan stopped."; break;
                case "clearscan": native?.ResetCache(true); ResumeCoverage(); note="Local scan results and cache cleared."; break;
                case "clearcache": native?.ResetCache(false); note="Component cache cleared."; break;
                case "revalidate": native?.ResetCache(false); ResumeCoverage(); Deep?.Start(build,settings.Remember,panel:ScanPanel); note="Rechecking stock layouts and live components."; break;
                case "contrast":
                    coverageSearch="";
                    SelectReport("contrast");
                    if (Deep is { Running:false } scan && (scan.ContrastBackground!=ScanPanel || scan.NeedsUpdate(build)))
                    {
                        scan.Start(build,settings.Remember,panel:ScanPanel);
                        note=scan.Status;
                    }
                    Go(13); break;
                case "coverage": case "changes": case "missing": SelectReport(fields[0]=="coverage"?"all":fields[0]); Go(13); break;
                case "emergencyauto": settings.Automatic=false; Changed("Automatic changes disabled. Curated windows keep their styles."); Flush(); break;
                case "exclude": case "restorewindow": case "include": case "approve": case "revoke":
                    if (!Recognition.Safe(value)) return "";
                    if (fields[0]=="include") settings.Excluded=settings.Excluded.Where(s=>s!=value).ToArray();
                    else if (fields[0]=="revoke") settings.ApprovedWindows=settings.ApprovedWindows.Where(s=>s!=value).ToArray();
                    else if (fields[0]=="approve")
                    {
                        if (Data?.Windows.GetValueOrDefault(value)?.Pending!=true || settings.ApprovedWindows.Length>=512) return "";
                        settings.ApprovedWindows=settings.ApprovedWindows.Append(value).Distinct().ToArray();
                    }
                    else
                    {
                        if (settings.Excluded.Length>=512 || Data?.Windows.ContainsKey(value)!=true &&
                            !NativeCatalog.Groups.Any(g=>g.Addons.Contains(value)) && Deep?.Known(value)!=true) return "";
                        settings.Excluded=settings.Excluded.Append(value).Distinct().ToArray();
                    }
                    Changed(); break;
                case "allow": case "block":
                    if (!Recognition.Rules.Contains(value)) return "";
                    settings.DisabledRules=fields[0]=="block" ? settings.DisabledRules.Append(value).Distinct().ToArray() :
                        settings.DisabledRules.Where(k=>k!=value).ToArray();
                    Changed(); break;
                case "link": case "unlink":
                    if (character.Length==0) return "";
                    if (fields[0]=="unlink") settings.Links.Remove(character);
                    else if (settings.Presets.ContainsKey(value) && (settings.Links.Count<512 || settings.Links.ContainsKey(character)))
                        settings.Links[character]=value;
                    else return "";
                    SelectCharacter(current,activity);
                    Changed(); break;
                case "report": case "export":
                    var parts=value.Split(':',2);
                    if (!Reports.Contains(parts[0]) || parts.Length>1 && parts[1].Length>64) return "";
                    var text=BuildReport(parts[0],parts.Length>1?parts[1]:"");
                    if (fields[0]=="report") return text.Length>60000 ? text[..59900]+"\nPreview limited. Export for more." : text;
                    if (!ExportReport(parts[0],text)) return "";
                    break;
                default: return "";
            }
            return StatusJson();
        }
        catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException or FormatException or OverflowException)
        { return ""; }
    }
    private void ResumeCoverage()=>PauseCoverage(false);
    private void PauseCoverage(bool pause)
    {
        if (native==null) return;
        native.Ledger.Paused=pause;
        native.Capture.Pause(pause);
        native.Deep.Pause(pause);
    }
}
