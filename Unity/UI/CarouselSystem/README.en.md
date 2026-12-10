# CarouselSystem

**Namespace:** `Vortex.Unity.UI.CarouselSystem`
**Assembly:** `ru.vortex.unity.ui.misc`

## Purpose

A carousel of prefabs of different sizes. It builds instances from a "key + prefab" list, lays them out along an axis and scrolls to a key or to a neighbour; smoothing follows `EaseType`. Each instance gets three signals in the `DataStorage` on its root: distance from the centre, offset along the axes and focus. Ordinary handlers inside the prefab pick them up — for example `FloatDataTweener` (`TweenerSystem/`) and `Bool2ActiveHandler` (`Misc/`).

Capabilities:
- items of different sizes, spacing, horizontal or vertical axis
- cyclic mode: clones in whole passes until the carousel is filled with an overflow past the edge
- commands `ScrollTo(key)`, `Next()`, `Prev()`; a new command mid-scroll continues from the current point
- swipe via UGUI drag events — works with mouse, touch and `VirtualCursorInputModule`; a swipe multiplier and throw inertia with a limit on the number of items passed
- public reactive `CurrentKey` — the target's key
- start key; re-enabling snaps instantly to the remembered target
- external setting of the scroll point (`SetScroll`) and reading it (`Scroll`, `StripLength`)
- `CarouselDriftHandler` — slow scrolling at a constant speed and following a master carousel with a factor
- `CarouselButtonsView` — a switch button per item: text — the key, click — scroll to it, switcher — selection
- a list of built item keys (`Keys`)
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
| `Vortex.Unity.UI.UIComponents` | `UIComponent` — the `CarouselButtonsView` button template |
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
├── UICarousel.cs                    # component: build, commands, tween, swipe, external scroll point, lifecycle
├── UICarousel.Editor.cs             # editor: "Build" / "Clear", warning, start key dropdown
├── CarouselDriftHandler.cs          # handler: constant-speed drift + following a master
└── CarouselButtonsView.cs           # view: switch buttons for the carousel items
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
| `swipeMultiplier` | Swipe multiplier: strip shift = pointer shift × multiplier. 1 by default — the strip follows the pointer |
| `inertia` | Throw inertia, seconds. 0 by default — no inertia: after release — the item nearest to the center. See "Swipe and throw" |
| `maxThrowItems` | The largest number of items a throw may take the strip away from the item in the center. 0 by default — no limit |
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

### Swipe and throw

During a swipe the strip moves by the pointer shift × `swipeMultiplier`. On release:

- **`inertia` = 0** (default) — settle onto the instance nearest to the center with the regular animation (`duration`, `ease`).
- **`inertia` > 0** — a throw:
  1. The strip velocity is measured during the swipe in real time and smoothed (a one-frame jerk does not decide the throw). If the pointer stood still for more than 0.1 s before release — velocity 0, regular settle to the center.
  2. The "roll-out" point is `velocity × inertia` from the current point. With `maxThrowItems` set — no farther than that many items from the instance that was in the center.
  3. The target is the instance nearest to the roll-out point; focus and `CurrentKey` move to it at once. The settle is one animation in the throw direction: in a cycle a throw may pass more than half a turn and does not turn back along the shortest arc; without a cycle it is clamped to the edge.
  4. The settle duration is `3 × distance / velocity`, but not less than `duration`: with `OutCubic` easing (default) the initial settle speed matches the release velocity, no jerk. With another easing the seam may be noticeable.

A starting point: `inertia` 0.15–0.3, `maxThrowItems` 2–3. Swipe fields are read live — they can be changed at runtime.

### External scroll point

```csharp
if (carousel.IsBuilt)
    carousel.SetScroll(carousel.Scroll + shift);   // instantly, no animation
```

- `Scroll` — the strip coordinate at the carousel center. In cyclic mode it lies in `[0, StripLength)` and jumps when crossing the seam: compute per-frame increments along the shortest arc of the period.
- `SetScroll` interrupts a running scroll and swipe; the target, focus and `CurrentKey` move to the instance nearest to the center. Without a cycle the point is clamped to the edges.
- After `SetScroll`, re-enabling returns the carousel to the same point, not to the target. A command (`ScrollTo`, `Next`, `Prev`) or a swipe clears this mode.
- External setting has no snapping to the target (a point closer than 0.01 to the target is not pulled onto it): the target follows the point.

### `CarouselDriftHandler` — drift and following a master

A slave carousel scrolls slowly at a constant speed — for example, an endless strip of artwork. If a master is set, the slave repeats its shifts with a factor and keeps the accumulated difference: the master moved — the slave moved by the same amount (× factor), and the drift continues from the new point.

| Field | Description |
|---|---|
| `slave` | The carousel being moved (`AutoLink`) |
| `master` | The master carousel. Empty — drift only |
| `speed` | Drift speed, strip units per second, 20 by default. Positive — the strip moves towards its start: left horizontally, up vertically; negative — the other way |
| `masterFactor` | Following factor: slave shift = master shift × factor, in strip units. 1 by default; 0 — do not follow, negative — move opposite |
| `unscaledTime` | Real time: the drift continues during pause (`Time.timeScale = 0`). Off by default — game time |

Slave layout: a `UICarousel` with `cyclic` on and `swipe` off, with `CarouselDriftHandler` on the same object.

Every frame (`LateUpdate`, after the master's tween and swipe of that frame) the slave gets `SetScroll(Scroll + speed × dt + master shift × masterFactor)`:

- the master shift is the increment of its `Scroll` since the previous frame; for a cyclic master — along the shortest arc of the period, so its jump across the seam does not jerk the slave. The master may also be non-cyclic;
- the first frame after the handler is enabled or the master appears gives no master shift: master movements are not accumulated while the handler is disabled;
- a zero shift per frame (pause on game time, master at rest, speed 0) leaves the slave untouched;
- the slave's focus and `CurrentKey` are the instance nearest to the center (see "External scroll point"): item signals work as usual.

### `CarouselButtonsView` — item buttons

Fills a container with buttons — one per carousel item, in strip order (`Keys`): the button text is the item key, a click calls `ScrollTo(key)`, the button switcher shows whether its item is selected.

| Field | Description |
|---|---|
| `carousel` | The carousel |
| `container` | `RectTransform` the buttons are placed into. Arrangement is up to the layout (e.g. a `LayoutGroup`) |
| `buttonPrefab` | The button template — a `UIComponent` |
| `selectedState` | Switcher state number for the current item's button, 1 by default |
| `unselectedState` | Switcher state number for the other buttons, 0 by default |

Button template (`UIComponent`):
- text (position 0) — receives the key via `SetText`. With the component's localization on, the key is translated; if keys are not localization keys, turn it off on the template;
- button (position 0) — the scroll-to-item action;
- switcher (position 0) — `selectedState` / `unselectedState`.

Behaviour:
- Buttons are built once, when the carousel is already built: on the view's `Start` or, if the carousel is not built by then, on the view's next enable. No rebuild — the carousel's items do not change after building.
- Buttons are appended to the end of the container; its existing children are left untouched.
- The selected item is `CurrentKey`: the highlight switches immediately on a command or swipe, not when the scroll ends.
- While enabled, the view is subscribed to `CurrentKey`; on enable the switchers are set from the current key.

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
public void SetScroll(float value);                    // set the scroll point directly; target — nearest to center; before build — LogError

public bool IsBuilt { get; }                           // Awake has run
public bool IsCyclic { get; }                          // cyclic mode as snapshotted at build
public float Scroll { get; }                           // strip coordinate at the center; in a cycle — [0, StripLength)
public float StripLength { get; }                      // strip length (period in a cycle); empty — 0
public IReadOnlyList<string> Keys { get; }             // built item keys in strip order, no clones; empty before build
```

`Keys` does not include entries skipped at build time (list errors).

`CarouselDriftHandler` and `CarouselButtonsView` have no public API — inspector fields only.

---

## Limitations

- Layout settings (`axis`, `cyclic`, `spacing`, `overflow`, `range`) and the carousel size are snapshotted at build time in `Awake`. Changing them at runtime has no effect; clones are not added on resolution change — `overflow` provides the margin.
- Scrolling runs on scaled time (`AsyncTween`): it stops at `Time.timeScale = 0`. `TweenLogic` tweens inside items run on real time.
- The clone count has no upper limit: a negative `spacing` close to the item size produces a very large number of instances at startup.
- In a cycle of two items, if the carousel is smaller than an item, `Next` may visually move backwards (both paths are equal).
- A slave under `CarouselDriftHandler` re-applies the layout and signals of all instances on every frame of motion — like a carousel during a scroll.
- Commands to a slave under `CarouselDriftHandler` are overridden on the next frame: the handler sets the scroll point itself.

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
| Release after the pointer stopped (> 0.1 s) | no throw — settle to the item nearest to the center |
| A throw hits `maxThrowItems` | the target is the item at the limit, the settle is shorter than the velocity asked for |
| A throw past the strip edge without a cycle | the target is the edge item |
| Command during a throw settle | the settle is cancelled, the command runs (as with any scroll) |
| Command on a disabled carousel | target changes immediately; on enable — instantly at the target |
| Disabled mid-scroll | scroll cancelled; on enable — instantly at the target |
| Swipe off or not the left button | dragging goes to the nearest parent drag handler, clicks inside items are not suppressed |
| Command from a signal handler (`Focus`, `CurrentKey`, `Distance`, `Offset`) | runs immediately; the outer command does not move |
| `SetScroll` before build | LogError, no movement |
| `SetScroll` during a scroll or swipe | they are interrupted, the point is set at once |
| Re-enabling after `SetScroll` | at the same point, no jump to the target |
| `CarouselDriftHandler`: slave not built or not set | the handler waits and does nothing |
| `CarouselDriftHandler`: slave is not cyclic | LogError once; the drift stops at the strip edge |
| `CarouselDriftHandler`: master is the slave itself | LogError, the handler disables itself |
| `CarouselDriftHandler`: master disabled or not built | drift only; once the master appears, following starts from its current point |
| `CarouselDriftHandler`: a cyclic master jumped more than half a period in one frame | the increment is taken along the shortest arc — the slave moves the opposite way |
| `CarouselButtonsView`: carousel, container or template not set | LogError once, no buttons are built |
| `CarouselButtonsView`: the carousel is not built at the view's `Start` | buttons are built on the view's next enable; if the view is never re-enabled — no buttons |
| `CarouselButtonsView`: the template has no switcher | a `UIComponent` warning in the log on every key change; text and click work |
