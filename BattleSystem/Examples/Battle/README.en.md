# Battle (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.Battle`
**Assembly:** `ru.vortex.battle.examples.battle`
**Platform:** Unity (project layer sample)
**Status:** sample

> Built from a specification and checked by code evaluations. Acceptance scenarios in Unity have not been run yet. The public surface may change.

---

## Purpose

The sample battle is the calculation owner on top of BattleImpactRules and BattleTraits: two sides of `ExamplePawn` pawns, their order and availability for the base, the battle lifecycle from start to transferring the result back into characters, the outcome, a snapshot for the game save, and stopping the battle on failure.

Features:

- **Start from a setup** — pawns are born from participant data one by one: side 0, then side 1
- **Load from a save** — the snapshot is accepted while the game loads; the battle is assembled after the game confirms
- **Start from a snapshot string** — for alternative mechanics (for example, turn rollback)
- **Main index** — the battle's common roster: each pawn with a number, side, character guid and exile mark
- **Available pawn list for the base** (`IPawnRoster`) and the calculation fact sink
- **ImpactWave idle handling** — exiles, outcome by request, position recalculation, outcome by fallen sides, snapshot
- **Outcome**: "save" transfers pawn states into characters; "rollback" turns the battle off without transfer
- **"Faulted"** — the battle stops on a failure of the calculation, foreign code, loading, or by the watchdog; the game does not crash
- **Game save participant** (`ISaveable`)
- **Settings extension slot** — data of higher packages (for example, AI), returned by type
- **Pawn extensions** — the list of mechanics' models every battle pawn gets; the battle passes it to Pawn and does not interpret it
- **Rolls** — the battle's randomness: a replaceable roll logic, a random mode, a roll journal; the seed and the journal are in the snapshot
- **Observer** — the battle's service pawn, the mechanism for launching impersonal waves, i.e. waves not tied to a specific pawn: battle systems (the turn queue) act on pawns through it with ordinary waves, without hanging service traits on fighters; it takes part in every battle frame, so its carriers' reactions see the whole calculation

Outside the package:

- The character and its data — the participant adapter and participant (project code)
- Turn queue — the TurnFlow sample package: the turn state and Observer carrier provider, its own bus and settings parts
- Ability, trait and AI logic — other packages
- Displaying the battle, exiled pawns and "Faulted" — views
- Deciding when to confirm a battle load or start a new one — game code

---

## Dependencies

- `ru.vortex.battle.examples.pawn` — pawn, creation, preparation, state capture, position
- `ru.vortex.battle.examples.vocabulary` — sample parameter and roster phase keys, the impersonal source marker `IImpersonalSource`
- `ru.vortex.battle.impactrules` — the base: `BasePawn`, `IPawnRoster`, `IFactSink`, roster registration
- `ru.vortex.battle.traits`
- `ru.vortex.core.impactwave` — busy state, idle notification, fault and its reset, the probe flag
- `ru.vortex.core.randomsystem` — the generator of the bundled roll logic
- `ru.vortex.sdk.game.core` — the game going `Off`
- `ru.vortex.save` — `ISaveable`, save load start and completion
- `ru.vortex.apploader` — battle processes via `Loader.RunAlone`
- `ru.vortex.unity.CoreAssetsSystem`, `ru.vortex.unity.datatests.selfcheck` — settings asset and its self-check
- `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`, `UniTask`

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` (the **Battle Examples** toggle, ExampleCode section in SDK Settings) and `USING_VORTEX_BATTLE_IMPACTS` (the **Battle Impacts** toggle) define symbols.

Settings — the `BattleSystemBattleSettings` asset; the editor creates it in `Resources/Settings` automatically (menu **Vortex/Settings/Battle Example**). The asset is found by type: any `Resources` subfolder will do, but exactly one asset is required.

---

## Usage

The access point is `BattleBus`. Operations return `true` (accepted) or `false` (rejected with an error in the log, or the battle went to "Faulted" — see `BattleBus.Data.State`).

Register project seams once per session, before the first battle:

```csharp
BattleBus.RegisterParticipantAdapter(adapter);   // finds a participant by guid when loading from a snapshot
BattleBus.RegisterTurnStateProvider(turnQueue);  // turn state in the snapshot; optional
BattleBus.RegisterObserverCarrierProvider(turnQueue); // a carrier for the Observer in every battle; there may be several providers
```

An impersonal wave is a root from the Observer, in "battle" only:

```csharp
// carrier — the carrier this system gave the Observer from CreateCarrier when the battle started
var root = BattleBus.PlaceObserverRoot(carrier, ExampleCallKinds.TurnStart, new[] { pawn }, null, OnTurnStarted);
if (root == null)
    return;                                            // rejected: reason in the log

// no addressee: the actual target is the Observer itself (for example, the turn end of an already exiled pawn)
BattleBus.PlaceObserverSelfRoot(carrier, ExampleCallKinds.TurnEnd, exiledTurnData, OnTurnEnded);
```

A logic that reads the frame source checks for impersonality first:

```csharp
if (context.Source is IImpersonalSource)
    return;                                            // no source pawn: no counterattack, no healing the source
```

Start from a setup:

```csharp
var setup = new BattleSetup(playerParticipants, enemyParticipants);   // IBattleParticipant in order
if (!BattleBus.StartFromSetup(setup))
    return;                                                            // reason in the log

BattleBus.OnStateChanged += (previous, next) =>
{
    if (next == BattleState.EndGame)
        ShowResult(BattleBus.Data.Winner);                             // 0 — the player's side won
};
```

During the battle:

```csharp
BattleBus.Exile(pawn);        // on the next ImpactWave idle; irreversible
BattleBus.Finish(winnerSide); // outcome by request — on the next idle
BattleBus.OnFact += fact => Log(fact);
BattleBus.OnExiled += pawn => ShowExiled(pawn);   // the exile was applied
```

A roll — from a calculation logic or AI, not from a view:

```csharp
var sum = BattleBus.Roll(6, 6);                    // the "sum of dice" logic: 2–12
var journal = BattleBus.Data.Rolls.Journal;        // the roll journal; every battle launch has its own roll model
```

Ending:

```csharp
BattleBus.Save();      // "end game" → transfer into characters → "off"
BattleBus.Rollback();  // "end game" → "off" without transfer
```

Loading a game with a battle:

```csharp
// the game save load put a battle snapshot aside: the state is AwaitingConfirmation
if (BattleBus.Data.State == BattleState.AwaitingConfirmation)
    BattleBus.ConfirmLoad();          // when the game is ready; a new battle from a setup discards the snapshot
```

Settings extension:

```csharp
var ai = BattleBus.GetExtension<MyAiSettings>();   // MyAiSettings : BattleConfigExtension; null — none
```

---

## Architecture

```
BattleBus                                    — access point: read-only model, events, operations, extensions
BattleData, BattleIndex, BattlePawnEntry     — battle model (read-only outside), main index, pawn entry
BattleSetup                                  — start-from-setup input
BattleState, BattleFailureReason/Source      — battle state; "Faulted" reason
IBattleParticipant, IBattleParticipantAdapter, ITurnStateProvider, IObserverCarrierProvider — project seams
ObserverPawn (internal)                      — the Observer: service pawn with an empty map, impersonal source marker
BattleSystemBattleSettings                   — settings asset with self-check
BattleConfigExtension                        — extension slot element base
RollLogic, DiceSumRollLogic                  — roll logic: the slot abstraction and the bundled "sum of dice"
RollData, RollRecord, BattleRandomMode       — the battle's seed and roll journal; a roll record; the random mode
Controllers (internal)                       — operations controller, state machine, idle, outcome, exile, roster,
                                               Observer, fault and watchdog, snapshot and codec, slots, rolls,
                                               save participant, the single model writer
Processes (internal)                         — load from setup, load from snapshot (the Observer is the first step), transfer
Bootstrap (internal)                         — session start reset, registration and subscriptions
```

**`BattleBus` is the battle system's composite entry point, extended by subsystems.** The bus is declared `partial`: a battle subsystem (for example, the turn queue) adds its part as files in its own folder, linked into the battle assembly via asmref. The game and neighbouring packages get a single access point to the battle, while the functions stay separated by subsystem. Rules for such a part:

- the part only forwards into the subsystem's assembly: a handler slot, seam types; decisions and rules belong to the subsystem;
- the part has its own section of the bus with its own failure rules; the battle operation rules (battle step, "Faulted") do not apply to it;
- the part does not touch the battle's internal types, even though asmref exposes them;
- the part does not know the subsystem's types: the subsystem assembly references the battle assembly, a reverse reference would create a cycle;
- **the architecture does not provide for swapping the subsystem**: when its rules change, the bus part is removed together with the subsystem and replaced with a new one before building and compiling.

The same mechanism applies to settings: a subsystem adds its fields to `BattleSystemBattleSettings` as a partial part. A settings part plugs into the settings load validation and the self-check through the `ValidateParts` and `SelfCheckParts` partial methods: invalid fields of a part make the whole battle settings invalid. Each method is implemented by exactly one part (TurnFlow now); a second subsystem needs its own hook — by changing the battle. A bus part reads its own settings fields through `BattleBus.Config` — the validated asset, exposed to parts only (`internal`). The rule for choosing: **a slot is a choice among N implementations** (for example, the AI list in the config extension slot); **partial is a fixed composition split into parts as a safeguard against cyclic references between assemblies**.

Only `BattleDataController` writes the model; only the state machine writes the state. Every entry into the battle (an operation, handling a foreign event, a process step) runs as one whole step: signals that arrive during a step or a battle event dispatch wait for its end in a single queue.

---

## Contract

### States and transitions

| From | To | Cause |
|---|---|---|
| off | awaiting confirmation | a game save load completed, the game is not "off", the save holds a valid battle snapshot |
| off | faulted | the snapshot from the save is broken and the game is not "off"; start from a string: the string is broken or slots are not ready |
| off / awaiting | loading | start from a setup; start from a string; load confirmation |
| loading | battle / end game | all pawns processed; an empty side or an "end game" snapshot goes straight to "end game" |
| battle | end game | on idle: a side has fallen, or outcome by request |
| end game | saving → off | "save": transfer one pawn per frame |
| end game | off | "rollback" |
| any except off and faulted | faulted | failure (see "Limitations") |
| any | off | the game went `Off`; the start of any game save load |

There is no way out of "Faulted" except turning off.

### Operations

| Operation | States | Conditions |
|---|---|---|
| `StartFromSetup` | off, awaiting | ImpactWave is free; the setup is set, participants are not null, no more than `MaxPawnsPerSide` per side; settings are valid |
| `StartFromSave` | off | ImpactWave is free |
| `ConfirmLoad` | awaiting | ImpactWave is free; the adapter is registered if the snapshot has guids; the turn state provider — if the snapshot holds its state |
| `Finish`, `Exile` | battle | a request; executed on the next idle |
| `Save`, `Rollback` | end game | — |
| `Fault` | except off | — |
| `PlaceObserverRoot` | battle | returns a root reference; empty — rejected (log) or the battle went "Faulted" |
| `PlaceObserverSelfRoot` | battle | the same; a root without an addressee — the actual target is the Observer itself |
| `Register…` | any | once per session; each Observer carrier provider once |
| `Roll` | rolls are started | the answer is a number; a refusal is an exception: rolls are not started, a call from a battle event dispatch or from inside a probe |

Operations are rejected from a battle event dispatch and from inside a battle step — from code the battle called itself (participant, adapter, turn state provider, Observer carrier provider, pawn events, state capture). The exception is the `Finish` and `Exile` requests outside a dispatch. Do the needed action on the next frame or on a battle event.

### Events

- `OnStateChanged(previous, next)` — after the whole transition is written. A subscriber exception is logged, the other subscribers still get the event, then the battle goes to "Faulted".
- `OnFact(fact)` — a calculation fact from inside an ImpactWave frame; a subscriber exception means "Faulted" and does not reach the calculation.
- `OnExiled(pawn)` — an exile was applied: in the idle pass, one event per exiled pawn, after the available list is rebuilt. A subscriber exception is logged, the other subscribers still get the event, the battle goes to "Faulted"; battle operations from the handler are rejected.
- `OnIdle()` — an idle came and the battle has not accepted anything on it yet: exiles, outcome and snapshot come after the dispatch. Only in "battle", at the start of every idle pass. This is where a subsystem checks that it is ready for a snapshot: a subscriber exception means "Faulted" with nothing accepted; if a subscriber placed a root, the pass waits for the next idle and the event comes again.
- Subscribers are reset on subsystem registration: subscribe later and unsubscribe yourself.

### Roster and index

- The main index is the battle's common roster: numbers run from 0 without gaps, side 0 first; exiled pawns stay in it until the end of the battle with a mark that is saved.
- The base sees the index filtered by state: in "loading" — every entry (each pawn goes through preparation, exiled ones too) and the pawn being born; in other states — entries without exiled ones.
- A pawn from a setup gets a number only once ready. A pawn that failed preparation stays in the model among the not-born: outside the index, calculation, outcome, transfer and snapshot; the participant is skipped.
- The Observer is in the available list in every state while it exists, but not in the index.

### The Observer and impersonal waves

- One per battle. It is created as the first step of every load process, before the fighting pawns: it gets carriers from the providers in registration order and goes through base preparation. It lives until the battle turns off; it stays in "Faulted". It is not in the snapshot — on a battle load it is created anew.
- Not a fighter: outside the index, sides, outcome, exile, position recalculation, snapshot and transfer. It has no parameters and no counters.
- A carrier provider (`IObserverCarrierProvider`) registers once per session and gives a fresh stateless carrier for every battle. A provider registered after the Observer was created joins the next battle.
- Only `PlaceObserverRoot` and `PlaceObserverSelfRoot` place a root from the Observer — in "battle", outside a dispatch and a battle step. `PlaceObserverRoot` targets main index pawns, and the Observer is never among them. `PlaceObserverSelfRoot` is a root without an addressee: the actual target is the Observer itself; it is needed when the target pawn is not in the available list (exiled) but trait reactions still need the event.
- Reactions of the targets' traits get the Observer as the source: the base calls reactions without a type check. Impersonality is a property of the source; logics recognise it by the Vocabulary marker `IImpersonalSource` in any frame, child frames included, and do not act on such a source as on a pawn (hit, heal, Pawn predicates, casting to `ExamplePawn`).
- The bus does not expose the pawn, but logics get it as a base pawn, and the base commands are public. So a logic does not call base commands on the Observer: it does not place roots from it, attach, detach or disable its carriers. This is a consumer contract — the battle does not check it.
- The base places every root on the whole available list and calls reactions of every frame participant. So the Observer takes part in every frame of every wave, and its carriers' reactions fire in all battle frames, including one pawn hitting another and the birth phase. Reactions of an Observer carrier filter frames themselves (call kind, own root). Its carriers' capsules work only in its own roots — on their actual targets.

### Rolls

- The selected roll logic defines the meaning of the input and the result — see its description. `DiceSumRollLogic`: each number is a die with that many sides, the result is the sum; the sum of sides is at most 255.
- Every roll is a journal record: the seed before the roll, the input, the rolled numbers, the result. An extra roll shifts the sequence, so views and the battle log do not roll.
- A probe does not play chance: a roll from inside it is an exception. The launch check and the plan before the first root still run outside the probe: do not roll in them either.
- The random mode decides where the seed comes from: `Normal` — a new one both at start and on load; `Reproducible` — a new one at start, on load the sequence continues from the snapshot; `Debug` — the settings seed at start, on load the sequence continues.
- On load, rolls start after the pawns are prepared: do not roll during preparation.

### Outcome

- A side has fallen when it has no living non-exiled pawns; the winner is the other side; if both fell, side 1 wins.
- The winner is set once: on idle, at start with an empty side, or from a snapshot.

### Save

- The snapshot holds the pawn state (`PawnSaveData`), side, number, guid and exile mark of each entry, the state ("battle" or "end game"), the winner, the turn state as the provider's string, the seed and the roll journal. It is captured on ImpactWave idle; if capture fails, the previous snapshot stays.
- The game save gets: "off" — no battle; "awaiting" — the snapshot put aside; "loading" from a snapshot — that same snapshot, from a setup — no battle, with a warning in the log; "battle", "end game", "faulted" — the last snapshot; "saving" — the final one.
- A game save load turns a running battle off without transfer. The snapshot from the save is applied when the load completes; the battle is assembled only after `ConfirmLoad`.
- The game load failed, or the game was exited before it ended (the game is "off") — the snapshot is discarded with a warning and the battle stays off.
- Loading a battle from a snapshot failed — the battle is "faulted", the snapshot stays the last one and goes into the save.
- Database must be loaded before a battle starts or loads: that is the caller's job. A trait missing from it is skipped with a warning on load — with Database not loaded, the pawns would be left without traits.
- Snapshot type and property names, as well as namespaces and assemblies, are the save format: do not rename or move them. The snapshot has no version number: a new pawn extension or a new map parameter makes earlier saves with a battle unloadable.

### Settings

| Field | Rule | Default |
|---|---|---|
| `MaxPawnsPerSide` | ≥ 1 | 3 |
| `HpShare` | > 0 and ≤ 1 | 1 |
| `ManaShare` | 0–1 | 1 |
| `WatchdogSeconds` | > 0, finite | 20 |
| extension slot | no empty elements and no repeats of the exact type | empty |
| `pawnExtensions` | no empty elements and no repeats of the exact type; the ability package requires `TurnActionCounters` | empty |
| `rollLogic` | required | not set |
| `randomMode` | `Normal`, `Reproducible` or `Debug` | `Normal` |
| `debugSeed` | works in `Debug` only | 0 |
| subsystem part fields | the part's rules (TurnFlow — the turn countdown formula is required) | — |

A pawn's starting `hp` and `mana` are the share of the maximum rounded down; the turn countdown is 0.

---

## Limitations

- The failure policy is resilience in the sense of "the game does not crash": a failure does not bring the game down, but the battle is not rescued — it stops in "Faulted".
- "Faulted" is caused by: an exception in a battle action or in foreign code it called, an ImpactWave fault, no idle for longer than `WatchdogSeconds`, a child system message (`Fault`), a soft refusal while loading from a snapshot, a process cancelled by the loader.
- The loader is shared by all systems: a battle start cuts off another system's load, and another launch during a battle process sends the battle to "Faulted", leaving a transfer partial. Do not start other systems' loads while a battle process runs.
- A save edited by the player is outside the protection model.
- Settings errors are caught by the editor self-check; invalid settings in play mode refuse the start.
- Main thread only.

---

## Edge cases

| Case | Behaviour |
|---|---|
| Repeated guid in the setup | the participant is skipped with a log entry; an empty guid (mob) may repeat |
| Soft refusal of a pawn's birth | the participant is skipped, the battle goes on; the pawn is among the not-born |
| A side is empty at start | straight to "end game", the other side won |
| Both sides fell | side 1 wins |
| The adapter does not find a participant on load | the battle loads, that pawn gets no transfer |
| The "end game" snapshot was not captured on the transition | the next idle, or `Save` while ImpactWave is free, captures it; otherwise `Save` is rejected |
| `Save` with an empty index | the transfer reaches "off" at once, the answer is `true` |
| A state change subscriber threw | the dispatch completes, then "Faulted" |
| The ImpactWave `ResetFault` was rejected on turning off | one retry on the next frame |
| The battle turned off in the middle of a computation that failed later | the fault is reset on the next frame, with an error in the log; a new battle can start. The battle does not touch a foreign ImpactWave fault while "off" |
| An exiled pawn in the snapshot | goes through preparation on load and leaves the calculation when "loading" ends |
| No Observer carrier providers | the Observer is created without carriers; there is nothing to place roots from it with |
| A provider threw or returned an empty carrier | "Faulted"; the Observer stays in the model until turning off |
| `PlaceObserverRoot` or `PlaceObserverSelfRoot` outside "battle", from a dispatch or a battle step | rejected with a log entry, the answer is empty |
| Saving and loading a battle with the Observer | the Observer is not in the snapshot: snapshot, transfer and outcome iterate only the main index. On load it is created anew as the first step; the loaded pawns are prepared with it already in the roster |
