# GalleryStoriesSystem

**Package:** provider of story cards for the `GallerySystem` gallery — a card replays a Naninovel script

| Part | Namespace | Assembly |
|---|---|---|
| Model, preset, playback controller, sorter | `Vortex.NaniExtensions.GalleryStoriesSystem.Models`, `.Presets`, `.Controllers`, `.Comparers` | `ru.vortex.nani.gallery.stories` |

Located in `Assets/Vortex/NaniExtensions/GalleryStoriesSystem/`: `Models/` — card model, `Presets/` — preset and its self-check,
`Controllers/` — playback controller, `Comparers/` — sorter by the cutscene orchestrator. The assembly compiles only when Naninovel is present
(`defineConstraints: USING_NANINOVELL`).

The package is part of the [GallerySystem](../../Sdk/GallerySystem/README.en.md) gallery set.

---

## Purpose

A story card is a database record that the `GallerySystem` gallery shows as a tile. On "View" the card starts its Naninovel
script through the `NaniWrapper.PlayScript` gate; when the script ends the show finishes by itself. "Hide" acts only on the
card's own show: it cancels the wait and the start, and stops the card's own script. The card is unlocked by the project: a
`RecordMarksSystem` mark on the card name — which is also the cutscene key — is set by the `GalleryCardMarkHandler` of the
GallerySystem package or by a project mechanic of its own. The package has no mark writer of its own.

Features:

- The `GalleryStoryCard` model implements `IGalleryCard`; the preview is the record's `Icon`, the content is a script path string.
- Script picked from a list in the preset inspector, path status (found / not set / not found / case mismatch) and the same check
  in Data Tests (`ISelfCheck`).
- Showing is a standard start: the game story is not interrupted, the story waits for a free player; before starting the
  Naninovel scene is reset — the card's script plays on a clean scene (Naninovel variables are not reset).
- "Own" is told apart by the card, not by the path: two cards with the same script are not confused; `@goto`/`@gosub` jumps
  inside the script count as own.
- Gallery sorter `GalleryCardSortByOrchestrator`: cards in the order of the cutscene orchestrator entries.

Out of scope:

- Recording the "unlocked" fact — `GalleryCardMarkHandler` (GallerySystem) or a project mechanic, with a mark on the card name
  (= the cutscene key). The card and the controller do not write marks.
- Checking whether a card is locked — the gallery tile.
- What happens to the gallery window during the story and where the player returns — layout. Restore the window by the live
  `NaniWrapper.NaniIsPlaying()` rather than only by `OnNaniStop` (see Edge cases).
- Embedding a story in the game narrative — native Naninovel `@gosub`/`@return` navigation; the package does not interfere (see
  "Story in the narrative").
- Creating cards and checking the record name against the cutscene key — the project's cutscene factory.

---

## Dependencies

| Dependency | Purpose |
|---|---|
| Naninovel (`Engine`, `ScriptPlayer`, `Script`, `Configuration`, `ScriptsConfiguration`, `ResourcePopup`) | Script playback, path selection and check in the inspector |
| `Vortex.NaniExtensions.Core` (`NaniWrapper`) | Start gate, chain root, "Nani is playing", stop events, scene reset |
| `Vortex.Sdk.GallerySystem` (`IGalleryCard`, `IGalleryCardComparer`) | Gallery card and sorter contracts |
| `Vortex.Unity.CutsceneSystem` (`CutsceneBus.IndexOf`) | Cutscene orchestrator index order for the sorter |
| `Vortex.Core.DatabaseSystem` (`Record`) | Database record |
| `Vortex.Unity.DatabaseSystem` (`RecordPreset<T>`) | Record preset |
| `ru.vortex.system`, `ru.vortex.unity.extensions` | Base types of the record and the preset (`SystemModel`, `SoData`) |
| `Vortex.Unity.DataTestsSystem.SelfCheck` (`ISelfCheck`) | Preset self-check (editor only) |
| Odin Inspector (`OnInspectorGUI`) | Path status in the inspector (editor only) |
| UniTask | Asynchronous start |

---

## Setup

### Creating a card

Usually the cutscene factory creates the card together with the cutscene. Manually:

1. `Create → Database → Gallery → Story` — a `GalleryStoryCardPreset` preset.
2. Base record fields: **record name = cutscene key** — this is the card's identifier in the gallery, the unlock mark is put
   on it; the name is unique among all gallery cards of the project (Data Tests test "Gallery").
   Renaming the record breaks the link to the cutscene and loses marks already set. Then — description, `Icon` (tile preview).
   Record type — **Singleton**: MultiInstance records do not get into the gallery.
3. `scriptPath` — pick the script from the list. A Naninovel resource path is stored as a string (not a reference: Naninovel
   unloads loaded scripts and the reference becomes invalid).
4. Make the preset a database record — as for any record ([DatabaseSystem](../../Unity/DatabaseSystem/README.en.md)).

Do not add other public properties to the preset: when a record is created the preset copies properties into the model by name
(case-insensitive). The `scriptPath` field name is a cutscene-factory contract (it writes the field by name): rename only with
`[FormerlySerializedAs]` and a factory change.

### Path status and self-check

The status is shown under the `scriptPath` field; the Data Tests check reports the same issues:

| Status | Kind |
|---|---|
| Script found | Info |
| Path not set — the card will not start the story | Error |
| Dangling path: no such script — deleted or renamed | Error |
| Path differs in case from the script: found in the editor, not in a build | Error |

The status is recomputed on every inspector repaint, without a cache: after a script is deleted it updates with the next
inspector event.

### Card order as in the orchestrator

In the gallery's (`GalleryView`) `sorter` field pick `GalleryCardSortByOrchestrator` — it has no settings. It takes the order
from the cutscene bus (`CutsceneBus.IndexOf`), where the orchestrator holding the slot publishes it; the sorter keeps no
reference to the orchestrator.

- First the cards whose name is an index entry key, in entry order; then the cards without an entry — by name, ordinal.
- Reordering the entries in the orchestrator reorders the gallery (from the next grid build).
- The bus slot is empty (no orchestrator in the scene or it is disabled) — all cards by name, nothing in the log. The
  orchestrator must be enabled while the gallery grid is built.
- The sorter works with any cards by name, but the order only makes sense where the card name is a cutscene key (story cards).

---

## Architecture

```
GalleryStoryCardPreset (SO, database record)  ── partial: path status + ISelfCheck (editor only)
    └─→ on record creation: ScriptPath → GalleryStoryCard

GalleryStoryCard (model, IGalleryCard)
    ├── Show() → GalleryStoryCardController.Show(this)
    └── Hide() → GalleryStoryCardController.Hide(this)

GalleryCardSortByOrchestrator (IGalleryCardComparer, no fields)
    └── Compare → CutsceneBus.IndexOf(card.Name): place in the index; absent — after all; then the name, ordinal

GalleryStoryCardController (internal static) — one current card per game
    ├── Show: empty path / engine not ready → LogError
    │         own card waiting → player free → start; own card starting / playing → nothing
    │         close the previous show, as Hide → slot = card, phase "waiting", subscribe OnNaniStop
    │         Naninovel free → start; busy → wait for OnNaniStop
    │         start: phase "starting" → NaniWrapper.PlayScript(path, beforeLoad: scene reset)
    │             └─→ after start: phase "playing"; not own → clear the slot
    ├── Hide: own card only; "waiting" / "starting" → cancel; "playing": own is playing → clear the slot + scene reset,
    │         own no longer plays → clear the slot
    └── OnNaniStop: "waiting" and the player is free → start;
                    "playing" and own no longer plays → clear the slot (no stop)

    scene reset = NaniWrapper.ResetNani() → ScriptPlayer.ResetService() → GosubReturnSpots.Clear()
```

---

## Show and hide

### `Show()`

- Synchronous: control returns at once, the script starts asynchronously.
- Empty (or whitespace) path or Naninovel not ready — error in the log with the card name, nothing changes.
- **Does not interrupt a foreign playing script** — a standard start: if Naninovel is busy with the game story, the story
  waits for its confirmed stop (`NaniWrapper.OnNaniStop`) and starts after it. The wait is event-driven, not polling:
  polling `NaniIsPlaying()` would catch the multi-frame load window when a choice jumps to another file.
- Showing card B closes the show of card A, as Hide does, and calls B:
  - while A waits for the player or is starting, its start is cancelled (if loading has already begun, A's story starts for a
    frame and stops at once); B waits for a free player — after A's flash stops or, if the game story holds the player, after
    it stops;
  - a playing story of A is stopped by the scene reset, and B starts at once.
- A repeated `Show()` of the same card while it is starting or playing does nothing. While it is waiting it re-checks the player
  and starts if it is free (in case a stop was missed, e.g. on a session change during a visible choice).
- Before starting, inside the `PlayScript` gate on a free player, resets the Naninovel scene: all Naninovel audio, backgrounds,
  characters, printers, choices, backlog (`ResetNani`), the player (`ResetService`) and the `@gosub` return stack. Naninovel
  variables are not reset.
- When the card's own script ends the show finishes by itself (`card.Hide()` is not called).
- Does not change marks and does not check whether the card is locked.

### `Hide()`

- Acts only if the card's own story is waiting for a free player, starting or playing; otherwise nothing changes and
  Naninovel is not touched.
- While the story waits for a free player — cancels the wait.
- During start — cancels waiting at the gate. If the script load has already begun it runs to the end: the script starts and is
  stopped at once (a one-frame "flash").
- While playing — stops the own script with the same scene reset as before the show (it also removes a visible choice).

### What counts as "own"

- While the story waits for a free player or is starting — the card is current.
- After start — the card is current, the chain root `NaniWrapper.ChainRootScript` equals the path it was started with and
  Naninovel is playing (including waiting for a choice). `@goto`/`@gosub` jumps inside the script are own.
- Indistinguishable from own: a script started bypassing the `PlayScript` gate, and a script with the same path started through
  the gate by other code.

---

## Story in the narrative

The card's script is the same cutscene as in the game. To embed the story in the narrative, the chapter calls it with `@gosub`,
and the story script ends with `@return`:

```
; Chapter1/SexSceneSibylla1Intro.nani
@gosub CutScenes/SexSceneSibylla1
; ← the story's @return comes back here
```

- This path is native Naninovel navigation; the package does not interfere: the controller acts only on `card.Show()` /
  `card.Hide()` and clears the return stack only on its own show and hide. `@gosub` does not change the chain root, so a story
  inside the narrative is not "own" for any card.
- `GalleryCardMarkHandler` (GallerySystem) or a project mechanic puts the unlock mark on the card name (= the cutscene key) —
  the card unlocks in the gallery. The package does not write marks.
- When shown from the gallery the return stack is empty: `@return` logs a "Failed to return…" warning and playback continues
  through the script. A script meant for the gallery too finishes the show itself after `@return` (`@hideAll`, `@stop`, etc.).
- **From a nani script a story is called only by jumping to its script:** `@gosub` (returns on the story's `@return`) or `@goto`
  (no return: `@return` with an empty stack logs a warning and the script goes on). `card.Show()` is a gallery show, not for
  scripts: it is not embedded in the narrative and waits for the playing story to stop. The project command `@showGalleryCard`
  shows art cards only: for a story card it logs an error by record type.
- An `@return` without a paired `@gosub` with a non-empty stack jumps into a foreign script. `NaniWrapper` clears the stack on
  every chain start through `PlayScript`, on a new game and on the reset when a save is loaded (Naninovel's `ResetService` does
  not touch the stack). The point of an interrupted `@gosub` stays in the stack until one of these moments — e.g. for a script
  started bypassing the `PlayScript` gate.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| Path empty or whitespace | `Show()` — error in the log, the current show is untouched. Preset self-check — Error. |
| No script at the path | Error in the log with the card name; the show is cleared. Self-check — Error. |
| Naninovel not initialised | `Show()` — error in the log, nothing changes; `Hide()` does not touch Naninovel. |
| `Show()` of card B while A waits or is starting | The show of A closes (start cancelled; a load already under way reaches the start and A's story stops at once), B waits for a free player. |
| `Show()` of card B while A's story is playing | A's story is stopped by the scene reset, as with Hide; B starts at once. |
| A cancelled show A fails to load while B waits | No `OnNaniStop` — B waits until the next notified stop; re-check with a repeated `Show()` of B. |
| `Show()` during the game story | The game story is not interrupted; the story starts after its confirmed stop. While the game story waits for input or a choice, the story waits too — the wait has no time limit. |
| New game / save load / exit to menu while the story waits | The wait is not cleared: the story starts after the first notified stop, already in the new state. Cancel with `Hide()`, re-check the player with a repeated `Show()`. |
| A script plays while `NaniWrapper` is not yet subscribed to the player (before the first `ResetNani`) | That script's stop is not notified — the story waits until the first notified stop. |
| `Hide()` of a foreign card | Nothing. |
| The card's script ended on a visible choice | The show continues while the choice is visible (`NaniIsPlaying()` = true). |
| New game / save load / exit to menu during a show | `NaniWrapper` stops the player — the show is cleared on `OnNaniStop`. |
| New game / save load / exit to menu in the "load → start" window of the own start | The session boundary takes the start gate: the card's script is not started (a `NaniWrapper.PlayScript` warning in the log), the show closes. |
| Start failure (script not loaded) | The slot is cleared; but `NaniWrapper` may stay in the "playing" state — `OnNaniStop` will not come until the next script ends (`PlayScript` does not recompute the state on failure). Layout should rely on the live `NaniIsPlaying()`. |
| Start after waiting | Starts synchronously inside the `OnNaniStop` dispatch: subscribers after the controller already see "Nani is playing". |
| A gallery show on a free player | A global `NaniWrapper.OnNaniStart` (listened to by saving, quests, UI); with `@return` on an empty stack — a warning in the log. |
| A playing card replaced by another | There is no `OnNaniStop` / `OnNaniStart` pair — subscribers see one continuous show. |
| Two gallery cards with the same name (including a story card and an art card) | Marks and gallery selection cannot tell them apart. Caught by the Data Tests test "Gallery" («Дубль имени»). |
| Domain reload disabled (Enter Play Mode) | The controller resets its slot and subscription on entering Play Mode. |
| Sorter by the orchestrator while the cutscene bus slot is empty | All cards by name, ordinal; nothing in the log. |
| A card is not in the orchestrator index | Goes after the cards from the index, by name among such cards. |
