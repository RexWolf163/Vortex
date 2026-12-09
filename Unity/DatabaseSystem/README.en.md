# DatabaseSystem (Unity)

Unity driver implementations for the database, presets, attributes.

## Purpose

Platform adaptation of `Database`: preset loading from Resources / Addressables, ScriptableObject record presets, type-safe record picker attribute for Inspector, Addressable label configuration.

- Two drivers: `ResourcesDriver` and `AddressablesDriver`
- `DatabaseDriverBase` — shared logic (DRY)
- `RecordPreset<T>` — ScriptableObject template for records
- `DbRecordAttribute` — record filtering by type/mode in Inspector
- `DatabaseSettings` — Addressable label configuration
- Partial `Record` extension — adds `Icon` (Sprite)

Out of scope: storage logic, GUID access, saving — these belong to Core (Layer 1).

## Dependencies

- `Vortex.Core.DatabaseSystem` — `Database`, `Record`, `IDriver`, `RecordTypes`
- `Vortex.Core.LoaderSystem` — `Loader`, `IProcess`
- `Vortex.Core.SettingsSystem` — `Settings`, `SettingsModel`
- `Vortex.Core.Extensions` — `Crypto.GetNewGuid()`, `AddNew()`
- `Cysharp.Threading.Tasks` — `UniTask`
- `Sirenix.OdinInspector` — editor attributes
- `UnityEngine.AddressableAssets` (optional, behind `ENABLE_ADDRESSABLES`)

---

## Usage

### 1. Creating a preset

```csharp
[CreateAssetMenu(menuName = "Database/Product")]
public class ProductPreset : RecordPreset<ProductRecord>
{
    [SerializeField] private float price;
    [SerializeField] private int quantity;

    public float Price => price;
    public int Quantity => quantity;
}
```

For `CopyFrom()` to work correctly, data must be accessible through public getter properties with names matching `Record` properties.

### 2. ResourcesDriver setup

Place presets in `Assets/Resources/Database/`. Assign driver in `DriverConfig`.

### 3. AddressablesDriver setup

1. Specify labels in `DatabaseSettings.databaseLabels`
2. Assign driver in `DriverConfig`
3. Optional: pick the database group in `databaseGroup` — then the database preset rule requires preset entries to be in it
4. Mark presets: the **Mark as DatabasePreset** item (see "Editor Tools"), the "Fix" button of the Data Tests "Database GUIDs" check, or manually in the Addressables window following the database preset rule (below). Gather existing entries into the database group with the **"Перенести все записи базы в группу"** (move all database entries to the group) button

**Database preset rule** (Addressables driver): the preset has its own Addressables entry — not via a folder (folders are not added to Addressables); the entry carries exactly one label from `databaseLabels` (with two, the driver loads the preset twice); the entry is in the `databaseGroup` group if one is set. The driver does not check the rule at runtime — it loads everything carrying a database label; the rule is checked by Data Tests "Database GUIDs" and applied by marking and "Fix".

### 4. DbRecord attribute

```csharp
[SerializeField, DbRecord(typeof(Sound))]
private string audioSample;
```

### 5. Editor API

```csharp
#if UNITY_EDITOR
var driver = Database.GetDriver() as IDriverEditor;
driver?.ReloadDatabase();
var preset = driver?.GetPresetForRecord(guid);
#endif
```

---

## Drivers

### DatabaseDriverBase

Internal static class — shared logic for both drivers.

```
DatabaseDriverBase
├── _recordsLink              — Dictionary<string, Record> (reference to Database registry)
├── _multiInstanceRecordsLink — HashSet<string> (reference to MultiInstance GUIDs)
├── _resourcesIndex           — Dictionary<string, IRecordPreset> (preset cache)
├── SetIndex()                — receive registry references
├── PutData(IRecordPreset)    — add preset to cache + record to registry
├── AddRecord()               — routing: Singleton → _recordsLink, MultiInstance → _multiInstanceRecordsLink
├── GetNewRecord<T>(guid)     — create instance from preset
├── GetNewRecords<T>()        — all MultiInstance copies by type
├── CheckPresetType<T>(guid)  — type compatibility check
└── Clean()                   — clear all caches
```

### ResourcesDriver

Loads from `Resources/Database/`.

```
DatabaseDriver (Singleton<DatabaseDriver>, IDriver, IProcess)
├── DatabaseDriver.cs                    — IDriver API, delegation to DatabaseDriverBase
├── DatabaseDriverExtLoadingSystem.cs    — IProcess: Register, RunAsync
└── DatabaseDriverExtEditor.cs           — IDriverEditor: ReloadDatabase, GetPresetForRecord
```

**Loading:**
1. `[RuntimeInitializeOnLoadMethod]` → `Database.SetDriver(Instance)` + `Loader.Register(Instance)`
2. `RunAsync()` → `Resources.LoadAll("Database")` → filter by `IRecordPreset` → `PutData()` for each
3. `CallOnInit()` → `Database.OnInit`

**WaitingFor:** `Type.EmptyTypes` — no dependencies.

### AddressablesDriver

Loads via Addressables API by labels.

Structure mirrors `ResourcesDriver`. Code behind `#if ENABLE_ADDRESSABLES`.

**Loading:**
1. `[RuntimeInitializeOnLoadMethod]` → `Database.SetDriver(Instance)` + `Loader.Register(Instance)`
2. `RunAsync()` → read labels from `Settings.Data().DatabaseLabels`
3. For each label: `Addressables.LoadAssetsAsync<IRecordPreset>(label, null)`
4. All loaded presets → `PutData()`
5. `CallOnInit()` → `Database.OnInit`
6. `finally` → `Addressables.Release(handle)` for each handle

**Requirements:**
- Package `com.unity.addressables` (define `ENABLE_ADDRESSABLES` set automatically via `DefinitionManager`)
- Labels specified in `DatabaseSettings.databaseLabels`
- Empty labels array — error log, loading skipped

---

## RecordPreset\<T\>

Abstract ScriptableObject — data template for records.

```
RecordPreset<T> (SoData, IRecordPreset) where T : Record, new()
├── type          — RecordTypes (Singleton / MultiInstance)
├── guid          — string (Crypto.GetNewGuid())
├── nameRecord    — string (auto-rename file on change)
├── description   — string
├── icon          — Sprite
├── GetData()     — new T() + CopyFrom(this)
├── CheckRecordType<TU>() / CheckRecordType(Type)
├── ResetGuid()   — [Editor] generate new GUID
└── OnNameChanged() — [Editor] rename asset file
```

### IRecordPreset

```csharp
interface IRecordPreset
{
    RecordTypes RecordType { get; }
    string GuidPreset { get; }
    string Name { get; }
    Record GetData();
    bool CheckRecordType<TU>() where TU : Record;
    bool CheckRecordType(Type type);
}
```

### Record (partial, Unity)

Partial extension of the Core `Record` class, adds:
```csharp
public Sprite Icon { get; protected set; }
```

---

## DbRecordAttribute

Attribute for `string` fields — type-safe record picker in Inspector.

```csharp
[DbRecord]                                              // all records
[DbRecord(typeof(ProductRecord))]                       // by type
[DbRecord(RecordTypes.Singleton)]                       // by mode
[DbRecord(typeof(TemplateRecord), RecordTypes.MultiInstance)] // type + mode
```

Properties:
- `RecordClass` — record type (default: `Record`)
- `RecordType` — nullable `RecordTypes` (default: `null` — all)

---

## DatabaseSettings

`SettingsPreset` for Addressables driver configuration.

- `databaseLabels` — `string[]`, Addressable asset labels
- In Editor: `[ValueDropdown("GetLabels")]` — dropdown from all labels assigned in Addressable Asset Settings
- `databaseGroup` — `string`, the Addressables group for database entries. The group GUID is stored (renaming the group does not break the choice). In Editor — a dropdown of Addressable Asset Settings groups by name, without read-only groups (Built In Data). Used by the editor only (the database preset rule, marking, moving); the driver does not read it. Not set — the group is not checked by the rule, new entries go to the default group
- **"Перенести все записи базы в группу"** button (Editor, enabled when a group is chosen) — `DatabasePresetAddressables.MoveDatabaseEntriesToGroup(databaseGroup)`; the number of moved entries goes to the log, errors — `Debug.LogError`
- `SettingsModelExtDatabase` (partial `SettingsModel`) — `DatabaseLabels` and `DatabaseGroup` properties

## Editor Tools

- `RecordPreset.ResetGuid()` — button for new GUID generation
- `RecordPreset.OnNameChanged()` — automatic asset file renaming. If the supplied name does not start with a letter (digit, symbol, whitespace), the name falls back to `DefaultName` — guards against invalid asset names that would break C# code generation.
- `RecordPreset` debug `_data` field — shows the current record state in the inspector in Play mode. Cached for 1 second (`DebugDataRefreshInterval`) — "live" to the eye, but only one `CopyFrom` per second under the hood instead of every OnGUI. Hidden for MultiInstance presets and in Edit mode.
- `DbRecordAttribute` — picker with type and mode filtering. **Cache:** the names/GUIDs list is shared by fields with the same attribute settings and is not rebuilt on every OnGUI — critical for an inspector with several `[DbRecord]` fields over a large database (e.g. a Sound catalog with hundreds of records): without the cache the editor FPS drops by an order of magnitude. The database is reloaded (`ReloadDatabase()`) only after events that may have changed it: a project change (asset creation/deletion/import), a database preset property edit, Undo/Redo, a Play Mode change and the driver signal `IDriverEditor.OnEditorDatabaseChanged`. An event only marks the database "dirty"; the reload happens on the next field draw, once for all fields and no more than once per second. The dropdown visibility lag after an edit is up to 1 sec.
- `IDriverEditor.ReloadDatabase()` — cache refresh without restart
- `IDriverEditor.GetPresetForRecord(guid)` — get preset by GUID
- `IDriverEditor.OnEditorDatabaseChanged` — the signal "the database contents in the editor may have changed". **The Addressables driver** raises it on Addressables edits that change the database contents — an entry created, added, moved, removed or modified (including label changes), a group or a label removed, a batch modification: these edits change groups in memory, and there are no project events about them until saved to disk. Without the signal a preset added to Addressables would not appear in the `[DbRecord]` dropdown until the project is saved. **The Resources driver** does not raise it: its database is the folder files, their changes are visible through project events. The dropdown subscribes to the active driver's signal on its first draw (on editor load the driver may not be registered yet) and moves the subscription when the driver changes. An asset without a database label is not in the database — and will not appear in the dropdown.
- Code generation: `Assets/Create/Vortex Templates/Record`, `Assets/Create/Vortex Templates/Preset for Record`
- **Mark as DatabasePreset** (`MarkAsDatabasePresetMenu`, Addressables only) — an item in the asset context menu of the Project window (`Assets/Mark as DatabasePreset`, applies to the whole selection) and in the asset inspector menu (⋮). Brings database presets (`IRecordPreset`) to the database preset rule (`MarkAsDatabasePresets`, below): own Addressables entry, exactly one database label, the database group. An asset included in Addressables via a folder is skipped with a console warning: remove the folder from Addressables (folders are not added), otherwise an entry of its own would duplicate the asset in the build. The item is available only when the Addressables database driver is active and labels are set.
- `DatabasePresetAddressables` (Addressables only, `UNITY_EDITOR && ENABLE_ADDRESSABLES`) — the database preset rule and its application: `IsDriverActive` (this driver is active), `Labels` (database labels from `DatabaseSettings` — without empty ones and repeats, in settings order; empty array if not set), `GroupGuid` (the database group, empty if not set), `GetState(assetPath, labels, groupGuid)` → `PresetAddressablesState`: `Valid` (follows the rule), `NotAddressable`, `ViaFolder` (Addressable only via a folder entry), `NoDatabaseLabel`, `SeveralDatabaseLabels`, `WrongGroup` (the entry is not in the database group; an empty `groupGuid` — not checked). `MarkAsDatabasePresets(assetPaths, skipped = null)` — brings presets to the rule: no entry — one is created in the database group (not set — in the default group); exactly one database label stays on the entry — the first one in `databaseLabels` order among those present, none present — the first database label (created in the Addressables settings if missing); the entry is moved to the database group if one is set. Returns the number processed; throws `InvalidOperationException` without Addressables settings, without labels, or when the database group is not found or read-only. A path without an asset and an asset included via an Addressable folder are skipped; the reasons go to `skipped` if passed. This is the only implementation: both the **Mark as DatabasePreset** item and the "Fix" button of the Data Tests "Database GUIDs" check call it; the check uses `GetState` to find rule violations ([DataTestsSystem](../DataTestsSystem/README.en.md)). `GetGroups()` — Addressables groups available as a move target (name, GUID; without read-only groups). `MoveDatabaseEntriesToGroup(groupGuid)` — moves all database entries to the group: explicit entries of database presets (`IRecordPreset`) carrying at least one database label. Folder entries (even with a database label — a folder is not a preset) and entries of other assets are left untouched; so are entries already in the group and entries of read-only groups. Returns the number moved; throws `InvalidOperationException` without Addressables settings, without labels, or when the group is not found or read-only.

### Preset for Record — Property Generation

Immutability contract for generated properties:

| Record Property Type | Preset Field | Preset Property |
|---------------------|-------------|-----------------|
| Primitive / immutable | `T field` | `=> field` |
| `List<T>` (T immutable) | `T[] field` | `=> new List<T>(field)` |
| `List<T>` (T reference) | `T[] field` | `=> new List<T>(Array.ConvertAll(field, e => e.DeepCopy()))` |
| Immutable array (`T[]`) | `T[] field` | `=> (T[])field.Clone()` |
| Reference array / other reference | `T field` | `=> field.DeepCopy()` |

Immutability is determined via `ObjectExtDeepClone.IsImmutable` (primitives + platform types from `SimpleTypeMarker`).

## Edge Cases

| Situation | Behavior |
|-----------|----------|
| Empty `Resources/Database` folder | Driver initializes without data, `OnInit` fires |
| Empty `databaseLabels` (Addressables) | Error log, loading skipped; the **Mark as DatabasePreset** item is disabled |
| Several labels in `databaseLabels` | Marking leaves one on the entry: the first one among those present, none present — the first database label |
| Two database labels on a preset entry | The driver loads the preset twice (`Singleton` — overwrite, `MultiInstance` — duplicate GUID error log); Data Tests — «Несколько меток базы», marking removes the extra ones |
| **Mark as DatabasePreset** on an asset included via an Addressable folder | Skipped, console warning; remove the folder from Addressables, then mark |
| The chosen `databaseGroup` is missing from Addressables | Marking and "Fix" — `InvalidOperationException` ("group not found"), nothing changes; pick the group again |
| Move to group: a folder entry with a database label | Left untouched — a folder is not a preset; presets inside it (without entries of their own) are not moved |
| Move to group: a non-preset entry with a database label | Left untouched |
| Move to group: the chosen group no longer exists in Addressables | Error log, nothing is moved |
| **Mark as DatabasePreset** with `databaseGroup` set | A new entry is created in the database group, an existing one is moved into it |
| Duplicate GUID in Singleton | `AddNew` — last one overwrites |
| Duplicate GUID in MultiInstance | Error log, GUID not added again |
| `GetNewRecord` with non-existent GUID | `null` + error log |
| `CheckRecordType` with mismatched type | `false` |
| `SetDriver` returns `false` | Instance destroyed (`Dispose()`) |
| Preset renamed to duplicate | Suffix `(N)`, error log |
| `CancellationToken` during loading | Loading aborted, `OnInit` not called |
