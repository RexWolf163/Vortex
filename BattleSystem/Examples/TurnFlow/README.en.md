# TurnFlow (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.TurnFlow`; the part in the battle assembly — `Vortex.BattleSystem.Examples.Battle.Turns`, `…Battle.Bus`, `…Battle.Settings`
**Assembly:** `ru.vortex.battle.examples.turnflow` + a part of `ru.vortex.battle.examples.battle` (asmref)
**Platform:** Unity (project layer sample)
**Status:** sample

> Built from a specification and checked by code evaluations. Acceptance scenarios in Unity have not been run yet. The public surface may change.

---

## Purpose

The turn queue of the sample battle — a turn-based battle without rounds: who moves, when a turn starts and ends, what happens to the pawns' turn countdowns, and how a turn survives a save. The queue does not decide what a pawn does on its turn.

Features:

- **Turn countdown** — every pawn has its own (the `countdown` parameter); the pawn with the lowest one moves; on a tie — the lower main index number (the player's side first)
- **Time advance** — one wave subtracts the lowest countdown from all selectable pawns, with no unit-by-unit ticks
- **A pawn's turn** — start, control by the side's executor (AI or player), end; a blocked pawn skips its turn
- **Tempo formula** — a new countdown from the pawn's parameters; a battle settings slot, speed-based by default
- **Revival** — a pawn back from "dead" gets a new countdown
- **Impersonal waves** — the queue places all its waves from the battle's Observer; no service traits on fighters
- **Single access point** — executors and views see the turn through `BattleBus`: the current turn, start and end events, the "turn done" request
- **Turn forecast** — who moves next and in what order, by the same rules as the real queue
- **Saving mid-turn** — the turn state is part of the battle snapshot; a load continues the turn from the same point

Outside the package:

- Turn executors — AI and player input: they decide what the pawn does and end the turn
- Turn display and the battle log — turn event subscribers
- Durations, charges and "at turn start" effects — trait logics on turn waves
- Custom tempo formulas — project code

---

## Dependencies

- `ru.vortex.battle.examples.battle` — battle model and index, states, the Observer and roots from it, `Fault`, registrations, the exile event
- `ru.vortex.battle.examples.pawn` — pawn, turn countdown, "dead" and "blocked" predicates, position change
- `ru.vortex.battle.examples.vocabulary` — call kinds `CountdownSet`, `TimeAdvance`, `TurnStart`, `TurnEnd`, parameter keys, the `IImpersonalSource` marker
- `ru.vortex.battle.impactrules` — carrier, capsule logics, frame contexts
- `ru.vortex.core.impactwave` — busy state and idle, root log
- `ru.vortex.unity.datatests.selfcheck` — formula self-check
- `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`, `UniTask`

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` define symbols — like the battle assembly.

The package starts itself at session start: it registers the turn handler and the providers in the battle and subscribes to its events. Nothing needs to be called.

Required setup: in the battle settings asset `BattleSystemBattleSettings` pick a countdown formula, for example `DefaultCountdownFormula`. Without a formula the battle settings are invalid — no battle starts. The call kinds `example.countdown.set`, `example.time.advance`, `example.turn.start`, `example.turn.end` must be in the call kind catalog of the base settings.

---

## Usage

A turn executor acts only for its own side and only when the turn kind is "control":

```csharp
BattleBus.OnTurnStarted += OnTurnStarted;

void OnTurnStarted()
{
    var turn = BattleBus.CurrentTurn;                  // the event has no parameters: the data is here
    if (turn.Kind != TurnKind.Control || turn.Side != mySide)
        return;
    _turnKey = turn.Key;                               // remember the key of your own turn right away
    StartActing(turn.Pawn);                            // the pawn's abilities — with its own roots
}

void OnActionsDone()
{
    BattleBus.EndTurn(_turnKey);                       // a request; the turn ends on the next idle
}
```

A view:

```csharp
BattleBus.OnTurnStarted += () => ShowMover(BattleBus.CurrentTurn);   // kind "skip" — a turn without control
BattleBus.OnTurnEnded += () => HideMover(BattleBus.CurrentTurn.Pawn); // the turn is still visible during the dispatch
```

A ribbon of upcoming turns:

```csharp
foreach (var pawn in BattleBus.GetTurnForecast(8))         // the next 8 turns; the mover is not at the head
    AddToRibbon(pawn);                                     // one pawn may appear several times
```

A custom tempo formula:

```csharp
[Serializable, Preserve]
public sealed class SlowFormula : CountdownFormula
{
    public override string Description => "Countdown = 2000 / speed, at least 1";

    public override int Calculate(Func<string, long> value) =>
        (int)Math.Max(1L, 2000L * 100 / Math.Max(value(ExampleParameterKeys.Speed), 100));   // values ×100
}
```

---

## Architecture

```
BattlePart (asmref into the battle assembly)
  BattleBus.TurnFlow                          — bus part: CurrentTurn, OnTurnStarted/OnTurnEnded, EndTurn,
                                                GetTurnForecast, handler registration with an owner key, formula from settings
  ICurrentTurn, ITurnFlowHandler, TurnKind    — current turn, turn handler, turn kind
  TurnKey                                     — turn key: each turn has its own object, compared by reference
  CountdownFormula                            — tempo formula abstraction, settings slot element
  BattleSystemBattleSettings.TurnFlow         — settings part: formula field, load validation and self-check
Model (internal)                              — turn state, phase, turn state format in the snapshot
Controllers (internal)                        — queue controller, mover and placement plan selection,
                                                the single model writer, turn handler and turn state provider
Carriers, Logics (internal)                   — the queue's carrier on the Observer, new countdown and advance logics
ExiledTurnEndData                             — data of the turn end wave of an exiled pawn (for trait logics)
Formulas                                      — DefaultCountdownFormula
Save (internal)                               — writing and parsing the turn state string
Bootstrap (internal)                          — session start reset, registrations and subscriptions
```

The part in the battle assembly only forwards: the turn rules are in the TurnFlow assembly. Executors and views depend only on the battle assembly. The architecture does not provide for swapping the queue: when the turn rules change, the package is removed together with its bus and settings parts and replaced with a new one before building and compiling.

Only `TurnFlowDataController` writes the model. The queue controller decides the writes during a battle; the second entry is restoring the turn from a save while the battle is "loading".

---

## Contract

### Queue step

Every step runs on the frame after an ImpactWave idle while the battle is in "battle"; the battle's idle pass has already run by that frame. While the preview flag is raised, the queue stands still; the step is done after the flag is lowered. A step does one action — the first that applies:

1. The first placement is not done yet — "countdown set" for all selectable pawns.
2. There are revived pawns — "countdown set" for them.
3. The turn is in "control" and the mover fell, was exiled, or a request was accepted — "turn end".
4. A turn in "control" restored from a save — the turn start event, without a start wave.
5. No turn — selection: the lowest countdown is above 0 — "time advance" by it; otherwise "turn start".

A selectable pawn is a main index entry: not exiled, alive, ready. Dead and exiled pawns are not selected; their countdown stands still.

### Turn states

| From | To | Cause |
|---|---|---|
| no turn | start | a mover is chosen, countdown ≤ 0; the "turn start" wave is placed |
| start | control | the start wave finished, the pawn is not blocked; start event |
| start | end | the start wave finished, the pawn is blocked: kind "skip", start event, "turn end" wave |
| control | end | an accepted request, the pawn fell or was exiled; "turn end" wave |
| end | no turn | the end wave finished; end event |
| any | no turn | the battle left "battle" |

On an ImpactWave idle the phase is only "no turn" or "control": "start" and "end" last while their wave runs.

### Bus

| Member | Rule |
|---|---|
| `CurrentTurn` | turn key, pawn, side, turn kind, ending flag; "no turn" — empty key and pawn, side −1, kind `None`, not ending, all at once |
| `OnTurnStarted` | `CurrentTurn` is already filled |
| `OnTurnEnded` | `CurrentTurn` still shows the pawn that finished; after the dispatch there is no turn |
| `EndTurn(key)` | a request: the answer comes at once. Rejected (`false`, error in the log) — the key is empty or belongs to another turn, the turn is not in "control", the battle is not in "battle", a request was already accepted, the preview flag is raised |
| `GetTurnForecast(count)` | the next turns with the present countdowns, parameters and living pawns; calculated on every call, writes nothing to the battle. The mover stands at its next place. The battle is not in "battle" or there is no one to select — empty; `count` below 0 — exception. While the preview flag is raised, parameters and living pawns come from the trial |
| `RegisterTurnFlowHandler` | one handler per session; the package registers itself |
| `RaiseTurnStarted/Ended` | only for the owner of the handler key; a foreign key throws |
| `CountdownFormula` | the formula from settings; null — the settings are invalid |

Event order: while the battle has not left "battle", the end of the previous turn comes before the next start. Exceptions:

- the battle left "battle" mid-turn — no end event, the battle state change tells that the turn closed; the battle may leave "battle" right inside a turn event dispatch (a battle operation in a subscriber) — the next subscribers see "no turn";
- after a load mid-turn the start comes again, without an end;
- after a load with a fallen or exiled mover — an end without a start.

A subscriber that reads the turn checks the turn kind. A subscriber exception is logged and the battle goes to "Faulted". An executor may use battle operations from the start event: turn events are not dispatched inside a battle dispatch.

Remember the turn key in the start event. A late request is then rejected and does not close the next turn of the same pawn. A key read from `CurrentTurn` right before the call gives no such protection. A turn restored from a save gets a new key.

### Waves

All waves are roots from the battle's Observer with the queue's carrier; the source is impersonal (`IImpersonalSource`).

| Wave | Call kind | Targets | Writes |
|---|---|---|---|
| Countdown set | `CountdownSet` | selectable or revived pawns | a new countdown by the formula |
| Time advance | `TimeAdvance` | selectable pawns | minus the lowest countdown |
| Turn start | `TurnStart` | the mover | a new countdown by the formula |
| Turn end | `TurnEnd` | the mover; an exiled one — no addressee (the target is the Observer) | nothing — a signal for traits |

Trait logics:

- react to "turn start" and "turn end"; they do not have to react to "countdown set" and "time advance";
- reactions are collected from the whole roster; whose turn it is — the actual target of the wave;
- the target of a "turn end" is the Observer when the mover was exiled on its turn. Its entry is in the root's executor data (`ExiledTurnEndData.Mover`, the first frame journal record tagged `JournalTags.PlacementData`). A logic that reads it needs a reference to the TurnFlow assembly.

### Save

- On every idle the battle takes the turn state string: the first placement flag, the phase ("no turn" or "control"), the mover number (−1 — none), the numbers of revived pawns waiting for placement. Countdowns are in the pawn states of the same snapshot.
- On load the string is parsed before the battle leaves "loading". An invalid string throws and the battle goes to "Faulted". An empty string — no turn.
- A turn in "control" after a load — the start event without a start wave: the turn start effects already fired before the save. Part of the turn's resources may have been spent — the executor reads them from the pawn.
- The format's type and property names are the save format: do not rename or move them; new fields only at the end.

### Settings

| Field | Rule | Default |
|---|---|---|
| countdown formula (`BattleSystemBattleSettings`) | exactly one, required; the type is found | not set |
| `DefaultCountdownFormula` "Base" | > 0 | 1000 |

A formula is a pure function: the input is game parameter values by Vocabulary keys in ×100 fixed point, the output is whole units of at least 1. A formula subclass is marked `[Serializable]` and `[Preserve]` and has a parameterless constructor; moving and renaming only with `[MovedFrom]`. A subclass checks its own fields by overriding `SelfCheckParameters` in its editor part.

`DefaultCountdownFormula`: `max(1, floor(Base / max(speed, 1)))`.

---

## Limitations

- The failure policy is FailFast: a contract violation is a loud refusal. An exception in the queue's own entry (step, wave continuation, request, turn event subscriber) sends the battle to "Faulted" while the battle is in "battle"; otherwise it is an error in the log.
- A turn the executor never ends hangs: there is no time limit.
- A time advance that changed no countdown means "Faulted": a trait logic that raised countdowns on the advance wave would otherwise loop it. Trait logics do not act on an impersonal source.
- One turn handler per session; the package registers itself. If the battle rejected registering the turn state provider, the carrier provider or the handler — an error in the log, the turn queue does not work in this session.
- The battle leaving "battle" closes the turn and clears the revival marks; the first placement flag stays until the battle turns off. Outside "battle" `CurrentTurn` is empty.
- Main thread only.

---

## Edge cases

| Case | Behaviour |
|---|---|
| The pawn is blocked at turn start | kind "skip": start event, then right away the end wave and end event |
| The mover fell on its turn | the turn closes on the next step, without a request |
| The mover was exiled on its turn | a "turn end" wave without an addressee, the exiled entry in the executor data |
| A pawn revived | a new countdown by placement on the next step; the mark survives a save |
| All pawns are dead or exiled | the battle decides the outcome; the queue places nothing |
| The formula returned less than 1 or threw | the battle goes "Faulted" |
| An `EndTurn` request while ImpactWave is free | a step on the next frame |
| A turn start subscriber raised the preview flag on a skipped turn | the battle goes "Faulted": the turn end wave would become a trial. Raise the flag only in a "control" turn |
| A subsystem needs ImpactWave after the queue step | wait for the second free frame in a row: the step takes the first one after an idle (the ability forecast does this) |
| The battle left "battle" during a turn wave | the wave continuation does nothing; the turn is closed |
| Loading with a turn in "control" | the start event again, without a start wave |
| The turn string in the snapshot is broken | an exception on load, the battle goes "Faulted" |
