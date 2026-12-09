# GallerySystem

**Package:** SDK gallery framework — card contract, sorters, Unity gallery widget and tile

| Part | Namespace | Assembly |
|---|---|---|
| Contract and sorters | `Vortex.Sdk.GallerySystem`, `Vortex.Sdk.GallerySystem.Comparers` | `ru.vortex.sdk.gallery` |
| Gallery widget and tile | `Vortex.Sdk.GallerySystem.View` | `ru.vortex.sdk.gallery.view` |
| Card mark handler | `Vortex.Sdk.GallerySystem.View` | `ru.vortex.sdk.gallery.view` |
| Build settings | `Vortex.Sdk.GallerySystem.View.Config` | `ru.vortex.sdk.gallery.view` |
| DataTests test "Gallery" and its extension point (editor only) | `Vortex.Sdk.GallerySystem.Editor` | `ru.vortex.sdk.gallery.editor` |

Located in `Assets/Vortex/Sdk/GallerySystem/`: the contract at the root, built-in sorters in `Comparers/`, the widget, the
tile, the mark handler and their helper types in `View/`, build settings in `View/Config/`, the DataTests test "Gallery" in
`Editor/`.

The gallery set is this package plus the card providers [GallerySpritesSystem](../GallerySpritesSystem/README.en.md) (art)
and [GalleryStoriesSystem](../../NaniExtensions/GalleryStoriesSystem/README.en.md) (Naninovel stories).

---

## Purpose

A card gallery: the `IGalleryCard` contract defines what a card is, and the `GalleryView` builds a grid of `GalleryTile`
tiles from the database according to its settings. A card is identified by its name — the record name before translation,
unique among all gallery cards of the project. Whether a card is unlocked is decided by `RecordMarksSystem` marks on its
name — the package only reads them. Showing the content (fullscreen picture, script) is the job of the card's provider package.

Features:

- A four-member card contract: `Name`, `Icon`, `Show()`, `Hide()`; the first two are satisfied by `Record` members.
- The card name is its identifier: marks, exclusions, preview overrides, selection and "last viewed" all use it. Name
  uniqueness is verified by the DataTests test "Gallery".
- The DataTests test "Gallery" with the `IGalleryDataCheck` extension point: packages and project tools that manage cards
  (for example, the cutscene factory) report their checks in it.
- The `GalleryCardMarkHandler`: when its object is enabled, puts a mark on the name of the card from a data storage.
- The `GalleryCardNameStorage` storage: returns the database card by a name set in the inspector — the card source where
  the card is known in advance (for example, cutscene content).
- The grid is rebuilt every time the gallery is enabled: card kinds, excluded cards, unlocking by marks, locked-card mode,
  order, preview overrides, "empty" placeholder.
- An "entire gallery unlocked" build mode (`GallerySettings`) for moderator and premium builds — a read-time override,
  saves are not touched.
- Selection and a "last viewed" card shared by all galleries; an external "open at card" call (`SelectCard`) for search
  mechanics.
- The sorter is an extension point: any `IGalleryCardComparer` implementation appears in the inspector picker on its own.
  Built-in: by name before translation and by name after translation.
- A ready-made `GalleryTile`: preview, "locked" and "selected" states, "select" and "show" actions to bind to gestures. The
  tile does not show a locked card — even if the layout let the click through.
- An inspector event "card shown" (`onCardShown`) — a layout reaction without code.

Out of scope:

- When a card becomes unlocked is the project's decision: it places a `GalleryCardMarkHandler` where the player sees the card,
  or puts the mark on the card name itself via `RecordMarksBus`. Neither the gallery widget nor cards write marks.
- Showing a card's content and loading heavy assets — the `Show()` / `Hide()` implementation in the provider package.
- What happens to the gallery window during a show and where the player returns — the layout.
- Scrolling the grid to a card — `SelectCard` only selects.
- Picking the build variant — the settings asset is swapped by `AssetSwapSystem`.

---

## Dependencies

| Dependency | Part | Purpose |
|---|---|---|
| `Vortex.Core.LocalizationSystem` (`StringExt.TryTranslate`) | contract | Sorter by translated name |
| `Vortex.Core.DatabaseSystem` (`Database.GetRecords`, `Record`) | View | Card source |
| `Vortex.Sdk.RecordMarksSystem` (`RecordMarksBus`, `RecordMarksSettings`) | View | Unlock marks and their readiness; marking by the handler; mark list in the inspector |
| `Vortex.Core.Extensions.ReactiveValues` (`StringData`, `BoolData`) | View | Selection reactive, "locked" flag |
| `Vortex.Core.System.Abstractions` (`IDataStorage`) | View | Data storage of the tile (usually `PoolItem`) and of the mark handler |
| `Vortex.Unity.UI.PoolSystem`, `TweenerSystem`, `UIComponents` | View | Tile pool, animations, preview |
| `Vortex.Unity.DatabaseSystem.Presets` (`IRecordPreset`, `RecordPreset<T>`) | View (editor only) | The project's card presets: card name list in the inspector and for the name check |
| `Vortex.Unity.EditorTools.Attributes` (`ValueSelector`, `AutoLink`, `ClassFilter`, `ToggleButton`) | View | Inspector |
| `Vortex.Unity.CoreAssetsSystem` (`ICoreAsset`) | View | Auto-creation of `GallerySettings` |
| Sirenix Odin Inspector | View | Sorter picker (`[SerializeReference]`), attribute drawing |
| `Vortex.Unity.DataTestsSystem` (`ru.vortex.unity.datatests`: `IDataCheck`, `DataTestsMenu`, report models) | Editor | The "Gallery" test and the contract of its extra checks |

---

## Setup

### `GalleryView` in the inspector

| Field | Description |
|---|---|
| `marks` | Unlock marks from `RecordMarksSettings`. A card is unlocked if at least one of them is set on its name. Empty (default) — all cards are locked unless build settings unlock the gallery. |
| `allowedTypes` | Allowed card kinds — the exact record type (full name). Empty — all kinds. |
| `deniedTypes` | Denied kinds. Denial wins over allowance. |
| `excludedCards` | Cards (by record name) this gallery does not show. Picked from a dropdown of the project's card names. |
| `closedCardsMode` | `Hide` (default) — locked cards are left out of the grid; `ShowAsLocked` — they are included with the "locked" flag. |
| `sorter` | An `IGalleryCardComparer` implementation picked in the inspector. Empty (default) — database order, not guaranteed. |
| `resetSelectionIfLastViewedAbsent` | Reset the selection if the last viewed card is not in the grid (on by default). Off — the selection keeps its previous value. |
| `previewOverrides` | A custom preview for a specific card in this gallery: the card (by record name) is picked from a dropdown of the project's card names. Empty name or empty picture — no override; duplicate card — the first one wins. |
| `pool` | The tile `Pool`. Required; auto-filled (`AutoLink`). Must be enabled and disabled together with the gallery (preferably on the same object). |
| `emptyStub` | Optional "empty" animation: forward — the grid is empty, back — there are cards. |
| `onCardShown` | "Card shown" event (card name). Does nothing by default. |

Before use, add mark names to `RecordMarksSettings` (`Tools → Vortex → Record Marks → Settings`): to account marks
(unlocked across all playthroughs) or playthrough marks.

### Card names

A card's record name is its identifier in the gallery: unlock marks, `excludedCards`, `previewOverrides`, selection,
"last viewed", `SelectCard` and `onCardShown` all work by it.

Inside the gallery a card's uniqueness is defined by the `Name` field only. The database record guid (`GuidPreset`) is not
used by the gallery. The reason is the need to guarantee name uniqueness. That is why all uniqueness checks in tests are
done on `Name`.

The inspector name dropdown is built (editor only) from all
preset assets whose record implements `IGalleryCard`: without empty names and duplicates, alphabetically.

The name is non-empty and unique among all gallery card presets of the project, all kinds together. This is verified by the
DataTests test "Gallery" (see below).

Renaming a record changes the card's identifier: marks set on the old name are lost, and `excludedCards` and
`previewOverrides` entries with the old name stop working.

### `GalleryCardMarkHandler` — a mark on the card name

Placed on an object the player sees together with the card (for example, a character or cutscene content). Every time the
object is enabled, it takes the card from the storage (`GetData<IGalleryCard>()`) and puts the selected mark on its name
(`RecordMarksBus.Mark`). Marking again changes nothing. The handler does not track card changes in the storage after it is
enabled.

| Field | Description |
|---|---|
| `storage` | The `IDataStorage` the card is taken from (`AutoLink`). The storage must return the card when asked for `IGalleryCard`. |
| `mark` | A mark from `RecordMarksSettings`, picked from a dropdown — the same list as the gallery's `marks`. |

Storage not set or not an `IDataStorage`, no mark selected, no card in the storage — an error in the log, no mark is set.

Where the storage gets the card from is up to the object the handler sits on:

- the card is chosen during play (a character shows the one a script command picked) — that object's storage returns the
  current card;
- the card is known in advance (cutscene content) — a `GalleryCardNameStorage` with the card name.

`AutoLink` fills in the first storage on the object in the inspector, and only while the field is empty. If the object has
several storages (cutscene content root also has a `StateGraphView`, which returns only the graph), set the card storage
in the `storage` field by hand; `AutoLink` does not replace a reference that is already set.

### `GalleryCardNameStorage` — a card by name

A data storage (`IDataStorage`) with a single field. `GetData<IGalleryCard>()` finds the database card with that name —
by ordinal comparison, on every request.

| Field | Description |
|---|---|
| `cardName` | The card's record name. Picked from a dropdown of the project's card names. |

- An empty name, or no card with it in the database — `null`: the mark handler logs "no gallery card in the storage".
- The name does not change during play, so `OnUpdateLink` is never raised.
- On cutscene content the asset factory (`Plugins/AssetFactory`, the "Cutscene" subsection) writes and checks the name: it
  equals the cutscene key — the record name of its card.

### DataTests test "Gallery"

`Tools → Vortex → Tests → Gallery` (and "Run All"). The test's own checks are card names: it checks all preset assets whose
record implements `IGalleryCard`, except folders excluded in DataTests, not only those loaded by the database; names are
compared ordinally. Categories — OK, «Дубль имени» (duplicate name), «Пустое имя» (empty name); there is no fix — the
developer decides which name to change.

Then the test runs all extra checks — `IGalleryDataCheck` implementations from any assembly — and puts their findings into
the same report. This way checks of tools that create or manage cards (the project's cutscene factory) show up in the
gallery test, while the package knows nothing about them.

```csharp
public sealed class MyGalleryCheck : IGalleryDataCheck
{
    private static readonly FindingCategory[] AllCategories =
    {
        new("my-ok", "My check: OK", FindingSeverity.Ok),
        new("my-broken", "My check: error", FindingSeverity.Error),
    };

    public string Title => "My check";                           // for the progress bar
    public IReadOnlyList<FindingCategory> Categories => AllCategories;

    public int Run(DataTestsSettings settings, ICheckProgress progress, List<CheckFinding> findings)
    {
        // ... one finding per checked value, including "OK"
        return 0;   // number of checked objects — added to the report counter
    }
}
```

- Found via `TypeCache`, a public parameterless constructor is required; run order — by full type name.
- Category Ids must not clash with the test's categories (`ok`, `duplicate-name`, `empty-name`) and those of other checks: a
  duplicate is an exception when the report is built.
- Read only. Cancellation — `OperationCanceledException` on the `progress.Report` answer; an exception aborts the whole test.
- Extra categories have no "Fix" button.

### `GallerySettings` — build settings

A ScriptableObject at `Assets/Resources/Settings/GallerySettings.asset`. Implements `ICoreAsset`: created automatically on
domain reload if auto-creation is enabled in CoreAssets settings, otherwise via `Tools → Vortex → Debug → Check Core Assets`.
Manual creation — `Create → Vortex → Settings → Gallery`.

| Field | Description |
|---|---|
| «Открыть галерею» toggle ("Open gallery", `allCardsOpen`) | All cards in all `GallerySystem` galleries are treated as unlocked; marks are not read. Off by default. |

Read-time override only: marks are not written, and a build with the setting off sees the locks again. The asset is read on
every grid build; if it is missing — a warning and normal mark-based behaviour.

Variants for moderator and premium builds go through `AssetSwapSystem`: the main asset is the group target, copies with the
same file name and the desired value are the variants. Keep the copies **outside `Resources` folders**: if CoreAssets finds the
type in any of them, it will not create the main asset. Swapping keeps the GUID and path, so `Resources.Load` keeps working.

### Your own card (provider)

```csharp
public class MyCardModel : Record, IGalleryCard
{
    // Name and Icon already exist on Record — do not redeclare them:
    // a redeclaration hides the Record member and detaches the card from the preset data.
    public string ContentPath { get; internal set; }   // same name as the preset property

    public override string GetDataForSave() => null;
    public override void LoadFromSaveData(string data) { }

    // Only forward the call to your package's bus or controller — no own state, subscriptions or logic.
    public void Show() => MyCardBus.Show(this);
    public void Hide() => MyCardBus.Hide(this);
}
```

- The contract is implemented **on a singleton record model** (`RecordType == Singleton`), not on the preset: the gallery
  collects cards with a database query, and MultiInstance records never get there.
- `Show()` / `Hide()` are synchronous: asynchronous work, its cancellation and errors are owned by the provider package.
- The record name is the card's identifier: unique among all gallery cards of the project (see "Card names").
- A card does not write marks and does not check whether it is locked.
- The gallery never calls `Hide()` — it is for providers and the surrounding UI.

### Your own sorter

```csharp
[Serializable, Preserve]
public sealed class MyCardSort : IGalleryCardComparer
{
    public int Compare(IGalleryCard x, IGalleryCard y)
    {
        if (ReferenceEquals(x, y)) return 0;
        if (x is null) return -1;
        if (y is null) return 1;
        var result = /* primary key */ 0;
        return result != 0 ? result : string.CompareOrdinal(x.Name, y.Name);
    }
}
```

- A class (not a struct, not a `UnityEngine.Object` descendant) with its own `[Serializable]` and a parameterless
  constructor: the gallery stores the sorter in a `[SerializeReference]` field. Without `[Serializable]` the choice is not saved.
- The type is stored by assembly, namespace and class name: rename or move it only with `[MovedFrom]`.
- `[Preserve]` — a safeguard against IL2CPP code stripping.
- No mutable state between calls; a complete consistent order — on a primary-key tie use a secondary key (for example
  the card name compared ordinally — it is unique): list sorting is unstable.
- Does not call `Show()` / `Hide()`.

---

## Architecture

```
[contract — ru.vortex.sdk.gallery]
    IGalleryCard             — card: Name (identifier), Icon, Show(), Hide()
    IGalleryCardComparer     — sorter marker (IComparer<IGalleryCard>)
    Comparers/               — GalleryCardSortByName, GalleryCardSortByTranslatedName

[View — ru.vortex.sdk.gallery.view]
    GallerySettings (SO, Resources/Settings)      — "entire gallery unlocked"
    GalleryCardPresets (editor only)             — the project's card presets: names for inspector lists and the check

    GalleryView (MonoBehaviour)
        │
        ├── Start — first build (the pool has passed Awake); OnEnable — subsequent builds
        │       │
        │       └─→ marks not ready → wait for RecordMarksBus.OnReady (a build exception is logged and does not break the broadcast)
        │
        ├── Build
        │       ├─→ GallerySettings: entire gallery unlocked?
        │       ├─→ GetMarked for each mark → set of marked names
        │       ├─→ Database.GetRecords(typeof(IGalleryCard)) → kinds, excluded, unlocked (by name), locked-card mode
        │       ├─→ sorter → a single sort
        │       ├─→ restore the selection from "last viewed"
        │       ├─→ "empty" placeholder
        │       └─→ pool.AddItem(preview, "locked", selection, card, notifications) × N
        │
        ├── SelectCard(cardName) — "open at card"
        └── onCardShown          — inspector event "card shown" (name)

    GalleryTile (MonoBehaviour, on the tile prefab)
        ├── OnEnable / OnUpdateLink → Relink: card, "locked", selection, notifications (all or nothing); the preview may be null
        ├── "locked"    → closedTweener
        ├── selection   → selectedTweener (live changes are animated)
        ├── Select()    → "selected" notification
        └── Show()      → locked? nothing : card.Show() + "shown" notification

    GalleryCardMarkHandler (MonoBehaviour)
        └── OnEnable → storage.GetData<IGalleryCard>() → RecordMarksBus.Mark(mark, card.Name)

    GalleryCardNameStorage (MonoBehaviour, IDataStorage)
        └── GetData<IGalleryCard>() → Database.GetRecords(typeof(IGalleryCard)): the card named cardName, or null

[Editor — ru.vortex.sdk.gallery.editor]
    GalleryCheck             — DataTests "Gallery": card names are non-empty and unique + extra checks
    IGalleryDataCheck        — an extra check of the "Gallery" test from other assemblies
```

---

## Contract

### `IGalleryCard`

```csharp
public interface IGalleryCard
{
    string Name { get; }   // record name before translation — the identifier: marks are set on it, sorters use it
    Sprite Icon { get; }   // preview; the gallery may override it for its grid
    void Show();
    void Hide();
}
```

`Name` and `Icon` are satisfied by the same-named `Record` members. The name is unique among all gallery cards of the
project — see "Card names".

### `IGalleryCardComparer`

```csharp
public interface IGalleryCardComparer : IComparer<IGalleryCard> { }
```

The marker exists because `IComparer<T>` is contravariant: without it foreign `IComparer<object>` types would get into the picker.

### Built-in sorters

- **`GalleryCardSortByName`** — by name before translation. Independent of the game language and the system culture.
- **`GalleryCardSortByTranslatedName`** — by name after translation into the Vortex localization language. No translation (no
  key, empty or whitespace translation) — the original name.

Both compare the key case-insensitively with the invariant culture, then the same key ordinally; the translated-name sorter
then also compares the original name ordinally (translations of different cards may coincide, names may not). Names are
unique, so the order is complete. Invariant, not current culture: the current culture is the operating system's, not the game language. Limitations: languages with their
own collation rules (Turkish, Swedish, Chinese, Japanese, Korean) are not ordered by their rules; numbers compare as text
("CG 10" before "CG 2"); rich-text markup in a translation takes part in the comparison.

---

## Widget API

```csharp
public void SelectCard(string cardName);   // GalleryView — "open at card" by the card's record name
```

- Selects the card if it is in the current grid and remembers it as the last viewed one. A locked card can be selected.
- Empty name, card not in the grid, gallery disabled or not built yet — a warning, state unchanged.
- The gallery is enabled but not built yet (a call right after enabling) — the build runs right here. Do not call from
  `Awake` / `OnEnable` of objects in the same activation: the pool may not have passed its `Awake` yet.
- How a search mechanic obtains the widget instance is its own concern (an inspector reference, an object of its scene).

`onCardShown` (`UnityEvent<string>`, in the inspector) — the name of the shown card. Invoked after the show and may arrive when
the gallery is already disabled (the show itself closed the window): listeners must be idempotent. Rename the field only with
`[FormerlySerializedAs]`, otherwise prefab bindings are lost.

---

## Tile prefab

The tile prefab goes into the `preset` of the `Pool` component. The widget puts exactly one object of each type into every
pool item:

| Type | Meaning |
|---|---|
| `Sprite` | preview (with override applied) |
| `BoolData` | "locked" flag; does not change during the grid's lifetime |
| `StringData` | selected card — a reactive shared by the grid; only the widget writes it |
| `IGalleryCard` | the card |
| `GalleryTileCallbacks` | `OnSelected` / `OnShown` notifications |

### `GalleryTile` — ready-made tile

| Field | Description |
|---|---|
| `storage` | `IDataStorage` with tile data — usually the root `PoolItem` (`AutoLink`) |
| `preview` | Preview `UIComponent`. Optional |
| `closedTweener` | "Locked" animation: forward — locked. Optional |
| `selectedTweener` | "Selected" animation: forward — selected. Optional |

| Method | Bind to |
|---|---|
| `Select()` | hover / select gesture: the gallery selects the card and remembers the last viewed one |
| `Show()` | "View" button: shows the card, then the "shown" notification. Does nothing on a locked card |

States are applied without animation on rebinding; live selection changes are animated. Incomplete data — the tile is empty
and does nothing.

A project's own tile is written against the same data set. Only the package tile enforces the "do not show a locked card" rule —
your own tile must check the "locked" flag itself. Notifications are valid while the tile is bound to a pool item.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| No `RecordMarksSettings` or the mark storage is not registered | Mark readiness never comes — the gallery stays empty (the mark system reports it). The gallery waits for marks in "entire gallery unlocked" mode too. |
| Database not ready on enable | The grid is empty until the next enable; the gallery does not wait for the database. |
| A mark is set or the language changes while the gallery is open | The grid is not rebuilt — the change shows on the next enable. |
| The sorter throws | The error is logged (when building on mark readiness) or goes to the caller; the grid is empty until the next enable or `SelectCard` call. |
| `pool` not set | `LogError`, no build. |
| No `GallerySettings` | A warning on every grid build, mark-based behaviour. |
| Empty mark list | All cards are locked (unless build settings unlock the gallery). |
| The card is not a singleton record | `Database.GetRecords` does not return it — it is not in the gallery. |
| Click on a locked tile | The package tile does not show the card and does not notify the gallery. |
| The last viewed card is not in the grid | `resetSelectionIfLastViewedAbsent` on — the selection is reset; off — it is kept. |
| Two open galleries | Selecting in one changes the shared "last viewed"; the other sees it on its next enable. |
| The pool is disabled separately from the gallery | Pool items leave the pool — the grid empties until the gallery is reopened. |
| `null` preview | The tile clears the picture; an `Image` with an empty sprite draws a rectangle — solved by the layout. |
| Domain reload disabled (Enter Play Mode) | "Last viewed" is reset on entering Play Mode; subscriptions are removed on disable. |
| Unknown mark in `marks` | The mark system warns; cards by that mark are locked. |
| Two cards with the same name | Marks, exclusions, preview overrides and selection cannot tell them apart. Caught by the DataTests test "Gallery" («Дубль имени»). |
| Empty card name | The card cannot be unlocked by a mark or picked in inspector lists. Caught by the DataTests test "Gallery" («Пустое имя»). |
| A card record is renamed | Marks on the old name are lost; `excludedCards` and `previewOverrides` entries with the old name stop working. |
| `GalleryCardMarkHandler` is enabled while the storage has no card yet (component `OnEnable` order is undefined), or the storage returns it only by its exact type | An error in the log, no mark is set. |
| `GalleryCardMarkHandler` is enabled before the mark system is ready | The mark system warns, no mark is set. |
| The handler's `storage` points to a storage that holds no card (for example, the `StateGraphView` of cutscene content) | The "no gallery card in the storage" error on every enable, no mark is set. |
| `GalleryCardNameStorage` has an empty name, a name outdated by a record rename, or the card is not in the database | The storage returns `null` — a mark handler error, no mark is set. |
| Two extra checks declare a category with the same Id | An exception when the "Gallery" test report is built. |
