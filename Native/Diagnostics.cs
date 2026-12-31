using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using System.Text.Json;
using static SentinelCore.UI.Obsidian;

namespace SentinelPrism;

internal readonly record struct UiHealth(int Schema,bool Enabled,string Theme,int Detected,
    int FullyThemed,int Partial,int Unsupported,int ContrastRisks,int ResourceIssues,
    int CorrectedCaptions,string LastIssue)
{
    internal static UiHealth Empty(bool enabled,string theme) => new(1,enabled,theme,0,0,0,0,0,0,0,"");

    // Complete refers only to measured surfaces. A frame or a disabled scan
    // cannot certify an entire addon. Uninspected content stays partial.
    internal static int Coverage(int applied,bool inventoried,bool partial,int risks,bool waiting) =>
        applied<=0 ? 0 : !inventoried || partial || risks>0 || waiting ? 1 : 2;
}

internal sealed unsafe partial class NativePrism
{
    private string lastIssue="";
    private string lastIssueWindow="",lastIssueKind="";
    private void RememberIssue(string addon,string kind)
    {
        if (addon==lastIssueWindow && kind==lastIssueKind) return;
        lastIssueWindow=addon; lastIssueKind=kind;
        lastIssue=addon.Length==0 ? kind : addon+" · "+kind;
    }

    internal UiHealth Health(string theme,long now)
    {
        if (active==null || requested==null || Suspended || active.PackOnly || faulted || disposed)
            return UiHealth.Empty(false,theme);
        int full=0, partial=0, unsupported=0, risks=0, corrected=0;
        int resources=(hadWindows && atlas==null || status.StartsWith("Allocation failed",StringComparison.Ordinal) ||
            status.StartsWith("Some icons unavailable",StringComparison.Ordinal)) ? 1 : 0;
        long latest=0;
        string source="",problem="";
        foreach (var (addon,reading) in recent)
        {
            if (now-reading.At is <0 or >1200 || !byName.TryGetValue(addon,out var group) || !group.Enabled ||
                Ledger.Options.Excluded.Contains(addon)) continue;
            Ledger.Windows.TryGetValue(addon,out var row);
            bool scanned=Ledger.Options.Discovery && !Ledger.Paused && row!=null && row.Next>now;
            bool missing=reading.PendingSince>0 && now-reading.PendingSince>=1200;
            if (missing) resources++;
            int applied=reading.Replacements+reading.Tints;
            int level=UiHealth.Coverage(applied,scanned,reading.Canvas || row?.Unsupported>0 ||
                row?.Pending==true || row?.Lost==true || row?.Conflicts>0 || (reading.Frame && applied<=1),
                reading.Risks,reading.PendingSince>0);
            switch(level)
            {
                case 2: full++; break;
                case 1: partial++; break;
                default: unsupported++; break;
            }
            risks+=reading.Risks;
            corrected+=reading.Corrected;
            if (reading.At<=latest || group==adaptive || group.Group.Hud) continue;
            var kind=reading.Risks>0 ? "Text contrast" : missing ? "Pending artwork" :
                row?.Conflicts>0 ? "Draw conflict" : row?.Lost==true ? "Changed layout" :
                row?.Unsupported>0 ? "Unmatched surface" : "";
            if (kind.Length>0)
            {
                source=addon;
                problem=kind;
                latest=reading.At;
            }
        }
        // Only built-in allow-list names and fixed categories can cross IPC.
        if (latest>0) RememberIssue(source,problem);
        else if (resources>0) RememberIssue("","Theme resources");
        return new(1,true,theme,full+partial+unsupported,full,partial,unsupported,risks,resources,corrected,lastIssue);
    }

    internal string? LastDisciplineStatus()
    {
        long now=Environment.TickCount64;
        if (recent.TryGetValue("CharacterClass",out var page) && now-page.At<=120000 && page.Discipline.Length>0)
            return page.Discipline;
        if (recent.TryGetValue("Character",out var host) && now-host.At<=120000 && host.Discipline.Length>0)
            return host.Discipline;
        return null;
    }

    internal void ResetReadings()
    {
        recent.Clear();
        lastIssue=lastIssueWindow=lastIssueKind="";
    }
}

internal sealed partial class Feature
{
    internal const string HealthChannel="Sentinel.SentinelPrism.NativeDiagnostics.v1";
    private Action? unregisterHealth;
    private Func<bool>? openRewind;
    private UiHealth health;
    private long nextHealth;
    private string? healthJson;
    private UiHealth ReadHealth()
    {
        long now=Environment.TickCount64;
        var selected=Effective.Theme;
        if (now<nextHealth && selected==health.Theme && Enabled && !paused) return health;
        nextHealth=now+250;
        var updated=Enabled && !paused && native!=null ? native.Health(selected,now) : UiHealth.Empty(false,selected);
        if (updated!=health) { health=updated; healthJson=null; }
        return health;
    }
    internal string HealthJson()
    {
        var state=ReadHealth();
        return healthJson??=JsonSerializer.Serialize(state);
    }
    private void ConnectHealth(IDalamudPluginInterface pi,IFramework framework)
    {
        try
        {
            var provider=pi.GetIpcProvider<string>(HealthChannel);
            provider.RegisterFunc(()=>!disposed && framework.IsInFrameworkUpdateThread ? HealthJson() : "");
            unregisterHealth=provider.UnregisterFunc;
        }
        catch { ipcUnavailable=true; }
        openRewind=()=>pi.GetIpcSubscriber<string,bool>("SentinelRewind.Report.v1").InvokeFunc("SentinelPrism");
    }

    private void NativeHealth(ref Rows r)
    {
        var d=ReadHealth();
        r.Line("Native UI Diagnostics",Mint,true);
        r.Value("Detected windows",d.Enabled ? d.Detected.ToString() : "Live styling inactive");
        r.Value("Fully themed / partial",$"{d.FullyThemed} / {d.Partial}");
        r.Value("Unsupported",d.Unsupported.ToString());
        r.Value("Contrast risks / corrected",$"{d.ContrastRisks} / {d.CorrectedCaptions}",d.ContrastRisks>0 ? Gold : Mint);
        r.Value("Resource warnings",d.ResourceIssues.ToString(),d.ResourceIssues>0 ? Gold : Muted);
        if (d.Enabled && native?.LastDisciplineStatus() is { } selector)
            r.Value("Last Classes/Jobs selector",selector);
        if (native?.Deep is { Layouts.Count:>0 } deep)
            r.Value("Missing stock textures",deep.Layouts.Sum(x=>x.MissingTextures).ToString());
        if (r.Button("compareContrast","Check installed layouts")) Control("contrast");
        r.Paragraph("Last issue · "+(d.LastIssue.Length==0 ? "None detected" : d.LastIssue));
        r.Paragraph("Counts cover recently drawn, enabled windows. Fully themed means all sampled surfaces matched. Check the result in game. Contrast is estimated from the material and text opacity.");
        if (r.Button("reportNative","Report UI Issue",0,2,Mint,"Open a local Rewind preview. No automatic export."))
        {
            bool opened=false;
            try { opened=openRewind?.Invoke()==true; } catch {}
            note=opened ? "Rewind requested. Review the local capture before sharing." :
                "Rewind unavailable. Use Copy diagnostics for a local summary.";
        }
        if (r.Button("copyNative","Copy diagnostics",1,2))
        {
            try { Dalamud.Bindings.ImGui.ImGui.SetClipboardText(HealthJson()); note="Technical counts copied. No mail content."; }
            catch { note="Clipboard unavailable."; }
        }
    }
}
