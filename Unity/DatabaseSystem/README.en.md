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
3. Mark presets: the **Mark as DatabasePreset** item (see "Editor Tools") or manually in the Addressables window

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
- `SettingsModelExtDatabase` (partial `SettingsModel`) — `DatabaseLabels` property

## Editor Tools

- `RecordPreset.ResetGuid()` — button for new GUID generation
- `RecordPreset.OnNameChanged()` — automatic asset file renaming. If the supplied name does not start with a letter (digit, symbol, whitespace), the name falls back to `DefaultName` — guards against invalid asset names that would break C# code generation.
- `RecordPreset` debug `_data` field — shows the current record state in the inspector in Play mode. Cached for 1 second (`DebugDataRefreshInterval`) — "live" to the eye, but only one `CopyFrom` per second under the hood instead of every OnGUI. Hidden for MultiInstance presets and in Edit mode.
- `DbRecordAttribute` — picker with type and mode filtering. **Cache TTL 1 sec:** `ReloadDatabase()` and the names/GUIDs list rebuild run once per second per unique `(RecordType, RecordClass)`, not on every OnGUI. Critical for an inspector with several `[DbRecord]` fields over a large database (e.g. a Sound catalog with hundreds of records) — without the cache the editor FPS drops by an order of magnitude. When assets in the project change, the dropdown visibility lag is up to 1 sec.
- `IDriverEditor.ReloadDatabase()` — cache refresh without restart
- `IDriverEditor.GetPresetForRecord(guid)` — get preset by GUID
- Code generation: `Assets/Create/Vortex Templates/Record`, `Assets/Create/Vortex Templates/Preset for Record`
- **Mark as DatabasePreset** (`MarkAsDatabasePresetMenu`, Addressables only) — an item in the asset context menu of the Project window (`Assets/Mark as DatabasePreset`, applies to the whole selection) and in the asset inspector menu (⋮). Makes database presets (`IRecordPreset`) Addressable and puts the **first** label from `DatabaseSettings.databaseLabels` on them. An asset with its own Addressables entry stays in its group; a new one goes to the default group. An asset included in Addressables via a folder is skipped with a console warning: labels come from the folder entry, and an entry of its own would duplicate the asset in the build. A label missing from the Addressables settings is created. The item is available only when the Addressables database driver is active and labels are set.
- `DatabasePresetAddressables` (Addressables only, `UNITY_EDITOR && ENABLE_ADDRESSABLES`) — whether the Addressables driver will load a preset: `IsDriverActive` (this driver is active), `Labels` (database labels from `DatabaseSettings`, empty array if not set), `GetState(assetPath, labels)` → `PresetAddressablesState`: `Loaded` (Addressable explicitly or via a folder and carries at least one of the labels), `NotAddressable`, `NoDatabaseLabel`; `MarkAsDatabasePresets(assetPaths, skipped = null)` — marks presets (makes them Addressable and puts the first database label on them; returns the number marked, throws `InvalidOperationException` without Addressables settings or labels). A path without an asset and an asset included via an Addressable folder are skipped; the reasons go to `skipped` if passed. This is the only marking implementation: both the **Mark as DatabasePreset** item and the "Fix" button of the Data Tests "Database GUIDs" check call it; the check uses `GetState` to find presets the driver will not load ([DataTestsSystem](../DataTestsSystem/README.en.md)).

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
| Several labels in `databaseLabels` | **Mark as DatabasePreset** applies only the first one |
| **Mark as DatabasePreset** on an asset included via an Addressable folder | Skipped, console warning; label the folder entry |
| Duplicate GUID in Singleton | `AddNew` — last one overwrites |
| Duplicate GUID in MultiInstance | Error log, GUID not added again |
| `GetNewRecord` with non-existent GUID | `null` + error log |
| `CheckRecordType` with mismatched type | `false` |
| `SetDriver` returns `false` | Instance destroyed (`Dispose()`) |
| Preset renamed to duplicate | Suffix `(N)`, error log |
| `CancellationToken` during loading | Loading aborted, `OnInit` not called |
