# Sentinel Prism

**MTitan · /sprism · experimental native styling for Dalamud API 15**

Liquid Crystal gives eligible FFXIV window backgrounds a translucent blue and violet finish. It leaves the original game controls in place. The plugin is designed to run on its own. It includes both SentinelCore libraries. Sentinel Hub, Sentinel HUD and Sentinel Profiles are optional. Penumbra, Aetherment and Glasswork are not required.

**Native styling starts off.** The texture generator and native node transactions have automated tests. They still need in-game validation. Native UI access can cause a client crash on incompatible layouts. Try one window on one client before expanding coverage. No game installation files or mod collections are written.

## Changes in 0.1.2.0

**After updating**, open `/sprism` → **Native Windows** and click **Add character, logs, menus and duties** once. This adds Social and Popups alongside the previous groups. Existing selections stay saved. Individual switches for native buttons and inner backgrounds must be on to style the corresponding controls.

- Character and PvP job controls now receive separate single-symbol textures, including when the game fits an entire image into a small icon. Native art remains visible until the individual texture is ready. Turn off **Use Crystal class and job icons** to keep original class symbols while retaining custom menus, crafting tabs and fishing controls.
- Menus can draw the title, command list and popup in separate windows. Dropdowns get a distinct open state and a darker backing. The original choices, arrows and navigation remain intact.
- Added Gold Saucer child pages, Party Members, Mount Speed, Portraits, Housing, mute and term filters and V&C windows. Hunting Log headings and eligible list controls have separate selectors. Orchestrion and V&C panels with dark lettering use pale glass. Original player portraits, plate designs and dungeon pictures remain intact.
- The square inset on stock windows is removed during the draw when its layout matches a successfully replaced window. The game keeps the original appearance if the replacement fails. The **Diagnostics** clipboard report includes counts for inset layers, buttons and popups.
- See [window groups](docs/COVERAGE.md) and [specific client checks](docs/ADDONS.md). Actual client rendering, localization and interactions require testing in game.

## Changes in 0.1.1.0

- **Selection** follows the native checked state, including alternate visible faces. A bright underline marks the active tab. Focus and hover leave the selection alone.
- **Frame edges** are removed for the duration of a draw when a matching full window face was replaced. Canvas windows keep their native backing. The Fishing Log can still style its list rows independently. Short headings in the Challenge Log have their own treatment.
- **Native Windows → Add character, logs, menus and duties** originally included 12 groups in one click. It keeps existing choices and leaves HUD and master activation unchanged. New candidates include PvP Character, PvP Profile, Companion, Gold Saucer, Duty Menu, Duty Recorder settings, Collection and both sides of Master's Bestiary. Recognized book and PvP pages use pale glass to preserve dark type.
- **Crystal job, crafting, menu and fishing icons** can be switched off independently. Preview examples under **Theme Gallery**. The procedural designs use specific class/job identifiers, recipe controls and menu or fishing texture regions. Items, fish, actions, status effects and unknown images keep their original art.
- **Diagnostics → Copy surface readings** includes counts per observed addon from the last two minutes. Look for swaps, hidden frame layers, active tabs, headings, icons and protected canvases. A window without a compatible replacement can still show native textures.

## Install and try

1. Add [the public Sentinel feed](https://raw.githubusercontent.com/MarshalTitan/Sentinel/main/repo.json) under Dalamud Settings → Experimental → Custom Plugin Repositories. Save, refresh the installer and install **Sentinel Prism**. Update **Sentinel Hub** to 0.19.1.0 or later if using Hub controls.
2. Open `/sprism themes`. Preview **Liquid Crystal** on bright and dark backgrounds. This sample is separate from native game rendering. Apply the finish. The other choices are palette and material variations on the same renderer.
3. Under **Native Windows**, select the groups to try. The initial eight are Character, Inventory, Chocobo Saddlebag, confirmation dialogs, item tooltips, retainers, Market Board and Party Finder. All HUD changes start off.
4. Return to Overview and enable for the current game build. Open a real game window. Check **Diagnostics** while it is visible. A matched surface means Prism found a compatible node. Check its appearance and interaction in game.
5. Use `/sprism off` for an immediate stop. Use `/sprism restore` to stop and clear approval while retaining presets. Disable or uninstall from the normal Dalamud installer. If another plugin retains a changed resource or the conflict warning requests a restart, close the game and relaunch with Prism disabled.

| Command | Result |
| --- | --- |
| `/sprism` | Open or close settings |
| `/sprism on` | Resume on the approved build, otherwise open the local approval page |
| `/sprism off` or `/sprism emergency` | Stop styling |
| `/sprism restore` | Stop and clear approval |
| `/sprism themes` | Gallery and material preview |
| `/sprism performance` | Quality and automatic reductions |
| `/sprism presets` | Saved finishes and automatic links |
| `/sprism diagnostics` | Readings from the loaded client |

## Control and privacy

- **Hub** supplies a dashboard card, Quick Launch and **Appearance → Native FFXIV Appearance** through `/shub prism`. It can request preview, activation, restore, palette, preset, quality, opacity and sync. The first activation on each recognized build requires confirmation inside Prism. Unrecognized headers block native styling.
- **Appearance** in Prism changes the Sentinel settings window. Native palettes are independent unless colour synchronization is selected. Sync follows Prism's effective Sentinel palette and reduced motion. Choosing a specific native finish turns colour sync off.
- **Profiles** links saved finishes to the last applied Sentinel Profile, current activity or local character, in that order. An applied profile takes priority over the others. Job categories cover crafting and gathering. Duty, field and PvP use client conditions. Changes over a linked finish are temporary until saved. Clipboard exports contain only validated cosmetic settings.
- **Sentinel HUD** reserves overlapping gauge, target, tracker and party groups whenever loaded. Other HUD styling is limited to existing plates. No input, actions or overlay controls are injected.
- **Diagnostics → Copy surface readings** is a local, manual operation. No automatic reports, screenshots, character names, chat, account numbers, profile names or credentials are included.

## What the effects do

The native game composites translucent material over the current environment. Frost, highlights, shallow shadows, rounding and rim lighting are generated from original artwork code. No scene blur, true optical refraction, lighting sensor or scene capture is present. Prism substitutes artwork on existing nodes during the game draw. It leaves text, input geometry and unmatched artwork under game control. See [rendering research](docs/RESEARCH.md), [coverage by addon](docs/COVERAGE.md) and the [validation guide](docs/TESTING.md).

## Build the exact tag

Use Windows x64, Git, Python 3.12, .NET SDKs 10.0.405 and 11.0.101 and the pinned Dalamud files. The [release workflow](.github/workflows/release.yml) shows the API archive URL, digest and extraction step. To avoid replacing a development installation, put the extracted DLLs in a new folder and point `DALAMUD_HOME` at that folder. From the checked-out tag run

```powershell
python .github/package.py prepare
dotnet restore tests/Tests.csproj --locked-mode
dotnet build tests/Tests.csproj -c Release --no-restore
dotnet run --project tests/Tests.csproj -c Release --no-build
python .github/package.py check
```

The normalized installer is `bin/Release/SentinelPrism/latest.zip`. The release job checks the actual assemblies, embedded manifest, icon and exact commit, requires equal ZIPs from two clean Windows hosts, then uploads the installer as `SentinelPrism.zip`. The versioned source tag and `SOURCE_COMMIT.txt` identify that code even after the child manifest changes. The central feed separately verifies and registers the public package.

