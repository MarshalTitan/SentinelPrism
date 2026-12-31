using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace SentinelPrism;

internal static unsafe partial class IconArt
{
    private enum Sheet { Main, Category, Fishing, Circle, Toggle, Area, Mini, Stepper, Gear, Recipe }

    internal static bool IsJob(int cell) => cell is >= 1 and <= 42 or Beastmaster;

    private static bool JobWindow(string name) => name is "Character" or "CharacterClass" or "CharacterInspect" or
        "GearSetList" or "GearSetPreview" or "GearSetView" or "RegistGearSetList" or
        "PvPCharacter" or "PvPProfile" or "PvpProfile" or "PvpProfileAction" or
        "Social" or "SocialList" or "SocialDetailA" or "SocialDetailB" or "FriendList" or "ContactList" or
        "PartyMemberList" or "AllianceMemberList" or "PlayerSearch" or "PcSearchDetail" or "InputSearchComment" or
        "PcSearchSelectClass" or "PcSearchSelectLocation" or "LinkShell" or "CrossWorldLinkshell" or "CWLSMember" or
        "CWLSOrganize" or "FreeCompany" or "FreeCompanyMember" or "FreeCompanyProfile" or "FreeCompanyProfileEdit" or
        "FreeCompanyActivity" or "FreeCompanyStatus" or "FreeCompanyTopics" or "FreeCompanyMemberRankAssign" or
        "RetainerList" or "RetainerCharacter" or "RetainerListSort" or "LookingForGroup" or "LookingForGroupDetail" or
        "Dawn" or "DawnStory" or "DawnStoryMemberSelect" or "DawnHelp" or
        "Shop" or "InclusionShop" or "FreeShop" or "ShopExchangeItem" or "ShopExchangeItemDialog" or
        "ShopCardDialog" or "CollectablesShop" or "ShopExchangeCurrency" or "ShopExchangeCurrencyDialog" or
        "ShopExchangeCoin" or "MerchantShop" or "GrandCompanyExchange" or "SkyIslandExchange" or
        "TripleTriadCoinExchange" or "FittingShop" or "FittingShopSetting" or "AWGrowthFragTrade" or
        "MoogleCollection" or "MoogleCollectionRewardList" or "XBMContentsItemShop" or
        "RecipeTree" or "RecipeMaterialList" or "RecipeProductList" or "CompanyCraftRecipeNoteBook" or
        "ConfigPartyListRoleSort" or "RecipeNote" or "ActionMenu" or "ContentsFinder" or "RaidFinder" or "VVDFinder";

    private static bool CommandWindow(string name) => name is "_MainCommand" or "_MainCross" or "SystemMenu" or "ActionMenu";

    internal static bool Supports(string name) => JobWindow(name) || CommandWindow(name) ||
        name is "ItemSearch" or "ItemSearchResult" or "ItemSearchFilter" or "ItemHistory" or "Repair" or
        "RecommendList" or "RecommendEquip" or "GearSetList" or "GearSetPreview" or "MiragePrismMiragePlate" or
        "MiragePrismMiragePlateConfirm" or "ShopExchangeCurrency" or "ShopExchangeItem" or "Bank" or
        "HudLayoutCurrentWindow" or "_HudLayoutWindow" or "HudLayout" or "ChatLog" or "LetterList" or "LetterEditor" or
        "LetterViewer" or "LetterAddress" or "CharacterTitle" or "CharacterTitleSelect" or "ConfigCharacter" or "ConfigSystem" or
        "FishingNote" or "FishGuide2" or "ContentsFinderMenu" or "ContentsFinderSetting" or
        "MountNoteBook" or "MinionNoteBook" or "OrnamentNoteBook" or "GlassSelect" or
        "AOZNotebook" or "AOZNotebookPresetList" or "AOZNotebookFilterSettings" or "XBMMonsterNotebook" or
        "XBMMonsterBookDetail" or "XBMMonsterNotebookDetail" or "XBMMonsterNotebookFilterSetting" or
        "GoldSaucerInfo" or "GSInfoMinionBattle" or "LovmPaletteEdit" or "LovmTypeInfo" or
        "RecipeNoteSetting" or "RecipeNotePraticeSetting" or "Synthesis" or "SynthesisSimple" or
        "SynthesisSimpleDialog" or "MasterPieceSupply" or "DailyQuestSupply" or "GrandCompanySupplyList" or
        "BlackList" or "BlackListInputMemo" or "MuteList" or "NgWordFilterList" or "NgWordFilterSetting" or
        "RetainerSell" or "RetainerSellList" or "RetainerHistory" or "RetainerInputString" or
        "InputNumeric" or "CountDownSettingDialog" or "FreeCompanyAction" or "FreeCompanyChest" or
        "FreeCompanyChestLog" or "FreeCompanyCreditShop" or "FreeCompanyCrestColor" or "FreeCompanyCrestDecal" or
        "FreeCompanyCrestEditor" or "FreeCompanyCrestSymbolColor" or "FreeCompanyExchange" or "FreeCompanyInputMessage" or
        "FreeCompanyInputString" or "FreeCompanyMemberRankEdit" or "FreeCompanyMemberRankOrderEdit" or
        "FreeCompanyOrganizeSheet" or "FreeCompanyRank" or "FreeCompanyRights" or "FishGuideFilterSetting" or "FishRecord" or
        "BannerList" or "MonsterNote" or "ContentsNote" or "GatheringNote" or "Orchestrion" or "AreaMap" or "_NaviMap";

    // Only identify controls whose original meaning is established by a named
    // field, a ClassJob icon resource or an exact sprite sheet and cell. Never
    // infer meaning from display position, localized labels or child ordering.
    internal static int Match(string addonName, AtkImageNode* image, AtkComponentBase* parent = null, AtkUnitBase* unit = null)
    {
        if (!Supports(addonName)) return -1;
        var node = (AtkResNode*)image;
        if (node == null || node->Type != NodeType.Image || (node->NodeFlags & NodeFlags.Visible) == 0 ||
            node->Width is < 8 or > 96 || node->Height is < 8 or > 96)
            return -1;
        var list = image->PartsList;
        if (list == null || list->PartCount is 0 or > 4096 || list->Parts == null || image->PartId >= list->PartCount)
            return -1;
        var part = &list->Parts[image->PartId];
        var asset = part->UldAsset;
        if (asset == null || asset->AtkTexture.TextureType != TextureType.Resource) return -1;
        var resource = asset->AtkTexture.Resource;
        if (resource == null) return -1;

        if (addonName == "RecipeNote" && unit != null && unit->IsReady && sizeof(AddonRecipeNote) == 0x3480 &&
            unit->Name[..11].SequenceEqual("RecipeNote\0"u8))
        {
            var recipe = (AddonRecipeNote*)unit;
            var tabs = recipe->TabButtonImages;
            for (int i = 0; i < tabs.Length; i++)
                if (tabs[i].Value == image) return i == 8 ? 0 : 8 + i;
            if (recipe->RecipeFilterButtonImage == image)
                return Sheets.GetValueOrDefault(resource->TexPathHash) == Sheet.Circle &&
                    Circle(part->U, part->V, part->Width, part->Height) == Cog ? Cog : 53;
            if (Unset(resource->IconId) && parent != null && parent->OwnerNode != null &&
                parent->OwnerNode->Component == parent && parent->UldManager.Objects != null &&
                ((AtkUldComponentInfo*)parent->UldManager.Objects)->ComponentType == ComponentType.Button &&
                node->Width <= 48 && node->Height <= 48 && node->Width * 2 >= node->Height && node->Height * 2 >= node->Width)
            {
                var button = (AtkComponentButton*)parent;
                // The role describes the final on-screen direction. The client
                // still applies FlipH after borrowing the replacement texture.
                bool mirrored = (image->Flags & ImageNodeFlags.FlipH) != 0;
                if (button == recipe->PreviousCategoryButton || button == recipe->PreviousPageButton) return mirrored ? 58 : 59;
                if (button == recipe->NextCategoryButton || button == recipe->NextPageButton) return mirrored ? 59 : 58;
                if (button == recipe->RecipeFilterButton) return Cog;
                // Only a compact foreground symbol, never a button's caption or plate.
                if (node != button->ButtonBGNode && node->Width <= 32 && node->Height <= 32 &&
                    Sheets.GetValueOrDefault(resource->TexPathHash) == Sheet.Recipe)
                {
                    if (button == recipe->TrialSynthesisButton) return TrialCraft;
                    if (button == recipe->QuickSynthesisButton) return Command(72);
                    if (button == recipe->SynthesizeButton) return Command(22);
                }
            }
        }

        bool menu = CommandWindow(addonName);
        bool fishing = addonName is "FishingNote" or "FishGuide2";
        bool settings = addonName is "ConfigCharacter" or "ConfigSystem";

        // The two ULD category sheets are shared sprites. Some resource loads
        // carry a sentinel or an incidental ID. The exact sheet and crop are
        // authoritative, including the empty slot and unread badge exclusions.
        if (menu && Sheets.TryGetValue(resource->TexPathHash, out var strip) &&
            strip is Sheet.Main or Sheet.Category)
            return CategoryCell(strip, part);

        // Icon components can hold the identifier separately from the
        // resource. Only use it for that component's own foreground image.
        uint id = resource->IconId;
        if (parent != null && parent->UldManager.BaseType == AtkUldManagerBaseType.Component &&
            parent->UldManager.Objects != null &&
            ((AtkUldComponentInfo*)parent->UldManager.Objects)->ComponentType == ComponentType.Icon)
        {
            if (sizeof(AtkComponentIcon) != 0x138 || parent->OwnerNode == null ||
                parent->OwnerNode->Component != parent) return -1;
            var icon = (AtkComponentIcon*)parent;
            if (icon->IconImage != image) return -1;
            // A recycled class slot may still advertise the previous component
            // icon. Prefer an exact loaded job texture if it has no numeric ID.
            if (addonName=="CharacterClass" && Unset(id) &&
                JobPaths.TryGetValue(resource->TexPathHash,out var loadedJob)) return loadedJob;
            if (Unset(id)) id = icon->IconId;
        }
        // For individual textures the loaded resource takes precedence. Never
        // reinterpret an unrelated or future ID as a known command by path.
        if (menu || settings)
        {
            int cmd = Unset(id) ? CommandPaths.GetValueOrDefault(resource->TexPathHash, -1) : Command(id);
            if (cmd >= 0) return cmd;
        }
        if (JobWindow(addonName) || fishing)
        {
            int job = Unset(id) ? JobPaths.GetValueOrDefault(resource->TexPathHash, -1) : ClassJob(id);
            if (job >= 0 && (!fishing || job == 18)) return job;
        }
        if (!Unset(id) || !Sheets.TryGetValue(resource->TexPathHash, out var sheet)) return -1;
        if (addonName is "AreaMap" or "_NaviMap")
            return MapControl(addonName, unit, parent, node, sheet, part);
        if (sheet is Sheet.Mini or Sheet.Area or Sheet.Stepper) return -1;
        if (sheet == Sheet.Recipe)
        {
            if (addonName != "RecipeNote") return -1;
            // Without a typed role the sheet defines the *source* direction.
            // The same left-facing cell is mirrored for next-page controls.
            if (part->U == 0 && (part->V, part->Width, part->Height) is (36, 36, 26) or (72, 72, 52))
                return 59;
            if (part->Width != part->Height || part->Width is < 16 or > 48) return -1;
            // Search artwork is on its own cell. Trial and quality emblems
            // elsewhere on this sheet must keep their original state.
            int x = 2 * part->U + part->Width, y = 2 * part->V + part->Height;
            if (Math.Abs(x - 92) <= 4 && Math.Abs(y - 194) <= 4 ||
                Math.Abs(x - 184) <= 8 && Math.Abs(y - 388) <= 8) return 0;
            return -1;
        }
        if (sheet == Sheet.Gear) return addonName is "Character" or "CharacterClass" or "GearSetList" or "MiragePrismMiragePlate" ? GearControl(part) : -1;
        if (sheet == Sheet.Toggle) return ToggleIcon(addonName, part);
        if (sheet == Sheet.Circle) return Circle(part->U, part->V, part->Width, part->Height);
        if (!fishing || sheet != Sheet.Fishing) return -1;
        int symbol = FishingCell(part->U, part->V, part->Width, part->Height);
        if (addonName == "FishGuide2")
            return symbol switch { 51 => Command(50), 18 => Command(24), _ => symbol };
        return symbol;
    }

    private static bool Unset(uint id) => id is 0 or uint.MaxValue;

    // CharacterGearSet has four labelled cells on a 192 x 128 HR sheet.
    // Accept the complete button or its inset, never an overlay or badge.
    private static int GearControl(AtkUldPart* part)
    {
        int w = part->Width, h = part->Height;
        int scale = Math.Max(w, h) > 32 ? 2 : 1;
        if (Math.Min(w, h) < 24 * scale || Math.Max(w, h) > 32 * scale) return -1;
        int x = (2 * part->U + w) / scale, y = (2 * part->V + h) / scale;
        if (Math.Abs(y - 94) <= 4 && Math.Abs(x - 32) <= 4) return GlamourPlates;
        if (Math.Abs(y - 30) > 4) return -1;
        if (Math.Abs(x - 32) <= 4) return GearSetList;
        if (Math.Abs(x - 96) <= 4) return UpdateGear;
        if (Math.Abs(x - 160) <= 4) return RecommendedGear;
        return -1;
    }

    // Logical and high-resolution ULD coordinates share a centre measured
    // in high-resolution pixels. Ignore the wider switch chrome and all
    // alternate art outside the named fishing and class icon cells.
    private static int ToggleIcon(string name, AtkUldPart* part)
    {
        int w = part->Width;
        if (w != part->Height || w is not (16 or 18 or 20 or 32 or 36 or 40)) return -1;
        int scale = w > 20 ? 2 : 1;
        int x = (2 * part->U + w) / scale, y = (2 * part->V + w) / scale;
        if (name == "RecipeNote" && Math.Abs(y - 172) <= 2)
        {
            // Each tab has two 40px columns for its resting and selected mark.
            return x switch
            {
                20 or 60 or 100 or 140 => 0,
                180 or 220 => RecipeLevels,
                260 or 300 => Command(2),
                340 or 380 => Command(65),
                _ => -1
            };
        }
        if (name is "FishGuide2" or "FishingNote")
        {
            if (Math.Abs(x - 280) > 2 && Math.Abs(x - 320) > 2) return -1;
            if (Math.Abs(y - 20) <= 2) return Command(24);
            if (Math.Abs(y - 60) <= 2) return 50;
        }
        if (name == "CharacterClass" && Math.Abs(y - 98) <= 2)
        {
            if (Math.Abs(x - 110) <= 2 || Math.Abs(x - 146) <= 2) return 65;
            if (Math.Abs(x - 182) <= 2 || Math.Abs(x - 218) <= 2) return Command(22);
        }
        return -1;
    }

    // Map markers, player direction, weather and lock state are not controls
    // we can safely infer from a texture. Require the actual named button,
    // its verified owner, and a stock button face in its own component.
    private static int MapControl(string name, AtkUnitBase* unit, AtkComponentBase* parent,
        AtkResNode* node, Sheet sheet, AtkUldPart* part)
    {
        if (unit == null || !unit->IsReady || parent == null || parent->UldManager.Objects == null ||
            ((AtkUldComponentInfo*)parent->UldManager.Objects)->ComponentType != ComponentType.Button ||
            parent->OwnerNode == null || parent->OwnerNode->Component != parent ||
            part->Width != part->Height || part->Width is < 12 or > 80) return -1;
        var button = (AtkComponentButton*)parent;
        bool face = button->ButtonBGNode == node;
        if (name == "_NaviMap" && sizeof(AddonNaviMap) == 0x3A90 && unit->Name[..9].SequenceEqual("_NaviMap\0"u8))
        {
            var map = (AddonNaviMap*)unit;
            if (button != map->ZoomInButton && button != map->ZoomOutButton) return -1;
            bool plus = button == map->ZoomInButton;
            if (sheet != Sheet.Mini) return -1;
            // A 28px crop can be either a full logical cell or the inset
            // high-resolution face. Check both centres instead of using width.
            int x = 2 * part->U + part->Width, y = 2 * part->V + part->Height;
            int target = plus ? 780 : 724;
            bool logical = Math.Abs(x - target) <= 2 && Math.Abs(y - 374) <= 2;
            bool high = Math.Abs(x - 2 * target) <= 4 && Math.Abs(y - 748) <= 4;
            if (!face && !logical && !high) return -1;
            return plus ? Plus : Minus;
        }
        if (name == "AreaMap" && sizeof(AddonAreaMap) == 0x7E0 && unit->Name[..8].SequenceEqual("AreaMap\0"u8))
        {
            var map = (AddonAreaMap*)unit;
            if (sheet == Sheet.Stepper)
            {
                int size = part->Width;
                if (size is not (28 or 56) || part->V != 0) return -1;
                if (button == map->ZoomInButton && part->U == size) return Plus;
                if (button == map->ZoomOutButton && part->U == 0) return Minus;
                return -1;
            }
            if (sheet != Sheet.Area || !face) return -1;
            if (button == map->ZoomInButton) return Plus;
            if (button == map->ZoomOutButton) return Minus;
            if (button == map->WorldMapButton) return Command(87);
            if (button == map->MapUpButton) return 60;
            if (button == map->CloseButton) return Command(26);
        }
        return -1;
    }

    // Exact stock CircleButtons cell origins, allowing ULD logical or doubled
    // high-resolution coordinates. Timelines, active overlays and differently
    // sized parts stay native. No guess based on button location in a window.
    private static int Circle(int u, int v, int w, int h)
    {
        if (w != h || w is not (24 or 28 or 48 or 56)) return -1;
        int scale = w > 28 ? 2 : 1;
        if (u % scale != 0 || v % scale != 0) return -1;
        u /= scale;
        v /= scale;
        if (w / scale == 24)
            return (u, v) switch
            {
                (0,112) => 0, (24,112) => 66, (48,112) => 78, (72,112) => 63,
                (96,112) => 65, (120,112) => 64, (144,112) => 71,
                (0,136) => 70, (24,136) => 62, (48,136) => 57,
                (72,136) => 69, (96,136) => Command(26),
                _ => -1
            };
        return (u, v) switch
        {
            (0,0) => Cog, (28,0) => 53, (56,0) => TitleSort, (84,0) => 68,
            (112,0) => 56, (140,0) => 48, (168,0) => 59, (196,0) => 60, (224,0) => Command(32),
            (0,28) => 83, (28,28) => 66, (56,28) => Plus, (84,28) => 58,
            (112,28) => Command(67), (140,28) => 79, (168,28) => 80, (196,28) => 61,
            (0,56) => 62, (28,56) => 74, (56,56) => Command(36), (84,56) => 81,
            (112,56) => 75, (140,56) => 76, (168,56) => Command(26), (196,56) => Command(87),
            (56,84) => 56, (112,84) => 82, (140,84) => 77, (168,84) => 73, (196,84) => 84,
            _ => -1
        };
    }

    // Default, framed, gearset and illuminated variants. Restrict each range
    // to known rows; gaps and future classes retain their native artwork.
    internal static int ClassJob(uint icon) => icon switch
    {
        62043 or 62143 or 62423 or 62843 => Beastmaster,
        >= 62001 and <= 62042 => (int)icon - 62000,
        >= 62101 and <= 62142 => (int)icon - 62100,
        >= 62801 and <= 62842 => (int)icon - 62800,
        >= 62301 and <= 62307 => (int)icon - 62300,
        >= 62502 and <= 62512 => (int)icon - 62494,
        >= 62401 and <= 62407 => (int)icon - 62382,
        62308 => 26, 62408 => 27, 62409 => 28, 62309 => 29,
        >= 62410 and <= 62422 => (int)icon - 62380,
        _ => -1
    };

    private static int FishingCell(int u, int v, int w, int h)
    {
        // ULD logical or doubled high-resolution coordinates. The centres
        // tolerate a 2-pixel inset for the transparent gutters of a cell.
        int scale = Math.Max(w, h) > 32 ? 2 : 1;
        if (Math.Min(w, h) < 16 * scale || Math.Max(w, h) > 32 * scale) return -1;
        int x = (2 * u + w) / scale, y = (2 * v + h) / scale;
        // The guide, records and rod buttons occupy separate 56px cells.
        // Excludes progress checks, completion badges and all fish art.
        if (Math.Abs(y - 28) > 4) return -1;
        if (Math.Abs(x - 148) <= 4) return 51;
        if (Math.Abs(x - 204) <= 4) return 52;
        if (Math.Abs(x - 260) <= 4) return 18;
        return -1;
    }

    private static int CategoryCell(Sheet sheet, AtkUldPart* part)
    {
        // A 32 px crop can be either a logical cell or an inset HR cell.
        // Require both axes to point at the same registered cell centre.
        int w = part->Width, h = part->Height;
        for (int scale = 1; scale <= 2; ++scale)
        {
            if (Math.Min(w, h) < 16 * scale || Math.Max(w, h) > 32 * scale) continue;
            int x = 2 * part->U + w, y = 2 * part->V + h, stride = 64 * scale;
            if (Math.Abs(x % stride - 32 * scale) > 4 * scale ||
                Math.Abs(y % stride - 32 * scale) > 4 * scale) continue;
            int column = x / stride, row = y / stride;
            // MainCommand has one leading empty cell and a trailing status badge.
            if (sheet == Sheet.Main) return row == 0 && column is >= 1 and <= 7 ? 42 + column : -1;
            int category = 3 * row + column;
            return column < 3 ? MenuTiles.Category(category) : -1;
        }
        return -1;
    }

    // The client may load an individual sheet from a numbered theme folder
    // or fall back to the base ULD path. Keep legacy paths explicit as well.
    private static readonly string[] SheetFolders =
    [
        "ui/uld/", "ui/uld/img01/", "ui/uld/img02/", "ui/uld/img03/", "ui/uld/img04/", "ui/uld/img05/",
        "ui/uld/light/", "ui/uld/third/", "ui/uld/fourth/", "ui/light/uld/", "ui/third/uld/", "ui/fourth/uld/"
    ];
    private static readonly Dictionary<uint, Sheet> Sheets = TextureNames();
    private static readonly Dictionary<uint, int> JobPaths = JobTextureNames();

    private static Dictionary<uint, int> JobTextureNames()
    {
        var ids = new Dictionary<uint, int>();
        for (uint icon = 62001; icon <= 62843; icon++)
        {
            int job = ClassJob(icon);
            if (job >= 0) ids.Add(icon, job);
        }
        return TexturePaths(ids, 62000);
    }

    private static Dictionary<uint, int> TexturePaths(Dictionary<uint, int> ids, int folder)
    {
        var result = new Dictionary<uint, int>();
        // Dalamud GameIconLookup's regular paths, including localized assets.
        // Item HQ paths are intentionally absent.
        foreach (string language in new[] { "", "ja/", "en/", "de/", "fr/" })
        foreach (var (icon, cell) in ids)
        {
            string path = FormattableString.Invariant($"ui/icon/{folder:D6}/{language}{icon:D6}");
            uint standard = PathHash(path + ".tex"), high = PathHash(path + "_hr1.tex");
            result[standard] = result[~standard] = cell;
            result[high] = result[~high] = cell;
        }
        return result;
    }

    private static Dictionary<uint, Sheet> TextureNames()
    {
        var result = new Dictionary<uint, Sheet>();
        RegisterSheet(result, "MainCommand_Icon", Sheet.Main);
        RegisterSheet(result, "MainCommandCategory_Icon", Sheet.Category);
        RegisterSheet(result, "FishingNoteBook", Sheet.Fishing);
        RegisterSheet(result, "CircleButtons", Sheet.Circle);
        RegisterSheet(result, "ToggleButton", Sheet.Toggle);
        RegisterSheet(result, "AreaMap", Sheet.Area);
        RegisterSheet(result, "NaviMap", Sheet.Mini);
        RegisterSheet(result, "NumericStepperB", Sheet.Stepper);
        RegisterSheet(result, "CharacterGearSet", Sheet.Gear);
        RegisterSheet(result, "CharacterGearset", Sheet.Gear);
        RegisterSheet(result, "RecipeNoteBook", Sheet.Recipe);
        RegisterSheet(result, "RecipeNotebook", Sheet.Recipe);
        return result;
    }

    internal static void RegisterSheet<T>(Dictionary<uint, T> result, string name, T value)
    {
        foreach (var stem in new[] { name, name.ToLowerInvariant() })
        foreach (var suffix in new[] { ".tex", "_hr1.tex" })
        foreach (var folder in SheetFolders)
        {
            // Include raw and finalized forms, never a partial path match.
            uint crc = PathHash(folder + stem + suffix);
            result[crc] = result[~crc] = value;
        }
    }

    // AtkTextureResource.TexPathHash uses the full ASCII resource path.
    internal static uint PathHash(string exactPath)
    {
        uint crc = uint.MaxValue;
        foreach (char c in exactPath)
        {
            crc ^= c;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc >> 1) ^ ((crc & 1) == 1 ? 0xedb88320u : 0);
        }
        return ~crc;
    }
}
