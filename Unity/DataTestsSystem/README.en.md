# DataTestsSystem

> ⚠️ **Experimental package** — has not been battle-tested in production. The check contract, report models, deviations log format and the set of categories may change without backwards compatibility.

**Namespace:** `Vortex.Unity.DataTestsSystem.*`
**Assemblies (all Editor only, except `…selfcheck`):**

| Assembly | Contents | defineConstraints |
|---|---|---|
| `ru.vortex.unity.datatests` | Framework, YAML parsing, Missing Scripts, Broken References and Self Checks checks | — |
| `ru.vortex.unity.datatests.selfcheck` | The `ISelfCheck` self-check contract for runtime code and the helper for a single asset in `Resources`. A runtime assembly whose contents are under `#if UNITY_EDITOR`: empty in a build | — |
| `ru.vortex.unity.datatests.addressables` | Addressables, Addressable Groups | `ENABLE_ADDRESSABLES` |
| `ru.vortex.unity.datatests.database` | Database GUIDs | — |
| `ru.vortex.unity.datatests.audio` | Sound Samples | — |
| `ru.vortex.unity.datatests.network` | Network Hosts | — |
| `ru.vortex.unity.datatests.localization` | Localization Keys, Locale Fonts; the `ILocaleTextSource` locale texts extension point | — |
| `ru.vortex.unity.datatests.assetswap` | AssetSwap Targets | — |

---

## Purpose

A set of editor tools that look for common data breakages: lost addressables, empty groups, localization errors, etc. These are not automated tests: a check is run manually, reads project files and produces a report with statistics and a list of problems.

- Framework: check contract, immutable report model, run with a cancelable progress bar, report window, text export.
- Confirmed deviations: a finding can be marked as acceptable ("Ignore"); the log is shared by the team, and deviations that no longer occur are marked "possibly stale".
- Fixing: a category the check knows how to repair gets a "Fix" button — batch over all findings except confirmed deviations.
- Available checks — see the table below. Domain checks live in their own packages and plug into the framework by themselves.

| Check | Menu `Tools/Vortex/Tests/…` | Package | What it catches |
|---|---|---|---|
| Addressables | `Addressables` | this, `Checks/Addressables` | `AssetReference` to a non-addressable or deleted asset, or a group not in the build |
| Addressable Groups | `Addressable Groups` | this, `Checks/Addressables` | Empty and missing groups |
| Missing Scripts | `Missing Scripts` | this, `Checks/Assets` | Component or ScriptableObject without a script; script file without a class |
| Broken References | `Broken References` | this, `Checks/Assets` | Reference to an object missing in its file (Missing); overrides without a target |
| Database GUIDs | `Database GUIDs` | this, `Checks/Database` | Empty and duplicate database preset GUIDs; with the Addressables database driver — database preset rule violations (not Addressable, via folder, no database label, several database labels, not in the database group) |
| Sound Samples | `Sound Samples` | this, `Checks/Audio` | Sound presets without clips, with empty slots, with deleted clips |
| Network Hosts | `Network Hosts` | this, `Checks/Network` | Connection settings errors of the active network driver; environment errors of every connection settings asset; http allowed by the platform or http hosts while it is forbidden; `QueryTarget` fields with an unknown or empty host |
| Self Checks | `Self Checks` | this, `Checks/SelfCheck` | Issues reported by `ISelfCheck` self-checks of components in prefabs and open scenes and of ScriptableObjects |
| AssetSwap Targets | `AssetSwap Targets` | this, `Checks/AssetSwap` | A twin of an AssetSwap target: another asset of the same type in `Resources` folders that the swap does not manage |
| Localization Keys | `Localization Keys` | this, `Checks/Localization` | `[LocalizationKey]` keys in prefabs, scenes and assets that `LocalizationPreset` (of any localization driver) does not have |
| Locale Fonts | `Locale Fonts` | this, `Checks/Localization` | Locale text characters missing in the UI TMP fonts and their fallbacks |
| Localization | `Localization` | [DataTestsLocalization](../../NaniExtensions/DataTestsLocalization/README.en.md) | Naninovel localization documents and the Naninovel driver asset; also Naninovel texts for Locale Fonts |
| Voice Presets | `Voice Presets` | [DataTestsAudioLocalization](../../Sdk/DataTestsAudioLocalization/README.en.md) | Voice presets without a language, a clip, a localization key or an audio channel |
| Nani Script Links | `Nani Script Links` | [NaniScriptLinks](../../NaniExtensions/NaniScriptLinks/README.en.md) | Orphans, unused labels, broken script jumps |
| Nani Variables | `Nani Variables` | [CustomVariablesDashboard](../../NaniExtensions/CustomVariablesDashboard/README.en.md) | Lost Naninovel variables, case twins |
| Nani Actors | `Nani Actors` | [DataTestsActors](../../NaniExtensions/DataTestsActors/README.en.md) | Naninovel characters and backgrounds without a registry resource, records pointing to deleted assets, script references to unconfigured actors and unregistered appearances |
| Nani Save Position Scripts | `Nani Save Position Scripts` | [NaniExtensions → SaveSystem](../../NaniExtensions/README.en.md#savesystem) | Scripts for position saving: choice options not in a row, no `@stop` after a choice, duplicate stable ids and `meta:SAVE` labels, empty labels; "Fix" — new keys |
| Nani Save Position Quests | `Nani Save Position Quests` | [NaniExtensions → SaveSystem](../../NaniExtensions/README.en.md#savesystem) | `RunNaniScript` with position saving and no catching `WaitStopNaniScript` after it |
| Gallery | `Gallery` | [GallerySystem](../../Sdk/GallerySystem/README.en.md) | Empty and duplicate gallery card names; extra checks of other assemblies (`IGalleryDataCheck`), e.g. the cutscene factory |

Out of scope:
- Automatic fixing: a run only reads the project; data is changed only by the explicit "Fix" button on categories the check knows how to repair.
- Running in a build or a CI runner: everything is the Unity editor.
- Keeping reports between sessions: a report lives in memory until recompilation.

---

## Dependencies

| Dependency | Purpose |
|---|---|
| Unity editor | `AssetDatabase`, `TypeCache`, `EditorWindow`, `SettingsProvider`, `ScriptableSingleton` |
| Odin Inspector (`Sirenix`) | Settings page drawing |
| `Unity.Addressables` + `Unity.Addressables.Editor` | Addressables checks assembly only |
| `Vortex.Unity.DatabaseSystem` | Database GUIDs only: `IRecordPreset`; with `ENABLE_ADDRESSABLES` — `DatabasePresetAddressables` (the database preset rule and bringing presets to it) |
| `Vortex.Unity.AudioSystem` | Sound Samples only: `SoundSamplePreset` type |
| `Vortex.Core.NetworkSystem`, `Vortex.Unity.NetworkSystem` | Network Hosts only: `Network.SelfCheckConfiguration`, `QueryTarget` and `NetworkSettingsAsset` types |
| `Vortex.Unity.LocalizationSystem` | Localization Keys only: `LocalizationKeyAttribute` — key field markup. Localization preset types are not referenced |
| `Unity.TextMeshPro` + TextCore `FontEngine` | Locale Fonts only: fonts, fallbacks, source font file glyphs |
| `Vortex.Unity.AssetSwapSystem` | AssetSwap Targets only: swap groups (`AssetSwapController.GetGroups`) and the target label scheme |

The framework does not depend on Addressables: without `ENABLE_ADDRESSABLES` the Addressables checks assembly is not compiled, everything else works.

---

## Usage

### Running

| Where | What |
|---|---|
| `Tools/Vortex/Tests/<Check>` | Run the check and open its report |
| `Tools/Vortex/Tests/Run All` | Run all checks one after another |
| `Tools/Vortex/Tests/Window` | Data Tests window |
| `Project Settings → Vortex/Data Tests` | Checks in a column: state, last run summary, "Run", "Report" |
| `Project Settings → Vortex/Data Tests/Settings` | Excluded folders, number of confirmed deviations |

Check state on the Project Settings page: gray — not run in this session; green — no problem rows (confirmed ones are not counted); yellow — warnings only; red — there are errors.

### Data Tests window

**"Report"** tab:
- check selector, "Run", "Run all", "Export", search across all fields, "Settings";
- statistics: found, OK, warnings, errors, confirmed, files (skipped);
- "Category filter" — a collapsible column of toggles with row counts; "OK" is hidden by default, confirmed rows too;
- the list is grouped by category (collapsible groups: errors → warnings → OK), sorted by file and field inside;
- a group the check knows how to repair has a "Fix" button on its header (see "Fixing").

Row clicks:

| Column | Click | Double click |
|---|---|---|
| File | Ping the file, select the object; in an open scene — the object in the hierarchy | Open (prefab, scene; text — at the record line) |
| Owner | Copy the owner key (component type, locale tag…) | — |
| Field | Copy the field path / record key | — |
| Target | Ping the target asset | — |

Text that does not fit a column is cut with an ellipsis: paths — at the start, the rest — at the end; the full text and the details are in the tooltip.

**"Confirmed deviations"** tab — the log grouped by check with a "Check again" button (remove from the log); the ⚠ icon — the finding did not occur in the last run.

**Export** saves what is visible (with filters and search, including collapsed groups) to a UTF-8 `.txt` with BOM: a header with statistics and the filter, then tab-separated rows — opens both as text and in Excel.

### Confirmed deviations

The "Ignore" button on a problem row moves the finding to the log. A confirmed finding is not counted as an error or warning, it is counted separately ("Confirmed"). The log is `ProjectSettings/DataTestsSettings.asset`, under version control.

A finding is identified by its key: category + file + object in the file + owner + field. The target text and details are not part of the key — editing a translation or a link does not detach the deviation; renaming the file does: the old entry becomes "possibly stale" and the finding shows up again.

### Fixing

The "Fix" button on a group header appears when the check implements `IFixableCheck`, can repair this category, and the category has findings outside the deviations log. A dialog comes first: what will be done and how many findings. All findings of the category are fixed (not only those matching the search), except confirmed deviations; the summary goes to the console; the check is rerun afterwards. The button is disabled in Play Mode.

One category is fixable now — "Override without target" in Broken References (see below).

### Excluded folders

`Project Settings → Vortex/Data Tests/Settings` → "Excluded folders" — folders the checks do not scan (with subfolders). The list is empty by default; a slot without a folder is an error on run.

### Adding your own check

```csharp
public sealed class MyCheck : IDataCheck
{
    public string Id => "my-check";
    public string Title => "My Check";

    private static readonly FindingCategory[] Categories =
    {
        new("ok", "OK", FindingSeverity.Ok),
        new("broken", "Broken", FindingSeverity.Error),
    };

    public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
    {
        var findings = new List<CheckFinding>();
        var files = ProjectFiles.Collect(new[] { ".asset" }, settings);
        for (var i = 0; i < files.Count; i++)
        {
            if (progress.Report(files[i], (float)i / files.Count))
                throw new OperationCanceledException();
            // ... check the file, one finding per checked value:
            // findings.Add(new CheckFinding(new FindingLocation(path, fileId, owner, field, ownerKey, line),
            //     target, targetAssetPath, "broken", "details"));
        }

        return new CheckReport(Id, Title, DateTime.Now, Categories, findings, files.Count, 0);
    }

    [MenuItem(DataTestsMenu.Root + "My Check", false, DataTestsMenu.ChecksPriority)]
    private static void RunFromMenu() => DataTestsMenu.RunAndShow<MyCheck>();
}
```

- The class is found via `TypeCache`, a public parameterless constructor is required; `Id` is unique.
- One finding per checked value, including "OK": statistics are computed from them.
- A domain check lives in its own package under its own define (like the localization check under `USING_NANINOVELL`).

Fixing — implement `IFixableCheck` instead of `IDataCheck`:

```csharp
public bool CanFix(string categoryId) => categoryId == "broken";

public string DescribeFix(string categoryId) => "What will change in the project — the confirmation dialog text.";

public string Fix(string categoryId, IReadOnlyList<CheckFinding> findings, IReadOnlyList<CheckFinding> ignored,
    ICheckProgress progress)
{
    // findings — to fix; ignored — confirmed deviations of the same category, leave them untouched.
    // Cancellation — OperationCanceledException; returns a summary for the log.
    return $"fixed {findings.Count}";
}
```

### Object self-check (`ISelfCheck`)

A check that needs knowledge of the object itself is easier to write inside the class than as a separate YAML check. A MonoBehaviour or ScriptableObject implements `ISelfCheck`; the "Self Checks" check finds its instances and collects the answers into the shared report. The runtime code assembly references `ru.vortex.unity.datatests.selfcheck`.

```csharp
public class MyView : MonoBehaviour
#if UNITY_EDITOR
    , ISelfCheck
#endif
{
    // Method name as a string: the method exists only in the editor, nameof would break the build
    [SerializeField, ValidateInput("ValidateItems")]
    private Item[] items = new Item[0];

#if UNITY_EDITOR
    public IReadOnlyList<SelfCheckIssue> SelfCheck() => CheckItems(items);

    // The same source for the inspector
    private bool ValidateItems(Item[] value, ref string message)
    {
        var issues = CheckItems(value);
        message = string.Join("\n", issues.Select(issue => issue.Message));
        return issues.Count == 0;
    }

    private static List<SelfCheckIssue> CheckItems(Item[] value)
    {
        var issues = new List<SelfCheckIssue>();
        var registry = FindAnyObjectByType<Registry>(FindObjectsInactive.Include);
        if (registry == null)
            issues.Add(new SelfCheckIssue(nameof(items), SelfCheckIssueKind.NoContext,
                "Registry not found in open scenes — references not checked"));

        for (var i = 0; i < value.Length; i++)
            if (registry != null && !registry.Has(value[i].Id))
                issues.Add(new SelfCheckIssue($"{nameof(items)}[{i}]", SelfCheckIssueKind.Error,
                    $"{value[i].Id} is not in the registry"));
        return issues;
    }
#endif
}
```

- The interface and the issue type exist only in the editor: the interface is added under `#if UNITY_EDITOR` together with the method.
- An empty list means OK. An issue is a field, a kind (`Error`, `Warning`, `NoContext`) and a message.
- The implementation gathers its context (related assets, scene objects) itself. If data for the check is missing, it returns `NoContext` with an explanation, not OK.
- The field path is part of the confirmed deviation key: address different values with different paths (`items[3]`), otherwise "Ignore" on one hides them all.
- Read only. An exception does not stop the sweep: it becomes an "Exception" finding, the stack trace goes to the console.
- Plain serializable classes are not sweep roots: their owner checks them. A nested class (for example, a `[SerializeReference]` element) can implement `ISelfCheck` itself, and the owner adds its issues with a path prefix: `issues.AddNested($"logic[{i}]", logic[i])` (`SelfCheckNesting`; an object without `ISelfCheck` is skipped).
- A settings asset that the editor creates by itself and that code takes as the first one found checks that it is the only one in `Resources` folders (`SelfCheckResourcesDuplicates`): `issues.AddResourcesDuplicates(this)` in its own `SelfCheck`, or, when it has no other rules, `SelfCheck() => SelfCheckResourcesDuplicates.Check(this)`. An error is reported when the asset is in `Resources` and another asset of exactly the same type is there too (descendants and same-named types do not count). An asset outside `Resources` (for example, an AssetSwap variant) is not checked and is not a duplicate. The search covers the whole project: do not call it from `OnValidate` or from uncached inspector drawing.

---

## Architecture

```
DataTestsSystem/
├── Abstractions/
│   ├── IDataCheck.cs              ← check contract
│   ├── IFixableCheck.cs           ← a check that can repair categories
│   └── ICheckProgress.cs          ← progress and cancellation
├── Models/                        ← immutable report models
│   ├── CheckReport.cs             ← categories, findings, statistics, file counts; self-validation
│   ├── CheckFinding.cs            ← location, target, category, details; Key
│   ├── FindingLocation.cs         ← file, fileID, owner (+search key), field, line
│   ├── FindingCategory.cs         ← Id, title, severity
│   ├── FindingSeverity.cs         ← Ok / Warning / Error
│   └── CheckStatistics.cs         ← summary with confirmed deviations
├── Config/
│   ├── DataTestsSettings.cs       ← ScriptableSingleton: excluded folders, deviations log
│   └── IgnoredFinding.cs          ← log entry (finding snapshot, "stale" flag)
├── Controllers/
│   ├── DataTestsController.cs     ← check discovery, runs, fixing, reports, deviations log
│   ├── ProjectFiles.cs            ← project file collection with exclusions
│   └── LocalObjectIds.cs          ← object id in its file: asset — from the asset database, scene object — from GlobalObjectId
├── SelfCheck/                     ← assembly ru.vortex.unity.datatests.selfcheck (runtime, under UNITY_EDITOR)
│   ├── ISelfCheck.cs              ← self-check contract
│   ├── SelfCheckIssue.cs          ← issue: field, kind, message
│   ├── SelfCheckIssueKind.cs      ← Error / Warning / NoContext
│   ├── SelfCheckNesting.cs        ← AddNested: issues of a nested object with a path prefix
│   └── SelfCheckResourcesDuplicates.cs ← a single asset in Resources folders
├── Views/
│   ├── DataTestsWindow.cs         ← window: report, deviations
│   ├── DataTestsSettingsProvider.cs ← Project Settings: checks and settings
│   ├── DataTestsMenu.cs           ← Tools/Vortex/Tests menu
│   ├── FindingNavigation.cs       ← ping/open a location
│   └── ReportTextExporter.cs      ← .txt export
├── Yaml/                          ← shared Unity YAML parsing for checks
│   ├── UnityYamlReader.cs         ← documents, {fileID, guid} references, scalar values, owner label
│   └── AssetGuidResolver.cs       ← GUID → existing asset path (per-run cache)
└── Checks/
    ├── Assets/                    ← in the framework assembly
    │   ├── MissingScriptsCheck.cs
    │   ├── BrokenReferencesCheck.cs
    │   └── UnusedOverridesFixer.cs  ← batch Remove Unused Overrides
    ├── SelfCheck/                 ← in the framework assembly
    │   └── SelfChecksCheck.cs
    ├── Addressables/              ← assembly ru.vortex.unity.datatests.addressables
    │   ├── AddressablesCheck.cs
    │   ├── AddressableGroupsCheck.cs
    │   ├── YamlAssetReferenceScanner.cs ← AssetReference, SerializeReference and override parsing
    │   └── AssetReferenceOccurrence.cs
    ├── Database/                  ← assembly ru.vortex.unity.datatests.database
    │   └── GuidPresetsCheck.cs
    ├── Audio/                     ← assembly ru.vortex.unity.datatests.audio
    │   └── SoundSamplesCheck.cs
    ├── Network/                   ← assembly ru.vortex.unity.datatests.network
    │   ├── NetworkHostsCheck.cs
    │   ├── QueryTargetScanner.cs  ← QueryTarget parsing: fields, SerializeReference, overrides
    │   ├── QueryTargetPaths.cs    ← QueryTarget field paths in a type (reflection by serialization rules)
    │   └── QueryTargetOccurrence.cs
    ├── AssetSwap/                 ← assembly ru.vortex.unity.datatests.assetswap
    │   └── AssetSwapTargetsCheck.cs
    └── Localization/              ← assembly ru.vortex.unity.datatests.localization
        ├── LocalizationKeysCheck.cs
        ├── LocalizationKeyFields.cs ← [LocalizationKey] field paths per type, type resolution
        ├── LocaleFontsCheck.cs
        ├── ILocaleTextSource.cs   ← additional locale texts source + the LocaleTextSink receiver
        └── LocalizationPresetAssets.cs ← localization presets of any driver: lookup and reading via SerializedObject
```

Dependencies are one-way: window and settings page → controller → checks → models. The window only displays: runs, fixes and log changes go through the controller. Models are immutable, a report validates itself in the constructor (unique categories, findings refer to declared categories).

### Addressables check (`AddressablesCheck`)

Scans `.prefab`, `.asset`, `.unity` under `Assets/` as YAML text, without loading objects. Finds every `m_AssetGUID` value:

| Form | YAML example |
|---|---|
| `AssetReference` field, including arrays and structs | `prefabReference:` → `m_AssetGUID: …` |
| Inside `[SerializeReference]` | `references.RefIds[i].data.reference.m_AssetGUID`; the path is resolved up to the field holding the `rid` |
| Prefab instance override | `m_Modifications`: `propertyPath: …m_AssetGUID` + `value` |

| Category | Severity | Condition |
|---|---|---|
| OK | ok | The asset exists, is addressable, its group is included in the build |
| Not addressable | error | `AddressableAssetSettings.FindAssetEntry(guid, includeImplicit: true)` found no entry |
| Group not in build | error | The group has no `BundledAssetGroupSchema` or Include In Build is off |
| Missing | error | The GUID does not resolve to a file |
| Empty reference | warning | `m_AssetGUID` is empty |
| Unparsed | warning | The value does not look like a GUID, an override has no `value`, a `rid` without a field |

Binary-serialized files are skipped ("skipped" counter).

### Groups check (`AddressableGroupsCheck`)

| Category | Severity | Condition |
|---|---|---|
| OK | ok | The group has entries |
| Empty group | warning | No entries |
| Missing group | error | Addressables settings refer to a deleted group asset |

### YAML parsing (`UnityYamlReader`)

Shared text YAML parsing without loading objects: documents (class ID, fileID, `m_Name`, `m_GameObject`, `m_Script`, `m_EditorClassIdentifier`, `m_SourcePrefab`), every `{fileID, guid, type}` reference — in fields, list items and prefab overrides — with its field path and line, and on request scalar values (including string list items and empty `{fileID: 0}` references). The field path is rebuilt from block YAML indentation (`list[0].field`). `OwnerLabel` labels the owner ("`Type @ GameObject`", "`Type «name»`", "Prefab instance X") and gives a key to copy — the type name.

### Missing Scripts (`MissingScriptsCheck`)

Every `m_Script` reference in `.prefab`, `.unity`, `.asset`, `.playable`.

| Category | Severity | Condition |
|---|---|---|
| OK | ok | Script found, class exists |
| Missing Script | error | The script GUID is unknown to the project or the reference is empty on a MonoBehaviour |
| Class not found | error | The script file exists, the class does not (file name ≠ class name, compile error, class missing in a DLL) |

The former class name in the label comes from `m_EditorClassIdentifier` when Unity kept it.

### Broken References (`BrokenReferencesCheck`)

Every `{fileID, guid, type}` reference in prefabs, scenes, assets, materials, animations, controllers etc., except `m_Script`. Categories reflect what the inspector shows:

| Category | Severity | Condition |
|---|---|---|
| OK | ok | The object exists |
| Missing | error | The target file exists, but has no object with this `fileID` — the inspector shows Missing |
| Override without target | warning | A prefab instance override points to an object the source prefab no longer has ("Remove Unused Overrides") |
| None (no asset) | ok | The asset was deleted: the inspector shows None — a legitimate empty value, only the GUID is left in YAML |
| Unparsed | warning | `guid` does not look like a GUID |

The object presence is checked for targets in text YAML. Not checked: sub-objects of imported files (texture sprites, model meshes) and files with prefab instances — Unity computes ids of inherited objects, they are not in the file. Unity built-in resources are considered present.

"Fix" on "Override without target" (`UnusedOverridesFixer`): for every prefab and scene among the findings — the built-in `PrefabUtility.RemoveUnusedOverrides` on all outermost prefab instances in the file, then the file is saved (a closed scene is opened temporarily). Unity cleans an instance as a whole and also removes overrides of properties the source no longer has — slightly wider than the category. Skipped entirely:
- a file with a confirmed deviation of this category: a single override cannot be addressed;
- a file open with unsaved changes (a scene or Prefab Mode): saving would write someone else's edits.

An error in one file is logged to the console and does not stop the others.

### Database GUIDs (`GuidPresetsCheck`)

All asset implementations of `IRecordPreset` (except excluded folders), not only those loaded by the driver: a preset the driver will not load is a finding too.

With the Addressables database driver active (and `ENABLE_ADDRESSABLES`), the database preset rule is checked as well: own Addressables entry (not via a folder — folders are not added to Addressables), exactly one label from `DatabaseSettings.databaseLabels`, the `DatabaseSettings.databaseGroup` group (if set). The rule and the answer come from the database package — `DatabasePresetAddressables.GetState`; the check holds no knowledge of the driver. With the Resources driver only GUIDs are checked.

| Category | Severity | Condition |
|---|---|---|
| OK | ok | The preset has no findings: the GUID is unique and, with the Addressables driver, the rule holds |
| Duplicate GUID | error | Another preset has the same GUID — usually an asset copy (the GUID comes from a field initializer). On database load the record registry keeps the first preset, the preset index — the last one |
| Empty GUID | error | The GUID is not set |
| Not Addressable | error | Addressables driver: the preset is not Addressable — the driver will not load it |
| Via folder | error | Addressables driver: the preset is Addressable only via a folder entry. Not fixed by the button — remove the folder from Addressables manually (it may hold more than the database), then mark the preset |
| No database label | error | Addressables driver: the preset has its own entry, but no database label on it — the driver will not load it |
| Several database labels | error | Addressables driver: the entry carries more than one database label — the driver loads the preset once per label |
| Not in the database group | error | Addressables driver: the database group is set, but the preset entry is in another group |

The target of rule findings is the expected database labels. Fix — the "Fix" button or the "Mark as DatabasePreset" menu item. GUID and rule findings of one preset are separate rows (field `guid` and `Addressables`); a rule violation is one row per preset, the first one in table order (bringing to the rule fixes all at once). Category titles in the report are in Russian: «Не Addressable», «Через папку», «Нет метки базы», «Несколько меток базы», «Не в группе базы».

"Fix" on all rule violations except "Via folder" does the same as the "Mark as DatabasePreset" menu item, with the same code (`DatabasePresetAddressables.MarkAsDatabasePresets`): the preset is brought to the rule as a whole — no entry — one is created in the database group (not set — in the default group); exactly one database label stays on the entry (the first one in `databaseLabels` order among those present, none present — the first database label); the entry is moved to the database group if one is set. Skipped, with the reason in the console summary:
- a preset with a confirmed deviation of this category (the whole file — marking is per asset);
- a preset included in Addressables via a folder: remove the folder from Addressables, otherwise an entry of its own would duplicate the asset in the build.

No database labels, no Addressable Asset Settings, or the database group is set but not found or read-only — nothing is marked, the reason is in the summary.

### Sound Samples (`SoundSamplesCheck`)

`SoundSamplePreset` and `SoundSampleAddressablePreset` presets (via YAML, clips are not loaded).

| Category | Severity | Condition |
|---|---|---|
| OK | ok | All slots have clips |
| No clips | error | `audioClips` is empty — a null clip at runtime |
| Empty slot | error | A slot without a clip (`{fileID: 0}` or empty `m_AssetGUID`) |
| Missing clip | error | The clip GUID has no file |

Clip addressability is checked by "Addressables".

### Network Hosts (`NetworkHostsCheck`)

First — the self-check of the active network driver's connection configuration (`Network.SelfCheckConfiguration`, the `Core/NetworkSystem` README): the core check, then the driver's. The error text is taken from the log: during the call the check listens to `Application.logMessageReceived`. Settings with an error give one finding, `QueryTarget` fields are not checked: there is nothing to compare the hosts with.

Then — every `QueryTarget` field in `.prefab`, `.asset`, `.unity` via YAML, without loading objects:

| Form | How it is found |
|---|---|
| A field in a component or ScriptableObject, including arrays, lists and nested classes | `QueryTarget` field paths — by reflection over the script type, following Unity serialization rules |
| Inside `[SerializeReference]` | The type — from `references.RefIds[i].type`; the path is resolved up to the field holding the `rid` |
| A `…host` override in a prefab instance | The field type — from the source prefab object (`SerializedObject`); if it cannot be determined (an element added in the instance) — by the path matching a `QueryTarget` field of any project type, with a note |

Unity writes an empty host without a value, so a target is detected by its `method` field.

Separately — every connection settings asset of the project (`NetworkSettingsAsset`, except excluded folders): errors of its environments and shared host list (`EnvironmentErrors`, the same inspector box). This shows the assets of inactive drivers: the self-check sees only the active one. Errors of the active asset are then shown twice — in the self-check finding and in the asset finding.

And the platform setting "Allow downloads over HTTP" (`PlayerSettings.insecureHttpOption`; Unity also derives Android cleartext and iOS ATS from it). The network core does not forbid http — the platform decides:

| Setting | Setting finding | Host address `http://…` in a settings asset |
|---|---|---|
| Not allowed | OK | error "http host while http is forbidden" — requests to the host fail |
| Development only | OK | warning "http host while http is development only" — requests fail in a release build |
| Always allowed | warning "Platform allows http" | no findings |

A host disabled in an environment (the "Выкл" checkbox, the `Unity/NetworkSystem` README) gets no requests: its address is skipped by the http check, and an empty address on it is not an environment error.

| Category | Severity | Condition |
|---|---|---|
| OK | ok | The settings self-check passed (one finding with the host list); a settings asset without errors; the platform forbids http at least in release builds; the field's host is in the shared host list |
| Connection settings errors | error | The self-check returned an error or no driver is connected; the details hold the errors from the log |
| Connection settings asset errors | error | The settings asset has environment or shared host list errors |
| Platform allows http | warning | "Allow downloads over HTTP" = Always allowed: plain-text http in release builds too |
| http host while http is forbidden | error | A host address `http://…` while the platform forbids http |
| http host while http is development only | warning | A host address `http://…` while the platform allows http only in development builds |
| Unknown host | error | The host is not in the shared list — the request fails on launch |
| Empty host | warning | No host selected |

The settings finding is attached to the driver selection asset (`DriverConfig`): the check does not know which settings asset the driver uses — its name is in the error text. Fields serialized by Odin and auto-property fields with `[field: SerializeField]` are not seen.

### Self Checks (`SelfChecksCheck`)

Collects the answers of `ISelfCheck` implementations (see "Object self-check"):

| Where | How it is found |
|---|---|
| Types | `TypeCache`: non-abstract MonoBehaviours and ScriptableObjects with `ISelfCheck` |
| `.prefab`, `.asset` | Selected by YAML text: the file contains the script GUID of such a type, or the prefab is nested in or inherits from an already selected one (`m_SourcePrefab`, transitively). Only selected files are loaded; in a prefab every component with `ISelfCheck` is checked, nested instances included |
| Open scenes | Every loaded scene in its current in-memory state, unsaved edits included. Prefab instances in a scene are checked separately from the prefab asset: they have their own overrides. A new scene without a file — the "File" column shows its name marked "not saved", clicking does not navigate |

A prefab open in Prefab Mode is checked from its file on disk: its unsaved edits are not seen. Closed scenes are not checked.

| Category | Severity | Condition |
|---|---|---|
| OK | ok | The self-check returned an empty list (one finding per instance) |
| Error | error | An `Error` issue |
| Warning | warning | A `Warning` issue |
| No context | warning | A `NoContext` issue: the check cannot run without the missing data |
| Exception | error | The self-check threw or returned `null`; the stack trace is in the console |

Owner — "`Type @ path/in/hierarchy`" or "`Type «name»`", owner key — the type name; field — `SelfCheckIssue.Field`, details — the issue message.

### AssetSwap Targets (`AssetSwapTargetsCheck`)

An AssetSwap target is an asset labelled `AssetGroup{N}` for a group from `AssetSwapController.GetGroups` ([AssetSwapSystem](../AssetSwapSystem/README.en.md)). The label is matched exactly: Unity's label search matches by substring. Folders and `.cs` files are not targets, as in AssetSwap itself.

A twin is another asset of exactly the same type in `Resources` folders that is not a swap target. The swap changes only the target, while code that takes the asset by type (`Resources.LoadAll<T>`) may load the twin with the old content.

| Category | Severity | Condition |
|---|---|---|
| OK | ok | The target has no twins; the target is outside `Resources` folders; the target is not a `ScriptableObject` (the reason is in the details) |
| Target twin | error | `Resources` folders hold another asset of the same type that is not labelled as a target of any group. One finding per twin |

- Twins are searched only for `ScriptableObject` targets: for textures, prefabs and the like "the same type in `Resources`" is normal.
- Another swap target (of any group) is not a twin: the swap manages it.
- A twin in an excluded folder is still a finding: it gets into the build. A target in an excluded folder is not checked.
- The finding's file is the target, the owner is its groups (`Comment (AssetGroupN)`), the field and the finding target are the twin's path.
- The search rule is shared with the self-check helper: `SelfCheckResourcesDuplicates.FindOthersInResources`.

### Localization presets (`LocalizationPresetAssets`)

Both localization checks work with a `LocalizationPreset` of any driver — the file one (Naninovel, `Vortex.NaniExtensions.LocalizationSystem`) and the cloud one (Google Sheets, `Vortex.Unity.LocalizationSystem`). Preset types are not referenced: assets are found by class name (`t:LocalizationPreset`) and read via `SerializedObject` — both drivers store data the same way, `localeData[].key` and `localeData[].texts[].language / text`. An asset with the same class name but no `localeData` is skipped. Several presets found — their data is merged.

What is stored in the asset is read: if the asset was not reloaded after the source was edited ("Load data" / "(Nani) Load data"), the checks see old data. Whether the asset matches the Naninovel files is checked by Localization ([DataTestsLocalization](../../NaniExtensions/DataTestsLocalization/README.en.md)).

### Localization Keys (`LocalizationKeysCheck`)

The value of every `[LocalizationKey]` field in `.prefab`, `.unity`, `.asset` must be among the localization preset keys — case-insensitive, like the localization index. Otherwise the game shows `##!key!##`.

| Category | Severity | Condition |
|---|---|---|
| OK | ok | The key exists |
| Key not found | error | No `LocalizationPreset` has the key |

- Key field paths are built by reflection over the owner type (`LocalizationKeyFields`): public and `[SerializeField]` fields, nested `[Serializable]` classes and structs, string arrays and lists (`groups[].keys[]`). The type comes from `m_EditorClassIdentifier` or the script.
- Read are direct component or asset fields, `[SerializeReference]` objects (type from `references.RefIds[i].type`) and prefab instance overrides (the target type comes from the source prefab).
- A key next to `useLocalization: 0` is not checked — the text is shown as is; for overrides the flag override is looked up first, then the value in the source prefab. An empty key is not checked.
- Keys are taken from all project presets, excluded folders included: a preset is a key reference, not a checked file. The finding target is the first preset found.
- Out of model: keys without the attribute (`UIComponent.SetText` with `useLocalization`), keys built in code (prefix + id, `string.Format`), overrides inside `[SerializeReference]` (`managedReferences[…]`).

### Locale Fonts (`LocaleFontsCheck`)

A finding is a "TMP font × locale" pair. Fonts are those referenced by TMP components of prefabs and scenes (`m_fontAsset`). There is no per-language font switching, so any text of any locale may end up in any UI font; knowingly unsuitable pairs (the debug console etc.) are closed with confirmed deviations.

| Category | Severity | Condition |
|---|---|---|
| OK | ok | All locale characters are present |
| Missing characters | error | Locale text characters missing both in the font and its fallbacks (own `fallbackFontAssetTable`, then the global ones from TMP Settings). Details list the characters with codes, sample records and where the font is used |

- A glyph is counted as in a build: a static font — baked characters only; a dynamic one — baked (if the atlas is not cleared on build, `m_ClearDynamicDataOnBuild`) or a glyph in the source font file (`sourceFontFile`, via `FontEngine`). A dynamic font without a source file gives only what stays in the atlas.
- Texts: localization preset records (the locale is the record language; a preset in an excluded folder is skipped) and texts of additional `ILocaleTextSource` sources. Texts of one locale from different sources are merged by its name.
- Whitespace, control and format characters (`ZWSP` etc.) are not checked.
- Each source font file is loaded into `FontEngine` once per run.

**Additional text sources.** Texts the preset does not have (e.g. Naninovel script lines) are added by an `ILocaleTextSource` implementation from any assembly: `Collect(settings, sink)` passes texts to `LocaleTextSink.Add(locale, text, path, key)` and skips excluded folders itself. Implementations are found via `TypeCache`; a public parameterless constructor is required. A source exception aborts the run. Example — `NaniLocaleTextSource` ([DataTestsLocalization](../../NaniExtensions/DataTestsLocalization/README.en.md)).

---

## Contract

### Input
- Project files under `Assets/` (except excluded folders and what Unity does not import: segments starting with `.` or ending with `~`).
- Addressables configuration (for the Addressables checks).
- Open scenes in their current state (for Self Checks).
- AssetSwap groups and target labels on assets (for AssetSwap Targets).
- `LocalizationPreset` assets of any driver and texts of `ILocaleTextSource` sources; TMP fonts and their source files (for the localization checks).

### Output
- The report in the window and in Project Settings; the export file.
- Writes the deviations log and excluded folders (`ProjectSettings/DataTestsSettings.asset`). Project assets are changed only by "Fix".

### Guarantees
- Every checked value gives exactly one finding per violation (or one "OK").
- A canceled run does not change the previous report.
- A report with a finding on an undeclared category is not created (exception in the constructor).
- Fixing never receives confirmed deviations to fix; the check is rerun afterwards.

### Limitations
- Reports do not survive recompilation or editor restart.
- Checks are synchronous; on large projects a run takes time (progress bar with cancel).
- YAML-based checks do not see references created in code, string addresses or assets in `Packages/`.
- Self Checks loads the selected prefabs and assets, so it is slower than YAML checks. The result depends on the open scenes when self-checks take their context from them.
- The localization checks read the saved `LocalizationPreset`: a stale asset gives a stale picture. Locale Fonts does not know which text is shown in which font: it checks all pairs.

---

## Edge cases

| Situation | Behavior |
|---|---|
| The check has not been run | The window and Project Settings show "not run" |
| Two checks with the same `Id` | Exception during check discovery |
| A check returned a report with another `Id` | Exception, the report is not stored |
| Cancel in the progress bar | The run stops, the previous report stays; "Run all" also stops the remaining checks |
| Excluded folders slot is empty or not a folder | Exception on run |
| A confirmed finding no longer occurs | The log entry is marked "possibly stale" with the run date |
| The finding occurs again | The "stale" mark is removed |
| No `ENABLE_ADDRESSABLES` | Addressables checks are not compiled; the framework and other checks work |
| No Addressable Asset Settings | The Addressables check fails with a hint where to create them |
| Database GUIDs: Resources database driver or no `ENABLE_ADDRESSABLES` | Only GUIDs are checked; the rule categories stay empty in the legend |
| Database GUIDs: Addressables driver, no labels set in `DatabaseSettings` | No preset passes: "Not Addressable", "Via folder" or "No database label", target — «метки базы не заданы в DatabaseSettings» (labels not set) |
| Database GUIDs: no database group set in `DatabaseSettings` | The group is not checked — "Not in the database group" never occurs |
| Database GUIDs, "Fix" without database labels, without Addressable Asset Settings, or with the database group not found | Nothing is marked, the reason is in the console summary |
| Database GUIDs: the preset is in Addressables via a folder | "Via folder", not fixed by the button; remove the folder from Addressables, then mark |
| Cancel in the fix progress bar | What was fixed stays, the check is rerun |
| "Fix": the file has a confirmed deviation of the category | The file is skipped entirely, the reason is in the console summary |
| "Fix": the file is open with unsaved changes | The file is skipped, the reason is in the summary |
| Play Mode | The "Fix" button is disabled |
| Network Hosts: no network driver connected or the settings have an error | One "Connection settings errors" finding, `QueryTarget` fields are not checked; settings assets are checked |
| Network Hosts: the settings asset was fixed after a failed driver initialization | Error "reinitialization required": the driver rereads the asset only on initialization (script recompilation) |
| Self Checks: the project has no `ISelfCheck` implementations | Empty report; open scenes count as scanned |
| Self Checks: a self-check threw or returned `null` | "Exception" finding, the stack trace is in the console; the sweep continues |
| Self Checks: a scene with unsaved edits | The in-memory state is checked; saving is up to the user |
| AssetSwap Targets: no groups, or no asset is labelled as a target | Empty report |
| AssetSwap Targets: two assets of one type in `Resources`, both are swap targets | Not twins |
| Localization Keys: `LocalizationPreset` not found | The check fails with a message |
| Presets of both drivers in the project | Keys and texts are merged: a key present only in the inactive driver's preset passes Localization Keys |
| The override target is a nested prefab (`stripped`) | Localization Keys: the key is not checked (the target type is unknown) |
| Locale Fonts: a font refers to itself through fallbacks | The cycle is cut, the character is searched further |
| Locale Fonts: no presets and no text sources | No locales — no font findings |

---

## Public API

| Member | Description |
|---|---|
| `IDataCheck.Id`, `Title`, `Run(settings, progress)` | Check contract |
| `IFixableCheck.CanFix(categoryId)`, `DescribeFix(categoryId)`, `Fix(categoryId, findings, ignored, progress)` | Category fixing |
| `ICheckProgress.Report(info, progress)` | Run step; `true` — canceled |
| `DataTestsController.GetChecks()` / `GetCheck(id)` | Discovered checks |
| `DataTestsController.Run(check)` / `Run<T>()` / `RunAll()` | Run; `Run` returns the report or `null` on cancel |
| `DataTestsController.GetReport(id)` / `GetStatistics(report)` | Last report and its summary with confirmed deviations |
| `DataTestsController.CanFix(id, categoryId)` / `CountFixable(id, categoryId)` / `Fix(id, categoryId)` | Fix a category of the last report and rerun the check |
| `DataTestsController.Ignore(id, finding)` / `Unignore(id, key)` / `IsIgnored(id, finding)` / `GetIgnored()` | Deviations log |
| `DataTestsController.OnReportChanged` / `OnIgnoredChanged` | Events for windows |
| `DataTestsMenu.Root`, `ChecksPriority`, `RunAndShow<T>()` | Menu item for your own check |
| `ProjectFiles.Collect(extensions, settings)` / `IsExcluded(path, settings)` | Project files with exclusions |
| `UnityYamlReader.Read(text, references, onScalar)` / `IsTextYaml(text)` | YAML parsing: documents, references, scalar values |
| `UnityYamlReader.OwnerLabel(doc, gameObjects, scriptNames, out ownerKey)` / `GameObjectNames(docs)` / `FormatPropertyPath(path)` | Owner label and field path for a finding |
| `AssetGuidResolver.TryResolve(guid, out path)` / `IsGuid(value)` | GUID → existing asset path |
| `ISelfCheck.SelfCheck()` | Object self-check; an empty list means OK (editor only) |
| `SelfCheckIssue(field, kind, message)`, `Field`, `Kind`, `Message` | Self-check issue |
| `SelfCheckIssueKind.Error` / `Warning` / `NoContext` | Issue kind |
| `SelfCheckNesting.AddNested(issues, fieldPath, nested)` | Add the issues of a nested `ISelfCheck` with a path prefix |
| `SelfCheckResourcesDuplicates.AddResourcesDuplicates(issues, asset)` / `Check(asset)` | An error when the asset is not the only one of its type in `Resources` folders; `Check` is a ready self-check answer for an asset with no other rules |
| `SelfCheckResourcesDuplicates.FindOthersInResources(assetPath, type)` / `IsInResources(path)` | Other assets of exactly the same type in `Resources` folders; whether a path is inside a `Resources` folder |
| `LocalObjectIds.Get(obj)` | Object id in its file for `FindingLocation.LocalFileId`: an asset or an open scene object |
| `ILocaleTextSource.Collect(settings, sink)` | Additional locale texts source for Locale Fonts |
| `LocaleTextSink.Add(locale, text, path, key)` | Pass a locale text: characters and the first place each occurred |
