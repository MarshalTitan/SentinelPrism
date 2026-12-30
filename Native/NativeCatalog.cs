namespace SentinelPrism;

// An allow-list of addon families, not a claim of in-client validation. Per-draw type
// and layout checks decide which of their actual surfaces are eligible. Never enumerate
// or patch all addons by pattern, especially not future game or other plugins' widgets.
internal static class NativeCatalog
{
    internal static bool Eligible(NativeStyle style, NativeGroup group)
        => style.Enabled && Array.IndexOf(style.Groups, group.Id) >= 0;

    internal static int WindowCount => Groups.Sum(group => group.Addons.Length);
    internal static readonly NativeGroup[] Groups =
    [
        new("character", "Character, PvP and companion", false, "Character", "CharacterClass", "CharacterRepute", "CharacterInspect", "CharacterStatus", "CharacterProfile", "CharacterTitle", "CharacterTitleSelect", "PvPCharacter", "PvpProfile", "PvpProfileAction", "PvpProfileActionAdditional", "PvpProfileActionTraits", "PvpProfileActionQuickChat", "PvpProfileFrontline", "PvpProfileColosseum", "PvpProfileManeuvers", "PvpActionSet", "PvpActionSetView", "Buddy", "BuddyAction", "BuddyAppearance", "BuddySkill", "BuddyEquipList", "BuddyInspect"),
        new("inventory", "Inventory and expanded bags", false, "Inventory", "InventoryLarge", "InventoryExpansion", "InventoryEvent"),
        new("saddlebag", "Chocobo saddlebag", false, "InventoryBuddy", "InventoryBuddy2"),
        new("confirm", "Confirmation and choice dialogs", false, "SelectYesno", "SelectOk", "SelectString", "SelectIconString", "InputNumeric"),
        new("item", "Action and item tooltips", false, "ItemDetail", "ItemDetailCompare", "ActionDetail",
            "LovmActionDetail", "XBMPetActionDetail", "XBMItemDetail", "XBMBattleMonsterDetail", "MiragePrismPrismItemDetail",
            "ToolTip", "Tooltip", "Description", "HelpWindow", "MultipleHelpWindow"),
        new("retainer", "Retainers and ventures", false, "RetainerList", "InventoryRetainer", "InventoryRetainerLarge", "RetainerTaskAsk", "RetainerTaskList", "RetainerTaskResult", "RetainerSell", "RetainerItemTransferList", "RetainerCharacter",
            "RetainerSellList", "RetainerListSort", "RetainerHistory", "RetainerInputString", "RetainerItemTransferProgress", "RetainerTaskSupply"),
        new("market", "Market board and history", false, "ItemSearch", "ItemSearchResult", "ItemHistory", "ItemSearchHistory", "ItemSearchFilter", "ItemSearchSetting"),
        new("finder", "Party Finder", false, "LookingForGroup", "LookingForGroupDetail", "LookingForGroupCondition"),
        new("equipment", "Gearsets, armoury and currency", false, "GearSetList", "GearSetPreview", "GearSetView", "RegistGearSetList", "ArmouryBoard", "Currency", "CurrencySetting", "CharacterCurrency"),
        new("repairs", "Materia, repairs and desynthesis", false, "Repair", "MateriaAttach", "MateriaAttachDialog", "MateriaRetrieveDialog", "MaterializeDialog", "SalvageDialog", "SalvageAutoDialog", "SalvageItemSelector", "SalvageResult"),
        new("glamour", "Glamour, armoire and dyes", false, "Cabinet", "CabinetWithdraw", "MiragePrismPrismBox", "MiragePrismPrismBoxCrystallize", "MiragePrismExecute", "MiragePrismRemove", "MiragePrismMiragePlate", "ColorantColoring"),
        new("menus", "Main menus, Actions & Traits and housing", false, "_MainCommand", "_MainCross", "SystemMenu", "ActionMenu", "ActionMenuActionSetting", "ActionMenuReplaceList", "Macro", "Emote", "HousingMenu", "HousingSubmenu"),
        new("configuration", "Configuration, layout and Support Desk", false, "ConfigCharacter", "ConfigSystem", "ConfigKeybind", "_HudLayoutWindow", "ConfigPartyListRoleSort", "ConfigLog", "ConfigLogFilter", "ConfigLogColor", "ConfigChatLogNameSetting", "ConfigCharacterChatLogMiniTalk", "ChatConfig", "HudLayoutSetCopy", "HudLayoutSnapSetting",
            "SupportDesk", "SupportDeskEdit", "SupportDeskList", "SupportDeskView"),
        new("collection", "Collection, Mount Speed and Orchestrion", false, "MountNoteBook", "MinionNoteBook", "OrnamentNoteBook", "Orchestrion", "GlassSelect", "McGuffin", "MountSpeed", "OrchestrionPlayList", "OrchestrionPlayListEdit", "OrchestrionPlayListSelect", "OrchestrionINN", "OrchestrionFurniture"),
        new("activity", "Timers, Gold Saucer and Strategy Board", false, "ContentsInfo", "ContentsInfoDetail", "RecommendList", "WeeklyBingo", "WeeklyPuzzle", "GoldSaucerInfo", "GSInfoCardDeck", "GSInfoCardList", "GSInfoEmj", "GsInfoEmj", "GSInfoChocoboParam", "GSInfoGeneral", "GSInfoMinionBattle", "LovmPaletteEdit", "LovmTypeInfo", "LovmHelp", "LovmConfirm", "LovmReady", "GSInfoEditDeck", "GSInfoCardFilter", "EmjSetting", "EmjVoiceCharacter",
            "TofuList", "TofuEdit", "TofuPreview", "TofuPreset", "TofuObjectList", "TofuInputString", "TofuGroupSetting",
            "TofuExport", "TofuImport", "TofuSaveDialog", "TofuConfig"),
        new("duties", "Duty Finder, queue, Trust, Support and Recorder", false, "ContentsFinder", "ContentsFinderConfirm", "RaidFinder", "ContentsFinderStatus", "ContentsResult", "VoteMvp", "NeedGreed", "ContentsReplaySetting", "ContentsFinderMenu", "ContentsFinderSetting", "ContentsFinderSupply", "ContentsFinderReady", "VVDFinder", "VVDNotebook", "Dawn", "DawnStory", "DawnStoryMemberSelect", "DawnHelp"),
        new("social", "Social, portraits and filters", false, "Social", "FriendList", "FreeCompany", "LinkShell", "CrossWorldLinkshell", "ContactList", "PlayerSearch", "BannerEditor", "BannerPreview", "Trade", "PartyMemberList", "AllianceMemberList", "SocialList", "MuteList", "NgWordFilterList", "NgWordFilterSetting", "NgWordEdit", "BannerList", "BannerUpdateView", "BannerGearsetLink", "BannerConfirm", "CharaCardEditMenu", "CharaCardDesignSetting", "CharaCardProfileSetting", "CharaCardClassJobSetting", "CharaCardPlayStyleSetting", "CharaCardPermissionSetting",
            "FreeCompanyAction", "FreeCompanyActivity", "FreeCompanyChest", "FreeCompanyChestLog", "FreeCompanyCreditShop",
            "FreeCompanyExchange", "FreeCompanyInputMessage", "FreeCompanyInputString", "FreeCompanyMember",
            "FreeCompanyMemberRankAssign", "FreeCompanyMemberRankEdit", "FreeCompanyMemberRankOrderEdit",
            "FreeCompanyOrganizeSheet", "FreeCompanyProfile", "FreeCompanyProfileEdit", "FreeCompanyRank", "FreeCompanyRights",
            "FreeCompanyStatus", "FreeCompanyTopics", "SocialDetailA", "SocialDetailB", "PcSearchDetail", "PcSearchSelectClass",
            "PcSearchSelectLocation", "InputSearchComment", "CWLSOrganize", "CWLSMember", "FriendGroupEdit", "BlackList",
            "BlackListInputMemo", "CountDownSettingDialog", "Marker", "FieldMarker", "ReadyCheck", "ReplayReadyCheck",
            "ReplayReadyCheckAlliance"),
        new("craft", "Crafting and recipe materials", false, "RecipeNote", "RecipeMaterialList", "Synthesis", "SynthesisSimple", "RecipeNoteSetting", "RecipeNotePraticeSetting", "RecipeTree", "RecipeProductList", "SynthesisSimpleDialog", "CompanyCraftRecipeNoteBook"),
        new("gather", "Gathering, collectables and fishing", false, "GatheringNote", "Gathering", "GatheringMasterpiece", "FishingNote", "FishGuide2", "SpearFishing", "Bait", "PurifyResult", "FishGuideFilterSetting", "FishRecord", "FishRelease", "GatheringNoteSetting"),
        new("supply", "Deliveries and levequests", false, "GuildLeve", "GuildLeveDifficulty", "SatisfactionList", "SatisfactionSupply", "GrandCompanySupplyList", "GrandCompanySupplyReward", "Request", "SatisfactionSupplyResult", "MasterPieceSupply", "DailyQuestSupply"),
        new("shop", "Vendors and exchanges", false, "Shop", "InclusionShop", "FreeShop", "ShopExchangeItem", "ShopExchangeItemDialog", "ShopCardDialog", "CollectablesShop",
            "ShopExchangeCurrency", "ShopExchangeCurrencyDialog", "ShopExchangeCoin", "MerchantShop",
            "GrandCompanyExchange", "SkyIslandExchange", "TripleTriadCoinExchange", "FittingShop", "FittingShopSetting",
            "AWGrowthFragTrade", "MoogleCollection", "MoogleCollectionRewardList", "XBMContentsItemShop"),
        new("travel", "Maps, teleport and travel", false, "AreaMap", "Teleport", "TelepotTown", "WorldTravelSelect", "AetherCurrent", "TeleportSetting", "TeleportHousingFriend"),
        new("quests", "Quest journal and rewards", false, "Journal", "JournalDetail", "JournalAccept", "JournalResult"),
        new("progress", "Achievements, hunting and other logs", false, "Achievement", "ContentsNote", "MonsterNote", "MobHunt", "AdventureNoteBook", "FateProgress", "FateReward", "AchievementInfo", "AchievementSetting", "XBMMonsterNotebook", "XBMMonsterBookDetail", "XBMMonsterNotebookDetail", "XBMMonsterNotebookFilterSetting"),
        new("blu", "Blue Mage and Masked Carnivale", false, "AOZNotebook", "AOZNotebookPresetList", "AOZNotebookFilterSettings", "AOZActiveSetInputString", "AOZContentScoreBonus", "AOZContentBriefing", "AOZContentResult"),
        new("context", "Popups and right-click menus", false, "ContextMenu", "ContextIconMenu", "ContextMenuTitle", "ContextSubMenu", "AddonContextMenuTitle", "AddonContextSub", "SelectList", "ToggleContextMenu"),
        new("dialogue", "NPC dialogue and help", false, "Talk", "Dialogue", "HowTo", "HowToNotice", "OperationGuide"),

        new("workshop", "Company Workshop, airships and submersibles", false, "AirShipExploration", "AirShipExplorationDetail", "AirShipExplorationResult", "AirShipPartsMenu", "CompanyCraftSupply", "SubmarineExplorationMapSelect", "SubmarinePartsMenu", "Bank"),
        new("letters", "Delivery service and attachments", false, "LetterAddress", "LetterBox", "LetterEditor", "LetterHistory", "LetterList", "LetterViewer"),
        new("auxiliary", "Gear comparison, prompts and entry dialogs", false, "PlayGuide", "RecommendEquip", "InputString", "InputMessage", "SelectOkTitle", "SelectYesNoTextScroll", "LogFilterInputString", "MiragePrismMiragePlateConfirm"),
        new("layout", "HUD element settings", false, "HudLayout", "HudLayoutCurrentWindow", "HudLayoutCurrentBuffStatus", "HudLayoutCurrentTarget"),
        new("lobby", "Title and character selection", false, "Title", "TitleConnect", "TitleDataCenter", "TitleDCWorldMap", "_TitleMenu", "CharaSelect", "CharaMake", "CharaSelectConfigFirst", "CharaSelectConfigRecommend", "CharaSelectCharaConfigMain", "_CharaSelectListMenu", "_CharaSelectWorldServer", "_CharaSelectRemain", "LobbyDKT", "LobbyDKTCheck", "LobbyDKTWorldList", "LobbyDKTCheckExec", "LobbyWKT", "LobbyWKTCheck", "LobbyWKTCheckHome", "LobbyGetCharaInfo", "LobbyScreenText", "LoadingTips"),
        new("frames", "Additional standard window frames", false, FrameNames.Names),

        // HUD is opt-in. The renderer accepts only existing non-interactive backing
        // plates and explicit gauge borders. It never replaces combat indicators.
        new("hotbars", "Hotbar plates", true, "_ActionBar", "_ActionBar01", "_ActionBar02", "_ActionBar03", "_ActionBar04", "_ActionBar05", "_ActionBar06", "_ActionBar07", "_ActionBar08", "_ActionBar09"),
        new("cross", "Cross hotbar plates", true, "_ActionCross", "_ActionDoubleCrossL", "_ActionDoubleCrossR"),
        new("parameters", "HP, MP, CP and GP borders", true, "_ParameterWidget"),
        new("experience", "Experience border", true, "_Exp"),
        new("casts", "Cast bar borders", true, "_CastBar", "CastBarEnemy"),
        new("target", "Target borders", true, "_TargetInfo", "_TargetInfoMainTarget", "_TargetInfoCastBar"),
        new("focus", "Focus target borders", true, "_FocusTargetInfo"),
        new("party", "Party background", true, "_PartyList"),
        new("alliance", "Alliance frames", true, "_AllianceList1", "_AllianceList2"),
        new("chat", "Chat backgrounds, input and tabs", true, "ChatLog", "ChatLogPanel_0", "ChatLogPanel_1", "ChatLogPanel_2", "ChatLogPanel_3"),
        new("map", "Minimap trim and controls", true, "_NaviMap"),
        new("tracker", "Quest and duty tracker plates", true, "_ToDoList"),
        new("limit", "Limit Break border", true, "_LimitBreak"),
        new("notify", "Notification plates", true, "_Notification"),
    ];
}
