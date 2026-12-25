# Pawn (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.Pawn`
**Assembly:** `ru.vortex.battle.examples.pawn`
**Platform:** Unity (project layer sample)
**Status:** sample

> Built from a specification and checked by code evaluations. Acceptance scenarios in Unity have not been run yet. The public surface may change.

---

## Purpose

The battle pawn of the battle sample: a calculation participant on top of BattleImpactRules and BattleTraits with a fixed parameter map, a name, a class key and a level. The package creates a pawn for battle from character data or from a save, prepares it for battle, takes its state and keeps its battle position.

Features:

- **Pawn** (`ExamplePawn`) — a map of nine wave parameters, a lifecycle stage, a battle position, moment values, a position change event
- **Birth**: creation from character data (`PawnBirthData`) resolving traits by GUID, then preparation attaching the traits
- **Load**: creation from a save (`PawnSaveData`) restoring the traits, then preparation
- **State taking** — `PawnSaveData` for the battle save and for transfer back to the character
- **Predicates** "dead" and "blocked", expected and real, position recalculation with a change event
- **Moment values** — free parameters for ability logics
- **Extensions** (`IPawnExtension`) — data models of other mechanics that live on the pawn: the pawn stores, saves and returns them by type but does not interpret them
- **Value rules** — one set of checks for the birth input, the load input and state taking

Out of scope:

- Roster, sides, battle phases, calling the position recalculation on idle — Battle
- The character and data transfer between the character and the pawn — the character adapter
- Logics: blocking, resource limit, trait stacking, turn countdown — other sample packages
- Showing a pawn — views

---

## Dependencies

- `ru.vortex.battle.impactrules` — the base: `BasePawn`, parameters, base preparation, modifier collection
- `ru.vortex.battle.traits` — attaching traits, snapshots and restoring, trait definitions
- `ru.vortex.core.impactwave` — queue busy flag, field accumulators, preview flag
- `ru.vortex.battle.examples.vocabulary` — sample parameter and modifier keys
- `ru.vortex.database` — trait definitions by GUID
- `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` define (the **Battle Examples** toggle, ExampleCode section of SDK Settings) and the `USING_VORTEX_BATTLE_IMPACTS` define (the **Battle Impacts** toggle). The package has no assets or settings.

---

## Usage

Parameter values are integers ×100 keyed by `ExampleParameterKeys`.

Birth — creation, roster registration, preparation:

```csharp
var data = new PawnBirthData(id, classKey, level, values, traitGuids);   // every map key; traits — GUIDs in attach order
var pawn = PawnCreationController.CreateFromBirth(data, extensions, out var traits);   // extensions — the extension composition
if (pawn == null)
    return;                                                        // refused: reason in the log, nothing created

roster.Add(pawn);                                                  // the roster is the caller's concern
if (!pawn.PrepareBirth(traits))                                    // the trait list from this pawn's creation
    roster.Remove(pawn);                                           // refused: discard the pawn
```

Load:

```csharp
var pawn = PawnCreationController.CreateFromSave(saveData, extensions);   // null — refused
roster.Add(pawn);
pawn.PrepareLoad();                                            // stage "ready", position recalculated at once
```

State taking:

```csharp
var state = pawn.TakeState();   // a ready pawn only, ImpactWave idle; null — refused
```

Position — recalculation on ImpactWave idle and subscription:

```csharp
pawn.OnPositionChanged += (p, previous, current) => Show(p, current);   // the first event comes from Undefined

if (pawn.Lifecycle == PawnLifecycle.Ready)   // the caller checks the stage
    pawn.RecalculatePosition();

var canAct = !pawn.IsDead() && !pawn.IsBlocked();   // inside a wave — predicates, not the position
```

A moment value from an ability logic:

```csharp
pawn.SetMoment(ExampleParameterKeys.Attack, 1500);   // +15 attack power for the ability
// …
pawn.SetMoment(ExampleParameterKeys.Attack, 0);      // outside an ability — 0
```

A custom extension — a mechanic's model and reading it from the pawn:

```csharp
[Serializable, Preserve]
public sealed class ComboData : IPawnExtension
{
    private readonly ImpactCounter _hits = new();

    public int Hits { get => _hits.Value; internal set => _hits.SetValue(value); }   // an int property — for saving
}

var hits = pawn.GetExtension<ComboData>().Hits;   // not in the extension list — exception
```

---

## Architecture

```
ExamplePawn : BasePawn                     — pawn: map, name, class, level, stage, position, moment values, extensions, position change event
IPawnExtension                             — marker of an extension model, no members
PawnBirthData                              — birth input: core and trait GUIDs
PawnSaveData, PawnCore                     — state for the save (load input, state taking output); shared core
PawnLifecycle, PawnPosition                — lifecycle stage; battle position
ExamplePawnMap (internal)                  — fixed composition of the parameter map
PawnCreationController                     — creation and preparation on birth and load
PawnSaveController                         — state taking
PawnPositionController                     — predicates and position recalculation
ExamplePawnController                      — setters: stage and position (internal), moment values
PawnValueRules, PawnExtensionRules, PawnTools (internal) — value rules; extension set rules; log and refusal message format
```

Only creation and preparation write the stage, only the recalculation writes the position, logics write moment values through `SetMoment`; wave values change only in ImpactWave frames.

---

## Contract

### Parameter map

| Key | Kind | Limiter | Recalculation result |
|---|---|---|---|
| `hp` | resource | `hp.max` | whole units |
| `hp.max` | limiter | — | whole units |
| `mana` | resource | `mana.max` | whole units |
| `mana.max` | limiter | — | whole units |
| `attack` | ordinary | — | whole units |
| `ability` | ordinary | — | whole units |
| `luck` | ordinary | — | not rounded |
| `speed` | ordinary | — | whole units |
| `countdown` | ordinary (turn countdown) | — | whole units |

Moment values exist for `attack`, `ability`, `luck`, `speed`.

### Operations

| Operation | Conditions | Result |
|---|---|---|
| `CreateFromBirth` | ImpactWave idle; non-empty name; a level of at least 1; every map key present (extra keys — warning); all values ≥ 0; `hp.max` > 0; a resource not above its limiter; trait list set; every GUID exists in Database; the extension list is valid | pawn "created", extensions are new, with constructor values; an empty class key becomes `null` |
| `PrepareBirth` | ImpactWave idle; stage "created"; trait list set; the pawn has no carriers | base preparation, traits attached in order (repeats allowed); stage "ready" right after the attach roots are placed — they finish in the ImpactWave queue |
| `CreateFromSave` | ImpactWave idle; non-empty name; a level of at least 1; every map key and pure values present; pure values ≥ 0; pure `hp.max` > 0; a resource not above the game value of its limiter; the extension list is valid and each one has a saved model | pawn "created", traits restored in their saved status, extensions are copies of the saved ones |
| `PrepareLoad` | ImpactWave idle; stage "created" | base preparation; stage "ready"; position recalculated at once |
| `TakeState` | stage "ready"; ImpactWave idle; the preview flag is lowered; accumulators of every map field empty; a resource not above the game value of its limiter; all moment values are 0 | `PawnSaveData` |

A broken condition logs an error in the form "{entry} пешки {name}: {reason}." and returns `null` or `false`; the pawn is not changed. Caller preconditions: the pawn is registered in the roster between creation and preparation; birth preparation only for a birth pawn, load preparation only for a load pawn; no foreign attachments on the pawn before preparation; creation and preparation are not called from the ImpactWave idle notification (base preparation is refused there).

### Position

- "Dead" ⇔ the `hp` value with the current frame accumulator ≤ 0. "Blocked" ⇔ the pawn is not dead and has at least one modifier keyed `action.blocked`. Otherwise "active".
- The predicates have two answers. `IsDead` and `IsBlocked` give the expected one: under the raised preview flag it is the probe result; logics and battle rules ask for it. `IsReallyDead` and `IsReallyBlocked` give the real one and do not depend on the flag. The position is computed from the real one.
- Recalculation: if changed — write, then the `OnPositionChanged` event. The first event comes from `Undefined`: it sets the position rather than changes it.
- Recalculation refuses (error in the log, no write, no event) if the pawn is not "ready" or ImpactWave is busy.
- Predicates are valid only for a prepared pawn. The base forbids calling `IsBlocked` from a modifier source.
- `IsBlocked` answers by the active carriers: inside the root that applies, removes, disables or enables a block, the answer is still the old one. The new block is visible in the root's continuation and later.
- The order of traits in the birth data matters: the battle rules treat the first ability in the list as the pawn's basic attack. Pawn does not check this.

### Moment values

- Free parameters, not wave ones: written past ImpactWave at any moment, including inside a frame; the wave neither sees nor guards them. A probe has no value of its own here: a logic does not write them in a probe — the write would be real.
- A parameter's result for an ability is the game value plus the moment value. Outside an ability the value is 0, otherwise state taking refuses.

### Extensions

- The extension list defines the composition only: each pawn gets its own instances of the same types with constructor values. An empty list means a pawn without extensions; `null`, an empty element or a repeated type — creation refused.
- `GetExtension<T>()` returns the model by its exact type; a type missing from the list — `KeyNotFoundException`. Only the controller of the mechanic writes to its model.
- A model has its own `[Serializable]`, a parameterless constructor, data in properties saved by the Vortex serializer, and `[Preserve]` for IL2CPP.
- A number changed by logics during a calculation is an `ImpactCounter` only, otherwise a probe would really change it. A counter is a private instance field, not a static one; it is created once together with the model and never replaced. A saved counter needs an `int` property: the serializer skips the counter itself.
- The wave does not guard extensions: a write is not rolled back when the calculation fails.

### Save

- `PawnCore` — the name, the class key, the level and `Values`: values for calculation (game values; the current one for a resource), `PawnSaveData.PureValues` — pure values of ordinary parameters and limiters, `PawnSaveData.Traits` — trait snapshots in set order, plus the extension models. The state holds no moment values, stage or position.
- Any taken state loads while the parameter map and the extension list stay the same: game values and resources are checked on load only against the limiter. A new map parameter or a new extension makes earlier saves unloadable; extra ones are skipped with a warning.
- Type names, namespace, assembly and property names of `PawnSaveData` and `PawnCore` (including the `ValuesData`, `PureValuesData`, `TraitsData`, `ExtensionsData` stores), as well as of extension models, are the save format: do not rename or move them.

---

## Limitations

- Failure policy FailFast: a broken input or stage — an error in the log and a refusal; base and Traits exceptions are not caught and go to the caller.
- `OnPositionChanged` subscriber exceptions are not isolated: an exception stops the dispatch, the position is already written. A subscriber must not change the pawn's values synchronously — a nested recalculation would overtake the dispatch of the previous change.
- The roster, battle phase and call order are not checked — they are caller preconditions.
- Main thread only.

---

## Edge cases

| Case | Behaviour |
|---|---|
| Pawn born with `hp` = 0 | created; the first recalculation gives "dead" |
| Repeated preparation | refused: the stage is already "ready" or the pawn has carriers |
| Base refusal in the middle of birth preparation | refused; attach roots already placed finish — discard the pawn |
| Refusal leaving no trace (base preparation, first trait) | a repeated preparation runs in full, without duplicates |
| Exception after the stage is written in `PrepareLoad` | goes to the caller; stage "ready", position "undefined" or written — discard the pawn |
| ImpactWave busy after base preparation in `PrepareLoad` | recalculation refuses, the operation returns `true`; position "undefined" until the recalculation on idle |
| Blocking modifier collection refused | `IsBlocked` throws `InvalidOperationException` |
| A field accumulator is not empty on state taking | state taking refused |
| State taking while the preview flag is raised | refused: the copy would get wave counter numbers from the probe |
| Dead pawn or a debuff below 0 in a save | loads |
| Extra keys in the input | warning, the key is skipped |
| A save has no model for a listed extension | creation refused |
| An extension model outside the list, or its type is not found | warning, the model is skipped |
