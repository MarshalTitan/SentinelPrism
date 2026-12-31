# Sentinel Prism changes

## 0.2.3.7 · Classes/Jobs header visibility

- Remove the dark fill that could obscure DoW/DoM and DoH/DoL when a frame draws over the captions. The centre of every replacement frame is transparent.
- Apply the theme accent to the moving selection while keeping its original transparency. Retain white outlined captions, themed class and job icons, and existing user preferences.
- New tests draw the frame last on both pages and check the resulting text, outline and selection pixels. Live gameplay confirmation is pending.

## 0.2.3.6 · Classes/Jobs artwork

- Restore Prism icons on both pages. A job icon can share local coordinates with the selector without belonging to it.
- Keep the themed DoW/DoM and DoH/DoL switch when the game supplies a single backing or only one visible caption. Use white outlined lettering and keep decorative frames transparent over the text.
- Preserves native page selection, input, job levels, equipment and saved appearance settings. Includes regression checks for both pages, layering, icon loading and restoration. Live gameplay verification is pending.

## 0.2.3.5 · Classes/Jobs selector

- Handle the selector before ordinary tabs, buttons and rows. Style both headings, the background and the selected segment together. Keep native artwork and labels when the layout is incomplete or uncertain.
- Check **Last Classes/Jobs selector** in **/sprism diagnostics** to see which path ran. The result contains no player or UI text.
- Added tests for alternate layouts, missing parts, selection and restoration. In-game visual verification is pending.

## 0.2.3.4 · Classes/Jobs

- Give the DoW/DoM and DoH/DoL legends high-contrast text and a dark outline on themed tabs. Handle muted native tints, low caption opacity, nested labels and captions outside the button.
- Keep native hover, selection, input targets, class entries and artwork intact. Leave the verified switch native when independent text cannot be safely identified.
- Added selection, hover, visibility and restoration fixtures. In-game review is pending.

## 0.2.3.3 · Delivery Moogle

- Added contrast and outline handling for letter bodies, nested editors, recycled rows and mail controls. Preserved disabled states, coloured text, links and artwork.
- Extended neutral caption checks to longer text and eligible nested panels. Background estimates include text modulation and effective opacity.
- Added Native UI Diagnostics to **/sprism diagnostics** with local Rewind review, aggregate readings shared with Hub and a shortcut to check installed layouts.
- Reused artwork when only typography changes. Paired ink with the actual plate palette during throttled theme updates and refreshed discovery readings on character and area changes.
- Preserved independent native and embedded appearance preferences. Live visual verification remains pending.

## 0.2.3.2 · Embedded controls

HUD Elements now gives embedded controls the active Prism theme. When opened through Hub, the inspector follows Hub while the native game palette stays independent.

## 0.2.3.1 · Mogpendium, text contrast and chat controls

Compact chat controls now use centred, inset artwork in normal and highlighted states. The settings, tab, pin and close controls keep their native click targets. Other menu and job icons retain their existing sizes.

- Added contrast and outlines for Mogpendium objectives on glass, with a separate rule for the light event header.
- Added contrast checks for neutral labels on supported panels and rows. The checks use the existing Automatic text contrast option in Prism and Hub.
- Added **/sprism contrast** and **UI Coverage → Text contrast risks**. The local report compares available stock text colours with the chosen finish. It lists likely problems for review. [In-game checks](docs/TESTING.md#mogpendium-and-text-contrast) are pending.

## 0.2.3.0 · Readability and native controls

**Typography** has separate controls for automatic caption contrast, stronger lettering and glass contrast. These settings are also available under **Hub → Appearance → Native FFXIV Appearance → Text contrast**. The foreground pass targets neutral labels, including both Keybind columns, while preserving warning, requirement and item colours. It neither reads nor stores key assignments. Use **Native Windows** to enable the configuration group for Support Desk and Keybind, the item tooltip group for slot labels, and the progress group for achievements. Existing opt-outs remain in effect.

Support Desk covers the main window plus list, editor and detail dialogs. Short equipment slot labels use the same tooltip surface as long labels. Numeric controls use inset faces and centred symbols without moving the native hit targets. Achievement gauges use a dark track and a contrasting fill whose width belongs to the game. No game progress data is changed.

## 0.2.2.0 · Shared HUD appearance

- Added **/sprism hud** and the shared per-character editor in **HUD Elements**, including the embedded Hub route.
- Replaced plugin-wide reservations with renderer choices for each component. Existing window selections and legacy palette clients remain supported.
- Added per-component tint, border colour and opacity on eligible native surfaces. Live native work respects build approval, pack-only mode and addon exclusions. HUD styling can be switched off separately from gameplay visibility.
- Extended Windows checks for legacy selection, all 14 groups, palette colour conversion, native gauge and party plate restoration, and ImGui themes. [Client checks](docs/TESTING.md#shared-hud-appearance) remain pending.
