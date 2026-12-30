using Dalamud.Bindings.ImGui;
using static SentinelCore.UI.Obsidian;

namespace SentinelPrism;

internal sealed partial class Feature
{
    private void AutomationPage(ref Rows r)
    {
        r.Line("Automatic Theming",Ink,true);
        r.Paragraph("A new window must match a stock game resource. Prism checks the active control before each change. Unrecognized controls keep their original artwork.");
        string[] modes=["Conservative","Balanced","Manual review"];
        for(int i=0;i<modes.Length;i++)
            if(r.Button("recognition"+i,modes[i],i,3,settings.Mode==i?Mint:Silver)) { settings.Mode=i; Changed(); }
        r.Paragraph(settings.Mode switch {0=>"Exact resource and layout matches only.",1=>"Includes validated size and layout variations.",
            _=>"Review new compatible windows in UI Coverage. Enable discovery to collect requests."});
        if(r.Toggle("optAutomatic","Enable automatic theming",settings.Automatic)) { settings.Automatic=!settings.Automatic; Changed(); }
        if(r.Toggle("optNewWindows","Extend to newly discovered native windows",settings.NewWindows)) { settings.NewWindows=!settings.NewWindows; Changed(); }
        if(r.Toggle("optControls","Recognize shared controls",settings.Controls)) { settings.Controls=!settings.Controls; Changed(); }
        if(r.Toggle("optTextures","Recognize shared textures",settings.Textures)) { settings.Textures=!settings.Textures; Changed(); }
        if(r.Toggle("optVariations","Allow compatible variations in Balanced or Review",settings.Variations)) { settings.Variations=!settings.Variations; Changed(); }
        if(r.Toggle("optPartial","Apply independent parts of mixed windows",settings.Partial)) { settings.Partial=!settings.Partial; Changed(); }
        if(r.Toggle("optDiscovery","Discover windows during normal play",settings.Discovery)) { settings.Discovery=!settings.Discovery; Changed(); }
        if(r.Toggle("optAfterUpdate","Rescan after an update if a baseline exists",settings.AfterUpdate)) { settings.AfterUpdate=!settings.AfterUpdate; Changed(); }
        if(r.Toggle("optRemember","Save compact recognition and scan history",settings.Remember)) { settings.Remember=!settings.Remember; Changed(); }
        if(r.Toggle("optNotify","Show discovery notices",settings.Notify)) { settings.Notify=!settings.Notify; Changed(); }
        if(r.Toggle("optReportUnsupported","Include unsupported details in reports",settings.ReportUnsupported)) { settings.ReportUnsupported=!settings.ReportUnsupported; Changed(); }
        r.Line("Resources and client switching",Ink,true);
        if(r.Toggle("optPreload","Preload common icons",settings.Preload)) { settings.Preload=!settings.Preload; Changed(); }
        if(r.Toggle("optBackgroundEconomy","Reduce background animation and uploads",settings.BackgroundEconomy)) { settings.BackgroundEconomy=!settings.BackgroundEconomy; Changed(); }
        r.Line("Login and logout",Ink,true);
        r.Paragraph("Available after Dalamud loads and this game build is approved. Login prompts use the confirmation group. Character links remain private.");
        if(r.Toggle("optPreLogin","Style pre-login dialogs and title controls",settings.PreLogin)) { settings.PreLogin=!settings.PreLogin; Changed(); }
        if(r.Toggle("optGlobalBeforeLogin","Use global appearance before login",settings.GlobalBeforeLogin)) { settings.GlobalBeforeLogin=!settings.GlobalBeforeLogin; Changed(); }
        if(r.Toggle("optCharacterAppearance","Apply character and profile links after login",settings.CharacterAppearance)) { settings.CharacterAppearance=!settings.CharacterAppearance; Changed(); }
        if(r.Toggle("optRememberLast","Remember last selected appearance",settings.RememberLast)) { settings.RememberLast=!settings.RememberLast; if (!settings.RememberLast) settings.LastFinish=null; Changed(); }
        if(r.Toggle("optRestoreGlobal","Restore global appearance after logout",settings.RestoreGlobal)) { settings.RestoreGlobal=!settings.RestoreGlobal; Changed(); }
        r.Line("Automatic rules",Ink,true);
        foreach(var id in Recognition.Rules)
        {
            bool on=!settings.DisabledRules.Contains(id);
            if(r.Toggle("rule."+id,id,on)) Control((on?"block:":"allow:")+id);
        }
        if(r.Button("emergency","Disable automatic theming now",colour:Gold)) Control("emergencyauto");
        if(r.Button("cache","Clear recognition cache",0,2))Control("clearcache");
        if(r.Button("verify","Revalidate",1,2))Control("revalidate");
        if(r.Button("review","View coverage and approvals"))Go(13);
        foreach(string value in settings.Excluded)
            if(r.Button("include."+value,"Include "+value))Control("include:"+value);
        foreach(string value in settings.ApprovedWindows)
            if(r.Button("revoke."+value,"Revoke approval · "+value))Control("revoke:"+value);
    }

    private static string Category(string id) => id switch
    {
        _ when id.StartsWith("AirShip") => "Airships",
        _ when id.StartsWith("Submarine") => "Submersibles",
        _ when id.StartsWith("FreeCompany") || id=="Bank" => "Free Company",
        _ when id.StartsWith("CompanyCraft") => "Company Workshop",
        _ when id.StartsWith("Achievement") => "Achievements",
        _ when id.StartsWith("Fish") => "Fishing",
        _ when id.StartsWith("HudLayout") || id=="_HudLayoutWindow" => "HUD layout",
        _ when id.StartsWith("Housing") => "Housing",
        _ when id.StartsWith("Currency") => "Currency",
        _ when id.StartsWith("Pvp") || id.StartsWith("PvP") => "PvP",
        "TelepotTown" => "Aethernet",
        "ArmouryBoard" => "Armoury Chest",
        _=>Routes.GetValueOrDefault(id, Watch.Contains(id)?"Observation only":"Other discovered interfaces")
    };
    private sealed record Entry(string Name,string Category,Recognition.Window? Live,DeepLayout? Stock,string State)
    {
        internal int Gaps => Math.Max(Live?.Unsupported??0,Live?.Unresolved.Count??0)+(Live?.Conflicts??0)+(Stock?.Missing??0)+(Stock?.Issues??0);
    }
    private long listAt, detailAt;
    private string detailName="";
    private string[] detailLines=[];
    private Entry[] entries=[];
    private void LoadEntries()
    {
        long now=Environment.TickCount64;
        if (now<listAt) return;
        listAt=now+1250;
        var source=Deep?.Layouts.GroupBy(x=>x.Name).ToDictionary(g=>g.Key,g=>g.First())??new();
        var states=NativeCatalog.Groups.SelectMany(g=>g.Addons.Select(n=>(n,s:GroupEnabled(g)?"Structural only":"Not styled by Prism"))).ToDictionary(x=>x.n,x=>x.s);
        entries=states.Keys.Concat(Watch).Concat(source.Keys).Concat(Data?.Windows.Keys.AsEnumerable()??[])
            .Distinct(StringComparer.Ordinal).Select(n=>
            {
                var live=Data?.Windows.GetValueOrDefault(n);
                string status=settings.Excluded.Contains(n)?"Excluded":live?.State??states.GetValueOrDefault(n,
                    Watch.Contains(n)?"Observation only":"Stock layout");
                return new Entry(n,Category(n),live,source.GetValueOrDefault(n),status);
            }).ToArray();
    }
    private bool ShowEntry(Entry row) => (coverageSearch=="" ||
        row.Name.Contains(coverageSearch,StringComparison.OrdinalIgnoreCase) ||
        row.Category.Contains(coverageSearch,StringComparison.OrdinalIgnoreCase) ||
        row.State.Contains(coverageSearch,StringComparison.OrdinalIgnoreCase)) && (reportKind switch
        {
            "auto"=>row.Live?.Potential>0,
            "contrast"=>row.Stock?.ContrastRisks>0,
            "conflicts"=>row.Live?.Conflicts>0,
            "review" or "missing"=>row.Gaps>0 && row.State is not ("Excluded" or "Not styled by Prism" or "Awaiting approval"),
            "changes"=>row.Stock?.Changed==true || row.Stock?.Added==true || row.Live?.Changes>0,
            "new"=>row.Stock?.Added==true || row.Live?.New==true,
            _=>true
        });
    private bool confirmClear;
    private void CoveragePage(ref Rows r)
    {
        LoadEntries();
        var runtime=Data?.Windows.Values.ToArray()??[];
        var stock=Deep?.Layouts??[];
        r.Value("Known identifiers / observed",$"{entries.Length} / {runtime.Length}");
        r.Value("Curated / observation only",$"{Routes.Count} / {Watch.Count}");
        r.Value("Automatic windows / parts",$"{runtime.Count(x=>x.Auto>0)} / {runtime.Sum(x=>x.Auto)}");
        r.Value("Partial / unsupported",$"{runtime.Count(x=>x.State=="Partial")} / {runtime.Count(x=>x.State=="Unsupported")}");
        r.Value("Protected / conflicts",$"{runtime.Sum(x=>x.Preserved)} / {runtime.Count(x=>x.Conflicts>0)}");
        r.Value("New automatic / outstanding",$"{runtime.Count(x=>x.New && x.Auto>0)} / {runtime.Sum(x=>x.Unsupported)}");
        r.Value("Missing textures / visual risks",$"{stock.Sum(x=>x.MissingTextures)} / {stock.Sum(x=>x.Issues)}");
        r.Paragraph(ScanStatus());
        if(Deep?.LastScan is {} date) r.Paragraph($"Last resource scan {date:u} · {Deep.Duration.TotalSeconds:F1}s · {Deep.Changes.Count} changes.");
        if(settings.Notify && Data?.Notice.Length>0)r.Paragraph(Data.Notice);
        if(r.Button("timed","15 min scan",0,3))Control("scan");
        if(r.Button("audit","Session audit",1,3))Control("audit");
        if(r.Button("deep","Deep UI Scan",2,3))Control("deepscan");
        bool pausedScan=Data?.Paused==true;
        if(r.Button("pause",pausedScan?"Resume":"Pause",0,3))Control(pausedScan?"resume":"pause");
        if(r.Button("cancel","Stop scan",1,3))Control("stopscan");
        if(r.Button("clear",confirmClear?"Confirm clear":"Clear scans",2,3))
        {
            if(confirmClear){Control("clearscan");listAt=0;}
            confirmClear=!confirmClear;
        }
        if(r.Button("configure","Automatic Theming and exclusions"))Go(14);
        r.Line("Reports",Ink,true);
        string[] titles=["All definitions","Missing UI","New windows","Conflicts","Changes","Performance","Requires developer review","Automatic matches","Text contrast risks"];
        for(int i=0;i<Reports.Length;i++)
            if(r.Button("report."+i,titles[i],i%2,i==Reports.Length-1?1:2,reportKind==Reports[i]?Mint:Silver))
            {
                if (Reports[i]=="contrast") Control("contrast");
                else SelectReport(Reports[i]);
            }
        if(reportKind=="contrast")
        {
            if(Deep?.Running==true) r.Paragraph(Deep.Paused?"Scan paused. Use Resume to continue.":"Scanning installed layouts. Results update on completion.");
            if(Deep?.HasContrastData==true)
            {
                r.Paragraph($"{stock.Sum(x=>x.ContrastRisks)} potential low-contrast labels in {stock.Count(x=>x.ContrastRisks>0)} layouts. Estimated panel #{Deep.ContrastBackground:X6} at scan time. Live backgrounds may differ.");
                if(!Deep.Running && Deep.ContrastBackground!=ScanPanel)
                    r.Paragraph("Your appearance has changed. Select Text contrast risks to refresh the estimate.");
            }
            else if(Deep?.Running!=true) r.Paragraph("Run Deep UI Scan to check installed layouts.");
        }
        string before=coverageSearch;
        r.Field("coverage.filter",ref coverageSearch,"Filter",64);
        if(before!=coverageSearch) { coveragePage=0; section=""; }
        if(r.Button("copy","Copy report",0,2) || copyPending)
        {
            copyPending=false;
            try { ImGui.SetClipboardText(BuildReport(reportKind,coverageSearch));note="Copied local report. Review before sharing."; }
            catch { note="Clipboard unavailable. Try export."; }
        }
        if(r.Button("save","Export report",1,2)) ExportReport(reportKind,BuildReport(reportKind,coverageSearch));
        if(reportKind=="performance"){r.Paragraph(BuildReport("performance"));return;}
        if(reportKind=="changes")foreach(string line in (Deep?.Changes??[]).Take(20))r.Line(line);
        foreach(var p in (Data?.Windows??new()).Where(p=>p.Value.Pending).Take(12))
            if(r.Button("approve."+p.Key,"Approve · "+p.Key))Control("approve:"+p.Key);
        r.Paragraph("Percentages show observed matches among listed identifiers. A match can be partial. All entries await visual checks.");
        if(r.Toggle("sort",reportKind=="contrast"?"Sort by most contrast risks":"Sort by most gaps",byGaps))byGaps=!byGaps;
        var visible=entries.Where(ShowEntry).ToArray();
        if(section=="")
        {
            foreach(var g in visible.GroupBy(x=>x.Category).OrderBy(g=>g.Key))
            {
                int applied=g.Count(x=>x.Live?.Applied>0),total=g.Count();
                string summary=reportKind=="contrast"
                    ? $"{g.Key} · {g.Sum(x=>x.Stock?.ContrastRisks??0)} potential labels in {total} layouts"
                    : $"{g.Key} · {applied}/{total} ({100d*applied/total:F0}%)";
                if(r.Button("cat."+g.Key,summary))
                {section=g.Key;coveragePage=0;}
            }
            if(visible.Length==0)r.Line("No results in this view.");
            return;
        }
        if(r.Button("back","All categories · "+section)) {section="";return;}
        var matches=visible.Where(x=>x.Category==section);
        var list=(byGaps?matches.OrderByDescending(x=>reportKind=="contrast"?x.Stock?.ContrastRisks??0:x.Gaps):matches.OrderBy(x=>x.Name)).ToArray();
        if(r.Button("prev","Previous",0,2))coveragePage--;
        if(r.Button("next","Next",1,2))coveragePage++;
        coveragePage=Math.Clamp(coveragePage,0,Math.Max(0,(list.Length-1)/12));
        r.Line($"Page {coveragePage+1} · {list.Length} windows");
        foreach(var row in list.Skip(coveragePage*12).Take(12))
        {
            string n=row.Name;
            string finding=reportKind=="contrast"?row.Stock?.ContrastRisks+" contrast risks":row.Gaps+" gaps";
            if(r.Button("inspect."+n,n+" · "+row.State+" · "+finding))expanded=expanded==n?"":n;
            if(expanded!=n)continue;
            bool off=settings.Excluded.Contains(n);
            if(!n.StartsWith("ULD_") && !Watch.Contains(n) && r.Button("restore."+n,off?"Allow styling":"Restore and exclude"))
            { Control((off?"include:":"restorewindow:")+n);listAt=0; }
            if(row.Live is {} info)
                r.Paragraph($"{info.Applied} applied · {info.Exact} verified · {info.Variants} compatible · {info.Preserved} protected · {info.Conflicts} conflicts");
            if(row.Live?.Pending==true && r.Button("approveRow."+n,"Approve this window"))Control("approve:"+n);
            if(detailName!=n || detailAt<Environment.TickCount64)
            {
                detailName=n;
                detailAt=Environment.TickCount64+1500;
                detailLines=BuildReport(reportKind,n).Split('\n').Skip(3).Take(36).ToArray();
            }
            foreach(var piece in detailLines) r.Paragraph(piece);
        }
    }
}
