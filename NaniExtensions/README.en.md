# NaniExtensions

Bridge between the Vortex framework and the Naninovel visual novel engine. Contains subpackages across different layers.

## Purpose

- Volume settings translation from Vortex to Naninovel
- Nani scene management from Vortex (pause, stop, actor reset)
- Multi-channel localization (default, dialogue, voice)
- Editor tools: Naninovel variables panel, script link validator

Out of scope: Naninovel scripts, scene content, Spine asset configuration.

## Subpackages

| Subpackage | Assembly | Layer | Purpose |
|------------|----------|-------|---------|
| [Core](Core/) | `ru.vortex.nani.core` | 3 | `NaniWrapper` — lazy access to Naninovel services |
| [AudioSystem](AudioSystem/) | `ru.vortex.nani.audiosystem` | 3 | Volume translation, Nani audio control, `NaniVoicePlayBus` |
| [CutsceneSystem](CutsceneSystem/README.en.md) *(experimental)* | `ru.vortex.nani.cutscenes` | 3 | Script commands for cutscenes: `@cutscene_Play`, `@cutscene_Next`, `@cutscene_Stop`, `@cutscene_Skip` |
| [LocalizationSystem](LocalizationSystem/) | `ru.vortex.nani.localization` | 2 | Localization driver with channels |
| [QuestSystem](QuestSystem/) | `ru.vortex.nani.quests` | 3 | `NaniPlayerState` quest condition — reacts to Nani player start/stop; quest logics on Naninovel variables: `NaniVariableValueComparation` (compare), `NaniVariableValueWait` (wait for a comparison), `NaniExpressionComparation` (Naninovel expression with a formula check button); quest logics on scripts: `RunNaniScript` (launches a script via `NaniWrapper.PlayScript`, implements `INaniScriptLaunch`), `WaitStopNaniScript` (waits for a script to stop; with `waitSubScripts` — also for scripts it moved to via transitions, see below) (`defineConstraints`: `USING_VORTEX_QUESTS`, `USING_NANINOVELL`) |
| [SaveSystem](SaveSystem/) | `ru.vortex.nani.saves` | 3 | `NaniDataSaveController` — saves/restores Nani variables via `GameController` |
| [Misc](Misc/) | `ru.vortex.nani.misc` | 3 | Scene-glue handlers (active speaker, dialog bubble, emotions, Z-position, gallery test tools, Naninovel input mute, script player control) |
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
- `OnNewGame` → `ScriptPlayer.Stop()` + `ResetNani()` + `VariablesManager.ResetAllVariables()`, `ChainRootScript` reset
- `OnLoadGame` → `ScriptPlayer.Stop()` + `ScriptPlayer.ResetService()` + `ResetNani()`, `ChainRootScript` reset — `ResetService` gives a clean player baseline **on load only** (engine is ready here, after `WaitForSessionServices`); fixes "script not loaded" for the "played → Naninovel unloaded → save-load without engine restart" case. Not moved into the shared `ResetNani` (it threw on teardown paths)
- `GameStates.Off/Win/Fail` → `ScriptPlayer.Stop()` + `ResetNani()`, `ChainRootScript` reset

### API

| Method | Description |
|--------|-------------|
| `ResetNani()` | Stop all audio, reset variables, hide backgrounds, characters, text printers, reset choices |
| `PlayScript(path, beforeLoad, token)` | The single entry point for starting a script, guarded by a gate — see below |
| `IsStartingScript` | `true` while the `PlayScript` gate is held (`Load` in flight, `Play` not called yet) |
| `ChainRootScript` | Root of the script chain: the path of the last start through `PlayScript`; `null` after a new game, a load and a session exit — see "Chain root" |
| `NaniIsPlaying()` | `true` if **a start is in flight via `PlayScript`**, ScriptPlayer is playing **or a choice handler is visible** (both extra checks are load-bearing — see below) |
| `MuteInput(holder)` / `UnmuteInput(holder)` | Disables Naninovel input while at least one holder holds it — see below |

### PlayScript — the start gate

Start scripts **only** through `NaniWrapper.PlayScript`, never via `ScriptPlayer.LoadAndPlay` directly.

`LoadAndPlay` is `await IScriptLoader.Load(path)` followed by `ScriptPlayer.Play(path)`, and there is an async window between them: `Load` performs actor preloading (prefab instantiation, appearance loading) spanning dozens of frames. Inside that window `ScriptPlayer.Playing` is still `false`, so the player looks idle. Under `ResourcePolicy.Optimistic` the next `Load` begins with `UnloadAll()`, releasing holders of the asset the first call had already prepared. The first call then reaches `Play` and throws `Failed to get '<path>' resource of type 'Naninovel.Script': not loaded`.

`PlayScript` serialises starts: until one call has travelled `Load → Play`, the others wait on the gate. The gate flag is folded into `NaniIsPlaying()`, so callers waiting for "Naninovel to become free" (e.g. `RunNaniScript`) no longer slip into the window. The gate is released on exceptions too — a failed load never blocks subsequent starts.

`beforeLoad` runs **after** the gate is taken and **before** `Load`; put there any preparation that would tear a concurrent cycle apart outside the lock (the typical case: `ScriptPlayer.ResetService()` in the gallery). `token` cancels only the wait on the gate; a `Load` already in flight is not interrupted.

**Boundaries.** The lock only covers starts routed through `PlayScript`. Synchronous player resets that bypass it — `OnLoadGame` (`ScriptPlayer.ResetService()`) and `OnStateChanged` on `Off/Win/Fail` — do not wait for the gate: a save load or a session exit landing exactly inside the `Load→Play` window can still abort the start.

**Chain root.** After `beforeLoad` and before `Load`, `PlayScript` writes the path into `ChainRootScript`, so waiters see whose chain is starting already inside the `Load→Play` window. Transitions `@goto`/`@gosub`/`@return`, including `@choice … goto:`, do not change the root: the scripts they lead to continue the same chain. Only the gate changes the root, so a start that bypasses it (`LoadAndPlay` called directly — editor tools, Naninovel menus, the console) is indistinguishable from a transition and is out of scope for the root. The root tells what started the chain, not what is playing now: whether anything plays — `NaniIsPlaying()`. Used by `WaitStopNaniScript` with `waitSubScripts`.

### MuteInput — disabling Naninovel input

Needed for text input over a Nani scene. Naninovel subscribes to input actions directly, so input bus mutes (`InputMapMuteHandler`) do not override it. Naninovel's blocking UI (`AddBlockingUI`) does not fit either: Submit, Cancel and Delete have `AlwaysProcess` in the input configuration — exactly the input field's Enter, Esc and Backspace.

The mute is held per holder (`MultiLock`): the first holder stores `IInputManager.ProcessInput` and turns it off, the last one restores the stored value. From the layout — `NaniInputMuteHandler` (see Misc).

**This is a workaround** — `ProcessInput` is a shared flag without an owner:
- the flag is part of Naninovel's game state — saving the game while muted writes `false`;
- a save load or `@processInput` while muted changes the flag, and the last holder leaving overwrites that value with the stored one;
- a holder arriving before the engine is ready mutes nothing; if the engine is destroyed by the time the last holder leaves, there is nothing to restore.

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
**Assembly:** `ru.vortex.nani.quests`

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

