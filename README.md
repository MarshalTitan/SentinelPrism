# Sentinel Prism

**MTitan · /sprism · experimental native styling for Dalamud API 15**

Liquid Crystal gives eligible FFXIV window backgrounds a translucent blue and violet finish. It leaves the original game controls in place. The plugin is designed to run on its own. It includes both SentinelCore libraries. Sentinel Hub, Sentinel HUD and Sentinel Profiles are optional. Penumbra, Aetherment and Glasswork are not required.

**Native styling starts off.** The texture generator and native node transactions have automated tests. They still need in-game validation. Native UI access can cause a client crash on incompatible layouts. Try one window on one client before expanding coverage. Prism never edits the game installation. Exporting a pack writes a new local file. You control installation and activation in Penumbra.

## 0.2.3.7 · Classes/Jobs

Open **Character → Classes/Jobs** and switch between **DoW/DoM** and **DoH/DoL**. Enable the Character group, tab styling and **Typography → Automatic text contrast**. Prism uses the game’s active page for the glass trim, preserves the moving highlight’s transparency and applies white outlined lettering to the visible captions. The frame stays clear over both labels even when the game draws it last. Class and job icons are handled independently. Existing icon and theme choices stay in effect. Open **/sprism diagnostics** within two minutes and check **Last Classes/Jobs selector** to see the result. The game keeps control of selection and interaction. No separate setting or preset reset is required.

## 0.2.3.3 · Delivery Moogle and diagnostics

For received and sent mail, select **Native Windows → Delivery service and attachments**, **Settings → Inner backgrounds** and **Typography → Automatic text contrast**. Open the message again. Dark plates use bright body text with a contrasting outline. Bright plates use dark ink. Prism evaluates the current message on each draw and restores native colours afterwards. Disabled buttons retain a muted tone. Existing semantic colours, attachment artwork, links and the watermark stay under native control.

Open **/sprism diagnostics** for the recent window counts and **Report UI Issue**. Compatible Rewind versions open a local preview. **Copy diagnostics** copies the technical counts and last known issue category. Prism never reads the message body, input or sender. Leave screenshots disabled when reviewing private correspondence.

The read-only **Sentinel.SentinelPrism.NativeDiagnostics.v1** endpoint returns JSON for Hub and Rewind. Counts refer to enabled windows drawn within the past 1.2 seconds. Fully themed means all measured surfaces matched during discovery. Protected content, visual overlap and game-rendered rich text still need inspection. Resource warnings include delayed glyph uploads. Use **Check installed layouts** for separate stock texture and contrast checks.

## 0.2.3.1 · Mogpendium, text contrast and chat controls

Compact chat controls now use centred, inset artwork in normal and highlighted states. The settings, tab, pin and close controls keep their native click targets. Other menu and job icons retain their existing sizes.

**/sprism contrast** opens **UI Coverage → Text contrast risks**. It starts a local Deep UI Scan if this session has no detailed results for the current panel colour. Use **Deep UI Scan** to refresh manually. The report compares available stock text colours with the estimated panel colour at scan time. It flags ratios below 4.5 to 1. Actual backgrounds, transparency, selected rows and dynamic text may differ. This scan works with styling off and requires no screenshots or manual opening of every page.

For the Mogpendium, enable **Native Windows → Vendors and exchanges**, **Inner backgrounds** and **Typography → Automatic text contrast**. Live styling must be active. Check the objective list, explanation and detail text against the dark panels. The upper parchment retains dark lettering. Prism also checks neutral labels inside eligible themed panels and rows during normal use. Scan findings alone never authorise a change. These controls and the coverage page are available through Hub's embedded Prism editor.

## 0.2.3.0 · Readability and native controls

**Typography** has separate controls for automatic caption contrast, stronger lettering and glass contrast. These settings are also available under **Hub → Appearance → Native FFXIV Appearance → Text contrast**. The foreground pass targets neutral labels, including both Keybind columns, while preserving warning, requirement and item colours. It neither reads nor stores key assignments. Use **Native Windows** to enable the configuration group for Support Desk and Keybind, the item tooltip group for slot labels, and the progress group for achievements. Existing opt-outs remain in effect.

Support Desk covers the main window plus list, editor and detail dialogs. Short equipment slot labels use the same tooltip surface as long labels. Numeric controls use inset faces and centred symbols without moving the native hit targets. Achievement gauges use a dark track and a contrasting fill whose width belongs to the game. No game progress data is changed.

## 0.2.2.0 · Shared HUD appearance

Use **/sprism hud** to search and open any of the 14 HUD groups. Prism, Sentinel HUD and Sentinel Hub share these controls for the current character. A change to the shared appearance updates the other open editors. Hub remains optional. Back up the current appearance or save a named preset before making broad changes.

**Automatic** follows an active HUD replacement for that component. Otherwise Prism can tint its selected native surfaces when native styling is approved and enabled. **Native FFXIV** leaves that component to the game. **Prism** selects native styling. Where HUD supports replacements, **Sentinel HUD** and **Combined** use the HUD renderer. Combined also inherits Prism's palette with explicit overrides taking priority. Select a Prism fallback if the group should retain native styling when its replacement is unavailable.

Prism tints identified backgrounds, gauge backdrops, typed borders and minimap trim. Chat uses the shared atlas and can be tinted or faded further. Native artwork, bar fills, labels, positions, hitboxes and gameplay visibility remain under game control. Replacement geometry, text and other HUD-only settings require Sentinel HUD. Support varies by component. The HP, MP, CP and GP group corresponds to one native parameter widget.

Under **Themes, presets and backups**, choose **Disable Prism styling on all**, then **Apply preview** to stop native HUD styling for this character. You can still use replacement bars. **/sprism off** stops all Prism live styling, including native windows. Neither command uninstalls independently activated texture packs. Pack-only mode, build approval, per-window exclusions and control switches continue to apply.

Existing Prism group choices are the starting point until you explicitly override them. Shared changes are saved separately by SentinelCore. Switching renderer, loading a plugin or selecting a character does not rewrite the old choices. A reset to inherited settings can therefore restore a previously selected group. The older two-colour palette and Control v1 endpoints remain available to existing clients. See [the test matrix](docs/TESTING.md#shared-hud-appearance) for checks still requiring a running client.

## 0.2.1.0 · Recommendation and achievement controls, chat and Hub

**Native Windows** uses the activity group for Recommendations and the progress group for achievement notices. Eligible dropdowns, open selections, list rows, dividers, scrollbar tracks, thumbs and notification checks now share Liquid Crystal faces or accents. The arrow keeps its original direction. Unidentified artwork, achievement emblems and medals stay native.

**HUD Elements → Chat** is still opt-in. With buttons, tabs, icons and panels selected, Prism reuses live chat tab faces, narrow strip ends, the channel selector, plus and settings icons and adjacent control skins. Detached log windows use their own geometry. A combined icon and button retains its drawing and receives an accent when identified. The renderer leaves chat input state, links, message content, controller focus and click regions alone. It restores each borrowed part after drawing. The live treatment is independent of any installed texture pack.

**Hub → Prism controls** and **Prism diagnostics** embed Prism's own pages. Choose a section from the dropdown. Both windows use the same build approval, consent, settings, preset and diagnostics state. Global appearance changes apply to plugin windows. Native colours remain independently configurable with **Match native colours to this window** off.

The API 15.0.5.0 test fixture uses reviewed ClientStructs revision `1f97c64`. A changed game or native module can require renewed approval. Review the native UI settings again after an update. Do not assume a disabled native theme is a missing plugin.

### Verification

Synthetic fixtures exercise dropdown states, achievement selection, checkboxes, rails, toolbar identity, resizing, focus, reopening and byte-for-byte restoration of tested nodes. A 10,000-draw test reports elapsed time and thread allocations for a small synthetic toolbar. Neither figure measures a game frame. In FFXIV, compare chat opt-out and opt-in, selected tabs, channel changes, links, message entry, alternate scaling, gamepad focus and alt-tab. Verify medallions and native achievement text at low and high opacity. Use **Diagnostics** to check peak timing and atlas memory. Disable live styling to compare native appearance, with independent texture packs disabled separately.

## 0.2.0.0 · Adaptive controls and local coverage

1. Open **/sprism → Native Windows**. Review selected groups or use **Add all supported windows**. This includes the new Company Workshop, delivery service, gear comparison, HUD layout and lobby groups. Chat and the minimap remain separate under **HUD Elements**. Check **Settings** for buttons, tabs, rails, icons, checks and inner panels. Keep **Pack only** off for live changes.
2. Open **/sprism auto**. Balanced accepts validated stock controls including compatible variations. Conservative requires exact matches. Manual review queues new automatic matches on **UI Coverage** for approval. Each mode leaves unsupported components and gameplay artwork alone. Full native styling still requires local approval for this game build.
3. Enable **Style pre-login dialogs and title controls** if wanted. Use the global finish or remember the last appearance. Enable the confirmation and auxiliary groups for matching prompts. Styling is available only after Dalamud, Prism and the relevant native resources load. Earlier screens, authentication fields, world artwork, transitions and unsupported title assets stay native.
4. **/sprism coverage** shows observed, structural and stock evidence separately. Expand a category, inspect a window and use **Restore and exclude** to return it to native rendering. An independent Penumbra pack must be disabled in Penumbra. Disable one rule, revoke an approval, or stop all automatic changes in **Automatic Theming**. Hand-configured window groups still work. Use **/sprism off** to stop all live styling.
5. **/sprism deepscan** runs a bounded local resource scan. It can run with styling off. New compatible controls can also be recognized in normal play without a scan. Save a baseline and opt into the after-update check to compare future changes. **/sprism review** filters for unresolved findings. **/sprism report** copies the selected view. Review before sharing.

Native surfaces borrow Prism's textures during the game draw. This preserves game z-order and input geometry. Focus changes reduce animation and background uploads without changing native quality. The live atlas survives loading pauses. A replacement is prepared before retiring the previous atlas. A failed upload, new game build or unavailable resource can still leave native controls visible.

Hub and Profiles can use the [local settings channel](docs/ADAPTIVE.md) and existing appearance controls. Preset and character links stay local. No scan opens a window, captures the screen or uploads data.

## Matching Sentinel windows

Choose **Prism / Liquid Crystal** under **Appearance → Window theme** to style this plugin. Use Sentinel Hub's Appearance page to apply it across updated Sentinel plugins. The window theme works with native styling off.

To match FFXIV, choose **Liquid Crystal** in **Theme Gallery**. Alternatively, turn on **Match native colours to this window** in **Settings**. Sync pairs the brighter plugin text accents with the original native blue and violet colours. Your saved native finish, quality, opacity and custom presets stay intact. Turn sync off to return to the independent colours. Existing Penumbra packs stay fixed until you export and install a new pack.

## Changes in 0.1.4.0

1. Use `/sprism` to enable the updated build. For live styling leave **Texture Pack → Pack only** off. Under **Native Windows**, choose **Enable Crystal menus and class tabs** to select Character and Main menus, turn on icon matching and enable tab backgrounds. Other window groups, HUD preferences and the separate class icon switch stay as configured.
2. Inspect **Character → Classes/Jobs** and switch between combat and crafting/gathering. Prism brightens dark lettering on the discipline switch. A verified switch keeps the same glass style even when the game exposes a single caption or background. Check class and job icons on both pages. It also checks segmented captions in Duty Finder and Duty Recorder.
3. Check the seven main menu buttons, **Actions & Traits → Main Commands** and the three Orders categories. Prism handles layered buttons, drag targets and recycled list rows. It retains game artwork for combat actions, traits, cooldowns and items.
4. For broader coverage choose **Additional standard window frames** or **Add all supported windows**. The latter reselects every non-HUD group. In 0.2.0.0 the standard frame switch covers 374 names. Mail and 16 other cases now have dedicated families. Shared automatic controls are independently selectable.
5. If using Penumbra, older packs are static. Export a new pack with **Include main menu, command and settings icons** checked, import it and use only one Prism pack at a time. The optional export includes both the menu strip and category sheet in both resolutions. Live heading adjustments require live styling.

### Check several windows in one session

Run `/sprism audit` with live styling enabled. Close the settings window and use the game as usual. The session audit runs until you stop it, disable Prism or unload it. `/sprism stopscan` ends collection. `/sprism report` copies a technical summary for review, including peak icon and heading counts. Starting a new audit or scan clears the prior sample. No window is opened automatically. The scanner keeps sampled data in memory, never reads message text and never submits a report. A count only reflects observed controls. It cannot establish visual quality or cover a page that was never opened.

## Use Penumbra for shared textures

1. Choose a finish under `/sprism themes`, then open `/sprism pack`. For the first check use the native Dark UI. The optional extra schemes check Classic FF, Clear Blue and Clear Green. Light and Clear White have dark lettering and need a different contrast treatment.
2. Choose whether to include the common ButtonA face. Command and job icons are off by default because the same files can also appear on hotbars. Select **Export local .pmp**. Prism checks installed dimensions and skips missing or incompatible sets. The output goes in the Prism configuration directory under `Exports`. Each export creates a separate file containing only generated artwork and metadata.
3. Select **Queue import in Penumbra** or **Copy file path** and use Penumbra's manual import. Review conflicts and enable **one** Prism finish in the collection assigned to the interface. A queued request still needs your review. Reopen the window or restart the client for cached textures.
4. Turn on **Pack only · stop live styling** to see Penumbra's changes by themselves. Shared window frames, focus edges, context backgrounds and common buttons can change across windows even when Prism is closed. Turn pack-only mode off and enable Prism for live hover feedback and specific controls such as chat and queue panels. The pack stays fixed when you change a slider or profile. Export again to update it.
5. **To revert**, disable the pack in Penumbra, use `/sprism off` for live styling, then reload cached textures. Disabling Prism, removing a window from its selection or revoking Prism's build approval cannot unload a separate mod. Recheck the pack after a game update.

Prism generates standard and high-resolution resources. A partial match cannot replace a complete window family. Shared textures reach every use of the corresponding game resource. Unique panels, mixed sheets, portraits, maps and combat indicators require individual handling. No game files, collection assignments, priorities or other mods are edited by the exporter.

## Changes in 0.1.3.0

After updating, open **/sprism → Native Windows → Add all supported windows** for the broadest coverage. This is optional. It enables all window groups including ones you may have turned off. **Add windows and tooltips** selects 27 groups. Neither action enables Prism itself or changes HUD switches. Under **HUD Elements** enable **Minimap trim and controls** and **Chat backgrounds, input and tabs** separately.

- The Duty Finder group includes the queue status, the initial duty prompt and the member check after accepting. Chat covers the main panel, input background and matching tabs on the four log panels. Message contents, chat links, role indicators and duty actions stay native.
- Crystal has distinct Beastmaster and Bestiary symbols. Main Commands, Titles sorting, Character controls, fishing and crafting navigation use original symbols where the game exposes a recognized image. Ability, item, mount, minion and portrait artwork remains native.
- Buttons have a stronger curved edge with a highlight on focus or hover. Adjust **Glass Effects → Reflection**, **Hover brightness** and **Corner radius**. Use **Transparency** at zero for solid window and panel centres. Fades and disabled states still belong to the game.
- The renderer replaces the texture on recognized controls during the native draw and restores it afterward. Matched redundant inset layers borrow a fully transparent texture to prevent a second square background. No screen-sized painted layer or replacement input handling is involved. Individually drawn controls, unique backgrounds, custom skins and unsupported panels can still look native.
- The action tooltip group targets hover cards in the collection guides, Facewear, Fashion Accessories, Blue Magic, Bestiary, PvP and Verminion. Additional groups cover the hotbar editor, Company Profile, Search Info, Custom Location, Blacklist, Strategy Board, Signs, Countdown, retainer sorting and Markets. Numbers, signs, disabled states and editing remain under the original controls.
- NPC shops and exchange dialogs, Teleport Settings, Timers details, Duty Recorder, Trust and Duty Support have separate checks. Duty Finder details can receive pale glass under dark text. Aethernet, world maps and Strategy Board drawings are excluded from broad panels. Map tiles, labels, markers, weather and party portraits stay native.
- For optional linked bars use the current **Sentinel HUD** and choose an available replacement under **HUD Elements**. The original manual HUD colours are preserved.

### Collect missed windows during normal play

With Prism enabled, run `/sprism scan`, close the settings window and play normally. The sample automatically stops after 15 minutes. Open or hover controls as usual. Run `/sprism report` to copy the readings. Review the clipboard and share only what you want to report. The sample survives closing the window and zoning. **Clear scan**, starting another scan or unloading Prism discards it.

The report includes game build, appearance switches, known addon identifiers and bounded technical details such as node type, dimensions, texture hash and source rectangle. It never reads window text or captures pixels. There is no automatic upload. Unlisted identifiers are restricted to a public name table and never trigger styling. A report can identify a missing window or unmodified surface. It cannot prove the rendered colour, clipping or contrast. For a visual issue include the native colour scheme, UI scale and one cropped, redacted example if useful.

## Changes in 0.1.2.0

The previous window selection added Social and Popups. Existing selections stay saved. Individual switches for native buttons and inner backgrounds must be on to style the corresponding controls.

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
- **Diagnostics → Copy coverage report** includes counts per observed addon from the last two minutes. Look for swaps, hidden frame layers, active tabs, headings, icons and protected canvases. A window without a compatible replacement can still show native textures.

## Install and try

1. Add [the public Sentinel feed](https://raw.githubusercontent.com/MarshalTitan/Sentinel/main/repo.json) under Dalamud Settings → Experimental → Custom Plugin Repositories. Save, refresh the installer and install **Sentinel Prism**. Update **Sentinel Hub** to 0.19.1.0 or later if using Hub controls.
2. Open `/sprism themes`. Preview **Liquid Crystal** on bright and dark backgrounds. This sample is separate from native game rendering. Apply the finish. The other choices are palette and material variations on the same renderer.
3. Under **Native Windows**, select the groups to try. The initial eight are Character, Inventory, Chocobo Saddlebag, confirmation dialogs, item tooltips, retainers, Market Board and Party Finder. All HUD changes start off.
4. Return to Overview and enable for the current game build. Open a real game window. Check **Diagnostics** while it is visible. A matched surface means Prism found a compatible node. Check its appearance and interaction in game.
5. Use `/sprism off` to stop live styling. Disable any installed pack separately in Penumbra. Use `/sprism restore` to stop and clear approval while retaining presets. Disable or uninstall from the normal Dalamud installer. If another plugin retains a changed resource or the conflict warning requests a restart, close the game and relaunch with Prism disabled.

| Command | Result |
| --- | --- |
| `/sprism` | Open or close settings |
| `/sprism on` | Resume on the approved build, otherwise open the local approval page |
| `/sprism off` or `/sprism emergency` | Stop live styling |
| `/sprism restore` | Stop live styling and clear approval |
| `/sprism themes` | Gallery and material preview |
| `/sprism pack` | Export a Penumbra mod or switch pack-only mode |
| `/sprism performance` | Quality and automatic reductions |
| `/sprism presets` | Saved finishes and automatic links |
| `/sprism diagnostics` | Readings from the loaded client |
| `/sprism scan` | Start a local 15-minute sample while enabled |
| `/sprism audit` | Start a local session audit while enabled |
| `/sprism stopscan` | Stop early and keep this sample |
| `/sprism auto` | Automatic rules, client economy and login options |
| `/sprism coverage`, `missing`, `changes`, `review` | Open the dashboard or a filtered report |
| `/sprism deepscan` | Start the stock resource scan |
| `/sprism contrast` | Review text contrast risks and scan if the current panel colour has no results |
| `/sprism pause`, `resume` | Pause or resume discovery and scans |
| `/sprism clearscan` | Clear saved summaries, runtime results and recognition cache |
| `/sprism report`, `export` | Copy the selected report or write it to the local Reports folder |

## Control and privacy

- **Hub** supplies a dashboard card, Quick Launch and **Appearance → Native FFXIV Appearance** through `/shub prism`. It can request preview, activation, restore, palette, preset, quality, opacity and sync. The first activation on each recognized build requires confirmation inside Prism. Unrecognized headers block native styling.
- **Appearance** in Prism changes the Sentinel settings window. Native palettes are independent unless colour synchronization is selected. Sync follows Prism's effective Sentinel palette and reduced motion. Choosing a specific native finish turns colour sync off.
- **Profiles** links saved finishes to the last applied Sentinel Profile, current activity or local character, in that order. An applied profile takes priority over the others. Job categories cover crafting and gathering. Duty, field and PvP use client conditions. Changes over a linked finish are temporary until saved. Clipboard exports contain only validated cosmetic settings.
- **Sentinel HUD** advertises active replacement components to the shared editor. Party, alliance, tracker and Limit Break styling remains available even when HUD is loaded.
- **Diagnostics → Copy coverage report** is a local, manual operation. No automatic reports, screenshots, character names, chat, account numbers, profile names or credentials are included.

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


## 0.2.3.2 · Appearance

HUD Elements now gives embedded controls the active Prism theme. When opened through Hub, the inspector follows Hub while the native game palette stays independent.
