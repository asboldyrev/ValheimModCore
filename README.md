# ValheimModCore

A shared **client-side framework for Valheim mods**. It provides one native, Valheim-inspired interface, a common settings menu and configurable shortcuts. Other mods can register their settings and build interfaces using its public C# API.

**Version 0.2.4 — native game settings visibility fix.** Core can also be used independently for optional achievement support and the common settings menu; mod-specific settings appear when compatible plugins register them. This package does not include FarmChunkClient or FarmChunkServer.

![ValheimModCore in-game settings menu](https://raw.githubusercontent.com/asboldyrev/ValheimModCore/release/0.1.2/docs/settings-preview.webp)

*Actual in-game screenshot with FarmChunkClient registered. The FarmChunk section is not included in Core itself.*

## Features

- Open **Escape → Mod settings** in a loaded world using the button near the bottom of the pause screen. The entry and modal are hidden while the game's own settings are open, and during native loading, teleport/respawn and scene changes, even if the pause menu still reports itself visible. No extra shortcut is required.
- Adjust interface scale, settings-menu scale, background opacity and density in game. Changes are saved through BepInEx.
- English, Russian and German mod labels; automatic game-language detection, with English fallback.
- Reusable native Unity uGUI and TextMeshPro components: windows, buttons, rows, cards, metrics, icons, progress bars and scroll areas.
- One original dark, warm Valheim-inspired theme. No web runtime, external UI framework or mandatory third-party UI mod.
- Registered actions can use configurable key combinations or remain unassigned. The manager warns about overlapping main keys among registered actions.
- Modal settings window blocks pointer interaction with other Core windows while keeping them visible for previews.
- Optional achievement support and recorded-progress recovery, both disabled by default. **May count actions performed with cheats.**

## Installation

Install with r2modman, Thunderstore Mod Manager or a compatible manager. BepInExPack for Valheim is the only declared dependency.

For manual installation, extract the package's `plugins/ValheimModCore.dll` into `BepInEx/plugins/ValheimModCore/`. Remove older duplicate copies before starting the game.

Install **on the client only**. Dedicated servers and other players do not need Core. It does not add gameplay mechanics or prefabs. The optional achievement setting is disabled by default.

## Settings

Open the in-game settings menu and select General. Registered compatible mods have their own sections.

| Setting | Default | Range / options |
| --- | --- | --- |
| Interface scale | 80% | 60–150% |
| Settings menu scale | 80% | 60–125% |
| Panel opacity | 94% | 80–100% |
| Density | Regular | Regular / Compact |
| Language | Auto | Game language / English / Russian / German |

The settings window's own scale changes on slider release so that the control does not move while dragging it. Other panels using Core can preview their scale immediately. Config file: `BepInEx/config/asboldyrev.valheim.modcore.cfg`.

## Optional achievement support

Open Escape → Mod settings → General → Achievements. Enable "Enable achievements with mods" to allow the game's normal achievement checks to count progress despite mods or cheat restrictions. **Off by default. Warning: this can also allow achievements earned using cheats.** It does not enable console commands, grant achievements directly, erase cheat flags or change server permissions. Achievements already unlocked are not revoked when disabling the option. The native achievement screen may still display cheat or modded warnings because the underlying flags are retained.

Core checks for other achievement-enabling plugins, legacy patcher files and foreign Harmony patches on the known achievement gates. If detected, Core does not apply its own override and displays an inactive status. It never disables or reconfigures another mod. A known conflict must be removed and the game restarted before using Core's option. Unknown or differently implemented mods cannot be guaranteed to be detected. If the expected game API is absent, the feature fails closed. The author reported generally successful in-game checks of this update. Compatibility with every external achievement mod and every game version has not been verified. Core remains client-only; server or network-owned actions may have separate restrictions.

### Restore recorded progress (optional)

A separate switch, off by default, restores recorded historical progress while Core's achievement eligibility override is active. Once per loaded character session, copy the greater of the raw and existing general achievement statistics for supported numeric tables. No summation, no invented events, no difficulty-tier backfill, no cheat counters/commands or cheat flag writes, no direct Steam unlock calls. The game evaluates its normal achievement requirements; rejoin after the next normal save if necessary. Only actions actually recorded by the game can be recovered, including boss kills credited to the character. Raw records may contain cheated actions. Restored progress is persisted by normal character saving and switching off cannot undo it; back up the character first. The feature fails closed if the expected ten-bucket/table layout is not supported or another achievement mod is detected. No automatic server installation or permission changes.

## Developer mode

General → Developer → Show UI component gallery. The gallery is disabled by default; samples do not change game settings. It demonstrates button states, icon buttons, filters, switches, sliders, text inputs, live progress bars and content-fitted layout.

## What's new in 0.2.4

- Hide the separate Mod settings entry and modal while the native game settings dialog is active; restore the entry only when returning to the in-world pause menu.
- Retain the loading-screen fix and API/assembly compatibility. Existing compatible Core-based mods do not need rebuilding.
- The author confirmed the native settings visibility fix in game. Automated regression tests cover 4,096 visibility states; compatibility with all game versions and third-party UI mods is not guaranteed.

## What's new in 0.2.3

- Hide the separate Mod settings button and settings modal during native loading screens, connecting, logout, teleportation, respawn and scene changes, even when the previous pause-menu visibility flag is still active.
- Release modal input and avoid restoring stale menu focus during transitions. Recheck availability after the game's update and when clicking the entry.
- No changes to the public API, assembly identity, achievements, configuration or dependencies. Existing compatible Core-based mods do not need rebuilding.
- Automated visibility regression tests and build pass; exact visual timing and compatibility across different game versions still require runtime checks.

## Previous achievement support update (0.2.2)

- Optional achievement eligibility with mods, disabled by default, with an explicit cheat warning.
- Optional recovery of already recorded general achievement progress, disabled by default. Back up your character first.
- Conflict detection for known achievement mods and foreign patches; Core does not change other mods' settings.
- Existing public API, assembly identity, settings and dependencies remain compatible with 0.2.1.
- Author gameplay checks were generally successful; not every achievement or third-party conflict combination has been individually verified.

## Previous component update (0.2.1)

- Expanded shared native UI component API, including balanced panel spacing, compact filters, selected icon buttons, switches, text inputs and live progress bars.
- Optional in-game developer gallery with interactive samples.
- Fixed content-fitted labels, input caret and focus feedback.
- Existing public API and CLR assembly identity remain compatible with the 0.1.2 clients. The framework remains experimental before 1.0.

## For mod developers

Reference `ValheimModCore.dll` and declare a BepInEx dependency with GUID `asboldyrev.valheim.modcore`, minimum version `0.2.1` for the new component API. Add Thunderstore dependency:

```text
asboldyrev-ValheimModCore-0.2.1
```

Register your mod after Core initialization and dispose the registration when your plugin is destroyed. Pass existing BepInEx ConfigEntry values to the settings registry. Example (inside your plugin, with your own configuration entries):

```csharp
var mod = ModCore.RegisterMod("example.myplugin", "Example");
var section = mod.AddSection("Display");
section.AddToggle(showHud, () => "Show HUD");
section.AddSlider(scale, () => "Scale", 60, 150);
section.AddHotkey("hud", key, () => "Toggle HUD",
    () => showHud.Value = !showHud.Value);
var ui = ModCore.UI;
// Use ui.Panel, ui.Text, ui.Button, ui.Metric, ui.ScrollArea, etc.
```

Namespaces: `ValheimModCore` and `ValheimModCore.UI`. Core owns its shared theme; each mod owns and disposes its own windows. Make API calls on the Unity main thread. Do not redistribute a second Core DLL inside dependent mods. The API is experimental and may change before 1.0.

[Source code and developer notes](https://github.com/asboldyrev/ValheimModCore/tree/release/0.2.4) · [Report an issue](https://github.com/asboldyrev/ValheimModCore/issues)

## Known limitations

- The menu button is separate from the vanilla pause button list.
- Hotkey conflict detection covers registered actions, not every vanilla or external mod shortcut. Actions with the same main key are conservatively considered conflicting.
- No HUD drag editor, alternative theme adapters or automatic integration of arbitrary mods.
- Compatibility with every UI overhaul, input device, localization and screen size has not been verified. The author verified the 0.2.1 gallery and existing Navigation and FarmChunkClient interfaces in game; report problems with game and mod versions and relevant BepInEx logs.

## License and credits

MIT. UI components and original procedural art originated in the author's FarmChunkClient project. Fonts already loaded by the game are used at runtime. No game DLLs, external fonts or third-party UI assets are distributed. Development uses AI-assisted code generation.

The 0.1.2 public methods and theme contract remain available. See [component API](https://github.com/asboldyrev/ValheimModCore/blob/release/0.2.4/docs/UI-COMPONENTS.md).

Core 0.2.1 fixes content-fitted labels under force-expanding layouts, improves native TMP input focus, and adds live read-only progress indicators. The developer gallery includes examples at 0%, 73% and 100%, with a slider to test live updates.
