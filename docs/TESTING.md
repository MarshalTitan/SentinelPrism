# Prism validation

Prism is an opt-in experimental native interface plugin. This page separates tests on Windows build hosts from checks requiring a logged-in game client. Refer to [the exact workflows](https://github.com/MarshalTitan/SentinelPrism/actions/workflows/release.yml) for each version.

## Mogpendium and text contrast

- Check the chat control strip at several UI scales with the pointer over each icon and while pressing it. Verify spacing, tooltips, tab management and settings. Compare the same symbols in other windows.

The automated fixtures exercise mixed backgrounds, recycled rows, protected colours, opt-outs, recovery, and contrast report filtering. They use a synthetic layout. Live checks are pending.

1. Open **/sprism contrast** with styling off. Verify that the scan completes and the local report contains only technical references. Repeat after changing to a light finish. Confirm that opening a current report does not start another scan.
2. Enable native styling on an approved build with **Vendors and exchanges**, **Inner backgrounds** and **Automatic text contrast** on. Check both Mogpendium hunts, every category, selected and unselected rows, scrolled duties and the right-hand duty details. Keep the event artwork, upper parchment text, currency quantities, icons, status colours and disabled states intact.
3. Try 40%, 80% and 100% background opacity at different UI scales, light and dark environments, and controller focus. Check a shop, the market board and inventory. Confirm no change to click targets, scrolling or the Open Duty Finder action.
4. Toggle Automatic text contrast in Prism and the embedded Hub editor. Verify immediate restoration with the option off, pack-only mode, an excluded window, and Prism disabled. Confirm that the same appearance returns after re-enabling, reopening and changing zones.

## Shared HUD appearance

Windows CI includes the shared component list, legacy selection and palette round trips, renderer decisions, no automatic enablement, synthetic native tint and restoration, and the embedded HUD Elements route. In a logged-in client, verify each step below on a backed-up character. These checks are pending until run against FFXIV.

1. With Prism alone, start with existing opt-ins and opt-outs. Open **/sprism hud** and filter the 14 groups. Test a known gauge border, party plate, quest plate and inactive chat tab. Verify opacity, labels, gameplay colours, clicks, fades and original art after switching back to Native FFXIV.
2. With HUD alone, verify existing replacement controls and manual palettes. Add Prism. Apply one colour override from each editor. Change modes while casting, when switching targets and with the native HUD hidden. Check for unintended duplicates and for restoration when the replacement is stopped.
3. Open Hub alongside both plugins. Compare status and colour changes from all three editors. Test inherited colours with Liquid Crystal and a custom palette. Check preview, cancel, reset, copy, save, restore, and restart. Load and unload Hub, HUD and Prism in both orders.
4. With Profiles enabled, apply different profiles and log into a second character. Confirm appearance, visibility, and native build approval remain independent. Restore an appearance backup. Verify no extra config writes with all editors idle.
5. Try Prism off, unapproved builds, pack-only mode, native exclusions, disabled panels and transitions between areas. Shared changes must never grant build approval, inject native changes when blocked, or change the player's gameplay visibility preferences.

## Automated checks

- Validate the pinned API archive before compilation, pass the actual Dalamud assembly version and embedded ClientStructs source metadata through the compatibility check, and verify expected sizes and offsets.
- Validate the Hub directory, IPC requests, session opt-in, disable, restore and new-build refusal. Exercise profile precedence, missing providers, cosmetic-only import, corrupt data, clipping and setting bounds and round-trip persistence.
- Draw the settings window in headless ImGui at 1920×1080, 2560×1440 and 3840×2160, across text sizes, theme scopes, minimized and full views. Inspect non-empty draw data and balanced style stacks. This test cannot judge visual quality.
- Test original RGBA generator output and parameter sensitivity. Record CPU-only construction samples and test four independent configuration and texture simulations.
- Exercise the real native structs on synthetic data. Test the initial eight family selections, restoration, overlapping draws, detached or modified nodes, invalid lists, protected images, tint fallback, tabs, checkboxes, rails, gauge backdrops and reduced motion. Each initial family is run against a shared **synthetic** layout. This is not a dump of a live addon.
- Verify the ZIP allowlist, DLLs, API level, manifest, icon and commit. Extract twice into an isolated directory and remove the installation while retaining a sample configuration. Two fresh Windows builds must have byte-identical ZIPs. The catalog runs a separate installer audit.

### Native regressions

Synthetic tests exercise alternate visible tab faces, keyboard focus on an inactive tab, checked state reversal, simultaneous old frame layers, protected map roots, image-based pages, custom texture conflicts, list slots, stale renderer rejection and exact restoration. The symbol tests exercise all generated designs and the supported control identifiers. Full texture conversion, ULD timelines and display output still require FFXIV.

The 0.1.2.0 tests simulate auto-fit job images with single-part native textures, deferred uploads and rollback. They compare each glyph against its precise source pixels. Dropdown tests cover the open list, closed button, arrows, foreign controls, opt-outs and selection. Additional synthetic cases cover a typed inset image, similar artwork outside the window, nested button backgrounds, popup lists and headings.

The 0.1.3.0 suite decodes generated TEX samples with Lumina, reopens version 4 packages, checks every default file mapping and verifies sizes, independent scheme families, failed exports and opt-outs. The 580 base paths in the full synthetic fixture include optional icons. The live count depends on installed resources. Queue and chat cases check exact restoration of input controls, status art and tab flags. The tests do not start Penumbra or FFXIV.

### Catalog and menu regression coverage in 0.1.4.0

The Windows tests exercise all 803 registered addon names with a shared synthetic frame and validate isolation of the 260 observation-only names. Each route checks selection, pack-only bypass, artwork preservation and restoration. The 374 standard frame candidates also reject unknown shapes. These tests check rules against controlled layouts. They cannot establish the actual contents of a client window.

Additional fixtures cover the discipline and duty labels, a resource identifier regression, the two menu sheets, recycled command lists, the native drag and icon fields, all 92 command identifiers, client locale paths and menu export opt-outs. The scanner limits stored shapes to 720 in total and 18 per sampled window. Peak counts continue after the shape budget is reached.

## Performance scope

Each client shares up to 13 native plates and 174 optional 32 × 32 icon textures. The map rim is included. Only visible controls request symbols. Up to five missing glyphs upload on each framework update. The CPU colour sheet for icon copying occupies 704 KiB once requested. The gallery uses a separate sheet. These figures count RGBA bytes and exclude the driver and other runtime overhead.

| Setting | Five large surfaces | Seven controls and one 8 × 8 clear plate | Maximum native RGBA with icons |
| --- | --- | --- | ---: |
| Performance | 48 × 48 | 64 × 32 controls | 816,384 bytes |
| Balanced | 80 × 80 | 64 × 32 controls | 898,304 bytes |
| High | 112 × 112 | 64 × 32 controls | 1,021,184 bytes |
| Ultra | 144 × 144 | 64 × 32 controls | 1,185,024 bytes |

The gallery has its own temporary samples. Runtime GPU allocation, upload, driver overhead and client frame time are not represented by these figures. The default minimum regeneration interval is 200 ms. Unfocused clients reduce quality and motion, with optional reductions in combat and when the player count reaches the chosen threshold. The interval limits regeneration, not the per-draw restore operation. At most four draw transactions can be outstanding and each stores at most 192 reversible node changes. A detached background can force retention of a single atlas until client exit to avoid freeing a referenced texture.

In [the native fixture run](https://github.com/MarshalTitan/SentinelPrism/actions/runs/51148753022), 10,000 two-surface draw/restore iterations took 13.52 and 16.97 ms total on two Windows hosts. Both reported zero managed bytes allocated inside the timed loop. This excludes game draw calls, GPU work, the gallery and plugin dispatch. Recheck on the release commit before comparing versions.

## Client acceptance still pending

Use one test character and no other UI mods for the baseline. Keep the game window visible, record the game build, client scaling, native UI colour scheme, viewport, plugin version, quality and any competing UI plugins. Do not share private character, account or chat data.

| Check | Evidence to collect |
| --- | --- |
| Installation and shutdown | With Prism initially off, confirm normal rendering. Open one native window, enable, disable, restore, unload and reinstall. Compare identical positions and check for stale backgrounds. |
| Native coverage | Check Character, Inventory, Saddlebag, an innocuous confirmation you can cancel, an item tooltip, Retainer List, Market Board and Party Finder independently. Record a redacted screenshot with Prism off and on, plus the Diagnostics counts for each. Repeat for each remaining group before calling it supported. |
| Selection | Switch Items and Key Items repeatedly. Hover and focus each inactive tab. Repeat with Character Configuration, Companion and Duty Menu. The selected face should be the only one with the light lower rule. |
| Canvases | Compare the same zoom and flags on the world map and Fishing Log before and after. Check map detail, area rows, the fishing controls and the Challenge Log section headers. |
| Texture pack | With live styling off, export a default Dark pack, inspect the redirects and import it in Penumbra. Verify only the selected mod was added and activation requires manual action. Compare focus edges, popups, buttons and window corners in both resolutions. Repeat with the matching alternate schemes. Check opt-in icons on hotbars. Disable the pack and reload cached textures. |
| Combined mode | Enable the pack and Prism. Switch pack-only mode on and off, check hover, chat input, tabs and all three queue stages. Verify live settings affect only live styling. Check that the Aethernet canvas, map markers, portraits and ready indicators remain clear. |
| 0.1.3.0 | Start a local scan. Check secondary pages, native tooltip contrast, numeric roles, command identity, the discipline and recorder switches, map clarity, and matching HUD colours. Use the [secondary control checklist](ADDONS.md). Stop and copy the scan before unloading. Verify empty reports after clearing and exact restoration after disabling. |
| 0.1.2.0 | On Classes/Jobs and Character (PvP), switch jobs and toggle class artwork alone. Check that each slot shows one symbol at 80% and 100% scale. Open the main menu, hover and keyboard-select options, and check the title and body. Compare the bottom edge of overlapping windows on a bright and a dark background. |
| Child controls | Switch Gold Saucer decks and Mahjong, test Sort and Alliance under Party Members and open Display All in Challenge Log. Check the [page-specific list](ADDONS.md), especially headers, popup options and untouched image previews. |
| Frames and icons | Check the [paired pages](ADDONS.md) on both native light and dark layouts. Compare all four corners at rest and in focus. Check crafting class order, character jobs, menu glyphs and tooltips, then turn Crystal icons off. Verify icons revert, and confirm no changes to fish and item art. |
| Layering | Overlap Character and Inventory, then move an item tooltip across both. Move and resize windows rapidly and switch between them. Confirm correct frontmost layer, clipping and no stale texture. |
| Input | Exercise mouse drag, keyboard navigation and PlayStation controller focus, cancel, hold, tab switching, scrollbars, sliders and checkboxes. Disabled items must remain disabled. Cancel purchase and discard prompts without spending or discarding. |
| Readability | Compare a bright outdoor area and dark interior with each native colour scheme and scale. Check rarity, borders, text contrast and focus. Include 1080p, 1440p and 4K when available. |
| HUD | Check each category alone and together, then load and unload Sentinel HUD. Confirm sums, fill widths, timers, job colours, enemy casts, statuses and hotbar feedback remain accurate. |
| Client transitions | Try character changes, duty transitions, UI reload, plugin reload, game restart, and switching an applied Sentinel Profile while previewing another. Check retained opt-outs. |
| Dependencies | Repeat without Hub, Profiles and HUD. Exercise Quick Launch, preview and restore with Hub installed. Try an existing UI collection separately, with overlapping groups disabled initially. Check the mod collection remains unchanged. |
| Performance | Compare the same 60-second scene off, Balanced and Ultra. Record frame time percentiles, CPU and GPU utilization and memory in quiet areas, combat and a busy city. Repeat with four clients, focus each and check the other three reduce effects. |

**Stop on any unexpected input changes, missing important text or unsafe overlap.** Use `/sprism off` or disable the plugin. Disable any imported pack in Penumbra separately. If Prism reports a detached background or missing draw completion, restart the client. **Copy surface readings** only places a small technical summary on the clipboard. Review it before sharing.


### Readability and native control checks

The Windows tests exercise synthetic native layouts, exact restoration, semantic colour preservation, narrow tooltips, Support Desk panels, nested key assignments, compact steppers, gauge widths and the Hub typography panel. For live testing, change the interface scale, switch between an opaque and translucent theme, and try keyboard, gamepad and mouse focus. Inspect both bindings in each category, class sub-tabs, each equipment label and the surrounding item detail text. Check the four Support Desk pages, FAQ search, reply history, dialogs and selection without submitting a ticket. Inspect both price and quantity rows without confirming a listing. Compare the game counters to the visible fill for partially complete and completed achievements. Turn Prism off, reopen each window and verify the original visuals and hit targets. No live client verification is inferred from the fixtures.

## Embedded settings

Open Prism first, then repeat with HUD first and Hub first. Give each a different local theme. Check the Visibility section, switches, value fields, selection and hover under HUD Elements. Repeat in Hub with reduced motion, a custom toggle colour, 85% text, reduced opacity and each navigation layout. Switch Modern 2 and Obsidian while open. Verify the standalone HUD still has its original overrides after closing, reloading and restarting. Recheck native contrast, Mogpendium and chat controls independently.

## Delivery Moogle and Native UI Diagnostics

The release workflow uses synthetic native layouts. It exercises six Delivery Service addons with the built-in themes, three opacity settings, selected text, long scrolled messages, delayed creation, empty data, disabled controls, tinted labels, warning and link preservation, rollback and changed native values. The contrast estimate uses the face material. Artwork, a backdrop visible through translucent glass, rich-text spans and inherited animation can change perceived contrast.

Live client checks remain pending.

1. Verify the approved game build and enable Delivery service, Inner backgrounds and Automatic text contrast. Open short and scrolling received mail, then sent and system mail. Look for legible timestamps, gil and attachment quantities. Switch to an empty letter list.
2. Compose a reply, select text, hover item attachments and check selected and disabled control states. Check native links, scrollbar movement, unread markers and watermark. Do not record the mail contents.
3. Try several themes, game scales and opacity settings. Switch to another message, teleport, reopen, then disable Prism. Confirm the original appearance returns.
4. Compare Hub counts with **/sprism diagnostics** and use **Report UI Issue** with Rewind loaded. Only technical readings should appear. Leave screenshots off. Repeat without Hub or Rewind and test **Copy diagnostics**.
5. Check Mogpendium, chat buttons, Keybind, Classes/Jobs, item labels and HUD bars during theme changes. A matched surface still needs visual confirmation.

## Character discipline switch · 0.2.3.7

1. With Character, tabs and automatic contrast on, open Character → Classes/Jobs. Verify both DoW/DoM and DoH/DoL labels from each selection, including hover and controller focus. Check the job names, icons, role headings and level colours below the strip.
2. Reopen, switch themes and adjust opacity and UI scale. Check that the labels stay legible and the selected side still follows the native switch. Verify Delivery Moogle independently.
3. Open **/sprism diagnostics** and check **Last Classes/Jobs selector**. Confirm both labels stay white over Prism glass and the active side follows the game. Check both sides again after a theme change. Verify all combat, crafting and gathering symbols after the icon queue drains. Switch back and forth, including while hovering. Confirm both headings and emblems are visible even during selection changes and the blue or custom accent follows the active side. The frame must have no opaque fill over either caption. Toggle the job icon and text options independently. The other controls should stay themed.
4. Turn off tab styling, then disable native styling and compare the original appearance. Test real rendering in game. Native fixture tests cover node changes and restoration.
