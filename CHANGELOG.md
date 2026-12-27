# Sentinel Prism changes

## 0.2.2.0 · Shared HUD appearance

- Added **/sprism hud** and the shared per-character editor in **HUD Elements**, including the embedded Hub route.
- Replaced plugin-wide reservations with renderer choices for each component. Existing window selections and legacy palette clients remain supported.
- Added per-component tint, border colour and opacity on eligible native surfaces. Live native work respects build approval, pack-only mode and addon exclusions. HUD styling can be switched off separately from gameplay visibility.
- Extended Windows checks for legacy selection, all 14 groups, palette colour conversion, native gauge and party plate restoration, and ImGui themes. [Client checks](docs/TESTING.md#shared-hud-appearance) remain pending.
