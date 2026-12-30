using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using SentinelCore.Ipc;

namespace SentinelPrism;

internal sealed partial class Feature
{
    private Action? disconnectPanel;
    private int hubPage;
    private bool embedded;
    private string hubSection = "";
    private long lastHubDraw;

    private void ConnectPanel(IDalamudPluginInterface pi, IFramework framework)
    {
        try
        {
            var ipc = pi.GetIpcProvider<string, bool>(Production.DrawHub("SentinelPrism"));
            ipc.RegisterFunc(section => framework.IsInFrameworkUpdateThread && DrawHub(section));
            disconnectPanel = ipc.UnregisterFunc;
        }
        catch { /* Prism remains available on its own. */ }
    }

    // Draw the owner's live model. There is no separate native transaction or Hub preset.
    internal unsafe bool DrawHub(string section)
    {
        if (disposed || embedded) return false;
        if (section=="contrast")
        {
            var currentContext=ImGui.GetCurrentContext();
            if (currentContext.Handle==null || currentContext.CurrentWindowStack.Size<2) return false;
            embedded=true;
            try
            {
                var on=settings.ReadableText;
                if (ImGui.Checkbox("Automatic text contrast",ref on)) { settings.ReadableText=on; Changed(); }
                var strong=settings.StrongText;
                if (on && ImGui.Checkbox("Stronger lettering",ref strong)) { settings.StrongText=strong; Changed(); }
                int amount=Active.Contrast;
                ImGui.TextUnformatted("Glass contrast");
                ImGui.SetNextItemWidth(-1);
                if (ImGui.SliderInt("##glassContrast",ref amount,0,100,"%d%%",ImGuiSliderFlags.AlwaysClamp)
                    && amount!=Active.Contrast) Edit(Active with {Contrast=amount});
                ImGui.TextWrapped("Covers supported controls, panel labels and Mogpendium objectives. Run /sprism contrast to check for other hard-to-read labels.");
                return true;
            }
            finally { embedded=false; }
        }
        int requested = section switch
        {
            "" or "controls" => 0, "diagnostics" => 10, "coverage" => 13,
            "windows" => 2, "chat" or "hud" => 3, "settings" => 11, "auto" => 14, _ => -1
        };
        if (requested < 0) return false;
        var ctx = ImGui.GetCurrentContext();
        if (ctx.Handle == null || ctx.CurrentWindowStack.Size < 2) return false;
        long now = Environment.TickCount64;
        if (hubSection != section || now - lastHubDraw > 2000) hubPage = requested;
        hubSection = section;
        lastHubDraw = now;
        embedded = true;
        try
        {
            ImGui.SetNextItemWidth(-1);
            if (ImGui.BeginCombo("##PrismPage", Pages[hubPage].Label))
            {
                try
                {
                    foreach (var p in Pages)
                        if (ImGui.Selectable(p.Label, hubPage == p.Id)) hubPage = p.Id;
                }
                finally { ImGui.EndCombo(); }
            }
            var visible = ImGui.BeginChild("##PrismEmbedded" + hubPage, Vector2.Zero, false, ImGuiWindowFlags.HorizontalScrollbar);
            try
            {
                if (!visible) return true;
                var area = ImGui.GetContentRegionAvail();
                float scale = Math.Max(.3f, ImGui.GetIO().FontGlobalScale * .78f * settings.Design.TextScale);
                scale = Math.Clamp(area.X / 840f, scale * .8f, scale);
                float width = Math.Max(840, area.X / scale);
                var start = ImGui.GetCursorScreenPos();
                Draw(hubPage, new(start, scale, width, area.Y / scale));
                ImGui.SetCursorScreenPos(new(start.X, ImGui.GetCursorScreenPos().Y));
                ImGui.Dummy(new(width * scale, 1));
                return true;
            }
            finally { ImGui.EndChild(); }
        }
        finally { embedded = false; }
    }
}
