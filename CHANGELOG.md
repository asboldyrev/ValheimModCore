# Changelog

## 0.2.4 — Native game settings fix

- Hide the Mod settings entry and modal when the native game settings dialog is active, even if the underlying pause dialog remains active. Restore the entry only on return to the in-world pause dialog.
- Extend the visibility regression tests; preserve previous loading-screen guards, public API, assembly identity, config and dependencies.
- The author confirmed the visibility fix in game. Existing compatible Core consumers do not need rebuilding.

## 0.2.3 — Loading-screen fix

- Gate the persistent settings entry and modal on a loaded world, live local player, ready HUD, native loading screen/player/connection, shutdown and respawn state, and actual pause dialog. Close and release modal input on loading, teleport/respawn and Unity scene changes; never restore stale menu focus.
- Evaluate the overlay after native game updates and recheck availability when clicked, avoiding the stale pause flag during game transitions.
- Add settings visibility regression tests. No changes to public API, assembly identity, achievement support, configuration or consumer dependencies. Runtime visual checks still required.

## 0.2.2 — Public achievement support update

- Optional client achievement eligibility override in General → Achievements, off by default, with persistent three-language cheat warning and live status.
- Detect known external achievement plugins, old patcher files and foreign patches on achievement gates; suspend Core's own override on conflict.
- Toggle on/off without changing character/world/item cheat flags, issuing Steam unlocks directly or changing commands. No server changes.
- Optional recorded-progress restoration, off by default: max merge into the general achievement bucket only, preserving difficulty buckets and excluding cheat/command statistics. Native checks determine unlocks; saved history must exist.
- Keep existing public API, assembly identity, config keys and dependencies. Author gameplay checks were generally successful; individual achievements and external-mod combinations remain incompletely verified.


## 0.2.1 — Public update

- Add a reusable native component library: balanced panels, fitted labels, icon and copy buttons, compact filters, selected states, switches, sliders and text inputs.
- Add an optional developer UI gallery, disabled by default.
- Fix content-sized labels under force-expanding Unity layouts and improve input caret, focus feedback and placeholders.
- Add read-only progress indicators with live updates, optional title and status, and theme-based colors.
- Retain the 0.1.2 public API, plugin GUID and CLR assembly identity. Author verified the gallery and existing Navigation and FarmChunkClient interfaces in game.
- No gameplay, save format, server or dependency changes.

## 0.2.0 — Internal test

- Add shared layout geometry, opaque stacked panels, flat rows, fitted labels, decorative frames, selected/inactive button states, icon/copy buttons, compact filter chips, high-contrast switches, sliders and text inputs.
- Optional UI Playground inside General settings (off by default).
- Preserve 0.1.2 public method signatures and IUiTheme, and retain CLR assembly version for existing consumers. This intermediate build was superseded by 0.2.1.
- Existing settings slider delegates to shared component. No new server or gameplay functionality.

## 0.1.2 — First public release

- Fixed button height, centered captions and independent metric value regions.
- Native shared UI components and one original Valheim theme.
- In-game settings registry, localized labels and persistent BepInEx settings.
- Independent settings-menu scale and global UI scale.
- Configurable, optional registered hotkeys with conflict warnings.
- Shared foreground/modal layering and input blocking for Core windows.
- Experimental developer API; no dedicated server installation required.

## 0.1.1 — Internal test

- Improved Canvas ordering, modal pointer routing and synchronized scaling.
- Compact settings layout and independent settings-menu scale.

## 0.1.0 — Internal test

- Initial native UI, settings menu and mod registry.
