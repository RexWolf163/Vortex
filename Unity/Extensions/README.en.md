# Extensions (Unity)

**Namespace:** `Vortex.Unity.Extensions.Abstractions`, `Vortex.Core.Extensions.LogicExtensions` (partial), `Vortex.Unity.Extensions.Editor`
**Assembly:** `ru.vortex.unity.extensions`

## Purpose

Unity extensions for the core: MonoBehaviour singleton abstractions, texture conversion, platform type marking for DeepCopy, editor utilities (asset search, define symbol management, code generation from templates, Odin dropdown).

- `MonoBehaviourSingleton<T>` — MonoBehaviour-based singleton
- `SoData` / `SoDataController` — ScriptableObject abstraction with property reflection
- `TextureExtBase64` — `Texture2D` ↔ Base64 conversion with GZip compression
- `StringExtFile` — data by a string value (base64 or an `rsfile:` file link): bytes, texture, sprite; a file storage with deferred cleanup
- `Vector2Data` (`Vortex.Unity.Extensions.ReactiveValues`) — `ReactiveValue<Vector2>` for Unity vectors
- `SimpleTypeMarkerExtUnity` — partial extension for platform type marker
- `DefineSymbolManager` — automatic define symbol management based on package presence
- VTP Template System — code template generation and deployment

Out of scope: business logic, UI components, system drivers.

## Dependencies

- `Vortex.Core.Extensions` — `SimpleTypeMarker` (partial), `IsNullOrWhitespace`
- `Vortex.Unity.AppSystem` — `TimeController` (deferred calls in `MonoBehaviourSingleton`)
- `Sirenix.OdinInspector` — `[Button]`, `[InfoBox]`, `[TabGroup]`, `ValueDropdownList` (Editor)

---

## Abstractions

### MonoBehaviourSingleton\<T\>

```
MonoBehaviourSingleton<T> : MonoBehaviour
  where T : MonoBehaviourSingleton<T>

  ├── Instance: T (static, protected)     ← lazy via FindAnyObjectByType
  ├── Awake()                             ← SetInstance (Editor: via TimeController.Call(0))
  └── OnDestroy()                         ← _instance = null, TimeController.RemoveCall
```

MonoBehaviour-based singleton. On `Awake`, registers itself as the sole instance. On duplicate creation — `LogError`. When accessing `Instance` before `Awake` — fallback to `FindAnyObjectByType<T>()`.

In the editor, `SetInstance` is executed via `TimeController.Call(0)` — a deferred call on the next frame. This protects against desync during hot Play Mode restart.

### SoData

Abstract `ScriptableObject`. In the editor, provides a `TestFields` button — prints to console the list of read-only public properties suitable for automatic copying to `SystemModel`.

### SoDataController

Static extension class for `SoData`.

| Method | Description |
|--------|-------------|
| `GetPropertiesList()` | Returns `PropertyInfo[]` — public properties without a setter |
| `PrintFields()` | Editor-only: logs property list to console |

---

## CoreExt

### TextureExtBase64

`Texture2D` ↔ Base64 string conversion with optional GZip compression.

**Namespace:** `Vortex.Core.Extensions.LogicExtensions` (partial Core extension).

#### API

| Method | Description |
|--------|-------------|
| `texture.TextureToBase64(encodingRules, compress)` | Encode texture to Base64 string |
| `texture.Base64ToTexture(base64)` | Restore texture from Base64 string |

**`TextureToBase64` parameters:**
- `encodingRules` — format: `PNG`, `JPEGLow` (25%), `JPEGMedium` (50%), `JPEGHigh` (75%), `JPEGMax` (100%). Default: `PNG`
- `compress` — GZip compression of `byte[]` before Base64 conversion. Default: `false`

**`Base64ToTexture`** automatically detects GZip by magic bytes (`0x1F 0x8B`) — no explicit decompression parameter needed.

#### Usage

```csharp
// Without compression
var base64 = texture.TextureToBase64(TextureEncodingRules.JPEGHigh);
targetTexture.Base64ToTexture(base64);

// With compression
var base64 = texture.TextureToBase64(TextureEncodingRules.JPEGHigh, compress: true);
targetTexture.Base64ToTexture(base64); // auto-detects GZip
```

#### Edge Cases

- `texture == null` → `ArgumentNullException`
- `base64` empty or `null` → error log, returns `false`
- `LoadImage` failed to recognize format → error log, returns `false`
- PNG is already compressed — GZip on top yields minimal gain; for JPEG the gain is more noticeable
- Errors are caught with `try/catch` and `Debug.LogError`, no exceptions thrown externally
- base64 parsing is shared (`StringExtFile.TryGetFile`): the method also understands an `rsfile:` file link

### StringExtFile

A single point for data stored as strings (ResourceSync cache, banner records, save previews): value → bytes → texture → sprite; a file storage for images moved out of strings.

**Namespace:** `Vortex.Core.Extensions.LogicExtensions` (partial extension of the Core package).

#### Value forms

- **base64** of bytes (spaces and line breaks inside are allowed, a `data:` prefix is not);
- **file link** `rsfile:<sha256>` — 64 lowercase hex digits; the file is `persistentDataPath/ResourceFiles/<sha256>`. It cannot be mistaken for base64: there is no `:` in the base64 alphabet.

#### API

| Method | Description |
|--------|-------------|
| `value.TryGetFile(out bytes, out error)` | Value → bytes: base64 is decoded, a link reads the file |
| `value.TryGetTexture(out texture, out error, markNonReadable = true)` | Value → a new texture (`TryGetFile` + decoding) |
| `bytes.TryGetTexture(out texture, out error, markNonReadable = true)` | PNG/JPG bytes → a new texture; on failure the created one is destroyed |
| `texture.CreateSprite()` | Sprite over the whole texture: center, 100 pixels per unit, `FullRect`; texture wrap mode `Clamp` |
| `bytes.PutFile()` | Put bytes into the storage → an `rsfile:<sha256>` link |
| `StringExtFile.RegisterLinkSource(owner, source)` | Register a link source: a function that returns all live values of the owner at cleanup time. A repeated owner is an error log and an exception |
| `StringExtFile.CleanFiles()` | Delete files no registered source refers to; returns the number deleted. A source failure is an error log naming the owner, no cleanup, 0 |
| `StringExtFile.CleanFiles(values)` | Delete files none of the given values refers to (the registry is ignored); returns the number deleted |
| `value.IsFileLink()` | The value is a file link (by scheme) |

#### Rules

- An expected failure (empty, not base64, no file, not PNG/JPG) is `false` with a reason. Read and write methods do not log; only `RegisterLinkSource` (repeated owner) and `CleanFiles()` (source failure) write to the log.
- The texture and sprite belong to the caller: destroy the sprite, then the texture. `markNonReadable = true` saves memory but the texture cannot be re-encoded (`TextureToBase64`).
- `PutFile`: the name is the SHA-256 of the content, identical bytes share one file; an existing file is never overwritten; writes go through `<hash>.tmp`. A write failure is an exception to the caller.
- **File lifetime is defined by link sources.** A file lives while at least one registered source refers to it. Whoever puts files via `PutFile` and keeps links to them must register a source — otherwise cleanup deletes their files. Current sources: ResourceSync (provider entries), the banners package (manifest files).
- Register in `BeforeSceneLoad` (not `SubsystemRegistration`: the registry is reset there) and before the first cleanup. A source only reads: do not call storage methods from it (`CleanFiles()` from a source is infinite recursion).
- `CleanFiles()` enumerates each source fully inside its own `try`: an exception or `null` instead of a set means no cleanup. Precondition — the data of all sources is readable; ResourceSync runs it when the cache is ready at startup. An empty registry deletes everything.
- `CleanFiles(values)` looks for links inside strings (including serialized dictionaries) and deletes everything else in the folder, including leftover `.tmp` — bypassing the registry, including other owners' files.
- A link with an invalid name is never turned into a path: files outside the storage folder are not read.
- WebGL: after writes and deletes — `FS.syncfs` (`CoreExt/Plugins/WebGL/VortexFilesSync.jslib`); reads are synchronous from the mounted `persistentDataPath`.
- Synchronous, main thread.

#### Usage

```csharp
if (value.TryGetTexture(out var texture, out var error))
    sprite = texture.CreateSprite();       // owned by the caller
else
    Debug.LogWarning(error);

var link = bytes.PutFile();               // "rsfile:<sha256>" — into the entry instead of base64

// The link owner — in bootstrap, before the first cleanup
StringExtFile.RegisterLinkSource("MyPackage", () => CollectMyLinks());
```

### TextureEncodingRules

```csharp
enum TextureEncodingRules { PNG, JPEGLow, JPEGMedium, JPEGHigh, JPEGMax }
```

### SimpleTypeMarkerExtUnity

Partial extension of `SimpleTypeMarker` from Core. Adds `UnityEngine.Object` as a platform primitive — all descendants (`GameObject`, `Sprite`, `Material`, ...) are not cloned in `DeepCopy`, but passed by reference.

---

## Editor

### AssetFinder

Asset search utility via `AssetDatabase`. Namespace is `Vortex.Unity.EditorTools` (not `Vortex.Unity.Extensions.Editor`).

| Method | Description |
|--------|-------------|
| `FindAssets<T>(params string[] searchInFolders)` | All assets of type `T` in the project (or in specified folders) |
| `FindAsset<T>(params string[] searchInFolders)` | First asset of type `T` or `null` |

### AssetDatabaseExt

Namespace is `Vortex.Unity.Extensions`. Provides `GetSingletonAsset<T>(bool canBeChildren = true)` — finds the single instance of an asset of type `T` in the project (runtime via `Resources.LoadAll`). Logs an error on multiplicity.

### AnimatorExt

Namespace is `Vortex.Unity.Extensions.Editor.Misc`. Extension methods for `Animator`: `GetAnimatorParameters<T>()`, `GetAnimatorTriggers()` — extract animator parameter / trigger names.

### MenuConfigSearchController

Navigation utility for ScriptableObject assets: `Selection.activeObject` + `PingObject`. Used in `Vortex/Configs/*` menu items.

### DefineSymbolManager

Automatic compilation define symbol management based on package presence in the project.

#### Architecture

```
DefineSymbolManager (static, Editor-only)
  ├── [InitializeOnLoadMethod] Run()        ← subscribes to Events.registeringPackages
  ├── [DidReloadScripts] OnScriptsReloaded  ← rescan
  └── UpdateDefineSymbols()                 ← Client.List → INeedPackage → PlayerSettings

INeedPackage (interface)
  ├── GetPackageName()   → "com.unity.addressables"
  └── GetDefineString()  → "ENABLE_ADDRESSABLES"

AddressablesPreBuildProcessor (IPreprocessBuildWithReport)
  └── OnPreprocessBuild() → UpdateDefineSymbols() + wait for completion (up to 2 sec)
```

Scans all `INeedPackage` implementations via reflection. For each, checks package presence in `Client.List()`. If present — adds the define symbol; if absent — removes it. Applied to current and Standalone platforms.

#### INeedPackage

Interface for declaring a package dependency:

```csharp
public class MyPackageDependency : INeedPackage
{
    public string GetPackageName() => "com.unity.addressables";
    public string GetDefineString() => "ENABLE_ADDRESSABLES";
}
```

### RichTextHelpBox

`EditorGUI.HelpBox` with Rich Text support (`<b>`, `<color>`, `<i>`).

| Method | Description |
|--------|-------------|
| `Create(Rect, string, MessageType)` | HelpBox in specified Rect |
| `Create(string, MessageType, int height)` | HelpBox via `EditorGUILayout` |

### OdinDropdownTool

Wrapper over `OdinSelector<T>` for drawing dropdown fields in custom Inspectors. Requires Odin Inspector.

| Method | Description |
|--------|-------------|
| `DropdownSelector<T>(value, items)` | Dropdown from `IEnumerable<T>` |
| `DropdownSelector<T>(label, value, dropItems, out rect)` | Dropdown from `ValueDropdownList<T>` with label and output Rect |

### DropDawnHandler

Utilities for building `ValueDropdownList` via reflection.

| Method | Description |
|--------|-------------|
| `GetTypesNameList<T>()` | All types implementing `T` (interface or class) as `ValueDropdownList<string>` by `AssemblyQualifiedName` |
| `GetScenes()` | Scenes from Build Settings as `ValueDropdownList<string>` |

---

## Editor/Templates — VTP Template System

Code generation system from `.vtp` text templates.

### .vtp Format

UTF-8 text file. Files are separated by markers:

```
//---{path/FileName.cs}---
file contents...

//---{another/File.cs}---
contents...
```

Placeholders: `{!Key!}` — replaced with values from the substitution dictionary.

### VtpTemplateGenerator

| Method | Description |
|--------|-------------|
| `Generate(templatePath, outputFolder, substitutions)` | Deploy `.vtp` template into files with substitutions |
| `CreateTemplateFromFolder(sourceFolder, outputPath, replacements)` | Create `.vtp` template from a folder with `.cs` files |

### VtpTemplateCreatorWindow

Editor window for creating `.vtp` templates from folders. Menu: **Assets → Vortex → Template Generator**.

- Source folder selection
- Reverse substitution setup (value → placeholder)
- Generates `.vtp` + `TemplateMenu.cs` (context menu script)

### VtpGeneratorWindow

Editor window for deploying templates. Enter class name → substitutes `{!ClassName!}` → generates files.

### Template Context Menus

Each template gets an auto-generated `*TemplateMenu.cs` with a menu item at **Assets → Create → Vortex Templates → {Name}**.

---

## Edge Cases

| Situation | Behavior |
|-----------|----------|
| Two `MonoBehaviourSingleton<T>` on scene | Second logs `LogError`, overwrites `_instance` |
| `Instance` before `Awake` | Fallback to `FindAnyObjectByType` |
| `TextureToBase64` with `compress: true` for PNG | Works, but minimal gain (PNG is already compressed) |
| `Base64ToTexture` with uncompressed data | GZip auto-detect doesn't trigger, data passed to `LoadImage` as-is |
| `DefineSymbolManager` — package removed | Define symbol automatically removed on next scan |
| `DefineSymbolManager` — no `INeedPackage` implementations | Nothing happens |
| VTP template without `//---{...}---` markers | Console warning, no files created |
| VTP placeholder `{!Key!}` missing from dictionary | Console warning, placeholder left as-is |
