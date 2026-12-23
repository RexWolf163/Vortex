# SaveSystem (Unity)

**Namespace:** `Vortex.Unity.SaveSystem.Drivers.PlayerPrefsDriver`, `Vortex.Unity.SaveSystem.Drivers.FileSystemDriver`, `Vortex.Unity.SaveSystem.Drivers.SlotFileDriver`, `Vortex.Unity.SaveSystem.Drivers.GlobalPrefsDriver`, `Vortex.Unity.SaveSystem.Drivers.GlobalFileDriver`, `Vortex.Unity.SaveSystem.Presets`, `Vortex.Unity.SaveSystem.View`, `Vortex.Unity.SaveSystem.Editor`
**Assembly:** `ru.vortex.unity.save`
**Platform:** Unity 2021.3+

---

## Purpose

Unity layer of the save system. Provides pluggable storage drivers for slots (XML serialization and compression) and for the global storage, the shared `SaveSettings` asset, a UI component for progress display and a global storage window. Active drivers are selected via `DriverConfig` (codegen-whitelist) — each bus has its own row.

Capabilities:

- `PlayerPrefsDriver/SaveSystemDriver` — `PlayerPrefs`-backed slot driver
- `FileSystemDriver/FileSystemDriver` — filesystem-backed slot driver (`FileBus.GetAppPath()/{savesFolder}/`, `Saves` by default); a save is two files, summaries are read at startup
- `SlotFileDriver/SlotFileDriver` — slot driver in the same folder; a save is one file, summaries are read on request. Reads `FileSystemDriver` saves as well
- `GlobalPrefsDriver`, `GlobalFileDriver` — global storage drivers (`GlobalSaveController`)
- `SavePreset` — XML-serializable wrapper for `SaveFolder[]` (shared by the slot drivers)
- `SaveSettings` — shared settings asset: saves folder, backup count, global storage folder, the list of outdated-save correction blocks and the summary meta block toggles
- `UISaveLoadComponent` — MonoBehaviour for save/load progress display
- `Tools/Vortex/SaveData/Global Index` window — index of global storage modules; in Play Mode — current values with live editing and reset
- Each slot driver maintains its own save index and summaries (`SaveSummary`) in its own format; all slot drivers support summary meta blocks (`BeginSummary`/`AddMeta`)

Out of scope:

- `SaveController`, `GlobalSaveController`, `ISaveable`, `IGlobalData`, data models — Core
- Data collection/distribution logic, global storage codec and backups — Core
- Encryption (beyond compression) — application level

---

## Dependencies

| Dependency | Purpose |
|------------|---------|
| `Vortex.Core.SaveSystem` | `SaveController`, `IDriver`, `SaveData`, `SaveFolder`, `SaveSummary`, `SaveProcessData` |
| `Vortex.Core.System` | `Singleton<T>`, `SystemController`, `DriversGenericList.WhiteList` |
| `Vortex.Core.Extensions` | `DictionaryExt.AddNew()`, `StringExtensions.Compress/Decompress`, `IsNullOrWhitespace()` |
| `Vortex.Core.LocalizationSystem` | `StringExt.Translate()` (in `UISaveLoadComponent`) |
| `Vortex.Unity.LocalizationSystem` | `[LocalizationKey]` attribute |
| `Vortex.Unity.UI.UIComponents` | `UIComponent` (in `UISaveLoadComponent`) |
| `Vortex.Unity.FileSystem` | `FileBus.GetAppPath()`, `FileBus.CreateFolders()` (in the file drivers) |
| `Vortex.Core.SettingsSystem` | `Settings.Data()` — folders and backup count from `SaveSettings` |
| `Vortex.Core.LoaderSystem` | `Loader.Register` — the global driver puts the controller into the loading queue |
| `Vortex.Unity.AppSystem` | `TimeController.Call` — end-of-frame global storage write; `TimeController.Accumulate` — releasing summaries in `SlotFileDriver` |
| `Vortex.Unity.SettingsSystem` | `SettingsPreset` — base of `SaveSettings` (asmref into `ru.vortex.unity.settings`) |
| `Vortex.Unity.DriverManagerSystem` | `DriverConfig` asset, `DriversGenericList.cs` codegen |

---

## Usage

### Progress display

1. Add `UISaveLoadComponent` to a UI element
2. Assign `title` and `progress` (`UIComponent`)
3. Set localization keys: `loadingText`, `savingText`, `progressTextPattern`
4. `progressTextPattern` format: `"{0}/{1} — {2} ({3}%)"` — global progress, module name, module percent

### Working with saves

```csharp
// All saves
var saves = SaveController.GetIndex();

// Save
SaveController.Save("Slot 1");

// Load
SaveController.Load(selectedGuid);

// Remove
SaveController.Remove(selectedGuid);
```

### Switching drivers

1. Open the `DriverConfig` asset in the Inspector (located in `Resources/`).
2. Find the row for the `SaveController` system.
3. Pick `DriverType` — `PlayerPrefsDriver/SaveSystemDriver`, `FileSystemDriver/FileSystemDriver` or `SlotFileDriver/SlotFileDriver`.
4. Click "Save Config" — `DriversGenericList.cs` will be regenerated.
5. Restart Play or reload the editor domain.

Switching from `FileSystemDriver` to `SlotFileDriver` needs no save migration. Switching back is lossy: the old driver does not show saves written or overwritten by `SlotFileDriver`, as they have no `.summary` file.

---

## Active driver selection

All slot drivers register automatically via `[RuntimeInitializeOnLoadMethod]`, but `SystemController.SetDriver` validates the candidate against the codegen whitelist `DriversGenericList.WhiteList`, populated from the `DriverConfig` asset. Only the driver explicitly listed in the whitelist for the `SaveController` system is accepted; the others call `Dispose()`.

```
DriverConfig (ScriptableObject in Resources/)
    ↓ codegen
DriversGenericList.cs   (WhiteList: SystemType → DriverType)
    ↓ loaded via reflection on first SetDriver
SystemController.SetDriver(driver) → accepts only whitelisted candidate
```

To switch drivers: open the `DriverConfig` asset, pick the desired `DriverType` for `SaveController`, click "Save Config" — `DriversGenericList.cs` will be regenerated.

The global storage has its own row — `GlobalSaveController`: `GlobalFileDriver/GlobalFileDriver` or `GlobalPrefsDriver/GlobalPrefsDriver`. Without it the storage does not load and commits are rejected with an error.

---

## Architecture

### Overall structure

```
Vortex/Unity/SaveSystem/
├── Drivers/
│   ├── PlayerPrefsDriver/
│   │   ├── SaveSystemDriver.cs                — partial: IDriver + fields
│   │   ├── SaveSystemDriverExtRun.cs          — [RuntimeInitializeOnLoadMethod]
│   │   └── Editor/SaveSystemDriverExtEditor.cs — [InitializeOnLoadMethod]
│   ├── FileSystemDriver/
│   │   ├── FileSystemDriver.cs                — skeleton, fields
│   │   ├── FileSystemDriver.Run.cs            — bootstrap, Init
│   │   ├── FileSystemDriver.Save.cs           — Save + BuildSavePreset
│   │   ├── FileSystemDriver.Load.cs           — Load, Remove
│   │   ├── FileSystemDriver.Index.cs          — GetIndex, GetNumberLastSave, ScanIndex
│   │   ├── FileSystemDriver.Paths.cs          — paths and file names (folder from SaveSettings)
│   │   ├── FileSystemDriver.Serialization.cs  — XML serialize/deserialize, Compress
│   │   └── Editor/FileSystemDriverExtEditor.cs — [InitializeOnLoadMethod]
│   ├── SlotFileDriver/
│   │   ├── SlotFileDriver.cs                  — skeleton, fields, bootstrap, Init, meta blocks
│   │   ├── SlotFileDriver.Index.cs            — keys and summaries, paths, counter
│   │   ├── SlotFileDriver.Slot.cs             — Save, Load, Remove, atomic write
│   │   ├── SlotFileDriver.Format.cs           — slot file format, reading the summary and the body
│   │   └── Editor/SlotFileDriverExtEditor.cs  — [InitializeOnLoadMethod]
│   ├── GlobalPrefsDriver/GlobalPrefsDriver.cs — global storage in PlayerPrefs
│   └── GlobalFileDriver/GlobalFileDriver.cs   — global storage in a file
├── Settings/                                  — asmref → ru.vortex.unity.settings
│   ├── SaveSettings.cs                        — shared settings asset (partial)
│   ├── SaveMetaBlockAttribute.cs              — meta block toggle field marker
│   └── SaveSettingsMenu.cs                    — Tools/Vortex/Configs/Save Settings
├── Debug/                                     — asmref → ru.vortex.unity.debug
│   └── DebugSettingsExtGlobalSave.cs          — global storage fail-fast toggle
├── Editor/
│   ├── GlobalDataIndexWindow.cs               — Tools/Vortex/SaveData/Global Index
│   └── SaveSettingsMetaBlockProcessor.cs      — On/Off button on meta block toggles
├── Presets/SavePreset.cs                      — shared slot XML container
└── View/UISaveLoadComponent.cs                — progress UI
```

### Driver: PlayerPrefs

Stores saves as `PlayerPrefs` keys. Suitable for small saves and platforms with limited file access.

```
SaveSystemDriver : Singleton<SaveSystemDriver>, IDriver  (partial)
  ├── Saves: Dictionary<string, SaveSummary>     ← in-memory index
  ├── _saveDataIndex → SaveController.SaveDataIndex
  │
  ├── Init()
  │    ├── PlayerPrefs.GetString("SavesData") → "guid1;guid2;..."
  │    └── For each GUID → GetSaveSummary() → Saves
  │
  ├── BeginSummary() → new cycle summary (_summary) with empty Meta
  ├── AddMeta(key, metadata) → _summary.Meta, if the block is enabled in SaveSettings
  │
  ├── Save(name, guid) → bool; false — the write failed
  │    ├── _saveDataIndex → SavePreset (XML) → Compress(guid) → PlayerPrefs "Save-{guid}"
  │    ├── _summary + { Name, date, Version = Application.version } → XML → PlayerPrefs "SaveSummary-{guid}"
  │    └── Update "SavesData"; on new GUID — increment "SavesCount"
  │
  ├── Load(guid)
  │    ├── PlayerPrefs "Save-{guid}" → Decompress(guid) → XML → SavePreset
  │    └── SaveFolder → _saveDataIndex
  │
  ├── Remove(guid)
  │    ├── Saves.Remove(guid)
  │    ├── PlayerPrefs.DeleteKey "Save-{guid}", "SaveSummary-{guid}"
  │    └── Update "SavesData"
  │
  ├── [RuntimeInitializeOnLoadMethod] Run()
  └── [InitializeOnLoadMethod] EditorRegister()
```

#### PlayerPrefs storage format

| Key | Content |
|-----|---------|
| `SavesData` | `"guid1;guid2;guid3"` — all GUIDs joined by `;` |
| `SavesCount` | `int` — increment counter of the last save |
| `Save-{guid}` | Compressed XML string (`SavePreset`), compression key = GUID |
| `SaveSummary-{guid}` | XML string (`SaveSummary`) — name, date, `Application.version` captured at save time and meta blocks (`<Meta>`) |

### Driver: FileSystem

Stores saves as files on disk. Root path — `FileBus.GetAppPath()/{savesFolder}/` (`SaveSettings`, `Saves` by default; empty — root). Suitable for large saves and read/write operations without `PlayerPrefs` constraints.

```
FileSystemDriver : Singleton<FileSystemDriver>, IDriver  (partial)
  ├── Saves: Dictionary<string, SaveSummary>     ← in-memory index
  ├── _saveDataIndex → SaveController.SaveDataIndex
  │
  ├── Init()
  │    └── ScanIndex() → reads all *.summary in Saves/
  │
  ├── BeginSummary() → new cycle summary (_summary) with empty Meta
  ├── AddMeta(key, metadata) → _summary.Meta, if the block is enabled in SaveSettings
  │
  ├── Save(name, guid) → bool; false — the write failed
  │    ├── _saveDataIndex → SavePreset (XML) → Compress(guid) → {guid}.save
  │    ├── _summary + { Name, date, Version = Application.version } → XML → {guid}.summary
  │    └── On new GUID — _increment = GetNumberLastSave() + 1 → write to .in file
  │
  ├── Load(guid)
  │    ├── File.ReadAllText({guid}.save) → Decompress(guid) → XML → SavePreset
  │    └── SaveFolder → _saveDataIndex
  │
  ├── Remove(guid)
  │    ├── File.Delete({guid}.save), File.Delete({guid}.summary)
  │    └── Saves.Remove(guid)
  │
  ├── [RuntimeInitializeOnLoadMethod] Run()
  └── [InitializeOnLoadMethod] EditorRegister()
```

#### FileSystem storage format

Paths are given for the default `Saves` folder.

| File | Content |
|------|---------|
| `Saves/{guid}.save` | Compressed XML string (`SavePreset`), compression key = GUID |
| `Saves/{guid}.summary` | XML string (`SaveSummary`) — name, date, `Application.version` captured at save time and meta blocks (`<Meta>`) |
| `Saves/.in` | `int` — increment counter of the last save |

### Driver: SlotFile

Stores a save as one file in the same folder as `FileSystemDriver`. The summary and the body are read separately: startup does not depend on save size, and previews take no memory until requested. Suitable when there are many saves or the summaries are heavy.

```
SlotFileDriver : Singleton<SlotFileDriver>, IDriver  (partial)
  ├── Keys: HashSet<string>                      ← keys of all saves
  ├── Summaries: Dictionary<string, SaveSummary> ← summaries that were read
  ├── _saveDataIndex → SaveController.SaveDataIndex
  │
  ├── Init()
  │    └── ScanKeys() → keys from *.save names, contents are not read; *.save.tmp are deleted
  │
  ├── GetIndex(keysOnly)      → keys; without the flag — reads the missing summaries
  ├── TryGetSummary(guid)     → from memory or from the file up to the <!--BODY--> line
  ├── ReleaseSummaries()      → TimeController.Accumulate: clears Summaries in the nearest LateUpdate
  │
  ├── BeginSummary() → new cycle summary (_summary) with the slotFormat meta block
  ├── AddMeta(key, metadata) → _summary.Meta, if the block is enabled in SaveSettings
  │
  ├── Save(name, guid) → bool; false — the write failed
  │    ├── summary + <!--BODY--> + compressed body → {guid}.save.tmp → replaces {guid}.save
  │    ├── the old-format {guid}.summary is deleted
  │    └── On new GUID — the counter in .in
  │
  ├── Load(guid) → bool; false — the save was not read
  │    └── version from the summary, body → Decompress(guid) → reactors → XML → _saveDataIndex
  │
  ├── Remove(guid) → deletes the files; a file that fails to delete — exception, the key stays
  │
  ├── [RuntimeInitializeOnLoadMethod] Run()
  └── [InitializeOnLoadMethod] EditorRegister()
```

#### SlotFile storage format

| File | Content |
|------|---------|
| `Saves/{guid}.save` | The summary, a `<!--BODY-->` line, a compressed XML string (`SavePreset`), compression key = GUID |
| `Saves/{guid}.save.tmp` | Temporary file of the atomic write |
| `Saves/.in` | `int` — increment counter, shared with `FileSystemDriver` |

```
<?xml version="1.0" encoding="utf-16"?>
<SaveSummary …>
  <Name>Slot 1</Name>
  …
  <Meta>
    <Entry Key="slotFormat">1</Entry>
  </Meta>
</SaveSummary>
<!--BODY-->
UEsDBBQAAAAI…
```

- The summary can be edited by hand: the file stores no block lengths. `<!--BODY-->` must stay on a line of its own.
- `slotFormat` is a service meta block with the format number, written by the driver. If the block is missing or the number is newer than known, the summary counts as unreadable.
- A slot file starts with `<`, an old-format body never does: this is how the driver tells them apart.
- An old-format pair (`.save` with the body and `.summary`) is always readable and becomes one file only when overwritten.
- An interrupted write does not damage the previous save: it is replaced only once the new file is fully written.

### SavePreset (shared)

```
SavePreset [XmlRoot]
  └── Data: List<SaveFolder>                    ← XML-serializable container
```

Used by all slot drivers to serialize `SaveFolder[]`.

### UISaveLoadComponent

```
UISaveLoadComponent : MonoBehaviour
  ├── title: UIComponent                        ← "Loading" / "Saving"
  ├── progress: UIComponent                     ← formatted progress
  ├── loadingText, savingText: string           ← [LocalizationKey]
  ├── progressTextPattern: string               ← [LocalizationKey], pattern for string.Format
  └── Run() → Coroutine: updates text every frame
```

### SaveSettings (shared asset)

`SaveSettings` — a `SettingsPreset` in `Resources/Settings`, shared by slots and the global storage; menu `Tools/Vortex/Configs/Save Settings`. The file compiles into the `ru.vortex.unity.settings` assembly (asmref in `Settings/`); values are copied into `SettingsModel`, from where drivers and the Core controller read them.

| Field | `SettingsModel` property | Read by | Default |
|-------|--------------------------|---------|---------|
| `savesFolder` | `SavesFolder` | `FileSystemDriver`, `SlotFileDriver` | `Saves` |
| `globalSaveBackups` | `GlobalSaveBackups` | `GlobalSaveController` | `0` — no copies |
| `globalSaveFolder` | `GlobalSaveFolder` | `GlobalFileDriver` | `Global` |
| `reactors` | — (read from the preset) | slot drivers | empty |
| `[SaveMetaBlock]` fields | — (read from the preset) | slot drivers (`AddMeta`) | set by the owner package: `On` (mode, kind) or `Off` (preview, progress, play time) |
| `limitAutoSaves` | `LimitAutoSaves` | the SaveLoad package (`AutoSaveWriter`) | on; declared by `Sdk/Core` |
| `autoSavesCount` | `AutoSavesCount` | the SaveLoad package (`AutoSaveWriter`) | `3`; declared by `Sdk/Core` |

`reactors` — outdated-save correction blocks (`SaveReactor`, `[SerializeReference]`). The list is not copied into `SettingsModel`: the model extension compiles into the settings assembly, which knows nothing about SaveSystem — a reference would create an assembly cycle. Drivers take the list from the preset itself via `SaveSettings.GetReactors()` (lazy load from `Resources/Settings`; no asset — an empty list). The mechanism is described in the Core SaveSystem README.

Summary meta block toggles — the "Метаданные сейва" (save metadata) box: one On/Off button per known meta block. The buttons are declared not by SaveSystem but by the package that owns the meta block, in its own `SaveSettings` partial (see below). In `AddMeta` the driver asks `SaveSettings.IsMetaEnabled(key)` and does not write a disabled block. A key with no button, or no asset, means the block is enabled, so a new meta block works without a toggle; without an asset the blocks whose toggle defaults to `Off` are enabled too. Disabling affects new saves; already written summaries are not changed. Like `reactors`, values are read from the preset, not from `SettingsModel`. Meta blocks are described in the Core SaveSystem README.

#### Meta block toggle

A package that writes a meta block adds a folder with an asmref into `ru.vortex.unity.settings` and a `SaveSettings` partial in it. The key is declared there as a constant — the package code refers to it (the package assembly needs a reference to `ru.vortex.unity.settings`), so the key is defined in one place.

```csharp
namespace Vortex.Unity.SaveSystem.Presets
{
    public partial class SaveSettings
    {
        public const string PreviewMetaKey = "preview";

        [BoxGroup(MetaGroup, order: MetaGroupOrder)]
        [SerializeField, SaveMetaBlock(PreviewMetaKey)]
        [Tooltip("Preview — a screenshot taken at the start of the save.")]
        private bool previewMeta;   // Off by default: the block is enabled in the asset
    }
}
```

- The field is a `bool`; the owner package picks the default: `true` — the block is written as soon as the package is connected, `false` — not until it is enabled in the asset. Currently `Off` by default — preview (`preview`), progress (`progress`), play time (`playTime`); `On` — game mode (`gameMode`), save kind (`kind`). The default applies until the field is saved in the asset; a saved value does not change when the default in code changes. `MetaGroup` and `MetaGroupOrder` are constants of the main file that put the button into the save metadata box.
- `[ToggleButton]` is not put on the field: the settings assembly cannot see EditorTools (a cycle via CoreAssetsSystem). The button is added by `SaveSettingsMetaBlockProcessor` (an Odin processor in the editor part of `ru.vortex.unity.save`) to every `[SaveMetaBlock]` field.
- A package with a define constraint wraps the file in the same `#if`: no package — no button.
- Fields are collected by reflection once, on the first `IsMetaEnabled`. A duplicate key or `[SaveMetaBlock]` on a non-bool field — `LogError`, the field is skipped.
- If a meta block is expensive to prepare (a screenshot), the writing side checks `IsMetaEnabled` itself and does not prepare a disabled block.

Folders are relative to `FileBus.GetAppPath()`; empty — root. The path is joined with `Path.Combine`: an absolute path in the field replaces the root. File drivers read the folder when connected — a change during play applies from the next launch.

### Global storage drivers

Implement `IGlobalSaveDriver` (Core): only string storage and deferring the write to the end of frame — `TimeController.Call(flush, this)`, a repeat call within the frame replaces the previous one. Format, copies and their rotation are handled by `GlobalSaveController`.

Bootstrap: `[RuntimeInitializeOnLoadMethod]` → `GlobalSaveController.SetDriver(Instance)`. The accepted driver registers the controller in `Loader`, a rejected one calls `Dispose()`. The driver does not raise `OnInit`: readiness is announced by the controller after reading.

#### GlobalFileDriver

| File | Content |
|------|---------|
| `{globalSaveFolder}/GlobalSave.dat` | Container (compressed XML) |
| `{globalSaveFolder}/GlobalSave_copy_{id}.dat` | Backup copies; `id` — UTC ticks |
| `*.tmp` | Temporary file of the atomic write |

The write is atomic: a temporary file, then `File.Replace` / `File.Move`. There is no `.summary` extension — the file never shows up in the save list.

#### GlobalPrefsDriver

| Key | Content |
|-----|---------|
| `VortexGlobalSave` | Container |
| `VortexGlobalSave_copy_{id}` | Backup copies |
| `VortexGlobalSave_copies` | Copy list joined by `;` — PlayerPrefs cannot enumerate keys |

Key write atomicity is provided by the platform's PlayerPrefs implementation.

### Global Data window

`Tools/Vortex/SaveData/Global Index` (`Editor/GlobalDataIndexWindow.cs`, editor part of the runtime assembly). The mode depends on Play Mode.

**Outside Play Mode — index of the project's modules.** All `IGlobalData` implementations (`TypeCache`): key, type, assembly, default values (read-only). Problems that make the storage skip a module are flagged:

- no public parameterless constructor — the module will not be found;
- empty key — the module is neither read nor written;
- duplicate key — all modules with that key are neither read nor written (listed).

"Refresh" rebuilds the index; after a recompilation it is rebuilt automatically.

**In Play Mode — storage contents with live editing.** Modules by key (`GlobalSaveController.Modules`):

- a changed value is committed immediately (`GlobalSaveController.Commit(Type)`) — a write and `OnChanged`, just as from module code; subscribers (containers, quest conditions) react as usual;
- "Reset" per module and "Reset all" (with confirmation) — defaults, immediate write;
- while the storage is not loaded or has no driver — a message instead of the list.

"Settings" jumps to `SaveSettings` (in both modes).

**Which properties are shown.** Exactly those the serializer saves: getter and setter, a public getter or `[IsPOCO]`, no `[NotPOCO]`. The property list and value fields come from the shared `EditorTools/DataTools/PocoInspector.cs` — the same one used by the game data window `Tools/Vortex/SaveData/Game Index`.

| Property type | Display |
|---------------|---------|
| `bool`, `int`, `long`, `float`, `double`, `string`, `enum` | Field, editable |
| Collections, nested objects, other types | Serializer string, read-only |

### Fail-fast toggle

`DebugSettings.globalSaveFailFast` (`Debug/`, asmref into `ru.vortex.unity.debug`) → `SettingsModel.GlobalSaveFailFast`. On by default, editor only, not subordinate to `DebugMode`. Behavior is described in the Core SaveSystem README.

---

## Compression and correction

All slot drivers compress the save body via `string.Compress(guid)` and decompress via `string.Decompress(guid)`. The GUID serves as the compression key. Metadata (`SaveSummary`) and the increment file (`.in`) are **not compressed**.

Load order: read → `Decompress(guid)` → `SaveReactors.Apply(raw, version, SaveSettings.GetReactors())` → XML parsing. The version comes from the summary. `PlayerPrefsDriver` and `FileSystemDriver` read summaries at `Init`, so no extra disk access is added; with no summary the save is treated as the oldest. `SlotFileDriver` reads the summary on load if it is not in memory; if the summary is unreadable, the load fails. The rule and the reactor format are in the Core SaveSystem README.

---

## Contract

### Input

- Drivers register automatically via `[RuntimeInitializeOnLoadMethod]`
- Active driver is selected via `DriverConfig` → `DriversGenericList.WhiteList`
- `SaveController.Save/Load/Remove` delegate to the active driver. The driver's `Save` and `Load` return `bool`: `false` — the save was not written or not read
- Saves folder, backup count and global storage folder — `SaveSettings`

### Output

- Data stored according to the active driver's format (PlayerPrefs or files)
- `GetIndex()` — `Dictionary<string, SaveSummary>`: from memory in `PlayerPrefsDriver` and `FileSystemDriver`; `SlotFileDriver` reads the missing summaries from files
- `GetIndex(true)` — keys only, `TryGetSummary` — the summary of one save
- `ReleaseSummaries` — releases the summaries in `SlotFileDriver`; the other drivers do nothing

### Constraints

| Constraint | Reason |
|------------|--------|
| `PlayerPrefs` storage (PlayerPrefsDriver) | Size limit depends on platform |
| Compression uses GUID as key | `Compress`/`Decompress` from `StringExtensions` |
| Synchronous file operations (FileSystemDriver, SlotFileDriver) | Simplicity; can be made async later for large saves |
| A full `GetIndex()` in SlotFileDriver reads all missing summaries in one frame | With many saves — `GetIndex(true)` and `TryGetSummary` one by one with pauses between frames |
| Increment file name — `.in` | Hidden on Unix/Mac, regular on Windows |
| Only one active driver | Enforced by codegen whitelist `DriversGenericList` |
| `UISaveLoadComponent` uses Coroutine | Per-frame update, not UniTask |

---

## Edge Cases

### Common

| Scenario | Behavior |
|----------|----------|
| No active driver in `DriverConfig` | Whitelist is empty, no driver passes `SetDriver`; `SaveController` ends up with no driver |
| `Save` with the GUID of an existing save | The driver overwrites the data and the summary; the increment does not grow |
| Corrupted XML on deserialization | File drivers: `LogError`, `Load` → `false`. `PlayerPrefsDriver`: an exception, logged by `SaveController`, the modules' `OnLoad` is not called. In both cases `OnLoaded` fires with `false` |
| `UISaveLoadComponent` disabled during process | `OnDisable` → `StopAllCoroutines` |
| Meta block disabled in `SaveSettings` | `AddMeta` discards it, the summary has no such block |
| `Save` without a preceding `BeginSummary` (driver called bypassing `SaveController`) | The previous cycle's summary is written with its meta blocks — the driver is called only through `SaveController` |

### PlayerPrefsDriver

| Scenario | Behavior |
|----------|----------|
| GUID not found in `PlayerPrefs` on `Load` | `LogError`, `_saveDataIndex` remains empty |
| GUID not found on `Remove` | `LogError`, no-op |
| Exception while writing (`Save`) | `Debug.LogException`, `Save` → `false` |
| `PlayerPrefs` overflow | Platform-dependent behavior |
| Empty `SavesData` on `Init` | Empty `Saves`, correct behavior |

### FileSystemDriver

| Scenario | Behavior |
|----------|----------|
| `Saves/` folder missing on `Save` | Created automatically via `FileBus.CreateFolders` |
| `{guid}.save` missing on `Load` | `LogError`, index unchanged |
| `.in` missing on `GetNumberLastSave` | Created with content `0`, returns `0` |
| Corrupted `{guid}.save` on `Load` | Decompress/XML parser throws, caught with `LogError` |
| `Remove` for non-existent GUID | `LogError`, no-op |
| Disk write error on `Save` | `LogError` and `Debug.LogException`, `Saves` state not updated, `Save` → `false` |
| `savesFolder` changed | Old saves stay in the previous folder and do not appear in the list: no migration |

### SlotFileDriver

| Scenario | Behavior |
|----------|----------|
| Unreadable summary: the file is truncated or empty, no `<!--BODY-->`, the format is newer than known | `LogError` on the first read, the save is hidden until restart, the file is not changed |
| The summary is intact, the body is corrupted | The save is shown in the list, `Load` → `false`, `LogError` and `Debug.LogException` |
| The save file is renamed | Shown in the list under the new name, `Load` → `false`: the body is compressed with the previous GUID |
| `.summary` exists but `.save` does not | `LogError` at startup, the save is not shown |
| Disk write error on `Save` | `LogError` and `Debug.LogException`, the previous save is intact, `Save` → `false` |
| The file fails to delete on `Remove` | Exception, logged by `SaveController`; the key stays, `OnRemove` does not fire |
| `Remove` when the file is already gone | `LogError`, the key is removed from the index |
| `.in` missing on `GetNumberLastSave` | Returns `0`, the file is not created |
| `ReleaseSummaries` several times per frame | One clearing in the nearest `LateUpdate` |
| `savesFolder` changed | Same as `FileSystemDriver`: no migration |

### Global storage drivers

| Scenario | Behavior |
|----------|----------|
| `globalSaveFolder` changed | The old file is not read — for the storage it is a first launch (defaults); no migration |
| Folder missing on write | Created via `FileBus.CreateFolders` |
| I/O error on read | `GlobalReadStatus.Error` → the controller's "unreadable" branch |
| Write error | Driver `LogError`, `false` → the controller logs and retries on the next commit |
| `PlayerPrefs` overflow (GlobalPrefsDriver) | Platform-dependent |
