# GallerySystem

**Package:** SDK gallery contract + Unity pool widget

| Part | Namespace | Assembly |
|---|---|---|
| Contract | `Vortex.Sdk.GallerySystem.*` | `ru.vortex.sdk.gallery` |
| Widget | `Vortex.Sdk.GallerySystem.View.*` | `ru.vortex.sdk.gallery.view` |
| Build settings | `Vortex.Sdk.GallerySystem.View.Config.*` | `ru.vortex.sdk.gallery.view` |

All live under `Assets/Vortex/Sdk/GallerySystem/` — the contract and comparers at the root, the pool widget and the card widget under `View/`, the settings asset under `View/Config/`.

---

## Purpose

Universal gallery pool: the SDK part defines the `IGalleryEntry` contract and the `IGalleryEntryComparer` sorter extension point; the Unity part provides the `GalleryView` widget, which collects records from `Database`, filters and sorts them, and populates a `Pool` from `Vortex.Unity.UI.PoolSystem`, plus a ready-made card widget, `GalleryCardView`. Unlocking is out of scope — mark status is managed externally via `RecordMarksBus`; the package only reads.

Features:

- Thin contract with five members: `GuidPreset`, `Icon`, `Name`, `Show()`, `Hide()`.
- Synchronous `Show`/`Hide` — async work (asset loading, script playback) is the implementation's responsibility.
- Inspector-configurable "single gallery scene": mark set, allowed/denied types, denied guids, icon overrides, sorter, locked mode.
- Build-level setting `GallerySettings`: the "Open gallery" toggle — every card is unlocked regardless of marks. For moderator and premium editions — an asset variant via `AssetSwapSystem`.
- Focus and Show are decoupled: Focus updates the selected-guid reactive and the static "last viewed" memory; Show is invoked by the card itself.
- Ready-made card widget `GalleryCardView`: preview, tweeners for the locked and selected states, `Show()` and `SetFocus()` binding points for the prefab's buttons.
- External positioner `Open(guid)` — for search/navigation mechanics.
- Empty-pool stub via `TweenerHub` (Vortex-native, optional).
- `GalleryView` inspector dropdowns use Vortex-native `[ValueSelector]`, no Odin. `GallerySettings` uses Odin (`[LabelText]`, the `[ToggleButton]` drawer).

Out of scope:

- Storing "unlocked" facts — handled by `RecordMarksSystem`. The package never writes marks; the `GallerySettings` toggle overrides them on read only.
- Displaying the actual card content (fullscreen viewer, nani script) — that's the `Show()` implementation in the supplier package's model.
- Card search mechanics — consumers use `Open(guid)` and `LastViewedGuid`, but the semantics are up to them.
- Heavy asset loading — on consumers (sprite cards via `AssetHandle<Sprite>`, stories via a `Naninovel.Script` path).
- Choosing the build edition — `GallerySettings` is swapped by `AssetSwapSystem`, by hand or from a build script.

---

## Dependencies

| Dependency | Part | Purpose |
|-------------|---|-----------|
| `Vortex.Core.LocalizationSystem` (`StringExt.TryTranslate`) | SDK | Used by `GalleryEntrySortByLocalizedName` |
| `Vortex.Core.DatabaseSystem` (`Database.GetRecords`) | View | Model source |
| `Vortex.Sdk.RecordMarksSystem` (`RecordMarksBus`, `RecordMarksSettings`) | View | Reading mark status + editor dropdown of available marks |
| `Vortex.Core.Extensions.ReactiveValues` (`StringData`, `BoolData`) | View | Reactives for highlight and locked state |
| `Vortex.Core.System.Abstractions` (`IDataStorage`) | View | Data source of `GalleryCardView` (usually `PoolItem`) |
| `Vortex.Unity.DatabaseSystem.Attributes` (`DbRecord`) | View | Dropdowns for `deniedGuids` and `iconOverrides` |
| `Vortex.Unity.EditorTools.Attributes` (`ValueSelector`, `AutoLink`, `ClassFilter`, `ToggleButton`) | View | Inspector dropdowns, auto-binding, settings toggle |
| `Vortex.Unity.UI.PoolSystem` (`Pool`, `PoolItem`) | View | Pool machinery |
| `Vortex.Unity.UI.TweenerSystem` (`TweenerHub`) | View | Empty-pool stub, card states |
| `Vortex.Unity.UI.UIComponents` (`UIComponent`) | View | Card preview |
| `Vortex.Unity.CoreAssetsSystem` (`ICoreAsset`) | View | Auto-creates `GallerySettings` in `Resources/Settings/` |
| Sirenix Odin Inspector | View | `[LabelText]` and the `[ToggleButton]` drawer in `GallerySettings` |
| Unity Engine | both | `Sprite`, `MonoBehaviour`, `ScriptableObject` |

---

## Configuration

### `GalleryView` inspector

| Field | Description |
|---|---|
| `marks` | One or more mark names from `RecordMarksSettings`. A card is unlocked if at least one of these marks tags its guid. Empty — every card is locked (unless `GallerySettings` opens the gallery). |
| `allowedTypes` | Whitelist of FullNames of `IGalleryEntry` implementations. Empty — all allowed. |
| `deniedTypes` | Blacklist of FullNames. |
| `deniedGuids` | Explicit guid exclusions. |
| `lockedMode` | `Hide` — locked cards absent from pool; `ShowAsLocked` — in pool with `isLocked=true`. When `GallerySettings` opens the gallery there are no locked cards and the mode has no effect. |
| `sorter` | FullName of an `IGalleryEntryComparer` implementation or `None` (`GalleryView.NoSorter`, the default) — no sorting (Database order, not guaranteed stable). Empty — not configured: `[NULL]` in the inspector, a warning on pool build, no sorting. |
| `resetSelectionWhenLastViewedAbsent` | Reset the highlight to `null` when the last-viewed card is not in the current pool. On by default; off — the highlight keeps its previous value. |
| `iconOverrides` | List of `(guid, Sprite)` — replace the model's icon for a specific scene. |
| `pool` | `Pool` from `Vortex.Unity.UI.PoolSystem`. |
| `stubTweener` | Optional `TweenerHub`. Forward on empty pool, Back on non-empty. |

Before use — add the required mark names to `RecordMarksSettings` (`Tools → Vortex → Record Marks → Settings`) in `slotMarks[]` (per-slot) or `globalMarks[]` (per-account).

### `GallerySettings` — build-level settings

A ScriptableObject at `Assets/Resources/Settings/GallerySettings.asset`. Implements `ICoreAsset` — created automatically (`Tools → Vortex → Debug → Check Core Assets`, or on domain reload when auto-mode is on). Manual creation — `Create → Vortex → Settings → Gallery`. Read from `Resources` at `Settings/GallerySettings`.

| Field | Description |
|---|---|
| `openGallery` ("Open gallery") | Every card in every `GalleryView` is unlocked, regardless of `marks` and `RecordMarksSystem` marks. Off by default. |

The override is read-only: `GalleryView` treats the card as unlocked but writes no marks. A build with the toggle off sees the locks from the saved marks again, and the player's saves are untouched.

Build editions (moderator, premium with pre-unlocked art) get their own asset variant via `AssetSwapSystem`:

1. `Project Settings → Vortex/AssetSwap`: select `Resources/Settings/GallerySettings.asset` and attach it to a group as a target (`New Group` or `Add label to Selected`).
2. Put copies of the asset with the same file name into Editor folders — e.g. `Assets/Editor/AssetSwapVariants/<group>/Variant1/GallerySettings.asset` (toggle off) and `…/Variant2/GallerySettings.asset` (toggle on), attach each to its variant (`Add Variant` / `Add label`).
3. `Validate`, then `Apply` the required variant before the build. From an external builder — `AssetSwapController.ApplyFromCommandLine -assetSwap <group>:<variant>`.

The asset GUID does not change on swap — references and `Resources.Load` keep working.

### Consumer model (example)

```csharp
public class MyCardModel : Record, IGalleryEntry
{
    // GuidPreset, Name, Description and Icon already exist on Record — do not redeclare them.
    // Own data — a public property with an internal setter, named like the preset's property:
    // RecordPreset<T>.GetData() copies it by name with the shared ObjectExtCopy.CopyFrom,
    // it never calls a model's own CopyFrom.
    public string ContentPath { get; internal set; }

    // The catalogue is static — nothing goes into the save. "Unlocked" lives in RecordMarksSystem.
    public override string GetDataForSave() => null;
    public override void LoadFromSaveData(string data) { }

    public void Show() { /* your viewer */ }
    public void Hide() { /* your closer */ }
}

public class MyCardPreset : RecordPreset<MyCardModel>
{
    [SerializeField] private string contentPath;
    public string ContentPath => contentPath;   // same name as the model's property
}
```

The preset is a singleton Database record (Addressable with the database label). `GalleryView` in the scene picks up the model through Database — no manual registration. Ready-made suppliers — `GallerySpritesSystem` (art) and `GalleryStoriesSystem` (nani scripts).

---

## Architecture

```
[SDK part]
    IGalleryEntry            — single-item contract
    IGalleryEntryComparer    — sorter marker
    Comparers/               — built-in comparers

[View part]
    GallerySettings (SO, Resources/Settings) — build-level "Open gallery" toggle

    GalleryView (MonoBehaviour)
        │
        ├── OnEnable → RefreshPool (or on RecordMarksBus.OnReady if the bus is not ready yet)
        │       │
        │       ├─→ Database.GetRecords(typeof(IGalleryEntry))
        │       │
        │       ├─→ GallerySettings.OpenGallery — is the whole gallery open
        │       │
        │       ├─→ filter (allowedTypes ∩ ¬deniedTypes ∩ ¬deniedGuids ∩ (OpenGallery ∪ marks) ∩ lockedMode)
        │       │
        │       ├─→ sort (IGalleryEntryComparer or none)
        │       │
        │       ├─→ if empty: stubTweener.Forward()
        │       │
        │       └─→ pool.AddItem(preview, isLocked, selectedGuid, entry, callbacks) × N
        │
        ├── HandleFocus(guid) — updates selectedGuid + LastViewedGuid
        │
        ├── HandleShow(guid)  — extension point for subclasses (default no-op)
        │
        └── Open(guid)        — external positioner

    GalleryCardView (MonoBehaviour, on the card prefab)
        ├── OnEnable / IDataStorage.OnUpdateLink → Relink: reads the 5 data-array components
        ├── isLocked     → lockedTweener   (Forward — locked, Back — unlocked)
        ├── selectedGuid → selectedTweener (Forward — guid matches entry.GuidPreset)
        ├── Show()      → entry.Show() + callbacks.OnShow()
        └── SetFocus()  → callbacks.OnFocus()
```

---

## Contract (SDK)

### `IGalleryEntry`

```csharp
public interface IGalleryEntry
{
    string GuidPreset { get; }   // from RecordPreset<T>.GuidPreset
    Sprite Icon { get; }         // from RecordPreset<T>.Icon
    string Name { get; }         // from RecordPreset<T>.Name (raw, pre-localization)
    void Show();
    void Hide();
}
```

- Implement **on the Record model**, not on the ScriptableObject preset: `Database.GetRecords(typeof(IGalleryEntry))` returns models.
- Model must have `RecordType == Singleton` — `Database.GetRecords` only enumerates singletons.
- `Show`/`Hide` are synchronous. If the implementation kicks off async work, it owns its lifecycle.
- Implementations **must not** touch `RecordMarksBus` — mark status is managed externally.

### `IGalleryEntryComparer`

```csharp
public interface IGalleryEntryComparer : IComparer<IGalleryEntry> { }
```

Empty marker over `IComparer<IGalleryEntry>`. Any class implementing it automatically appears in the `sorter` dropdown of `GalleryView`. Without the marker, the reflection scan would have to inspect generic type arguments and risk pulling in system types.

### Built-in comparers

- **`GalleryEntrySortByRawName`** — `string.Compare(x.Name, y.Name, InvariantCultureIgnoreCase)`. Order stays stable across user locales.
- **`GalleryEntrySortByLocalizedName`** — `x.Name.TryTranslate()` vs `y.Name.TryTranslate()`, `CurrentCultureIgnoreCase`. Degrades to raw order when a key has no translation.

Consumer packages can add their own comparers — they show up in the dropdown automatically.

---

## Widget API

### Public

```csharp
public void Open(string guid);
public static string LastViewedGuid { get; }
```

- `Open(guid)` — sets focus on the given card if it is in the current pool. Warning + no-op if missing.
- `LastViewedGuid` — session-static, shared across all instances. Written on Focus and Open, persists until app restart (not serialized).

### Subclassing

`HandleShow(string guid)` is `protected virtual`. Override it to react to a card's Show event on the surrounding UI, after the card has invoked its own `entry.Show()` and `callbacks.OnShow()`.

### `GallerySettings`

```csharp
public bool OpenGallery { get; }   // the "Open gallery" toggle
```

---

## Card prefab

The card prefab goes into the `preset` field (the `PoolItem` at the prefab root) of the `Pool` component. `GalleryView` passes each `PoolItem` a data array:

| Type | Meaning |
|---|---|
| `Sprite` | preview icon (with `iconOverrides` applied) |
| `BoolData` | isLocked → visual state of a locked card (silhouette/blur/grayscale — on the prefab) |
| `StringData` | selectedGuid — shared reactive across all PoolItems; compare with `entry.GuidPreset` for highlight |
| `IGalleryEntry` | entry — `GuidPreset` for highlight, `Show()` for the "Show" button |
| `GalleryPoolCallbacks` | `OnFocus` / `OnShow` — card invokes them on its own gestures |

Data array: `{ Sprite, BoolData, StringData, IGalleryEntry, GalleryPoolCallbacks }`. Prefab widgets read it via `PoolItem.GetData<T>()`. `GalleryPoolCallbacks` is a wrapper: `GetData<T>()` looks up by type, so two separate `Action`s would be indistinguishable.

### `GalleryCardView` — ready-made card widget

Goes on the card prefab, reads the data itself and re-subscribes when the `PoolItem` is reused for another card (`OnUpdateLink`).

| Field | Description |
|---|---|
| `storage` | `IDataStorage` holding the card data — usually the root `PoolItem` (`AutoLink`) |
| `preview` | `UIComponent` that receives the preview `Sprite` |
| `lockedTweener` | `TweenerHub`: Forward — card locked, Back — unlocked |
| `selectedTweener` | `TweenerHub`: Forward — `selectedGuid` matches the card's guid, Back — it does not |

| Method | Bind to |
|---|---|
| `Show()` | the "Show" button / card click: `entry.Show()`, then `callbacks.OnShow()` |
| `SetFocus()` | hover / select gesture: `callbacks.OnFocus()` → `GalleryView` updates the highlight and `LastViewedGuid` |

A custom widget instead of `GalleryCardView` works off the same data array: on focus — `callbacks.OnFocus()`, on "Show" — `entry.Show()` and `callbacks.OnShow()`, the treatment of `isLocked` is up to the prefab.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| Model without `RecordType == Singleton` | `Database.GetRecords` skips it — the card never appears in the gallery. |
| `Icon == null` | If no override is set, PoolItem gets `null`-Sprite — visual reaction is up to the prefab. |
| Empty `Name` | Raw comparer puts the record first; localized comparer behaves as `TryTranslate("")` does (usually empty string). |
| `Show` throws | `GalleryView` and `GalleryCardView` do not wrap the call — the exception propagates; the implementation must be safe. |
| Click on a locked card | `GalleryCardView.Show()` does not check `isLocked` — blocking clicks on locked cards, if needed, is on the prefab. |
| Two models sharing `GuidPreset` | Database prevents it (guid is unique). |
| `RecordMarksBus.IsReady == false` at OnEnable | Subscribe to `OnReady`, defer `RefreshPool`. On OnDisable subscription is cleaned. |
| A mark is set while the gallery is open | The pool is not rebuilt (the widget does not subscribe to `OnMarked`) — the card unlocks on the next `OnEnable`. |
| `GallerySettings` not found in `Resources/Settings` | Warning on pool build, the gallery works by marks — without the setting no art is revealed. |
| `OpenGallery` is on | Every card is unlocked, `lockedMode` has no effect; marks are neither written nor read. |
| `OpenGallery` toggled at runtime | Applies on the next `RefreshPool` (the asset is read on every pool build). |
| `Database.GetRecords` is empty / all records filtered out | Empty pool → `stubTweener.Forward()`. |
| `sorter` type not found in domain / does not implement `IGalleryEntryComparer` | Warning + Database order. |
| `sorter` empty (neither a type nor `None` selected) | Warning + Database order. |
| `LastViewedGuid` absent from current pool | With `resetSelectionWhenLastViewedAbsent` (default) — `selectedGuid` is reset to `null`; when off — keeps its previous value. |
| `Open(guid)` — guid not in pool | Warning, no state change. |
| `pool == null` | LogError at OnEnable, no further work. |
| `GalleryCardView.storage` is not `IDataStorage` | LogError at OnEnable, the card is not bound. |
| Fast Enter Play | Static `_lastViewedGuid` persists (per project convention); subscriptions are cleared on OnDisable. |
