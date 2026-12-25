# Buff logics (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.BuffLogics` (`.Logics`, `.Model`, `.Model.Enums`, `.Abstractions`)
**Assembly:** `ru.vortex.battle.examples.bufflogics`
**Platform:** Unity (project layer sample)
**Status:** sample

> Built from the spec and checked by code evaluations; the scenarios were checked outside Unity. Acceptance scenarios in battle have not been run yet. The public surface may change.

---

## Purpose

The logics from which the buffs of the battle sample are assembled in the inspector: how long a buff lasts, what it changes and what happens when it is applied again. Buffs are applied by abilities (`ApplyBuff` from Ability logics).

Features:

- **Duration** — in the owner's turns (`TurnsDuration`), in the owner's turn starts (`TurnStartsDuration`), in times the owner takes damage (`HitsDuration`) or in triggers of one logic of the buff (`TriggersDuration`); the trigger counter can be combined with any of the first three
- **Repeated application** — of two buffs of one preset only one remains (`BuffRepeat`)
- **Strength from the ability** — one buff, different strength for different abilities (`AbilityStrength`)
- **Effect** — damage, a characteristic, chances and healing, flags, bleeding, health loss dampening
- **Condition** — the chance to trigger is a separate logic in the slot right above the effect (`Chance`); it works with health loss dampening
- **Owner's death** — the buffs of a dead pawn go out by themselves
- **Characteristic recalculation** — after the set of traits changes, the pawn's characteristics are recalculated by themselves
- **Composition check** — the **Battle** data check shows a buff that is assembled incorrectly

Outside the package:

- When and on whom to apply a buff, with what strength and chance — the ability logic
- Damage, healing and chance formulas — [Combat math](../CombatMath/README.en.md)
- Debuff removal — the `DispelDebuffs` logic in [Ability logics](../AbilityLogics/README.en.md)
- Displaying buffs — views

---

## Dependencies

- `ru.vortex.battle.examples.battle` — the current turn, battle states, a carrier on the Observer
- `ru.vortex.battle.examples.abilitylogics` — the source's basic attack (for bleeding), the `IBuffStrengthUser` marker, conditions above logics (`Chance`), the link between the counter and the logic below it (`IGoverningLogic`)
- `ru.vortex.battle.examples.combatmath` — damage, chance rolls, characteristics, modifier keys, damage types
- `ru.vortex.battle.examples.logicbase` — bases of reactions and of the newcomer check, the buff data `BuffData`
- `ru.vortex.battle.examples.pawn`, `ru.vortex.battle.examples.vocabulary` — the pawn, keys and call kinds
- `ru.vortex.battle.impactrules`, `ru.vortex.battle.traits` — traits, capsules, reactions, modifiers
- `ru.vortex.database` — the buff preset by its id
- `ru.vortex.core.impactwave`, `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`, `UniTask`
- `ru.vortex.unity.datatests.selfcheck` — self-check of logics (editor only)
- `ru.vortex.unity.editortools` — the counter title in the inspector

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines.

The package starts by itself at the start of a session: it registers the buff service in the battle. Nothing has to be called.

**Required setup:** the call kinds `example.buff.remaining`, `example.damage.periodic` and `example.characteristic.recalc` must be in the kind catalogue of the base settings. The **Battle** data check shows whether the catalogue is complete.

---

## Usage

### Assembling a buff

Create a preset: **Create → Database → Battle → Buff Trait**. The required part is the same for all buffs:

| Preset list | Logic | Kinds | Priority |
|---|---|---|---|
| Behaviour | `TurnsDuration`, `TurnStartsDuration` or `HitsDuration` | `base.apply`, `example.buff.remaining` | — |
| Reactions | `BuffDurationReaction` | with `TurnsDuration` — `example.turn.end`; with `TurnStartsDuration` — `example.turn.start`; with `HitsDuration` — both `example.hit` and `example.damage.periodic` | 100 |
| Newcomer check | `BuffRepeat` | `base.apply` | 100 |
| Field declarations | `buff.remaining`, `buff.strength` | start value 0 | — |

The duration can also be in triggers: `TriggersDuration` instead of these three or together with one of them — see [Counting triggers](#counting-triggers). Without another duration, `BuffDurationReaction` is not added.

Then add an effect to the required part — one or several:

| Logic | What it does | Strength unit | What else is needed |
|---|---|---|---|
| `DamageBuff` | dealt or received damage is higher or lower; of one type or of any | % | `AbilityStrength` |
| `CharacteristicBuff` | attack, ability power, luck, speed, maximum health or mana | units | `AbilityStrength` |
| `IndicatorBuff` | crit chance, crit multiplier, dodge | percentage points | `AbilityStrength` |
| `IndicatorBuff` | received healing | % | `AbilityStrength` |
| `MarkBuff` | a flag: the owner is blocked, shielded, a boss, does not restore mana per turn; or the buff itself is harmful | not needed | — |
| `Bleeding` | damage at the start of each turn of the owner | % of the source's basic attack | `BleedingReaction`, the `buff.damage-type` field and a duration in turns or triggers |
| `HealthLossDampening` | the owner loses less health by the given percentage | not needed: the percentage is set in the logic | `HealthLossDampeningReaction`; `Chance` is optional |

- `AbilityStrength` goes into the behaviour with the kind `base.apply`. Do not combine it with `Bleeding`: bleeding writes the strength itself. That is why the only other effects that go with `Bleeding` are `MarkBuff` and `HealthLossDampening`.
- `Bleeding` answers `base.apply` and `example.damage.periodic`, `BleedingReaction` answers `example.turn.start`, priority 100.
- `HealthLossDampeningReaction` has priority 600 and no kinds: any loss of health. Picking kinds narrows the list of causes.
- The other effect logics need no kinds: modifiers answer the collection of modifiers, the dampening percentage is read by the reaction.

### Adding a chance

`Chance` from Ability logics goes into the behaviour right above the logic it governs. In this package only `HealthLossDampening` accepts a condition, and only a chance. Without a condition the dampening always triggers.

The sample is the `FortunesSmile` buff: with a chance of 30% it dampens 80% of a health loss, the duration is 2 turns.

| Preset list | Logic | Setting |
|---|---|---|
| Behaviour | `TurnsDuration` | 2 |
| Behaviour | `Chance` | 30% |
| Behaviour | `HealthLossDampening` | 80% |
| Reactions | `HealthLossDampeningReaction` | priority 600, no kinds |
| Reactions | `BuffDurationReaction` | priority 100, `example.turn.end` |
| Newcomer check | `BuffRepeat` | priority 100, `base.apply` |

### Counting triggers

`TriggersDuration` goes into the behaviour right above the logic whose triggers it counts. Like a condition, it governs the nearest logic below: triggers of the other logics of the buff do not spend it.

| The counter stands above | A trigger is |
|---|---|
| `Bleeding` | a tick of bleeding, even if resistance has absorbed it completely |
| `HealthLossDampening` | a dampened health loss; if the chance fails, it does not count |
| `MarkBuff` with the `ActionBlocked` flag | a turn the owner has skipped |

The counter always needs:

| Preset list | What | Setting |
|---|---|---|
| Behaviour | `TriggersDuration` | `base.apply`, `example.buff.remaining` |
| Reactions | `SkippedTurnReaction` | priority 100, `example.turn.end`; required whatever logic the counter stands above |
| Field declarations | `buff.triggers` | start value 0 |

- After the last trigger the whole buff goes out, not just the logic below the counter.
- With a duration in turns or in times damage is taken, the buff goes out when the first of the two ends.
- Both the counter and `Chance` can stand above one logic, in any order.
- A buff has at most one counter.
- The slot title shows the link: `TriggersDuration 2 → Bleeding`.

An example — bleeding for 2 ticks, but no longer than 3 turns:

| Preset list | Logics in order |
|---|---|
| Behaviour | `TurnsDuration` 3, `TriggersDuration` 2, `Bleeding`, `MarkBuff` with the `Debuff` flag |
| Reactions | `BuffDurationReaction`, `SkippedTurnReaction`, `BleedingReaction` |
| Newcomer check | `BuffRepeat` |
| Field declarations | `buff.remaining`, `buff.strength`, `buff.triggers`, `buff.damage-type` |

### Applying a buff

From an ability — with the `ApplyBuff` logic: the buff, its strength and when to apply it; the chance (`Chance`) and the target's ability to dodge it (`BuffDodge`) are conditions in the slots right above. From your own code:

```csharp
var buff = Database.GetRecord<BuffDefinition>(buffId);
if (target.AttachTrait(buff, new BuffData(strength: 20, source: hero)) == null)
    return;                                            // the base refused to apply it, the reason is in the log
```

Strength is a whole number from 1, not ×100. Higher or lower is decided by the direction in the effect logic, not by the sign of the strength. A buff that does not use strength (`MarkBuff`, `HealthLossDampening`) accepts any value.

The removal reason is in the data of the removal root: `ExampleRemovalReasons.Expired`, `Replaced` or `OwnerDeath`. Views use it to tell an expired buff from a replaced one.

### A custom effect logic

`BuffDuration`, `BuffModifierLogic` and `BuffReaction` are closed: their heirs live only in this package. A custom effect is an heir of `TraitModifierLogic`. Such a logic checks by itself that the buff is still active:

```csharp
protected override void AddModifiers(string parameterKey, TraitInstance trait, List<Modifier> buffer)
{
    if (parameterKey != ChanceModifierKeys.Dodge || trait.GetValue(BuffFieldKeys.Remaining) <= 0)
        return;                                        // another key, or the buff has already gone out
    buffer.Add(new Modifier(ModifierType.Additive, trait.GetValue(BuffFieldKeys.Strength), parameterKey, trait));
}
```

Mark a logic that reads the strength from the application data itself with `IBuffStrengthUser` — then the data check finds an ability with strength 0.

---

## Architecture

```
Logics
  TurnsDuration, TurnStartsDuration,
  HitsDuration                               — the duration: in turns, in turn starts or in times damage is taken
  BuffDurationReaction                       — what spends a duration: a turn end or start, taking damage
  TriggersDuration, SkippedTurnReaction      — the duration in triggers of the logic below; the "turn skipped"
                                               trigger
  BuffRepeat                                 — repeated application
  AbilityStrength                            — strength from the ability
  DamageBuff, IndicatorBuff,
  CharacteristicBuff, MarkBuff               — effect: a modifier by the buff's strength
  Bleeding, BleedingReaction                 — bleeding
  HealthLossDampening,
  HealthLossDampeningReaction                — health loss dampening: the share and the trigger
  OwnerDeath*, CharacteristicRecalc*         — the buff service on the Observer (internal)
Abstractions
  BuffDuration                               — base of durations: the remaining value, spending it and putting
                                               the buff out
  BuffModifierLogic                          — base of modifiers: gives a modifier while the buff is active
  BuffReaction                               — base of reactions: the owner is a target of the frame, the buff
                                               is active; only health loss dampening answers a lethal frame
  ITriggeredLogic (internal)                 — a logic that has triggers for the counter
Model
  BuffFieldKeys, Enums                       — field keys and setting enums
Controllers (internal)                       — writing the remaining value and strength, placing frames, refusing
                                               a newcomer, characteristic recalculation, composition rules
                                               (editor only)
Carriers, Bootstrap (internal)               — the service carrier and its registration at session start
```

The state of a buff is in the fields of its trait: the remaining value, the remaining triggers, the strength and the damage type number. If the counter is the only duration of the buff, its value is kept in `buff.remaining`, and `buff.triggers` stays 0. A logic instance is shared by all pawns with this buff, so logics have no mutable fields.

---

## Contract

### Duration

- A duration in turns goes down at every end of the owner's turn, a skipped one included.
- A buff applied to the pawn whose turn it is gets 1 extra turn: the end of the current turn does not spend it. The same goes for a buff whose application was placed by the turn start wave.
- A duration in turn starts goes down at every start of the owner's turn, a skipped one included; there is no extra unit for the current turn. The buff goes out in the last turn start wave: the reactions of that wave still see it, but it is already gone during the owner's turn. If the buff must work for the whole turn, use `TurnsDuration`.
- A duration in times damage is taken goes down when a hit of an ability or a reaction, or bleeding from another buff, takes the owner's health. A dodge, damage reduced to 0, paying health for an ability and an execution do not spend it.
- The damage the buff has affected also spends the duration. In a series, a buff for taking damage once affects only the first hit.
- A duration in triggers goes down with every trigger of the logic below the counter. The last tick of bleeding or the last dampened loss still works in full.
- A turn counts as skipped if the owner was blocked when it started. A block applied in the middle of the owner's turn does not spend a unit for that turn. If there are several blocking buffs, the counter of each one spends a unit.
- When the remaining value of any duration reaches 0, the buff stops working at once and is removed by the next root.

### Repeated application

| A new buff of the same preset | What happens |
|---|---|
| stronger or equal | the old one goes out with the reason `Replaced`, the duration starts again |
| weaker | refused, the old one does not change |
| refused by another trait | the old one does not change |

Buffs of different presets do not affect each other, their modifiers add up.

### Bleeding

- The damage is calculated on application: a share of the source's basic attack without a crit. The source may die after that.
- The owner's resistances are applied each time it triggers.
- Bleeding cannot be dodged and has no crit. It can kill.
- Bleeding needs a duration in turns or triggers: its own damage does not spend a duration in times damage is taken, so such bleeding would never end.

### Health loss dampening

- The cause does not matter: a hit, bleeding, an execution, paying health for an ability. Cutting health to a lowered maximum is not a loss.
- The chance is checked once per frame, so every hit of a series has its own roll.
- A lethal loss is dampened too: the owner may survive.
- The loss is reduced before the hit writes its result: vampirism and the hit summary use the reduced value.
- What remains of the loss is in whole units, the fraction is dropped.
- Two different buffs with dampening trigger one after the other, each with its own roll; the second one dampens what the first has left.

### Owner's death

A pawn with 0 health loses all active buffs with the reason `OwnerDeath`. A buff cannot be applied to a dead pawn. The service does not touch other traits.

### Characteristic recalculation

- Runs as a separate root after any trait is applied, removed, disabled or enabled, and once on entering the "battle" state — before the first turn.
- Actions already in the queue are calculated with the old characteristics.
- When maximum health or mana goes down, the resource is cut to it. When it goes up, the resource does not change.
- A characteristic does not go below 0. Maximum health 0 means the pawn dies.

### Probe

In a probe the duration goes down and a buff goes out only inside the probe; nothing is applied or removed. Dampening with a chance below 100% makes no roll: the loss stays full, and the chance goes into the probe events with the key `HealthLossDampening.ChanceKey`.

---

## Checks

| Where | What is checked |
|---|---|
| preset self-check | kinds and priorities of logics, a duration of at least 1, list values, the damage type, field declarations |
| Data Tests **Battle**, "Buff composed incorrectly" («Бафф собран неверно») | there is a duration: at most one in turns, turn starts or times damage is taken, and at most one in triggers; there are exactly as many `BuffDurationReaction` as durations other than the one in triggers, and it answers all frames of its unit; one `BuffRepeat`; `Bleeding`, `HealthLossDampening` and `TriggersDuration` only together with their reactions (for the counter it is `SkippedTurnReaction`); the counter stands above a logic that has triggers; `Bleeding` not with `HitsDuration` as the only duration; a condition stands right above a logic that accepts it; one logic writes the strength; fields start at 0 |
| Data Tests **Battle**, "Damage type missing from the settings" («Типа урона нет в настройках») | the picked type is in the combat math settings |
| Data Tests **Battle**, "Reaction answers no earlier than the hit result" («Реакция отвечает не раньше итога удара») | the warning is expected for buffs with a duration in times damage is taken: `BuffDurationReaction` only reads the hit result. Keep priority 100 and confirm the deviation |

The composition is not checked in battle: a buff assembled incorrectly either throws, and the battle goes to "Faulted", or works incorrectly.

---

## Limitations

- Every buff with a duration in turns places its own frame at the end of a turn, one with a duration in turn starts — at the start. If there are more frames than the ImpactWave width limit, the chain is cut and the battle goes to "Faulted". With a limit of 16, a pawn can hold 16 such buffs.
- A disabled buff does not check newcomers: a second one applied meanwhile sits next to it, and both work after the first is enabled.
- If a buff with a duration in times damage is taken strikes back itself, a hit that answers its own strike does not spend the duration. Keep the duration and the strike back in different traits.
- If bleeding and dampening are in one buff and the counter stands above the dampening, the buff's own bleeding tick is dampened but does not spend the counter. A buff does not answer what it has caused itself.
- Ability logics that stand after an execution in the same frame treat the target as dead even if dampening has saved it: it does not get an "on hit" buff.
- An ability cannot show the dampening chance and percentage in its description: they are set in the buff and are not among the numbers for descriptions.
- Do not refuse the removal of a buff that has gone out: it no longer works, but the written characteristic stays changed until the next change of traits.
- Do not raise the preview flag on entering the "battle" state just to lower it in the very first frame: the turn queue makes its step before the recalculation, and the first countdowns use the old speed.
- The effect logics of this package do not suit an innate trait: without a remaining value they do nothing.
- Do not apply traits to the Observer in battle: the characteristic recalculation throws.
- The damage type number in the buff field is a place in the settings list: reordering the list changes the type of bleedings in a saved battle.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| Strength 0 for a buff that needs it | exception on application; in advance — an error of the ability data check |
| A buff applied without `BuffData` | exception if `AbilityStrength` or `Bleeding` reads the strength |
| The source of bleeding is not a battle pawn | exception |
| The duration in the settings is below 1 | exception on application |
| The kind of the duration reaction does not match the unit | exception on the first such frame |
| The dampening reaction stands without `HealthLossDampening`, or a condition is misplaced | exception on the first health loss |
| The counter stands above a logic without triggers, or there is no logic below it | not spent in battle; in advance — an error of the data check |
| Bleeding and a block are in one buff, the counter stands above the bleeding | a skipped turn does not spend the counter, but the last tick at the start of a turn removes the block too: the owner does not skip that turn |
| A logic that is not a duration answers "buff remaining" | exception, on the death of the owner too |
| Three applications of one buff in a row in the queue | compared in order, the strongest remains |
| An application is queued behind a lethal hit | refused |
| A buff was disabled when its owner died | goes out on the next frame after it is enabled |
| Loading a battle | the remaining value, strength and characteristics are the same as before |
