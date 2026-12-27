# ValheimModCore 0.1.2 (experimental)

Client-only BepInEx plugin providing common native Unity uGUI and TextMeshPro components, one original Valheim theme, live settings and registered hotkeys. No server dependency or world changes. No third-party UI adapters, web runtime or external assets.

Install the DLL on the client. Open Escape in a world: a separate Mod settings button is displayed near the bottom of the pause screen. It is not injected into the vanilla button list. Menu visibility detection and game input need in-game testing. Existing EventSystem is reused. No extra shortcut is needed for settings. Close the window or resume the game. Change values live; BepInEx persists config entries. Core default scale is 80% at 1080p. Settings menu has its own 60–125% scale (default 80%). Its own scale is applied when the pointer is released; HUD/window scales preview immediately. EN/RU/DE labels, English fallback. Registered keys can be unassigned or combinations; same main key conflicts are conservatively blocked within the registry. No promise of detecting vanilla or arbitrary external bindings. Choice controls cycle options on click in this initial version.

## Developer API

Reference ValheimModCore.dll (do not bundle duplicate copies), use BepInDependency(ModCore.Guid, ModCore.Version) and register in Awake after Core initializes. Dispose your registration in OnDestroy. All API calls on Unity main thread.

```csharp
using ValheimModCore;
using ValheimModCore.UI;
var mod = ModCore.RegisterMod("example.myplugin", "Example");
var section = mod.AddSection("Display");
section.AddToggle(showHud, () => "Show HUD");
section.AddSlider(scale, () => "Scale", 60, 150);
section.AddHotkey("hud", key, () => "Toggle HUD", () => showHud.Value = !showHud.Value);
var ui = ModCore.UI;
// use ui.Panel, ui.Text, ui.Button, ui.ScrollArea, etc.
```

All settings are explicit opt-in ConfigEntry registrations. Technical entries remain in their mod's cfg. Core owns shared theme and components; each mod owns its windows and disposes them. IUiTheme supports future extensions but only ValheimTheme is instantiated now. Design source: src/UI. No general HUD drag editor, full external-hotkey discovery or alternate theme providers in this version. API experimental.

Test pause menu and settings input, keyboard shortcuts, config persistence, language, live scale/density/opacity, long lists and reconnect. Compilation is not a game test.

UI code originated in the same author's FarmChunkClient 0.6.0; independently generated art and game-loaded fonts, no redistributed game assets. MIT.

Consumers may multiply InterfaceScale by a per-window override. SettingsOpen is exposed for optional preview behavior. The Core menu scale is independent of the global HUD/window scale.

## 0.1.1 — layering and interaction fix

- Shared UiLayers policy: ordinary foreground windows 32760, pause entry 32765, modal 32767, plus highest available sorting layer for these canvases. Core does not reorder third-party canvases. HUD keeps its original lower priority.
- Modal fullscreen pointer blocker, small dim overlay, and other Core raycasters suspended until close/disposal. Other windows remain visible. Game/third-party keyboard handling that bypasses Unity EventSystem is not intercepted; actual pointer and controller routing must be tested in game.
- Center captions inside flexible buttons; decorative text, slider parts and scrollbar handles do not capture pointer events separately from their controls. Selected tab styling is distinct from pointer hover; no persistent highlight caused solely by Unity selected state.
- Apply Canvas.scaleFactor directly and synchronously, avoiding a frame of mismatch between CanvasScaler and manual coordinates. Smaller compact settings layout (840x720 logical maximum), independent scale 60–125%, default 80%.

Test all button edges, scrollbars, slider dragging, pause entry, close and Escape/resume, vanilla menu, inventory and minimap overlap, and compare scale before/after release. Check that the modal blocks clicks outside its window and that other Core windows accept clicks again after closing. These are runtime tests; a successful CI build does not verify them.

## 0.1.2 — layout regression fix

Buttons are fixed-height layout leaves with an anchored centered caption, instead of a nested layout group that propagates flexible height. The settings header has an explicit non-flexible height; the settings body retains flexible height. Header, toolbar and shortcut buttons use the same component. Added shared Metric tiles with fixed height, separate caption and value regions, scalable data-face numbers and no numeric ellipsis cutoff. Existing modal layering, scale, input blocker and configuration are unchanged.

Runtime regression checks: settings header height, close/fold buttons remain square where requested, toolbar and sidebar labels, long localized labels, all three statistics values including zero and active/limit, Regular/Compact, scale 60–125%, scrollable long farm list and repeated server refresh. CI compilation is not a Unity layout/render test.

## 0.2.0 — shared component API

See UI-COMPONENTS.md. Additive API in ValheimModCore.UI; IUiTheme remains unchanged. The CLR AssemblyVersion remains 0.1.2.0 while plugin, package and file versions are 0.2.0. Existing consumer DLLs should continue loading; verify in-game. New consumers must declare minimum Core 0.2.0. Existing settings controls are retained except that the slider delegates to the shared implementation.

## 0.2.1

See UI-COMPONENTS.md for fitted-label layout slots, the text input overload and live progress control. Keep CLR AssemblyVersion at 0.1.2.0. Test actual input focus/caret and layout in-game before migrating Navigation and FarmChunkClient.

## Public release 0.2.1

The author confirmed the gallery and existing client interfaces in game. Release packaging changes documentation and manifest website only; runtime source is unchanged from the tested experimental commit. To update Thunderstore, upload the inner asboldyrev-ValheimModCore-0.2.1.zip under the existing asboldyrev team. Retain the package name and increment the version for every subsequent public upload.


## 0.2.3 — loading-screen regression

Test normal Escape → Mod settings and Close/return to game. With pause menu and settings window open, test joining a world, leaving to main menu, reconnecting to a server, teleporting, and respawning after death. During loading (including a stale native Menu.IsVisible flag), neither the entry nor the modal or its raycast blocker should render or capture input. On a subsequent normal in-world pause they must reappear with settings unchanged. Test fast join/leave and the scene-transition frame itself. Verify existing Core consumers and achievement settings still work; the assembly identity stays 0.1.2.0. CI validates the pure visibility matrix, not Unity timing.


## Release package 0.2.3

The release branch packages the runtime source from experimental/0.2.3 unchanged. Manifest and public documentation are updated for this release. The package script validates the manifest version, dependency, ZIP contents, compiled DLL bytes, readable documentation and 256×256 PNG icon. Upload the inner `asboldyrev-ValheimModCore-0.2.3.zip` under the existing asboldyrev team on Thunderstore; do not upload the outer GitHub Actions artifact ZIP. No consumer updates are required.

## Release package 0.2.4

The author verified the native game settings visibility fix in game. The release branch packages the runtime source from experimental/0.2.4 unchanged. The settings entry is visible only in the in-world pause menu, not over the game's own settings dialog; the existing loading and scene-transition guards are retained. The visibility matrix covers 4,096 states. The CLR AssemblyVersion remains 0.1.2.0, and public API, configuration and dependencies remain unchanged.

Upload the inner `asboldyrev-ValheimModCore-0.2.4.zip` under the existing asboldyrev team on Thunderstore; do not upload the outer GitHub Actions artifact ZIP. No consumer updates are required.
