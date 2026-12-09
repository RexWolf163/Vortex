# NaniExtensions — CutsceneSystem

> ⚠️ **Experimental package** — a companion of [CutsceneSystem](../../Unity/CutsceneSystem/README.en.md), which has not been battle-tested in production. The set and parameters of the script commands may change along with it without backwards compatibility.

**Namespace:** `Vortex.NaniExtensions.CutsceneSystem`
**Assembly:** `ru.vortex.nani.cutscenes` (defineConstraints: `USING_NANINOVELL`)

---

## Purpose

Naninovel script commands for [`CutsceneSystem`](../../Unity/CutsceneSystem/README.en.md). The commands only translate script lines into `CutsceneBus` calls: content loading, the cutscene graph progress and completion are handled by the cutscene package.

The cutscene bus executes commands at the end of the frame, not at the moment of the call. So script commands whose result the next script line depends on wait for that result.

The package also stores an open cutscene in the save and opens it again once loading has restored the script position (see "Saving a cutscene").

Out of scope:

- Closing a cutscene when the script stops is not done by itself: a cutscene is closed when its graph enters an end node (usually "next" on the last phase) or by `@cutscene_Stop` / `@cutscene_Skip`. The safety net for that case is `CutsceneAutostopHandler` in the scene (see below).
- The render order of a cutscene relative to Naninovel backgrounds, characters and text.

---

## Commands

| Command | What it does | What the script waits for |
|---|---|---|
| `@cutscene_Play key` | opens a cutscene; the key is an entry key in the scene orchestrator index | the show starting, or a refusal; if the first node has an auto transition — its end as well |
| `@cutscene_Next` | "next": a `Next` signal to the cutscene graph; entering an end node closes the cutscene | before the signal — the end of an auto-transition node; after it — a 0.2 s real-time pause |
| `@cutscene_Stop` | stops the cutscene: the show is interrupted, the content unloaded | the cutscene closing |
| `@cutscene_Skip` | the same as `@cutscene_Stop` | the cutscene closing |

### `@cutscene_Play`

- A running cutscene is closed first, and the script waits for it to close.
- Then the script waits until the content is loaded and the show starts — or until the open is refused (the cutscene package logs the reason). The command listens to bus events with its own key only.
- If the first node has an auto transition (the "next" lock is locked, see below), the script also waits for its end.
- The command does not wait for the cutscene to end: the script continues while the cutscene is shown.

### The "next" lock

A node with an auto transition (a Spine intro animation) holds the bus lock `CutsceneBus.IsLocked` until it finishes (see the cutscene package README and `SpineCutsceneAutoNext`). While the lock is locked, `@cutscene_Play` and `@cutscene_Next` do not complete: the player cannot cut the intro animation short, and text fast-forward does not move the graph off the intro node instead of the next one — otherwise the cutscene would lag behind the text.

- The animation runs on game time, so fast-forward (Ctrl) speeds it up together with the text.
- The lock is checked at the end of the frame: by then the auto transition that released the lock is already executed, and the command's "next" does not merge with it.
- The wait is released by the cutscene closing and by a script stop. The player's request to complete commands (e.g. on save) releases it too; `@cutscene_Next` then still sends its signal, and the intro node is cut short.
- A node whose animation never finishes holds the script until the cutscene is closed.

### `@cutscene_Next`

Works on any graph node of a running cutscene: the graph picks the first "on `Next`" transition whose conditions are met; if it leads to an end node, the cutscene closes. The command first waits for the "next" lock to open. The node changes on the orchestrator's next pass; content with a switch delay shows it subject to that delay.

After the signal the script holds a 0.2 s real-time pause (at least a frame). The bus executes "next" on an orchestrator pass, and two requests within one pass merge into one: without the pause, fast-forward (Ctrl) would lose adjacent commands and the cutscene would lag behind the text. The time is real: fast-forward speeds up game time but does not shorten the pause — fast-forward is held for 0.2 s on every command. With no open cutscene there is no pause. A script stop releases the pause, and so does the player's request to complete commands (e.g. on save).

### `@cutscene_Stop` and `@cutscene_Skip`

The bus has a single way to interrupt — an immediate close of the show — so the two commands do the same thing. Two names are for script readability: `Stop` — the script itself stops the cutscene, `Skip` — it is being skipped.

The script continues once the cutscene is closed.

---

## CutsceneAutostopHandler

An emergency stop of the cutscene when the script stops. The component goes in the scene — on an object that stays enabled for as long as cutscenes may run in the scene (usually the orchestrator object). It has no settings.

The handler keeps a "cutscene is open" latch:

- the bus event `OnShowOpening` (the orchestrator accepted an open and started loading) opens the latch;
- the `OnShowFinished` event closes it.

If the script stops (`NaniWrapper.OnNaniStop`) while the latch is open, the cutscene is interrupted, as with `@cutscene_Stop`: a running one is closed, a loading one is cancelled. If the latch is closed, the handler does nothing.

The handler's contract: **a cutscene plays while the script plays.** There is one latch and it does not compare cutscene keys — the handler has no per-cutscene setting. If the latch is open, whichever cutscene is open right now gets stopped.

- Needed where the script can end before the cutscene: leaving to the menu, loading a save, a script error. If the script always closes the cutscene itself, the component is not needed.
- It acts on any cutscene of the scene, including one started outside a script, and on a script's natural end too. Do not put the component in a scene where cutscenes must outlive the script.
- It does not see a cutscene opened while the handler was disabled: the latch closes on disable.
- It is built for normal use of the cutscene package — a single driving source. With competing opens from show event handlers the latch may diverge from reality (see "Limitations" in the cutscene package README).
- On a content prefab the component does not work: by the time the content is created, the `OnShowOpening` event has already passed.

`OnNaniStop` arrives when the script player has stopped and is not waiting for a player choice — one frame after the stop. Switching scripts and jumps inside a script do not count as a stop: if a new script is started within that frame, the event does not arrive and the cutscene is not interrupted.

---

## Saving a cutscene

The cutscene package itself does not write the show state to the save. The script position is restored by [Naninovel position saving](../README.en.md), but the cutscene content lives under the orchestrator, not in Naninovel services, and is not part of the scene snapshot. Without this section, after loading the line would continue without the cutscene, and the following `@cutscene_Next` would go nowhere.

It works by itself: `CutsceneSaveController` subscribes on game start, nothing has to be placed in the scene.

| Type | What it does |
|---|---|
| `CutsceneSaveData` | a game model module (`GameModel.IGameData`) in the save body: `Key` — the cutscene key in the orchestrator index, `Node` — the name of the current graph node. An empty `Key` — there was no cutscene |
| `CutsceneSaveController` | internal: captures the cutscene on a save request and opens it on scene restore |

### What is written

- **Which cutscene is open** — by bus events: `OnShowOpening(key)` — open (including still loading), `OnShowFinished` with the same key — closed. A refused open with another key does not reset the running cutscene.
- **When** — only on a save request (`SaveController.OnSaveRequest`, synchronously at the moment of saving). A cutscene is open — the key and the current node (`CutsceneBus.Control.Node`) are written, otherwise both are empty. The cutscene is still loading — the node is empty.
- Show events do not change the record. So values loaded from a save survive until the restore, even if a running cutscene is closed during loading (e.g. by `CutsceneAutostopHandler`).

### Restore

On `NaniWrapper.OnSceneRestored` — the script position is restored, the script is already playing:

1. `Key` is empty — nothing.
2. `CutsceneBus.Open(Key)`; a running cutscene, if any, is closed by the bus.
3. `Node` is not empty — `CutsceneBus.SetNode(Node)`: a node requested during loading is set by the bus instead of the start node. `Node` is empty — the cutscene runs from the start node.

The following script lines drive the cutscene as usual: `@cutscene_Next` after the restored line moves the graph from the saved node.

- **The open happens after the script starts.** The content loads asynchronously, so for the first frames the restored line is printed without the cutscene — over the Naninovel scene background.
- **A rollback and a save without a position** do not raise the restore event: the script runs from the chain root, and the cutscene is opened by its own `@cutscene_Play`.
- **Your own start mechanism** with `PlayHeld(..., restored: true)` gets the cutscene from whatever is in the game model now — the data of the last load or the last save. Keeping them consistent is up to the mechanism.
- **An auto-transition node.** Normally there is no save on it: the player stands on `@cutscene_Play` or `@cutscene_Next`, not on a labelled line. If a save still lands on such a node, on load it starts over, taking the "next" lock.
- The graph state other than the current node (e.g. transition conditions) is not saved: the node is entered anew.

---

## Example

```
@cutscene_Play SexSceneSibylla1
The first phase plays under this line.
@cutscene_Next
The second phase.
@cutscene_Stop
```

---

## Edge cases

| Situation | Behaviour |
|---|---|
| `@cutscene_Play` with no key | `Debug.LogError`, the command is skipped |
| No orchestrator, key not in the index, the content has no graph or it did not start | an error logged by the cutscene package, the script continues |
| The script is stopped while a command waits | the wait is released; a load already started and a command already issued are not cancelled |
| The script is stopped while `@cutscene_Play` waits for the previous cutscene to close | the new cutscene is not opened |
| `@cutscene_Next` / `@cutscene_Stop` / `@cutscene_Skip` with no open cutscene | nothing |
| `@cutscene_Play` of the cutscene that is already running | the previous show is closed, then the cutscene opens again |
| The script stops while a cutscene is running and the scene has `CutsceneAutostopHandler` | the cutscene is interrupted: the stop event arrives one frame later, the close happens on the orchestrator's next pass |
| The script stops while the cutscene content is loading and the scene has `CutsceneAutostopHandler` | the load is cancelled, the cutscene does not appear |
| `CutsceneAutostopHandler` is on a content prefab | never fires |
| Saved during a cutscene, loading restored the position | the cutscene opens after the script starts and is set to the saved node |
| Saved while the cutscene was loading | on load the cutscene opens from the start node |
| Loading rolled back to the chain root, or a save without a position | the cutscene is not opened; the script's `@cutscene_Play` opens it |
| A save written before cutscene saving existed | `Key` is empty — the cutscene is not opened |
| The saved cutscene key is no longer in the index | an error logged by the cutscene package, the script continues without the cutscene |
| The saved node is no longer in the graph | an error logged by the graph, the cutscene stays on the start node |
