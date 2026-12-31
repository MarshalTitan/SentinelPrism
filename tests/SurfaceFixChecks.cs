using FFXIVClientStructs.FFXIV.Component.GUI;
using SentinelPrism;
using Surface = SentinelPrism.GlassAtlas.Surface;

// Native structs in local storage. No dispatch through a game vtable or native setter.
internal static unsafe partial class SurfaceFixChecks
{
    private static int checks;
    private static readonly NativeStyle Style = new() { Enabled = true, ReducedMotion = true };

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
    }

    private static bool Same<T>(T* a, T* b) where T : unmanaged =>
        new ReadOnlySpan<byte>(a, sizeof(T)).SequenceEqual(new ReadOnlySpan<byte>(b, sizeof(T)));

    private static NativeGroup Group(string name) => NativeCatalog.Groups.Single(g => g.Addons.Contains(name));

    private static void Manager(AtkUldManager* m, AtkResNode** nodes, ushort count, AtkUldComponentInfo* type = null)
    {
        m->BaseType = type == null ? AtkUldManagerBaseType.Widget : AtkUldManagerBaseType.Component;
        m->LoadedState = AtkLoadState.Loaded;
        m->NodeList = nodes;
        m->NodeListCount = m->NodeListSize = count;
        m->Objects = (AtkUldObjectInfo*)type;
    }

    private static void Component(AtkComponentNode* owner, AtkComponentBase* component, AtkUldComponentInfo* type,
        AtkResNode** nodes, ushort count, uint id)
    {
        var node = (AtkResNode*)owner;
        node->NodeId = id;
        node->Type = NodeType.Component;
        node->NodeFlags = NodeFlags.Visible | NodeFlags.Enabled;
        node->Width = nodes[0]->Width;
        node->Height = nodes[0]->Height;
        node->Color.A = node->Alpha_2 = 255;
        owner->Component = component;
        component->OwnerNode = owner;
        Manager(&component->UldManager, nodes, count, type);
    }

    private static AtkNineGridNode Grid(AtkUldPartsList* list, uint id, ushort w = 360, ushort h = 300)
    {
        AtkNineGridNode grid = new() { PartsList = list, TopOffset = 3, LeftOffset = 4, RightOffset = 5, BottomOffset = 6 };
        var n = (AtkResNode*)&grid;
        n->NodeId = id;
        n->Type = NodeType.NineGrid;
        n->NodeFlags = NodeFlags.Visible;
        n->Width = w;
        n->Height = h;
        n->Color.A = 232;
        n->Alpha_2 = 226;
        n->MultiplyRed = n->MultiplyGreen = n->MultiplyBlue = 26;
        n->MultiplyRed_2 = n->MultiplyGreen_2 = n->MultiplyBlue_2 = 34;
        n->AddRed = -41;
        n->AddBlue_2 = -12;
        return grid;
    }

    public static void Run()
    {
        checks = 0;
        AtkTextureResource resource = default;
        AtkUldAsset stock = default;
        stock.AtkTexture.TextureType = TextureType.Resource;
        stock.AtkTexture.Resource = &resource;
        AtkUldPart part = new() { UldAsset = &stock, Width = 64, Height = 64 };
        AtkUldPartsList list = new() { Parts = &part, PartCount = 1 };
        NativeAtlas.Plate* plates = stackalloc NativeAtlas.Plate[(int)Surface.Count];
        for (int i = 0; i < (int)Surface.Count; i++)
            plates[i] = new NativeAtlas.Plate { List = list, Slice = 12 };

        AtkResNode root = new() { Type = NodeType.Res, Width = 360, Height = 300, NodeFlags = NodeFlags.Visible };
        AtkUnitBase unit = default;
        unit.RootNode = &root;
        MailChecks(&list,plates);
        Tabs(&unit, &list, plates);
        Windows(&unit, &list, plates);
        Rows(&unit, &list, plates);
        RealParts(&unit, &list, plates);
        ReusedRows(&unit, &list, plates);
        Palettes();
        Console.WriteLine($"Prism surface regressions: {checks} passed (synthetic native layouts)");
    }

    private static void Tabs(AtkUnitBase* unit, AtkUldPartsList* list, NativeAtlas.Plate* plates)
    {
        // The checked state swaps visibility between two pieces on one timeline.
        var hidden = Grid(list, 1, 156, 20);
        ((AtkResNode*)&hidden)->NodeFlags = 0;
        var active = Grid(list, 2, 156, 20);
        var adjacent = Grid(list, 3, 156, 20);
        var beforeHidden = hidden;
        var beforeActive = active;
        var beforeAdjacent = adjacent;
        AtkResNode** parts = stackalloc AtkResNode*[3];
        parts[0] = (AtkResNode*)&hidden;
        parts[1] = (AtkResNode*)&active;
        parts[2] = (AtkResNode*)&adjacent;
        AtkComponentRadioButton first = default, second = default;
        AtkComponentNode left = default, right = default;
        AtkUldComponentInfo type = new() { ComponentType = ComponentType.RadioButton };
        Component(&left, (AtkComponentBase*)&first, &type, parts, 2, 15);
        Component(&right, (AtkComponentBase*)&second, &type, parts + 2, 1, 16);
        var a = (AtkComponentButton*)&first;
        var b = (AtkComponentButton*)&second;
        a->ButtonBGNode = parts[0];
        b->ButtonBGNode = parts[2];
        const uint selected = 1u << 18;
        a->Flags = selected;
        AtkResNode** nodes = stackalloc AtkResNode*[2];
        nodes[0] = (AtkResNode*)&left;
        nodes[1] = (AtkResNode*)&right;
        Manager(&unit->UldManager, nodes, 2);
        var frame = new NativeDraw();
        unit->CursorTarget = parts[2];
        unit->FocusNode = nodes[1];
        frame.Begin(unit, Group("Inventory"), Style, plates, 100, "Inventory");
        Check(active.PartsList == &plates[(int)Surface.Selected].List && Same(&hidden, &beforeHidden),
            "Inventory must style the visible checked face and leave the hidden face alone");
        Check(adjacent.PartsList == &plates[(int)Surface.InactiveShine].List && b->Flags == 0,
            "Hover and focus must not select Key Items");
        var n = parts[1];
        Check(n->MultiplyRed == 100 && n->MultiplyGreen == 100 && n->MultiplyBlue == 100 &&
            n->MultiplyRed_2 == 100 && n->MultiplyGreen_2 == 100 && n->MultiplyBlue_2 == 100,
            "Selected artwork must neutralize stock multiply colours");
        frame.Restore();
        Check(Same(&active, &beforeActive) && Same(&adjacent, &beforeAdjacent) && Same(&hidden, &beforeHidden) &&
            a->Flags == selected && b->Flags == 0, "Exact tab restoration");
        unit->CursorTarget = unit->FocusNode = null;
        a->Flags = 0;
        b->Flags = selected;
        frame.Begin(unit, Group("ConfigCharacter"), Style, plates, 200, "ConfigCharacter");
        Check(active.PartsList == &plates[(int)Surface.Inactive].List &&
            adjacent.PartsList == &plates[(int)Surface.Selected].List, "Selection must follow changed native flags");
        parts[2]->MultiplyGreen = 71;
        frame.Restore();
        Check(parts[2]->MultiplyGreen == 71 && frame.Conflicts == 1 && adjacent.PartsList == list,
            "Preserve a later owner's multiply change while releasing the selected plate");
        adjacent = beforeAdjacent;
        frame.Begin(unit, Group("Inventory"), Style, null, 250, "Inventory");
        Check(parts[2]->AddBlue > parts[1]->AddBlue && adjacent.PartsList == list && active.PartsList == list,
            "Selected face must stay brighter in tint fallback");
        frame.Restore();
        frame.Begin(unit, Group("Inventory"), Style with { Tabs = false }, plates, 300, "Inventory");
        Check(frame.Count == 0 && Same(&active, &beforeActive) && Same(&adjacent, &beforeAdjacent),
            "Disabled tab styling must preserve both faces");
        frame.Restore();
    }

    private static void Windows(AtkUnitBase* unit, AtkUldPartsList* list, NativeAtlas.Plate* plates)
    {
        var front = Grid(list, 11);
        var rear = Grid(list, 12);
        var beforeFront = front;
        var beforeRear = rear;
        AtkResNode** parts = stackalloc AtkResNode*[2];
        parts[0] = (AtkResNode*)&front;
        parts[1] = (AtkResNode*)&rear;
        AtkComponentWindow window = default;
        window.OwnerUnitBase = unit;
        AtkComponentNode owner = default;
        AtkUldComponentInfo type = new() { ComponentType = ComponentType.Window };
        Component(&owner, (AtkComponentBase*)&window, &type, parts, 2, 13);
        AtkResNode** nodes = stackalloc AtkResNode*[1];
        nodes[0] = (AtkResNode*)&owner;
        unit->WindowNode = &owner;
        Manager(&unit->UldManager, nodes, 1);
        var frame = new NativeDraw();

        frame.Begin(unit, Group("Inventory"), Style, plates, 100, "Inventory");
        bool first = front.PartsList == &plates[(int)Surface.Window].List;
        bool second = rear.PartsList == &plates[(int)Surface.Window].List;
        Check(first != second, "Exactly one full-size window face should borrow artwork");
        var under = first ? parts[1] : parts[0];
        Check(under->Color.A == 0 && under->Alpha_2 == 0 && ((AtkNineGridNode*)under)->PartsList == &plates[(int)Surface.Clear].List,
            "Hide the redundant stock corners only for this draw");
        frame.Restore();
        Check(Same(&front, &beforeFront) && Same(&rear, &beforeRear), "Exact two-layer window restoration");
        frame.Begin(unit, Group("Inventory"), Style, null, 200, "Inventory");
        Check(parts[0]->Color.A > 0 && parts[0]->Alpha_2 > 0 && parts[1]->Color.A > 0 && parts[1]->Alpha_2 > 0 &&
            front.PartsList == list && rear.PartsList == list, "Tint fallback must never hide stock layers");
        frame.Restore();
        Check(Same(&front, &beforeFront) && Same(&rear, &beforeRear), "Exact tint restoration");

        for (int pass = 0; pass < 2; pass++)
        {
            if (pass == 1)
            {
                unit->WindowNode = null;
                Manager(&unit->UldManager, parts, 1);
            }
            foreach (string name in new[] { "AreaMap", "FishingNote", "_NaviMap", "TelepotTown", "TofuEdit", "TofuPreview" })
            {
                frame.Begin(unit, Group(name), Style, plates, 300, name);
                Check(frame.Count == 0 && Same(&front, &beforeFront) && Same(&rear, &beforeRear),
                    $"Protect {name} {(pass == 0 ? "window" : "standalone")} map pixels");
                frame.Restore();
            }
        }
        foreach (string name in new[] { "PvPCharacter", "PvpProfile", "Achievement", "XBMMonsterNotebook" })
        {
            frame.Begin(unit, Group(name), Style, plates, 400, name);
            Check(front.PartsList == &plates[(int)Surface.Paper].List, name + " readable paper backing");
            frame.Restore();
            Check(Same(&front, &beforeFront), name + " exact paper restoration");
        }
        front.PartId = list->PartCount;
        var invalid = front;
        frame.Begin(unit, Group("Achievement"), Style, plates, 500, "Achievement");
        Check(frame.Count == 0 && Same(&front, &invalid), "Reject out-of-range stock part");
        frame.Restore();
    }

    private static void Rows(AtkUnitBase* unit, AtkUldPartsList* list, NativeAtlas.Plate* plates)
    {
        var heading = Grid(list, 41, 160, 20);
        var before = heading;
        AtkImageNode icon = default;
        icon.PartsList = list;
        *(AtkResNode*)&icon = new AtkResNode { Type = NodeType.Image, Width = 20, Height = 20,
            NodeFlags = NodeFlags.Visible, NodeId = 42 };
        ((AtkResNode*)&icon)->Color.A = ((AtkResNode*)&icon)->Alpha_2 = 255;
        var beforeIcon = icon;
        AtkComponentListItemRenderer row = default;
        AtkComponentNode owner = default;
        AtkUldComponentInfo type = new() { ComponentType = ComponentType.ListItemRenderer };
        AtkResNode** parts = stackalloc AtkResNode*[2];
        parts[0] = (AtkResNode*)&heading;
        parts[1] = (AtkResNode*)&icon;
        Component(&owner, (AtkComponentBase*)&row, &type, parts, 2, 43);
        ((AtkComponentButton*)&row)->ButtonBGNode = parts[0];
        AtkResNode** nodes = stackalloc AtkResNode*[1];
        nodes[0] = (AtkResNode*)&owner;
        Manager(&unit->UldManager, nodes, 1);
        var frame = new NativeDraw();
        foreach (string name in new[] { "ContentsNote", "FishingNote" })
        {
            frame.Begin(unit, Group(name), Style, plates, 100, name);
            Check(heading.PartsList == &plates[(int)Surface.Row].List && Same(&icon, &beforeIcon),
                name + " short wide heading only");
            frame.Restore();
            Check(Same(&heading, &before) && Same(&icon, &beforeIcon), name + " exact heading restoration");
        }
        list->Parts->UldAsset->AtkTexture.TextureType = TextureType.KernelTexture;
        frame.Begin(unit, Group("ContentsNote"), Style, plates, 200, "ContentsNote");
        Check(frame.Count == 0 && Same(&heading, &before), "Skip externally owned heading texture");
        frame.Restore();
        list->Parts->UldAsset->AtkTexture.TextureType = TextureType.Resource;
    }
}
