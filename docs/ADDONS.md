# Window names and native client checks

Use the exact addon name from the Dalamud draw event. The English window title and the underlying layout file can both differ from that name. Each child window inherits the existing group preference in [NativeCatalog](../Native/NativeCatalog.cs). Disabling a group also disables its new entries. No HUD group was expanded.

| Window | Setting ID | Names worth checking on a client |
| --- | --- | --- |
| Character (PvP) and PvP Profile | `character` | `PvPCharacter` and `PvpProfile` use different capitalization. Check the separate `PvpProfileFrontline`, `PvpProfileColosseum`, `PvpProfileManeuvers` and action pages too. |
| Companion | `character` | `Buddy`, `BuddyAction`, `BuddySkill`, `BuddyAppearance` |
| Achievements and Challenge Log | `progress` | `Achievement`, `AchievementInfo`, `AchievementSetting`, `ContentsNote` |
| Master's Bestiary | `progress` | Check both leaves of the book. Look for `XBMMonsterNotebook`, `XBMMonsterBookDetail`, `XBMMonsterNotebookDetail` and `XBMMonsterNotebookFilterSetting`. |
| Gold Saucer | `activity` | `GoldSaucerInfo` owns the category selector. Inspect `GSInfoCardDeck` for deck headings, `GSInfoCardList` for filters and `GSInfoEmj` or `GsInfoEmj` for Mahjong controls. Keep cards, portraits and ratings legible. |
| Collection and Mount Speed | `collection` | `McGuffin`, `MountSpeed`. Switch regions and verify the earned and empty stars. |
| Orchestrion List | `collection` | Compare `Orchestrion`, `OrchestrionFurniture`, `OrchestrionINN` and the separate playlist controls. Check dark text on both pages. |
| Main and housing menus | `menus` | `_MainCommand`, `_MainCross`, `SystemMenu`, `HousingMenu`, `HousingSubmenu`. Verify command popups with the context group enabled too. |
| Popup lists | `context` | `ContextMenu`, `ContextIconMenu`, `AddonContextMenuTitle`, `AddonContextSub`, `ToggleContextMenu`, `SelectList`. A dropdown can also belong to its parent window. |
| Party Members | `social` | `Social`, `PartyMemberList`, `AllianceMemberList`. Inspect Sort and Alliance. The combat HUD party list has a separate opt-in. |
| Portraits and Adventurer Plate menus | `social` | `BannerList`, `BannerEditor`, `BannerPreview`, `CharaCardEditMenu`. Check that the portrait and player-designed plate artwork stay intact. The plate itself is outside this group. |
| Mute List and Term Filter List | `social` | `MuteList`, `NgWordFilterList`, `NgWordFilterSetting`, `NgWordEdit`. Use an empty list for screenshots. |
| Hunting Log | `progress` | `MonsterNote`. Inspect the heading for each objective. Check that progress bars, marks and completion indicators are preserved. |
| Gathering Log | `gather` | `GatheringNote`, `GatheringNoteSetting`. Compare the collapsed and expanded location controls. |
| V&C Dungeon Finder | `duties` | `VVDFinder`, `VVDNotebook`. Check the two tabs without entering a duty. Keep artwork and dungeon previews intact. |
| Duty Menu and Duty Recorder settings | `duties` | `ContentsFinderMenu`, `ContentsReplaySetting`. Keep playback controls outside this group. |
| World map | `travel` | `AreaMap` |
| Fishing Log and Fish Guide | `gather` | `FishingNote` contains a map. `FishGuide2` is a separate window. |

## Evidence and limits

The [Gold Saucer parent](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonGoldSaucerInfo.cs) has separate child windows for [Card Decks](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonGSInfoCardDeck.cs), [Card List](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonGSInfoCardList.cs) and [Mahjong](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonGSInfoEmj.cs). The two sources differ on the capitalization of Mahjong, so both exact spellings are included. Likewise, [Social](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonSocial.cs) owns the tab selection and `PartyMemberList` is a separate candidate for the content.

[AreaMap](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonAreaMap.cs) and [FishingNote](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonFishingNote.cs) both own an `Atk2DAreaMap`. Test them separately with the theme on and off. Check landmarks, icons, labels, zoom, region changes, and the strip of fish below the map. Changes to the Fishing Log list must leave map pixels untouched.

Names were cross-checked against the [pinned client definitions](https://github.com/aers/FFXIVClientStructs/tree/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI), [AddonParam](https://github.com/xivapi/ffxiv-datamining/blob/709431b3b550cb83e425fa40e6b8614f2401c36d/csv/en/AddonParam.csv), an [addon name index](https://github.com/Sparrow-prime/FFXIV-AutoBuyer/blob/752c167566ab33ee63098d6461886f43ed2256ac/lib/OmenTools/Info/Game/Data/Addons.cs) and a [Bestiary definition](https://github.com/aers/FFXIVClientStructs/blob/ec6c3ab2a4686066e0ce1780003cec1a60cb07a3/FFXIVClientStructs/FFXIV/Client/UI/AddonXBMMonsterNotebook.cs). Only names were taken from the additional references. Layouts still use the plugin's pinned client dependency.

These entries identify candidates for inspection. Some builds draw child pages as part of a parent. A matching name cannot establish that any particular background will pass the renderer's checks. Actual draw coverage, visibility and input behaviour require verification in FFXIV.
