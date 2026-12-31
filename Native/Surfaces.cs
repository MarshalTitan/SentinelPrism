using FFXIVClientStructs.FFXIV.Component.GUI;
using Surface = SentinelPrism.GlassAtlas.Surface;

namespace SentinelPrism;

internal sealed unsafe partial class NativeDraw
{
    private enum Asset { Unknown, Shell, Gradient, Paper, Strip, Tab, List, Button, Split, Tip, Spellbook, Duty, Compass, Map, Queue, Chat }
    private static readonly Dictionary<uint, Asset> Known = Index();
    private static Dictionary<uint, Asset> Index()
    {
        Dictionary<uint, Asset> result = [];
        foreach (string skin in new[] { "WindowA", "WindowB", "WindowF", "WindowH", "WindowPvP" })
        foreach (string state in new[] { "", "_Bg", "_BgNormal", "_BgSelected" })
        foreach (string side in new[] { "_Corner", "_H", "_V", "_HV" })
            IconArt.RegisterSheet(result, skin + state + side, Asset.Shell);
        foreach (string sheet in new[] { "WindowA_Gradation", "WindowA_Gradiant", "WindowB_Gradation" })
            IconArt.RegisterSheet(result, sheet, Asset.Gradient);
        foreach (string sheet in new[] { "WindowB", "Journal", "Journal_Frame", "Achievement", "AchievementInfo",
            "MonsterNoteBook", "XBMMonsterNotebook", "XBMMonsterBookDetail", "PvpProfile", "PvP", "Orchestrion", "OrchestrionSubWindow", "VVDFinder" })
            IconArt.RegisterSheet(result, sheet, Asset.Paper);
        foreach (string sheet in new[] { "ListItemA", "ListItemB", "ListItemC", "ListItem", "ListItemPvP", "ActionMenu2", "ActionContents", "ContentsNote", "TreeList", "MonsterNote", "MonsterNoteBook_Row", "GoldSaucerCardDeck" })
            IconArt.RegisterSheet(result, sheet, Asset.Strip);
        foreach (string sheet in new[] { "TabButtonA", "TabButtonB", "TabButtonC", "RadioButtonA", "RadioButtonC", "RadioButtonD" })
            IconArt.RegisterSheet(result, sheet, Asset.Tab);
        foreach (string sheet in new[] { "ListA", "ListB", "ListPvP", "ContextMenu", "MenuA" })
            IconArt.RegisterSheet(result, sheet, Asset.List);
        foreach (string sheet in new[] { "ButtonA", "ButtonA_Custom", "ButtonB" })
            IconArt.RegisterSheet(result, sheet, Asset.Button);
        foreach (string sheet in new[] { "ToggleButton", "ToggleButtonSwitch" })
            IconArt.RegisterSheet(result, sheet, Asset.Split);
        foreach (string sheet in new[] { "ItemDetail", "ActionDetail", "Description", "ToolTip" })
            IconArt.RegisterSheet(result, sheet, Asset.Tip);
        foreach (string suffix in new[] { "_Corner", "_H", "_V", "_HV", "" })
            IconArt.RegisterSheet(result, "AOZNotebookBg" + suffix, Asset.Spellbook);
        IconArt.RegisterSheet(result, "AOZNotebookIndexBg", Asset.Spellbook);
        IconArt.RegisterSheet(result, "ContentsFinderDisplay", Asset.Duty);
        foreach (string sheet in new[] { "ContentsFinder", "ContentsFinderConfirm", "ContentsFinderReady", "ContentsFinderStatus" })
            IconArt.RegisterSheet(result, sheet, Asset.Queue);
        IconArt.RegisterSheet(result, "ChatLog", Asset.Chat);
        IconArt.RegisterSheet(result, "NaviMap", Asset.Compass);
        IconArt.RegisterSheet(result, "AreaMap", Asset.Map);
        return result;
    }

    private string name = "";
    private bool rows, paper;
    private bool LogSection => SupportDesk || name is "MonsterNote" or "GSInfoCardDeck" or "GSInfoCardList" or
        "GSInfoEditDeck" or "ContentsNote" or "GatheringNote" or "ActionMenu" or "LovmPaletteEdit"
        or "ContentsFinder" or "ContentsFinderSetting" or "RaidFinder" or "AOZNotebook" or "CharacterTitle"
        or "AchievementInfo" or "RecommendEquip" or "HudLayoutCurrentWindow" or "AirShipExplorationResult"
        or "RetainerSellList" or "RetainerListSort" or "PcSearchSelectLocation" or "FreeCompanyActivity"
        or "FreeCompanyProfile" or "FreeCompanyRank" or "TofuList" or "ContentsInfoDetail" or "TeleportSetting"
        or "Dawn" or "DawnStory" or "ContentsReplaySetting" or "ShopExchangeCurrency" or "MerchantShop";
    private NativeAtlas.Plate* iconSheet;
    private bool hasSymbols;
    internal bool Canvas { get; private set; }
    internal bool Framed { get; private set; }
    internal int Replaced { get; private set; }
    internal int Hidden { get; private set; }
    private GlyphSet requestedIcons;
    internal GlyphSet RequestedIcons => requestedIcons;
    internal int SymbolsDrawn { get; private set; }
    internal int TabsDrawn { get; private set; }
    internal int ActiveTabs { get; private set; }
    internal int Headings { get; private set; }

    private void Configure(string addonName, NativeStyle style, NativeAtlas.Plate* icons)
    {
        name = addonName;
        SupportDesk = name is "SupportDesk" or "SupportDeskEdit" or "SupportDeskList" or "SupportDeskView";
        Replaced = Hidden = SymbolsDrawn = TabsDrawn = ActiveTabs = Headings = 0;
        requestedIcons = default;
        Framed = false;
        Canvas = name is "AreaMap" or "FishingNote" or "_NaviMap" or "TelepotTown" or "TofuEdit" or "TofuPreview" or "SubmarineExplorationMapSelect";
        paper = name is "PvPCharacter" or "Achievement"
            || name.StartsWith("PvpProfile", StringComparison.Ordinal)
            || name.StartsWith("XBMMonster", StringComparison.Ordinal)
            || name.StartsWith("Tofu", StringComparison.Ordinal);
        rows = paper || name is "FishingNote" or "ContentsNote" or "FishGuide2" or "GoldSaucerInfo" or
            "ConfigCharacter" or "ConfigSystem" or "ConfigLog" or "RecipeNote" or "ContentsFinderMenu";
        ConfigureControls();
        iconSheet = style.Icons ? icons : null;
        hasSymbols = iconSheet != null && IconArt.Supports(name);
    }

    // Only the selected part's path hash is inspected. No path strings or
    // resources outside the live ULD part table are read.
    private static Asset Sheet(AtkResNode* n)
    {
        var resource = Resource(n);
        if (resource == null || resource->IconId is not (0 or uint.MaxValue)) return Asset.Unknown;
        return Known.GetValueOrDefault(resource->TexPathHash);
    }

    private static bool FrameAsset(AtkResNode* n) => Sheet(n) is Asset.Shell or Asset.Gradient;
    private static bool PaperImage(AtkResNode* n) => Visible(n) && n->Type == NodeType.Image &&
        n->Width is >= 128 and <= 4096 && n->Height is >= 96 and <= 4096 &&
        n->Color.A > 0 && Sheet(n) is Asset.Paper or Asset.Shell;
    private static bool Full(AtkResNode* n, AtkResNode* owner) =>
        owner->Width >= 64 && owner->Height >= 30 && n->Width >= .90f * owner->Width &&
        n->Height >= .90f * owner->Height && n->Width <= 1.1f * owner->Width && n->Height <= 1.1f * owner->Height;
    // Replace the borrowed backing too. Some native timelines recalculate
    // composite alpha during draw, exposing an otherwise hidden square inset.
    private void Hide(int parent, int index, NativeStyle style, NativeAtlas.Plate* plates)
        => PaintGrid(parent, index, Surface.Clear, style, plates, 0, tint:TintOnly.HideChrome);

    private void Frame(int parent, AtkComponentBase* component, NativeStyle style, NativeAtlas.Plate* plates, ref int budget)
    {
        if (CompactTip)
        {
            Menu(parent,-1,component,style,plates,ref budget);
            return;
        }
        var m = &component->UldManager;
        int best = -1;
        long area = 0;
        for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
        {
            var n = m->NodeList[j];
            if (!Backing(n, 64, 30) && !(paper && PaperImage(n))) continue;
            long size = (long)n->Width * n->Height;
            if (size > area) { best = j; area = size; }
        }
        if (best < 0) return;
        var primary = m->NodeList[best];
        int previous = Replaced;
        PaintGrid(parent, best, popup ? Surface.Tooltip : paper ? Surface.Paper : Surface.Window, style, plates, 0);
        // Suppression is conditional on a successful swap inside this window.
        // In particular, never remove an edge when the atlas failed to load.
        if (Replaced == previous) return;
        var owner = (AtkResNode*)component->OwnerNode;
        bool confirmed = Full(primary, owner) || Full(primary, unit->RootNode);
        if (!confirmed && (owner->Width == 0 || owner->Height == 0))
        {
            for (int i=0; i<m->NodeListCount && budget-- > 0; i++)
                if (Inset(m->NodeList[i],primary)) { confirmed=true; break; }
        }
        if (!confirmed) return;
        Framed = true;
        for (int i = 0; i < m->NodeListCount && budget-- > 0; i++)
        {
            var layer = m->NodeList[i];
            if (i == best || !Visible(layer)) continue;
            if (Inset(layer, primary))
            {
                int prior = Hidden;
                Hide(parent, i, style, plates);
                Insets += Hidden - prior;
            }
            else if (FrameAsset(layer) || Backing(layer, 64, 30) && Full(layer, primary))
                Hide(parent, i, style, plates);
        }
    }

    private void Tab(int parent, AtkComponentBase* cm, NativeStyle style, NativeAtlas.Plate* plates, long now, ref int budget, int child = -1)
    {
        var owner = (AtkResNode*)cm->OwnerNode;
        var button = (AtkComponentButton*)cm;
        var m = &cm->UldManager;
        bool selected = button->IsChecked;
        bool focus = unit->FocusNode == owner || unit->ComponentFocusNode == owner || unit->CursorTarget == owner;
        // A selected radio can have an entirely different visible face from
        // ButtonBGNode. Never promote a sibling just for keyboard focus/hover.
        for (int j = 0; j < m->NodeListCount && !focus && budget-- > 0; j++)
        {
            var n = m->NodeList[j];
            if (Visible(n) && (n == unit->CursorTarget || n == unit->FocusNode)) focus = true;
        }
        float glow = (owner->NodeFlags & NodeFlags.Enabled) == 0 ? 0 :
            motion.Sample(unit->Id, owner->NodeId, now, focus, style) * (selected ? .18f : .40f);
        int before = Count;
        int prior = Replaced;
        bool switchFace = false;
        for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
        {
            var n = m->NodeList[j];
            if (!Visible(n) || n->Color.A == 0 || n->Type is not (NodeType.Image or NodeType.NineGrid)) continue;
            bool named = Sheet(n) is Asset.Tab or Asset.Split || GroupId == "chat" && Sheet(n) == Asset.Chat;
            bool wide = n->Width >= 32 && n->Height is >= 12 and <= 64 && n->Width > n->Height &&
                (owner->Width == 0 || n->Width >= owner->Width * .62f);
            if (Canvas && n->Height > 48 || !named && !(n->Type == NodeType.NineGrid &&
                (wide || n == button->ButtonBGNode && n->Width >= 32 && n->Height >= 14))) continue;
            if (named && (n->Width < 24 || n->Height < 10 || n->Width <= n->Height)) continue;
            if (Sheet(n) == Asset.Split)
            {
                if (n->Type == NodeType.Image && !SwitchFaceImage(n)) continue;
                switchFace = true;
            }
            PaintGrid(parent, j, selected ? Surface.Selected : Surface.Inactive, style, plates, glow, child);
        }
        if (Count > before) { TabsDrawn++; if (selected) ActiveTabs++; }
        if (Replaced > prior && HeadingWindow && (switchFace || name is "CharacterClass" or "Character" or "MiragePrismMiragePlate" or "ConfigCharacter" or "ContentsReplaySetting"))
            ContrastHeadings(parent, child, cm, ref budget);
    }

    private void Symbol(int parent, int j, AtkComponentBase* cm, AtkResNode* n, NativeStyle style, int child = -1)
    {
        int cell = shared ? CommonGlyph(n) : IconArt.Match(name, (AtkImageNode*)n, cm, unit);
        if (cell < 0 || cell >= IconArt.Drawn || cell >= IconArt.Count || iconSheet == null) return;
        // Includes exact ButtonBGNode images handled by the shallow chat pass.
        if (Toolbar && Math.Abs(n->Width-n->Height)<=4)
            cell = IconArt.ChatCell(cell,Math.Max(n->Width,n->Height));
        if (!style.JobIcons && IconArt.IsJob(cell) && name is not ("RecipeNote" or "FishingNote" or "FishGuide2")) return;
        if (iconSheet[cell].List.PartCount == 0)
        {
            requestedIcons.Add(cell);
            return;
        }
        PaintGrid(parent, j, Surface.Button, style, null, 0, child, symbol:cell);
    }

    private static int CommonGlyph(AtkResNode* n)
    {
        var texture = Resource(n);
        if (texture == null || texture->IconId is not (0 or uint.MaxValue) || n->Type != NodeType.Image ||
            n->Width is < 8 or > 64 || Math.Abs(n->Width-n->Height)>4) return -1;
        var img = (AtkImageNode*)n;
        var crop = img->PartsList->Parts[img->PartId];
        return IconArt.SharedGlyph(texture->TexPathHash,crop.U,crop.V,crop.Width,crop.Height);
    }

    private static bool Ready(AtkComponentBase* cm, AtkComponentNode* owner)
    {
        if (cm == null || cm->OwnerNode != owner) return false;
        var m = &cm->UldManager;
        return m->BaseType == AtkUldManagerBaseType.Component && m->Objects != null && Valid(m) &&
            (m->LoadedState == AtkLoadState.Loaded || (cm->ComponentFlags & 1) != 0);
    }

    private void Inside(int parent, AtkComponentBase* cm, NativeStyle style, NativeAtlas.Plate* plates, long now, ref int budget)
    {
        var m = &cm->UldManager;
        for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
        {
            var n = m->NodeList[j];
            if (!Visible(n)) continue;
            if (hasSymbols && n->Type == NodeType.Image) Symbol(parent, j, cm, n, style);
            if (!IsComponent(n) || n==disciplineOwner) continue;
            var child = ((AtkComponentNode*)n)->Component;
            if (!Ready(child, (AtkComponentNode*)n)) continue;
            var sub = &child->UldManager;
            var childType = ((AtkUldComponentInfo*)sub->Objects)->ComponentType;
            if (style.Tabs && childType is ComponentType.Tab or ComponentType.RadioButton)
                Tab(parent, child, style, plates, now, ref budget, j);
            else if (extended && childType == ComponentType.Button)
            {
                if (style.Buttons) Button(parent, j, child, style, plates, now, ref budget);
                else if (style.Tabs) SplitControl(parent, j, child, style, plates, now, ref budget);
            }
            else if (extended && style.Buttons && childType == ComponentType.DropDownList)
                NestedField(parent, j, child, style, plates, ref budget);
            else if (popup && style.Panels && childType is ComponentType.List or ComponentType.TreeList or ComponentType.Base)
                Menu(parent, j, child, style, plates, ref budget);
            else if (extended && !popup && style.Panels &&
                (childType == ComponentType.ListItemRenderer && !SupportDesk || childType == ComponentType.Base && LogSection))
            {
                for (int k=0; k<sub->NodeListCount && budget-- > 0; k++)
                    Row(parent, k, sub->NodeList[k], style, plates, j);
            }
            if (!hasSymbols) continue;
            for (int k = 0; k < sub->NodeListCount && budget-- > 0; k++)
            {
                var icon = sub->NodeList[k];
                if (Visible(icon) && icon->Type == NodeType.Image) Symbol(parent, k, child, icon, style, j);
            }
        }
    }

    private bool Strip(AtkResNode* n) => Visible(n) && n->Color.A > 0 &&
        (name != "Achievement" || n->Height > 28) &&
        (SupportDesk ? DeskStrip(n) :
            n->Width is >= 72 and <= 1280 && n->Height >= 14 && n->Height <= (name == "ActionMenu" ? 60 : 44) && n->Width >= n->Height * 3 &&
            (n->Type == NodeType.NineGrid || n->Type == NodeType.Image && Sheet(n) == Asset.Strip));

    private void Row(int parent, int index, AtkResNode* n, NativeStyle style, NativeAtlas.Plate* plates,
        int child = -1, bool selected = false, bool hovered = false)
    {
        if (!Strip(n)) return;
        int before = Count;
        bool heading = name is "ContentsFinder" or "RaidFinder" && parent >= 0 && child <= CategoryBase;
        if (SupportDesk && child == -1)
        {
            var owner = parent < 0 ? null : unit->UldManager.NodeList[parent];
            hovered |= unit->CursorTarget == n || unit->FocusNode == n || owner != null &&
                (owner->NodeFlags & NodeFlags.Enabled) != 0 &&
                (unit->CursorTarget == owner || unit->ComponentFocusNode == owner || unit->FocusNode == owner);
        }
        PaintGrid(parent, index, paper || heading ? Surface.Paper : selected ? Surface.Selected : hovered ? Surface.Button : Surface.Row,
            style, plates, 0, child);
        if (Count > before) Headings++;
    }

    // Some scroll lists have only a template in NodeList. Preserve the
    // renderer slot in the undo record, so a recycled row is never followed
    // just because we saw it before the draw. -1 means no nested component.
    private const int CategoryBase = -65538;
    private static AtkResNode* Renderer(AtkComponentBase* cm, int key)
    {
        if (cm == null || cm->UldManager.Objects == null ||
            ((AtkUldComponentInfo*)cm->UldManager.Objects)->ComponentType is not (ComponentType.List or ComponentType.TreeList))
            return null;
        var list = (AtkComponentList*)cm;
        AtkComponentListItemRenderer* item;
        if (key <= CategoryBase)
        {
            int slot = CategoryBase - key;
            if (list->CategoryItemRendererList == null || slot >= list->NumCategoryRenderers) return null;
            item = list->CategoryItemRendererList[slot].AtkComponentListItemRenderer;
        }
        else
        {
            int slot = -2 - key;
            if (slot < 0 || list->ItemRendererList == null || list->AllocatedItemRendererListLength is <= 0 or > 65536 ||
                slot >= list->AllocatedItemRendererListLength || slot >= list->ListLength) return null;
            item = list->ItemRendererList[slot].AtkComponentListItemRenderer;
        }
        if (item == null) return null;
        var owner = ((AtkComponentBase*)item)->OwnerNode;
        return owner != null && owner->Component == (AtkComponentBase*)item ? (AtkResNode*)owner : null;
    }

    private void Rows(int parent, AtkComponentBase* cm, ComponentType type, NativeStyle style,
        NativeAtlas.Plate* plates, ref int budget)
    {
        bool template = type == ComponentType.ListItemRenderer;
        if (popup)
        {
            if (!template) Menu(parent,-1,cm,style,plates,ref budget);
            return;
        }
        var list = template ? null : (AtkComponentList*)cm;
        var m = &cm->UldManager;
        for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
        {
            var n = m->NodeList[j];
            if (!Visible(n)) continue;
            if (template || !IsComponent(n))
                Row(parent, j, n, style, plates);
            else RowChild(parent, j, n, list, style, plates, ref budget);
        }
        if (template) return;
        int start = Math.Max(0, list->FirstVisibleItemIndex);
        int end = Math.Min(Math.Min(list->ListLength, list->AllocatedItemRendererListLength), 65536);
        for (int j = start; j < end && j - start < 64 && budget-- > 0; j++)
            RowChild(parent, -2 - j, Renderer(cm, -2 - j), list, style, plates, ref budget);
        for (int j = 0; j < list->NumCategoryRenderers && j < 64 && budget-- > 0; j++)
            RowChild(parent, CategoryBase - j, Renderer(cm, CategoryBase - j), list, style, plates, ref budget);
    }

    private void RowChild(int parent, int child, AtkResNode* n, AtkComponentList* list, NativeStyle style,
        NativeAtlas.Plate* plates, ref int budget)
    {
        if (!Visible(n) || !IsComponent(n)) return;
        var cm = ((AtkComponentNode*)n)->Component;
        if (!Ready(cm, (AtkComponentNode*)n)) return;
        var m = &cm->UldManager;
        var type = ((AtkUldComponentInfo*)m->Objects)->ComponentType;
        if (type is not (ComponentType.ListItemRenderer or ComponentType.Button or ComponentType.RadioButton)) return;
        if (type == ComponentType.Button && !style.Buttons || type == ComponentType.RadioButton && !style.Tabs) return;
        bool selected = type == ComponentType.ListItemRenderer && list->SelectedItemIndex >= 0 &&
            ((AtkComponentListItemRenderer*)cm)->ListItemIndex == list->SelectedItemIndex;
        for (int j = 0; j < m->NodeListCount && budget-- > 0; j++)
        {
            var part = m->NodeList[j];
            if (hasSymbols && Visible(part) && part->Type == NodeType.Image)
                Symbol(parent, j, cm, part, style, child);
            bool hovered = SupportDesk && (n->NodeFlags & NodeFlags.Enabled) != 0 &&
                (unit->CursorTarget == n || unit->FocusNode == n || unit->ComponentFocusNode == n ||
                 part != null && unit->CursorTarget == part ||
                 type == ComponentType.ListItemRenderer && list->HoveredItemIndex >= 0 &&
                 ((AtkComponentListItemRenderer*)cm)->ListItemIndex == list->HoveredItemIndex);
            Row(parent, j, part, style, plates, child, selected, hovered);
        }
    }
}
