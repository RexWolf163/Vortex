# PlayTime

**Namespace:** `Vortex.Sdk.PlayTime`
**Assembly:** `ru.vortex.sdk.playtime`

## Activation

There is no own toggle in `SdkSettings` and the assembly has no defines: the package always compiles, like `Sdk.Core` (GameCore) it takes the time from. The save slot output requires the SaveLoad package (`USING_VORTEX_SAVE_LOAD_WRAPPER`) — without it the view does not exist, the meta block is still written.

## Purpose

Playthrough time in save metadata: on every save request the `playTime` meta block is written into the summary (`SaveSummary.Meta`), and the view shows it in the save list slot — without loading the save itself.

Capabilities:
- The `playTime` meta block — playthrough time in whole seconds, with a toggle in `SaveSettings`
- The save slot view `SaveSlotPlayTimeView` with a localized template (hours, minutes, seconds)

Out of scope:
- Time tracking — `GameController.PlayTime` (`Sdk.Core`, `GameControllerExtTime`): the package has no counter of its own
- Save and summary storage (Core `SaveSystem`), the save list and slots (`Sdk.UIs.SaveLoad`)
- Total application time (`GameController.AppTime`) — not written into the summary

## Dependencies

### Core
- `Vortex.Core.SaveSystem.Bus` — `SaveController.AddMeta`, `OnSaveRequest`
- `Vortex.Core.SaveSystem.Abstraction` — `SaveSummary.GetMeta` (slot view)
- `Vortex.Core.System.Abstractions` — `IDataStorage` (slot view)
- `Vortex.Core.LocalizationSystem` — `Translate` (slot view template)

### Unity
- `Vortex.Unity.SaveSystem.Presets` (assembly `ru.vortex.unity.settings`) — `[SaveMetaBlock]`
- `Vortex.Unity.UI.UIComponents` — `UIComponent.SetText` (slot view)
- `Vortex.Unity.EditorTools.Attributes` — `[ClassFilter]`, `[AutoLink]`
- `Vortex.Unity.LocalizationSystem` — `[LocalizationKey]`
- `Vortex.Unity.Extensions` — the `SaveSettings` base type (transitively)

### Sdk
- `Vortex.Sdk.Core.GameCore` — `GameController.PlayTime`
- `Vortex.Sdk.UIs.SaveLoad` — `SaveSlotData` (slot view only, under `USING_VORTEX_SAVE_LOAD_WRAPPER`)

### External
- Odin Inspector — `[BoxGroup]`

## Usage

### Save summary meta block

On every save request (`SaveController.OnSaveRequest`) `PlayTimeSaveMeta` writes the `SaveSettings.PlayTimeMetaKey` (`"playTime"`) meta block — `GameController.PlayTime` in whole seconds as a string in the invariant culture. The value is a snapshot of the request moment, even if the save runs later from the queue.

Playthrough time runs only in the `Play` state (a pause, including one from losing focus, stops it) and takes the slot value on load — details in the `Sdk.Core` README. Outside the game (`Off`, `Loading`) `PlayTime` is zero.

```csharp
var seconds = summary.GetMeta(SaveSettings.PlayTimeMetaKey);   // "4521"; null — no block (old save, block disabled)
```

The block toggle is in `SaveSettings` (`Tools → Vortex → Configs → Save Settings`, the "Метаданные сейва" (save metadata) box), declared in the `SaveSettingsExt/SaveSettings.PlayTime.cs` partial (asmref into `ru.vortex.unity.settings`), **`Off` by default**: the block is not written until the toggle is turned on. A disabled block is discarded by the save driver.

### Time in the save slot

Add `SaveSlotPlayTimeView` to the save list slot prefab (`SaveView` of the SaveLoad package) or to the selected save panel:
- `source` — the storage with `SaveSlotData` (filled in by itself, `[AutoLink]`) — the same as `SaveView`'s;
- `playTimeText` — the `UIComponent` for the text;
- `playTimePattern` — the localization key of the template (`[LocalizationKey]`, like `autoSavePattern` / `manualSavePattern` of `SaveView`). Placeholders: `{0}` — whole hours (may exceed 24), `{1}` — minutes 0..59, `{2}` — seconds 0..59. Example key text: `В игре: {0}ч {1}мин {2}сек`; leading zeros come from the placeholder format, e.g. `{0}:{1:00}:{2:00}`.

## Architecture

```
PlayTime/
├── PlayTimeSaveMeta.cs               ← playTime meta block on the save request
├── Views/
│   └── SaveSlotPlayTimeView.cs       ← save time in the slot (under USING_VORTEX_SAVE_LOAD_WRAPPER)
├── SaveSettingsExt/
│   ├── SaveSettings.PlayTime.cs      ← SaveSettings partial: playTime meta block key and toggle
│   └── ru.vortex.unity.settings.asmref
└── ru.vortex.sdk.playtime.asmdef
```

The package has no state of its own: `GameController` tracks the time, the package only carries it into the summary and shows it. So the entry point is a static class without a bus, an interface or a data model. The package is an extension: GameCore and SaveLoad know nothing about it (GameCore cannot reference SaveLoad — SaveLoad itself depends on GameCore).

## Components

| Class | Type | Purpose |
|-------|------|---------|
| `PlayTimeSaveMeta` | `static class` | Subscribed to `SaveController.OnSaveRequest`: `AddMeta(PlayTimeMetaKey, whole seconds of GameController.PlayTime)` |
| `SaveSlotPlayTimeView` | `MonoBehaviour` | Save time from the storage `SaveSlotData`: on `OnEnable` and `OnUpdateLink` reads the meta block, parses seconds, outputs hours, minutes and seconds by the localized template (`playTimePattern.Translate()`); `OnDisable` — empty text |
| `SaveSettings` (partial) | — | `PlayTimeMetaKey = "playTime"`, the `playTimeMeta` toggle field with `[SaveMetaBlock]`, `Off` by default |

## Contract

### Input
- `GameController.PlayTime` at the save request moment
- The `SaveController.OnSaveRequest` event
- The `playTime` meta block toggle in `SaveSettings`
- Slot view: `SaveSlotData` from `IDataStorage`, the `playTime` meta block of its summary

### Output
- The `playTime` meta block in the summary of every new save
- Time text in the save slot

### Guarantees
- The meta block is the value at the save request moment, whole seconds (the fraction is dropped)
- Hours do not roll over into days: 30 hours is `{0}` = 30

### Limitations
- Saves written before the package have no block: their slot shows no time, although the save body has it (`GameTimeData.PlaySeconds`) — the body is not loaded for the list
- The meta block is read from the save file: a value edited in the file is shown as is (a negative one as 0). It does not affect the game — after loading, the time comes from the save body; there is nothing to protect, the hardening boundary is integer parsing and clamping from below

## Edge cases

| Situation | Behavior |
|-----------|----------|
| Saving outside the game (`Off`, `Loading`) | `0` is written |
| Meta block toggle off | The `playTime` block is not written into the summary (the driver discards it) |
| Slot: no `SaveSlotData`, no block (old save) or a non-integer value | Empty text |
| Slot: negative value | Shown as 0 |
| Slot: the template key is missing in localization | `##!key!##` is shown (like `SaveView` name templates) |
| No `USING_VORTEX_SAVE_LOAD_WRAPPER` | `SaveSlotPlayTimeView` does not compile; the meta block is still written |
