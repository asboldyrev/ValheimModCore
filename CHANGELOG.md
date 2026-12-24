# Changelog

## 0.1.2 — First planned public release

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

## 0.2.0 (experimental)

- Add shared layout geometry, opaque stacked panels, flat rows, fitted labels, decorative frames, selected/inactive button states, icon/copy buttons, compact filter chips, high-contrast switches, sliders and text inputs.
- Optional UI Playground inside General settings (off by default).
- Preserve 0.1.2 public method signatures and IUiTheme, and retain CLR assembly version for existing consumers. Runtime compatibility still needs testing.
- Existing settings slider delegates to shared component. No new server or gameplay functionality.
