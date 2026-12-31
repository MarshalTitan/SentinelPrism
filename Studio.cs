using System.Numerics;
using Dalamud.Bindings.ImGui;
using SentinelCore.UI;
using static SentinelCore.UI.Obsidian;

namespace SentinelPrism;

internal sealed partial class Feature
{
    internal ObsidianPage[] Pages { get; } = [
        new(0,"Overview",ObsidianIcon.Grid), new(1,"Theme Gallery",ObsidianIcon.Picture),
        new(2,"Native Windows",ObsidianIcon.Layers), new(3,"HUD Elements",ObsidianIcon.Target),
        new(4,"Glass Effects",ObsidianIcon.Brush,true), new(5,"Colours",ObsidianIcon.Palette),
        new(6,"Typography",ObsidianIcon.Book), new(7,"Performance",ObsidianIcon.Pulse),
        new(8,"Compatibility",ObsidianIcon.Plug,true), new(9,"Profiles",ObsidianIcon.Star),
        new(10,"Diagnostics",ObsidianIcon.List), new(11,"Settings",ObsidianIcon.Gear),
        new(12,"Texture Pack",ObsidianIcon.Picture,true),
        new(13,"UI Coverage",ObsidianIcon.List,true), new(14,"Automatic Theming",ObsidianIcon.Gear)
    ];
    private string newLabel = "", picked = "", delete = "", search = "";
    private Finish? imported;
    private bool bright;
    private int galleryPage = -1;

    private struct Rows(ObsidianCanvas c)
    {
        public float Y = 0;
        public float Width => c.Width;
        public void Line(string text, uint colour = Silver, bool heading = false)
        {
            c.Text(text, 4, Y+16, heading?21:17, c.Width-8, colour, heading);
            Y += heading ? 39 : 32;
        }
        public void Paragraph(string text)
        {
            c.Cursor(4,Y);
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + Math.Max(1,c.Width-14)*c.Scale);
            try { ImGui.TextUnformatted(text); }
            finally { ImGui.PopTextWrapPos(); }
            Y += (ImGui.GetItemRectSize().Y / c.Scale) + 16;
        }
        public void Value(string label, string value, uint colour = Ink)
        {
            c.Text(label, 4, Y+15, 17, c.Width*.48f, Silver);
            c.Text(value, c.Width*.49f, Y+15, 17, c.Width*.51f-6, colour, false, 1);
            c.Line(4,Y+31,c.Width-4,Y+31, Rule, 1,.36f);
            Y += 34;
        }
        public bool Toggle(string id, string caption, bool old, string? tip = null)
        {
            bool clicked = c.Hit(id, 0, Y, c.Width, 39, tip);
            c.Text(caption, 4,Y+19,18,c.Width-70);
            c.Toggle(c.Width-54,Y+19,clicked ? !old : old);
            Y += 41;
            return clicked;
        }
        public bool Button(string id,string caption,int column=0,int columns=1,uint colour=Ink,string? tip=null)
        {
            float step = (c.Width+8)/columns;
            bool clicked = c.Button(id,caption,column*step,Y,step-8,37,color:colour,hint:tip);
            if (column+1==columns) Y+=46;
            return clicked;
        }
        public int Slider(string id,string label,int value,int lo=0,int hi=100,string fmt="%d%%")
        {
            c.Text(label,4,Y+17,17,c.Width*.40f-8);
            c.Cursor(c.Width*.41f,Y+3);
            ImGui.SetNextItemWidth(c.Width*.58f*c.Scale);
            bool changed = ImGui.SliderInt("##"+id,ref value,lo,hi,fmt,ImGuiSliderFlags.AlwaysClamp);
            Y+=Math.Max(38,ImGui.GetItemRectSize().Y/c.Scale + 9);
            return changed?Math.Clamp(value,lo,hi):value;
        }
        public void Field(string id,ref string text,string label,int limit)
        {
            c.Text(label,4,Y+18,17,c.Width*.36f-8);
            c.Cursor(c.Width*.36f,Y+3);
            ImGui.SetNextItemWidth(c.Width*.63f*c.Scale);
            ImGui.InputText("##"+id,ref text,limit);
            Y+=Math.Max(44,ImGui.GetItemRectSize().Y/c.Scale+12);
        }
        public void End()
        {
            c.Cursor(0,Y+4);
            ImGui.Dummy(new Vector2(1,2));
        }
    }

    public void Draw(int page, ObsidianCanvas area)
    {
        recentlyOpen = Environment.TickCount64 + 1200;
        if (galleryPage!=page && (page==2 || page==3)) search="";
        var c = area.At(12,8,Math.Max(120,area.Width-24),area.Height-12);
        c.Text(Pages[page].Label,4,22,29,c.Width*.63f,Ink,true);
        c.Text(Enabled ? settings.PackOnly ? "Pack only" : "Prism on" : "Prism off",c.Width*.64f,22,17,c.Width*.36f-5,Enabled?Mint:Muted,true,1);
        c.Line(4,47,c.Width-4,47,Rule,1,.55f);
        var r = new Rows(c) { Y = 58 };
        if (note != "") r.Line(note, Gold);
        if (Warning != "" && Warning != note) r.Line(Warning, Gold);
        if (page == 1 && galleryPage != 1)
        {
            preview = Effective;
            previewIndex = Array.IndexOf(names,preview.Theme);
        }
        galleryPage = page;
        switch (page)
        {
            case 0:
                GalleryCard(c,ref r,Effective);
                if (!Enabled)
                {
                    r.Paragraph("Experimental native textures. Enable only after reviewing your UI mods. Use /sprism off to stop live styling. Disable packs separately in Penumbra.");
                    if (r.Button("on",Approved ? "Enable Prism" : "Enable Prism for this build",0,2,Mint)) Enable(true);
                }
                else if (r.Button("off","Disable Prism",0,2,Gold)) Disable(false);
                if (r.Button("restore","Stop Prism and clear approval",1,2)) Disable(true);
                if (r.Button("pack","Create a Penumbra texture pack")) Go(12);
                if (r.Button("gallery","Preview theme",0,3)) Go(1);
                if (r.Button("apply","Apply theme",1,3,Mint)) { Edit(Effective); if (!Enabled) Enable(false); }
                if (r.Button("save","Save preset",2,3)) Go(9);
                r.Value("Rendering", Enabled ? Stats.Status : "Native textures · preview only");
                r.Value("Interface groups",$"{NativeCatalog.Groups.Count(GroupEnabled)} selected / {NativeCatalog.Groups.Length} candidates");
                r.Value("Observed surfaces",$"{Stats.Nodes} on {Stats.Windows} windows",Mint);
                r.Value("Quality",economy==""?Finish.Qualities[Active.Quality]:"Performance · "+economy);
                r.Value("Atlas pixel data",$"{Stats.TextureBytes/1024f:N0} KiB");
                r.Value("Requires","Dalamud API 15 · Core included");
                if (r.Button("hub","Open Sentinel Hub",0,2)) openHub?.Invoke();
                if (r.Button("check","Inspect windows",1,2)) Go(10);
                break;
            case 1:
                r.Line("Preview only until you apply a finish.",Muted);
                for (int i=0;i<names.Length;i++)
                {
                    int cols = i<4 ? 4:3;
                    if (r.Button("swatch"+i,names[i],i<4 ? i : i-4,cols,i==previewIndex?Mint:Ink))
                    {
                        previewIndex=i;
                        preview=Finish.Themes[i] with { Quality=Active.Quality, Opacity=Active.Opacity };
                    }
                }
                GalleryCard(c,ref r,preview ?? Effective);
                if(r.Button("use","Apply theme",0,2,Mint))
                {
                    Edit(preview ?? Effective,true);
                    if (!Enabled) Go(0);
                }
                if(r.Button("cancel","Return to current",1,2)) { preview=Effective; previewIndex=Array.IndexOf(names,preview.Theme); }
                if (r.Toggle("light","Preview on a bright background",bright)) bright=!bright;
                r.Paragraph("This is an appearance sample. The game keeps its own geometry, gameplay icons, fonts, controls and hitboxes. Applying a palette turns off colour sync.");
                break;
            case 2: Windows(ref r); break;
            case 3: HudElements(c, ref r); break;
            case 4: case 5: case 6: case 7: Design(c,ref r,page); break;
            case 8:
                r.Value("Current build", build.Length==0?"Unavailable":Approved?"Approved locally":"Requires opt-in");
                r.Value("HUD palette",paletteUnavailable ? "Unavailable" : Enabled ? "Available to linked bars" : "Prism off");
                r.Value("Sentinel HUD",hud?"Loaded · see HUD Elements":"Independent");
                r.Value("Sentinel Hub",ipcUnavailable?"Native controls unavailable":hub?"Connected locally":"Standalone");
                r.Value("Penumbra or Aetherment",mods?"Loaded · check conflicts":"No manager detected",mods?Gold:Silver);
                r.Paragraph("Material UI, Frost UI, YoRHa UI and other mods can replace the same art. Prism cannot identify every loaded asset. Disable overlapping groups here. Prism never edits your mod collection.");
                r.Paragraph("Native colour schemes and UI scales can change contrast and borders. Check both light and dark areas. No back-buffer capture, blur, refraction or external shaders are used.");
                r.Paragraph("Restoring clears local approval. No reload is normally needed. If a conflict persists, disable Prism, close the affected window, reopen it and restart the game if necessary.");
                if (r.Button("rollback","Stop Prism and clear approval",colour:Gold)) Disable(true);
                break;
            case 9: Profiles(c,ref r); break;
            case 10:
                NativeHealth(ref r);
                var v = Stats;
                r.Paragraph(v.Status);
                r.Value("Last / peak CPU sample",$"{v.ScanMs:F3} / {v.PeakMs:F3} ms");
                r.Value("Atlas pixel data",$"{v.TextureBytes:N0} bytes");
                r.Value("Observed windows / surfaces",$"{v.Windows} / {v.Nodes}");
                r.Value("Checks / conflicts",$"{v.Scans} / {v.Conflicts}");
                var capture = native?.Capture;
                bool running = capture?.Running == true;
                r.Line(running ? capture?.Session == true ? "Session audit running" : "Coverage scan running" : "Local coverage report", Mint, true);
                r.Value("Catalog", $"{NativeCatalog.WindowCount} registered · {Coverage.WatchOnlyCount} watch only");
                r.Paragraph(capture?.Summary ?? "No game client");
                if (r.Button("scan", running ? "Stop scan" : "Start 15 min scan", 0, 2, Mint))
                {
                    if (running) { capture?.Stop(); note = "Scan stopped. Results retained."; }
                    else BeginScan();
                }
                if (r.Button("clearScan", "Clear scan", 1, 2)) { capture?.Clear(); note = "Local scan cleared."; }
                if (!running && r.Button("sessionScan", "Start session audit", colour:Mint)) BeginScan(session:true);
                if(r.Button("copyReport","Copy coverage report") || copyPending)
                {
                    copyPending = false;
                    try { ImGui.SetClipboardText(SurfaceReport()); note="Coverage copied. Review before sharing."; }
                    catch { note="Clipboard unavailable."; }
                }
                r.Paragraph("/sprism audit samples windows until stopped, Prism is disabled or the plugin unloads. /sprism scan lasts 15 minutes. Starting either clears the previous results. Close this window and play normally. /sprism report copies technical readings only. No chat text, player names, screenshots or uploads.");
                r.Paragraph("Only windows opened during sampling can appear. A matched surface may still look wrong. GPU frame time is unavailable.");
                foreach (var g in NativeCatalog.Groups.Where(GroupEnabled))
                {
                    var s = native?.GroupStats(g.Id) ?? new(0,0,0,0,"Idle");
                    r.Value(g.Name,$"{s.Nodes} surfaces · {s.Status}",s.Conflicts>0?Gold:s.Nodes>0?Mint:Muted);
                }
                break;
            case 12: PackPage(ref r); break;
            case 13: CoveragePage(ref r); break;
            case 14: AutomationPage(ref r); break;
            case 11:
                Sync(ref r);
                if (r.Toggle("plates","Inner backgrounds",settings.Panels)) { settings.Panels=!settings.Panels; Changed(); }
                if (r.Toggle("buttons","Button backgrounds",settings.Buttons)) { settings.Buttons=!settings.Buttons; Changed(); }
                if (r.Toggle("tabs","Native tab backgrounds",settings.Tabs)) { settings.Tabs=!settings.Tabs; Changed(); }
                if (r.Toggle("rails","Slider and scrollbar plates",settings.Rails)) { settings.Rails=!settings.Rails; Changed(); }
                if (r.Toggle("checks","Checkbox background tint",settings.Checks)) { settings.Checks=!settings.Checks; Changed(); }
                r.Paragraph("Appearance in the sidebar controls this plugin window. Native Windows and HUD Elements select the game surfaces.");
                r.Line("Emergency command",Mint,true);
                r.Paragraph("/sprism off stops live styling. /sprism restore also clears approval. Remove imported packs separately in Penumbra.");
                if (r.Button("emergency","Stop Prism and clear approval",colour:Gold)) Disable(true);
                break;
        }
        r.End();
    }
    internal string SurfaceReport()
    {
        var s = Stats;
        var text = new System.Text.StringBuilder("Sentinel Prism ").AppendLine(typeof(Plugin).Assembly.GetName().Version?.ToString());
        text.AppendLine($"Enabled {Enabled} | pack only {settings.PackOnly} | compatible {s.Compatible} | HUD {hud} | UI manager {mods} | quality {Active.Quality}");
        text.AppendLine($"Surfaces {s.Nodes} | CPU sample {s.ScanMs:F3} ms | peak {s.PeakMs:F3} ms | plate bytes {s.TextureBytes}");
        foreach (var g in NativeCatalog.Groups)
        {
            if (!GroupEnabled(g)) continue;
            var group = native?.GroupStats(g.Id) ?? default;
            text.AppendLine($"{g.Id} | checks {group.Scans} | windows {group.Windows} | surfaces {group.Nodes} | skipped {group.Conflicts}");
        }
        if (native != null && native.BuildKey.Length > 0)
            text.AppendLine("Game " + native.BuildKey.Split('/')[0]);
        text.AppendLine($"Theme {Effective.Theme} opacity {Effective.Opacity} | panels {settings.Panels} buttons {settings.Buttons} tabs {settings.Tabs} rails {settings.Rails} icons {settings.CrystalIcons} jobs {settings.CrystalJobIcons}");
        native?.AppendDetails(text);
        native?.Capture.Append(text);
        return text.ToString();
    }
    private void Sync(ref Rows r)
    {
        if (r.Toggle("sync","Match native colours to this window",settings.Sync,
            "Choose Prism / Liquid Crystal in Appearance to match the native finish. Your saved native colours return when you turn this off."))
        {
            settings.Sync = !settings.Sync;
            Changed();
        }
    }
    private void HudElements(ObsidianCanvas c, ref Rows r)
    {
        if (!Enabled)
        {
            r.Paragraph("You can edit shared settings now. To style native surfaces, enable Prism for this game build in Overview.");
            if (r.Button("overview","Review native styling")) Go(0);
        }
        else if (settings.PackOnly)
            r.Paragraph("Pack only is on. Turn it off under Texture Pack for live native styling.");
        else if (!settings.Panels)
            r.Paragraph("Inner backgrounds are off under Settings. Enable them to tint native gauge borders and chat backgrounds.");
        // The shared editor owns preview, commit and the disable-all action.
        // Use the parent page's scroll region in both Prism and embedded Hub.
        c.Cursor(4, r.Y);
        ImGui.BeginGroup();
        try
        {
            // Forward Hub's appearance unchanged when Prism is itself embedded.
            using (EmbeddedTheme.Publish(settings.Theme, settings.Design.ReducedMotion))
                HudStudio.Draw();
            if (ImGui.CollapsingHeader("Native addon lookup"))
            {
                ImGui.SetNextItemWidth(-1);
                ImGui.InputTextWithHint("##addons","Find an addon or HUD component",ref search,48);
                foreach (var g in NativeCatalog.Groups)
                {
                    if (!g.Hud || !g.Name.Contains(search,StringComparison.OrdinalIgnoreCase) &&
                        !g.Addons.Any(a=>a.Contains(search,StringComparison.OrdinalIgnoreCase))) continue;
                    ImGui.TextWrapped(g.Name + " · " + string.Join(", ",g.Addons));
                }
            }
        }
        finally { ImGui.EndGroup(); }
        r.Y += ImGui.GetItemRectSize().Y / c.Scale + 12;
        if (r.Button("reviewHud","Review compatibility")) Go(8);
    }

    private void Windows(ref Rows r)
    {
        r.Paragraph("Each switch enables checks for compatible native surfaces. Hover for addon names. See Diagnostics for matches.");
        if (settings.PackOnly) r.Paragraph("Pack only is on. Turn it off under Texture Pack to see live changes, including class labels.");
        if (r.Button("menuControls","Enable Crystal menus and class tabs"))
        {
            settings.MenuControls();
            Changed("Selected Character and Main menus, enabled icons and tab backgrounds.");
        }
        if (r.Button("windowSet","Add windows and tooltips",colour:Mint))
        {
            settings.AddWindowSet();
            Changed("Selected 21 groups including shops, travel, tooltips and retainers.");
        }
        if (r.Button("allWindows","Add all supported windows"))
        {
            settings.Groups.UnionWith(NativeCatalog.Groups.Where(g => !g.Hud).Select(g => g.Id));
            Changed("Added every window group. HUD settings are unchanged.");
        }
        if (r.Toggle("icons","Crystal job, crafting, menu and fishing icons",settings.CrystalIcons))
        {
            settings.CrystalIcons=!settings.CrystalIcons;
            Changed();
        }
        if (settings.CrystalIcons && r.Toggle("jobIcons","Use Crystal class and job icons",settings.CrystalJobIcons))
        {
            settings.CrystalJobIcons=!settings.CrystalJobIcons;
            Changed();
        }
        r.Paragraph("Additional standard frames uses verified backgrounds. Automatic theming can extend those windows to shared controls. Chat and minimap controls are separate in HUD Elements.");
        if (r.Button("starter","First eight only",0,2))
        {
            foreach (var g in NativeCatalog.Groups.Where(g=>!g.Hud)) settings.Groups.Remove(g.Id);
            foreach(var g in NativeCatalog.Groups.Take(8)) settings.Groups.Add(g.Id);
            Changed();
        }
        if (r.Button("none","Disable all windows",1,2))
        {
            foreach (var g in NativeCatalog.Groups.Where(g=>!g.Hud)) settings.Groups.Remove(g.Id);
            Changed();
        }
        r.Field("filter",ref search,"Filter components",48);
        foreach(var g in NativeCatalog.Groups)
        {
            if (g.Hud || !g.Name.Contains(search,StringComparison.OrdinalIgnoreCase) &&
                !g.Addons.Any(a=>a.Contains(search,StringComparison.OrdinalIgnoreCase))) continue;
            if (r.Toggle("group."+g.Id,g.Name,settings.Groups.Contains(g.Id),g.Id == "frames" ? "Extra windows use verified frames and optional automatic controls. Type an addon name in the filter to check a match." : string.Join(", ",g.Addons)))
            {
                if (!settings.Groups.Remove(g.Id)) settings.Groups.Add(g.Id);
                Changed();
            }
        }
    }
    private void Design(ObsidianCanvas c,ref Rows r,int page)
    {
        var f=Active;
        if (page!=7) GalleryCard(c,ref r,Effective);
        if (page==4)
        {
            if (Enabled && Stats.Status.Contains("fallback",StringComparison.OrdinalIgnoreCase))
            {
                r.Line("Only tint, opacity and contrast are available in fallback.",Gold);
                int opacity=100-r.Slider("alpha","Transparency",100-f.Opacity,0,50);
                if(opacity!=f.Opacity) Edit(f with {Opacity=opacity});
                return;
            }
            if (f.Quality>0) f=f with { Frost=r.Slider("frost","Frost intensity",f.Frost) };
            else r.Line("Choose Balanced or above to adjust frost.",Muted);
            f=f with {
                Opacity=100-r.Slider("alpha","Transparency",100-f.Opacity,0,60),
                Border=r.Slider("border","Edge illumination",f.Border),
                Reflection=r.Slider("shine","Reflection",f.Reflection),
                Shadow=r.Slider("shadow","Inner shadow",f.Shadow),
                Rounding=r.Slider("corner","Corner radius",f.Rounding)
            };
            r.Paragraph("At zero transparency, window and panel textures have a solid centre. Native fades stay active.");
            if (settings.Buttons || settings.Tabs) f=f with { Hover=r.Slider("hover","Hover brightness",f.Hover) };
            if (r.Toggle("motion","Reduced motion",f.ReducedMotion)) f=f with {ReducedMotion=!f.ReducedMotion};
            if (!f.ReducedMotion && f.Quality>0 && (settings.Buttons || settings.Tabs))
                f=f with { Speed=r.Slider("speed","Highlight speed",f.Speed,25,300) };
        }
        else if (page==5)
        {
            Sync(ref r);
            if (settings.Sync) r.Line("Tint and accent follow "+Shell.Name,Mint);
            else
            {
                c.Cursor(6,r.Y);
                var tint=Finish.Rgb(f.Tint);
                var accent=Finish.Rgb(f.Accent);
                if (ImGui.ColorEdit3("Glass tint",ref tint,ImGuiColorEditFlags.NoInputs|ImGuiColorEditFlags.NoOptions)) f=f with {Tint=Finish.Pack(tint)};
                ImGui.SameLine();
                if (ImGui.ColorEdit3("Selected accent",ref accent,ImGuiColorEditFlags.NoInputs|ImGuiColorEditFlags.NoOptions)) f=f with {Accent=Finish.Pack(accent)};
                r.Y+=ImGui.GetItemRectSize().Y/c.Scale+17;
            }
            if (!Enabled || !Stats.Status.Contains("fallback",StringComparison.OrdinalIgnoreCase)) f=f with { Saturation=r.Slider("sat","Tint saturation",f.Saturation) };
        }
        else if (page==6)
        {
            if (r.Toggle("ink","Automatic text contrast",settings.ReadableText))
            { settings.ReadableText=!settings.ReadableText; Changed(); }
            if (settings.ReadableText && r.Toggle("strongInk","Stronger lettering",settings.StrongText))
            { settings.StrongText=!settings.StrongText; Changed(); }
            f=f with { Contrast=r.Slider("contrast","Glass contrast",f.Contrast) };
            r.Paragraph("Automatic contrast adjusts supported controls, neutral panel labels and Mogpendium objectives. Stronger lettering adds an edge. Glass contrast darkens the background. Use /sprism contrast to find possible issues in installed layouts.");
        }
        else
        {
            for (int i=0;i<4;i++)
                if (r.Button("q"+i,Finish.Qualities[i],i,4,f.Quality==i?Mint:Ink)) f=f with { Quality=i };
            r.Paragraph("Performance uses small gradient plates. Balanced adds frost. High adds reflected light. Ultra adds a lower edge highlight. These effects use cached textures.");
            r.Value("Active reduction",economy==""?"None":economy);
            r.Line("Background economy pauses motion and keeps the active atlas warm.",Muted);
            if (r.Toggle("fight","Reduce effects in combat",settings.Combat)) { settings.Combat=!settings.Combat; Changed(); }
            if (r.Toggle("city","Reduce effects in busy areas",settings.Crowded)) { settings.Crowded=!settings.Crowded; Changed(); }
            if(settings.Crowded)
            {
                var cap=r.Slider("crowd","Players in object table",settings.CrowdLimit,10,150,"%d");
                if(cap!=settings.CrowdLimit){settings.CrowdLimit=cap;nextCrowd=0;Changed();}
            }
            int ms=r.Slider("refresh","Minimum refresh",settings.Interval,100,2000,"%d ms");
            if (ms!=settings.Interval) { settings.Interval=ms; Changed(); }
            if (r.Button("perf","Inspect timing and texture memory")) Go(10);
        }
        if(f!=Active) Edit(f);
    }
}
