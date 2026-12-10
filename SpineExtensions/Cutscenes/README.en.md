# SpineExtensions — Cutscenes

> ⚠️ **Experimental package** — a companion of [CutsceneSystem](../../Unity/CutsceneSystem/README.en.md), which has not been battle-tested in production. The set and settings of the handlers may change along with it without backwards compatibility.

**Namespace:** `Vortex.SpineExtensions.Cutscenes`
**Assembly:** `ru.vortex.spine.cutscene` (defineConstraints: `USING_SPINE`)

---

## Purpose

Everything related to the Spine implementation of cutscenes for [`CutsceneSystem`](../../Unity/CutsceneSystem/README.en.md). The cutscene package itself knows nothing about Spine; this folder holds the handlers placed in the content prefab.

- `SpineCutsceneAutoNext` — auto-transition of a cutscene graph node at the end of an animation.
- `SpineCutsceneEventSounds` — sounds on animation events.
- `SpineCutsceneReadyGate` — a smooth cutscene entrance once the skeleton is ready.

The handlers accept either `SkeletonGraphic` or `SkeletonAnimation`: one of the two fields is assigned. If both are assigned, `SkeletonGraphic` is used.

Out of scope:

- Starting a phase animation — that is `SpineAnimationSwitch` in the content switcher state.
- Freezing the skeleton on pause — `SpinePauseHandler`.

The subpackage has its own assembly rather than the shared `ru.vortex.spine`: it needs references to the cutscene package, audio and the database, which the other Spine extensions do not.

---

## Dependencies

| Dependency | Purpose |
|---|---|
| `spine-unity`, `spine-csharp` | the skeleton, `AnimationState`, events |
| `Vortex.Unity.CutsceneSystem` | `CutsceneContentHandler`: `Next` — the auto-transition signal, `AddSound` — event sound registration |
| `Vortex.Core.AudioSystem`, `Vortex.Unity.AudioSystem` | `AudioController.PlaySoundWithControl`, the `Sound` record type |
| `Vortex.Core.DatabaseSystem`, `Vortex.Unity.DatabaseSystem` | `[DbRecord]` — picking a sound record |
| `Vortex.Unity.UI.TweenerSystem` | `TweenerHub` — revealing the content in `SpineCutsceneReadyGate` |

---

## SpineCutsceneAutoNext

When the current animation of the track completes a pass, the bus gets the "next" signal. It goes through the content handler (`CutsceneContentHandler.Next()`): the handler tells the bus which graph node is shown, and a signal from a node the graph has already left is dropped. In the graph such a node has an "on `Next`" transition.

| Field | Purpose |
|---|---|
| `content` | the cutscene content handler the signal goes through |
| `skeletonGraphic` / `skeletonAnimation` | the cutscene skeleton |
| `track` | the track whose animation end is awaited |

- Works while enabled and fires **once per enable**.
- **Holds the bus "next" lock** (through `CutsceneContentHandler.Lock`): takes it on enable, releases it when it fires and on disable. While the lock is locked, the `@cutscene_Play` and `@cutscene_Next` script commands wait for the animation to end — the player cannot cut it short, and text fast-forward does not move the graph off this node too early.
- The animation runs on the skeleton's game time (`unscaledTime` is off in the bases), so under speed-up — Naninovel fast-forward — its end, and the lock's with it, comes sooner.
- Placed on an object enabled by the state of a phase with auto-transition (`GameObjectsSwitch`). Phases that wait for a command must not have it.
- Only the current animation of the track counts: an animation mixing out does not produce the signal.
- On pause the skeleton is frozen, so there is no signal.

---

## SpineCutsceneEventSounds

Plays a sound database record on a skeleton event.

| Field | Purpose |
|---|---|
| `content` | the cutscene content handler — holds the event sounds |
| `skeletonGraphic` / `skeletonAnimation` | the cutscene skeleton |
| `sounds` | the table: event name → `Sound` record |

- The event name is picked from the skeleton's event list.
- Event sounds are light and repeat across cutscenes, so they come from the shared database and are not unloaded with the content.
- An event with no table row or with an empty sound is skipped.
- **Every sound is registered with the content handler** (`CutsceneContentHandler.AddSound`, see "Content sounds" in [CutsceneSystem](../../Unity/CutsceneSystem/README.en.md)). A phase change does not cut the sound; the show closing stops it.
- **Pause.** On pause the skeleton is frozen (`SpinePauseHandler`) — no new events. Sounds already playing are paused if the layout sends `PauseSounds` / `UnpauseSounds` to the content handler — in the bases this is the `[PauseControl]` object (see "Example"). Without it a sound plays to the end during pause.

---

## SpineCutsceneReadyGate

A smooth cutscene entrance once the skeleton is ready. Skeleton data (`SkeletonDataAsset.GetSkeletonData`) is parsed on the main thread when the skeleton layer is first enabled; with a large JSON this is a noticeable frame stall, after which the content used to pop in abruptly. The gate keeps the content hidden until the skeleton is ready and then reveals it with a tweener.

| Field | Purpose |
|---|---|
| `content` | the cutscene content handler — the "next" lock goes through it |
| `skeletonGraphic` / `skeletonAnimation` | the cutscene skeleton |
| `reveal` | the entrance `TweenerHub`: at the start point the content is hidden, forward reveals it |
| `frames` | how many frames after the skeleton is parsed the content stays hidden — a margin for the first render; 2 by default |

1. On enable it locks the bus "next" (`CutsceneContentHandler.Lock`): the script commands `@cutscene_Play` and `@cutscene_Next` wait until the cutscene is visible.
2. Every frame it checks the skeleton data. Not parsed yet — it starts the parse itself (if the skeleton layer is not enabled yet). The skeleton asset is not assigned — it waits.
3. After the parse it waits `frames` frames, then calls `reveal.Forward()` and releases the lock.

- Works once per enable; placed on the content prefab root.
- The parse frame stays heavy — the gate hides it rather than removes it. A binary skeleton export (`.skel`) parses fastest.
- **The `reveal` tweener preset must not have `offOnStartPoint`.** Otherwise the tweener disables the hidden object, the skeleton layer never gets enabled and never parses.
- `TweenerHub` sets the start point itself on enable — the content is hidden without extra setup. This also hides the skeleton setup-pose frame before the first animation.

Layout on the content root:

```
<content root>          CanvasGroup, TweenerHub (CanvasOpacityLogic → root CanvasGroup), SpineCutsceneReadyGate
```

## Example

`Example/baseSpine42Cutscene.prefab` and `Example/baseSpine43Cutscene.prefab` — content prefab bases of a Spine cutscene for Spine 4.2 and 4.3. Below — the 4.2 base: a world object, the root is a `Transform`, the skeleton is a `SkeletonAnimation`.

```
baseSpine42Cutscene     StateGraphView, CutsceneContentHandler, UIStateSwitcher
├── [AudioControl]      AdvancedMusicHandler, SpineCutsceneEventSounds; disabled
├── [AutoNextControl]   SpineCutsceneAutoNext; disabled
├── spine               SkeletonAnimation, SpinePauseHandler; disabled
└── [PauseControl]      UIStateSwitcher, GameStateHandler
```

The 4.3 base is a UI object: the root is a `RectTransform`, the skeleton is a `SkeletonGraphic` together with a `SkeletonAnimation` on the same object.

```
baseSpine43Cutscene     StateGraphView, CutsceneContentHandler, UIStateSwitcher
├── [AudioControl]      AdvancedMusicHandler, SpineCutsceneEventSounds; disabled
├── [AutoNextControl]   SpineCutsceneAutoNext; disabled
├── SkeletonGraphic     SkeletonGraphic, SkeletonAnimation, SpinePauseHandler
└── [PauseControl]      UIStateSwitcher, GameStateHandler
```

| State | Items |
|---|---|
| `End` | nothing — the state of the graph's end node |
| `Phase 1 (auto next)` | `GameObjectsSwitch` (`spine`, `[AudioControl]`); `SpineAnimationSwitch` without `loop`; `GameObjectsSwitch` (`[AutoNextControl]`) — the phase moves on by itself when the animation ends |
| `Phase 2 (loop)` | `GameObjectsSwitch` (`spine`, `[AudioControl]`); `SpineAnimationSwitch` with `loop` — the phase waits for the "next" command |

- **The order of state items matters:** enabling `spine` first, then `SpineAnimationSwitch`. The skeleton creates its `AnimationState` when the object is enabled.
- **`[AutoNextControl]` is switched off without delay**, the other objects use delayed switch-off. So the auto-transition is re-armed in every phase, while the skeleton and audio do not restart between phases.
- **Audio** uses [`AudioAdvancedControl`](../../Sdk/AudioAdvancedControl/README.en.md) handlers from the SDK. `[AudioControl]` holds the music (`AdvancedMusicHandler`) and the event sound table. The base has no ambient: a phase's ambient is a child layer of `[AudioControl]` with an `AdvancedSoundHandler`, enabled by the phase state through a `GameObjectsSwitch` with delayed switch-off.
- **Pause.** The skeleton is frozen by `SpinePauseHandler` on `GameStates.Paused`; music and ambient — by the `AudioAdvancedControl` handlers themselves. Event sounds are paused by `[PauseControl]`: `GameStateHandler` drives its switcher by `GameStates`, in the `Paused` state an `EventFire` item calls `CutsceneContentHandler.PauseSounds()`, in `Play` — `UnpauseSounds()`. The other states are empty. Pause is set only from `GameStates.Play`: outside a game session (`Off`) there is none.
- **The cutscene graph** is not set in the base: every cutscene has its own. `StateGraphView` is in `Restart` mode without a switch delay.

Your own cutscene:

1. Create a prefab variant.
2. Assign a `SkeletonDataAsset` in `SkeletonAnimation`.
3. Pick animations in the phase states instead of the `[NONE]` placeholder; a new phase is a new state.
4. Create the cutscene graph (`Database/State Graph`): a node per state with the same name, including `End`; link the phases with "on `Next`" transitions, the last one — to `End`. Assign the graph in `StateGraphView`. The View's Sync button reconciles states with nodes.
5. On `[AudioControl]`, fill in the event sound table and the music handler clips; phase ambient goes into layers (see above).

All the steps can be done by the [asset factory](../../../Plugins/AssetFactory/README.en.md); it creates and enables the ambient layers itself.

Limitations of the base:

- Until a skeleton is assigned, the switcher logs a state validation error in the editor.
- The base music handler, with auto start on and an empty clip list, logs `Debug.LogError` "Список клипов пуст" on enable. Without music, turn its `autoStart` off (the factory does this itself) or remove it. Do not take `[AudioControl]` out of the `GameObjectsSwitch` lists: the event sound table and the ambient layers live on it too.
- A cutscene under a canvas needs `SkeletonGraphic`: the skeleton component and the references to it in handlers and states are replaced by hand.

The base for a sprite cutscene lives in [`Sdk/CutsceneSystem`](../../Sdk/CutsceneSystem/README.en.md).

---

## Edge cases

| Situation | Behaviour |
|---|---|
| No skeleton assigned | `NullReferenceException` on enable |
| The skeleton has no data | `NullReferenceException` on enable |
| The track animation changed before the pass ended | the end of the new animation is awaited |
| The animation never finishes (empty, track not set) | no signal; the "next" lock stays locked until the object is disabled — script commands wait |
| An event appears in the table twice | the first row plays; if its sound is empty, nothing plays |
| `SpineCutsceneEventSounds` has no `content` set (a copy of the base, not a variant) | `NullReferenceException` on the first event with a sound |
| A prefab variant has no `[PauseControl]` | event sounds play to the end during pause; the skeleton and `AudioAdvancedControl` sounds pause as usual |
| `SpineCutsceneReadyGate`: the skeleton is unreadable | an error in the log, the content is revealed as is — the cutscene does not hang |
| `SpineCutsceneReadyGate`: the skeleton asset is never assigned | the content stays hidden, the "next" lock stays locked until the content is disabled |
| `SpineCutsceneReadyGate`: the `reveal` preset has `offOnStartPoint` on | the tweener disables the hidden object; on the content root the whole content is disabled |
