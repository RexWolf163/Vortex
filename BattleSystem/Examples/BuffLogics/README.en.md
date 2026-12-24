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

- **Duration** — in the owner's turns or in hits the owner takes (`BuffDuration`)
- **Repeated application** — of two buffs of one preset only one remains (`BuffRepeat`)
- **Strength from the ability** — one buff, different strength for different abilities (`AbilityStrength`)
- **Effect** — damage, a characteristic, chances and healing, flags, bleeding
- **Owner's death** — the buffs of a dead pawn go out by themselves
- **Characteristic recalculation** — after the set of traits changes, the pawn's characteristics are recalculated by themselves
- **Composition check** — the **Battle** data check shows a buff that is assembled incorrectly

Outside the package:

- When and on whom to apply a buff, with what strength and chance — the ability logic
- Damage, healing and chance formulas — [Combat math](../CombatMath/README.en.md)
- Debuff removal — the `DispelDebuffs` logic in Ability logics
- Displaying buffs — views

---

## Dependencies

- `ru.vortex.battle.examples.battle` — the current turn, battle states, a carrier on the Observer
- `ru.vortex.battle.examples.abilitylogics` — the source's basic attack (for bleeding), the `IBuffStrengthUser` marker
- `ru.vortex.battle.examples.combatmath` — damage, characteristics, modifier keys, damage types
- `ru.vortex.battle.examples.logicbase` — bases of reactions and of the newcomer check, the buff data `BuffData`
- `ru.vortex.battle.examples.pawn`, `ru.vortex.battle.examples.vocabulary` — the pawn, keys and call kinds
- `ru.vortex.battle.impactrules`, `ru.vortex.battle.traits` — traits, capsules, reactions, modifiers
- `ru.vortex.core.impactwave`, `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`, `UniTask`
- `ru.vortex.unity.datatests.selfcheck` — self-check of logics (editor only)

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines.

The package starts by itself at the start of a session: it registers the buff service in the battle. Nothing has to be called.

**Required setup:** the call kinds `example.buff.remaining`, `example.damage.periodic` and `example.characteristic.recalc` must be in the kind catalogue of the base settings. The **Battle** data check shows whether the catalogue is complete.

---

## Usage

### Assembling a buff

Create a preset: **Create → Database → Battle → Buff Trait**. The required part is the same for all buffs:

| Preset list | Logic | Kinds | Priority |
|---|---|---|---|
| Behaviour | `BuffDuration` | `base.apply`, `example.buff.remaining` | — |
| Reactions | `BuffDurationReaction` | one: `example.turn.end` (duration in turns) or `example.hit` (duration in hits) | 100 |
| Newcomer check | `BuffRepeat` | `base.apply` | 100 |
| Field declarations | `buff.remaining`, `buff.strength` | start value 0 | — |

Then add an effect — one or several:

| Logic | What it does | Strength unit | What else is needed |
|---|---|---|---|
| `DamageBuff` | dealt or received damage is higher or lower; of one type or of any | % | `AbilityStrength` |
| `CharacteristicBuff` | attack, ability power, luck, speed, maximum health or mana | units | `AbilityStrength` |
| `IndicatorBuff` | crit chance, crit multiplier, dodge | percentage points | `AbilityStrength` |
| `IndicatorBuff` | received healing | % | `AbilityStrength` |
| `MarkBuff` | a flag: the owner is blocked, shielded, a boss; or the buff itself is harmful | not needed | — |
| `Bleeding` | damage at the start of each turn of the owner | % of the source's basic attack | `BleedingReaction` and the `buff.damage-type` field |

- `AbilityStrength` goes into the behaviour with the kind `base.apply`. Do not combine it with `Bleeding`: bleeding writes the strength itself. That is why the only other effect that goes with `Bleeding` is `MarkBuff`.
- `Bleeding` answers `base.apply` and `example.damage.periodic`, `BleedingReaction` answers `example.turn.start`, priority 100.
- Effect logics other than `Bleeding` need no kinds: they answer the collection of modifiers.

### Applying a buff

From an ability — with the `ApplyBuff` logic: the buff, strength, chance. From your own code:

```csharp
var buff = Database.GetRecord<BuffDefinition>(buffId);
if (target.AttachTrait(buff, new BuffData(strength: 20, source: hero)) == null)
    return;                                            // the base refused to apply it, the reason is in the log
```

Strength is a whole number from 1, not ×100. Higher or lower is decided by the direction in the effect logic, not by the sign of the strength. A buff that does not use strength (only `MarkBuff`) accepts any value.

The removal reason is in the data of the removal root: `ExampleRemovalReasons.Expired`, `Replaced` or `OwnerDeath`. Views use it to tell an expired buff from a replaced one.

### A custom effect logic

`BuffModifierLogic` and `BuffReaction` are closed: their heirs live only in this package. A custom effect is an heir of `TraitModifierLogic`. Such a logic checks by itself that the buff is still active:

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
  BuffDuration, BuffDurationReaction         — the duration and what spends it
  BuffRepeat                                 — repeated application
  AbilityStrength                            — strength from the ability
  DamageBuff, IndicatorBuff,
  CharacteristicBuff, MarkBuff               — effect: a modifier by the buff's strength
  Bleeding, BleedingReaction                 — bleeding
  OwnerDeath*, CharacteristicRecalc*         — the buff service on the Observer (internal)
Abstractions
  BuffModifierLogic                          — base of effects: gives a modifier while the buff is active
  BuffReaction                               — base of reactions: the owner is a target of the frame and alive,
                                               the buff is active
Model
  BuffFieldKeys, Enums                       — field keys and setting enums
Controllers (internal)                       — writing the remaining value and strength, placing frames, refusing
                                               a newcomer, characteristic recalculation, composition rules
                                               (editor only)
Carriers, Bootstrap (internal)               — the service carrier and its registration at session start
```

The state of a buff is in the fields of its trait: the remaining value, the strength and the damage type number. A logic instance is shared by all pawns with this buff, so logics have no mutable fields.

---

## Contract

### Duration

- A duration in turns goes down at every end of the owner's turn, a skipped one included.
- A buff applied to the pawn whose turn it is gets 1 extra turn: the end of the current turn does not spend it.
- A duration in hits goes down when a hit of an ability or a reaction takes the owner's health. A dodge, a hit without damage and bleeding do not spend it.
- The hit the buff has affected also spends the duration. In a series, a buff for one hit affects only the first of them.
- When the remaining value reaches 0, the buff stops working at once and is removed by the next root.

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

### Owner's death

A pawn with 0 health loses all active buffs with the reason `OwnerDeath`. A buff cannot be applied to a dead pawn. The service does not touch other traits.

### Characteristic recalculation

- Runs as a separate root after any trait is applied, removed, disabled or enabled, and once on entering the "battle" state — before the first turn.
- Actions already in the queue are calculated with the old characteristics.
- When maximum health or mana goes down, the resource is cut to it. When it goes up, the resource does not change.
- A characteristic does not go below 0. Maximum health 0 means the pawn dies.

### Probe

In a probe the duration goes down and a buff goes out only inside the probe; nothing is applied or removed.

---

## Checks

| Where | What is checked |
|---|---|
| preset self-check | kinds and priorities of logics, a duration of at least 1, list values, the damage type, field declarations |
| Data Tests **Battle**, "Buff composed incorrectly" («Бафф собран неверно») | exactly one duration, one duration reaction and one `BuffRepeat`; the reaction answers the frame of its duration unit; `Bleeding` only together with its reaction; one logic writes the strength; fields start at 0 |
| Data Tests **Battle**, "Damage type missing from the settings" («Типа урона нет в настройках») | the picked type is in the combat math settings |
| Data Tests **Battle**, "Reaction answers no earlier than the hit result" («Реакция отвечает не раньше итога удара») | the warning is expected for buffs with a duration in hits: `BuffDurationReaction` only reads the hit result. Keep priority 100 and confirm the deviation |

The composition is not checked in battle: a buff assembled incorrectly either throws, and the battle goes to "Faulted", or works incorrectly.

---

## Limitations

- Every buff with a duration in turns places its own frame at the end of a turn. If there are more frames than the ImpactWave width limit, the chain is cut and the battle goes to "Faulted". With a limit of 16, a pawn can hold 16 such buffs.
- A disabled buff does not check newcomers: a second one applied meanwhile sits next to it, and both work after the first is enabled.
- If a buff with a duration in hits strikes back itself, a hit that answers its own strike does not spend the duration. Keep the duration and the strike back in different traits.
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
| Two logics of a trait answer "buff remaining" | exception, on the death of its owner too |
| Three applications of one buff in a row in the queue | compared in order, the strongest remains |
| An application is queued behind a lethal hit | refused |
| A buff was disabled when its owner died | goes out on the next frame after it is enabled |
| Loading a battle | the remaining value, strength and characteristics are the same as before |
