using System.Runtime.InteropServices;
using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

internal static unsafe partial class SurfaceFixChecks
{
    internal static void TestSteppers()
    {
        int start = checks;
        Check(IconArt.Drawn == IconArt.Count && IconArt.StepUp != IconArt.Plus && IconArt.StepDown != IconArt.Minus,
            "Dedicated numeric signs preserve chat and map controls");
        var sheet = IconArt.Render(Style);
        var tile = new byte[IconArt.Size*IconArt.Size*4];
        foreach (var id in new[]{IconArt.StepUp,IconArt.StepDown})
        {
            IconArt.CopyCell(sheet,id,tile);
            var body = Enumerable.Range(0,32*32).Where(i=>tile[4*i+3]>0).ToArray();
            var white = body.Where(i=>tile[4*i]>210 && tile[4*i+1]>210 && tile[4*i+2]>210).ToArray();
            Check(body.Min(i=>i%32)==4 && body.Max(i=>i%32)==27 &&
                body.Min(i=>i/32)==4 && body.Max(i=>i/32)==27, "Equal gutters around the stepper face");
            Check(white.Length>=30 && white.Min(i=>i%32)+white.Max(i=>i%32)==31 &&
                white.Min(i=>i/32)+white.Max(i=>i/32)==31,"Symmetric signs on the native centre");
            // The price and quantity node art spans 21 pixels at 18 pixel centres.
            foreach (float factor in new[]{.8f,1f,1.25f,1.5f,2f})
                Check(MathF.Round(21*factor*.75f)<MathF.Round(18*factor), "Separate visible faces at scaled centres");
        }
        Check(sizeof(AtkComponentNumericInput) == 0x338 &&
            Marshal.OffsetOf<AtkComponentNumericInput>(nameof(AtkComponentNumericInput.PlusButtonComponent)) == 0x1E8 &&
            Marshal.OffsetOf<AtkComponentNumericInput>(nameof(AtkComponentNumericInput.MinusButtonComponent)) == 0x1F0,
            "Pinned numeric input and button roles");
        AtkTextureResource resource = new() { TexPathHash = IconArt.PathHash("ui/uld/NumericStepperB.tex") };
        AtkUldAsset stock = default;
        stock.AtkTexture.TextureType = TextureType.Resource;
        stock.AtkTexture.Resource = &resource;
        AtkUldPart part = new() { UldAsset = &stock, Width = 28, Height = 28 };
        AtkUldPartsList list = new() { Parts = &part, PartCount = 1 };
        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i = 0; i < (int)Surface.Count; ++i)
            plates[i] = new NativeAtlas.Plate { List = list, Slice = 8 };
        NativeAtlas.Plate* icons = stackalloc NativeAtlas.Plate[IconArt.Count];
        new Span<NativeAtlas.Plate>(icons, IconArt.Count).Clear();
        AtkResNode root = new() { Type = NodeType.Res, Width = 480, Height = 440, NodeFlags = NodeFlags.Visible };
        AtkUnitBase unit = default;
        unit.RootNode = &root;
        var plus = OuterImage(&list, 12, 28, 28);
        var minus = OuterImage(&list, 22, 28, 28);
        var unrelated = OuterImage(&list, 32, 28, 28);
        var oldPlus = plus;
        var oldMinus = minus;
        var oldUnrelated = unrelated;
        AtkComponentButton up = default, down = default, other = default;
        AtkComponentNumericInput input = new() { PlusButtonComponent = &up, MinusButtonComponent = &down, Value = 955 };
        AtkUldComponentInfo inputType = new() { ComponentType = ComponentType.NumericInput };
        AtkUldComponentInfo buttonType = new() { ComponentType = ComponentType.Button };
        AtkComponentNode owner = default, upNode = default, downNode = default, otherNode = default;
        AtkResNode** nodes = stackalloc AtkResNode*[7];
        nodes[0] = (AtkResNode*)&owner;
        nodes[1] = (AtkResNode*)&downNode;
        nodes[2] = (AtkResNode*)&otherNode;
        nodes[3] = (AtkResNode*)&upNode;
        nodes[4] = (AtkResNode*)&minus;
        nodes[5] = (AtkResNode*)&unrelated;
        nodes[6] = (AtkResNode*)&plus;
        Component(&upNode, (AtkComponentBase*)&up, &buttonType, nodes + 6, 1, 11);
        Component(&downNode, (AtkComponentBase*)&down, &buttonType, nodes + 4, 1, 21);
        Component(&otherNode, (AtkComponentBase*)&other, &buttonType, nodes + 5, 1, 31);
        Component(&owner, (AtkComponentBase*)&input, &inputType, nodes + 1, 3, 3);
        Manager(&unit.UldManager, nodes, 1);
        var frame = new NativeDraw();
        var group = Group("RetainerSell");
        frame.Begin(&unit, group, Style, plates, 10, "RetainerSell", icons);
        var pending = frame.RequestedIcons;
        int one = pending.Take(), two = pending.Take();
        Check(one == Math.Min(IconArt.StepUp, IconArt.StepDown) && two == Math.Max(IconArt.StepUp, IconArt.StepDown) &&
            pending.Empty && frame.Count == 0, "Defer the two distinct signs without changing native fields");
        frame.Restore();
        icons[IconArt.StepUp].List = icons[IconArt.StepDown].List = list;
        var original = input;
        var savedUp = upNode;
        var savedDown = downNode;
        foreach (string name in new[] { "RetainerSell", "InputNumeric", "ConfigSystem", "CountDownSettingDialog", "PcSearchDetail", "TeleportSetting", "ShopExchangeCurrencyDialog" })
        {
            frame.Begin(&unit, Group(name), Style, plates, 15, name, icons);
            Check(plus.PartsList == &icons[IconArt.StepUp].List && minus.PartsList == &icons[IconArt.StepDown].List &&
                frame.ButtonsDrawn == 2 && frame.SymbolsDrawn == 2 && Same(&input, &original) &&
                Same(&unrelated, &oldUnrelated) && Same(&savedUp,&upNode) && Same(&savedDown,&downNode),
                "Numeric buttons leave click targets and native fields unchanged on " + name);
            frame.Restore();
            Check(Same(&plus,&oldPlus) && Same(&minus,&oldMinus) && !frame.Detached, "Exact numeric rollback on " + name);
        }
        // A list-row quantity may be nested two owners below the addon.
        AtkComponentNode container = default;
        AtkComponentBase box = default;
        AtkUldComponentInfo nestedType = new() {ComponentType=ComponentType.Base};
        Component(&container,&box,&nestedType,nodes,1,100);
        var wrapper=(AtkResNode*)&container;
        Manager(&unit.UldManager,&wrapper,1);
        foreach (string name in new[]{"RetainerSell","Bank","ShopExchangeCurrency","ItemSearchResult"})
        {
            frame.Begin(&unit,Group(name),Style,plates,19,name,icons);
            Check(frame.SymbolsDrawn==2 && plus.PartsList==&icons[IconArt.StepUp].List &&
                minus.PartsList==&icons[IconArt.StepDown].List && Same(&input,&original),"Nested amount signs "+name);
            frame.Restore();
            Check(Same(&plus,&oldPlus) && Same(&minus,&oldMinus) && !frame.Detached,"Nested amount rollback");
        }
        Manager(&unit.UldManager,nodes,1);
        foreach (var off in new[] { Style with { Icons = false }, Style with { Buttons = false } })
        {
            frame.Begin(&unit, group, off, plates, 20, "RetainerSell", icons);
            Check(frame.Count == 0 && Same(&plus,&oldPlus) && Same(&minus,&oldMinus), "Numeric opt-out");
            frame.Restore();
        }
        nodes[1]->NodeFlags &= ~NodeFlags.Enabled;
        frame.Begin(&unit, group, Style, plates, 30, "RetainerSell", icons);
        Check(frame.SymbolsDrawn == 1 && Same(&minus,&oldMinus), "Native disabled state remains visible");
        frame.Restore();
        nodes[1]->NodeFlags |= NodeFlags.Enabled;
        input.MinusButtonComponent = &up;
        frame.Begin(&unit, group, Style, plates, 40, "RetainerSell", icons);
        Check(frame.Count == 0, "Ambiguous numeric roles stay native");
        frame.Restore();
        input.MinusButtonComponent = &down;
        resource.IconId = 900001;
        frame.Begin(&unit, group, Style, plates, 50, "RetainerSell", icons);
        Check(frame.Count == 0, "Unrelated icons in a numeric control stay native");
        frame.Restore();
        resource.IconId = 0;
        var backing = Grid(&list, 40, 24, 24);
        var oldGrid = backing;
        up.ButtonBGNode = nodes[6] = (AtkResNode*)&backing;
        unit.CursorTarget = nodes[6];
        frame.Begin(&unit, group, Style, plates, 60, "RetainerSell", icons);
        Check(backing.PartsList == &plates[(int)Surface.StepperShine].List && input.Value == 955,
            "Glossy focus for a separate button background");
        frame.Restore();
        Check(Same(&backing, &oldGrid) && Same(&input, &original), "Stock grid and numeric input restored");
        Console.WriteLine($"Prism numeric control checks: {checks-start} passed");
        TestAchievementMeters();
    }
}
