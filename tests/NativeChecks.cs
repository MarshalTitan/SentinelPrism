using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.FFXIV.Client.UI;
using SentinelPrism;
using SentinelCore.UI;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe class NativeChecks
{
    private static int count;
    private static void Assert(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
        count++;
    }

    public static int Run()
    {
        count = 0;
        Layouts();
        Artwork();
        Tree();
        Console.WriteLine($"Prism native checks: {count} passed (synthetic ULD memory, no game renderer)");
        return count;
    }

    private static void Layouts()
    {
        Console.WriteLine($"FFXIVClientStructs MVID {typeof(AtkUnitBase).Module.ModuleVersionId:N}");
        Assert(NativePrism.CompatibleLayout(), "Pinned native sizes changed");
        var api = new Version(15, 0, 4, 3);
        Assert(NativePrism.KnownHeaders(api, "8de5337"), "Pinned headers");
        Assert(NativePrism.KnownHeaders(api, "vX-0-g8de5337"), "Git describe");
        Assert(!NativePrism.KnownHeaders(api, "8de5337-dirty"), "Modified headers");
        Assert(!NativePrism.KnownHeaders(api, "0012345"), "Foreign headers");
        Assert(!NativePrism.KnownHeaders(new(16, 0), "8de5337"), "Unknown API");
        Assert(NativePrism.KnownHeaders(new(15,0,5,0), "1f97c64"), "Reviewed 15.0.5.0 headers");
        Assert(!NativePrism.KnownHeaders(new(15,0,5,0), "1f97c64-dirty"), "Modified headers stay unsupported");
        Assert(!NativePrism.KnownHeaders(new(15,0,5,1), null), "Unverified runtime rejected");
        (Type type, string name, int offset)[] fields =
        [
            (typeof(AtkUnitBase), "UldManager", 0x28),
            (typeof(AtkUnitBase), "RootNode", 0xC8),
            (typeof(AddonChatLog), "SettingsComponentNode", 0x510),
            (typeof(AddonChatLog), "AddTabComponentNode", 0x530),
            (typeof(AddonChatLog), "TabBarEndImageNode", 0x538),
            (typeof(AddonChatLog), "TabBarStartImageNode", 0x540),
            (typeof(AddonChatLogPanel), "TabStartImageNode", 0x258),
            (typeof(AddonChatLogPanel), "ChatComponent", 0x268),
            (typeof(AtkUldManager), "NodeList", 0x50),
            (typeof(AtkResNode), "Type", 0x40),
            (typeof(AtkResNode), "Alpha_2", 0x9E),
            (typeof(AtkNineGridNode), "PartsList", 0xC0),
            (typeof(AtkNineGridNode), "PartsTypeRenderType", 0xD8),
            (typeof(AtkComponentNode), "Component", 0xC0),
            (typeof(AtkComponentBase), "OwnerNode", 0xA8),
            (typeof(AtkComponentButton), "ButtonBGNode", 0xD0),
            (typeof(AtkComponentScrollBar), "ThumbNode", 0xC0),
            (typeof(AtkComponentScrollBar), "TrackButton", 0xD8),
            (typeof(AtkImageNode), "PartsList", 0xC0),
            (typeof(AtkComponentGaugeBar), "BorderNineGridNode", 0x180),
            (typeof(AtkUldPart), "UldAsset", 0),
            (typeof(AtkTexture), "KernelTexture", 8),
        ];
        foreach (var f in fields)
            Assert(Marshal.OffsetOf(f.type, f.name) == f.offset, $"Unexpected layout {f.type.Name}.{f.name}");
        var groups = NativeCatalog.Groups;
        Assert(groups.Select(g => g.Id).Distinct().Count() == groups.Length, "Duplicate group");
        var names = groups.SelectMany(g => g.Addons).ToArray();
        Assert(names.Distinct().Count() == names.Length, "An addon must have one owner");
        Assert(groups.Take(8).All(g => !g.Hud) && groups.Any(g => g.Hud), "HUD is opt-in");
    }

    private static void Artwork()
    {
        var s = new NativeStyle { Enabled = true };
        var a = GlassAtlas.Render(s, 80, 80, false);
        Assert(a.Length == 25600 && a[3] == 0 && a[4 * 3240 + 3] > 120, "Round corners / opacity");
        Assert(a.AsSpan().SequenceEqual(GlassAtlas.Render(s, 80, 80, false)), "No random frame shimmer");
        NativeStyle[] variants = [
            s with { Quality = 0 }, s with { Quality = 2 }, s with { Quality = 3 },
            s with { Tint = new Vector3(1, .1f, .1f) }, s with { Accent = Vector3.One },
            s with { Border = 0 }, s with { Shadow = 0 }, s with { Rounding = 0 },
            s with { Contrast = 1 }, s with { Reflection = 0 }, s with { Opacity = .5f },
            s with { Saturation = 0 }, s with { Frost = 0 }
        ];
        foreach (var v in variants)
            Assert(!a.AsSpan().SequenceEqual(GlassAtlas.Render(v, 80, 80, false)), "Inactive artwork option");
        var motion = new HoverMotion();
        float start = motion.Sample(2, 1, 1000, true, s);
        float end = motion.Sample(2, 1, 1100, true, s);
        Assert(start > 0 && end > start && end <= s.Hover, "Hover interpolation");
        Assert(motion.Sample(2, 1, 1150, false, s) < end, "Hover release");
        Assert(motion.Sample(2, 1, 1160, true, s with { ReducedMotion = true }) == s.Hover, "Reduced motion");
    }

    private static void SetManager(AtkUldManager* m, AtkResNode** nodes, ushort length, AtkUldManagerBaseType type)
    {
        m->LoadedState = AtkLoadState.Loaded;
        m->BaseType = type;
        m->NodeList = nodes;
        m->NodeListCount = m->NodeListSize = length;
    }

    private static void Tree()
    {
        // Real pinned types with inert local storage. Never call a client method.
        AtkUldAsset stock = default;
        AtkTextureResource resource = default;
        stock.AtkTexture.TextureType = TextureType.Resource;
        stock.AtkTexture.Resource = &resource;
        AtkUldPart* parts = stackalloc AtkUldPart[2];
        parts[0] = parts[1] = new AtkUldPart { UldAsset = &stock, Width = 32, Height = 32 };
        AtkUldPartsList list = new() { Parts = parts, PartCount = 2 };
        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i = 0; i < (int)Surface.Count; i++)
            plates[i] = new NativeAtlas.Plate { List = new AtkUldPartsList { PartCount = 1, Parts = parts }, Slice = 12 };

        AtkResNode root = new() { Width = 360, Height = 300, NodeFlags = NodeFlags.Visible, Type = NodeType.Res };
        AtkUnitBase unit = default;
        unit.RootNode = &root;
        AtkNineGridNode grid = default;
        var node = (AtkResNode*)&grid;
        *node = root;
        node->Type = NodeType.NineGrid;
        node->NodeId = 18;
        node->AddRed = 4;
        node->Alpha_2 = node->Color.A = 222;
        grid.PartsList = &list;
        grid.PartId = 1;
        grid.TopOffset = 6;
        grid.BottomOffset = 7;
        grid.LeftOffset = 8;
        grid.RightOffset = 9;
        grid.PartsTypeRenderType = 1;
        var original = grid;
        AtkResNode label = *node;
        label.Type = NodeType.Text;
        AtkResNode** nodes = stackalloc AtkResNode*[4];
        nodes[0] = &root; nodes[1] = node; nodes[2] = &label; nodes[3] = null;
        SetManager(&unit.UldManager, nodes, 4, AtkUldManagerBaseType.Widget);
        var group = NativeCatalog.Groups[0];
        var style = new NativeStyle { Enabled = true };
        var frame = new NativeDraw();
        var other = new NativeDraw();

        foreach (var g in NativeCatalog.Groups.Take(8))
        {
            frame.Begin(&unit, g, style, plates, 100);
            Assert(frame.Count == 1 && grid.PartsList == &plates[(int)(g.Id == "item" ? Surface.Tooltip : Surface.Window)].List &&
                grid.PartId == 0 && grid.TopOffset == 12, g.Id + " surface");
            Assert(label.Color.A == 222 && label.AddRed == 4 && stock.AtkTexture.Resource == &resource, "Isolated plate");
            frame.Restore();
            Assert(new ReadOnlySpan<byte>(&grid, sizeof(AtkNineGridNode)).SequenceEqual(
                new ReadOnlySpan<byte>(&original, sizeof(AtkNineGridNode))), "Exact restore " + g.Id);
        }

        frame.Begin(&unit, group, style with { Enabled = false }, plates, 100);
        Assert(frame.Count == 0 && frame.Address == 0, "Off");
        frame.Begin(&unit, group, style with { PackOnly = true }, plates, 100);
        Assert(frame.Count == 0 && grid.PartsList == &list, "Pack only leaves live textures alone");
        frame.Restore();
        unit.UldManager.NodeListSize = 1;
        frame.Begin(&unit, group, style, plates, 100);
        Assert(frame.Count == 0, "Reject inconsistent node list");
        frame.Restore();
        unit.UldManager.NodeListSize = 4;
        stock.AtkTexture.TextureType = TextureType.KernelTexture;
        frame.Begin(&unit, group, style, plates, 100);
        Assert(frame.Count == 0 && frame.Conflicts == 1, "Respect existing custom texture");
        frame.Restore();
        stock.AtkTexture.TextureType = TextureType.Resource;

        frame.Begin(&unit, group, style, null, 100);
        Assert(node->Color.A < 222 && node->AddRed > 4 && grid.PartsList == &list, "Tint fallback");
        node->AddRed = 55;
        frame.Restore();
        Assert(node->AddRed == 55 && node->Color.A == 222 && frame.Conflicts == 1, "Preserve newer owner");
        grid = original;

        AtkUnitBase second = unit;
        var another = grid;
        AtkResNode** secondNodes = stackalloc AtkResNode*[1];
        secondNodes[0] = (AtkResNode*)&another;
        SetManager(&second.UldManager, secondNodes, 1, AtkUldManagerBaseType.Widget);
        frame.Begin(&unit, group, style, plates, 100);
        other.Begin(&second, group, style, plates, 100);
        other.Restore();
        Assert(another.PartsList == &list && grid.PartsList != &list, "Overlapping window unwind");
        nodes[1] = &label; nodes[2] = node;
        frame.Restore();
        Assert(grid.PartsList == &list && !frame.Detached, "Reordered node list");
        frame.Begin(&unit, group, style, plates, 100);
        nodes[2] = null;
        frame.Restore();
        Assert(frame.Detached && frame.Conflicts == 1 && grid.PartsList != &list, "Do not follow removed node");
        grid = original;
        nodes[2] = node;
        frame.Begin(&unit, group, style, plates, 100);
        var foreign = list;
        grid.PartsList = &foreign;
        frame.Restore();
        Assert(frame.Detached && frame.Conflicts == 1 && grid.PartsList == &foreign, "Quarantine an overlapping borrow");
        grid = original;

        AtkComponentNode owner = default;
        *(AtkResNode*)&owner = root;
        ((AtkResNode*)&owner)->Type = NodeType.Component;
        ((AtkResNode*)&owner)->NodeFlags |= NodeFlags.Enabled;
        var buttonGrid = original;
        AtkComponentButton button = default;
        AtkComponentBase* cm = (AtkComponentBase*)&button;
        AtkUldComponentInfo info = new() { ComponentType = ComponentType.Tab };
        owner.Component = cm;
        cm->OwnerNode = &owner;
        cm->UldManager.Objects = (AtkUldObjectInfo*)&info;
        button.ButtonBGNode = (AtkResNode*)&buttonGrid;
        button.Flags = 1u << 18;
        AtkResNode** children = stackalloc AtkResNode*[1];
        children[0] = button.ButtonBGNode;
        SetManager(&cm->UldManager, children, 1, AtkUldManagerBaseType.Component);
        nodes[3] = (AtkResNode*)&owner;
        frame.Begin(&unit, group, style, plates, 130);
        Assert(frame.Count == 2 && buttonGrid.PartsList == &plates[(int)Surface.Selected].List, "Selected tab");
        frame.Restore();
        Assert(buttonGrid.PartsList == &list && button.Flags == 1u << 18, "Tab restored without selection change");
        frame.Begin(&unit, group, style with { Tabs = false }, plates, 170);
        Assert(frame.Count == 1 && buttonGrid.PartsList == &list, "Tab switch");
        frame.Restore();

        const int iterations = 10000;
        long before = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < iterations; i++)
        {
            frame.Begin(&unit, group, style, plates, 200 + i);
            frame.Restore();
        }
        var elapsed = Stopwatch.GetElapsedTime(start);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine($"Simulated two-surface transaction, {iterations} loops in {elapsed.TotalMilliseconds:F2} ms, {bytes} managed bytes. Excludes GPU and game.");
        Assert(grid.PartsList == &list && buttonGrid.PartsList == &list && frame.Address == 0, "No lingering borrow");

        AtkComponentNode rail = owner;
        AtkComponentScrollBar scroll = default;
        AtkUldComponentInfo railInfo = new() { ComponentType = ComponentType.ScrollBar };
        AtkResNode** railNodes = stackalloc AtkResNode*[2];
        railNodes[0] = (AtkResNode*)&owner;
        railNodes[1] = null;
        rail.Component = (AtkComponentBase*)&scroll;
        rail.Component->OwnerNode = &rail;
        rail.Component->UldManager.Objects = (AtkUldObjectInfo*)&railInfo;
        SetManager(&rail.Component->UldManager, railNodes, 2, AtkUldManagerBaseType.Component);
        nodes[3] = (AtkResNode*)&rail;
        railNodes[0]->NodeId = 17;
        info.ComponentType = ComponentType.Button;
        scroll.ThumbNode = &owner;
        scroll.ThumbButton = &button;
        scroll.ScrollPosition = 55;
        frame.Begin(&unit, group, style, plates, 11000);
        Assert(frame.Count == 2 && buttonGrid.PartsList == &plates[(int)Surface.Selected].List, "Typed scrollbar thumb");
        frame.Restore();
        Assert(scroll.ScrollPosition == 55 && buttonGrid.PartsList == &list, "Scrollbar position and full restore");
        scroll.ThumbButton = null;
        frame.Begin(&unit, group, style, plates, 11010);
        Assert(frame.Count == 1 && buttonGrid.PartsList == &list, "Ambiguous scrollbar button");
        frame.Restore();
        scroll.ThumbNode = null;
        scroll.TrackNode = &owner;
        scroll.TrackButton = &button;
        frame.Begin(&unit, group, style, plates, 11020);
        Assert(buttonGrid.PartsList == &plates[(int)Surface.Panel].List, "Typed scrollbar track");
        frame.Restore();
        AtkComponentSlider slider = default;
        slider.Value = 19;
        AtkUldComponentDataSlider sliderData = default;
        sliderData.Nodes[0] = 16;
        sliderData.Nodes[1] = 17;
        sliderData.Nodes[2] = 12;
        sliderData.Nodes[3] = 19;
        var progress = original;
        railNodes[1] = (AtkResNode*)&progress;
        railNodes[1]->Height = 7;
        railNodes[1]->NodeId = 16;
        railInfo.ComponentType = ComponentType.Slider;
        *(AtkComponentBase*)&slider = *rail.Component;
        rail.Component = (AtkComponentBase*)&slider;
        rail.Component->UldManager.ComponentData = (AtkUldComponentDataBase*)&sliderData;
        frame.Begin(&unit, group, style, plates, 11030);
        Assert(frame.Count == 3 && progress.PartsList != &list && buttonGrid.PartsList != &list, "Slider fill and thumb");
        frame.Restore();
        Assert(railNodes[1]->Height == 7 && slider.Value == 19 && progress.PartsList == &list, "Slider geometry and value");
        frame.Begin(&unit, group, style with { Rails = false }, plates, 11040);
        Assert(frame.Count == 1 && progress.PartsList == &list && buttonGrid.PartsList == &list, "Rails disabled");
        frame.Restore();
        sliderData.Nodes[2] = 17;
        frame.Begin(&unit, group, style, plates, 11050);
        Assert(frame.Count == 2 && buttonGrid.PartsList == &list, "Never replace a slider value");
        frame.Restore();

        AtkComponentCheckBox checkbox = default;
        AtkImageNode checkBackground = default;
        *(AtkResNode*)&checkBackground = *node;
        var checkNode = (AtkResNode*)&checkBackground;
        checkNode->Width = checkNode->Height = 18;
        checkNode->Type = NodeType.Image;
        checkBackground.PartsList = &list;
        var mark = checkBackground;
        ((AtkResNode*)&mark)->NodeId = 25;
        AtkUldComponentDataCheckBox checkData = default;
        checkData.Nodes[1] = checkNode->NodeId;
        checkData.Nodes[2] = ((AtkResNode*)&mark)->NodeId;
        *(AtkComponentBase*)&checkbox = *rail.Component;
        rail.Component = (AtkComponentBase*)&checkbox;
        railInfo.ComponentType = ComponentType.CheckBox;
        rail.Component->UldManager.ComponentData = (AtkUldComponentDataBase*)&checkData;
        ((AtkComponentButton*)&checkbox)->ButtonBGNode = checkNode;
        ((AtkComponentButton*)&checkbox)->Flags = 1u << 18;
        railNodes[0] = checkNode; railNodes[1] = (AtkResNode*)&mark;
        frame.Begin(&unit, group, style, plates, 11060);
        Assert(frame.Count == 2 && checkNode->AddGreen > checkNode->AddRed &&
            railNodes[1]->AddGreen == 0 && checkNode->Color.A == 222, "Checkbox tint excludes checkmark and alpha");
        frame.Restore();
        Assert(checkNode->AddGreen == 0 && checkBackground.PartsList == &list, "Checkbox restored");
        frame.Begin(&unit, group, style with { Checks = false }, plates, 11070);
        Assert(frame.Count == 1 && checkNode->AddGreen == 0, "Checkbox switch");
        frame.Restore();

        AtkComponentGaugeBar gauge = default;
        *(AtkComponentBase*)&gauge = *rail.Component;
        rail.Component = (AtkComponentBase*)&gauge;
        railInfo.ComponentType = ComponentType.GaugeBar;
        gauge.BackdropImageNode = &checkBackground;
        checkNode->Width = 120;
        railNodes[1] = (AtkResNode*)&progress;
        var hud = NativeCatalog.Groups.Single(g => g.Id == "parameters");
        var selected = style with { Groups = [hud.Id] };
        Assert(NativeCatalog.Eligible(selected, hud) && !NativeCatalog.Eligible(selected, group) &&
            !NativeCatalog.Eligible(selected with { Enabled = false }, hud), "Selected groups and master disable");
        frame.Begin(&unit, hud, style, plates, 11080);
        Assert(frame.Count == 1 && checkNode->AddBlue > 0 && progress.PartsList == &list &&
            grid.PartsList == &list && checkBackground.PartsList == &list, "HUD tint excludes fill and unrelated backgrounds");
        frame.Restore();
        Assert(checkNode->AddBlue == 0, "Gauge backdrop restored");

        gauge.BorderNineGridNode = &progress;
        var manual = new HudLook { Enabled = true, Background = 0xff0000ffu, Border = 0xff00ff00u, Opacity = .5f };
        var custom = HudAppearance.Apply(selected, id => HudStudio.Resolve(manual, false, true, false));
        var originalBackdrop = checkBackground;
        var originalBorder = progress;
        frame.Begin(&unit, hud, custom, plates, 11090);
        Assert(frame.Count == 2 && checkNode->AddRed > 4 && checkNode->AddBlue == 0 && checkNode->Color.A == 111 &&
            railNodes[1]->AddGreen > 0 && railNodes[1]->AddBlue == 0 &&
            railNodes[1]->Color.A == 222 && progress.PartsList == &list, "Independent gauge tint, opacity and border");
        frame.Restore();
        Assert(new ReadOnlySpan<byte>(&checkBackground, sizeof(AtkImageNode)).SequenceEqual(
            new ReadOnlySpan<byte>(&originalBackdrop, sizeof(AtkImageNode))) &&
            new ReadOnlySpan<byte>(&progress, sizeof(AtkNineGridNode)).SequenceEqual(
            new ReadOnlySpan<byte>(&originalBorder, sizeof(AtkNineGridNode))), "Exact native gauge restoration");
        var rimOnly = HudAppearance.Apply(selected, id =>
            HudStudio.Resolve(new HudLook { Enabled = true, Border = 0xffff0000u }, false, true, false));
        frame.Begin(&unit, hud, rimOnly, plates, 11095);
        Assert(checkNode->Color.A == 222 && railNodes[1]->AddBlue > 0 && railNodes[1]->AddGreen == 0,
            "Changing the border alone preserves native backdrop alpha");
        frame.Restore();
        var replacement = HudAppearance.Apply(selected, id => HudStudio.Resolve(manual, true, true, false));
        frame.Begin(&unit, hud, replacement, plates, 11100);
        Assert(frame.Count == 0 && checkNode->Color.A == 222 && railNodes[1]->AddGreen == 0,
            "Active HUD replacement suppresses native tint");
        frame.Restore();
        frame.Begin(&unit, NativeCatalog.Groups.Single(g => g.Id == "party"), custom, plates, 11110);
        Assert(node->Color.A == 111 && node->AddRed > 4 && node->AddBlue == 0 && grid.PartsList == &list,
            "Party backing changes in place without replacing art");
        frame.Restore();
        Assert(node->Color.A == 222 && node->AddRed == 4, "Party backing restored");
    }
}
