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

## Checks for 0.1.4.0

| Area | Check in the client |
| --- | --- |
| Classes/Jobs | Switch both directions. Read DoW/DoM and DoH/DoL at several scales while idle and hovered. Confirm job names, XP and disabled states are intact. Compare with native tab backgrounds off. |
| Main Command | Inspect all seven bottom buttons, both input modes and the new-content indicator. Check all Main Commands and Orders pages, then scroll and switch tabs. Check that icons keep their identities on recycled rows and that dragging still works. Leave combat actions and traits unchanged. |
| Shared frames | Compare Item Finder, the mailbox and one housing or workshop window on Dark and Light. Confirm the content and controls are identical before and after disabling the extra frames switch. |
| Session audit | Run `/sprism audit` and visit multiple pages. Stop and copy the report. Verify that no chat text, player names or screenshots are present and that Clear scan removes previous observations. |

See the pinned [Actions & Traits layout](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonActionMenu.cs), [list renderer](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Component/GUI/AtkComponentListItemRenderer.cs), [drag target](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Component/GUI/AtkComponentDragDrop.cs), [icon fields](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Component/GUI/AtkComponentIcon.cs) and [localized texture paths](https://github.com/goatcorp/Dalamud/blob/a2f11dda0c143158db3f5a55fc5091ac2182e676/Dalamud/Interface/Textures/Internal/TextureManager.GamePath.cs). Menu sheet names and cell positions were cross-checked against [the ULD resource inventory](https://github.com/Sevii77/frost_ui/tree/234736159d70aa33d5755e0fa6575b0a927e61d3/vectors/uld). All exported pixels come from Prism.

## Secondary controls in 0.1.3.0

| Surface | What to check |
| --- | --- |
| Collection and spell tooltips | Enable Action and item tooltips. Look for `ActionDetail`, `Description`, `LovmActionDetail` and `XBMPetActionDetail`. Check that full text, diagrams and icons remain legible. |
| Character and jobs | Compare Beastmaster in Classes/Jobs and Gear Set List. Check Recommended Gear, plates, sort arrows, gear list and the two discipline choices. A shared control may load a different resource in another window. |
| Free Company and Search | Check `FreeCompanyProfile`, member pages and `FreeCompanyActivity` with a dropdown open. Include `SocialDetailA`, `SocialDetailB`, `PcSearchDetail`, `PcSearchSelectLocation`, `CWLSMember`, `BlackList` and `CountDownSettingDialog`. |
| Retainers and shops | Open `RetainerSellList`, `RetainerListSort`, `RetainerSell`, `ShopExchangeCurrency` and its dialog. Check plus and minus without confirming a purchase or sale. Inspect the role of each button, including at the input limits. |
| Travel | Compare the Aethernet map with Prism off and on. Inspect `TeleportSetting` separately. Check the zoom controls, dial and map at different scales. |
| Duty and board | Check the two Duty Recorder choices and nested pages of `Dawn`, `DawnStory`, `DawnStoryMemberSelect` and `TofuList`. The preview and editor canvases retain their artwork. |
| Queue | Check `ContentsFinderStatus`, `ContentsFinderConfirm` and `ContentsFinderReady`. Verify the title, role glyphs, countdown and member count are readable. Check native controls during normal play. |
| Chat | Enable the HUD chat switch. Inspect the input bar, channel selector, tab strip and detached `ChatLogPanel_0` through `ChatLogPanel_3`. Verify timestamps, links, input focus, resizing and log opacity. Keep chat content private. |
| Timers and recipes | Check `ContentsInfoDetail` independently of Timers. Test search, paging and recipe categories without crafting. |

For control identity see [CharacterClass](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonCharacterClass.cs), [Duty Finder](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonContentsFinder.cs), [the area map](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonAreaMap.cs), [the minimap](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonNaviMap.cs) and [Aethernet](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonTeleportTown.cs). The last one really is called `TelepotTown`.

The [MainCommand table](https://github.com/xivapi/ffxiv-datamining/blob/5d45773d35a859bf2ea25c20616554cb508bc5ae/csv/en/MainCommand.csv) supplies icon numbers. [Circle buttons](https://github.com/MidoriKami/KamiToolKit/blob/57d93a0cb90456517bd11a44b16ab967eba25f15/UI/Nodes/Components/CircleButtonNode.cs), [numeric controls](https://github.com/MidoriKami/KamiToolKit/blob/57d93a0cb90456517bd11a44b16ab967eba25f15/UI/Nodes/Components/NumericInputNode.cs), [control names](https://github.com/emyxiv/Dresser/blob/39049a98d092dbc97a74a14078a187de9e6e307a/Dresser/Services/ImageGuiCrop.cs) and [labelled sheet regions](https://github.com/Sevii77/frost_ui/tree/234736159d70aa33d5755e0fa6575b0a927e61d3/vectors/uld) helped identify candidate controls. Those regions still need in-game confirmation. Prism draws its own artwork.

## Evidence and limits

The [Gold Saucer parent](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonGoldSaucerInfo.cs) has separate child windows for [Card Decks](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonGSInfoCardDeck.cs), [Card List](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonGSInfoCardList.cs) and [Mahjong](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonGSInfoEmj.cs). The two sources differ on the capitalization of Mahjong, so both exact spellings are included. Likewise, [Social](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonSocial.cs) owns the tab selection and `PartyMemberList` is a separate candidate for the content.

[AreaMap](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonAreaMap.cs) and [FishingNote](https://github.com/aers/FFXIVClientStructs/blob/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI/AddonFishingNote.cs) both own an `Atk2DAreaMap`. Test them separately with the theme on and off. Check landmarks, icons, labels, zoom, region changes, and the strip of fish below the map. Changes to the Fishing Log list must leave map pixels untouched.

Names were cross-checked against the [pinned client definitions](https://github.com/aers/FFXIVClientStructs/tree/8de5337fa4288a68ff049247619d52a4c92fbaaa/FFXIVClientStructs/FFXIV/Client/UI), [AddonParam](https://github.com/xivapi/ffxiv-datamining/blob/5d45773d35a859bf2ea25c20616554cb508bc5ae/csv/en/AddonParam.csv), an [addon name index](https://github.com/Sparrow-prime/FFXIV-AutoBuyer/blob/752c167566ab33ee63098d6461886f43ed2256ac/lib/OmenTools/Info/Game/Data/Addons.cs) and a [Bestiary definition](https://github.com/aers/FFXIVClientStructs/blob/ec6c3ab2a4686066e0ce1780003cec1a60cb07a3/FFXIVClientStructs/FFXIV/Client/UI/AddonXBMMonsterNotebook.cs). Only names were taken from the additional references. Layouts still use the plugin's pinned client dependency.

These entries identify candidates for inspection. Some builds draw child pages as part of a parent. A matching name cannot establish that any particular background will pass the renderer's checks. Actual draw coverage, visibility and input behaviour require verification in FFXIV.
