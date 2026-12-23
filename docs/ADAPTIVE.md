# Native coverage and automatic styling

## Using 0.2.0.0

Use **Native Windows** to select families. Existing standard-frame users inherit the three families split from that switch. Existing configuration users inherit HUD element settings. HUD gameplay categories remain separate. Review the five new groups when updating. Lobby styling also needs the pre-login switch. Native build approval and **Pack only** take precedence over appearance presets and remote actions.

| Surface | What to check in game |
| --- | --- |
| Recommendations, Playguide and prompts | Dropdown field, OK, Yes, No, keyboard and controller selection |
| Company Workshop, airships and submersibles | Planning, result, report and component faces, scrollbars and confirmations. Destination maps, item icons and world notifications stay under game control. |
| Login and character selection | Start, data centre, world and character windows, prompts and queue after plugin startup. Authentication input and splash artwork remain untouched. |
| Chat and HUD layout | Opt into chat, then check tabs, input, management glyphs, element settings, dropdown fields and scale. |
| Configuration | Inspect log, hotbar, display name, map, inventory, camera and controller settings. Shared control passes preserve click geometry and native timeline states. |
| Market, exchanges and bank | Compare both amount and price signs, stacked comparison dialogs, list quantities, search and filter. The signs use inset strokes. Only typed numeric owners identify positive and negative roles. |
| Aethernet | The left pane can borrow a recognized shell. Check the map, zoom, destinations and markers for tint or fog. |
| Delivery service | Check list, history, address, editor, viewer and attachment controls. Keep the letter, seal and item artwork native. |
| Character, gear, repairs and glamour | Check navigation, recommended equipment, class headings, preview controls and gear list management at multiple scales. Preserve the model, rarity colours and equipment icons. |
| Achievements | Check the near-completion notification on a dark surface, bright outdoors and with overlapping windows. Dark, neutral captions can be lifted with their original alpha. |

## What counts as evidence

There are 799 curated addon routes, including 374 standard frame routes. There are 264 observation-only identifiers. The local resource index can contribute more. An addon name, ULD definition and current component layout can have different identities. Counts describe identifiers. A detected or partially styled window always needs visual checking.

A new route requires a name that matches the live addon and a local stock ULD, compatible game and client headers, live ownership, ready component managers and a known resource and role. Protected names and unrelated or ambiguous artwork are excluded. The typed draw path checks the current part, crop, role and bounds again before borrowing a texture or changing colour. It never installs input handlers or changes the click region. The transaction restores modified fields at PostDraw or PreFinalize. A detached borrowed resource stops styling and quarantines the atlas until restart.

- **Conservative** accepts exact rules only. **Balanced** adds validated variations. **Manual review** requires approval for an automatic route. Approval cannot authorize an unsupported component.
- **Partial** preserves independently unsupported parts. With partial styling disabled, unresolved candidates roll back the automatic portion before draw. Existing explicitly enabled standard frames remain independent.
- **Discovery** controls the local record of encountered windows. Automatic styling can operate without an audit or scan. Use **Disable automatic theming now** or **/sprism emergencyauto** to retain only manually supported rendering. Use **/sprism off** to stop live changes. File redirects remain controlled in Penumbra.
- Runtime review includes sampled unknown parts, conflicting modifications and lost matches. A change of page or style may also cause a lost match. The stock scan flags possible visual issues such as overlap or low contrast. Verify those in the client. **Report unsupported** controls runtime miss details. Clear existing results to remove earlier records.

## Performance and local data

The normal draw still validates and restores every borrowed node. Sampling and disk writes have separate budgets. Focus changes keep the same native quality and reduce background motion. Common icons can be preloaded. A rare glyph may appear after its first draw. The diagnostics show host callback wall time, image payload bytes, process managed heap, cache hits, worker time including reads and summary or export writes. These measurements exclude GPU execution, driver allocations and unrelated plugin settings writes.

- Up to 1,536 live entries, 64 current sample details and 24 unresolved examples per window. The earlier opt-in audit has its own 720-shape total. No screen capture, game text, private identifiers, profile links, pointers or automatic upload enter coverage reports.
- Up to 1,536 cached signatures. Only current-build, reclassified stock parts are reused. The local recognition file stays below 512 KiB. Changed entries are flushed at most every two minutes during use and at shutdown. Multiple clients can replace cached hints. A missing hint causes a fresh check.
- The deep scan checks indexed local resources and known named files, with up to 32,768 candidate entries, 3,072 layout summaries and 4,096 distinct texture queries. Large resources, missing entries and malformed layouts can limit coverage. It yields between batches and uses an exclusive local lease for saved scans. A second client can reuse an updated baseline. The binary baseline is bounded to 196,640 bytes. Cached summaries may show opaque IDs until the next scan.
- The **Changes** view compares against a prior baseline. Establish one with **Deep UI Scan**, then enable the opt-in after-update check. A changed client build still requires fresh local approval. An unsupported build never enables live writes.
- Use **Clear scans** to clear discovery data and both summaries. **Export** writes a bounded report for the selected kind under the Prism configuration folder in **Reports**. Exported text is user-managed. Filter large reports to inspect a particular window. A copied Hub preview is limited to 60,000 characters.

## Local integration

Sentinel Hub uses the existing native appearance channel for activation and palettes and `SentinelPrism.Control.v1` for dashboard data, discovery, approval, exclusions, settings, scan actions and reports. Both are local calls. Profiles and backup use validated cosmetic settings only. No portable snapshot can grant native approval, start styling, restore a memory address, send messages or change a character identity. Character links, exclusions and approvals remain local.

The test suite uses controlled ULD fixtures, isolated client structures, simulated IPC and ImGui frames. In-game checks still include Alt-Tab and client switching, cold versus warm icons, login and logout, controller navigation, rare popups, real layout variants, mod conflicts and the visual comparisons above.
