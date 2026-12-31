using System.Text;
using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    internal static void CrystalControls()
    {
        int start = checks;
        GlyphSet queue = default, done = default, current = default;
        foreach (int id in new[] { -1,0,63,64,127,128,191,192,255,256,64 }) current.Add(id);
        done.Add(127);
        queue.Queue(current, done);
        foreach (int id in new[] { 0,63,64,128,191,192,255 })
            Check(queue.Take() == id, $"Icon bit {id} must have independent identity");
        Check(queue.Empty && queue.Take() < 0 && IconArt.Count <= 256, "Bounded icon uploads");
        Check(!GlassAtlas.Render(Style, 8, 8, Surface.Clear).Any(x => x != 0), "Transparent inset plate");
        Check(GlassAtlas.Render(Style with { Opacity = 1 }, 80, 80, Surface.Panel)[4 * 3240 + 3] == 255, "Zero transparency uses a solid panel face");
        foreach (var kind in new[] { Surface.Button, Surface.Inactive, Surface.Selected })
        {
            Surface hot = GlassAtlas.Highlight(kind, .60f, Style);
            Check(kind != hot && GlassAtlas.Highlight(kind, 0, Style) == kind &&
                GlassAtlas.Highlight(kind, 1, Style with { Reflection = 0 }) == kind, "Gloss opt-out");
            Check(!GlassAtlas.Render(Style, 64, 32, kind).AsSpan().SequenceEqual(
                GlassAtlas.Render(Style, 64, 32, hot)), "Gloss plate differs");
        }

        AtkTextureResource resource = default;
        AtkUldAsset stock = default;
        stock.AtkTexture.TextureType = TextureType.Resource;
        stock.AtkTexture.Resource = &resource;
        AtkUldPart part = new() { UldAsset = &stock, Width = 64, Height = 64 };
        AtkUldPartsList list = new() { Parts = &part, PartCount = 1 };
        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i = 0; i < (int)Surface.Count; i++)
            plates[i] = new NativeAtlas.Plate { List = list, Slice = 10 };

        AtkResNode root = new() { Type = NodeType.Res, Width = 790, Height = 510, NodeFlags = NodeFlags.Visible };
        AtkUnitBase unit = default;
        unit.RootNode = &root;
        AtkResNode** nodes = stackalloc AtkResNode*[6];
        var frame = new NativeDraw();
        var background = Grid(&list, 4, 290, 79);
        var icon = OuterImage(&list, 5, 32, 32);
        var oldIcon = icon;
        var oldBackground = background;
        nodes[0] = (AtkResNode*)&background;
        nodes[1] = (AtkResNode*)&icon;
        Manager(&unit.UldManager, nodes, 2);
        foreach (var name in new[] { "ActionDetail", "ItemDetail", "Description", "LovmActionDetail",
            "XBMPetActionDetail", "XBMItemDetail", "ToolTip", "HelpWindow" })
        {
            frame.Begin(&unit, Group(name), Style, plates, 1, name);
            Check(background.PartsList == &plates[(int)Surface.Tooltip].List &&
                frame.PopupFrames == 1 && Same(&icon,&oldIcon), "Tooltip, excluding content " + name);
            frame.Restore();
            Check(Same(&background, &oldBackground), "Exact tooltip rollback " + name);
        }
        var page = Grid(&list, 30, 378, 470);
        nodes[2] = (AtkResNode*)&page;
        nodes[2]->X = 380;
        var beforePage = page;
        Manager(&unit.UldManager, nodes, 3);
        frame.Begin(&unit,Group("ContentsFinder"),Style,plates,2,"ContentsFinder");
        Check(page.PartsList == &plates[(int)Surface.Paper].List &&
            background.PartsList != &plates[(int)Surface.Paper].List, "Duty detail only gets pale glass");
        var capture = new Coverage();
        long now = Environment.TickCount64;
        capture.Start(now);
        capture.Unlisted("NowLoading");
        capture.Unlisted("untrusted-name");
        capture.Disabled("AOZNotebook");
        capture.Inspect(frame, "ContentsFinder", now);
        var text = new StringBuilder();
        capture.Append(text);
        Check(text.ToString().Contains("NowLoading") && text.ToString().Contains("AOZNotebook") &&
            !text.ToString().Contains("untrusted-name") && text.ToString().Contains("Paper"), "Local structural report");
        Check(capture.Active(now) && !capture.Active(now + 900000), "Scan expiry");
        capture.Clear();
        text.Clear();
        capture.Append(text);
        Check(text.Length == 0, "Discard local samples");
        frame.Restore();
        Check(Same(&page,&beforePage) && Same(&icon,&oldIcon), "Duty detail rollback");
        frame.Begin(&unit,Group("ContentsFinder"),Style,null,3,"ContentsFinder");
        Check(Same(&page,&beforePage), "No duty detail tint on texture failure");
        frame.Restore();

        var track = Grid(&list, 10, 320, 22);
        var slide = OuterImage(&list, 11, 158, 20);
        var beforeTrack = track;
        var beforeSlide = slide;
        resource.TexPathHash = IconArt.PathHash("ui/uld/ToggleButton_hr1.tex");
        AtkComponentButton button = default;
        AtkComponentNode owner = default;
        AtkUldComponentInfo info = new() { ComponentType = ComponentType.Button };
        nodes[0] = (AtkResNode*)&owner;
        nodes[1] = (AtkResNode*)&track;
        nodes[2] = (AtkResNode*)&slide;
        nodes[3] = (AtkResNode*)&icon;
        Component(&owner,(AtkComponentBase*)&button,&info,nodes+1,3,25);
        Manager(&unit.UldManager,nodes,1);
        foreach (string name in new[] { "CharacterClass", "ContentsFinder", "ContentsReplaySetting", "ShopExchangeCurrency", "RecipeNote" })
        {
            frame.Begin(&unit, Group(name), Style, plates, 10, name);
            if (name=="CharacterClass")
                Check(frame.Count==0 && Same(&track,&beforeTrack) && Same(&slide,&beforeSlide) && Same(&icon,&oldIcon),
                    "A class switch with no labels or TabsNode must remain native");
            else
                Check(track.PartsList == &plates[(int)Surface.Inactive].List &&
                    slide.PartsList == &plates[(int)Surface.Selected].List && Same(&icon,&oldIcon),
                    "Segmented switch preserves small emblems " + name);
            frame.Restore();
            Check(Same(&track,&beforeTrack) && Same(&slide,&beforeSlide), "Segmented switch rollback " + name);
            frame.Begin(&unit, Group(name), Style with { Tabs = false }, plates, 11, name);
            Check(frame.Count == 0, "Segmented opt-out " + name);
            frame.Restore();
        }

        var cmd = OuterImage(&list, 45, 32, 32);
        var originalCmd = cmd;
        nodes[0] = (AtkResNode*)&cmd;
        resource.IconId = 96;
        int cell = IconArt.Command(96);
        NativeAtlas.Plate* icons = stackalloc NativeAtlas.Plate[IconArt.Count];
        new Span<NativeAtlas.Plate>(icons, IconArt.Count).Clear();
        frame.Begin(&unit,Group("ActionMenu"),Style with { JobIcons = false },plates,12,"ActionMenu", icons);
        Check(frame.RequestedIcons.Take() == cell && Same(&cmd,&originalCmd), "Large glyph ID requests only its own upload");
        frame.Restore();
        icons[cell].List = list;
        frame.Begin(&unit,Group("ActionMenu"),Style with { JobIcons = false },plates,13,"ActionMenu", icons);
        Check(cmd.PartsList == &icons[cell].List && frame.SymbolsDrawn == 1, "Command independent from job toggle");
        frame.Restore();
        Check(Same(&cmd,&originalCmd), "Command exact rollback");
        Console.WriteLine($"Prism Crystal controls and coverage: {checks-start} passed");
        SwitchHeadings();
    }
}
