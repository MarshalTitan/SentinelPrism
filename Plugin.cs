using System.Runtime.InteropServices;
using System.Text.Json;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using SentinelCore.UI;
using SentinelCore.Ipc;

namespace SentinelPrism;

public sealed class Plugin : IDalamudPlugin
{
    private readonly Feature feature;
    private readonly SentinelHost host;

    public Plugin(IDalamudPluginInterface pi, ICommandManager commands, IFramework framework,
        IClientState client, IPlayerState player, ICondition condition, IObjectTable objects,
        IAddonLifecycle addons, IGameGui gui, ITextureProvider textures, IPluginLog log, IDataManager data)
    {
        var settings = pi.GetPluginConfig() as Settings ?? new();
        settings.Repair();
        var native = new NativePrism(pi, addons, gui, framework, log, textures, data, settings);
        feature = new(settings, () => pi.SavePluginConfig(settings), native);
        feature.PackServices(pi, data);
        try
        {
            host = new SentinelHost(pi, commands, "SentinelPrism", "Sentinel Prism", "/sprism",
                settings, feature.SaveSoon, feature.Pages, feature.Draw, () => {}, feature.Command, feature.Summary);
            try { feature.Connect(pi, commands, framework, client, player, condition, objects, textures, host.Reveal); }
            catch { host.Dispose(); throw; }
        }
        catch { feature.Dispose(); throw; }
    }

    public void Dispose() { try { host.Dispose(); } finally { feature.Dispose(); } }
}

internal sealed partial class Feature : IDisposable
{
    private readonly Settings settings;
    private readonly Action save;
    private readonly NativePrism? native;
    private long saveAt, nextCheck, nextBackground, nextCrowd, recentlyOpen;
    private bool dirty = true, disposed, saveFailed, hud, mods, hub, paused, crowded, ipcUnavailable;
    private string economy = "", note = "", character = "", activity = "", profileKey = "", profileName = "", linked = "";
    private string build = "";
    private ThemeSpec? palette;
    private Action? show, unregister, unregisterPalette, detach, openHub;
    private bool copyPending, paletteUnavailable;
    internal string Palette()
    {
        if (disposed || !Enabled || native != null && native.BuildKey.Length == 0) return "";
        var chosen = Effective;
        return FormattableString.Invariant($"{chosen.Tint:X6}|{chosen.Accent:X6}|{(economy.Length == 0 ? chosen.Quality : 0)}");
    }
    private ITextureProvider? textures;
    private Finish? manual;
    private int previewIndex;
    private Finish? preview;
    private static readonly string[] names = Finish.Themes.Select(t => t.Theme).ToArray();
    private static readonly string[] activities = ["Field", "Duty", "Crafting", "Gathering", "PvP"];

    internal Feature(Settings s, Action persist, NativePrism? runtime = null)
    {
        settings = s;
        save = persist;
        native = runtime;
        CheckBuild(native?.BuildKey ?? "");
    }
    private bool Approved => build.Length > 0 && build == settings.ApprovedBuild;
    private bool Enabled => settings.Enabled && Approved;
    internal void CheckBuild(string? value)
    {
        build = value ?? "";
        if (!Approved && settings.Enabled) Disable(true);
    }
    private Finish Active => manual ?? settings.Presets.GetValueOrDefault(linked) ?? (current == 0 && settings.PreLogin && !settings.GlobalBeforeLogin && settings.RememberLast ? settings.LastFinish : null) ?? settings.Base;
    // Embedded controls borrow Hub's chrome. The game's native palette, exported
    // presets and linked HUD colours still belong to Prism.
    private ThemeSpec Shell => Appearance.OwnerManaged ? Appearance.OwnerCurrent :
        ThemeSpec.BuiltIns[(uint)settings.Theme < ThemeSpec.BuiltIns.Count ? settings.Theme : Obsidian.Theme];
    private Finish Effective => settings.Sync ? Active.WithPalette(Shell) : Active;
    private NativeStats Stats => native?.Stats ?? new(false, "No game client", 0,0,0,0,0,0);
    private string Warning =>
        saveFailed ? "Unable to save settings. Retrying." :
        build.Length == 0 ? "Native styling locked. Game build unavailable." :
        !Approved ? "Experimental. Review and enable this build in Prism." :
        Stats.Conflicts > 0 ? "Some surfaces were skipped. See Diagnostics." :
        mods ? "UI mod manager loaded. Check for texture conflicts." : "";
    public string Summary() => !Enabled ? "Native styling off" : settings.PackOnly ? "Pack only · live styling off" :
        $"{Effective.Theme} · {Stats.Nodes} surfaces" + (economy.Length > 0 ? " · Performance" : "");
    internal void Connect(IDalamudPluginInterface pi, ICommandManager commands, IFramework framework,
        IClientState client, IPlayerState player, ICondition condition, IObjectTable objects,
        ITextureProvider textures, Action reveal)
    {
        this.textures = textures;
        show = reveal;
        hudSession = HudStudio.Connect(pi, "SentinelPrism", framework, client, player);
        HudStudio.Changed += HudChanged;
        ReportPrism();
        RegisterControl(pi,framework);
        ConnectPanel(pi, framework);
        ConnectHealth(pi, framework);
        openHub = () => { if (!hub || !commands.ProcessCommand("/shub prism")) note = "Open Sentinel Hub 0.19.1 or later to use this shortcut."; };
        try
        {
            var ipc = pi.GetIpcProvider<string,string>(NativeAppearance.Channel);
            ipc.RegisterFunc(request => !disposed && framework.IsInFrameworkUpdateThread ? Exchange(request) : "");
            unregister = ipc.UnregisterFunc;
        }
        catch { ipcUnavailable = true; }
        try
        {
            var channel = pi.GetIpcProvider<string>("SentinelPrism.Appearance.v1.Palette");
            channel.RegisterFunc(() => framework.IsInFrameworkUpdateThread ? Palette() : "");
            unregisterPalette = channel.UnregisterFunc;
        }
        catch { paletteUnavailable = true; }

        void Tick(IFramework _)
        {
            if (disposed) return;
            PackTick();
            MonitorCoverage();
            long now = Environment.TickCount64;
            if (saveAt != 0 && now >= saveAt) Flush();
            if (sampled != null && (recentlyOpen <= now || settings.Page is not (0 or 1 or 4 or 5 or 6) && !(now - lastHubDraw < 1200 && hubPage is 0 or 1 or 4 or 5 or 6))) ReleasePreview();
            try
            {
                bool changingAreas = condition[ConditionFlag.BetweenAreas] || condition[ConditionFlag.BetweenAreas51];
                bool changedLogin = client.IsLoggedIn && player.IsLoaded ? current != player.ContentId : current != 0;
                if (now < nextCheck && !dirty && (!Enabled || !changedLogin && (!settings.Sync || palette==Shell) &&
                native!.Suspended == (changingAreas || current == 0 && !settings.PreLogin))) return;
                nextCheck = now + 200;
                if (now >= nextBackground && (Enabled || recentlyOpen > now || dirty))
                {
                    nextBackground = now + 2200;
                    CheckBuild(native!.BuildKey);
                    bool Loaded(string name) => pi.InstalledPlugins.Any(p => p.InternalName == name && p.IsLoaded);
                    hud = Loaded("SentinelHUD");
                    hub = Loaded("SentinelHub");
                    mods = Loaded("Penumbra") || Loaded("Aetherment");
                    if ((settings.Links.Count > 0 || recentlyOpen > now) && Loaded("SentinelProfiles"))
                    {
                        try { ReadProfile(pi.GetIpcSubscriber<string>("SentinelProfiles.Hub.v1.Snapshot").InvokeFunc()); }
                        catch { ReadProfile(null); }
                    }
                    else ReadProfile(null);
                }
                if (!Enabled && recentlyOpen <= now && !dirty) return;
                ulong id = client.IsLoggedIn && player.IsLoaded ? player.ContentId : 0;
                uint job = objects.LocalPlayer?.ClassJob.RowId ?? 0;
                string area = client.IsPvPExcludingDen ? "PvP" : job is >= 8 and <= 15 ? "Crafting" :
                    job is >= 16 and <= 18 ? "Gathering" : condition[ConditionFlag.BoundByDuty] ||
                    condition[ConditionFlag.BoundByDuty56] ? "Duty" : "Field";
                SelectCharacter(id, area);
                if (dirty || settings.Sync && palette != Shell) ReportPrism();
                if (!Enabled) { dirty = false; return; }
                if (settings.Crowded && now >= nextCrowd && id != 0)
                {
                    nextCrowd = now + 3000;
                    int count = 0;
                    foreach (var obj in objects)
                        if (obj is IPlayerCharacter && ++count >= settings.CrowdLimit) break;
                    crowded = count >= settings.CrowdLimit;
                }
                var reason = settings.BackgroundEconomy && !Foreground() ? "Unfocused client" :
                    settings.Combat && condition[ConditionFlag.InCombat] ? "Combat" :
                    settings.Crowded && crowded ? "Busy area" : "";
                dirty |= reason != economy || settings.Sync && palette != Shell;
                economy = reason;
                if (changingAreas && !native!.Suspended)
                {
                    native.ResetReadings();
                    nextHealth=0;
                }
                native!.Suspended = changingAreas || id == 0 && !settings.PreLogin;
                if (native.Suspended)
                {
                    paused = true;
                    dirty = false;
                    return;
                }
                if (dirty || paused)
                {
                    palette = Shell;
                    native.Ledger.Login = id == 0;
                    var style = settings.Style(Effective, economy.Length > 0);
                    if (id != 0 && !style.PackOnly && hudSession != null)
                        style = HudAppearance.Apply(style, HudStudio.For);
                    if (id == 0)
                        style = style with { Groups = style.Groups.Where(g=>g is "confirm" or "auxiliary").Append("lobby").Distinct().ToArray() };
                    native.Apply(style);
                    if (id != 0 && settings.RememberLast && settings.LastFinish != Active)
                    {
                        settings.LastFinish = Active;
                        SaveSoon();
                    }
                    paused = dirty = false;
                }
            }
            catch
            {
                Disable(true);
                note = "Prism stopped after a client state error. Check compatibility before enabling again.";
            }
        }
        framework.Update += Tick;
        detach = () => framework.Update -= Tick;
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint process);
    private static bool Foreground()
    {
        if (!OperatingSystem.IsWindows()) return false;
        GetWindowThreadProcessId(GetForegroundWindow(), out var process);
        return process == Environment.ProcessId;
    }

    private ulong current;
    internal void SelectCharacter(ulong id, string area = "Field")
    {
        if (id != current)
        {
            var previous = Active;
            bool leaving = current != 0 && id == 0;
            current = id;
            native?.ResetReadings();
            nextHealth=0;
            character = Settings.Character(id);
            manual = null;
            dirty = true;
            if (native != null) paused = true;
            if (leaving && !settings.RestoreGlobal) manual = previous;
            if (id == 0) ReadProfile(null);
            nextBackground = nextCrowd = 0;
        }
        activity = area;
        string key = settings.CharacterAppearance ? settings.Resolve(character, activity, profileKey) : "";
        if (linked == key) return;
        linked = key;
        if (id != 0) manual = null;
        dirty = true;
    }
    internal void ReadProfile(string? value)
    {
        if (value is { Length: > 1 and <= 131072 })
        {
            try
            {
                using var doc = JsonDocument.Parse(value, new() { MaxDepth = 6 });
                var root = doc.RootElement;
                if (root.GetProperty("Schema").GetInt32() == 1)
                {
                    if (root.GetProperty("Applying").GetBoolean()) return;
                    if (Guid.TryParseExact(root.GetProperty("LastAppliedProfileId").GetString(),"D", out var id))
                        foreach (var p in root.GetProperty("Profiles").EnumerateArray())
                            if (p.GetProperty("Id").GetString() == id.ToString("D") && NativeAppearance.Label(p.GetProperty("Name").GetString()))
                            {
                                profileKey = "profile/" + id.ToString("D");
                                profileName = p.GetProperty("Name").GetString()!;
                                return;
                            }
                }
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or FormatException) {}
        }
        profileName = profileKey = "";
    }

    public void SaveSoon() { if (saveAt == 0) saveAt = Environment.TickCount64 + 450; }
    private void Changed(string message = "")
    {
        dirty = true;
        SaveSoon();
        note = message;
    }
    private void Flush()
    {
        if (saveAt == 0) return;
        try { save(); saveAt = 0; saveFailed = false; }
        catch { saveAt = Environment.TickCount64 + 5000; saveFailed = true; }
    }
    internal void Enable(bool confirm)
    {
        if (build.Length == 0 || (!Approved && !confirm))
        {
            Go(0);
            note = Warning;
            return;
        }
        settings.ApprovedBuild = build;
        settings.Enabled = true;
        nextBackground = 0;
        Changed("Enabled for this build. Check Diagnostics while a game window is open.");
        Flush();
    }
    private void Disable(bool revoke)
    {
        native?.Capture.Stop();
        settings.Enabled = false;
        if (revoke) settings.ApprovedBuild = "";
        native?.Restore();
        paused = true;
        Changed(revoke ? "Prism reset. Remove any pack in Penumbra." : "Live styling off. Penumbra mods remain active.");
        Flush();
    }
    private void Edit(Finish f, bool independent = false)
    {
        if (!f.Valid) return;
        if (independent) settings.Sync = false;
        if (linked.Length != 0) manual = f;
        else if (current == 0 && settings.PreLogin && !settings.GlobalBeforeLogin && settings.RememberLast)
            settings.LastFinish = f;
        else { manual = null; settings.Base = f; }
        Changed(linked.Length != 0 ? "Temporary change over a linked preset. Save a copy to keep it." : "");
    }
    private void Go(int page)
    {
        if (embedded) { hubPage = page; return; }
        settings.Page = page;
        settings.Minimized = false;
        if (page == 1) { preview = Effective; previewIndex = Array.IndexOf(names, preview.Theme); }
        show?.Invoke();
        SaveSoon();
    }
    public bool Command(string args)
    {
        switch (args.ToLowerInvariant())
        {
            case "off": case "disable": case "emergency": Disable(false); break;
            case "restore": Disable(true); break;
            case "on": Enable(false); break;
            case "themes": case "preview": Go(1); break;
            case "hud": Go(3); break;
            case "performance": Go(7); break;
            case "settings": Go(11); break;
            case "presets": Go(9); break;
            case "diagnostics": Go(10); break;
            case "pack": Go(12); break;
            case "scan": ResumeCoverage(); BeginScan(); Go(10); break;
            case "audit": ResumeCoverage(); BeginScan(session:true); Go(10); break;
            case "stopscan": case "clearscan": case "pause": case "resume": case "deepscan":
                Control(args.ToLowerInvariant()); Go(13); break;
            case "coverage": case "changes": case "missing": case "contrast": Control(args.ToLowerInvariant()); break;
            case "auto": Go(14); break;
            case "emergencyauto": Control("emergencyauto"); break;
            case "export": Control("export:"+reportKind); Go(13); break;
            case "review": SelectReport("review"); Go(13); break;
            case "report": copyPending = true; Go(13); break;
            default: Go(0); break;
        }
        return true;
    }
    private void BeginScan(bool session = false)
    {
        if (!Enabled || native == null) { note = "Enable Prism before starting a scan."; return; }
        if (native.Capture.Running) { note = "Scan already running."; return; }
        if (!settings.PackOnly && !NativeCatalog.Groups.Any(GroupEnabled))
        {
            note = "Select a window or HUD group before scanning.";
            return;
        }
        native.Capture.Start(Environment.TickCount64, session);
        note = session ? "Session audit started. Stop it with /sprism stopscan." : "Scanning for 15 minutes. Close Prism and play normally.";
    }
    private NativeAppearance State() => new(1, Enabled, Effective.Theme, names, settings.Presets.Keys.ToArray(),
        Active.Quality, Active.Opacity, settings.Sync, !Enabled ? Summary() : paused ? "Waiting for character" :
        Stats.Status + (economy.Length == 0 ? "" : " · " + economy), Warning, Math.Max(0, Stats.Nodes));
    internal string Exchange(string request)
    {
        if (!State().Allows(request)) return "";
        if (request.StartsWith("theme:", StringComparison.Ordinal))
            Edit(Finish.Find(request[6..])! with { Quality = Active.Quality, Opacity = Active.Opacity }, true);
        else if (request.StartsWith("quality:", StringComparison.Ordinal)) Edit(Active with { Quality = request[^1] - '0' });
        else if (request.StartsWith("opacity:", StringComparison.Ordinal))
            Edit(Active with { Opacity = Math.Max(40, int.Parse(request.AsSpan(8), System.Globalization.CultureInfo.InvariantCulture)) });
        else if (request.StartsWith("sync:", StringComparison.Ordinal)) { settings.Sync = request[^1] == '1'; Changed(); }
        else if (request.StartsWith("preset:", StringComparison.Ordinal)) Edit(settings.Presets[request[7..]], true);
        else if (request != "status") Command(request);
        return JsonSerializer.Serialize(State());
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        HudStudio.Changed -= HudChanged;
        try { hudSession?.Dispose(); } catch {}
        candidates?.Dispose();
        candidates = null;
        try { unregisterControl?.Invoke(); } catch {}
        try { disconnectPanel?.Invoke(); } catch {}
        try { unregister?.Invoke(); } catch {}
        try { unregisterPalette?.Invoke(); } catch {}
        try { unregisterHealth?.Invoke(); } catch {}
        openRewind=null;
        try { detach?.Invoke(); } finally
        {
            try { native?.Dispose(); } finally { ReleasePreview(); Flush(); }
        }
    }
}
