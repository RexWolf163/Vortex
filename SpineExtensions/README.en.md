# SpineExtensions

Bridge between the Vortex framework and Spine (Esoteric Software). Contains subpackages that use `Spine.Unity` directly and are therefore extracted from the core layers.

## Purpose

- Tween logic that switches skeleton states in sync with `TweenerHub` — single-clip and weighted-random flavours
- Spine animation scrub driven by a `FloatData` value (track time bound to a 0..1 parameter)
- Reaction of Spine skeletons to `GameStates` transitions (freeze on pause/loading)
- Skeleton skin swap via `UIStateSwitcher`
- Desync of identical animations (random offset on the active track)
- Animation link model (`SpineAnimationLink`: name, track, loop) with skeleton-based picking and test playback in the inspector
- "Incoming → target" chain (`AnimationChain`): a target animation played through an incoming one chosen by the channel's current animation, with a self-check and skeleton-based name picking in the inspector

Every Tween/Scrub class ships as a pair `SkeletonGraphic` (UGUI) / `SkeletonAnimation` (MeshRenderer) over a common generic base.

Out of scope: Spine runtime, asset import, skeleton rendering.

## Activation

The package is activated via `SdkSettingsSystem`: the `SdkSettings` asset (`Vortex → Configs → SDK Settings`), toggle **`spineExt`**. The field is annotated with `[DefineSymbol("USING_SPINE")]` and syncs the `USING_SPINE` symbol across Scripting Define Symbols of every platform when toggled.

The `ru.vortex.spine` assembly has `defineConstraints: ["USING_SPINE"]` — when the toggle is off, the module does not compile, is not built into the player, and does not reference `Spine.Unity`. The partial extension of `SdkSettings` lives in `DefineSettings/SdkSettings.Spine.cs` and is included only when the `sdk.settings.system` assembly is present (via `.asmref`).

## Assembly

A single asmdef for the entire module: **`ru.vortex.spine`** (at the `SpineExtensions/` root). The exception is the `Cutscenes` subpackage with its own `ru.vortex.spine.cutscene` assembly: it needs references to the cutscene package, audio and the database, which the rest of the module does not.

## Subfolders

| Subfolder | Purpose |
|-----------|---------|
| TweenerSystem | `TweenLogic` implementations: single-clip and weighted-random animation for `SkeletonGraphic` and `SkeletonAnimation` |
| UIs | Scene handlers: `FloatData`-driven scrub, Spine/`Animator` freeze on `GameStates`, desync, skin and `MeshRenderer` order switchers |
| Addressable | Addressable support for Spine: typed `AssetReferenceSkeletonDataAsset` reference, layer gate by skeleton readiness `SpineReadyGateHandler` |
| Links | Animation link model `SpineAnimationLink`, `MasterLink` attribute; "incoming → target" chain `AnimationChain` with the `Play` / `PlayInstant` controller and a self-check; Odin drawers with animation dropdowns and debug playback |
| DefineSettings | Partial extension of `SdkSettings` with the `spineExt` toggle (`USING_SPINE`) |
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

#### Self-check (`ISelfCheck`, editor only)

`AnimationChain` implements `ISelfCheck` (partial file `AnimationChain.SelfCheck.cs`). A plain serializable class is not a root of the "Self Checks" sweep — the holder adds the chain's issues itself. The same method feeds the inspector boxes.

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

Shared helpers of the `SpineAnimationLink` and `AnimationChain` drawers (`internal`, editor only): `SpineSkeletonLookup` — the "Spine skeleton" check and the property owner skipping lists; `SpineAnimationPopup` — the animation-name dropdown or a text field.

---

## Installation

1. Import the Spine Unity Runtime (Esoteric Software).
2. Open `Vortex → Configs → SDK Settings` and enable the **`spineExt`** toggle. The `USING_SPINE` symbol is added to every platform automatically.
3. Once the toggle is on, the `ru.vortex.spine` assembly starts compiling.

Disabling the toggle removes the symbol and turns SpineExtensions off entirely without any code changes.
