# QuestProgress

**Namespace:** `Vortex.Sdk.QuestProgress`
**Assembly:** `ru.vortex.sdk.questprogress`

## Activation

There is no own toggle in `SdkSettings`: the package compiles together with the quests package (the asmdef has `defineConstraints: ["USING_VORTEX_QUESTS"]`, toggle `questsSdk`). The save slot output additionally requires the SaveLoad package (`USING_VORTEX_SAVE_LOAD_WRAPPER`) — without it the view does not exist, the rest works.

## Purpose

Playthrough progress by quests: the percentage of the weight of successfully completed quests out of the total weight of the quests in the settings list. The value is reactive, recalculates by itself, is written as a meta block into the save summary and is shown in the save list slot.

Capabilities:
- List of counted quests with weights — the `QuestProgressSettings` asset
- Progress 0..100 — `QuestProgressController.Progress` (`IntData`, only the controller can change it)
- Recalculation on a new game, load and quest update
- The `progress` meta block in the save summary (`SaveSummary.Meta`) with a toggle in `SaveSettings`
- The settings asset is created by itself on the first request in the editor — only with the progress meta block toggle on
- The save slot view `SaveSlotProgressView`

Out of scope:
- Quest states and quest launch (`Sdk.Quests`)
- Save and summary storage (Core `SaveSystem`), the save list and slots (`Sdk.UIs.SaveLoad`)
- Showing the current progress in the game UI — a consumer reads `Progress` itself

## Dependencies

### Core
- `Vortex.Core.SaveSystem.Bus` — `SaveController.AddMeta`, `OnSaveRequest`
- `Vortex.Core.SaveSystem.Abstraction` — `SaveSummary.GetMeta` (slot view)
- `Vortex.Core.Extensions.ReactiveValues` — `IntData`
- `Vortex.Core.System.Abstractions` — `IDataStorage` (slot view)
- `Vortex.Core.LocalizationSystem` — `Translate` (slot view template)

### Unity
- `Vortex.Unity.SaveSystem.Presets` (assembly `ru.vortex.unity.settings`) — `SaveSettings.IsMetaEnabled`, `[SaveMetaBlock]`
- `Vortex.Unity.DatabaseSystem` — `[DbRecord]`
- `Vortex.Unity.UI.UIComponents` — `UIComponent.SetText` (slot view)
- `Vortex.Unity.EditorTools.Attributes` — `[ClassFilter]`, `[AutoLink]`
- `Vortex.Unity.LocalizationSystem` — `[LocalizationKey]`
- `Vortex.Unity.Extensions` — the `SaveSettings` base type (transitively)

### Sdk
- `Vortex.Sdk.Core.GameCore` — `GameController` (`OnNewGame`, `OnLoadGame`, `Get<QuestModels>`)
- `Vortex.Sdk.Quests` — `QuestController.OnUpdateData`, `QuestModels`, `QuestModel`, `QuestState`
- `Vortex.Sdk.UIs.SaveLoad` — `SaveSlotData` (slot view only, under `USING_VORTEX_SAVE_LOAD_WRAPPER`)

### External
- Odin Inspector — `[HideLabel]`, `[HorizontalGroup]`, `[BoxGroup]`

## Usage

### Settings

The asset is `Resources/QuestProgressSettings.asset` (`QuestProgressSettings`). There is no create menu item: on the first settings request in the editor the controller creates the asset itself in `Assets/Resources`, if the progress meta block toggle in `SaveSettings` is on (`Tools → Vortex → Configs → Save Settings`, the "Метаданные сейва" (save metadata) box). The request happens on the first recalculation — on a new game or load in Play Mode.

The asset holds a "quest + weight" list: the quest is picked from the database (`[DbRecord(typeof(QuestModel))]`), the weight is an integer ≥ 0, 10 by default.

```
percent = weight of successfully completed × 100 / weight of all quests in the list   (integer, rounded down)
```

Successfully completed means the `Reward` (reward awaits) or `Completed` state. `Failed` is not counted. Rounding down gives 100 only when all quests in the list are completed.

### Progress in code

```csharp
var progress = QuestProgressController.Progress.Value;   // 0..100
QuestProgressController.Progress.OnUpdate += OnProgress; // reactive
QuestProgressController.Refresh();                       // recalculate manually (usually not needed)
```

`Progress` is owner-locked: it can be passed into a shared `DataStorage`, it cannot be changed from outside.

### Save summary meta block

On every save request (`SaveController.OnSaveRequest`) the controller writes the `SaveSettings.ProgressMetaKey` (`"progress"`) meta block — the current progress as an integer string in the invariant culture. The value is a snapshot of the request moment, even if the save runs later from the queue.

```csharp
var progress = summary.GetMeta(SaveSettings.ProgressMetaKey);   // "75"; null — no block (old save, block disabled)
```

The block toggle is declared in the `SaveSettingsExt/SaveSettings.QuestProgress.cs` partial (asmref into `ru.vortex.unity.settings`, under `#if USING_VORTEX_QUESTS`), **`Off` by default**: the block is not written and the settings asset is not created until the toggle is turned on in `Save Settings`. A disabled block is discarded by the save driver; a disabled toggle also forbids creating the settings asset.

### Progress in the save slot

Add `SaveSlotProgressView` to the save list slot prefab (`SaveView` of the SaveLoad package) or to the selected save panel:
- `source` — the storage with `SaveSlotData` (filled in by itself, `[AutoLink]`) — the same as `SaveView`'s;
- `progressText` — the `UIComponent` for the text;
- `progressPattern` — the localization key of the output template (`[LocalizationKey]`, like `autoSavePattern` / `manualSavePattern` of `SaveView`), `{0}` is the progress; e.g. a key with the text `{0}%`. The template text lives in the project localization source.

## Architecture

```
QuestProgress/
├── QuestProgressController.cs        ← calculation, subscriptions, meta block, settings asset loading and creation
├── QuestProgressSettings.cs          ← asset: "quest + weight" list
├── Views/
│   └── SaveSlotProgressView.cs       ← save progress in the slot (under USING_VORTEX_SAVE_LOAD_WRAPPER)
├── SaveSettingsExt/
│   ├── SaveSettings.QuestProgress.cs ← SaveSettings partial: progress meta block key and toggle
│   └── ru.vortex.unity.settings.asmref
└── ru.vortex.sdk.questprogress.asmdef
```

The package is a single derived value, so the entry point is a static controller: no separate bus, no interface and no data aggregator (`XData`). Swapping the implementation is not intended. The package is an extension: SaveLoad and Quests know nothing about it.

## Components

| Class | Type | Purpose |
|-------|------|---------|
| `QuestProgressController` | `static class` | `Progress` (`IntData` 0..100, owner-lock), `Refresh()`, `ResourcePath`. Subscribed to `GameController.OnNewGame` / `OnLoadGame` and `QuestController.OnUpdateData` (recalculation), `SaveController.OnSaveRequest` (meta block). Loads the settings on the first request; in the editor (`#if UNITY_EDITOR`) creates the missing asset |
| `QuestProgressSettings` | `ScriptableObject` | `Quests` — an `Entry` array (`Quest` — GUID, `Weight` — int ≥ 0) |
| `SaveSlotProgressView` | `MonoBehaviour` | Save progress from the storage `SaveSlotData`: on `OnEnable` and `OnUpdateLink` reads the meta block, clamps to 0..100, outputs by the localized template (`progressPattern.Translate()`); `OnDisable` — empty text |
| `SaveSettings` (partial) | — | `ProgressMetaKey = "progress"`, the `progressMeta` toggle field with `[SaveMetaBlock]`, `Off` by default |

## Contract

### Input
- The `QuestProgressSettings` asset in `Resources` (`ResourcePath`)
- Quest states of the current game — the `GameController.Get<QuestModels>().Index` index by GUID
- Events: `GameController.OnNewGame`, `OnLoadGame`, `QuestController.OnUpdateData`, `SaveController.OnSaveRequest`
- The `progress` meta block toggle in `SaveSettings`
- Slot view: `SaveSlotData` from `IDataStorage`, the `progress` meta block of its summary

### Output
- `QuestProgressController.Progress` — progress 0..100
- The `progress` meta block in the summary of every new save
- Progress text in the save slot
- In the editor — the created `Assets/Resources/QuestProgressSettings.asset`

### Guarantees
- Recalculation on a new game, load and every `QuestController.OnUpdateData` (quest completion included)
- 100 — only when all quests in the list with non-zero weight are completed
- Only the controller changes `Progress`
- The meta block is the value at the save request moment
- The settings asset is created only in the editor and only with the meta block toggle on
- The missing asset error is logged only in a build and only with the toggle on, once per run

### Limitations
- The value is not stored in the save body: it is derived from quest states
- The "is there an asset" answer is remembered until the next game run: a toggle turned on in the middle of Play Mode creates the asset on the next run
- The meta block is read from the save file: a value edited in the file is shown as is (within 0..100). It does not affect the game — the current game progress is recalculated from quests; there is nothing to protect, the hardening boundary is integer parsing and clamping

## Edge cases

| Situation | Behavior |
|-----------|----------|
| No asset, meta block toggle off | Silent, progress 0 |
| No asset, toggle on, editor | The asset is created on the first request (log "Создан ассет настроек прогресса"), progress over an empty list — 0 |
| No asset, toggle on, build | `LogError`, progress 0 |
| Empty list or total weight 0 | Progress 0 |
| Game not started (no quest index) | Progress 0 |
| A list quest is not in the current game index (removed from the database) or an entry without a quest | The weight counts in the total, never as completed — 100 is unreachable until the list is fixed |
| Quest in `Failed` | Not counted |
| Meta block toggle off | The `progress` block is not written into the summary (the driver discards it) |
| Slot: no `SaveSlotData`, no block (old save) or a non-integer value | Empty text |
| Slot: value outside 0..100 | Clamped to the range |
| Slot: the template key is missing in localization | `##!key!##` is shown (like `SaveView` name templates) |
| No `USING_VORTEX_SAVE_LOAD_WRAPPER` | `SaveSlotProgressView` does not compile; calculation and meta block work |
| No `USING_VORTEX_QUESTS` | The package and the meta block toggle do not compile |
