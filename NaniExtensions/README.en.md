# NaniExtensions

Bridge between the Vortex framework and the Naninovel visual novel engine. Contains subpackages across different layers.

## Purpose

- Volume settings translation from Vortex to Naninovel
- Nani scene management from Vortex (pause, stop, actor reset)
- Multi-channel localization (default, dialogue, voice)
- Saving Naninovel variables and the position inside a script in a Vortex save (position — *experimental*)
- Save name from the playing script (a logic for `SaveNameGeneratorSystem`)
- Editor tools: Naninovel variables panel, script link validator

Out of scope: Naninovel scripts, scene content, Spine asset configuration.

## Subpackages

| Subpackage | Assembly | Layer | Purpose |
|------------|----------|-------|---------|
| [Core](Core/) | `ru.vortex.nani.core` | 3 | `NaniWrapper` — lazy access to Naninovel services |
| [AudioSystem](AudioSystem/) | `ru.vortex.nani.audiosystem` | 3 | Volume translation, Nani audio control, `NaniVoicePlayBus` |
| [CutsceneSystem](CutsceneSystem/README.en.md) *(experimental)* | `ru.vortex.nani.cutscenes` | 3 | Script commands for cutscenes: `@cutscene_Play`, `@cutscene_Next`, `@cutscene_Stop`, `@cutscene_Skip` |
| [LocalizationSystem](LocalizationSystem/) | `ru.vortex.nani.localization` | 2 | Localization driver with channels |
| [QuestSystem](QuestSystem/) | `ru.vortex.nani.quests` (+ `.editor`) | 3 | `NaniPlayerState` quest condition — reacts to Nani player start/stop; quest logics on Naninovel variables: `NaniVariableValueComparation` (compare), `NaniVariableValueWait` (wait for a comparison), `NaniExpressionComparation` (Naninovel expression with a formula check button); quest logics on scripts: `RunNaniScript` (launches a script via `NaniWrapper.PlayScript`, implements `INaniScriptLaunch`), `WaitStopNaniScript` (waits for a script to stop; with `waitSubScripts` — also for scripts it moved to via transitions, see below); the coordinator that restores a quest chain's position on load; a Data Tests check for quests with position saving (`.editor`) (`defineConstraints`: `USING_VORTEX_QUESTS`, `USING_NANINOVELL`) |
| [SaveSystem](SaveSystem/) | `ru.vortex.nani.saves` (+ `.editor`) | 3 | `NaniDataSaveController` — saves/restores Nani variables via `GameController`; position saving inside a script *(experimental)*: the save point handler, the position and scene snapshot, the seam that applies a snapshot; a Data Tests check for scripts (`.editor`) |
| [SaveNameGeneratorSystem](SaveNameGeneratorSystem/) | `ru.vortex.nani.savenamegenerator` | 3 | `NaniScriptSaveNameLogic` — save name logic from the playing script for the `Vortex/Sdk/SaveNameGeneratorSystem` package (`defineConstraints`: `USING_VORTEX_SAVE_NAME_GENERATOR`, `USING_NANINOVELL`) |
| [Misc](Misc/) | `ru.vortex.nani.misc` | 3 | Scene-glue handlers (active speaker, dialog bubble, emotions, Z-position, gallery test tools, Naninovel input mute, script player control, the position-save sign) |
| [CustomVariablesDashboard](CustomVariablesDashboard/) | `ru.vortex.nani.variables.dashboard` (+ `.editor`) | 3 | Naninovel variables panel: values in Play Mode, a link map to `.nani` scripts and Vortex quests, "lost" variables. The `INaniVariableReference` contract for quest objects |
| [NaniScriptLinks](NaniScriptLinks/) | `ru.vortex.nani.script.links` (+ `.editor`) | 3 | `.nani` script link validator: orphans (nothing launches or jumps into them), unused labels, broken `@goto`/`@gosub`/`@choice` links, exclusions. The `INaniScriptLaunch` contract for quest logics that launch a script |

The whole Nani package family is activated via the `USING_NANINOVELL` symbol, set by the `naninovellExt` toggle (`SdkSettings`, `[DefineSymbol("USING_NANINOVELL")]` attribute).

---

## Core

**Namespace:** `Vortex.NaniExtensions.Core`

`NaniWrapper` — static class with lazy-cached access to Naninovel services via `Engine.GetService<T>()`.

### Available Services

`AudioManager`, `StateManager`, `L10N`, `CommunityL10N`, `ScriptPlayer`, `BackgroundManager`, `CharacterManager`, `TextPrinterManager`, `ChoiceHandlerManager`, `UnlockableManager`, `UIManager`, `VariablesManager`, `InputManager`

### Lifecycle

- `[RuntimeInitializeOnLoadMethod]` — subscribes to `GameController.OnNewGame`, `OnLoadGame`, `OnGameStateChanged`
- **Session boundary** — a new game, the reset on load, `Off/Win/Fail`: a new epoch (`SessionEpoch`), the start gate is taken away, the chain state is reset, the "playing" flag drops (if something was playing — `OnNaniStop` on the next frame)
- `OnNewGame` → session boundary, `ScriptPlayer.Stop()` + `ScriptPlayer.ResetService()` + `ResetNani()` + `VariablesManager.ResetAllVariables()`
- Save load → a reset once per load on the `Loading → Play` transition: session boundary, `ScriptPlayer.Stop()` + `ScriptPlayer.ResetService()` + `ResetNani()`. The transition comes strictly before `OnLoadGame` subscribers (quest restore, the position coordinator) and after the engine is ready: the reset does not depend on subscription order and does not wipe what the restore has set. `OnLoadGame` is an empty call. `ResetService` gives a clean player baseline — fixes "script not loaded" for the "played → Naninovel unloaded → save-load without engine restart" case. Not moved into the shared `ResetNani` (it threw on teardown paths)
- `GameStates.Off/Win/Fail` → session boundary, `ScriptPlayer.Stop()` + `ResetNani()`

### API

| Method | Description |
|--------|-------------|
| `ResetNani()` | Stop all audio, reset variables, hide backgrounds, characters, text printers, reset choices |
| `PlayScript(path, beforeLoad, token, savePosition, sourceQuestGuid, sourceWaitStopOrdinal)` | The single entry point for starting a script, guarded by a gate — see below. The last three parameters start a chain with position saving (see SaveSystem); pass them by name only |
| `IsStartingScript` | `true` while the start gate is held: a start through `PlayScript` (`Load` in flight, `Play` not called yet) or a position restore |
| `SessionEpoch` | Session epoch: changes on every session boundary. Used to check that remembered data belongs to the current session |
| `TryAcquireStartGate()` / `HoldsStartGate(ticket)` / `ReleaseStartGate(ticket)` | A start gate ticket for your own mechanism — see "Gate and ticket" |
| `LoadHeld(ticket, path, index)` / `PlayHeld(ticket, path, index, restored)` | Load and play under a ticket |
| `SetChainState(ticket, root, resumable, guid, ordinal, variables)` | Set the chain state under a ticket; a `null` root — no chain |
| `ChainRootScript` | Root of the script chain: the path of the last start through `PlayScript`; `null` after the chain stops, a new game, a load and a session exit — see "Chain root" |
| `TryGetResumableChain(out root, out guid, out ordinal, out variables)` | The state of a chain started with position saving, in one read; `false` — no such chain |
| `AddSavePoint(holder, inverted)` / `RemoveSavePoint(holder)` / `SavePositionAllowed` | Position save points and the "saving with position allowed" sign — see SaveSystem |
| `OnSceneRestored` | Event: playback started from a saved position. Subscribers are isolated — one throwing does not affect the rest |
| `NaniIsPlaying()` | `true` if **the start gate is held**, ScriptPlayer is playing **or a choice handler is visible** (both extra checks are load-bearing — see below) |
| `MuteInput(holder)` / `UnmuteInput(holder)` | Disables Naninovel input while at least one holder holds it — see below |

### PlayScript — the start gate

Start scripts **only** through `NaniWrapper.PlayScript`, never via `ScriptPlayer.LoadAndPlay` directly.

`LoadAndPlay` is `await IScriptLoader.Load(path)` followed by `ScriptPlayer.Play(path)`, and there is an async window between them: `Load` performs actor preloading (prefab instantiation, appearance loading) spanning dozens of frames. Inside that window `ScriptPlayer.Playing` is still `false`, so the player looks idle. The next `Load` releases resources the previous one prepared: under `ResourcePolicy.Conservative` (the project setting) the previous loaded lists are unloaded, under `Optimistic` — `UnloadAll()`. The first call then reaches `Play` and throws `Failed to get '<path>' resource of type 'Naninovel.Script': not loaded`.

`PlayScript` serialises starts: until one call has travelled `Load → Play`, the others wait on the gate. The gate flag is folded into `NaniIsPlaying()`, so callers waiting for "Naninovel to become free" (e.g. `RunNaniScript`) no longer slip into the window. `PlayScript` releases its gate on exceptions too — a failed load never blocks subsequent starts.

`beforeLoad` runs **after** the gate is taken and **before** `Load`; put there any preparation that would tear a concurrent cycle apart outside the lock (the typical case: `ScriptPlayer.ResetService()` in the gallery). `token` cancels only the wait on the gate; a `Load` already in flight is not interrupted.

**Boundaries.** The lock covers starts through `PlayScript` and ticket holders (see below). A session boundary takes the gate away and changes the epoch: a start begun before it does not call `Play` (a warning in the log), a caller waiting on the gate leaves without starting. A `Load` already in flight for a stale start runs to the end, but the next load waits for it — two loads never run in parallel. While that wait lasts, cancelling the token does not abort the start. Starts that bypass the gate (`LoadAndPlay` directly) are out of scope.

**Chain root.** After `beforeLoad` and before `Load`, `PlayScript` writes the path into `ChainRootScript`, so waiters see whose chain is starting already inside the `Load→Play` window. Transitions `@goto`/`@gosub`/`@return`, including `@choice … goto:`, do not change the root: the scripts they lead to continue the same chain. Only the gate changes the root, so a start that bypasses it (`LoadAndPlay` called directly — editor tools, Naninovel menus, the console) is indistinguishable from a transition and is out of scope for the root. The root tells what started the chain, not what is playing now: whether anything plays — `NaniIsPlaying()`. A confirmed chain stop resets the root before `OnNaniStop`. Used by `WaitStopNaniScript` with `waitSubScripts`.

The root is part of the chain state. Besides it, the state holds the "started with position saving" mark, the source (quest GUID and the number of the catching `WaitStopNaniScript`) and Naninovel variables at the moment of the start. The state is replaced as a whole — by a start through the gate, `SetChainState` or a reset — never field by field.

### Gate and ticket

The start gate is owned by a `NaniStartTicket`. Your own mechanism (e.g. a position restore) works like this:

1. `TryAcquireStartGate()` — take the gate synchronously; `null` — it is held.
2. `LoadHeld(ticket, path)` — load the script. It first waits for loads in flight; `false` — the ticket was lost on a session boundary.
3. `SetChainState(ticket, …)` — set the chain state (throws if the ticket does not own the gate).
4. `PlayHeld(ticket, path, index, restored)` — start playback and release the gate; `restored` raises `OnSceneRestored`.

After every `await` — `HoldsStartGate(ticket)`. On normal paths the holder releases the gate itself (`ReleaseStartGate`; someone else's gate is left alone). An exception from `LoadHeld` or `PlayHeld` does not release the gate (fail-fast): scripts stay blocked until the next session boundary.

### MuteInput — disabling Naninovel input

Needed for text input over a Nani scene. Naninovel subscribes to input actions directly, so input bus mutes (`InputMapMuteHandler`) do not override it. Naninovel's blocking UI (`AddBlockingUI`) does not fit either: Submit, Cancel and Delete have `AlwaysProcess` in the input configuration — exactly the input field's Enter, Esc and Backspace.

The mute is held per holder (`MultiLock`): the first holder stores `IInputManager.ProcessInput` and turns it off, the last one restores the stored value. From the layout — `NaniInputMuteHandler` (see Misc).

**This is a workaround** — `ProcessInput` is a shared flag without an owner:
- the flag is part of Naninovel's game state — saving the game while muted writes `false`;
- a save load or `@processInput` while muted changes the flag, and the last holder leaving overwrites that value with the stored one;
- a holder arriving before the engine is ready mutes nothing; if the engine is destroyed by the time the last holder leaves, there is nothing to restore.

### Requested save during a scene

`NaniWrapper` holds the requested-save lock (`GameController.SaveLock`) while a script is starting or playing. The exception is where the `SavePositionAllowed` sign is on: saving with a position is allowed there, and the lock is open. So `GameController.RequestSave()` in the middle of a scene waits for the nearest save point or the end of the scene; no separate setup is needed.

- No save points in the layout — the request waits for the end of the scene.
- Outside a scene the wrapper does not hold the lock: battles and other places where saving is not possible are covered by their own layout (`SaveLockHandler` from `Sdk/Core`).
- Save buttons are not affected by the lock: the layout still gates them (see SaveSystem → "Layout boundaries").

### Playback events

```csharp
public static event Action OnNaniStart;   // script playback began
public static event Action OnNaniStop;     // script playback stopped (settled)
```

Both derive from `ScriptPlayer.OnPlay`/`OnStop`, but are filtered through `NaniIsPlaying()` and a **one-frame settle debounce** so transient stops are not reported:

- **`@if` / `goto` / script switch** route through `ScriptPlayer.Resume()`, which synchronously calls `Stop()` (→ `OnStop`, `Playing == false`) and then re-creates the play routine (→ `OnPlay`, `Playing == true`) within the same frame. Reporting this pair would emit a spurious `OnNaniStop`/`OnNaniStart` on every branch.
- Therefore a **stop is confirmed one frame later**: on stop the decision is deferred and `NaniIsPlaying()` is re-checked next frame — if playback resumed (Resume re-created the routine), the stop is suppressed; a matching `OnPlay` in the same frame also cancels the pending stop. A **start is reported immediately** (and cancels any pending stop).
- A **real stop** (`Stop()` with no following `Resume`) stays `false` through the next frame → `OnNaniStop` fires (deferred by one frame).
- The **choice check in `NaniIsPlaying()` stays** — a visible choice handler counts as "playing". This is a separate, multi-frame case (`@stop` + shown choices): playback stays `false` for many frames while waiting for input, so the one-frame debounce cannot cover it. Without the choice check `OnNaniStop` would fire on every choice. **All** choice-handler actors are checked, not just the first: with a custom handler (`@choice handler:X`) there are several actors, their order depends on creation order, and the visible one may not be first — in that case a choice was mistaken for a stop.
- The **`IsStartingScript` check in `NaniIsPlaying()`** covers a third multi-frame case — the window between `Load` and `Play` (see `PlayScript`). Side effect on the event contract: while the gate is held `OnNaniStop` will not fire, because the deferred stop confirmation also consults `NaniIsPlaying()`. Semantically correct (a script switch is not a stop), but it shifts subscriber timing.

Contract: `OnNaniStop` is delivered one frame late; a synchronous `Stop→Play` pair (including a script switch via `Play()`) is treated as continued playback and emits no start/stop. If a signal on script *switch* is needed, subscribe to `ScriptPlayer.OnPlay` directly (a different `PlayedScript`).

### NaniSessionService

Adapter that wraps `Naninovel.Engine` into the `IGameSessionService` contract from `Sdk/Core`. Registers automatically via `[RuntimeInitializeOnLoadMethod]`. Once registered, `GameController` awaits `Engine.Initialized` before every transition to `Play` (after `NewGame` and `OnLoad`). Previously this wait was hard-wired into `Sdk/Core` — now Sdk/Core has no knowledge of Naninovel, and the dependency lives exclusively here.

```csharp
public sealed class NaniSessionService : IGameSessionService
{
    public bool IsReady => Engine.Initialized;
    public string Name => "Naninovel.Engine";
}
```

### LogicChainsExt — `NaninovelInitialized`

A condition for logic chains (`LogicChainsSystem`), located in `Core/LogicChainsExt/`. A `UnityCondition` subclass that waits for `Engine.Initialized` (via `Engine.OnInitializationFinished`).

Symmetric to the `SystemsLoaded` condition from `ru.vortex.unity.logicconditions` (which waits for `App.Running`): placed **on the same connector**, together they form a conjunction — the chain transitions only when both subsystems, Vortex and Naninovel, are ready, regardless of which finishes first. A typical use is the "Waiting Loading" step of an app loader chain (a detailed example is in the `LogicChainsSystem (Unity)` README).

It appears in the chain condition dropdowns automatically as long as `ru.vortex.nani.core` is present.

---

## AudioSystem

**Namespace:** `Vortex.NaniExtensions.AudioSystem`, `Audio`

### NaniVortexAudioConnector

Volume settings translation from Vortex channels → Naninovel.

- Channels (`bgm`, `sfx`, `voice`, `voiceCutscene`) loaded from `AudioChannelsConfig` via partial extension `AudioChannelsConfigExtNani`
- When `GameStates.Off` — settings changes are immediately projected to Nani
- During active game — only via explicit calls `GetNaniBgmVolume()`, `GetNaniSfxVolume()`, `GetNaniVoiceVolume()`
- `SetCutsceneMode(bool)` — switches voice volume source between `voiceChannel` and `voiceCutsceneChannel`

### AudioNaniController

Nani audio control from Vortex.

| Method | Description |
|--------|-------------|
| `StopNaniMusic()` | Pause current BGM, save path to `PausedMusicPath` |
| `PlayNaniMusic()` | Resume BGM from `PausedMusicPath` |
| `StopNaniVoice()` | Stop voice |
| `StopNaniSfx()` | Stop all SFX |

### AudioChannelsConfigExtNani

Partial extension of `AudioChannelsConfig` (assembly `ru.vortex.unity.audiosystem.ext`). Adds 4 fields with `[AudioChannelName]` attribute for mapping Nani channels to Vortex channels.

### NaniVoicePlayBus

Event bus for line start / line end. Joins two sources — `ITextPrinterManager` and `IAudioManager` — into a single contract:

```csharp
public static event Action<string> OnVoiceStart;   // authorId of the speaker
public static event Action<string> OnVoiceStop;    // authorId of the speaker
```

Voice playback is detected by polling `IAudioManager.GetPlayedVoice()`. The bus correctly catches:
- end of voice (path → null);
- voice switch to a different actor (pathA → pathB) even without a null gap in between;
- "silent transition" (the same author continues with a new voice track — the animator stays in Forward, neither Stop nor Start is emitted);
- a line without a voice — Stop is emitted on `PrintFinished` so the subscriber does not get stuck in the "speaking" state when no next `PrintStarted` follows (end of dialog, pause for a choice).

Algorithm:
1. `OnPrintStarted` — close the previous line (if it had no voice), emit `OnVoiceStart`, start/continue the polling loop, run an immediate `PollVoice()` reconciliation (voice might already be playing by the time the event fires: `@print` awaits `PlayVoice` before firing).
2. The polling loop via `TimeController.AddCallback` catches any path transitions and emits `OnVoiceStop` / remembers the new author as `cached`.
3. `OnPrintFinished` — emits `OnVoiceStop` if the finished line had no voice of its own. If voice is playing, closure goes through the polling loop (voice may legitimately continue past the end of text printing).
4. `OnNaniStop` / `App.OnExit` — `FlushAll`, close every open line.

Lifecycle: subscriptions in `App.OnStart`, unsubscription in `App.OnExit`. No project-side registration or initialisation required.

---

## QuestSystem

**Namespace:** `Vortex.NaniExtensions.QuestSystem` (logics — `.Logics`)
**Assembly:** `ru.vortex.nani.quests` (+ `ru.vortex.nani.quests.editor` — a Data Tests check)

### RunNaniScript

A quest logic that starts a script through `NaniWrapper.PlayScript`.

| Field | Description |
|-------|-------------|
| `scriptPath` | Naninovel registry path |
| `savePosition` | Save the position inside the script, off by default — see SaveSystem → "Position saving inside a script" |

With `savePosition` the start looks up the quest whose model holds this logic instance and the number of the root-catching `WaitStopNaniScript` after it. A `WaitStop` **catches the root** if its path is empty, or it is this path with `waitSubScripts` on; the number is that of the first such one among the quest's `WaitStop`s. The logic not found in any quest or found more than once — the start goes without position saving, an error in the log. No catching one — the start keeps the flag, but a save writes only a rollback point (an error in the log on save).

### WaitStopNaniScript

A quest logic that waits for a script to stop.

| Field | Description |
|-------|-------------|
| `scriptPath` | Naninovel registry path. Empty — wait for any current script to stop |
| `waitSubScripts` | Only with a path set, on by default. Also wait for the scripts the given one moved to via `@goto`/`@gosub`/`@return` (including from a choice): any file of the chain started by this path through the gate (`NaniWrapper.ChainRootScript`) |

The gate holds while Naninovel is busy (`NaniIsPlaying()`) and the expected script runs:
- empty path — any;
- a path — the current file matches it; with `waitSubScripts` — or the chain root matches it;
- a start of that path through the gate that has not reached `Play` yet (the root is already it, the previous file still plays) also counts — regardless of `waitSubScripts`.

If the given script is not running when the logic starts, the gate passes at once. Without `waitSubScripts` a transition to another file opens the gate. Paths are compared case-insensitively — as Naninovel does on `@goto`.

State is recalculated on events only: a confirmed stop (`NaniWrapper.OnNaniStop`) and a script switch (`ScriptPlayer.OnPlay` — a transition or someone else's start through the gate). Polling `NaniIsPlaying()` in a loop does not work: after a choice that moves to another file the new file loads for several frames while the player is not playing, and polling could open the gate mid-transition.

Edge cases:

| Situation | Behaviour |
|-----------|-----------|
| `@goto`/`@gosub`/`@return` to another file, `waitSubScripts` on | The gate holds: the transition runs inside playback, the `Stop→Play` pair is synchronous and raises no `OnNaniStop` |
| Transition with a state reset (`reset` on `@goto`/`@return`, `ResetOnGoto` in Naninovel settings) | Out of scope: the reset stops the player for longer than a frame, the gate may open before the chain ends |
| The chain is replaced by another start through the gate | The root changes — the gate opens |
| A start that bypasses the gate (`LoadAndPlay` directly) | Treated as a continuation of the chain: the root does not change |

### Restoring a quest chain's position

> ⚠️ **Experimental feature** — part of position saving inside a script (see "SaveSystem → Position saving inside a script").

`NaniSavePositionCoordinator` (internal, subscribes itself) on `QuestController.OnLoadPreparation`:

1. No snapshot, or a snapshot without a source quest — does nothing (your own mechanism applies its snapshot itself).
2. A rollback point (a snapshot without a position) — leaves the quest alone: it starts the chain from the beginning, but with the chain's start variables.
3. Checks: the quest exists and is `InProgress`; the `WaitStopNaniScript` with the saved number catches the saved root. Then takes the start gate, sets the quest's start point to that `WaitStop` (`SetRestoreFrom`), sets the root (the wait will not open before the start) and warms the quest up.
4. On the next frame, if the quest still waits on its `WaitStop`, applies the snapshot through the seam (`NaniSavePositionSeam`); if not — the gate is released, variables — the chain's start ones, a warning in the log.

A failure at step 3 — the quest is left alone, variables — the chain's start ones, an error in the log, then the old way.

---

## SaveSystem

**Namespace:** `Vortex.NaniExtensions.SaveSystem` (handlers — `.Handlers`)
**Assembly:** `ru.vortex.nani.saves` (+ `ru.vortex.nani.saves.editor` — a Data Tests check)

### NaniDataSaveController

Naninovel variables ↔ `NaniStateData` (game model).

- Capture — on `OnNaniStart` / `OnNaniStop` and at the moment of a position snapshot.
- Applying a save — once per load on the `Loading → Play` transition, before `OnLoadGame` subscribers: a rollback set by the restore is not overwritten.
- `ApplyChainStartVariables(variables)` — the chain's start variables from the snapshot into `NaniStateData` and into Naninovel (rollback).

### Position saving inside a script

> ⚠️ **Experimental feature.** Position saving inside a script has not been battle-tested in production. The snapshot format in the save (`NaniSaveSnapshotData`), the apply seam (`NaniSavePositionSeam`), the save point flag and the layout rules may change without backwards compatibility. This also covers the related parts: the "save position" flag on `RunNaniScript`, restoring a quest chain's position, `NaniSavePointHandler`, the Data Tests checks and cutscene saving ([CutsceneSystem](CutsceneSystem/README.en.md)). `NaniDataSaveController` (Naninovel variables) is not experimental.

A save in the middle of a scene started with "save position" remembers the place in the script chain. A load returns there — to the same line or choice, with the scene, the picked choices of open nested blocks, the `@gosub` stack and the variables restored. Without the flag everything is as before: the scene from the beginning.

**How to enable:**

1. Quest: turn on `savePosition` on `RunNaniScript`; after it in the same quest — a `WaitStopNaniScript` that catches the root (empty path, or this path with `waitSubScripts`).
2. Layout: `NaniSavePointHandler` on windows where saving with a position is allowed — dialogue and choice. An inverted `NaniSavePointHandler` (`invert`) — on whatever covers the scene and forbids saving with a position.
3. Layout: save buttons during a scene are gated by `NaniSavePositionStateHandler` (Misc) together with the script player handler.
4. Scripts: lines with stable ids `|#id|` (`StableIdentification` in Naninovel script settings), `@choice` options too. Commands without an id that have a `meta` parameter (currently the project's `@choice`) — the `meta:SAVE=<label>` label.
5. The save metadata block is on in `SaveSettings` — without it a suspicious save cannot be found and removed.
6. Run the Data Tests checks (below).

There is no global switch: no handlers — the feature is off.

**The sign** `NaniWrapper.SavePositionAllowed` is on when there is at least one active simple save point (`NaniSavePointHandler`), no active inverted one, the start gate is free and Naninovel is playing (`NaniIsPlaying()`).

**Saving** (`SaveController.OnSaveRequest`, synchronous):

| Situation | What goes into the save |
|---|---|
| The chain was started without position saving | No snapshot — the save goes the old way |
| The sign is off; a quest chain has no catching `WaitStop`; the position cannot be captured; a failure | **Rollback point**: root, source, start variables, no position. A warning or an error in the log |
| The sign is on, the position is captured | Snapshot: script and anchor (stable id, `SAVE` label or ids of visible options), picked choices, the `@gosub` stack, scene state, start variables. Current variables go to `NaniStateData`; the snapshot key — to the save metadata |

On save completion: if the sign has gone off by then, the save with a position is removed (a warning in the log).

**Loading:**

- A quest chain — the coordinator (QuestSystem → "Restoring a quest chain's position").
- A rollback point — the chain from the beginning with its start variables, not with mid-scene variables.
- A chain of your own mechanism (a snapshot without a source quest) — the mechanism applies it itself through the seam.
- The position is not confirmed (the script was edited: the anchor not found or found more than once, an option or a `@gosub` return point not found) — rollback: the root from the beginning with the start variables, an error in the log.

The line is played again: the text is printed anew, the printer's accumulated text and the backlog are not restored.

### The seam for your own mechanism

`NaniSavePositionSeam` applies a snapshot to the player. It is called by the quest coordinator and by a developer's own start mechanism; the seam knows nothing about quests. Your own mechanism starts the chain via `PlayScript(path, savePosition: true)` with no source quest.

```csharp
var ticket = NaniWrapper.TryAcquireStartGate();            // null — the gate is held
if (ticket == null)
    return;
var snapshot = NaniSavePositionSeam.CopyCurrentSnapshot(); // a copy: the next save wipes the shared snapshot
var resumed = await NaniSavePositionSeam.ApplyAsync(ticket, snapshot, beforePlay: () => stillValid);
```

| Result | Meaning |
|---|---|
| `true` | Playback started from the saved position, `NaniWrapper.OnSceneRestored` raised |
| `false` | No snapshot (empty root: the gate is released, nothing played); a rollback played (the root from the beginning, including for a rollback point); the ticket was lost on a session boundary; `beforePlay` returned `false` — a veto (nothing played, the scene cleared, start variables, the gate released) |

`beforePlay` is called right before playback (and before a rollback) in the same synchronous section. An exception from loading or playback is fail-fast: it propagates, the gate stays held until a session boundary. The gate, waiting for the chain to end and storing the source are the mechanism's responsibility.

### NaniSavePointHandler

A save point for the layout. Registered while the component is enabled (`OnEnable`/`OnDisable`).

| Field | Meaning |
|---|---|
| `invert` = off (simple) | Allows: while enabled, a save may remember the place in the script. Put it on windows where saving with a position is allowed — dialogue and choice |
| `invert` = on (inverted) | Forbids: while enabled, the sign is off no matter how many simple points are active. Put it on whatever covers the scene and does not allow saving with a position |

Changing `invert` on an enabled component takes effect immediately. Put it on an object that is really enabled and disabled together with the window: Naninovel hides its panels by transparency (`CanvasGroup`) without disabling the object — a handler on such a panel's root would stay enabled while the window is hidden.

From code — `NaniWrapper.AddSavePoint(holder, inverted)` / `RemoveSavePoint(holder)`; removal takes the holder out of both sets.

### Layout boundaries

The system **does not track** these — breaking them gives a wrong save or a rollback:

- A save starts while the player stands on a line or a choice waiting for the player, and the Naninovel input map is off.
- A simple `NaniSavePointHandler` — only where saving with a position is allowed; an inverted one — where it is forbidden.
- During a scene saving is available only while the sign is on. A save with the sign off goes the old way (a rollback point) — allowing it is a layout error. Programmatic saves check `SavePositionAllowed` themselves; a requested save (`GameController.RequestSave`) needs no check — it waits on its own.
- During a scene — one save at a time: the snapshot is shared.
- Overwriting a slot: if the sign goes off before the write ends, the removal also erases the slot's previous save.
- Options of one choice go in a row on one nesting level; the first option stays first; `@stop` after the set.
- Several `@gosub`s with the same target in a row with no ids or labels between them — an incorrect script.
- `meta:SAVE` labels coming from importer tables are fixed in the table too.

### Out of scope and limitations

- Saving during a battle or a cutscene; on standard Naninovel commands without `meta`; on `@stop` without a choice.
- `@gosub` inside nested choice blocks and `@choice … gosub:` — rollback.
- Voice from a separate `@voice` command; the own state of `@cutscene` and `@battle`.
- Starts that bypass `PlayScript`; hand-edited saves.
- The catching `WaitStop` is identified by its number among the quest's `WaitStop`s only: editing the quest between builds may shift the number — then the root check fails and the load goes the old way.
- The scene restore window (a few frames after a load) is not protected from saving.
- If a `@gosub` was removed from the script between builds, the restore may skip the part up to the next anchor.

Developer messages go to the log with the `[NaniSavePosition]` prefix; the player gets no separate messages.

### Data Tests checks

| Menu `Tools/Vortex/Tests/…` | Assembly | What it catches | "Fix" |
|---|---|---|---|
| `Nani Save Position Scripts` | `ru.vortex.nani.saves.editor` | Options of one choice not in a row; no `@stop` after the set; a duplicate stable id; a duplicate or empty `SAVE` label; `meta` that cannot be read statically (warning) | Duplicate id (with `StableIdentification` on): the `\|#id\|` token is removed from all occurrences, Naninovel assigns new ids on import. Labels: a new key (8 hex) for all occurrences. The position of old saves on these lines will not be confirmed — rollback |
| `Nani Save Position Quests` | `ru.vortex.nani.quests.editor` | `RunNaniScript` with `savePosition` and no catching `WaitStopNaniScript` after it | — |

All scripts and quest presets are checked, except excluded folders. Logics between the start and the catching `WaitStop` are not checked.

- "Fix" works on one category at a time. A key group with a confirmed deviation is skipped as a whole; duplicate ids referenced by `&id` — too. A file is skipped with a reason if the finding's line no longer holds what is expected (the script was edited after the run) or `meta:` on the line is ambiguous.
- Findings without a stable id are addressed by their ordinal in the script: `SAVE=[n]`, `meta[n]`, `@choice[n]`. Editing the script above shifts the number, and a confirmed deviation may "move" to another finding (the framework marks the old one "possibly stale"). After editing a script — re-check its deviations.

---

## SaveNameGeneratorSystem

**Namespace:** `Vortex.NaniExtensions.SaveNameGeneratorSystem`
**Assembly:** `ru.vortex.nani.savenamegenerator` (`defineConstraints`: `USING_VORTEX_SAVE_NAME_GENERATOR`, `USING_NANINOVELL`)

Extension of the save name generation package (`Vortex/Sdk/SaveNameGeneratorSystem/README.en.md`): a logic for the logic list of its settings asset. The assembly compiles only with both defines — the generator and Naninovel can be turned off independently.

### NaniScriptSaveNameLogic

A `SaveNameLogic` subclass. Field `pattern` (`Nani_{0}` by default), `{0}` is the resource path of the playing script: `Quests/Intro` → `Nani_Quests/Intro`.

| Situation | Answer |
|-----------|--------|
| Naninovel is playing (`NaniWrapper.NaniIsPlaying()`: the player is playing, a choice is visible, or the start gate is held) and there is a `ScriptPlayer.PlayedScript` | `string.Format(pattern, PlayedScript.Path)` |
| Engine not initialized (`Engine.Initialized == false`, menu before the first game) | null — not applicable |
| Naninovel is not playing | null — not applicable |
| No current script (after a new game) | null — not applicable |
| A new script loads through the `PlayScript` gate | The previous script's name: `PlayedScript` changes only on `Play`. By design — a save at the seam gets the previous name |
| Broken `pattern` | `string.Format` throws — the generator logs an error and asks the next logic |

---

## Misc

**Namespace:** `Vortex.NaniExtensions.Misc`
**Assembly:** `ru.vortex.nani.misc`

A grab-bag of small handlers that glue a Naninovel scene to project UI and logic. Each one is a self-contained MonoBehaviour attached to scene UI objects and works on top of `NaniWrapper` / `NaniVoicePlayBus`.

| Handler | What it does |
|---|---|
| `ActiveCharacterHandler` | Tracks "who is speaking" via `NaniVoicePlayBus.OnVoiceStart/Stop` and switches the active-actor visual (StateSwitcher / highlight). |
| `CharacterVoiceTweenerHandler` | Wires `NaniVoicePlayBus` to a `TweenerHub` on a character: Forward on voice start, Back on voice end. |
| `LookCharacterHandler` | Rotates a character toward the current speaker (source — `NaniVoicePlayBus`). |
| `VisibilityCharacterHandler` | Hides/shows characters by scene rules (based on `CharacterManager.GetActor` / `Appearance`). |
| `DialogBubbleSwitcher` | State switcher for the dialog bubble (line type, emotion, background). |
| `BubblePositionTarget` | Bubble position anchor relative to a world object (actor / slot). |
| `TextBubbleResizer` | Dynamic bubble size based on the text length of the line (after `OnPrintStarted`). |
| `ZPositionSwitch` | Z-position switching by domain state (active / inactive speaker). |
| `ResetAllGalleryCardsHandler` | Editor tool: resets the unlocked-card progress in `UnlockableManager` (for testing gallery scenes from a clean state). |
| `AutoPlaySwitcher` | Toggle for Naninovel "auto-play mode". Wires up to a `UIComponent` (Switcher On/Off). On click invokes `IScriptPlayer.SetAutoPlayEnabled(!cached)`; on the `OnAutoPlay` event syncs the visual with the player's real state. |
| `SkipDialogueSwitcher` | Toggle for dialogue "skip mode". On top of its own state, respects `PlayerSkipMode`: with `Everything` skip is always allowed, otherwise only if the current position has already been played (`Player.HasPlayed(path, index+1)`). An additional `UIStateSwitcher` (`enableSwitcher`) reflects "available / unavailable" — useful for dimming the button on yet-unread lines. On `OnStop` (script switch) the skip flag is force-reset. |
| `NaniInputMuteHandler` | Disables Naninovel input while the object is enabled (`NaniWrapper.MuteInput` / `UnmuteInput`). Put it on the layer shown during text input, next to the input bus map mutes. |
| `NaniScriptPlayerHandler` | Script player control through `NaniWrapper` — public methods for UI and `EventFire`, inspector buttons (Odin) in Play Mode. See below. |
| `NaniSavePositionStateHandler` | The `NaniWrapper.SavePositionAllowed` sign → `UIStateSwitcher`: On — saving with a position is allowed, Off — it is not (including outside a scene, before the engine is ready, with no active simple points, and with at least one active inverted `NaniSavePointHandler`). Re-reads the sign every frame (`LateUpdate`). The layout gates saving during a scene with it, together with the script player handler — see SaveSystem → "Layout boundaries". |

### NaniScriptPlayerHandler

The script for `Play` is set as a registry path string (`scriptPath`, a `ResourcePopup` dropdown), not a reference to the `Script` asset: Naninovel unloads the asset during playback, and the reference would turn fake-null.

| Method | What it does |
|---|---|
| `Play()` | starts `scriptPath` from the beginning through `NaniWrapper.PlayScript` (the start gate); a running script is replaced |
| `Stop()` | a full stop — `ScriptPlayer.ResetService()`: halts playback, cancels executing commands, resets waiting for input, auto play, skip and the current script |
| `Resume()` | resumes from the current command a script stopped by itself (`@stop`) |
| `SetSkip(bool)` | turns skip mode on / off |
| `SetAutoPlay(bool)` | turns auto play on / off |
| `SetWaitingForInput(bool)` | turns waiting for input before the next command on / off |

- **Why `Stop` is `ResetService`, not `ScriptPlayer.Stop()`.** A bare `Stop()` only halts the playback routine. Stopping on a line leaves `WaitingForInput` set, and the next started script waits on its first command for a player click: the player is `Playing`, `NaniIsPlaying()` is true, starts through `RunNaniScript` wait forever.
- **There is nothing to resume after `Stop`:** the script is reset, `Resume` logs an error.
- **`Stop` does not hide a visible choice or printers.** Stopping on a choice leaves it on screen, and `NaniIsPlaying()` stays true. A full scene cleanup — `NaniWrapper.ResetNani()` (which also stops all Naninovel audio and hides actors) — is not part of the handler.
- Before the engine is initialized every method does nothing and logs an error; so does `Play` with an empty path.
- Inspector buttons are enabled only in Play Mode.

