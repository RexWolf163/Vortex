# SaveNameGeneratorSystem

**Namespace:** `Vortex.Sdk.SaveNameGeneratorSystem`, `.Config`, `.Logics`, `.Buffer`, `.Handlers`
**Assembly:** `ru.vortex.sdk.savenamegenerator`
**Naninovel extension:** `Vortex.NaniExtensions.SaveNameGeneratorSystem`, assembly `ru.vortex.nani.savenamegenerator` (`Vortex/NaniExtensions/SaveNameGeneratorSystem/`)

## Activation

The package is enabled through `SdkSettingsSystem`:

- Toggle: `saveNameGeneratorSdk` in the `SdkSettings` asset inspector (off by default)
- Define symbol: `USING_VORTEX_SAVE_NAME_GENERATOR`
- Menu: `Tools → Vortex → Configs → SDK Settings`

The package asmdef has `defineConstraints: ["USING_VORTEX_SAVE_NAME_GENERATOR"]`. The Naninovel extension compiles only with both defines — `USING_VORTEX_SAVE_NAME_GENERATOR` and `USING_NANINOVELL` — so each package can be turned off independently. Activation canon: `Vortex/Sdk/SdkSettingsSystem/README.en.md`.

After the toggle is on and scripts recompile, the settings asset `Assets/Resources/Settings/SaveNameGeneratorSettings.asset` is created by the Core Assets controller: on domain reload when auto mode is on, otherwise via `Tools → Vortex → Debug → Check Core Assets`.

## Purpose

A save name string built from a set of conditions and written into a summary meta block (`SaveSummary.Meta`). The conditions are logics in the settings asset, listed in descending priority: the name comes from the first one that returns a non-empty string; if none answers, the default name from the asset is used.

Features:
- Logic list in the inspector (`[SerializeReference]`), list order is priority
- Default name and meta block key in the asset
- Written on every save request (`SaveController.OnSaveRequest`) — save points need not know about the generator
- The name is a snapshot of the request moment, even if the save executes later from the queue
- Buffer logic: the string is set by the layout through a handler on enable, or by code
- Naninovel logic: name from the playing script through a pattern
- Custom logics — subclasses of `SaveNameLogic`

Out of scope:
- Displaying and localizing the name — the summary reader (save list UI)
- Save kind (`auto` / `manual`) — SaveLoad package, meta block `kind`. The reader derives a title from the kind when the name is the default one
- The name passed to `SaveController.Save(name)` — the package does not change it
- Which name is active at save time when several buffer handlers exist — the layout (see [Name buffer](#name-buffer))

## Dependencies

### Core
- `Vortex.Core.SaveSystem.Bus` — `SaveController` (`OnSaveRequest`, `AddMeta`)
- `Vortex.Core.SaveSystem.Abstraction` — `SaveSummary` (`GetMeta`)
- `Vortex.Core.System` — transitively, base bus types

### Unity
- `Vortex.Unity.CoreAssetsSystem` — `ICoreAsset` (settings asset auto-creation)
- `Vortex.Unity.UI.UIComponents` — `UIComponent` (`SaveSlotNameView`)
- `Vortex.Unity.EditorTools.Attributes` — `[ClassFilter]`, `[AutoLink]` (`SaveSlotNameView`)

### Sdk
- `Vortex.Sdk.Core.GameCore` — `GameController.OnGameStateChanged`, `GameStates` (buffer reset)
- `Vortex.Sdk.UIs.SaveLoad.Models` — `SaveSlotData` (`SaveSlotNameView`, only with `USING_VORTEX_SAVE_LOAD_WRAPPER`)
- `Vortex.Sdk.SdkSettingsSystem` — partial `SdkSettings` (activation toggle)

### Naninovel extension
- `Vortex.NaniExtensions.Core` — `NaniWrapper` (`NaniIsPlaying`, `ScriptPlayer`)
- Naninovel Runtime — `Engine.Initialized`, `IScriptPlayer.PlayedScript`

## Usage

### Setup

1. Turn the toggle on in `SdkSettings`, wait for recompilation and asset creation.
2. In `SaveNameGeneratorSettings`:
   - `metaKey` — meta block key (`saveName` by default);
   - `defaultName` — name when no logic answered; empty — the meta block is not written in that case;
   - `logics` — logics top to bottom in descending priority.

Example list: `NaniScriptSaveNameLogic` → `BufferSaveNameLogic`, default name `Game`. A script is playing — name from it; otherwise — name from the buffer; buffer empty — `Game`.

### Reading the name

```csharp
SaveSummary summary = ...;
string name = SaveNameGenerator.GetName(summary);   // null — no meta block (save written without the generator)
string kind = SaveKindController.GetKind(summary);  // SaveLoad package: auto / manual / null
```

The default name is a signal to the reader: derive the title from the save kind (meta block `kind`).

`SaveNameGenerator.MetaKey` — the meta block key from the asset (null — no asset), e.g. for a `SaveListView` filter.

### Name in a save list slot

`SaveSlotNameView` — on the slot prefab (or on the selected save panel) next to `SaveView`: a reference to the `IDataStorage` source (`[AutoLink]`), a `UIComponent` for the text. The name is shown as is. It reads `SaveSlotData` from the storage on enable and on link change, like `SaveView`. No slot data, no meta block or no settings asset — empty text. Compiles only with the SaveLoad package enabled (`USING_VORTEX_SAVE_LOAD_WRAPPER`).

### Name buffer

A handler on a layout object sets the name when it is enabled:

```
"Harbor" location panel
└── SaveNameBufferHandler   saveName = "Harbor"
```

From code:

```csharp
SaveNameBuffer.Set("Arena");   // null or empty — clear the name
string current = SaveNameBuffer.Value;
```

A handler subclass changes the string source:

```csharp
public class LocationSaveNameHandler : SaveNameBufferHandler
{
    [SerializeField] private LocationView location;

    protected override string GetName() => location.Title;
}
```

The buffer is a single string, "last write wins": it has no owner, priority or stack. Which name is active at a given moment is decided by the layout — by the order in which handlers are enabled. Disabling a handler does not touch the buffer. The buffer is reset at the session boundary (the game switching to `GameStates.Loading` — new game and save load).

### Naninovel logic

`NaniScriptSaveNameLogic` — field `pattern` (`Nani_{0}` by default), `{0}` is the resource path of the playing script (`Quests/Intro` → `Nani_Quests/Intro`). The logic applies when Naninovel is playing (`NaniWrapper.NaniIsPlaying()`: the player is playing, a choice is visible, or a script start is in progress) and there is a current script.

### Custom logic

```csharp
[Serializable]
public sealed class DifficultySaveNameLogic : SaveNameLogic
{
    [SerializeField] private string pattern = "{0}";

    // null or empty — not applicable, the next logic is asked
    public override string GetName() =>
        Difficulty.IsSet ? string.Format(pattern, Difficulty.Current) : null;
}
```

A logic is called synchronously inside `SaveController.Save` — calling `Save` from it is not allowed (the request is rejected with an error in the log). A logic keeps no state between calls: it reads everything it needs at call time.

## Architecture

```
Vortex/Sdk/SaveNameGeneratorSystem/
├── SaveNameGenerator.cs                    ← static controller: OnSaveRequest subscription, Generate, GetName
├── Config/
│   └── SaveNameGeneratorSettings.cs        ← asset (ICoreAsset): metaKey, defaultName, logics
├── Logics/
│   ├── SaveNameLogic.cs                    ← logic base: GetName() → string or null
│   └── BufferSaveNameLogic.cs              ← name from the buffer
├── Buffer/
│   └── SaveNameBuffer.cs                   ← static buffer string, reset at the session boundary
├── Handlers/
│   └── SaveNameBufferHandler.cs            ← writes the buffer on OnEnable, inheritable
├── Views/
│   └── SaveSlotNameView.cs                 ← save name in a list slot (under USING_VORTEX_SAVE_LOAD_WRAPPER)
├── DefineSettings/
│   ├── SdkSettings.SaveNameGenerator.cs    ← SdkSettings partial (toggle)
│   └── sdk.settings.system.ext.asmref
└── ru.vortex.sdk.savenamegenerator.asmdef

Vortex/NaniExtensions/SaveNameGeneratorSystem/
├── NaniScriptSaveNameLogic.cs              ← name from the playing script
└── ru.vortex.nani.savenamegenerator.asmdef ← generator and Naninovel defines
```

Write flow:

```
SaveController.Save(name)
  └── OnSaveRequest (synchronous, before the queue)
        └── SaveNameGenerator.AddName
              ├── no asset / empty key → error in the log, return
              ├── Generate(): logics[0..n] → first non-empty string, otherwise defaultName
              └── non-empty result → SaveController.AddMeta(metaKey, name)   ← request metadata
```

## Components

| Class | Type | Purpose |
|-------|------|---------|
| `SaveNameGenerator` | `static class` | `[RuntimeInitializeOnLoadMethod]` subscription to `SaveController.OnSaveRequest`. `Generate()` — name for the current moment (null — no asset). `GetName(SaveSummary)` — name from a summary. `MetaKey` — key from the asset. The asset is loaded from `Resources/Settings` and cached |
| `SaveNameGeneratorSettings` | `ScriptableObject`, `ICoreAsset` | `MetaKey`, `DefaultName`, `Logics` (`IReadOnlyList<SaveNameLogic>`) |
| `SaveNameLogic` | `abstract class`, `[Serializable]` | `GetName()` → string or null/empty (not applicable) |
| `BufferSaveNameLogic` | `SaveNameLogic` | `SaveNameBuffer.Value` |
| `NaniScriptSaveNameLogic` | `SaveNameLogic` | `string.Format(pattern, PlayedScript.Path)` while Naninovel is playing; otherwise null |
| `SaveNameBuffer` | `static class` | `Value`, `Set(string)`. Reset before the first scene loads (`SubsystemRegistration`) and when the game switches to `GameStates.Loading` |
| `SaveNameBufferHandler` | `MonoBehaviour` | `saveName`; `OnEnable` → `SaveNameBuffer.Set(GetName())`. `protected virtual GetName()` and `OnEnable` are the extension points |
| `SaveSlotNameView` | `MonoBehaviour` | Save name from the storage's `SaveSlotData` → `UIComponent.SetText` as is; subscribed to `IDataStorage.OnUpdateLink`, clears the text on disable. Under `#if USING_VORTEX_SAVE_LOAD_WRAPPER` |
| `SdkSettings` (partial) | — | Field `saveNameGeneratorSdk` with `[DefineSymbol("USING_VORTEX_SAVE_NAME_GENERATOR")]` |

## Contract

### Input
- Save request — `SaveController.Save` from any save point
- Logics and their order, default name, key — the `SaveNameGeneratorSettings` asset
- Buffer name — `SaveNameBufferHandler` (layout) or `SaveNameBuffer.Set` (code)

### Output
- Meta block `metaKey` in the save summary with the name as its value
- `SaveNameGenerator.GetName(summary)` — reading

### Responsibility
| Who | Responsible for |
|-----|-----------------|
| Package | asking the logics by priority and writing the result into the meta block |
| Logic | what it returns and its applicability signal (null / empty) |
| Layout | buffer content: placement of handlers and the order they are enabled |
| Summary reader | displaying and localizing the name, deriving a title from the save kind when the name is the default one |

### Guarantees
- Logics are asked strictly in list order; the first non-empty string is taken
- The name is a snapshot of the request moment: it is written into the request metadata and travels with the operation through the `SaveController` queue
- An exception in a logic does not break the save: error in the log, the next logic is asked; `OnSaveRequest` handlers are isolated by `SaveController` itself
- Subscription is idempotent (`-=`/`+=`)
- The buffer is empty at application start (including with domain reload disabled) and after every session boundary
- Values are written as is: whether it is a literal or a localization key is the reader's decision

### Limitations
- The meta block key is set in the asset: after changing it, names of older saves are not readable under the new key (`GetName` returns null)
- There is no meta block switch in `SaveSettings` — the block is always written when the name is non-empty
- Logics are called synchronously in the `SaveController.Save` stack: `Save` from a logic is rejected, long work in a logic delays the save point
- The package does not change `SaveSummary.Name` — the name passed to `Save` stays as is

## Edge cases

| Situation | Behavior |
|-----------|----------|
| No settings asset | Error in the log on every save, the save is written without a name; `Generate` and `MetaKey` return null |
| Empty `metaKey` | Error in the log on every save, the save is written without a name |
| No logic answered, `defaultName` empty | The meta block is not written |
| Empty entry in the logic list (empty slot, logic type lost after its assembly was disabled) | Error in the log with the entry index, the next logic is asked |
| Exception in a logic | Error in the log with the logic type and stack, the next logic is asked |
| Pending saves of the same slot merged in the queue | Name from the last request, like other meta blocks |
| Save request rejected (a load is running or pending) | `OnSaveRequest` is not raised, logics are not called |
| Save written without the generator | `GetName` returns null; `SaveSlotNameView` shows empty text |
| SaveLoad package disabled | `SaveSlotNameView` does not compile; the rest of the package works |
| Several buffer handlers enabled in the same frame | The last one enabled wins; Unity does not guarantee `OnEnable` order between them. By design — handled by the layout |
| Buffer handler disabled | The buffer does not change: the name stays until the next handler is enabled or a reset; the buffer does not fall back to the outer context's name. By design |
| Handler stays enabled across a save load | After the reset on `Loading` it does not set its name again — until it is re-enabled the save gets a name from the next logics or the default. By design — handled by the layout |
| Saving while a new Naninovel script loads through the start gate | Naninovel counts as playing while the current script is still the previous one — the name comes from the previous script. By design |
| Naninovel engine not initialized (menu before the first game) | `NaniScriptSaveNameLogic` does not apply |
| No current script (after a new game) | `NaniScriptSaveNameLogic` does not apply |
| Broken `pattern` (`string.Format` throws) | Same as an exception in a logic: error in the log, the next logic is asked |
