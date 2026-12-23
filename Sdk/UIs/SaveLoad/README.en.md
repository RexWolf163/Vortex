# SaveLoad

**Namespace:** `Vortex.Sdk.UIs.SaveLoad`
**Assembly:** `ru.vortex.sdk.game.uis.saveload`

## Activation

The package is enabled through `SdkSettingsSystem`:

- Toggle: `saveLoadWrapperSdk` in the `SdkSettings` asset inspector
- Define symbol: `USING_VORTEX_SAVE_LOAD_WRAPPER`
- Menu: `Tools → Vortex → Configs → SDK Settings`

When the toggle is off, the define is removed from PlayerSettings and the package does not compile (the asmdef declares `defineConstraints: ["USING_VORTEX_SAVE_LOAD_WRAPPER"]`). Activation canon — `Vortex/Sdk/SdkSettingsSystem/README.en.md`.

## Purpose

A UI wrapper around `SaveController` (Core SaveSystem): views for the save list and a single slot, a save-completed popup, plus Save/Load/Remove button handlers. In addition — a screenshot capture pipeline with multi-layer compositing of cameras and canvases, and the preview and save kind as summary meta blocks (`SaveSummary.Meta`).

Capabilities:
- Save list (`SaveListView`) on a `Pool`; summary reading and preview restore are spread over frames
- List filters by summary metadata: meta block key + regular expression for the value; set in the inspector, from code (`SetFilter`/`ClearFilters`/`Refresh`) or by the `SaveListFilterHandler` handler
- Slot card (`SaveView`) with focus highlighting, `auto_N` / `manual_N` name template, and localized text
- Save/Load/Remove buttons as `MonoBehaviour` handlers on `UIComponent`
- New-save popup (`SaveCompleteView`) — itself an `IDataStorage` with that save's `SaveSlotData`: the same views as for a list slot attach to it
- Multi-layer screen capture (`CameraCaptureHandler`) with src_over blending via `Hidden/AlphaBlit`
- Save preview — the `preview` meta block (`SavePreviewController`): with its toggle in `SaveSettings` on (`Off` by default) captured automatically at the start of every save, JPEG High in base64, at most 960 pixels wide. The old form — preview in the name after `||` — is obsolete and read only for old saves
- Save kind — the `kind` meta block (`SaveKindController`): `auto` / `manual`, the save point passes it to `SaveKindController.Save`. For old saves the kind is taken from the name prefix
- Name prefixes and kind values: `auto`, `manual` (`SavingSystemConstants`)
- Autosaves (`AutoSaveWriter`): writes the game's requested save and removes old autosaves beyond the limit

Out of scope:
- Storage and serialization of saves themselves (Core `SaveController`)
- The `SaveSummary` structure itself (Core `SaveSystem`)
- The UI-button / pool model proper (`Vortex.Unity.UI.UIComponents`, `PoolSystem`)
- When to write an autosave: the moment is chosen by `GameController` (`RequestSave`, `SaveLock` — see the `Sdk/Core` README)

## Dependencies

### Core
- `Vortex.Core.SaveSystem.Bus` — `SaveController` (`Save`, `Load`, `Remove`, `GetIndex`, `TryGetSummary`, `ReleaseSummaries`, `AddMeta`, `OnSaveRequest`, `OnSaveComplete`, `OnSaved`, `OnLoadComplete`, `OnRemove`, `GetNumberLastSave`). Operations go through the `SaveController` queue (see the Core SaveSystem README)
- `Vortex.Core.SettingsSystem` — `Settings.Data()` (`LimitAutoSaves`, `AutoSavesCount`)
- `Vortex.Core.SaveSystem.Abstraction` — `SaveSummary` (`GetMeta`, `SetMeta`)
- `Vortex.Core.System.Abstractions` — `IDataStorage`
- `Vortex.Core.Extensions.ReactiveValues` — `StringData`
- `Vortex.Core.Extensions.DefaultEnums` — `SwitcherState`
- `Vortex.Core.LocalizationSystem` — `Translate`

### Unity
- `Vortex.Unity.UI.UIComponents` — `UIComponent` (`SetAction`, `SetText`, `SetSwitcher`)
- `Vortex.Unity.UI.PoolSystem` — `Pool`
- `Vortex.Unity.UI.Misc` — `DataStorage`
- `Vortex.Unity.UI.TweenerSystem` — `TweenerHub`
- `Vortex.Unity.AppSystem.System.TimeSystem` — `TimeController.Call`/`RemoveCall`
- `Vortex.Unity.TextureProcessingSystem` — `TextureToBase64`, `TryGetTexture`, `DownscaleToWidth`, `TextureEncodingRules`
- `Vortex.Unity.LocalizationSystem` — `[LocalizationKey]`
- `Vortex.Unity.EditorTools.Attributes` — `[ClassFilter]`, `[AutoLink]`

### Sdk
- `Vortex.Sdk.SdkSettingsSystem` — partial `SdkSettings` (activation toggle)
- `Vortex.Sdk.Core.GameCore` — `GameController.OnRequestedSave`

### External
- UniTask — `UniTask`, `UniTask.WaitForEndOfFrame`, `Forget`
- Sirenix Odin Inspector — `[Button]`
- `Hidden/AlphaBlit` shader (Always Included Shaders)

## Usage

### Save list scene

1. On the UI root place `SaveListView` with references to a `Pool` (slot prefab carrying `SaveView`) and a `DataStorage` for the current focus.
2. On the slot prefab: `SaveView` with `[AutoLink]` to an `IDataStorage` source, references to `slotButton` (`UIComponent`), `slotName`, `timestamp`, `RawImage slotImage`, and the localization keys `autoSavePattern` / `manualSavePattern`.
3. `Load`/`Remove` buttons: `LoadGameHandler` / `RemoveSaveGameHandler` pointing at the same `DataStorage`.

### List filters by metadata

A filter is a summary meta block key plus a regular expression for its value. The value is matched against the expression as a whole (`^…$` anchors are added automatically, case-sensitive). The list keeps saves that pass **all** filters; with no filters — all saves.

A missing meta block counts as an empty string — so one expression also covers saves written before metadata existed:

| key | pattern | In the list |
|-----|---------|-------------|
| `gameMode` | `Main\|` | main game and old saves without the marker |
| `gameMode` | `Dlc1` | DLC1 only |
| `gameMode` | `Dlc.*` | any DLC |
| `kind` | `.+` | only saves with a recorded kind |
| `gameMode` | `.*` | everything — the filter cuts nothing |

For `kind`, an empty value on an old save means "kind not recorded", not "manual": `manual|` also lets old autosaves through. An old save's kind is distinguishable only by the name prefix (`SaveKindController.GetKind`), while the filter looks at metadata.

Three ways to set filters:

1. **`SaveListView` inspector** — the `filters` array.
2. **`SaveListFilterHandler`** — a reference to `SaveListView`, a `{key, pattern}` array and the `clearFilters` flag (on by default: first removes the list's filters, including those from its inspector). On enable it sets the filters and rebuilds the list. Enable order relative to the list does not matter: an enabled list is rebuilt, a disabled one builds on enable with the filters already set.
3. **From code:**

```csharp
saveList.ClearFilters();
saveList.SetFilter(GameModeSaveMeta.MetaKey, "Main|");    // previous filters with this key are replaced by one
saveList.SetFilter(SaveKindController.MetaKey, "manual|");
saveList.Refresh();                                        // SetFilter/ClearFilters do not rebuild the list
```

Filters set from code or by the handler change the instance at runtime and do not reach the prefab.

### Save button

```csharp
// Add SaveGameHandler to the GameObject carrying the UIComponent button.
// Save name: manual_N; the summary gets the meta blocks preview (screenshot) and kind = manual.
```

### Custom save point

```csharp
// End of frame is mandatory: the preview is captured synchronously on the save request (SaveController.OnSaveRequest).
// Wait without binding to an object: a coroutine on a disabled GO dies and the wait never completes
await UniTask.WaitForEndOfFrame();

// With a kind — the kind meta block is written
var guid = await SaveKindController.Save(SavingSystemConstants.AutoName, $"{SavingSystemConstants.AutoName}_{day}");

// Bypassing SaveKindController — a save without a kind (preview and other meta blocks are written as usual)
var guid2 = await SaveController.Save("custom");
```

The save is queued in `SaveController` and may run later, but the preview, kind and mode are a snapshot of the request moment: they are written on `OnSaveRequest` and travel with the operation. `null` — the request was rejected (a load is running or pending), cancelled by removal of this save, or failed. The queue does not deduplicate new saves: protection against repeated clicks is kept by the save point itself (like `SaveGameHandler`).

### Autosave

To make an autosave, just ask for it — no save point and no scene setup is needed:

```csharp
GameController.RequestSave();
```

When saving is possible, `AutoSaveWriter` writes a separate `auto_N` save of kind `auto`. After a successful write it removes the oldest autosaves beyond the limit; manual saves are not touched.

The limit is the "Автосейвы" (autosaves) group in `SaveSettings`: "Ограничить число автосейвов" (limit the number of autosaves; on by default, off — unlimited) and "Сколько хранить" (how many to keep; 3 by default).

The limit covers **all** saves of kind `auto`, including those written by a custom save point via `SaveKindController.Save(SavingSystemConstants.AutoName, …)`. If such saves must not be removed, give them another kind.

### Screen capture

```csharp
// Place a CameraCaptureHandler on each camera / canvas,
// set priority (lower = bottom).
// Add Hidden/AlphaBlit to Always Included Shaders.

await UniTask.WaitForEndOfFrame();
var screenshot = CameraCaptureHandler.Capture();
// ... use ...
UnityEngine.Object.Destroy(screenshot);
```

### Preview and kind of an existing save

```csharp
SaveSummary summary = ...;
Texture2D preview = SavePreviewController.GetPreview(summary); // the preview meta block, for old saves — from the name; or null
string kind = SaveKindController.GetKind(summary);             // the kind meta block, for old saves — the name prefix; or null
string pureName = summary.GetSavePureName();                   // strips the preview from old saves
```

Every `GetPreview` call creates a new texture: the caller destroys it. Its pixels cannot be read on the CPU.

The `preview` and `kind` meta blocks are turned on and off by buttons in `SaveSettings` (Unity SaveSystem, "Save metadata" box); by default `preview` is `Off`, `kind` is `On`. The buttons and keys (`SaveSettings.PreviewMetaKey`, `SaveSettings.KindMetaKey`) are declared by the `SaveSettingsExt/SaveSettings.SaveLoad.cs` partial (asmref into `ru.vortex.unity.settings`, under `#if USING_VORTEX_SAVE_LOAD_WRAPPER`). A disabled preview is not captured by `SavePreviewController`; a disabled kind is discarded by the driver.

### New-save popup

On `SaveController.OnSaved` `SaveCompleteView` plays its `TweenerHub`s (Back→Forward) and takes the summary of the written save by its GUID: the name by template (`componentName`) and the time (`componentTimestamp`) — if the fields are set.

The popup itself is an `IDataStorage`: `GetData<SaveSlotData>()` returns that save's data, a save change raises `OnUpdateLink`. So the same views as for a list slot attach to it — with their `source` field pointing at `SaveCompleteView`: e.g. the generated name (`SaveSlotNameView`), progress (`SaveSlotProgressView`), play time (`SaveSlotPlayTimeView`).

- Before the first save after enabling and after disabling there is no data (`GetData` — `null`): the views show empty.
- The previous data is released on a save change and on disabling (`SaveSlotData.Dispose`, the preview is destroyed).

## Architecture

```
SaveLoad/
├── AutoSaveWriter.cs               ← autosaves: writing the requested save, removing old ones beyond the limit
├── SavePreviewController.cs        ← preview meta block: capture on the save request, reading (with fallback from the name)
├── SaveKindController.cs           ← kind meta block: Save(kind, name), GetKind (with fallback from the name)
├── SaveSummaryReader.cs            ← reading the summaries of all saves in portions over frames
├── SaveNameFormatter.cs            ← display name: auto_N / manual_N template with localization
├── SavingSystemConstants.cs        ← AutoName/ManualName prefixes and kinds
├── AlphaBlit.shader                ← Hidden/AlphaBlit (src_over)
├── DefineSettings/
│   ├── SdkSettings.SaveLoad.cs     ← partial chunk of SdkSettings (toggle)
│   └── sdk.settings.system.ext.asmref
├── SaveSettingsExt/
│   ├── SaveSettings.SaveLoad.cs    ← partial SaveSettings: keys and buttons of the preview/kind meta blocks
│   └── ru.vortex.unity.settings.asmref
├── Handlers/
│   ├── CameraCaptureHandler.cs     ← multi-layer screen capture
│   ├── LoadGameHandler.cs          ← load button
│   ├── RemoveSaveGameHandler.cs    ← remove button
│   ├── SaveListFilterHandler.cs    ← save list filters on enable
│   └── SaveGameHandler.cs          ← save button (manual)
├── Models/
│   └── SaveSlotData.cs             ← SaveSummary wrapper + lazy Texture2D, IDisposable
├── Views/
│   ├── SaveCompleteView.cs         ← new-save popup + IDataStorage of its data
│   ├── SaveListView.cs             ← save list on Pool + metadata filters
│   └── SaveView.cs                 ← single slot card
└── ru.vortex.sdk.game.uis.saveload.asmdef
```

## Components

| Class | Kind | Purpose |
|-------|------|---------|
| `SavePreviewController` | `static class` | Meta block `MetaKey = "preview"`. Subscribed to `SaveController.OnSaveRequest`: the meta block disabled — exit; otherwise `CameraCaptureHandler.Capture()` → `EncodePreview` (a capture wider than 960 pixels is downscaled to that width keeping the aspect ratio; JPEG High, base64) → `SaveController.AddMeta`, the texture is destroyed. `GetPreview(SaveSummary)` — from metadata, otherwise from the name after `\|\|`; a broken preview — `LogError` with the reason and `null`. `GetSavePureName(this SaveSummary)`. `GetSaveNameWithPreview(Texture2D, string)` — `[Obsolete]`, the old form |
| `SaveKindController` | `static class` | Meta block `MetaKey = "kind"`. `Save(kind, name, guid?)` holds the kind only during the synchronous request queuing and writes it on `OnSaveRequest` — the kind travels with the request through the queue; `GetKind(SaveSummary)` — from metadata, otherwise from the name prefix (`auto`/`manual`), otherwise `null` |
| `AutoSaveWriter` | `static class` | Subscribed to `GameController.OnRequestedSave`: `SaveKindController.Save(AutoName, "auto_N")`. On `SaveController.OnSaved` of an autosave removes the oldest ones by date beyond `AutoSavesCount` if `LimitAutoSaves` is on; reads the summaries for this via `SaveSummaryReader` |
| `SaveSummaryReader` | `internal static class` | `ReadAll(token)`: the summaries of all readable saves, about 4 ms of reading per frame. If that share is enough, completes at once. A save removed during the reading is not in the result |
| `SaveNameFormatter` | `static class` | `GetDisplayName(this SaveSummary, autoKey, manualKey)`: the kind in the name recognized as a whole (`auto`/`manual`) — a localized template with the index (and the tail after ": "), otherwise the pure name as-is |
| `SavingSystemConstants` | `static class` | Name prefix and kind value constants: `AutoName = "auto"`, `ManualName = "manual"` |
| `SaveSlotData` | `class : IDisposable` | `SaveSummary` wrapper for `IDataStorage`. `Guid`, `Summary`, lazy `Preview` (Texture2D); `Dispose` destroys the texture |
| `CameraCaptureHandler` | `MonoBehaviour` | A single capture layer (Camera or Canvas). Self-registry `Handlers`, `priority` (0–10), `Render(RT)`, static `Capture()` |
| `SaveGameHandler` | `MonoBehaviour` | Binds a `UIComponent` button to `Save()`. A repeated click while its own save is not finished is ignored. Awaits the end of frame (`UniTask.WaitForEndOfFrame()`, not bound to an object — for the preview capture), calls `SaveKindController.Save(ManualName, "manual_N")` |
| `LoadGameHandler` | `MonoBehaviour` | Reads `SaveSlotData` from `IDataStorage`, calls `SaveController.Load(guid)` |
| `RemoveSaveGameHandler` | `MonoBehaviour` | Subscribes to `IDataStorage.OnUpdateLink`, calls `SaveController.Remove(guid)`. Public `RemoveSave()` (entry from a UnityEvent) without data — `LogError` and exit |
| `SaveListView` | `MonoBehaviour` | Reads the summaries in portions (`SaveSummaryReader`), then fills `Pool`, one per frame, with slots ordered by descending `UnixTimestamp`, skipping saves that fail the `filters` (meta block + regular expression, AND). Holds `StringData _focused` and pushes the current `SaveSlotData` into a `DataStorage`. Re-fills on `OnSaveComplete`/`OnLoadComplete`/`OnRemove`, keeping the focus. Public `SetFilter(key, pattern)`, `ClearFilters()`, `Refresh()`. On disabling tears the list down and releases the summaries (`ReleaseSummaries`) via `TimeController.Call` |
| `SaveListFilterHandler` | `MonoBehaviour` | On `OnEnable` sets the `{key, pattern}` filters on the linked `SaveListView` (after `ClearFilters` if `clearFilters` is checked) and calls `Refresh()` |
| `SaveView` | `MonoBehaviour` | Slot card. Subscribes to `_focused.OnUpdateData`, toggles `SwitcherState.On/Off` (there may be no focus). Name — `SaveNameFormatter.GetDisplayName` |
| `SaveCompleteView` | `MonoBehaviour`, `IDataStorage` | Popup driven by `SaveController.OnSaved`. Plays a `TweenerHub` array (Back→Forward), shows the written save's name (`SaveNameFormatter.GetDisplayName`) and `Date`. A storage of that save's `SaveSlotData` (`GetData`, `OnUpdateLink`) for slot views; releases the previous data on a change and on disabling |
| `SdkSettings` (partial) | — | Field `saveLoadWrapperSdk` with `[ToggleButton]` and `[DefineSymbol("USING_VORTEX_SAVE_LOAD_WRAPPER")]` |

## Contract

### Input
- Capture layer: `CameraCaptureHandler` with assigned `camera` or `canvas` and `priority`
- Save/Load/Remove UI buttons: `UIComponent` via `SetAction`
- Save list: keys — `SaveController.GetIndex(true)`, summaries — `SaveController.TryGetSummary(guid, out summary)` one by one
- Selected slot is passed between Views and handlers via `IDataStorage` (`DataStorage` MonoBehaviour) carrying a `SaveSlotData`

### Output
- Save: `SaveKindController.Save(kind, name)` → `SaveController.Save(name)`; the summary gets the `preview` and `kind` meta blocks via `SaveController.AddMeta`
- Load/Remove: `SaveController.Load(guid)` / `SaveController.Remove(guid)`
- Slot preview: `RawImage.texture = SaveSlotData.Preview`
- Popup: the written save's `SaveSlotData` via `IDataStorage` (`SaveCompleteView`)

### Guarantees
- `SaveListView` filters the index before sorting and orders it by descending `UnixTimestamp`
- The `SaveListView` focus is the user's choice; load and removal rely on it:
  - on enable — the freshest save that passed the filters;
  - `Refresh()` (filters changed) — the previous one if it passed the filters, otherwise the freshest;
  - save, load, removal (including background ones, e.g. an autosave) — the previous one; if it left the list — no focus rather than the freshest: an open confirmation will not remove another save
- The focused slot is published to the `DataStorage` as soon as the summaries are read, before the items appear. While the summaries are being read there is no focus; when they are already in memory or few, the reading fits into the same frame
- A rebuild during the summary reading does not lose the previous focus
- A rebuild that arrives while the list is being built cancels the previous build; the cancelled build does not touch the state
- Disabling and enabling `SaveListView` in the same frame rebuilds the list
- `SaveListView.Refresh()` does nothing on a disabled view — the list builds on enable
- A filter expression is compiled once and rebuilt only when its text changes
- `SaveSlotData.Preview` is created lazily, `Dispose` destroys the `Texture2D`
- A disabled `SaveListView` unsubscribes from events, cancels the build, clears the pool and slots, releases the summaries (`SaveController.ReleaseSummaries`)
- `CameraCaptureHandler.Capture()` sorts active handlers by `priority` (lower = bottom), composites via src_over
- `CameraCaptureHandler` restores the Overlay canvas mode, camera `targetTexture` and `RenderTexture.active`, and releases temporary RTs and the camera even when rendering fails
- `SaveGameHandler` awaits the end of frame before saving — the preview capture on `OnSaveRequest` runs in a consistent render pipeline when called from EventSystem
- The save kind never leaks into another request: `SaveKindController.Save` holds it only during the synchronous queuing
- The preview, kind and mode are a snapshot of the request moment, even if the save runs later from the queue
- Old saves (preview and kind in the name) are read via the `GetPreview` / `GetKind` fallback
- `RemoveSaveGameHandler` re-initializes on `IDataStorage.OnUpdateLink`
- `SaveCompleteView` releases the previous save's `SaveSlotData` on a save change and on disabling
- Old autosaves are removed only after a new one is written successfully; the one just written is never removed, even if the clock was moved back

### Limitations
- The `Hidden/AlphaBlit` shader must be in Always Included Shaders (Project Settings → Graphics)
- One `CameraCaptureHandler` carries exactly one entity: either `camera` or `canvas`. If both are null — `LogWarning`
- A `Canvas.ScreenSpaceCamera` without a `worldCamera` — `LogWarning`, the layer is skipped
- A save name must not contain the `||` substring: `GetSavePureName` and the `GetPreview` fallback split the name by it
- A save point must wait for the end of the frame before `Save`: the preview is captured synchronously on `OnSaveRequest`
- The texture returned by `Capture()` must be destroyed by the caller (`Destroy`)

## Edge cases

| Situation | Behavior |
|-----------|----------|
| Empty save index | `SaveListView` clears the pool, focus is not set |
| No save passes the filters | Same as an empty index |
| A save's summary is unreadable | The save is not in the list, the driver logs the reason |
| A save is removed while the summaries are being read | It does not get into the list |
| Invalid regular expression in a filter | Error logged (key and expression text), the filter passes no saves |
| Several filters with the same key (in the inspector) | All apply (AND); `SetFilter` for that key leaves one |
| `SaveListFilterHandler` without a `SaveListView` reference | Error logged, filters are not set |
| New save (preview in metadata) | `GetPreview` reads the `preview` meta block, the name is clean |
| Old save: `Name` with `||` | `GetPreview` takes the base64 after `||`, `GetSavePureName` strips it |
| Neither a meta block nor `||` in the name | `GetPreview` returns `null`, `GetSavePureName` returns the name as-is |
| Saving with no active `CameraCaptureHandler` | The save is written without the `preview` meta block |
| Saving bypassing `SaveKindController` | No `kind` meta block; `GetKind` tries the name prefix |
| `GetKind` for a save with an arbitrary name and no meta block | `null` |
| Slot name does not match `auto_N` / `manual_N` (the kind is compared as a whole: `autosave_3` is not an autosave) | The pure name is shown without localization |
| `IDataStorage` without a `SaveSlotData` | `LoadGameHandler` and `RemoveSaveGameHandler.RemoveSave` write `LogError` and exit; the `RemoveSaveGameHandler` button is unbound |
| The focused save is removed (including in the background) | After the rebuild there is no focus; Load/Remove without a selection — `LogError` |
| Saving while a load is running or pending | `SaveController.Save` returns `null`; `SaveGameHandler` writes `LogError` |
| Repeated "Save" click while its own save is queued | Ignored |
| The autosave was not written (a failure or a queued load) | Error in the log, old autosaves stay, no retry |
| The autosave limit was lowered | The excess is removed after the next autosave |
| A new autosave is written while old ones are being removed | The previous summary reading is cancelled, the removal starts over |
| The `kind` meta block is disabled in `SaveSettings` | Autosaves are recognized by the `auto` name prefix, the limit applies |
| Preview disabled in `SaveSettings` | No capture, the save has no `preview` meta block |
| Broken preview (not base64 or not PNG/JPG) | `LogError` with the save's name, date and the reason; `GetPreview` returns `null` |
| `Capture()` with no active handlers | `LogWarning`, returns `null` |
| Screen size changes between frames | `CameraCaptureHandler.Render` recreates the `RenderTexture` |
| `Canvas.ScreenSpaceOverlay` | Captured via a temporary orthographic camera with `cullingMask = 1 << layer`; mode/`worldCamera`/`planeDistance` are restored |
| `SaveCompleteView` before the first save after enabling, or disabled | `GetData` is `null`, the views on it show empty |
| Disabling `SaveListView` | Tearing the list down and releasing the summaries are scheduled via `TimeController.Call` rather than run in `OnDisable`; enabling in the same frame drops the deferred call and rebuilds the list |
| Exception while rendering a capture layer | The canvas, cameras and `RenderTexture.active` are restored, temporary resources are released, the exception goes to the caller |
