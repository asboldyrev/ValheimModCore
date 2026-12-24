# Shared UI components — Core 0.2.1

All methods are Unity main-thread APIs in ValheimModCore.UI. Existing Ui methods and IUiTheme remain unchanged. New components are extension methods on Ui, in UiComponents. Colors, art and typography resolve through the current theme; the mod owns state, callbacks, placement and disposal. No gameplay or map-specific types.

| API | Purpose |
| --- | --- |
| UiLayout.StackHeight | Symmetric padding + row heights + gaps, logical units |
| UiLayout.ContentWidth | Bounded content width |
| ui.PanelStack | Window with explicit symmetric vertical layout; opaque by default, pass alpha for HUD |
| ui.FlatRow / ui.FitLabel | Unbordered dark inner row and fitted text |
| ui.StyledButton / ui.ApplyAppearance | Normal, selected gold, inactive filter; disabled is Button.interactable=false |
| ui.IconButton / ui.CopyButton | Fixed icon controls; caller supplies sprite and action |
| ui.Chip | Compact category filter sized by text, inactive is still clickable |
| ui.Switch | Returns SwitchControl with Button, Label, SetState(on, interactable); caller owns value |
| ui.FittedLabel | Content-sized noninteractive label panel; returns size for placement |
| ui.Frame | Decorative perimeter only; does not obscure interior or intercept pointer |
| ui.Slider / ui.TextInput | Shared input controls |

Example:

```csharp
var u = ModCore.UI;
var panel = u.PanelStack(canvas.Root, "Tools");
Ui.Place(panel, Vector2.zero, Vector2.zero, 20, 20, 310,
    UiLayout.StackHeight(2, 34));
bool on = true;
UiComponents.SwitchControl sw = null;
sw = u.Switch(panel, "Visible", () => { on = !on; sw.SetState(on); }, on);
u.StyledButton(panel, "Action", () => { /* application action */ },
    height: 34);
```

Default panel geometry is 12 padding, 6 gap; pass explicit padding/gap or CompactPadding/CompactGap to support compact variants. Do not mix layout-controlled children with manual anchoring unless the child is a leaf. For dynamic content rebuild the relevant container; do not rebuild each frame. FittedLabel has no raycast; caller owns map pointer blocking. Chip width is measured at creation; rebuild when label or count changes. Switch state is synchronized by caller; never mutate configuration merely by drawing. IconButton uses a fixed square; a horizontal layout may opt into flexible width via Ui.Size. TextInput does not globally intercept gameplay keys: host controls modal/input routing.

Developer gallery: Escape → Mod settings → General → Developer → Show UI component gallery. Scroll down to samples. Verify click/hover, selected/disabled states, copy, switch, slider, text input, spacing, scale and localization. Gallery uses current global density fonts but the settings canvas has its independent scale. Sample state is not persisted. No new theme adapter.

Migration order: Core 0.2.0 game test with old clients → Navigation 0.2.3 → FarmChunkClient 0.7.4. Keep current published branches and packages until tests pass. No changes to server. CI tests geometry and compilation, not Unity rendering or actual binary loading.

## 0.2.1 additions

`FittedLabel` keeps its visible rect at the measured size inside force-expanding horizontal/vertical layouts using a neutral layout slot. The returned rect is the visible panel; if a slot was created, dispose its parent slot together with the panel (normally clear/dispose the containing view). For absolute placement use a parent without a controlling layout group. Supply maxWidth appropriate for the container. The gallery demonstrates measured sizes and wrapping.

`TextInput(parent, value, change, placeholder, limit, height)` is an additive overload with localized placeholder supplied by the caller. The original signature is retained. TMP components are initialized while inactive, then activated, with a themed caret and focus border. Host still owns gameplay input routing. Test typing, selection, cursor movement and focus loss in Unity.

`var progress = ui.ProgressBar(parent, .73f, "Taming", "Sample status");` returns a `UiComponents.ProgressControl` with `Root`, `Value`, `SetValue(float)`, `SetTitle(string)` and `SetStatus(string)`. Values are normalized 0..1, clamped (NaN maps to 0; callers should hide the bar or provide an explicit unknown status when data is missing). Percent text is rounded to a whole percent. SetValue changes only the fill and percentage, without rebuilding the view. Title and status are optional, single-line labels. Fill color uses semantic Tone.Accent by default, optionally Tone.Success/Warning/etc. The indicator is read-only and sends no game actions. Only the gallery slider changes the demo value. New consumers should require Core 0.2.1.

Release note: the author confirmed the 0.2.1 gallery and existing Navigation and FarmChunkClient interfaces in game. This does not constitute a compatibility guarantee for all mods or game versions.
