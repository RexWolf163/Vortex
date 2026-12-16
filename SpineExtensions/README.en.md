# SpineExtensions

Bridge between the Vortex framework and Spine (Esoteric Software). Contains subpackages that use `Spine.Unity` directly and are therefore extracted from the core layers.

## Purpose

- Tween logic that switches skeleton states in sync with `TweenerHub` — single-clip and weighted-random flavours
- Spine animation scrub driven by a `FloatData` value (track time bound to a 0..1 parameter)
- Reaction of Spine skeletons to `GameStates` transitions (freeze on pause/loading)
- Skeleton skin swap via `UIStateSwitcher`
- Bringing a skeleton into an animated state through a chain of animations via `UIStateSwitcher` — taking the channel's initial animation into account, with step and chain callbacks (`SpineAnimationSequenceSwitch`)
- Desync of identical animations (random offset on the active track)
- Animation link model (`SpineAnimationLink`: name, track, loop) with skeleton-based picking and test playback in the inspector

Every Tween/Scrub class ships as a pair `SkeletonGraphic` (UGUI) / `SkeletonAnimation` (MeshRenderer) over a common generic base.

Out of scope: Spine runtime, asset import, skeleton rendering.

## Activation

The package is activated via `SdkSettingsSystem`: the `SdkSettings` asset (`Vortex → Configs → SDK Settings`), toggle **`spineExt`**. The field is annotated with `[DefineSymbol("USING_SPINE")]` and syncs the `USING_SPINE` symbol across Scripting Define Symbols of every platform when toggled.

The `ru.vortex.spine` assembly has `defineConstraints: ["USING_SPINE"]` — when the toggle is off, the module does not compile, is not built into the player, and does not reference `Spine.Unity`. The partial extension of `SdkSettings` lives in `DefineSettings/SdkSettings.Spine.cs` and is included only when the `sdk.settings.system` assembly is present (via `.asmref`).

## Assembly

A single asmdef for the entire module: **`ru.vortex.spine`** (at the `SpineExtensions/` root). The exceptions are subpackages with their own assemblies, whose references the rest of the module does not need:
- `Cutscenes` — `ru.vortex.spine.cutscene` (cutscene package, audio, database);
- `Effects` — `ru.vortex.spine.effects` (the effects package `ru.vortex.sdk.effectspawn`).

## Subfolders

| Subfolder | Purpose |
|-----------|---------|
| TweenerSystem | `TweenLogic` implementations: single-clip and weighted-random animation for `SkeletonGraphic` and `SkeletonAnimation` |
| UIs | Scene handlers: `FloatData`-driven scrub, Spine/`Animator` freeze on `GameStates`, desync, skin, animation, animation chain and `MeshRenderer` order switchers, enabling an object when an animation completes (`ActivateOnSpineCompleteHandler`) |
| Addressable | Addressable support for Spine: typed `AssetReferenceSkeletonDataAsset` reference, layer gate by skeleton readiness `SpineReadyGateHandler` |
| Links | Animation link model `SpineAnimationLink`, `MasterLink` attribute, shared editor dropdown helpers; Odin drawers with animation dropdowns and debug playback |
| DefineSettings | Partial extension of `SdkSettings` with the `spineExt` toggle (`USING_SPINE`) |
| Effects | Spine handlers for `EffectSpawnSystem` effects: `EffectTargetSpineHandler` — a Spine bone on the effect's target; `EffectReleaseOnSpineCompleteHandler` — ends the effect when an animation completes. Own assembly `ru.vortex.spine.effects` |
| [Cutscenes](Cutscenes/README.en.md) *(experimental)* | Spine implementation of cutscenes for `CutsceneSystem`: phase auto-transition at the end of an animation, event sounds. Own assembly `ru.vortex.spine.cutscene` |

## Dependencies

| Dependency | Purpose |
|------------|---------|
| `spine-unity` | `SkeletonGraphic`, `SkeletonAnimation`, `AnimationState`, `SkeletonData`, `TrackEntry` |
| `ru.vortex.unity.ui.misc` | base `TweenLogic`, `DataStorageView<T>`, `StateItem` |
| `ru.vortex.extensions` | `IsNullOrWhitespace`, `ActionExt`, `ReactiveValue`/`FloatData` |
| `ru.vortex.unity.editortools` | `[ValueSelector]`, `[AutoLink]`, `[ClassFilter]`, `[ClassLabel]` attributes |
| `ru.vortex.unity.app` | `TimeController` (re-roll and desync scheduling), `Timer` (chain step time) |
| `ru.vortex.sdk.game.core` | `GameController`, `GameStates` |
| `ru.vortex.unity.conditionslogic`, `ru.vortex.core.conditionslogic` | `OneShotConditions` — entry conditions of the animation chain |
| `ru.vortex.system` | base abstractions (asmdef reference) |
| `sdk.settings.system` (via `.asmref`) | partial `SdkSettings` + `[DefineSymbol]` |
| `Unity.Addressables` | `AssetReferenceT<SkeletonDataAsset>` (the `Addressable/` subfolder, under `#if ENABLE_ADDRESSABLES`) |
| `ru.vortex.unity.assetcachesystem` | loading addressable skeletons via `AssetCache` (optional) |
| `UniTask` | async loading of addressable assets |
| Sirenix Odin Inspector | `[InfoBox]`, `[OnValueChanged]`, `[OnInspectorGUI]`, `[HideReferenceObjectPicker]` |
| `ru.vortex.sdk.effectspawn` | `Effects` subpackage only (own assembly): `EffectView.Target` and `Release()`, base `EffectTargetFollowerBase` |

> The module references both layer-2 (Unity) and layer-3 (Sdk) assemblies. This is intentional: a single assembly under `USING_SPINE` is easier to manage; isolation from the rest of the framework is provided by the constraint, not by layer separation.

---

## TweenerSystem

**Namespace:** `Vortex.SpineExtensions.TweenerSystem`

Every class is a `TweenLogic` implementation invoked by `TweenerHub`. Each family is built as `Base<TSkeleton>` plus two ready-to-use `[Serializable]` subclasses:

| Class | Base | Skeleton type |
|-------|------|---------------|
| `SpineAnimationLogic` | `SpineAnimationLogicBase<SkeletonGraphic>` | UGUI |
| `SpineSkeletonAnimationLogic` | `SpineAnimationLogicBase<SkeletonAnimation>` | MeshRenderer |
| `SpineAnimationRandomLogic` | `SpineAnimationRandomLogicBase<SkeletonGraphic>` | UGUI |
| `SpineSkeletonAnimationRandomLogic` | `SpineAnimationRandomLogicBase<SkeletonAnimation>` | MeshRenderer |

The base `skeleton` field is constrained with `[ClassFilter(typeof(IAnimationStateComponent), typeof(IHasSkeletonDataAsset))]` — both interfaces are provided by Spine and are shared by UGUI and Mesh variants.

### SpineAnimationLogicBase&lt;T&gt; — single animation

Binary switching principle:
- `value == 0` → idle animation `animationIdle0`
- `value == 1` → idle animation `animationIdle1`
- intermediate value, forward direction → `animationFrw` then `animationIdle1`
- intermediate value, back direction → `animationBack` then `animationIdle0`

If the corresponding animation is missing (or set to `[NONE]`) the switch in that direction is skipped.

| Field | Type | Description |
|-------|------|-------------|
| `skeleton` | `TSkeleton` | Target skeleton |
| `animationChannel` | `byte` (0..10) | AnimationState track index |
| `animationIdle0` | `string` (selector) | Idle animation in Back position |
| `animationIdle1` | `string` (selector) | Idle animation in Forward position |
| `animationFrw` | `string` (selector) | Transition into Forward |
| `animationBack` | `string` (selector) | Transition into Back |
| `skipIfNotEqual` | `bool` | Run transition only when matching idle is currently playing |

`SwitchOn` / `SwitchOff` toggle `skeleton.gameObject` activity (matches `TweenPreset.offOnStartPoint/EndPoint`).

In Editor `[ValueSelector("GetListAnimations")]` populates the dropdown from `skeleton.SkeletonDataAsset` plus a `[NONE]` entry.

### SpineAnimationRandomLogicBase&lt;T&gt; — weighted random animation

Behaviour mirrors the single-clip variant, but each of the four animation fields becomes an array of `SpineAnimationVariant` (name + weight 0..100). On every switch the actual clip is drawn at random with probability proportional to weight.

| Field | Type | Description |
|-------|------|-------------|
| `skeleton` | `TSkeleton` | Target skeleton |
| `animationChannel` | `byte` (0..10) | AnimationState track index |
| `animationsIdle0` | `SpineAnimationVariant[]` | Idle variants in Back |
| `animationsIdle1` | `SpineAnimationVariant[]` | Idle variants in Forward |
| `animationsFrw` | `SpineAnimationVariant[]` | Transition-into-Forward variants |
| `animationsBack` | `SpineAnimationVariant[]` | Transition-into-Back variants |
| `skipIfNotEqual` | `bool` | Run the transition only when one of the matching idle variants is active |

**Idle re-roll.** If an idle array contains more than one variant, a `TimeController.Call` is scheduled for the duration of the current clip — when it fires, a new random variant is picked and the cycle repeats. This produces a "living" idle with rotating variations. The schedule is cancelled on any new switch (`CancelIdleReroll` → `TimeController.RemoveCall(this)`).

**Inspector.** `SpineAnimationVariant` is drawn with `[ClassLabel("$Label")]` showing the clip name and computed probability share (`weight / Σweights`). Share recomputation runs via `[OnValueChanged]`; when `skeleton` changes the variant arrays receive a fresh name list.

### Edge cases (shared by both families)

| Situation | Behaviour |
|-----------|-----------|
| Transition animation missing / array empty | Switch in that direction is skipped |
| `skipIfNotEqual = true`, different animation active | Transition is not started |
| Idle animation empty | `SetEmptyAnimation` is applied to the channel |
| Repeated call during transition | Ignored (`_isRunningState` flag) |
| Sum of variant weights ≤ 0 | No clip is picked, the switch is cancelled |

---

## UIs

**Namespace:** `Vortex.SpineExtensions.UIs`

### SpineAnimationScrubHandler / SpineSkeletonAnimationScrubHandler

A scrub handler: binds the track time of a Spine animation to a `FloatData` value (0..1). Shipped as a pair over a common base `SpineAnimationScrubHandlerBase<TSkeleton>` which inherits `DataStorageView<FloatData>` (the data source is any `IDataStorage`).

The animation is applied to the channel with `TimeScale = 0` (Spine's regular playback is frozen), and `TrackTime` is written manually in `OnDataUpdated`:

```
track.TrackTime = Mathf.Clamp01(Data.Value) * track.Animation.Duration;
```

Spine then applies the pose in `LateUpdate`.

| Field | Type | Description |
|-------|------|-------------|
| `skeleton` | `TSkeleton` | Target skeleton |
| `animationName` | `string` (selector) | Animation placed on the scrub track |
| `channel` | `byte` (0..10) | AnimationState track index |
| `source` | `IDataStorage` (from `DataStorageView`) | `FloatData` source |

`DeInit` clears the track via `SetEmptyAnimation`.

| Subclass | Skeleton type |
|----------|---------------|
| `SpineAnimationScrubHandler` | `SkeletonGraphic` (UGUI) |
| `SpineSkeletonAnimationScrubHandler` | `SkeletonAnimation` (MeshRenderer) |

### SpinePauseHandler

A `MonoBehaviour` handler that pauses the skeleton on Loading/Paused. Supports both `SkeletonGraphic` and `SkeletonAnimation` on the same object — both fields are bound via `[AutoLink]`.

The pause mechanism differs per skeleton type: `SkeletonGraphic` is driven by its built-in `freeze` flag; `SkeletonAnimation` is paused by toggling the MonoBehaviour itself (`enabled = false`). When the component is disabled, Unity does not invoke its `Update` or `LateUpdate`, and `AnimationState` physically does not advance — regardless of what external code writes into the component's fields.

> `timeScale = 0` and `updateMode = UpdateMode.Nothing` are intentionally not used. In projects with external Spine-actor pollers (typical case: Naninovel character actor — its update loop overwrites `timeScale` every frame for fast-forward / skip-mode), both settings are clobbered within 1–2 frames and the skeleton keeps animating. A Unity-disabled MonoBehaviour cannot be re-enabled by such a poller — external systems work through their own Actor layer, not by holding direct references to Spine components.

| Field | Type | Description |
|-------|------|-------------|
| `spine` | `SkeletonGraphic` | UGUI skeleton (optional) |
| `spineAnimation` | `SkeletonAnimation` | Mesh skeleton (optional) |

Reaction to `GameController.OnGameStateChanged`:

| `GameStates` | `spine.freeze` | `spineAnimation.enabled` |
|--------------|----------------|--------------------------|
| `Off`, `Play`, `Win`, `Fail` | `false` | `true` |
| `Loading`, `Paused` | `true` | `false` |

Subscribe/unsubscribe lives in `OnEnable`/`OnDisable`.

### SpineRandomizationStart

A desync handler for identical animations: on `OnEnable` it queues a call via `TimeController.Accumulate` that offsets the current track's `TrackTime` to a random value in `[0; Animation.Duration]`. Useful when several copies of the same skeleton are on stage and their phases need to be spread apart.

| Field | Type | Description |
|-------|------|-------------|
| `skeletonGraphic` | `SkeletonGraphic` | UGUI skeleton (optional), `[AutoLink]` |
| `skeletonAnimation` | `SkeletonAnimation` | Mesh skeleton (optional), `[AutoLink]` |
| `channelAnimation` | `int` (0..10) | Track index to offset |

Cancellation of the queued call lives in `OnDisable` (`TimeController.RemoveCall(this)`).

### SpineSkinSwitch

A `StateItem` for `UIStateSwitcher`: when the owning state activates, it applies the configured skin to the skeleton.

| Field | Type | Description |
|-------|------|-------------|
| `skin` | `string` (selector) | Skin name from `SkeletonData.Skins` |
| `spine` | `SkeletonGraphic` | Target skeleton |

`Set()` invokes `Skeleton.SetSkin` + `SetSlotsToSetupPose` + `UpdateMesh`. In the `UIStateSwitcher` inspector dropdown the entry is registered as **Animator Control → Switch Spine Skin**.

### SpineAnimationSwitch

A `StateItem` for `UIStateSwitcher`: when the owning state activates, it plays the configured animation on the skeleton. Supports both `SkeletonGraphic` and `SkeletonAnimation` (mutually exclusive fields).

| Field | Type | Description |
|-------|------|-------------|
| `animationName` | `string` (selector) | Animation name from `SkeletonData.Animations`; the list starts with `[NONE]` — clears the track instead of playing |
| `spine` | `SkeletonGraphic` | UGUI skeleton (mutually exclusive with `spineAnimation`) |
| `spineAnimation` | `SkeletonAnimation` | Mesh skeleton (mutually exclusive with `spine`) |
| `channel` | `int` (0..10) | AnimationState track |
| `loop` | `bool` | Looping (default `true`) |

`Set()` invokes `AnimationState.SetAnimation(channel, animationName, loop)` on the assigned skeleton, or — if `[NONE]` is selected — `SetEmptyAnimation(channel, 0)` (instantly clears the track). `DefaultState()` is empty — the animation is not reset in the default state on its own (use a dedicated state with `[NONE]` to clear). In the `UIStateSwitcher` inspector dropdown the entry is registered as **Animator Control → Switch Spine Animation**.

### SpineAnimationSequenceSwitch

A `StateItem` for `UIStateSwitcher`: brings the skeleton into an animated state through a chain of animations, taking the channel's initial state into account. The target state is the last step of the list. In the `UIStateSwitcher` inspector dropdown the entry is registered as **Animator Control → Spine Animation Sequence**.

| Field | Type | Description |
|-------|------|-------------|
| `spine` | `SkeletonGraphic` | UGUI skeleton (mutually exclusive with `spineAnimation`; if both are set, the chain runs on `spine`) |
| `spineAnimation` | `SkeletonAnimation` | Mesh skeleton |
| `steps` | `SpineSequenceStep[]` | Steps in order |
| `loopLast` | `bool` | The last step loops (default); off — it holds its last frame |
| `onSequenceComplete` | `UnityEvent` | *Advanced.* Chain completion callback |
| `channel` | `int` (0..10) | *Advanced.* AnimationState channel |
| `waitCycleEnd` | `bool` | *Advanced.* The first step is queued after the end of the channel's current cycle (mixing ends at the cycle end); off — right away |
| `conditions` | `OneShotConditions` | *Advanced.* Entry conditions, checked once in `Set()` |

`SpineSequenceStep` — a chain step:

| Field | Type | Description |
|-------|------|-------------|
| `animation` | `string` (selector) | The step's animation, picked from the skeleton's animations |
| `duration` | `float` (≥ 0) | Step time. `0` — until the animation ends, by the Spine `Complete` event (for the last step — the end of the first loop). Above 0 — that many seconds from the step start, by a `Timer`; while the game is paused (`GameStates.Paused`) the countdown is frozen |
| `onComplete` | `UnityEvent` | Step completion callback |

**`Set()`:**
1. Entry conditions not met — nothing happens, no callbacks.
2. Setup error (no steps, no skeleton, no animation state, or a step animation missing from the skeleton) — `Debug.LogError`, the channel is untouched.
3. The channel already plays the list's last animation (compared by name, the loop flag is ignored) — early exit: the channel's queue after it is cleared, `onSequenceComplete` is invoked at the end of the frame (outside the switcher's switching).
4. Otherwise the steps play one after another (`SetAnimation`; the first step with `waitCycleEnd` — `AddAnimation` after the current entry). When a step ends, the next one is set and the finished step's `onComplete` is invoked; when the last one ends — its `onComplete` and `onSequenceComplete`.

**Behavior:**
- A step ending by the `Complete` event is handled in the nearest `TimeController` `LateUpdate` (`TimeController.Accumulate`; Spine updates in `Update`, so this is usually the same frame): callbacks are not invoked inside Spine's event dispatch, and a step with a zero-length animation does not finish in the same dispatch it was set in.
- Break-off: the current step's entry receives `Interrupt` (another animation was set on the channel) or `Dispose` (the entry was removed, `ClearTrack`) — the chain is cancelled silently, no further callbacks.
- `DefaultState()` and `Dispose()` cancel the chain (subscriptions, timer, deferred calls); a step still waiting in Spine's queue (`waitCycleEnd`) is removed from the queue. The playing animation is left as is — the next state sets it.
- If the last step's `onComplete` cancels the chain (e.g. switches the switcher), `onSequenceComplete` is not invoked.
- Outside Play Mode `Set()` sets the last step right away (pose preview), without conditions or callbacks.
- `Clone()` (state duplication in the editor) does not copy the conditions: their elements are `[SerializeReference]`.

### AnimatorPauseHandler

A `MonoBehaviour` handler that freezes a Unity `Animator` (not Spine) based on game state. The target is wired via `[AutoLink]`.

| Field | Type | Description |
|-------|------|-------------|
| `animator` | `Animator` | Target animator, `[AutoLink]` |

Reaction to `GameController.OnGameStateChanged`:

| `GameStates` | Action |
|--------------|--------|
| `Off`, `Play`, `Win`, `Fail` | `UnPause()` — restores the saved `animator.speed` |
| `Loading`, `Paused` | `Pause()` — saves current speed, `animator.speed = 0` |

Subscription happens in `OnEnable` (with an immediate call), unsubscription and `UnPause()` in `OnDisable`. The `Pause`/`UnPause` methods are exposed as Odin buttons (`[Button, HorizontalGroup]`).

### MeshRendererOrderSwitch

A `StateItem` for `UIStateSwitcher`: when the owning state activates it sets `sortingOrder` on an array of `MeshRenderer`, and `DefaultState()` returns it to `0`.

| Field | Type | Description |
|-------|------|-------------|
| `order` | `int` (`[Min(1)]`) | Sorting order in the active state |
| `meshRenderers` | `MeshRenderer[]` | Target renderers |

In the `UIStateSwitcher` inspector dropdown the entry is registered as **Animator Control → Switch MeshRenderer Order**.

### ActivateOnSpineCompleteHandler — enable an object when an animation completes

When the handler is enabled it disables `target`, waits for the first Spine `Complete` event on channel `channel` of skeleton `skeleton`, and after `delay` seconds enables `target`. Once per enable; there is no timer object — the skeleton event plus a delay countdown in `Update`.

| Field | Type | Description |
|-------|------|-------------|
| `skeleton` | `Component` (`[ClassFilter(typeof(IHasSkeletonDataAsset))]`) | Spine skeleton (`SkeletonGraphic` / `SkeletonAnimation`) whose animation end we wait for |
| `channel` | `int` (`[Min(0)]`) | Channel (track) |
| `delay` | `float` (`[Min(0)]`) | Delay after completion, seconds of game time (`Time.deltaTime`, like the skeleton); 0 — immediately |
| `target` | `GameObject` | What gets enabled |

- The handler is the only one controlling `target`'s activity: it disables it on every enable, so a pooled object does not start a cycle enabled.
- It does not start the skeleton's animation — that is the holder's job. The animation state is taken via `SpineCompat` and created on first access, so subscribing works even before the skeleton's `Awake`.
- Disabling the handler before it fires cancels the wait. Game pause does not stop the delay (nor the Spine animation).
- A skeleton without an animation state or an empty `target` — `Debug.LogError` on enable, `target` is not enabled.

---

## Addressable

**Namespace:** `Vortex.SpineExtensions.Addressable`

Support for loading Spine skeletons through Addressables — so the heavy `SkeletonDataAsset` (atlas + meshes + animations) is not resident the whole time but pulled in on demand.

### AssetReferenceSkeletonDataAsset (`#if ENABLE_ADDRESSABLES`)

A typed concrete wrapper `AssetReferenceT<SkeletonDataAsset>` (Addressables ships none built-in, same as for `AudioClip`). `[Serializable]`, constructor from `string guid`. Used in fields where the skeleton is linked by an addressable reference instead of a direct `SkeletonDataAsset` reference — the inspector picker is filtered to `SkeletonDataAsset`, and the asset loads on demand.

### SpineReadyGateHandler

A `MonoBehaviour` gate: keeps a set of UI layers disabled until the skeleton has its `skeletonDataAsset` (typical case — the skeleton is loaded by an addressable reference asynchronously, and the layer must not show before it is ready).

| Field | Type | Description |
|-------|------|-------------|
| `skeletonAnimation` | `SkeletonAnimation` | Mesh skeleton (optional), `[AutoLink]` |
| `skeletonGraphic` | `SkeletonGraphic` | UGUI skeleton (optional), `[AutoLink]` |
| `targets` | `GameObject[]` | Layers gated by skeleton readiness |

Lifecycle:
- `Awake` — disables all `targets` (it is recommended to keep them disabled in the editor too; there is an editor button `PreparingForStart` for that).
- `OnEnable` — queues `Check` via `TimeController.Accumulate`.
- `Check` — if the assigned skeleton's `skeletonDataAsset == null` (not loaded yet), reschedules itself for the next tick; once the data is present, enables all `targets`.
- `OnDisable` — `TimeController.RemoveCall(this)` and disables `targets` again.

> The gate checks **only** the appearance of `skeletonDataAsset`; it does not track data loss after loading. It is an entry gate, not an observer.

### SpineAnimationLogicBase and asmdef

The `ru.vortex.spine` assembly gained references to `Unity.Addressables`, `ru.vortex.unity.assetcachesystem`, `UniTask` (for addressable skeleton loading). The logic of the `TweenLogic` classes themselves (`SpineAnimationLogicBase` etc.) did not change — this is only the assembly prep for the addressable subfolder. `defineConstraints: ["USING_SPINE"]` is preserved; addressable-specific code is additionally guarded with `#if ENABLE_ADDRESSABLES`.

---

## Links

**Namespace:** `Vortex.SpineExtensions.Links`

### SpineAnimationLink — animation link model

A `[Serializable]` class: pure data, convenient for linking in the inspector. Playback is done by the holder — the code that reads the fields; the type plays nothing by itself.

| Member | Type | Description |
|--------|------|-------------|
| `Animation` | `string` | Skeleton animation name; empty — not set |
| `Track` | `int` | Playback track (≥ 0) |
| `Loop` | `bool` | Looped playback (default `false`) |
| `IsEmpty` | `bool` | Animation not set |

Constructor `SpineAnimationLink(animation, track, loop = false)` — for field defaults.

```csharp
[SerializeField] private SkeletonGraphic spine;

[SerializeField, MasterLink(nameof(spine))]
private SpineAnimationLink idle = new("idle", 0, true);

private void PlayIdle()
{
    if (!idle.IsEmpty)
        spine.AnimationState.SetAnimation(idle.Track, idle.Animation, idle.Loop);
}
```

### MasterLink — skeleton binding

`[MasterLink("fieldName")]` on a `SpineAnimationLink` field: the name of a field of the same object holding the skeleton — `SkeletonGraphic` or `SkeletonAnimation` (any component with `IAnimationStateComponent` and `IHasSkeletonDataAsset`). For an array element the owner is the object holding the array.

### Inspector (Odin drawer, editor only)

One row: animation | track | Loop | Play/Stop.

- **With `MasterLink`** — the animation is picked from the skeleton's animations (searchable popup, `[NONE]` — not set); Play / Stop button.
- **Without the attribute** — the animation name is a text field, no button.
- `MasterLink` field not found or not a skeleton — an error under the row; an empty field is not an error (no dropdown, name as text).

Debug playback — Play Mode only (the button is disabled in the editor):
- **Play** — `SetAnimation` on the track and with the loop flag from the fields; the playback track is remembered.
- **Stop** — `SetEmptyAnimation` (mix 0) on the remembered track.
- Stop is shown while the remembered track holds exactly the entry started from the inspector; if the animation finished on its own or code replaced it — Play again.

Debugging does not change the link data and does not get into the build.

Drawer helpers (`internal`, editor only; they live in `Links/`): `SpineSkeletonLookup` — the "Spine skeleton" check and the property owner skipping lists; `SpineAnimationPopup` — the animation-name dropdown or a text field.

---

## Effects

**Namespace:** `Vortex.SpineExtensions.Effects` · **Assembly:** `ru.vortex.spine.effects` (references: `ru.vortex.sdk.effectspawn`, `ru.vortex.spine`, `ru.vortex.unity.editortools`, `spine-unity`, `spine-csharp`; `defineConstraints: USING_SPINE`)

### EffectTargetSpineHandler — a Spine bone on the effect's target

A handler for an `EffectSpawnSystem` effect prefab: while the effect is active, every frame it places a Spine bone object at the world position of the effect's target (`EffectView.Target`, spawn parameter `effectTarget`). It derives from `EffectTargetFollowerBase` from the effects package: behavior without a target, on target loss and on a setup error is shared — see the `EffectSpawnSystem` README, section "Effect target".

| Field | Type | Description |
|-------|------|-------------|
| `effect` | `EffectView` | The effect whose target sets the position; empty — the parents' `EffectView` |
| `bone` | `SkeletonUtilityBone` | The bone object under external control |

The bone is put under external control with spine-unity tools:
1. On the skeleton object (`SkeletonGraphic` / `SkeletonAnimation`) — `SkeletonUtility`; under it, the bone root `SkeletonUtility-SkeletonRoot`.
2. Under the root — an object with `SkeletonUtilityBone`: the bone name, mode **Override**, **position** enabled (rotation and scale as needed).
3. A reference to this object goes into the handler's `bone` field.

The skeleton takes the bone position from the object in the `UpdateLocal` phase, on top of the animation. The handler runs with execution order −1 — before Spine components, so the bone lands on the target in the same frame. The skeleton's constraints then pick it up: for example, an IK aiming a projectile at the target bone.

A bone not in Override mode or without position is a setup error: logged when the effect is enabled, the bone is left untouched for this cycle.

### EffectReleaseOnSpineCompleteHandler — end the effect when an animation completes

The first Spine `Complete` event on channel `channel` of skeleton `skeleton` after the handler is enabled returns the effect to the pool (`EffectView.Release()`). No timers — only the skeleton event. For an effect that ends only this way, `EffectView.duration` is set to 0 (no auto-release); for a safety net against a "stuck" effect see the `EffectSpawnSystem` README, section "Ending the effect from its components".

| Field | Type | Description |
|-------|------|-------------|
| `effect` | `EffectView` | The effect to end; empty — the parents' `EffectView` |
| `skeleton` | `Component` (`[ClassFilter(typeof(IHasSkeletonDataAsset))]`) | The skeleton whose animation end ends the effect |
| `channel` | `int` (`[Min(0)]`) | Channel (track) |

- It does not start the skeleton's animation — that is the holder's job (Spine plays the initial animation only on first initialization, so a pooled effect has to start it again).
- No effect or the skeleton has no animation state — `Debug.LogError` on enable, this handler does not end the effect.

Example of a sequential effect (prefab `PersephoneAttackBolt`): `cast` plays on spawn; `ActivateOnSpineCompleteHandler` enables `slash` at its end + 0.1 s; `EffectReleaseOnSpineCompleteHandler` ends the effect at the end of `slash`; the `[SafetyTimer]` safety layer ends it if the normal end never comes.

---

## Installation

1. Import the Spine Unity Runtime (Esoteric Software).
2. Open `Vortex → Configs → SDK Settings` and enable the **`spineExt`** toggle. The `USING_SPINE` symbol is added to every platform automatically.
3. Once the toggle is on, the `ru.vortex.spine` assembly starts compiling.

Disabling the toggle removes the symbol and turns SpineExtensions off entirely without any code changes.
