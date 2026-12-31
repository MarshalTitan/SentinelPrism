using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

// A draw transaction borrows only parts and colours. Never change node geometry,
// selection, event handlers, text, visibility flags or the game's resource objects.
internal sealed unsafe partial class NativeDraw
{
    private enum TintOnly { No, CheckOn, CheckOff, Gauge, GaugeBorder, HideChrome, MapTrim, Detail, CheckFace, Discipline }

    private struct Undo
    {
        public AtkResNode* Owner;
        public AtkComponentBase* Component;
        public AtkResNode* Child;
        public AtkComponentBase* NestedButton;
        public AtkResNode* Node;
        public int OwnerIndex, ChildIndex, NodeIndex;
        public NodeType Type;
        public uint NodeId;
        public Slice Before;
        public MenuPath Menu;
        public AtkUldPartsList* OriginalImage;
        public ushort ImageId;
        public byte Wrap;
        public AtkUldPartsList* Borrowed;
        public Paint Original, Applied;
        public InkChange Ink;
        public Surface Kind;
        public bool Symbol, Cleared;
        public uint SourcePart, SourceSheet;
        public ushort U, V, W, H;
    }

    private readonly struct Slice(AtkNineGridNode* grid)
    {
        private readonly AtkUldPartsList* list = grid->PartsList;
        private readonly uint id = grid->PartId;
        private readonly short top = grid->TopOffset, bottom = grid->BottomOffset,
            left = grid->LeftOffset, right = grid->RightOffset;
        private readonly byte partsType = grid->PartsTypeRenderType;

        internal void Restore(AtkNineGridNode* grid)
        {
            grid->TopOffset = top;
            grid->BottomOffset = bottom;
            grid->LeftOffset = left;
            grid->RightOffset = right;
            grid->PartsTypeRenderType = partsType;
            grid->PartId = id;
            grid->PartsList = list;
        }
    }

    private struct Paint
    {
        private short red, green, blue, red2, green2, blue2;
        private byte alpha, alpha2, r, g, b, r2, g2, b2;

        public Paint(AtkResNode* n)
        {
            red = n->AddRed; green = n->AddGreen; blue = n->AddBlue;
            red2 = n->AddRed_2; green2 = n->AddGreen_2; blue2 = n->AddBlue_2;
            r = n->MultiplyRed; g = n->MultiplyGreen; b = n->MultiplyBlue;
            r2 = n->MultiplyRed_2; g2 = n->MultiplyGreen_2; b2 = n->MultiplyBlue_2;
            alpha = n->Color.A; alpha2 = n->Alpha_2;
        }

        public void ClearNativeTint()
        {
            red = green = blue = red2 = green2 = blue2 = 0;
            r = g = b = r2 = g2 = b2 = 100;
        }

        public void ShadeDiscipline(bool active, NativeStyle style, float glow)
        {
            // Use the source alpha exactly. A small amount of the original
            // luminance keeps the moving bevel without bringing back gold.
            var accent = GlassAtlas.Color(style.Accent);
            var ink = active ? Vector3.Lerp(new(.045f,.35f,.73f), accent, .36f)
                             : GlassAtlas.InactiveTint(style);
            ink = Vector3.Min(ink + new Vector3(glow * .10f),
                active ? new Vector3(.31f,.45f,.81f) : new Vector3(.12f,.18f,.23f));
            red = red2 = (short)MathF.Round(ink.X * 255);
            green = green2 = (short)MathF.Round(ink.Y * 255);
            blue = blue2 = (short)MathF.Round(ink.Z * 255);
            r = g = b = r2 = g2 = b2 = active ? (byte)14 : (byte)9;
        }

        public void LiftCaption(byte minimum)
        {
            if (alpha!=0 && alpha<minimum) alpha=minimum;
            if (alpha2!=0 && alpha2<minimum) alpha2=minimum;
        }

        public void Tint(Vector3 v, float opacity)
        {
            static short Add(short x, float a) => (short)Math.Clamp(x + (int)MathF.Round(a), -255, 255);
            red = Add(red, v.X); green = Add(green, v.Y); blue = Add(blue, v.Z);
            red2 = Add(red2, v.X); green2 = Add(green2, v.Y); blue2 = Add(blue2, v.Z);
            alpha = (byte)MathF.Round(alpha * opacity);
            alpha2 = (byte)MathF.Round(alpha2 * opacity);
        }

        // Merge field-by-field. A newer tint or native timeline change wins.
        public readonly bool Replace(AtkResNode* n, Paint expected)
        {
            bool ok = true;
            if (n->AddRed == expected.red) n->AddRed = red; else ok = false;
            if (n->AddGreen == expected.green) n->AddGreen = green; else ok = false;
            if (n->AddBlue == expected.blue) n->AddBlue = blue; else ok = false;
            if (n->AddRed_2 == expected.red2) n->AddRed_2 = red2; else ok = false;
            if (n->AddGreen_2 == expected.green2) n->AddGreen_2 = green2; else ok = false;
            if (n->AddBlue_2 == expected.blue2) n->AddBlue_2 = blue2; else ok = false;
            if (n->MultiplyRed == expected.r) n->MultiplyRed = r; else ok = false;
            if (n->MultiplyGreen == expected.g) n->MultiplyGreen = g; else ok = false;
            if (n->MultiplyBlue == expected.b) n->MultiplyBlue = b; else ok = false;
            if (n->MultiplyRed_2 == expected.r2) n->MultiplyRed_2 = r2; else ok = false;
            if (n->MultiplyGreen_2 == expected.g2) n->MultiplyGreen_2 = g2; else ok = false;
            if (n->MultiplyBlue_2 == expected.b2) n->MultiplyBlue_2 = b2; else ok = false;
            if (n->Color.A == expected.alpha) n->Color.A = alpha; else ok = false;
            if (n->Alpha_2 == expected.alpha2) n->Alpha_2 = alpha2; else ok = false;
            return ok;
        }
    }

    private readonly Undo[] undo = new Undo[192];
    private readonly HoverMotion motion = new();
    private AtkUnitBase* unit;
    public nint Address => (nint)unit;
    public int Count { get; private set; }
    public int Conflicts { get; private set; }
    public bool Detached { get; private set; }
    public int Depth;
    public string GroupId = "";
    internal string LastWindow => name;

    private static bool Valid(AtkUldManager* m) => m->NodeList != null &&
        m->NodeListCount is > 0 and <= 4096 && m->NodeListCount <= m->NodeListSize;

    private static bool Visible(AtkResNode* n) => n != null && (n->NodeFlags & NodeFlags.Visible) != 0;
    private static bool IsComponent(AtkResNode* n) => (ushort)n->Type >= 1000;
    private static bool Backing(AtkResNode* n, int w, int h) =>
        Visible(n) && n->Type == NodeType.NineGrid && n->Width >= w && n->Height >= h &&
        n->Width <= 8192 && n->Height <= 8192 && n->Color.A > 0;

    public void Begin(AtkUnitBase* addon, NativeGroup group, NativeStyle style, NativeAtlas.Plate* plates, long now,
        string addonName = "", NativeAtlas.Plate* icons = null, Recognition? engine = null)
    {
        if (group.Hud) style = style.ForGroup(group.Id);
        ApplyNative(addon, group, style, plates, now, addonName, icons, engine);
        if (!group.Hud)
        {
            Supplement(style,plates,now);
            ControlLabels(style);
            PanelLabels(style);
        }
    }

    private void ApplyNative(AtkUnitBase* addon, NativeGroup group, NativeStyle style, NativeAtlas.Plate* plates, long now,
        string addonName, NativeAtlas.Plate* icons, Recognition? engine)
    {
        if (unit != null) throw new InvalidOperationException("Nested use of one native transaction");
        Conflicts = 0;
        Detached = false;
        Depth = 0;
        GroupId = group.Id;
        recognition = engine;
        shared = Withheld = Review = false;
        ShapeHash = Potential = Uncertain = Verified = Compatible = fixedCount = heldCount = 0;
        PrepareInk(style);
        Configure(addonName, style, icons);
        DisciplineStatus="";
        if (addon == null || !style.Enabled ||
            group.Hud && (group.Id == "chat" || style.HudStyles != null) && !NativeCatalog.Eligible(style,group)) return;
        unit = addon;
        if (style.PackOnly) return;
        var manager = &unit->UldManager;
        if (!Visible(unit->RootNode) || manager->LoadedState != AtkLoadState.Loaded ||
            !Valid(manager) || manager->BaseType != AtkUldManagerBaseType.Widget)
            return;

        if (group.Id is "frames" or "adaptive" or "lobby")
        {
            if (group.Id == "frames") StandardFrames(style, plates);
            if (group.Id == "lobby") Lobby(style, plates, now, group);
            else Adaptive(group, style, plates, now);
            return;
        }
        if (name=="CharacterClass" && hasSymbols && style.JobIcons) ClassSymbols(style);
        if (name is "CharacterClass" or "Character") DisciplineSwitch(style,plates,now);
        if (name is "Achievement" or "AchievementInfo") AchievementMeters(style,plates);
        if (Notice || Toolbar) Supplement(style,plates,now,details:true);
        if (group.Id == "chat")
        {
            Chat(style, plates, now);
            return;
        }
        if (hasSymbols && name is ("_MainCommand" or "_MainCross" or "ActionMenu" or "SystemMenu"))
        {
            MenuSymbols(style);
            hasSymbols = false; // the command pass already inspected all visible levels
        }
        bool broadHud = group.Id is "party" or "alliance" or "hotbars" or "cross" or "tracker" or "notify" or "map";
        int largest = -1;
        long best = 0;
        int budget = 6144;
        for (int i = 0; i < manager->NodeListCount && Count < undo.Length && budget > 0; ++i)
        {
            var n = manager->NodeList[i];
            if (!Visible(n)) continue;
            if (IsComponent(n))
            {
                Component(i, group, style, plates, now, ref budget);
                continue;
            }

            if (n->Type == NodeType.Image && hasSymbols)
                Symbol(-1, i, null, n, style);
            if (Canvas)
            {
                if (style.Panels) MapTrim(-1, i, n, style, plates);
                continue;
            }
            if (group.Hud && !broadHud) continue;
            if (style.Panels && QueueFace(-1, i, n, style, plates)) continue;
            if (SpecialPanel(-1, i, n, style, plates)) continue;
            if (popup)
            {
                if (CompactTip ? SlotBacking(n) :
                    (style.Panels || group.Id == "item") && n->Width >= 48 && n->Height >= 12 &&
                    (Sheet(n) == Asset.List || TipBacking(n) || n->Type == NodeType.NineGrid &&
                        (n->Height >= 32 || name is "ContextMenuTitle" or "AddonContextMenuTitle" ||
                         n->Height >= unit->RootNode->Height * .78f)))
                {
                    int before = Count;
                    PaintGrid(-1,i,Surface.Tooltip,style,plates,0);
                    if (Count > before) PopupFrames++;
                }
                continue;
            }
            if (rows && style.Panels && Strip(n) && (n->Height < 40 || name == "ActionMenu"))
            {
                Row(-1, i, n, style, plates);
                continue;
            }
            if (!Backing(n, 76, 30) && !(paper && PaperImage(n))) continue;
            long area = (long)n->Width * n->Height;
            // HUD never replaces the artwork, and only a broad plate spanning
            // most of the root qualifies. Skip cells, cooldowns and status rows.
            var root = unit->RootNode;
            if (group.Hud && (root->Width == 0 || root->Height == 0 ||
                n->Width < root->Width * .72f || n->Height < root->Height * .72f)) continue;
            if (area > best) { largest = i; best = area; }
        }

        if (Canvas) return;
        if (largest < 0)
        {
            // Some windows put the gradient outside the window component.
            if (Framed)
                for (int i = 0; i < manager->NodeListCount && budget-- > 0; i++)
                {
                    var n = manager->NodeList[i];
                    if (Visible(n) && FrameAsset(n)) Hide(-1, i, style, plates);
                }
            return;
        }
        bool standalone = unit->WindowNode == null || group.Id == "item";
        var primary = manager->NodeList[largest];
        if (group.Hud)
        {
            PaintGrid(-1, largest, Surface.Window, style, null, 0);
            return;
        }
        // A root-sized frame can sit outside the Window component. Avoid
        // stacking a second translucent shell over a matching window.
        bool duplicate = Framed && FrameAsset(primary) && Full(primary, unit->RootNode);
        if (duplicate)
            Hide(-1, largest, style, plates);
        else if (standalone || style.Panels || paper)
        {
            int before = Replaced;
            PaintGrid(-1, largest, group.Id == "item" ? Surface.Tooltip : paper ? Surface.Paper :
                standalone ? Surface.Window : Surface.Panel, style, plates, 0);
            if (Replaced > before && (standalone || paper) && Full(primary, unit->RootNode)) Framed = true;
        }
        for (int i = 0; i < manager->NodeListCount && Count < undo.Length && budget-- > 0; i++)
        {
            var n = manager->NodeList[i];
            if (i == largest || !Visible(n)) continue;
            if (SpecialPanel(-1, i, n, style, plates)) continue;
            if (Framed && (FrameAsset(n) || Backing(n, 76, 30) && Full(primary, unit->RootNode) &&
                n->Width == primary->Width && n->Height == primary->Height &&
                n->X == primary->X && n->Y == primary->Y && n->ParentNode == primary->ParentNode))
                Hide(-1, i, style, plates);
            else if (style.Panels && (Backing(n, 96, 56) || paper && PaperImage(n)) &&
                (paper || (long)n->Width * n->Height < best * .90))
                PaintGrid(-1, i, paper ? Surface.Paper : Surface.Panel, style, plates, 0);
        }
    }

    private void Component(int parent, NativeGroup group, NativeStyle style, NativeAtlas.Plate* plates, long now, ref int budget)
    {
        var owner = (AtkComponentNode*)unit->UldManager.NodeList[parent];
        var component = owner->Component;
        if ((AtkResNode*)owner==disciplineOwner || !Ready(component, owner)) return;
        var m = &component->UldManager;
        var type = ((AtkUldComponentInfo*)m->Objects)->ComponentType;
        if (name == "_NaviMap")
        {
            // Only inspect the map control icons, never the map component's
            // render texture, mask, player cone, markers or weather display.
            if (type == ComponentType.Button && iconSheet != null)
                for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
                {
                    var icon = m->NodeList[j];
                    if (Visible(icon) && icon->Type == NodeType.Image) Symbol(parent, j, component, icon, style);
                }
            return;
        }
        if (Canvas && type == ComponentType.Window)
        {
            if (name is "AreaMap" or "TelepotTown" && style.Panels)
                for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
                    MapTrim(parent, j, m->NodeList[j], style, plates);
            return;
        }
        if (Canvas && type is not (ComponentType.Tab or ComponentType.RadioButton or ComponentType.List or
            ComponentType.TreeList or ComponentType.ListItemRenderer or ComponentType.Button or
            ComponentType.CheckBox or ComponentType.DropDownList or ComponentType.ScrollBar or ComponentType.Slider))
            return;
        if (type == ComponentType.NumericInput && !group.Hud && style.Buttons)
            Steppers(parent, component, style, plates, now, ref budget);
        if (type == ComponentType.DropDownList)
        {
            if (!group.Hud && style.Buttons) DropDown(parent, component, style, plates, ref budget);
            return;
        }
        if (type is not (ComponentType.ScrollBar or ComponentType.Slider or ComponentType.GaugeBar or ComponentType.CheckBox or ComponentType.NumericInput) &&
            !group.Hud && (hasSymbols || style.Tabs || extended && (style.Buttons || style.Panels)))
            Inside(parent, component, style, plates, now, ref budget);
        if (type == ComponentType.Base && style.Panels)
        {
            if (QueuePanel)
            {
                for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
                    QueueFace(parent, j, m->NodeList[j], style, plates);
            }
            else if (popup) Menu(parent,-1,component,style,plates,ref budget);
            else if (LogSection)
                for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
                {
                    var piece = m->NodeList[j];
                    if (!SpecialPanel(parent, j, piece, style, plates))
                        Row(parent, j, piece, style, plates);
                }
            return;
        }
        if (type == ComponentType.Window)
        {
            if (!group.Hud && !Canvas) Frame(parent, component, style, plates, ref budget);
            return;
        }
        if (type is ComponentType.Tab or ComponentType.RadioButton)
        {
            if (style.Tabs && !group.Hud)
                Tab(parent, component, style, plates, now, ref budget);
            return;
        }
        if (rows && style.Panels && type is ComponentType.List or ComponentType.TreeList or ComponentType.ListItemRenderer)
        {
            Rows(parent, component, type, style, plates, ref budget);
            return;
        }
        if (type is ComponentType.ScrollBar or ComponentType.Slider)
        {
            if (!group.Hud && style.Rails) Rail(parent, component, type, style, plates, now, ref budget);
            return;
        }
        if (type == ComponentType.CheckBox)
        {
            // Some visibility toggles, including headgear, expose their
            // glyph as an image in a CheckBox instead of a Button.
            if (iconSheet != null && !group.Hud && name is ("Character" or "CharacterClass" or "MiragePrismMiragePlate" or "GearSetList"))
                for (int j = 0; j < m->NodeListCount && budget-- > 0; ++j)
                {
                    var icon = m->NodeList[j];
                    if (Visible(icon) && icon->Type == NodeType.Image) Symbol(parent, j, component, icon, style);
                }
            if (group.Hud || !style.Checks || m->ComponentData == null) return;
            var b = (AtkComponentButton*)component;
            var data = (AtkUldComponentDataCheckBox*)m->ComponentData;
            uint backgroundId = data->Nodes[1];
            if (backgroundId == 0 || backgroundId == data->Nodes[0] || backgroundId == data->Nodes[2]) return;
            for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
            {
                var n = m->NodeList[j];
                if (n == null || n != b->ButtonBGNode || n->NodeId != backgroundId ||
                    n->Width is < 8 or > 64 || n->Height is < 8 or > 64) continue;
                // Only tint the original background. Keep the entire timeline,
                // checkmark, focus, disabled alpha and dimensions intact.
                PaintGrid(parent, j, Surface.Button, style, null, 0,
                    tint: (b->Flags & (1u << 18)) != 0 ? TintOnly.CheckOn : TintOnly.CheckOff);
                return;
            }
            return;
        }
        if (type == ComponentType.Button)
        {
            if (!group.Hud && style.Buttons) Button(parent, -1, component, style, plates, now, ref budget);
            else if (!group.Hud && style.Tabs) SplitControl(parent, -1, component, style, plates, now, ref budget);
            return;
        }
        bool border = type == ComponentType.GaugeBar;
        bool input = type is ComponentType.TextInput or ComponentType.NumericInput;
        if (!style.Panels || !(border || input) || group.Hud && !border) return;

        var exact = border ? (AtkResNode*)((AtkComponentGaugeBar*)component)->BorderNineGridNode : null;
        if (border && exact == null && !group.Hud) return;
        long area = 0;
        int background = -1;
        for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
        {
            var n = m->NodeList[j];
            if (n == null) continue;
            if (border && group.Hud && n == (AtkResNode*)((AtkComponentGaugeBar*)component)->BackdropImageNode &&
                n->Type == NodeType.Image && n->Width >= 32 && n->Height is >= 3 and <= 64)
                PaintGrid(parent, j, Surface.Panel, style, null, 0, tint: TintOnly.Gauge);
            if (border && exact == null) continue;
            if (Canvas && n->Height > 48) continue;
            if (exact != null && n != exact || !Backing(n, 32, border ? 4 : 14)) continue;
            long size = (long)n->Width * n->Height;
            if (size > area) { area = size; background = j; }
        }
        if (background < 0) return;
        // Changing the backdrop alone must leave the original rim and alpha intact.
        bool customBorder = group.Hud && style.TintHudBorder;
        var rim = customBorder ? style : style.HudOriginal ?? style;
        PaintGrid(parent, background, Surface.Panel, rim, border || group.Hud ? null : plates, 0,
            tint: customBorder ? TintOnly.GaugeBorder : TintOnly.No);
    }

    // Only direct, explicitly declared rail children. The ULD slider assigns
    // 0 to progress, 1 to the thumb, 2 to the number, and 3 to the track.
    // Scrollbars provide typed pointers. No fallback to arbitrary artwork.
    private void Rail(int parent, AtkComponentBase* component, ComponentType type, NativeStyle style,
        NativeAtlas.Plate* plates, long now, ref int budget)
    {
        var m = &component->UldManager;
        bool slider = type == ComponentType.Slider;
        var data = slider ? (AtkUldComponentDataSlider*)m->ComponentData : null;
        var scroll = slider ? null : (AtkComponentScrollBar*)component;
        if (slider && data == null) return;
        for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
        {
            var n = m->NodeList[j];
            if (!Visible(n) || n->NodeId == 0) continue;
            if (slider && n->NodeId == data->Nodes[0] && n->NodeId != data->Nodes[2] &&
                Backing(n, 4, 4) && Math.Min(n->Width, n->Height) <= 24)
            {
                PaintGrid(parent, j, Surface.Selected, style, plates, 0);
                continue;
            }
            if (!IsComponent(n)) continue;
            var child = (AtkComponentNode*)n;
            bool thumb = slider ? n->NodeId == data->Nodes[1] : child == scroll->ThumbNode;
            bool track = slider ? n->NodeId == data->Nodes[3] : child == scroll->TrackNode;
            if (thumb == track || (slider && n->NodeId == data->Nodes[2])) continue;
            var button = (AtkComponentButton*)child->Component;
            if (button == null || (!slider && button != (thumb ? scroll->ThumbButton : scroll->TrackButton))) continue;
            var cm = child->Component;
            var parts = &cm->UldManager;
            if (cm->OwnerNode != child || parts->BaseType != AtkUldManagerBaseType.Component ||
                parts->Objects == null || !Valid(parts) ||
                (parts->LoadedState != AtkLoadState.Loaded && (cm->ComponentFlags & 1) == 0) ||
                ((AtkUldComponentInfo*)parts->Objects)->ComponentType != ComponentType.Button) continue;
            int found = -1;
            bool focus = unit->FocusNode == n || unit->ComponentFocusNode == n;
            for (int k = 0; k < parts->NodeListCount && budget-- > 0; k++)
            {
                var piece = parts->NodeList[k];
                if (piece == null) continue;
                if (piece == unit->CursorTarget || piece == unit->FocusNode) focus = true;
                if (piece == button->ButtonBGNode && Backing(piece, 4, 4)) found = k;
            }
            if (found < 0) continue;
            float glow = (n->NodeFlags & NodeFlags.Enabled) == 0 ? 0 :
                motion.Sample(unit->Id, ((AtkResNode*)component->OwnerNode)->NodeId * 31 + n->NodeId, now, focus, style);
            PaintGrid(parent, found, thumb ? Surface.Selected : Surface.Panel, style, plates, glow, j);
        }
    }

    private void PaintGrid(int parent, int index, Surface kind, NativeStyle style, NativeAtlas.Plate* plates, float glow,
        int childIndex = -1, TintOnly tint = TintOnly.No, int symbol = -1,
        MenuPath* path = null, AtkResNode* leaf = null, bool discipline = false)
    {
        if (Count >= undo.Length) return;
        AtkResNode* owner = parent < 0 ? null : unit->UldManager.NodeList[parent];
        var cm = owner == null ? null : ((AtkComponentNode*)owner)->Component;
        var child = childIndex < -1 ? Renderer(cm, childIndex) :
            childIndex < 0 ? null : cm->UldManager.NodeList[childIndex];
        if (childIndex != -1 && child == null) return;
        var nested = child == null ? null : ((AtkComponentNode*)child)->Component;
        var n = path != null ? leaf : nested != null ? nested->UldManager.NodeList[index] :
            cm == null ? unit->UldManager.NodeList[index] : cm->UldManager.NodeList[index];
        if (!Visible(n) || n->Type is not (NodeType.NineGrid or NodeType.Image)) return;
        // Verified symbols use row-local coordinates, often (0,0) even far below the switch.
        if (symbol<0 && !discipline && InDisciplineStrip(n,owner,child,path)) return;
        for (int i = 0; i < Count; ++i) if (undo[i].Node == n) return;
        var grid = n->Type == NodeType.NineGrid ? (AtkNineGridNode*)n : null;
        var list = grid == null ? ((AtkImageNode*)n)->PartsList : grid->PartsList;
        uint partId = grid == null ? ((AtkImageNode*)n)->PartId : grid->PartId;
        if (list == null || list->Parts == null || list->PartCount is 0 or > 4096 || partId >= list->PartCount)
            return;
        var asset = list->Parts[partId].UldAsset;
        // A kernel/crest texture already installed by another provider is not ours.
        if (asset == null || asset->AtkTexture.TextureType != TextureType.Resource || asset->AtkTexture.Resource == null)
        {
            Conflicts++;
            return;
        }

        if (shared && (asset->AtkTexture.Resource->IconId is not (0 or uint.MaxValue) ||
            !Allow(nested != null && symbol < 0 ? child : owner,nested != null && symbol < 0 ? nested : cm,n,list->Parts[partId],asset->AtkTexture.Resource->TexPathHash,kind,symbol))) return;
        if (plates != null && symbol < 0 && tint == TintOnly.No)
            kind = GlassAtlas.Highlight(kind, glow, style);
        ref var change = ref undo[Count];
        change = new Undo
        {
            Owner = owner, OwnerIndex = parent, Component = cm, Node = n, NodeIndex = index,
            Child = child, ChildIndex = childIndex, NestedButton = nested, Type = n->Type,
            NodeId = n->NodeId, Original = new Paint(n), Before = grid == null ? default : new Slice(grid),
            Kind = kind, Symbol = symbol >= 0, Cleared = tint == TintOnly.HideChrome,
            SourcePart = partId, SourceSheet = asset->AtkTexture.Resource->TexPathHash,
            U = list->Parts[partId].U, V = list->Parts[partId].V,
            W = list->Parts[partId].Width, H = list->Parts[partId].Height
        };
        if (path != null) change.Menu = *path;
        if (symbol >= 0 && (grid != null || iconSheet == null || symbol >= IconArt.LiveCount)) return;
        var plate = symbol >= 0 ? iconSheet + symbol : plates == null ? null : plates + (int)kind;
        if ((tint is TintOnly.No or TintOnly.HideChrome) && plate != null && plate->List.Parts != null &&
            plate->List.PartCount == 1 &&
            (grid == null || grid->BlendMode == 0))
            change.Borrowed = &plate->List;
        if (grid == null && tint == TintOnly.No && change.Borrowed == null) return;
        if (grid == null && change.Borrowed != null)
        {
            change.OriginalImage = list;
            change.ImageId = (ushort)partId;
            change.Wrap = ((AtkImageNode*)n)->WrapMode;
        }
        var color = GlassAtlas.Color(kind == Surface.Selected ? style.Accent : style.Tint);
        var addition = GlassAtlas.Color(style.Accent) * glow * 53f;
        var opacity = 1f;
        if (tint == TintOnly.HideChrome)
        {
            addition = Vector3.Zero;
            opacity = 0;
            Hidden++;
        }
        else if (tint != TintOnly.No)
        {
            addition = tint switch
            {
                TintOnly.GaugeBorder => GlassAtlas.Color(style.Accent) * (69f - GlassAtlas.Clamp(style.Contrast) * 36f),
                TintOnly.Detail => GlassAtlas.Color(style.Accent) * 105f + new Vector3(8),
                TintOnly.CheckFace => GlassAtlas.Color(style.Tint) * 83f - new Vector3(18),
                TintOnly.MapTrim => GlassAtlas.Color(style.Accent) * 133f - new Vector3(74,59,22),
                TintOnly.CheckOn => new Vector3(5, 56, 24),
                TintOnly.CheckOff => new Vector3(11),
                _ => color * 32f,
            };
            if (style.FadeHudBackground && tint == TintOnly.Gauge)
                opacity = GlassAtlas.Clamp(style.Opacity);
        }
        else if (change.Borrowed == null)
        {
            addition += kind switch
            {
                Surface.Selected => new Vector3(36, 98, 134),
                Surface.Inactive => new Vector3(-35),
                _ => color * (69f - GlassAtlas.Clamp(style.Contrast) * 36f)
            };
            opacity = style.FadeHudBackground ? GlassAtlas.Clamp(style.Opacity) : Math.Max(.5f, GlassAtlas.Clamp(style.Opacity, .85f));
        }
        else if (style.HudOriginal is { } atlasStyle && GroupId == "chat" && symbol < 0)
        {
            // Keep the shared atlas intact. Tint only the borrowed chat plate
            // during this transaction and retain any native fade on the node.
            bool selected = kind == Surface.Selected;
            addition += (selected ? style.Accent - atlasStyle.Accent : style.Tint - atlasStyle.Tint) * 110f;
            if (kind is Surface.Window or Surface.Inactive)
                opacity = GlassAtlas.Clamp(style.Opacity / Math.Max(.01f, atlasStyle.Opacity));
        }
        change.Applied = change.Original;
        if (change.Borrowed != null)
        {
            // Preserve intentional disabled appearance on buttons and symbols.
            if (path != null && path->Depth>0 ? (((AtkResNode*)path->Steps[path->Depth-1].Owner)->NodeFlags & NodeFlags.Enabled)!=0 :
                kind is not (Surface.Button or Surface.Inactive or Surface.ButtonShine or Surface.InactiveShine) || owner == null ||
                (owner->NodeFlags & NodeFlags.Enabled) != 0)
                change.Applied.ClearNativeTint();
            if (tint != TintOnly.HideChrome) Replaced++;
            if (symbol >= 0) SymbolsDrawn++;
        }
        if (tint == TintOnly.Discipline)
            change.Applied.ShadeDiscipline(kind == Surface.Selected, style, glow);
        else
            change.Applied.Tint(addition, opacity);
        // The undo entry is live before the first field changes.
        Count++;
        if (change.Borrowed != null && grid == null)
        {
            var image = (AtkImageNode*)n;
            image->PartId = 0;
            image->WrapMode = 2; // stretch one complete texture over the existing node
            image->PartsList = change.Borrowed;
        }
        else if (change.Borrowed != null)
        {
            short slice = (short)Math.Min((int)plate->Slice, (Math.Min((int)n->Width, n->Height) - 1) / 2);
            grid->PartId = 0;
            grid->PartsTypeRenderType = 0;
            grid->TopOffset = grid->BottomOffset = grid->LeftOffset = grid->RightOffset = slice;
            grid->PartsList = change.Borrowed;
        }
        change.Applied.Replace(n, change.Original);
    }

    // Check the live owner's list before dereferencing an earlier node address.
    // A reordered list is fine. A removed node must not be dereferenced.
    private static bool Present(AtkUldManager* m, int index, AtkResNode* node)
    {
        if (!Valid(m)) return false;
        if (index >= 0 && index < m->NodeListCount && m->NodeList[index] == node) return true;
        for (int i = 0; i < m->NodeListCount; ++i)
            if (m->NodeList[i] == node) return true;
        return false;
    }

    private bool Found(in Undo change)
    {
        var m = &unit->UldManager;
        if (change.Menu.Depth > 0) return MenuFound(in change);
        if (change.Owner != null)
        {
            if (!Present(m, change.OwnerIndex, change.Owner) || !IsComponent(change.Owner) ||
                ((AtkComponentNode*)change.Owner)->Component != change.Component) return false;
            m = &change.Component->UldManager;
            if (change.Child != null)
            {
                bool found = change.ChildIndex < -1
                    ? Renderer(change.Component, change.ChildIndex) == change.Child
                    : Present(m, change.ChildIndex, change.Child);
                if (!found || !IsComponent(change.Child) ||
                    ((AtkComponentNode*)change.Child)->Component != change.NestedButton) return false;
                m = &change.NestedButton->UldManager;
            }
        }
        return Present(m, change.NodeIndex, change.Node) &&
            change.Node->Type == change.Type && change.Node->NodeId == change.NodeId;
    }

    private void Rollback(int keep)
    {
        while (Count > keep)
        {
            ref var change = ref undo[--Count];
            if (!Found(in change))
            {
                Conflicts++;
                if (change.Borrowed != null) Detached = true;
                change = default;
                continue;
            }
            var grid = (AtkNineGridNode*)change.Node;
            if (change.Borrowed != null)
            {
                var image = (AtkImageNode*)change.Node;
                if (change.Type == NodeType.Image && image->PartsList == change.Borrowed)
                {
                    image->PartsList = change.OriginalImage;
                    image->PartId = change.ImageId;
                    image->WrapMode = change.Wrap;
                }
                else if (change.Type == NodeType.NineGrid && grid->PartsList == change.Borrowed) change.Before.Restore(grid);
                else
                {
                    // Another listener may restore its snapshot (our borrowed
                    // pointer) after this callback. Do not release the atlas.
                    Conflicts++;
                    Detached = true;
                }
            }
            bool restored=change.Original.Replace(change.Node, change.Applied);
            if (change.Type==NodeType.Text) restored &= change.Ink.Restore(change.Node);
            if (!restored) Conflicts++;
            change = default;
        }
    }

    public void Restore()
    {
        Rollback(0);
        recognition = null;
        iconSheet = null;
        disciplineOwner = null;
        stripWidth = 0;
        unit = null;
        Depth = 0;
    }
}

// Fixed-size state keyed by native IDs, never by a retained pointer.
internal sealed class HoverMotion
{
    private struct Slot { public ulong Key; public float Amount; public long Time; }
    private readonly Slot[] samples = new Slot[256];

    internal float Sample(ushort id, uint nodeId, long now, bool focused, NativeStyle style)
    {
        float target = focused ? GlassAtlas.Clamp(style.Hover) : 0;
        if (style.ReducedMotion || style.Quality == 0) return target;
        ulong key = ((ulong)id << 32) | nodeId;
        ref var slot = ref samples[(int)((id * 197u + nodeId) & 255)];
        if (slot.Key != key || now < slot.Time || now - slot.Time > 500)
            slot = new Slot { Key = key, Time = now - 16 };
        var elapsed = Math.Clamp(now - slot.Time, 0, 100);
        float speed = float.IsFinite(style.Speed) ? Math.Clamp(style.Speed, .25f, 3) : 1;
        slot.Amount += (target - slot.Amount) * (1 - MathF.Exp(-elapsed * speed / 67f));
        slot.Time = now;
        return slot.Amount;
    }
}
