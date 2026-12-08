# GallerySpritesSystem

**Package:** SDK provider of art cards for the `GallerySystem` gallery — card model and preset with a full-screen picture,
load controller, show bus and a ready-made viewer

| Part | Namespace | Assembly |
|---|---|---|
| Model, preset, controller, bus | `Vortex.Sdk.GallerySpritesSystem.Models`, `.Presets`, `.Controllers`, `.Bus` | `ru.vortex.sdk.gallery.sprites` |
| Viewer | `Vortex.Sdk.GallerySpritesSystem.View` | `ru.vortex.sdk.gallery.sprites.view` |
| Card-from-sprite menu item (editor) | `Vortex.Sdk.GallerySpritesSystem.Editor` | `ru.vortex.sdk.gallery.sprites.editor` |

Located in `Assets/Vortex/Sdk/GallerySpritesSystem/`: `Models/` — card model, `Presets/` — preset, `Controllers/` — picture
load and release, `Bus/` — show bus and viewer contract, `View/` — viewer (own assembly), `Editor/` — menu item that creates a
card from a sprite (own assembly, editor only, Addressables only).

The package is part of the [GallerySystem](../GallerySystem/README.en.md) gallery set.

---

## Purpose

An art card is a database record that the `GallerySystem` gallery shows as a tile. On "View" the card asks the show bus to open
its full-screen picture; the viewer loads the picture through an `AssetHandle<Sprite>` pointer and shows it.

Features:

- The `GallerySpriteCard` model implements `IGalleryCard`; the preview is the record's `Icon`, the full-screen picture is its own
  pointer.
- How the picture is stored is chosen in the preset inspector: a direct reference (`DirectAssetHandle`) or lazy loading through
  Addressables (`AddressableAssetHandle`).
- Load and release go only through the controller: an explicit failure instead of a silently empty picture (card name in the
  text).
- A show bus with a single viewer: the model does not know who shows the picture or how.
- Ready-made viewer `GallerySpriteCardViewer`: switching cards cancels an unfinished load and releases the previous picture,
  closing by button, the current card is handed to child widgets of the panel.
- A project's own viewer implements `IGallerySpriteCardViewer`.

Out of scope:

- Recording the "unlocked" fact — `GalleryCardMarkHandler` (GallerySystem) or a project mechanic through `RecordMarksSystem`,
  with a mark on the card name. The card, bus and viewer do not write marks.
- Checking whether a card is locked — the gallery tile. The model and the viewer do not check it.
- What happens to the gallery window while a card is shown — layout.

---

## Dependencies

| Dependency | Part | Purpose |
|---|---|---|
| `Vortex.Sdk.GallerySystem` (`IGalleryCard`) | model | Gallery card contract |
| `Vortex.Core.AssetHandleSystem` (`AssetHandle<T>`) | model, preset, controller | Picture pointer |
| `Vortex.Core.DatabaseSystem` (`Record`) | model | Database record |
| `Vortex.Unity.DatabaseSystem` (`RecordPreset<T>`) | preset | Record preset |
| `Vortex.Unity.Extensions` (`SoData`) | preset | Preset base |
| UniTask | controller, viewer | Asynchronous loading |
| `Vortex.Core.System.Abstractions` (`SystemModel`, `IDataStorage`) | model, viewer | Record base; handing the card to child widgets |
| `Vortex.Unity.UI` (`UIComponent`, `TweenerHub`) | viewer | Picture output, panel animation |
| Addressables, `Vortex.Unity.AssetCacheSystem` (`AddressableAssetHandle<T>`), `DatabasePresetAddressables` | menu item | Sprite reference, marking the preset as a database record |

---

## Setup

### Creating a card from a sprite

Right-click a sprite in the Project window → **Vortex → Create Gallery Sprite Card**. Works on the whole selection: one card per
sprite (a selected sprite or a texture with a single sprite; for a texture with several sprites select the sprites themselves).

- The path is asked in a dialog: one sprite — a file (next to the sprite by default, named after the sprite), several — a
  folder, files are named after the sprites. A file already at the path — the sprite is skipped, the file is untouched.
- The card: record name — the sprite name, type — Singleton, "Fullscreen" — lazy loading (`AddressableAssetHandle`) of this
  sprite; `Icon` is left empty. A sprite texture outside Addressables becomes an entry of the default group.
- The preset is marked as a database record if the Addressables database driver is active and database labels are set;
  otherwise — a warning, marking is up to you.
- The result (created and skipped) goes to the console.

The item exists only when the Addressables package is installed.

### Creating a card manually

1. `Create → Database → Gallery → Sprite` — a `GallerySpriteCardPreset` preset.
2. Fill in the base record fields: name (the card's identifier in the gallery — marks are set on it and sorters use it;
   unique among all gallery cards of the project, Data Tests test "Gallery"), description, `Icon` (tile
   preview). Record type —
   **Singleton**: MultiInstance records do not get into the gallery.
3. In the "Fullscreen" field choose how the picture is stored and set it:
   - direct reference — the picture stays in memory for the whole lifetime of the preset and the model;
   - lazy loading — the picture is loaded on show and unloaded on hide. In a project without the Addressables package such a
     pointer deserializes to `null` — showing fails with "pointer not set".
4. Make the preset a database record:
   - Addressables driver — the **Mark as DatabasePreset** item or "Fix" in the Data Tests check "Database GUIDs";
   - Resources driver — put the preset into `Assets/Resources/Database/`.

   Details — [DatabaseSystem](../../Unity/DatabaseSystem/README.en.md).
5. To unlock the card, the gallery mark is put on its name — by a `GalleryCardMarkHandler` (GallerySystem) with a storage
   that returns the card, or by a project mechanic through `RecordMarksBus`. Renaming the record loses marks set on the old
   name.

Do not add other public properties to the preset: when a record is created the preset copies properties into the model by name
(case-insensitive); a matching name with a different type logs an error and leaves the model partially filled. Do not load or
release the preset's pointer — neither in play mode nor in the editor: the loaded state would be copied into the model.

### `GallerySpriteCardViewer` in the inspector

| Field | Description |
|---|---|
| `fullscreen` | `UIComponent` that displays the full-screen picture. Required. |
| `showTweener` | Show `TweenerHub`: forward — open the panel (after the picture is loaded), back — close. Required. |

Without either field the viewer logs an error and does not register on the bus.

Layout:

- Keep the viewer with its component and animator on an **always active** object, and the panel with the picture as its child.
  Disabling the viewer's object unregisters it: show requests are lost with a warning.
- One viewer is enabled at a time — the second one is rejected with an error.
- Bind the close button or gesture to `Close()`: closing goes through the card model and the bus, so everyone sees it.
- Child widgets of the panel (caption, description) get the card through `IDataStorage.GetData<T>()` (`GallerySpriteCard` or
  `IGalleryCard`) and re-read it on `OnUpdateLink`. They do not load or release the card's picture.

---

## Architecture

```
GallerySpriteCardPreset (SO, database record)
    └─→ on record creation: copy of the Fullscreen pointer → GallerySpriteCard

GallerySpriteCard (model, IGalleryCard)
    ├── Show() → GallerySpriteCardBus.RequestShow(this)
    └── Hide() → GallerySpriteCardBus.RequestHide(this)

GallerySpriteCardBus (static bus)
    ├── Register / Unregister — one viewer
    └── RequestShow / RequestHide → viewer.Show / viewer.Hide   (no viewer — warning)

GallerySpriteCardController (model extensions)
    ├── LoadFullscreenAsync(ct) → Sprite or exception
    └── ReleaseFullscreen()

GallerySpriteCardViewer (MonoBehaviour, IGallerySpriteCardViewer, IDataStorage)
    ├── OnEnable → Register;  OnDisable → Unregister + close the show, release the picture
    ├── Show(card) → current = card; cancel load; release previous; Back; load → SetSprite + Forward
    ├── Hide(card) → current only: cancel load; release; Back
    └── Close() → current.Hide()
```

---

## API

### Model `GallerySpriteCard`

```csharp
public AssetHandle<Sprite> Fullscreen { get; }   // own copy of the pointer; null — not set in the preset
public void Show();                              // ask the bus to show
public void Hide();                              // ask the bus to hide
```

- `Show()` / `Hide()` are synchronous: loading, its cancellation and errors are handled by the viewer. No viewer — warning, the
  request is lost.
- `Hide()` for a card that is not the viewer's current card (not shown and not loading) changes nothing.
- An exception the viewer throws inside `Show()` / `Hide()` reaches the caller: the bus does not catch it.
- The card does not touch marks or lock state.
- The full type name is stored as a string in the type filters of gallery views in scenes: renaming or moving it to another
  namespace silently drops the type from those filters.

### Controller `GallerySpriteCardController`

```csharp
public static UniTask<Sprite> LoadFullscreenAsync(this GallerySpriteCard card, CancellationToken ct);
public static void ReleaseFullscreen(this GallerySpriteCard card);
```

- `LoadFullscreenAsync` never throws synchronously — all errors come through the task. Pointer not set or returned `null` —
  `InvalidOperationException` with the card name. Other load failures — as is.
- Cancellation does not stop the load early and does not guarantee an exception: a direct reference ignores the token, lazy
  loading returns an already loaded or cached asset without checking the token, and a cancelled call waits for a new load to
  finish and only then gets `OperationCanceledException`. After `await` the holder itself checks whether the card is
  still current and releases a stale result.
- `ReleaseFullscreen` is repeatable; for a direct reference and an empty pointer it does nothing. During an unfinished lazy load
  release does nothing — such a load's hold is dropped by cancelling its token.
- A card has a single pointer: only one holder should load it at a time, otherwise one holder's release unloads the picture for
  the other.

### Bus `GallerySpriteCardBus`

```csharp
public static bool Register(IGallerySpriteCardViewer viewer);   // false — a viewer already exists; do not unregister then
public static void Unregister(IGallerySpriteCardViewer viewer); // the same instance only
```

- A rejected viewer does not become active when the first one unregisters — it has to register again.
- Unregistering before the viewer is destroyed is mandatory: the bus does not recognise a destroyed object.
- State is reset on entering Play Mode. The bus has no events.

### Your own viewer — `IGallerySpriteCardViewer`

```csharp
public interface IGallerySpriteCardViewer
{
    void Show(GallerySpriteCard card);
    void Hide(GallerySpriteCard card);
}
```

- **Current card** — the last one accepted by `Show`, not hidden, not replaced, not failed and not reset by disabling, including
  one that is still loading.
- A repeated `Show` of the current card does nothing: releasing would unload the shown picture.
- On a card switch — cancel the unfinished load and release the previous card's picture. Do not show the result of a stale
  request; release it only if its card is no longer current.
- Load failure — error in the log with the card name, the show does not open, the card stops being current.
- `Hide` of the current card — cancel the load, **release the picture**, close the show. `Hide` of a non-current card — nothing.
- Load and release the picture only through the package controller.
- Do not answer bus calls with `card.Show()` / `card.Hide()` — that loops through the bus. Your own closing (button, gesture) —
  through `card.Hide()` of the current card.
- When disabled, close the show and release the picture without calling `card.Hide()`.
- The implementation must not throw: the exception would reach whoever called `card.Show()` / `card.Hide()`.
- To reuse the child widgets of the package viewer, your own viewer also implements `IDataStorage`.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| No viewer or it is disabled | `Show()` / `Hide()` — warning, the request is lost. |
| Two viewers enabled | The second one — error, not registered. |
| Pointer not set / lazy loading without the Addressables package | Error in the log with the card name, the show does not open. |
| Pointer returned an empty picture | Same. |
| `Show` of the same card while it is shown or loading | Nothing. |
| Card switch A → B on an open panel | The panel closes at once; picture A is released; B opens after loading. With asynchronous loading child widgets already show B while the panel closes with picture A; with zero survivors capacity of the asset cache an empty frame is possible. Solved by layout. |
| `Hide` during loading | The load is cancelled, the show does not open. |
| Load failure during a fast switch A → B → A | The shared load error is logged twice. |
| Exception of an `OnUpdateLink` subscriber or `SetSprite` in the asynchronous branch | Goes to the UniTask scheduler (regular — logged, cancellation — silently), not to the caller of `card.Show()`. |
| An `OnUpdateLink` handler repeats the show of the same card on a persistent failure | Infinite recursion — do not do this. |
| Disabling the viewer with an open show | The show closes without animation, the picture is released, the card is not notified. |
| The card is not a single record | It does not get into the gallery. |
| Domain reload disabled (Enter Play Mode) | The bus is reset on entering Play Mode. |
