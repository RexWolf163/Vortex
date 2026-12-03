# SpineExtensions

Bridge between the Vortex framework and Spine (Esoteric Software). Contains subpackages that use `Spine.Unity` directly and are therefore extracted from the core layers.

## Purpose

- Tween logic that switches skeleton states in sync with `TweenerHub` — single-clip and weighted-random flavours
- Spine animation scrub driven by a `FloatData` value (track time bound to a 0..1 parameter)
- Reaction of Spine skeletons to `GameStates` transitions (freeze on pause/loading)
- Skeleton skin swap via `UIStateSwitcher`
- Desync of identical animations (random offset on the active track)
- Animation link model (`SpineAnimationLink`: name, track, loop) with skeleton-based picking and test playback in the inspector
- "Incoming → target" chain (`AnimationChain`): a target animation played through an incoming one chosen by the channel's current animation, with a self-check, skeleton-based name picking in the inspector and a handler that plays chains when the object is enabled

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
| UIs | Scene handlers: `FloatData`-driven scrub, Spine/`Animator` freeze on `GameStates`, desync, skin and `MeshRenderer` order switchers, enabling an object when an animation completes (`ActivateOnSpineCompleteHandler`) |
| Addressable | Addressable support for Spine: typed `AssetReferenceSkeletonDataAsset` reference, layer gate by skeleton readiness `SpineReadyGateHandler` |
| Links | Animation link model `SpineAnimationLink`, `MasterLink` attribute, shared editor dropdown helpers; Odin drawers with animation dropdowns and debug playback. Subfolder `AnimationChains` — the "incoming → target" chain `AnimationChain`: model with a self-check, the `Play` / `PlayInstant` controller, an `OnEnable` launch handler, drawers |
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
| `ru.vortex.unity.app` | `TimeController` (re-roll and desync scheduling) |
| `ru.vortex.sdk.game.core` | `GameController`, `GameStates` |
| `ru.vortex.system` | base abstractions (asmdef reference) |
| `sdk.settings.system` (via `.asmref`) | partial `SdkSettings` + `[DefineSymbol]` |
| `Unity.Addressables` | `AssetReferenceT<SkeletonDataAsset>` (the `Addressable/` subfolder, under `#if ENABLE_ADDRESSABLES`) |
| `ru.vortex.unity.assetcachesystem` | loading addressable skeletons via `AssetCache` (optional) |
| `UniTask` | async loading of addressable assets |
| `ru.vortex.unity.datatests.selfcheck` | `ISelfCheck`, `SelfCheckIssue` — the `AnimationChain` self-check (editor-only code) |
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
- It does not start the skeleton's animation — that is the holder's job (e.g. `AnimationChainOnEnableHandler`). The animation state is taken via `SpineCompat` and created on first access, so subscribing works even before the skeleton's `Awake`.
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

### AnimationChain — "incoming → target" chain

The code lives in the `Links/AnimationChains/` subfolder; each subfolder is a namespace segment:

| Subfolder | Namespace | Contents |
|-----------|-----------|----------|
| `Model` | `Vortex.SpineExtensions.Links.AnimationChains.Model` | `AnimationChain` (+ partial `AnimationChain.SelfCheck.cs`), `AnimationChainEntry` |
| `Controllers` | `Vortex.SpineExtensions.Links.AnimationChains.Controllers` | `AnimationChainController` — the `Play` / `PlayInstant` extension methods |
| `Handlers` | `Vortex.SpineExtensions.Links.AnimationChains.Handlers` | `AnimationChainOnEnableHandler` — plays chains on `OnEnable` |
| `Editor` | `Vortex.SpineExtensions.Links.AnimationChains.Editor` | `AnimationChainDrawer`, `AnimationChainEntryDrawer` (under `#if UNITY_EDITOR`; the folder has no assembly of its own) |

A `[Serializable]` model of a transition to a target animation through at most one incoming animation — on one channel of one skeleton. The model holds the skeleton and the channel itself: names are picked from that skeleton's animations, so typos and another skeleton's animations are ruled out. At runtime the model does not change and keeps no execution state; playback is done by the `AnimationChainController` extension methods.

| Member | Type | Description |
|--------|------|-------------|
| `Skeleton` | `Component` | Spine skeleton (`SkeletonGraphic` / `SkeletonAnimation`); the field has `[ClassFilter(typeof(IHasSkeletonDataAsset))]` |
| `Channel` | `int` | Channel (track), `[Min(0)]` |
| `Target` | `string` | Target animation, required |
| `Loop` | `bool` | Target loop (default `true`) |
| `DefaultIncoming` | `string` | Incoming animation when no condition matched; empty — target right away |
| `Entries` | `IReadOnlyList<AnimationChainEntry>` | Conditional incoming animations; the first matching row wins |

`AnimationChainEntry` is a `{Condition} => {Incoming}` row: the channel's animation at launch ⇒ the incoming animation (empty — target right away). An empty condition never matches (self-check error). A condition equal to the target is allowed.

Constructors for field defaults: `AnimationChain(target, defaultIncoming = "", loop = true, channel = 0)` — the skeleton is assigned in the inspector only; `AnimationChainEntry(condition, incoming)`.

```csharp
using Vortex.SpineExtensions.Links.AnimationChains.Controllers; // Play / PlayInstant
using Vortex.SpineExtensions.Links.AnimationChains.Model;       // AnimationChain

[SerializeField] private AnimationChain stand = new("idle_stand");

public void StandUp() => stand.Play();        // incoming by the channel's current animation, then idle_stand
public void StandNow() => stand.PlayInstant(); // idle_stand right away
```

#### Playback (`AnimationChainController`)

- **`Play()`** — the incoming animation is chosen by the channel's current entry:
  - empty channel (no entry or the service empty animation) — the default incoming, rows are not looked at;
  - otherwise — the first row whose condition equals the current animation's name (ordinal, empty conditions skipped); none matched — the default incoming;
  - empty incoming — same as `PlayInstant`;
  - otherwise the incoming animation is set without loop (`SetAnimation`, the channel's queue is cleared) and the target is queued (`AddAnimation`) with a delay equal to the incoming animation's duration. The target starts exactly when the incoming one ends; mixing per the skeleton's settings happens afterwards, from the incoming animation's last frame. The stock delay 0 would start the target earlier by the mix duration and "eat" a short incoming animation.
- **`PlayInstant()`** — the target right away (`SetAnimation`). "Instant" means "without incoming", not "without mixing": mixing follows the skeleton's settings.
- **Current entry** — the last one set on the channel, even while it is still mixing; a finished non-looping animation holding its last frame is current too. A repeated `Play` during the incoming animation looks up the previous launch's incoming animation in the table. To avoid replaying the incoming animation from the target, add a `{target} => [NONE]` row.
- **Set and release.** No subscriptions, state or cancellation; the methods return nothing — subscribe to events through the skeleton itself.

#### Edge cases

| Situation | Behavior |
|-----------|----------|
| Skeleton empty or destroyed; the component has no animation state (not a skeleton or data not loaded); channel < 0; target empty or missing from the skeleton; the chosen incoming animation missing from the skeleton | `Debug.LogError` with the reason, target, channel and skeleton name (log context — the skeleton); the channel is untouched. The holder is unknown to the chain — find it through the call stack |
| Skeleton data not assigned or not loaded yet (e.g. an addressable `SkeletonDataAsset` before it is ready) | "no animation state" error, no deferred launch. An early call (e.g. from another component's `Awake`) works when data is assigned: Spine initializes the skeleton on the first access to its state |
| External `SetAnimation` / `SetEmptyAnimation` / `ClearTrack` before the target starts | Spine removes the target from the queue |
| External `AddAnimation` after `Play` returns | goes after the target |
| A handler of a Spine event dispatched inside the incoming `SetAnimation` changes the channel itself (including `AddAnimation` or a nested launch) | the target is not queued — the nested call wins |
| A launch from a `Start` handler of an entry on the same channel that sets the same animation again | Spine's event dispatch never ends (hang, growing memory) — a consumer error |
| Skeleton disabled | the queue stands still; after re-enabling the incoming animation finishes and the target starts. Interrupting the transition is the holder's job: overwrite the channel in its own `OnDisable` |
| Very large channel number | no upper bound: Spine allocates the channel array by the number and walks it every frame |

#### AnimationChainOnEnableHandler — play on enable

A `MonoBehaviour` holding a list of chains `chains`: on every `OnEnable` it calls `Play()` for each chain in list order. Chain configuration errors are logged by the controller, and the channel is left untouched. Disabling the handler does not interrupt a transition already started.

| Field | Type | Description |
|-------|------|-------------|
| `chains` | `AnimationChain[]` | Chains played on enable, in list order |
| `disableOnComplete` | `bool` | Deactivate its own GameObject once every launched chain is resolved |

**`disableOnComplete`.** No timers — Spine track entry events only. After `Play()` the handler finds the target's entry on the channel (queued after the incoming one or set right away) and subscribes to its `Complete` and `Dispose`:
- **finished** — the entry's first `Complete` (for a looping target — the end of the first loop; also when it was interrupted but finished while mixing out);
- **broken off** — the entry went to `Dispose` without finishing: removed from the queue by an external `SetAnimation` / `ClearTrack`, overridden by a later chain on the same channel, interrupted and removed. A broken-off chain is not awaited;
- once nothing is left to wait for (all finished or broken off) — `gameObject.SetActive(false)`. Re-activating the object plays the chains again.

| Situation | Behavior |
|-----------|----------|
| The chain launch did not happen (configuration error, the channel's entry unchanged) | the chain is not awaited |
| Nothing to wait for by the end of `OnEnable` (no chain launched, the list is empty, or all broke off while later chains were launched) | the object stays active: Unity forbids changing activity during activation, and there is no deferred deactivation |
| The object is deactivated externally before completion | subscriptions are removed in `OnDisable`, waiting is reset |
| Skeleton on the same GameObject | is deactivated together with the handler |

- Implements `ISelfCheck` (editor only): the issues of all chains with `chains[i].…` paths — the component is picked up by the "Self Checks" sweep itself.
- A skeleton whose Addressables data is not loaded yet at `OnEnable` produces the "no animation state" error with no deferred launch. Enable the handler once the skeleton is ready (e.g. on an object from `SpineReadyGateHandler`'s `targets`).

#### Self-check (`ISelfCheck`, editor only)

`AnimationChain` implements `ISelfCheck` (partial file `Model/AnimationChain.SelfCheck.cs`). A plain serializable class is not a root of the "Self Checks" sweep — the holder adds the chain's issues itself. The same method feeds the inspector boxes.

```csharp
#if UNITY_EDITOR // ISelfCheck, SelfCheckIssue and AddNested exist in the editor only
public IReadOnlyList<SelfCheckIssue> SelfCheck()
{
    var issues = new List<SelfCheckIssue>();
    issues.AddNested(nameof(stand), stand);
    return issues;
}
#endif
```

| Case | Kind | Path |
|------|------|------|
| Skeleton empty or not a Spine skeleton | `Error` | `skeleton` |
| Skeleton data not assigned or unreadable — names are not checked | `NoContext` | `skeleton` |
| Channel < 0 | `Error` | `channel` |
| Target empty | `Error` | `target` |
| Name missing from the skeleton | `Error` | `target`, `defaultIncoming`, `entries[i].condition`, `entries[i].incoming` |
| Condition empty | `Error` | `entries[i].condition` |
| Condition repeated (the first row wins) | `Error` on every repeat after the first | `entries[i].condition` |

Do not add an optional, unfilled chain to the holder's self-check: the empty skeleton and target will produce errors.

#### Inspector (Odin, editor only)

- Skeleton and channel — Odin's stock drawing; target row — name | Loop; default incoming — a dropdown with `[NONE]`.
- Rows — Odin's stock list, each row is `[condition] => [incoming]` (the incoming one has `[NONE]`).
- Names are picked from the skeleton's animations (searchable popup); without a Spine skeleton — as text. A stored name missing from the skeleton looks like the placeholder — the box shows the error.
- Self-check boxes: errors in one block, warnings and "no context" in another.
- **Play** / **PlayInstant** buttons — only with an assigned Spine skeleton, enabled in Play Mode; they call the same controller methods, do not change data and do not get into the build.
- Unreadable skeleton data (e.g. not re-exported after moving to Spine 4.3) breaks drawing with an exception — editor fast-fail.

Shared helpers of the `SpineAnimationLink` and `AnimationChain` drawers (`internal`, editor only; they live in `Links/`, namespace `Vortex.SpineExtensions.Links` — visible from `AnimationChains` without a `using`): `SpineSkeletonLookup` — the "Spine skeleton" check and the property owner skipping lists; `SpineAnimationPopup` — the animation-name dropdown or a text field.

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

- It does not start the skeleton's animation — that is the holder's job (e.g. `AnimationChainOnEnableHandler`: Spine plays the initial animation only on first initialization, so a pooled effect has to start it again).
- No effect or the skeleton has no animation state — `Debug.LogError` on enable, this handler does not end the effect.

Example of a sequential effect (prefab `PersephoneAttackBolt`): `cast` plays on spawn; `ActivateOnSpineCompleteHandler` enables `slash` at its end + 0.1 s; `EffectReleaseOnSpineCompleteHandler` ends the effect at the end of `slash`; the `[SafetyTimer]` safety layer ends it if the normal end never comes.

---

## Installation

1. Import the Spine Unity Runtime (Esoteric Software).
2. Open `Vortex → Configs → SDK Settings` and enable the **`spineExt`** toggle. The `USING_SPINE` symbol is added to every platform automatically.
3. Once the toggle is on, the `ru.vortex.spine` assembly starts compiling.

Disabling the toggle removes the symbol and turns SpineExtensions off entirely without any code changes.
