# CarouselSystem

**Namespace:** `Vortex.Unity.UI.CarouselSystem`
**Assembly:** `ru.vortex.unity.ui.misc`

## Purpose

A carousel of prefabs of different sizes. It builds instances from a "key + prefab" list, lays them out along an axis and scrolls to a key or to a neighbour; smoothing follows `EaseType`. Each instance gets three signals in the `DataStorage` on its root: distance from the centre, offset along the axes and focus. Ordinary handlers inside the prefab pick them up — for example `FloatDataTweener` (`TweenerSystem/`) and `Bool2ActiveHandler` (`Misc/`).

Capabilities:
- items of different sizes, spacing, horizontal or vertical axis
- cyclic mode: clones in whole passes until the carousel is filled with an overflow past the edge
- commands `ScrollTo(key)`, `Next()`, `Prev()`; a new command mid-scroll continues from the current point
- swipe via UGUI drag events — works with mouse, touch and `VirtualCursorInputModule`
- public reactive `CurrentKey` — the target's key
- start key; re-enabling snaps instantly to the remembered target
- editor buttons "Build" / "Clear" for a visual check of art seams

Out of scope:
- a handler for the `Vector2Data` signal (the signal is published, no consumer is provided)
- a "free" two-axis mode (only reserved in `CarouselAxis`)
- elastic overscroll, threshold-based swipe stepping
- rebuilding at runtime and re-cloning on resolution change

## Dependencies

| Dependency | Purpose |
|---|---|
| `Vortex.Unity.UI.Misc` | `DataStorage` — signal storage on the item root |
| `Vortex.Unity.UI.TweenerSystem.UniTaskTweener` | `AsyncTween`, `EaseType` — scrolling |
| `Vortex.Core.Extensions.ReactiveValues` | `FloatData`, `BoolData`, `StringData` with owner protection |
| `Vortex.Unity.Extensions.ReactiveValues` | `Vector2Data` |
| UGUI (`UnityEngine.EventSystems`) | swipe drag interfaces |
| Odin Inspector | `InfoBox`, `ValueDropdown`, `Button` |

The carousel does not depend on the VirtualCursorSystem assembly: the swipe uses standard drag events, which `VirtualCursorInputModule` produces.

---

## Architecture

```
CarouselSystem/
├── CarouselAxis.cs                  # axis: Horizontal / Vertical
├── CarouselEntry.cs                 # list entry: key + prefab (internal)
├── CarouselItem.cs                  # instance model: key, root, size, position, three signals (internal)
├── CarouselModel.cs                 # carousel model: instances, strip length, target, scroll point, CurrentKey (internal)
├── CarouselController.cs            # single writer of the models: owner key, factory, setters, SetTarget (internal static)
├── CarouselController.Layout.cs     # layout and signals: Wrap, ApplyLayout, ApplySignals
├── UICarousel.cs                    # component: build, commands, tween, swipe, lifecycle
└── UICarousel.Editor.cs             # editor: "Build" / "Clear", warning, start key dropdown
```

Models are passive: `public get; internal set;` properties, no logic. Only `CarouselController` writes to them — through setters and a private static owner key that locks every reactive value. There is no bus, config or preset: this is a scene component, and there can be several carousels.

### Strip and signals

Items are placed on the strip one after another: the first centre sits at half its size, neighbours are separated by `spacing`. Without cycling the strip length is the sum of sizes and the gaps between them; in cyclic mode it is the period including the gap on the "last → first" seam. `Scroll` is the strip coordinate standing at the carousel centre.

For every instance: `offset = position − Scroll` (wrapped into the half-period in cyclic mode), `n = offset / range`.

| Signal | Type | Value |
|---|---|---|
| distance | `FloatData` | `Clamp01(|n|)`: 0 — exactly at the centre, 1 — at `range` and beyond |
| offset | `Vector2Data` | in UI axes, each component −1…1: horizontal — `(n, 0)` (right of centre is +x); vertical — `(0, −n)` (the strip runs top to bottom, above centre is +y) |
| focus | `BoolData` | `true` — the instance is the scroll target |

Signals are put into the root `DataStorage` via `SetData` (raises `OnUpdateLink`) once at build time — handlers inside the prefab pick them up regardless of enable order. The carousel owns all signals: they cannot be written from outside.

### Clones (cyclic mode only)

The list is repeated in whole passes until
`pass length × passes ≥ carousel size along the axis + 2 × overflow + largest item size`.
The carousel operates on instances: only the target instance has focus, `ScrollTo(key)` goes to the nearest instance with the key, `Next`/`Prev` to the neighbouring instance, `CurrentKey` is the target's key.

---

## Usage

### Layout

```
Carousel                (RectTransform + UICarousel + transparent Image for swipe)
└── Content             (RectTransform, no LayoutGroup — instances are built here)
```

Item prefab:
```
Element                 (fixed-size RectTransform + DataStorage for the signals)
├── FloatDataTweener    (storage → root DataStorage; logics: colour, opacity, scale…)
├── Bool2ActiveHandler  (storage → root DataStorage; layer → the "focused" layer)
└── …themed interface   (its own data — in its own storage)
```

### `UICarousel` settings

| Field | Description |
|---|---|
| `entries` | Items: key and prefab. List order is strip order |
| `content` | Instance container |
| `axis` | Layout and scroll axis |
| `cyclic` | Cyclic mode |
| `spacing` | Gap between neighbours (and on the seam in cyclic mode). May be negative — for overlapping art |
| `overflow` | Overflow past the edge for clones, 100 by default |
| `range` | Distance at which the distance signal equals 1. Greater than zero |
| `duration` / `ease` | Duration and smoothing of any transition |
| `swipe` | Swipe. Off — dragging goes to the parent |
| `startKey` | Start item; empty — the first one |

### Code

```csharp
[SerializeField] private UICarousel carousel;

carousel.ScrollTo("inventory");          // smoothly to the nearest instance with the key
carousel.ScrollTo("inventory", true);    // instantly
carousel.Next();
carousel.Prev();

carousel.CurrentKey.OnUpdate += key => tabs.Select(key);   // target key, changes immediately on a command
```

`Next`/`Prev` fit button UnityEvents or an `InputActionHandler`. External UI can bind to `CurrentKey` without code — via `DataCapturer`.

### Editor

- **Build** — builds instances the same way as at runtime (with clones, start item centred), keeping the prefab link. Signals and storages are not touched. One Undo operation.
- **Clear** — removes all instances from `content`. One Undo operation.
- While `content` is not empty a warning is shown: at startup the container is cleared and rebuilt, and an error is logged. Press "Clear" after the check.

---

## Contract

### Input
- `content` — a dedicated container for items only, no `LayoutGroup`, scale 1 relative to the carousel.
- The item prefab root — a fixed-size `RectTransform`: not stretched along the scroll axis, no layout components, scale 1, no rotation. The carousel sets the root anchors and `sizeDelta`.
- The item root holds a `DataStorage` used only for carousel signals: `SetData` replaces its whole content.
- Signal logics do not touch the item root `RectTransform` (the carousel sets its position and relies on its pivot).
- The carousel size is not driven by layout components.
- To swipe in gaps between items, the carousel root needs a raycast `Graphic` (e.g. a transparent `Image`).

### Output
- Three signals in each instance's `DataStorage`; written only by the carousel.
- `CurrentKey` — the target's key, `""` when there are no items.

### Guarantees
- Only one instance has focus, and `CurrentKey` equals its key; both change immediately on a command.
- The last command wins: a command from a signal handler cancels the current one, frames of the old scroll are discarded.
- At rest the target's distance is exactly 0 (a scroll point closer than 0.01 to the target snaps onto it).
- The hot path (scroll and swipe frames) does not allocate.

---

## API

```csharp
public StringData CurrentKey { get; }                 // target key
public void ScrollTo(string key, bool skip = false);  // unknown key — LogError, no movement
public void Next();                                    // non-cyclic edge — nothing
public void Prev();
```

---

## Limitations

- Layout settings (`axis`, `cyclic`, `spacing`, `overflow`, `range`) and the carousel size are snapshotted at build time in `Awake`. Changing them at runtime has no effect; clones are not added on resolution change — `overflow` provides the margin.
- Scrolling runs on scaled time (`AsyncTween`): it stops at `Time.timeScale = 0`. `TweenLogic` tweens inside items run on real time.
- The clone count has no upper limit: a negative `spacing` close to the item size produces a very large number of instances at startup.
- In a cycle of two items, if the carousel is smaller than an item, `Next` may visually move backwards (both paths are equal).

---

## Edge Cases

| Situation | Behavior |
|---|---|
| Empty or duplicate key, no prefab, root is not a `RectTransform`, no `DataStorage` on the root | LogError, entry skipped |
| Instance size along the axis ≤ 0 | LogError, instance destroyed, entry skipped |
| `range` ≤ 0 | LogError at build time, distance and offset signals are not written |
| Pass length ≤ 0 in cyclic mode | LogError, no clones |
| `content` not empty at startup | LogError, cleared and rebuilt |
| Unknown start key | LogError, starts from the first item |
| `ScrollTo` with an unknown key or before build | LogError, no movement |
| `Next`/`Prev` with no items | nothing |
| Command during a swipe | the swipe is cancelled, the command runs |
| Command on a disabled carousel | target changes immediately; on enable — instantly at the target |
| Disabled mid-scroll | scroll cancelled; on enable — instantly at the target |
| Swipe off or not the left button | dragging goes to the nearest parent drag handler, clicks inside items are not suppressed |
| Command from a signal handler (`Focus`, `CurrentKey`, `Distance`, `Offset`) | runs immediately; the outer command does not move |
