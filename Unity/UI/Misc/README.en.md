# UI Misc

**Namespace:** `Vortex.Unity.UI.Misc`
**Assembly:** `ru.vortex.unity.ui.misc`

## Purpose

General-purpose utility UI components: advanced button, counters, animated slider, data container, helper MonoBehaviours.

---

## Components

### AdvancedButton

Extended button with click modes, visual states, and correct behaviour inside `ScrollRect`. Implements `IPointerEnterHandler`, `IPointerExitHandler`, `IPointerDownHandler`, `IPointerUpHandler`, `IPointerClickHandler`.

Visual states (via `UIStateSwitcher`): Free, Hover, Pressed.

| Click Mode | Handler | Scroll-drag protection |
|---|---|---|
| `OnTap` | `OnPointerDown` (immediate response) | none (by design — fires before any movement) |
| `OnUpInBorders` | `OnPointerClick` (release on the same object) | ✅ automatic (Unity does not invoke `OnPointerClick` if the EventSystem classified the gesture as a drag) |
| `OnUpAnywhere` | `OnPointerUp` (any release on this object) | none (by contract — release anywhere) |
| `OnClick` | `OnPointerClick` + time check `< TimeForClickMs (200ms)` | ✅ automatic |

`OnUpInBorders` and `OnClick` go through Unity's canonical `IPointerClickHandler`: the EventSystem decides whether the gesture was a click or a drag based on `EventSystem.pixelDragThreshold`. When the button lives inside a `ScrollRect`, the parent receives the drag on scrolling and `OnPointerClick` is not invoked on the button — clicks are correctly suppressed without timers or custom thresholds.

If a custom distance threshold is needed, set it globally via `EventSystem.current.pixelDragThreshold` (a Unity setting that affects all of UGUI).

**Pointer button filter.** The button accepts only LMB and RMB — `ClickButton.Left` / `ClickButton.Right` (the button is read from `PointerEventData.button`), and of those only the ones checked in the `buttons` field (`ClickButtonMask`, multi-select, both by default; check — `Accepts(ClickButton)`). Events of other buttons (MMB etc.) and of unchecked ones are ignored entirely: no visuals, no click. The filter applies to programmatic presses too: `Press(ClickButton)` with an unchecked button does nothing, and so does `Press()` (LMB) with `Left` unchecked — hotkeys (`InputActionHandler`, `KeyboardHandler`) will not press such a button. An action bound to an unchecked button (`AddOnClick(action, button)` — `UIComponentButton` and `SetActionComponent` bind through it) is subscribed but will not fire until the button is checked: `Debug.LogWarning` on binding. Inspector `onClick[]` is not checked.

| Pointer button | Click | Virtual cursor (`VirtualCursorInputModule`) |
|---|---|---|
| LMB (`ClickButton.Left`) | `OnClick` + `onClick[]` | `PointerAction.BaseClick`; focus navigation Submit |
| RMB (`ClickButton.Right`) | `OnAltClick` | `PointerAction.ContextClick` |
| MMB and others | — (ignored) | `PointerAction.AltClick` |

The click registration mode is shared by both buttons. The press is tracked per button; the Pressed visual stays while at least one is held. `OnPressed` / `OnReleased` — press and release of any accepted button.

Events (Action): `OnClick` (LMB), `OnAltClick` (RMB), `OnPressed`, `OnReleased`, `OnHover`, `OnExit`.
UnityEvents (arrays): `onClick[]` (LMB), `onHover[]`, `onExit[]`.
External control: `Press()` / `Release()` — LMB, overloads `Press(ClickButton)` / `Release(ClickButton)` — the chosen button (subject to the `buttons` filter); `Accepts(ClickButton)` — whether the button takes this pointer button into account; `AddOnClick(UnityAction)` / `RemoveOnClick(UnityAction)` — LMB click, overloads `AddOnClick(UnityAction, ClickButton)` / `RemoveOnClick(UnityAction, ClickButton)` — click of the chosen button (RMB — `OnAltClick`).

Notes:
- `OnPointerEnter` keeps the Pressed visual when the button is still held (scenario: pressed → cursor leaves → cursor returns).
- `AddOnClick` is idempotent per "action + button" pair: a repeated subscription of the same `UnityAction` to the same button is ignored (via `_wrappedActions` dictionary); `RemoveOnClick` still detaches the wrapper. One action can be subscribed to both buttons.
- External `Press()`/`Release()` works in `OnClick` mode: the shift is treated as zero, and the time check still applies. `Release()` is idempotent — a no-op if that button was not pressed.
- `OnEnable` resets the press flags of all buttons, calls `uiStateSwitcher.ResetStates()` and forces the visual to `Free`. This prevents "the button was disabled while held → on re-enable it still appears Pressed". `OnDisable` only clears `_inBorders`; visual reset happens in `OnEnable`.

### ClickButton

Pointer button enum for `AdvancedButton` clicks and action binding (`UIComponentButton`, `SetActionComponent`): `Left` (LMB → `OnClick`), `Right` (RMB → `OnAltClick`). Extensible: a new button is a new value, its bit in `ClickButtonMask` and its handling in `AdvancedButton`.

### ClickButtonMask

`[Flags]` set of pointer buttons — the `AdvancedButton.buttons` filter: `None`, `Left`, `Right`; the value bit is `1 << (int)ClickButton`.

### DataStorage

Universal data container. Implements `IDataStorage : IDataSource`. FIFO search by type.

```csharp
storage.SetData(myModel);                    // full replacement of all data → OnUpdateLink
storage.SetData(new[] { a, b });             // full replacement with set     → OnUpdateLink
storage.AddData(extraData);                  // add/replace by type            → OnUpdateLink not fired
var model = storage.GetData<MyModel>();      // search by type
storage.OnUpdateLink += ReBindAll;           // re-bind all references
```

`OnUpdateLink` is link-level: fired only on full content replacement (`SetData`), which invalidates references previously obtained via `GetData<T>()`. `AddData` does not fire the event since existing references remain valid.

**Extension points for subclasses:**
- `Data` (`protected`) — direct access to the internal list from subclasses. Use with care: writing past `SetData`/`AddData` does not fire `OnUpdateLink`.
- `dataSwitcher` (`protected`) — control of the visual state from a subclass.
- `OnEnable()` / `OnDisable()` (`virtual`) — overridden in subclasses to hook extra logic (e.g. a reactive layer). Used in particular by `DataStorageTransport` (`AssetCacheSystem`), which loads a prefab by an addressable reference in `OnEnable` and releases it in `OnDisable`.

### DataCapturer

Late-binding bridge: `MonoBehaviour` source + reactive property name → `IDataStorage`. Implements `IDataStorage : IDataSource`. Configured in the inspector; in editor mode the property dropdown is built via reflection by filtering for `IReactiveData` (covers `IntData` / `BoolData` / `FloatData` / any `ReactiveValue<T>` descendant).

```csharp
// On the prefab:
//   source   = reference to any MonoBehaviour source
//   property = property name (picked via ValueSelector filtered by IReactiveData)

// Consumer (Pool item, generic handler, etc.):
capturer.OnUpdateLink += () =>
{
    var data = capturer.GetData<IntData>();  // reference to ReactiveValue
    data.OnUpdate += v => UpdateView(v);     // subscribe to value-level
};
```

Lifecycle:
- `Awake` — caches `PropertyInfo`. If the property is missing, logs the error, disables the component (`enabled = false`), and does not subscribe to the source.
- If the source implements `IDataSource`, subscribes to its `OnUpdateLink` to track recreation of reactive fields.
- `Start` — first `RefreshLink()` after all scene `Awake`s; consumers have time to subscribe.
- `RefreshLink` compares new and old references via `ReferenceEquals` and fires `OnUpdateLink` only on actual reference change.
- `OnDestroy` — unsubscribes from the source, nullifies cache.

Use case: bindings that cannot be hard-wired via `[UIComponentLink]` (attribute binding in widget code) — generic Pool items, template widgets, inspector-time wiring on prefabs. The source is always a `MonoBehaviour` — for `ScriptableObject` settings/presets use a direct `[SerializeField]` reference, not `DataCapturer`.

### CounterViewBase&lt;T&gt; (abstract)

Base component for a counter view with min/max/current value, an array of sliders, pulse animation, and threshold visual states. Extracting numbers from the model and subscribing to its reactive fields is the subclass's job; the base owns lifecycle, rendering, and state switching.

Subclass implements:
- `int GetValue()` — current value
- `int GetMinValue()` — range minimum
- `int GetMaxValue()` — range maximum
- `void Init()` — subscribe to the reactive fields of `Data`
- `void DeInit()` — symmetric unsubscribe (must be idempotent: `-= handler` on an empty event is a no-op, and access to the internal model reference must be null-guarded because `DeInit` can be called before the first `Init`)

The data model is accessed via `protected T Data`. The base automatically re-fetches this reference on `UpdateLink` (whenever the storage's contents are fully replaced).

**Lifecycle:**
- `OnEnable` → subscribes to `IDataStorage.OnUpdateLink`, calls `switcher.Set(Empty)`, then runs `UpdateLink()` once for initial setup.
- `UpdateLink` (internal) on every storage signal: `DeInit()` → re-fetch `Data` → null-guard → sync value cache → `Init()` → refresh all blocks (min/max/value/switcher/sliders). Same path for the initial enable and every subsequent re-link — the subclass's subscriptions move to the fresh model without leaks.
- `OnDisable` → unsubscribes from `OnUpdateLink` and calls `DeInit()`.

Inspector fields (all optional — the component works with any subset):

| Group | Field | Description |
|---|---|---|
| Source | `sourceValue` | `IDataStorage` (via `ClassFilter` + `AutoLink`) — data model source |
| Min Value UI | `min` (UIComponent), `patternMin = "{0}"` | Min text widget and its format pattern |
| Max Value UI | `max` (UIComponent), `patternMax = "{0}"` | Max text widget |
| Current Value UI | `value` (UIComponent), `patternValue = "{2} < {0} < {1}"` | Current value text widget. Receives three args: `{0}` = value, `{1}` = max, `{2}` = min |
| — | `sliders` (`SliderView[]`) | Array of animated sliders — each receives the same (value, max, min) |
| — | `tweenPulsation` (TweenerHub) | Pulse animation on value change |
| — | `switcher` (UIStateSwitcher over `CounterStates`) | Threshold visual states |
| Animations | `onUp` / `onDown` | Animate on increase / decrease |

`CounterStates` thresholds (based on fill percentage of the range):

| State | Condition |
|---|---|
| `Empty` | `value == minValue` |
| `Less20` | < 20% of range |
| `Less50` | < 50% |
| `Less80` | < 80% |
| `Less100` | ≥ 80% and < `maxValue` |
| `Fill` | `value == maxValue` |

Subclass API:
- `UpdateValue()` / `UpdateMinValue()` / `UpdateMaxValue()` — the subclass calls these from its own subscription handler on a reactive field to push a refresh through the corresponding block of UI.

### CounterViewAdvanced

Standalone component for the typical "three separate `IDataStorage`s, each holding an `IntData`" scenario. **Not a subclass** of `CounterViewBase<T>` — an independent reimplementation of the same UI behaviour (same `CounterStates` thresholds, same pulse-tween, same format patterns) with three separate sources that subscribes to `IntData.OnUpdate` for value/min/max on its own.

Differences vs. `CounterViewBase<T>`:
- Three sources instead of one (`sourceValue` / `sourceMin` / `sourceMax`) — convenient when min/max live in separate models or properties.
- A single `SliderView` instead of an array.
- No subclass required — works out of the box when data is exposed as `IntData`.
- Locked to `IntData` — for domain models with non-int fields or computed values, use `CounterViewBase<T>` with a subclass.

### SliderView

Animated Slider via `AsyncTween`.

```csharp
sliderView.Set(0.75f, 1f);   // value, max
```

| Field | Type | Description |
|-------|------|-------------|
| `slider` | `Slider` | Target slider |
| `delay` | `float` | Delay before animation (`[Range(0, 3)]`) |
| `duration` | `float` | Animation duration (0..1 sec) |
| `ease` | `EaseType` | Easing type |

Skips update if value and max are unchanged.

### SliderStepHandler

Step-wise slider change: public `Up()` / `Down()` shift the value by `step` — a share of the range or value units, per `mode`. Called from UnityEvents — buttons, `InputActionHandler` (e.g. on scroll or on keys of a layer enabled on slider hover), etc.

| Field | Type | Description |
|-------|------|-------------|
| `slider` | `Slider` | Target slider (`[AutoLink]`) |
| `mode` | `StepMode` | What the step is measured in: `RangeShare` — share of the range (`normalizedValue ± step`), `Value` — value units (`value ± step`). Default `RangeShare` |
| `step` | `float` | Step per call, `[Min(0)]`. Default 0.1 (with `RangeShare` — 10% of the range) |

The value is set through the slider itself: `minValue`/`maxValue` bounds, `wholeNumbers` and `onValueChanged` work as with dragging — settings and rollback (`RollbackControl`) pick up the change. With `wholeNumbers` a step smaller than one value unit is rounded — `Up`/`Down` may not move the value. At a range boundary the slider clamps the value; if it did not change — no `onValueChanged`.

### PointerEventsHandler

Separate reading of UGUI pointer events into UnityEvents — for cases that need distinct press and release (hold): `Button` and `AdvancedButton` expose only click in the inspector. Requires a raycast-target `Graphic` on the object or its children.

| Field | Event |
|-------|-------|
| `onPointerDown` | Press over the object |
| `onPointerUp` | Release after a press on the object — wherever the pointer is |
| `onPointerClick` | Click: press and release over the object, no drag |
| `onPointerEnter` | Pointer entered the object |
| `onPointerExit` | Pointer left the object |

The pointer button is not filtered — events come from any (LMB/RMB/MMB, touch).

Can be placed on an object with `AdvancedButton`: UGUI delivers the event to all handlers of the first object up the hierarchy — the button keeps its visuals and click, the handler provides separate press and release. If the object is disabled during a hold, `onPointerUp` does not arrive (UGUI does not send Up to a disabled object).

### AutoRectSetter

Auto-configure RectTransform via Inspector. `[ExecuteAlways]` — works in both Editor and Play mode.

Configurable parameters (each enabled by toggle):
- Borders (left, top, right, bottom, posZ)
- Anchors (anchorMin, anchorMax)
- Pivot
- Rotation (localEulerAngles)

`Apply()` — apply settings. `ReadFromCurrent()` — capture current RectTransform values.

### RawImageAspectHandler

Sets `AspectRatioFitter.aspectRatio` from the proportions of the `RawImage` texture: width / height of the shown area, taking `uvRect` into account. The fit mode (`aspectMode`) is set on the fitter itself. `[ExecuteAlways]` — works both in Editor and in Play.

| Field | Type | Description |
|------|-----|----------|
| `rawImage` | `RawImage` | Texture source (`[AutoLink]`) |
| `fitter` | `AspectRatioFitter` | Target fitter (`[AutoLink]`) |

Recalculation — on `OnEnable` and on `RawImage` graphic events: a texture change (`RegisterDirtyMaterialCallback`) and a `uvRect` change (`RegisterDirtyVerticesCallback`); no per-frame polling — suits textures assigned from code (a save preview in a slot etc.). The ratio is written only when it changed. `Refresh()` — recalculate manually.

### EnableDelayForChild

Delayed child object activation.

| Field | Type | Description |
|-------|------|-------------|
| `delay` | `float` | Delay (0..10 sec) |

`Awake` — deactivates all children. `OnEnable` — schedules activation via `TimeController.Call()`. `OnDisable` — deactivates. Marked `[ExecuteInEditMode]`: in the editor outside Play mode, children are activated immediately (no delay) — for layout preview.

### ScrollRectResetHandler

Resets `ScrollRect` to initial position (`normalizedPosition = Vector2.one`) on `Start`.

### LoaderWaitingHandler

"Don't show the UI until resources are loaded" handler. Accepts a `MonoBehaviour[]` array (filtered in the inspector by `[ClassFilter(typeof(INeedDelay))]`) and a `UIStateSwitcher` bound to the `DelayedState` enum (`Waiting`, `Ready`).

Internally uses `DelayedObserver` (`Vortex.Core.System.Models`) — waits for all `INeedDelay` to become ready, then switches the state to `Ready`. For every error it logs `Debug.LogError` with the failed source's type name.

```
OnEnable
  ├── stateSwitcher.Set(Waiting)
  └── new DelayedObserver(delayed, OnReady, OnError, callOnError)
       ├── OnReady → stateSwitcher.Set(Ready)
       └── OnError → Debug.LogError("[LoaderWaitingHandler] loading failed for {Type}")

OnDisable
  └── observer.Dispose()
```

Parameters:
- `delayed` (`MonoBehaviour[]` + `ClassFilter`) — delay sources. The inspector accepts only objects implementing `INeedDelay`.
- `callOnError` (`bool`, default `true`) — with `true` `Ready` is raised even after errors; with `false` the state stays `Waiting` forever after the first error.
- `stateSwitcher` (`UIStateSwitcher`) — must be configured against the `DelayedState` enum.

Typical use: placed next to a UI block that depends on Spine/Audio/Addressable loads. While waiting, the UI is hidden/replaced by a loader; once ready, it unfolds.

### Bool2StateSwitcherHandler / Int2StateSwitcherHandler

Drive a `UIStateSwitcher` from a reactive value in the linked `IDataStorage` (consumers, no logic of their own).

- **`Bool2StateSwitcherHandler`** — by `BoolData`: `true` → `SwitcherState.On`, `false` → `Off`. The switcher is configured against the `SwitcherState` enum.
- **`Int2StateSwitcherHandler`** — by `IntData`: state number = `IntData.Value` (switcher without enum binding, any number).

Both: the source is `storage` (`MonoBehaviour` + `[ClassFilter(typeof(IDataStorage))]` + `[AutoLink]`). They re-link on `OnUpdateLink` and react to `OnUpdateData` (data may arrive, for instance, via `DataStorageTransport`). Subscribe/relink in `OnEnable`, unsubscribe in `OnDisable`. A missing `IDataStorage`/`UIStateSwitcher` — `LogError`.

### Bool2ActiveHandler

Switches a layer on and off by `BoolData` from the linked `IDataStorage`: `true` — the layer is active, `false` — inactive. A lightweight variant of `Bool2StateSwitcherHandler` without a switcher. Example — the "focused" layer of a carousel item (`CarouselSystem/`).

| Field | Description |
|---|---|
| `storage` | `BoolData` source (`MonoBehaviour` + `[ClassFilter(typeof(IDataStorage))]` + `[AutoLink]`) |
| `layer` | The layer — a separate `GameObject`, neither the handler's own object nor its ancestor |

Lifecycle as in `Bool2StateSwitcherHandler`. The layer being the handler itself or its ancestor (having switched itself off, the handler would never switch back on), no layer set, or no `IDataStorage` — `LogError`, the handler does not subscribe. While there is no data, the layer stays as it is. No inversion.

### DropDown

Dropdown list component. Consists of four classes:

- `DropDownComponent` — controller: toggle open/close, configuration via `SetList(texts, callback, value)`. Supports sorting (`sorting`), `UnityEvent<int> onSelected`, `closeOnSelected`, `scrollSensitivity`, and `Prev`/`Next` stepping with the `cyclic` flag. When sorting is enabled, builds forward (`_map`) and reverse (`_mapBack`) index maps between sorted and original order. The list position is re-applied on **every** open (at the anchor point for the current direction), not cached from the first one — so the list does not lag behind a button that moved.
- `DropDownList` — Pool-based list, scroll-positions to selected element via `ScrollRect.normalizedPosition` (the reset also runs on reopening with the same contents, not only via `OnEnable` from `SetActive`). Caches text hash (`string.Join`) — with the same contents, only updates `Current` and scroll without recreating the pool. The `directionSwitcher` field (`UIStateSwitcher`) switches the visual state for the expansion direction.
- `DropDownItem` — list element. Receives `DropDownListModel` and `IntData` (index) via `IDataStorage`. Visually highlights current element via `UIComponent.SetSwitcher(SwitcherState.On/Off)`. Subscribes to `OnUpdateData` for refresh. `IsSelected` — the item is selected (read e.g. by `FocusDropDownSelected` from VirtualCursorSystem; named with future multi-select in mind).
- `DropDownListModel` — `IReactiveData` model: callbacks (select, close), texts, current selection, `closeOnSelected`, `ScrollSensitivity`. `Dispose()` clears subscribers.

**Expansion direction (`DropDownDirection`).** Enum `{ RightDown, RightTop, LeftDown, LeftTop }` (horizontal + vertical; value order = switcher state order, RightDown = 0 … LeftTop = 3). Default is `RightDown` (right-down). The `autoOrientation` flag enables auto-detection: the screen position of the base `target` point (via `RectTransformUtility.WorldToScreenPoint`, canvas camera; `null` for Overlay) is compared against the screen center — a button left of center expands the list to the right, above center expands downward (and vice versa), so it goes toward the center rather than off the edge. With the flag on, three extra anchor points `targetRightTop` / `targetLeftDown` / `targetLeftTop` appear in the inspector (Odin `[ShowIf]`); a missing point falls back to the mandatory `target` (RightDown). The resolved direction is passed to `DropDownList.Set(...)`, where `directionSwitcher` takes the matching state; the field is annotated with `[StateSwitcher(typeof(DropDownDirection))]`, so the switcher states are labeled with the enum values in the inspector (RightDown = 0 … LeftTop = 3).

**Stepping without expanding (`Prev` / `Next`).** Public methods that shift the selection by one position — for lists browsed with arrow buttons or a gamepad instead of being expanded. The step follows the **visible** order: it moves the index within the sorted list, i.e. the order in which the items appear in the expanded list; with `sorting` off, the visible and original orders coincide. From there the regular `Select(...)` runs — the index is mapped back to the original one via `_mapBack`, `_callback`, `onSelected` and `OnValueSelected` fire, and the button text updates; a list expanded at that moment picks up the new selection. The `cyclic` flag defines the edge behavior: on — stepping forward from the last item lands on the first (and vice versa); off — no step happens at all, with no callbacks fired. A call before initialization runs `SetList(dataList, null)` itself, exactly as `OpenList` does.

API:
```csharp
dropDown.SetList(texts, OnSelect, currentValue);  // configuration
dropDown.SetValue(3);                              // programmatic switch
dropDown.Next();                                   // step in visible order
dropDown.Prev();
int idx = dropDown.GetValue();                     // original index
string text = dropDown.GetValueItem();             // selected text
```

`Select()` callback always returns the original (unsorted) index via `_mapBack`.

The list is instantiated into the `Canvas` on first open, deactivated on close, destroyed when the controller is destroyed.

---

## Dependencies

| Dependency | Purpose |
|------------|---------|
| `Vortex.Unity.UI.StateSwitcher` | `UIStateSwitcher` — `AdvancedButton` visual states |
| `Vortex.Unity.UI.TweenerSystem.UniTaskTweener` | `AsyncTween`, `EaseType` — `SliderView` animation |
| `Vortex.Unity.AppSystem` | `TimeController` — deferred calls |
| `Vortex.Core.System` | `IDataSource`, `IDataStorage`, `IReactiveData` |
| `Vortex.Core.Extensions.ReactiveValues` | `ReactiveValue<T>`, `IntData`, `BoolData`, `FloatData` — `DataCapturer` property filter |
| `Vortex.Core.Extensions` | `ActionExt.Fire()` |
| Sirenix Odin Inspector | `ValueSelector`, `FoldoutGroup` — `DataCapturer` UX |
| TextMeshPro | TMP in `CounterView` |

---

## Edge Cases

| Situation | Behavior |
|-----------|----------|
| `AdvancedButton` in `OnClick`/`OnUpInBorders` mode inside a `ScrollRect` | When scrolling, `OnPointerClick` is not invoked — clicks are suppressed automatically |
| `AdvancedButton` in `OnUpAnywhere` mode inside a `ScrollRect` | Fires on any release (by the mode's contract, no drag protection) |
| `AdvancedButton.Press()` / `Release()` externally | Works without pointer events (LMB; with `ClickButton` — the chosen button); in `OnClick` mode the shift is treated as zero and the time check is applied |
| `AdvancedButton.AddOnClick(action)` repeated with the same `action` and the same button | Ignored (idempotent); `RemoveOnClick` still detaches the wrapper |
| `AdvancedButton`: MMB press (or any button other than LMB/RMB) | Ignored: no Pressed visual, no click, no `OnPressed`/`OnReleased` |
| `AdvancedButton`: press with a button unchecked in `buttons` (pointer or `Press`) | Ignored the same way as MMB |
| `AdvancedButton.AddOnClick(action, button)` with a button unchecked in `buttons` | The action is subscribed but does not fire; `Debug.LogWarning` on binding |
| `AdvancedButton`: an old prefab without the `buttons` field | Default value — both buttons, behaviour unchanged |
| `AdvancedButton`: RMB click | `OnAltClick`; `OnClick` and `onClick[]` are not invoked |
| `AdvancedButton.OnPointerEnter` after exit with the button held | The visual returns to Pressed rather than Hover |
| `CounterViewBase.OnEnable` with an empty source | NRE on `StorageValue.OnUpdateLink += ...` (fail-fast) |
| `DataStorage.GetData<T>()` — type not found | Returns `null` |
| `DataStorage.AddData()` — addition | `OnUpdateLink` not fired (link-level not violated) |
| `DataCapturer` — property renamed or missing | `Debug.LogError` + `enabled = false`; `Start`/`RefreshLink` do not run |
| `DataCapturer` — source implements `IDataSource` | Subscribes to source `OnUpdateLink`, `RefreshLink` on signal |
| `DataCapturer.RefreshLink` — reference unchanged | `OnUpdateLink` not fired (`ReferenceEquals`) |
| `DataCapturer` — `source` or property not assigned in inspector | NRE in `Awake` (fail-fast by canon) |
| `SliderView.Set()` — same value/max | Update skipped |
| `EnableDelayForChild` — `OnDisable` before delay | Children deactivated, timer removed |
| `AutoRectSetter` in Editor | Updates on `OnValidate` |
| `RawImageAspectHandler`: no texture, or its height (with `uvRect`) is zero | The fitter ratio is not changed |
| `RawImageAspectHandler`: `rawImage` or `fitter` not set | NRE in `OnEnable` (fail-fast) |
| `DropDownComponent.Prev()` / `Next()` at the list edge, `cyclic` off | No step, no callbacks fired |
| `DropDownComponent.Prev()` / `Next()` before the first `SetList` or open | Runs `SetList(dataList, null)` itself; with an empty `dataList` — silent exit |
| `DropDownComponent.Prev()` / `Next()` with `sorting` on | Steps in the visible (sorted) order; callbacks receive the original index |
