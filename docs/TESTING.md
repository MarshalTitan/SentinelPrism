# Prism validation

Prism is an opt-in experimental native interface plugin. This page separates tests on Windows build hosts from checks requiring a logged-in game client. Refer to [the exact workflows](https://github.com/MarshalTitan/SentinelPrism/actions/workflows/release.yml) for each version.

## Automated checks

- Validate the pinned API archive before compilation, pass the actual Dalamud assembly version and embedded ClientStructs source metadata through the compatibility check, and verify expected sizes and offsets.
- Validate the Hub directory, IPC requests, session opt-in, disable, restore and new-build refusal. Exercise profile precedence, missing providers, cosmetic-only import, corrupt data, clipping and setting bounds and round-trip persistence.
- Draw the settings window in headless ImGui at 1920×1080, 2560×1440 and 3840×2160, across text sizes, theme scopes, minimized and full views. Inspect non-empty draw data and balanced style stacks. This test cannot judge visual quality.
- Test original RGBA generator output and parameter sensitivity. Record CPU-only construction samples and test four independent configuration and texture simulations.
- Exercise the real native structs on synthetic data. Test the initial eight family selections, restoration, overlapping draws, detached or modified nodes, invalid lists, protected images, tint fallback, tabs, checkboxes, rails, gauge backdrops and reduced motion. Each initial family is run against a shared **synthetic** layout. This is not a dump of a live addon.
- Verify the ZIP allowlist, DLLs, API level, manifest, icon and commit. Extract twice into an isolated directory and remove the installation while retaining a sample configuration. Two fresh Windows builds must have byte-identical ZIPs. The catalog runs a separate installer audit.

## Performance scope

An active native material uses at most five resident plate textures in the ordinary path, shared across eligible windows on one client. The numbers below count RGBA bytes only. There is no full-scene texture.

| Setting | Window, panel and tooltip size | Button pair | All five RGBA payloads |
| --- | --- | --- | ---: |
| Performance | 48 × 48 | 64 × 32 | 44,032 bytes |
| Balanced | 80 × 80 | 64 × 32 | 93,184 bytes |
| High | 112 × 112 | 64 × 32 | 166,912 bytes |
| Ultra | 144 × 144 | 64 × 32 | 265,216 bytes |

The gallery has its own temporary samples. Runtime GPU allocation, upload, driver overhead and client frame time are not represented by these figures. The default minimum regeneration interval is 200 ms. Unfocused clients reduce quality and motion, with optional reductions in combat and when the player count reaches the chosen threshold. The interval limits regeneration, not the per-draw restore operation. At most four draw transactions can be outstanding and each stores at most 96 reversible node changes. A detached background can force retention of a single atlas until client exit to avoid freeing a referenced texture.

In [the native fixture run](https://github.com/MarshalTitan/SentinelPrism/actions/runs/51148753022), 10,000 two-surface draw/restore iterations took 13.52 and 16.97 ms total on two Windows hosts. Both reported zero managed bytes allocated inside the timed loop. This excludes game draw calls, GPU work, the gallery and plugin dispatch. Recheck on the release commit before comparing versions.

## Client acceptance still pending

Use one test character and no other UI mods for the baseline. Keep the game window visible, record the game build, client scaling, native UI colour scheme, viewport, plugin version, quality and any competing UI plugins. Do not share private character, account or chat data.

| Check | Evidence to collect |
| --- | --- |
| Installation and shutdown | With Prism initially off, confirm normal rendering. Open one native window, enable, disable, restore, unload and reinstall. Compare identical positions and check for stale backgrounds. |
| Native coverage | Check Character, Inventory, Saddlebag, an innocuous confirmation you can cancel, an item tooltip, Retainer List, Market Board and Party Finder independently. Record a redacted screenshot with Prism off and on, plus the Diagnostics counts for each. Repeat for each remaining group before calling it supported. |
| Layering | Overlap Character and Inventory, then move an item tooltip across both. Move and resize windows rapidly and switch between them. Confirm correct frontmost layer, clipping and no stale texture. |
| Input | Exercise mouse drag, keyboard navigation and PlayStation controller focus, cancel, hold, tab switching, scrollbars, sliders and checkboxes. Disabled items must remain disabled. Cancel purchase and discard prompts without spending or discarding. |
| Readability | Compare a bright outdoor area and dark interior with each native colour scheme and scale. Check rarity, borders, text contrast and focus. Include 1080p, 1440p and 4K when available. |
| HUD | Check each category alone and together, then load and unload Sentinel HUD. Confirm sums, fill widths, timers, job colours, enemy casts, statuses and hotbar feedback remain accurate. |
| Client transitions | Try character changes, duty transitions, UI reload, plugin reload, game restart, and switching an applied Sentinel Profile while previewing another. Check retained opt-outs. |
| Dependencies | Repeat without Hub, Profiles and HUD. Exercise Quick Launch, preview and restore with Hub installed. Try an existing UI collection separately, with overlapping groups disabled initially. Check the mod collection remains unchanged. |
| Performance | Compare the same 60-second scene off, Balanced and Ultra. Record frame time percentiles, CPU and GPU utilization and memory in quiet areas, combat and a busy city. Repeat with four clients, focus each and check the other three reduce effects. |

**Stop on any unexpected input changes, missing important text or unsafe overlap.** Use `/sprism off` or disable the plugin. If Prism reports a detached background or missing draw completion, restart the client. **Copy surface readings** only places a small technical summary on the clipboard. Review it before sharing.

