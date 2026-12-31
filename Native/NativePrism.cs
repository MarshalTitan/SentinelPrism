using System.Diagnostics;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.FFXIV.Client.UI;
using GameFramework = FFXIVClientStructs.FFXIV.Client.System.Framework.Framework;

namespace SentinelPrism;

internal sealed unsafe partial class NativePrism : IDisposable
{
    private sealed class Probe(NativeGroup group)
    {
        public readonly NativeGroup Group = group;
        public bool Enabled;
        public long Scans;
        public int Windows, Nodes, Conflicts;
        public NativeGroupStats Previous = new(0, 0, 0, 0, "Off");
        public void Snapshot() => Previous = new(Windows, Nodes, Conflicts, Scans,
            !Enabled ? "Off" : Conflicts > 0 ? "Conflict" : Nodes > 0 ? "Matched" :
            Windows > 0 ? "No safe plate" : Scans > 0 ? "Closed" : "Not seen");
    }

    private readonly record struct Reading(long At, int Replacements, int Tints, int Hidden,
        int Active, int Tabs, int Headings, int Icons, bool Canvas, bool Frame, int Buttons, int Popups, int Insets,
        int Risks,int Corrected,long PendingSince,string Discipline);
    internal readonly Coverage Capture = new();
    internal readonly DeepScan Deep;
    internal readonly Recognition Ledger;
    private readonly HashSet<int> ignored = [];
    private readonly Probe adaptive = new(new("adaptive","New native windows",false));
    internal bool Suspended;
    internal int Builds { get; private set; }
    private int glyphWarm;
    internal int Glyphs => atlas?.Glyphs??0;
    private bool purge;
    internal void ResetCache(bool all)
    {
        Ledger.Clear(all);
        if (all) { Capture.Clear(); Deep.Clear(); ResetReadings(); }
        if (transactions>0) { purge=true; return; }
        ForgetDynamic();
    }
    private void ForgetDynamic()
    {
        purge=false;
        ignored.Clear();
        foreach (string key in byName.Where(p => p.Value == adaptive).Select(p=>p.Key).ToArray()) byName.Remove(key);
    }
    private readonly Dictionary<string, Reading> recent = new(StringComparer.Ordinal);
    internal void AppendDetails(System.Text.StringBuilder text)
    {
        long now = Environment.TickCount64;
        foreach (var (name, entry) in recent)
        {
            long seconds = (now - entry.At) / 1000;
            if (seconds > 120 || !byName.TryGetValue(name,out var current) || !current.Enabled) continue;
            text.AppendLine($"{name} | {seconds}s ago | swaps {entry.Replacements} | tint {entry.Tints} | frame {entry.Frame} | layers removed {entry.Hidden} | insets {entry.Insets} | buttons {entry.Buttons} | popups {entry.Popups} | selected/tabs {entry.Active}/{entry.Tabs} | headings {entry.Headings} | icons {entry.Icons} | protected canvas {entry.Canvas}");
            if (entry.Discipline.Length!=0) text.AppendLine($"Classes/Jobs selector | {entry.Discipline}");
        }
    }

    private readonly Dictionary<string, Probe> byName = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Probe> byGroup = new(StringComparer.Ordinal);
    private readonly IAddonLifecycle addons;
    private readonly IFramework framework;
    private readonly ITextureProvider textures;
    private readonly IPluginLog log;
    private readonly NativeDraw[] frames = [new(), new(), new(), new()];
    private readonly string key;
    private NativeAtlas? atlas;
    private volatile NativeStyle? requested;
    private NativeStyle? active, installed, drawing, delayed;
    private long nextBuild, scans;
    private double total, last, peak;
    private int transactions;
    private bool registered, faulted, quarantine, hadWindows;
    private volatile bool disposed;
    private string status = "Off";
    public string BuildKey => faulted ? "" : key;
    public NativeStats Stats { get; private set; }

    internal NativePrism(IDalamudPluginInterface pi, IAddonLifecycle addons, IGameGui gui,
        IFramework framework, IPluginLog log, ITextureProvider textures, IDataManager data, Settings settings)
    {
        this.addons = addons;
        this.framework = framework;
        this.textures = textures;
        this.log = log;
        key = Identify(pi);
        var directory = pi.GetPluginConfigDirectory();
        Deep = new(data,directory);
        Ledger = new(settings,key,directory);
        byGroup.Add("adaptive",adaptive);
        if (key.Length == 0) status = "Unknown game build or incompatible client structures";
        foreach (var group in NativeCatalog.Groups)
        {
            var probe = new Probe(group);
            byGroup.Add(group.Id, probe);
            foreach (var name in group.Addons) byName.Add(name, probe);
        }
        Publish();
        if (key.Length > 0) framework.Update += Tick;
    }

    // API and layout check against the reviewed Dalamud 15.0.4.3 and 15.0.5.0 headers. BuildKey
    // additionally invalidates saved consent after a game patch or module rebuild.
    internal static bool CompatibleLayout() => sizeof(nint) == 8 && sizeof(GameFramework) == 0x35D8 &&
        sizeof(AddonChatLog) == 0x638 && sizeof(AddonChatLogPanel) == 0x3E8 &&
        sizeof(AtkUnitBase) == 0x238 && sizeof(AtkUldManager) == 0x90 && sizeof(AtkResNode) == 0xC0 &&
        sizeof(AtkComponentNode) == 0xD0 && sizeof(AtkComponentBase) == 0xC0 &&
        sizeof(AtkComponentIcon) == 0x138 && sizeof(AtkComponentDragDrop) == 0x110 &&
        sizeof(AtkComponentButton) == 0xF0 && sizeof(AtkComponentGaugeBar) == 0x1A8 &&
        sizeof(AtkComponentDropDownList) == 0xE0 && sizeof(AtkComponentList) == 0x1B0 && sizeof(AtkComponentListItemRenderer) == 0x1A8 &&
        sizeof(AtkTextureResource) == 0x20 && sizeof(AtkComponentNumericInput) == 0x338 &&
        sizeof(AtkComponentSlider) == 0x100 && sizeof(AtkComponentScrollBar) == 0x140 &&
        sizeof(AtkUldComponentDataSlider) == 0x34 && sizeof(AtkUldComponentDataCheckBox) == 0x1C &&
        sizeof(AtkImageNode) == 0xD0 && sizeof(AtkComponentCheckBox) == 0x110 &&
        sizeof(AtkUldComponentInfo) == 0x18 && sizeof(AtkNineGridNode) == 0xE0 &&
        sizeof(AtkUldPartsList) == 0x10 && sizeof(AtkUldPart) == 0x10 &&
        sizeof(AtkUldAsset) == 0x20 && sizeof(AtkTexture) == 0x18;

    internal static bool KnownHeaders(Version version, string? hash)
    {
        const string prior = "8de5337fa4288a68ff049247619d52a4c92fbaaa";
        const string current = "1f97c64bc2a89ffae4b64cb3eb19551c1b2a708e";
        if (version.Major != 15 || !CompatibleLayout()) return false;
        if (string.IsNullOrWhiteSpace(hash))
            return version == new Version(15, 0, 4, 3) || version == new Version(15, 0, 5, 0);
        int suffix = hash.LastIndexOf("-g", StringComparison.Ordinal);
        if (suffix >= 0) hash = hash[(suffix + 2)..];
        return hash.Length >= 7 && (current.StartsWith(hash, StringComparison.OrdinalIgnoreCase) ||
            prior.StartsWith(hash, StringComparison.OrdinalIgnoreCase));
    }

    private static string Identify(IDalamudPluginInterface pi)
    {
        try
        {
            var info = pi.GetDalamudVersion();
            if (!KnownHeaders(info.Version, info.GitHashClientStructs)) return "";
            var game = GameFramework.Instance();
            if (game == null) return "";
            string version = game->GameVersionString;
            if (version.Length is < 10 or > 48 || version.Any(c => !char.IsAsciiDigit(c) && c != '.')) return "";
            return version + "/" + typeof(AtkUnitBase).Module.ModuleVersionId.ToString("N");
        }
        catch { return ""; }
    }

    public NativeGroupStats GroupStats(string id) => byGroup.TryGetValue(id, out var p)
        ? p.Previous : new(0, 0, 0, 0, "Unknown family");

    public void Apply(NativeStyle style)
    {
        if (disposed || BuildKey.Length == 0) return;
        requested = style.Enabled && (style.PackOnly || style.Groups.Length != 0) ? style : null;
        if (transactions == 0 && framework.IsInFrameworkUpdateThread && requested != null) Sync();
    }

    public void Restore()
    {
        requested = null;
        if (!disposed && framework.IsInFrameworkUpdateThread && transactions == 0) Stop();
    }

    private void Tick(IFramework _)
    {
        if (disposed) return;
        if (transactions != 0)
        {
            // A lifecycle listener did not receive its normal PostDraw. Never
            // dereference a stale address. Keep PreFinalize registered for recovery.
            Fail("Missing native draw completion. Styling disabled. Restart the client.");
            return;
        }
        Sync();
        Publish();
    }

    // Glyph and plate pixels do not depend on the text policy, animation
    // rate or the set of observed addons. Reuse the existing atlas for those.
    internal static bool SameArtwork(NativeStyle a,NativeStyle b) => (a with
    {
        Groups=b.Groups, HudStyles=b.HudStyles, HudOriginal=b.HudOriginal, IntervalMs=b.IntervalMs,
        ReducedMotion=b.ReducedMotion, Speed=b.Speed, ReadableText=b.ReadableText, StrongText=b.StrongText,
        Checks=b.Checks, JobIcons=b.JobIcons, TintHudBorder=b.TintHudBorder, FadeHudBackground=b.FadeHudBackground
    })==b;

    // While a slider is throttled the most recently uploaded plates can
    // still be on screen. Pair their colours with the *current* controls.
    internal static NativeStyle OnExistingMaterial(NativeStyle next,NativeStyle uploaded) => next with
    {
        Tint=uploaded.Tint,Accent=uploaded.Accent,Opacity=uploaded.Opacity,
        Contrast=uploaded.Contrast,Saturation=uploaded.Saturation
    };

    private void Sync()
    {
        var next = requested;
        if (next == null || faulted)
        {
            if (active != null || registered) Stop();
            return;
        }
        if (!ReferenceEquals(next, active))
        {
            active = next;
            foreach (var p in byGroup.Values)
                p.Enabled = NativeCatalog.Eligible(next, p.Group);
            adaptive.Enabled = !Ledger.Login && next.Groups.Any(id => byGroup.TryGetValue(id,out var g) && !g.Group.Hud) &&
                Ledger.Options.Automatic && Ledger.Options.NewWindows;
            if (!registered)
            {
                try
                {
                    registered = true;
                    addons.RegisterListener(AddonEvent.PreFinalize, OnDraw);
                    addons.RegisterListener(AddonEvent.PostDraw, OnDraw);
                    addons.RegisterListener(AddonEvent.PreDraw, OnDraw);
                }
                catch
                {
                    Fail("Native draw callbacks unavailable. Styling stopped.");
                    Stop();
                    return;
                }
            }
        }

        // A new style can be requested continuously while dragging a slider.
        // Group changes take effect on the next draw, without recompiling artwork.
        long now = Environment.TickCount64;
        // A change from HUD-only coverage must not wait for a prior
        // artwork throttle. Keep the backoff after an allocation failure.
        if ((now>=nextBuild || installed!=null && atlas==null && !hadWindows) &&
            !ReferenceEquals(installed,next))
        {
            var old = installed;
            installed = next;
            bool wantsTextures = false;
            foreach (var p in byGroup.Values)
                if (!next.PackOnly && p.Enabled && (!p.Group.Hud || p.Group.Id == "chat" || p.Group.Id == "map" && next.Icons)) { wantsTextures = true; break; }
            if (old == null || hadWindows != wantsTextures || wantsTextures && atlas == null || !SameArtwork(old,next))
            {
                hadWindows = wantsTextures;
                nextBuild = now + Math.Clamp(next.IntervalMs, 100, 2000);
                if (wantsTextures)
                {
                    try
                    {
                        var replacement = new NativeAtlas(next, textures);
                        Retire();
                        atlas = replacement;
                        Builds++;
                        glyphWarm = 0;
                        status = "Native glass textures";
                    }
                    catch
                    {
                        installed = old;
                        nextBuild = now + 5000;
                        status = atlas == null ? "Native tint fallback." : "Allocation failed. Keeping previous artwork.";
                        log.Warning("Prism could not prepare new native plates. Retrying.");
                    }
                }
                else
                {
                    Retire();
                    status = next.PackOnly ? "Pack only · live changes off" : "Native HUD tint";
                }
            }
        }
        if (atlas==null || installed==null || ReferenceEquals(next,installed))
        {
            delayed=null;
            drawing=next;
        }
        else if (!ReferenceEquals(next,delayed))
        {
            delayed=next;
            drawing=OnExistingMaterial(next,installed);
        }
        if (!next.PackOnly && next.Icons && atlas != null)
        {
            try
            {
                if (Ledger.Options.Preload && glyphWarm == 0)
                {
                    atlas.Preload();
                    glyphWarm = 1;
                    atlas.Prepare(textures,24);
                }
                else atlas.Prepare(textures,next.ReducedMotion ? 2 : 5);
            }
            catch { status = "Some icons unavailable. Using original artwork for missing textures."; }
        }
    }

    private void Publish()
    {
        int windows = 0, nodes = 0, conflicts = 0;
        foreach (var p in byGroup.Values)
        {
            windows += p.Windows; nodes += p.Nodes; conflicts += p.Conflicts;
            p.Snapshot();
            p.Windows = p.Nodes = p.Conflicts = 0;
        }
        last = total;
        peak = Math.Max(last, peak);
        total = 0;
        Stats = new(BuildKey.Length > 0, status, windows, nodes, conflicts, last, peak, scans, atlas?.ByteCount ?? 0);
    }

    private void OnDraw(AddonEvent type, AddonArgs args)
    {
        bool sample = type == AddonEvent.PreDraw && !disposed && !faulted && requested != null &&
            Capture.Running && !Capture.Paused && framework.IsInFrameworkUpdateThread;
        if (!sample && (type == AddonEvent.PreDraw ? active?.PackOnly == true : transactions == 0)) return;
        bool begin = type == AddonEvent.PreDraw;
        if (begin && (requested == null || disposed || faulted || Suspended || !framework.IsInFrameworkUpdateThread)) return;
        var name = args.AddonName;
        if (!byName.TryGetValue(name, out var probe))
        {
            if (!begin || Ledger.Login || !adaptive.Enabled && (!Ledger.Options.Discovery || Ledger.Paused) && !sample) return;
            if (sample) Capture.Unlisted(name);
            if (ignored.Contains(StringComparer.Ordinal.GetHashCode(name))) return;
            if (!Recognition.Candidate(name) || byName.Count >= 2048 || !Deep.Known(name))
            {
                if (Coverage.WatchOnly.Contains(name)) Ledger.Observe(name,"protected","Observation only");
                if (ignored.Count < 4096 && Recognition.Safe(name)) ignored.Add(StringComparer.Ordinal.GetHashCode(name));
                return;
            }
            byName[name] = probe = adaptive;
        }
        if (begin)
        {
            bool excluded = Ledger.Options.Excluded.Contains(name);
            if (excluded || !probe.Enabled || active?.PackOnly == true ||
                Ledger.Login && probe.Group.Id != "lobby" && name is not ("SelectYesno" or "SelectOk" or "SelectOkTitle" or "SelectYesNoTextScroll"))
            {
                if (sample) Capture.Disabled(name);
                Ledger.Observe(name,probe.Group.Id,excluded ? "Excluded" : "Not styled by Prism");
                return;
            }
        }
        var addr = args.Addon.Address;
        if (addr == 0) return;
        long start = Stopwatch.GetTimestamp();
        NativeDraw? free = null;
        foreach (var f in frames)
        {
            if (f.Address == 0) { free ??= f; continue; }
            if (f.Address != addr) continue;
            if (type == AddonEvent.PreDraw) { f.Depth++; return; }
            if (type == AddonEvent.PostDraw && f.Depth > 0) { f.Depth--; return; }
            // Includes PreFinalize, which runs before the game destroys nodes.
            End(f, probe);
            total += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            return;
        }
        if (type != AddonEvent.PreDraw || free == null || active == null ||
            !framework.IsInFrameworkUpdateThread) return;

        var unit = (AtkUnitBase*)addr;
        if (!unit->IsReady || !unit->IsVisible) return;
        if (probe == adaptive)
        {
            var identity=unit->Name;
            if (name.Length>=identity.Length || identity[name.Length]!=0) return;
            for(int i=0; i<name.Length; i++) if(identity[i]!=name[i])return;
        }
        transactions++;
        try
        {
            long now = Environment.TickCount64;
            free.Begin(unit, probe.Group, probe.Group.Hud ? active : drawing??active, atlas == null ? null : atlas.Plates, now, args.AddonName,
                atlas == null ? null : atlas.Icons, Ledger);
            if (Ledger.Options.Discovery && !Ledger.Paused)
            {
                try { Ledger.Record(free, name, now); }
                catch { Ledger.Paused = true; log.Warning("Local discovery paused."); }
            }
            atlas?.Request(free.RequestedIcons);
            if (sample && (!probe.Group.Hud || probe.Group.Id is "map" or "chat"))
            {
                try { Capture.Inspect(free, args.AddonName, now); }
                catch { Capture.Stop(); log.Warning("Prism paused local coverage sampling."); }
            }
            long pending=0;
            if (!free.RequestedIcons.Empty)
                pending=recent.TryGetValue(name,out var prior) && prior.PendingSince!=0 && now-prior.At<1200
                    ? prior.PendingSince : now;
            recent[name] = new(now, free.Replaced, free.Count - free.Replaced - free.Hidden,
                free.Hidden, free.ActiveTabs, free.TabsDrawn, free.Headings, free.SymbolsDrawn, free.Canvas, free.Framed,
                free.ButtonsDrawn, free.PopupFrames, free.Insets, free.ContrastRisks,free.AdjustedInk,pending,free.DisciplineStatus);
            probe.Scans++;
            scans++;
            probe.Windows++;
            probe.Nodes += free.Count;
        }
        catch
        {
            End(free, probe);
            Fail("Native inspection failed. Styling stopped.");
        }
        total += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    private void End(NativeDraw frame, Probe probe)
    {
        frame.Restore();
        transactions--;
        probe.Conflicts += frame.Conflicts;
        if (frame.Conflicts > 0 && Ledger.Windows.TryGetValue(frame.LastWindow,out var row))
        {
            row.Conflicts = Math.Max(row.Conflicts,frame.Conflicts);
            row.State = "Conflict";
        }
        if (frame.Detached)
        {
            // A node removed by another listener might still point at our
            // texture. Quarantine this one bounded atlas until client exit;
            // allocating another or freeing its memory here would be unsafe.
            quarantine = true;
            Fail("Background changed during draw. Styling stopped. Restart the client.");
        }
        if (purge && transactions == 0) ForgetDynamic();
        if (disposed && transactions == 0) Stop();
    }

    private void Fail(string reason)
    {
        if (faulted) return;
        faulted = true;
        requested = null;
        status = reason;
        log.Warning(reason);
        Publish();
    }

    private void Retire()
    {
        if (quarantine || atlas == null || transactions != 0) return;
        atlas.Dispose();
        atlas = null;
    }

    private void Stop()
    {
        if (transactions != 0) return; // Restore in the matching PostDraw
        ResetReadings();
        active = installed = drawing = delayed = null;
        nextBuild = 0;
        if (registered)
        {
            registered = false;
            addons.UnregisterListener(OnDraw);
        }
        Retire();
        foreach (var p in byGroup.Values) { p.Enabled = false; p.Windows = p.Nodes = p.Conflicts = 0; }
        if (!faulted && key.Length > 0) status = "Off";
        Publish();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        requested = null;
        if (key.Length > 0) framework.Update -= Tick;
        Deep.Dispose();
        Ledger.Flush(Environment.TickCount64,true);
        if (framework.IsInFrameworkUpdateThread) Stop();
        else _ = framework.RunOnFrameworkThread(Stop);
    }
}
