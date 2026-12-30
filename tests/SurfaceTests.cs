using System.Numerics;
using Dalamud.Bindings.ImGui;
using SentinelCore.UI;

namespace SentinelPrism;

internal static class SurfaceTests
{
    // Draw the real Hub contrast page before Prism's own window has ever opened.
    // A distinctive switch colour catches a missing inheritance scope even if the
    // surrounding ImGui colours and stacks are otherwise correct.
    private static unsafe void FirstEmbeddedFrame()
    {
        var settings = new Settings { Theme = 1, Sync = true, ReadableText = true };
        using var feature = new Feature(settings, () => { });
        feature.CheckBuild("test");
        feature.Enable(true);
        var host = ThemeSpec.BuiltIns[2] with { Toggle = 0x33d672, ReducedMotion = true };
        var io = ImGui.GetIO();
        io.DisplaySize = new Vector2(1920, 1080);
        ImGui.NewFrame();
        using (Appearance.Preview(host))
        using (ObsidianStyle.Push(new ObsidianOptions { TextScale = 1.2f }))
        {
            ImGui.SetNextWindowSize(new Vector2(600, 400), ImGuiCond.Always);
            ImGui.Begin("Hub first");
            try
            {
                using var publish = EmbeddedTheme.Publish(2);
                using var owner = Appearance.Preview(ThemeSpec.BuiltIns[1]);
                string palette = feature.Palette();
                int start = ImGui.GetWindowDrawList().VtxBuffer.Size;
                if (!feature.DrawHub("contrast")) throw new Exception("Cold Hub contrast page unavailable");
                var vertices = ImGui.GetWindowDrawList().VtxBuffer;
                uint expected = ImGui.GetColorU32(new Vector4(0x33, 0xd6, 0x72, 255) / 255f);
                int matches = 0;
                for (int i = start; i < vertices.Size; i++)
                    if (vertices[i].Col == expected) matches++;
                if (matches < 3) throw new Exception("Hub toggle colour missing from Prism contrast controls");
                using var inspect = EmbeddedTheme.Inherit();
                if (!inspect.Present || Appearance.Current.Toggle != host.Toggle || palette.Length == 0 ||
                    feature.Palette() != palette || settings.Theme != 1 || !settings.ReadableText)
                    throw new Exception("Hub appearance changed Prism's native palette or saved preferences");
            }
            finally { ImGui.End(); }
        }
        ImGui.Render();
        Console.WriteLine("PASS Hub-first Prism contrast switch vertices and independent native palette");
    }

    public static unsafe void Run()
    {
        var ctx = ImGui.CreateContext();
        var count = 0;
        try
        {
            var io = ImGui.GetIO();
            io.IniFilename = null;
            io.LogFilename = null;
            io.DeltaTime = 1 / 60f;
            io.Fonts.AddFontDefault();
            if (!io.Fonts.Build()) throw new InvalidOperationException("Font build");
            FirstEmbeddedFrame();
            var options = new Settings();
            using var feature = new Feature(options, () => { });
            feature.SavePreset("Existing preset",new Finish());
            feature.SelectCharacter(7);
            using var panel = new SentinelPanel(options, "Sentinel Prism", feature.Pages, () => { }, feature.Draw) { Open = true };
            foreach (var (width, height, scale) in new[] { (1920, 1080, 1f), (2560, 1440, 1.25f), (3840, 2160, 2f) })
                foreach (var target in ThemeSpec.BuiltIns
                    .Append(ThemeSpec.BuiltIns[3] with { Name="Local custom", Accent=0x8aeacc, Radius=13 }))
                    foreach (var size in new[] { .85f, 1f, 1.35f })
                    {
                        using var scope=Appearance.Preview(target);
                        io.DisplaySize = new Vector2(width, height);
                        io.FontGlobalScale = scale;
                        panel.Open = false;
                        options.Width = size == 1f ? 1506 : 720;
                        options.Height = size == 1f ? 974 : 520;
                        options.Design.TextScale = size;
                        options.Theme = Appearance.Resolve(Obsidian.Theme);
                        options.Sync = target == ThemeSpec.LiquidCrystal;
                        panel.Open = true;
                        for (int page = 0; page <= feature.Pages.Length + 1; page++)
                        {
                            options.Page = Math.Min(page, feature.Pages.Length);
                            options.Minimized = page > feature.Pages.Length;
                            for (int pass = 0; pass < 2; pass++)
                            {
                                ImGui.NewFrame();
                                var stacks = (ctx.StyleVarStack.Size, ctx.ColorStack.Size, ctx.FontStack.Size, ctx.CurrentWindowStack.Size);
                                panel.Draw();
                                if (stacks != (ctx.StyleVarStack.Size, ctx.ColorStack.Size, ctx.FontStack.Size, ctx.CurrentWindowStack.Size))
                                    throw new Exception($"Unbalanced page {page}");
                                ImGui.Render();
                                if (ImGui.GetDrawData().TotalVtxCount < 10) throw new Exception($"Empty window on {page}");
                            }
                            count++;
                        }
                        options.Minimized=false;
                        foreach (var section in new[] { "controls", "diagnostics", "chat", "hud", "contrast", "coverage" })
                        {
                            int previous = options.Page;
                            ImGui.NewFrame();
                            ImGui.Begin("Hub");
                            var before = (ctx.StyleVarStack.Size, ctx.ColorStack.Size, ctx.FontStack.Size, ctx.CurrentWindowStack.Size);
                            if (!feature.DrawHub(section) || feature.DrawHub("unknown") || options.Page != previous)
                                throw new Exception("Prism Hub routing or local tab changed");
                            if (before != (ctx.StyleVarStack.Size,ctx.ColorStack.Size,ctx.FontStack.Size,ctx.CurrentWindowStack.Size))
                                throw new Exception("Embedded Prism left an open scope");
                            ImGui.End();
                            ImGui.Render();
                            count++;
                        }
                        feature.Command("themes");
                        ImGui.NewFrame();panel.Draw();ImGui.Render();
                        if(ImGui.GetDrawData().TotalVtxCount<100) throw new Exception("Empty gallery view");
                        count++;feature.Command("restore");
                    }
            options.Minimized = false;
            options.Theme = 2;
            options.Page = 0;
            foreach (var id in new ulong[] { 0, 2, 1 })
            {
                feature.SelectCharacter(id);
                for (int p = 0; p < feature.Pages.Length; ++p)
                {
                    options.Page = p;
                    ImGui.NewFrame();
                    var before = (ctx.ColorStack.Size, ctx.CurrentWindowStack.Size, ctx.FontStack.Size);
                    panel.Draw();
                    if (before != (ctx.ColorStack.Size, ctx.CurrentWindowStack.Size, ctx.FontStack.Size)) throw new Exception("Character switch stack leak");
                    ImGui.Render();
                    if (ImGui.GetDrawData().TotalVtxCount < 10) throw new Exception("Empty state");
                }
            }
            Console.WriteLine("PASS Logged out, new character and restored session pages");
        }
        finally { ImGui.DestroyContext(ctx); }
        Console.WriteLine($"PASS {count} ImGui page, minimize, resolution, text and theme combinations.");
    }
}
