# Combat math (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.CombatMath` (`.Bus`, `.Model`, `.Abstractions`, `.Logics`, `.Settings`)
**Assembly:** `ru.vortex.battle.examples.combatmath`
**Platform:** Unity (project layer sample)
**Status:** sample

> Built from the spec and checked by code evaluations; the calculations were checked outside Unity, the setup and settings — in the editor. Acceptance scenarios in battle have not been run yet. The public surface may change.

---

## Purpose

The math of the battle sample: how much power a pawn has with its effects, how much damage gets through, whether the target dodges, whether the hit is critical, how much healing restores. Abilities, buffs, AI and views ask for numbers here and get the same answer. The package itself writes nothing to pawns.

Features:

- **Characteristic** — a new parameter value: pure base, additions and percents of active effects
- **Damage** — with target resistances, or without a target for descriptions and ability evaluation; takes the share of the basic attack and the crit into account
- **Ready damage on a target** — the damage was calculated earlier, only the target's resistances are applied now; bleeding is calculated this way
- **Resistance** — to one type or to any damage, for display and your own logics
- **Damage share** — a part of the damage dealt
- **Healing** — a share of an amount with boosts and reductions of received healing; life steal is calculated the same way
- **Dodge and crit chances** — from the settings formulas, effects and the ability adjustment; no roll
- **Chance check** — "yes" or "no" by a battle roll; at the edges 0 and 100 — without a roll. A probe (forecast) does not roll: an event with a chance (`ChanceEvent`) is written to the frame journal instead
- **Damage types** — a list in the project settings; abilities and buffs pick a type from a dropdown (`DamageType`)
- **Replaceable rules** — the damage, dodge and crit formulas and the chance check sit in settings slots; a project can put in its own
- **Settings check** — in the editor and before the first calculation of a session

Outside the package:

- Writing the result to a pawn: health, a new characteristic value — ability and buff logics
- Whether the target is alive or has dodged, the "chance → check → damage" order — the ability logic
- Restoring health and mana, revival — their own logics; only the healing number is here
- The resource limit (`hp` not above `hp.max`) — the Logic base validator
- Displaying numbers — views

---

## Dependencies

- `ru.vortex.battle.examples.battle` — settings extension slot (`BattleConfigExtension`), battle rolls (`BattleBus.Roll`)
- `ru.vortex.battle.examples.pawn` — `ExamplePawn`, moment values
- `ru.vortex.battle.examples.vocabulary` — parameter keys `ExampleParameterKeys`, the `ExampleJournalTags.ChanceEvent` tag
- `ru.vortex.battle.impactrules` — parameters, modifier collection, frame journal, fixed point
- `ru.vortex.core.impactwave` — in-frame field value, the probe flag
- `ru.vortex.unity.datatests.selfcheck` — self-check (editor only)

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines.

**Required setup:** in the battle settings asset `BattleSystemBattleSettings`, add the combat math element (`CombatMathSettings`) to the **Extensions** list. A new element works right away: the `kinetic` damage type, a 150% crit multiplier and four bundled rules. Without it the battle starts, but the first calculation throws — the **Battle** data check ([DataTests](../DataTests/README.en.md)) reports this in advance.

---

## Usage

The access point is `CombatMathBus`.

Units: `long` — fixed point ×100 (25 units = 2500), `int` — whole percents and percentage points (20% = 20). A modifier value is ×100, percents included (20% = 2000).

An ability hit — in a frame logic, `metadata` is the metadata of that frame:

```csharp
var dodge = CombatMathBus.GetDodgeChance(target, adjustment: 0);
if (CombatMathBus.RollChance(metadata, target, "dodge", dodge))
    return;                                            // the target dodged

var crit = CombatMathBus.GetCritChance(self, adjustment: 0);
var damage = CombatMathBus.GetDamage(
    attacker: self,
    target: target,
    powerKey: ExampleParameterKeys.Attack,
    multiplierPercent: 150,                            // ×1.5
    sharePercent: 100,                                 // the whole basic attack
    isCritical: CombatMathBus.RollChance(metadata, target, "crit", crit),
    type: damageType);
// write the damage to the target's health — by the base means, in your own logic
```

The attacker and the target have the same type, and so do the multiplier and the share: the compiler will not notice a swap, named arguments are safer.

Healing, life steal and an ability description:

```csharp
var heal = CombatMathBus.GetHealing(ally, maxHealth, sharePercent: 40);       // 40% of maximum health
var vampirism = CombatMathBus.GetHealing(self, takenHealth, sharePercent: 20); // 20% of the health taken; the attacker is healed
var shown = CombatMathBus.GetDamage(self, ExampleParameterKeys.Ability,
    multiplierPercent: 200, sharePercent: 100, isCritical: false, damageType) / 100;   // no target
```

Applying a buff with a chance has its own branch in a probe: a probe does not apply buffs even at 100%.

```csharp
if (ImpactWaveBus.IsPreview)
    CombatMathBus.WriteChanceEvent(metadata, target, "buff", chance, buffId);
else if (CombatMathBus.RollChance(metadata, target, "buff", chance))
    ApplyBuff(target);
```

Recalculating a characteristic after effects change — in the next root, once the apply, remove, disable or enable root has finished:

```csharp
foreach (var key in CombatMathBus.GetCharacteristicKeys(pawn))
{
    var value = CombatMathBus.GetCharacteristic(pawn, key);
    // write the new parameter value — in a frame of your own root
}
```

In battle the [Buff logics](../BuffLogics/README.en.md) package already does this: there is no need to recalculate a second time.

Damage calculated in advance — bleeding, for example: the attacker's power is taken when the effect is applied, the target's resistances — when it triggers:

```csharp
// on apply: damage without a target and the type number — the effect stores them
var damage = CombatMathBus.GetDamage(self, ExampleParameterKeys.Attack,
    multiplierPercent: 100, sharePercent: 50, isCritical: false, damageType);
var number = CombatMathBus.GetDamageTypeNumber(damageType);

// on trigger
var taken = CombatMathBus.GetResistedDamage(target, damage, CombatMathBus.GetDamageType(number));
```

A "damage boost" effect — a trait modifier logic with a damage type field:

```csharp
[Serializable, Preserve]
public sealed class DamageBoost : TraitModifierLogic
{
    [SerializeField] private DamageType damageType = new();   // "Undefined" — damage of any type
    [SerializeField] private int percent = 2000;              // 20%

    public override Type SourceType => null;
    public override Type TargetType => null;
    public override string Description => "Damage boost";

    protected override void AddModifiers(string parameterKey, TraitInstance trait, List<Modifier> buffer)
    {
        if (parameterKey == DamageModifierKeys.Boost(damageType))
            buffer.Add(new Modifier(ModifierType.Multiplicative, percent, parameterKey, trait));
    }

#if UNITY_EDITOR
    protected override void SelfCheckParameters(List<SelfCheckIssue> issues) =>
        issues.AddNested(nameof(damageType), damageType);     // required, see "Damage type"
#endif
}
```

A custom damage formula — the class appears in the slot dropdown:

```csharp
[Serializable, Preserve]
public sealed class FlatDamage : DamageFormula
{
    public override string Description => "Damage = power × multiplier × share × crit, no boosts or resistances";

    protected override long Calculate(in DamageInput input) =>
        (long)Math.Floor((decimal)input.Power * input.MultiplierPercent * input.SharePercent *
                         input.CritMultiplierPercent / 100_000_000m);   // power ×100 and three percents

    protected override long CalculateResisted(in ResistedDamageInput input) =>
        input.Damage / 100;                                             // ready damage ×100 — unchanged
}
```

---

## Architecture

```
CombatMathBus                          — access point: operations only, no data, events or state
Model
  DamageType                           — damage type: a key from the settings list; "Undefined" is an empty key
  DamageInput                          — numbers of one damage calculation for the formula
  ResistedDamageInput                  — ready damage and the target's resistances for the formula
  ChanceEvent                          — an event with a chance in a probe journal: target, indicator, chance, buff, amount
  DamageModifierKeys, ChanceModifierKeys, HealingModifierKeys — modifier keys
Abstractions
  CombatRule                           — rule base: description, list of parameter violations
  DamageFormula, DodgeChanceFormula, CritChanceFormula, ChanceCheck — replaceable rules
Logics                                 — bundled rules: DefaultDamageFormula, DefaultDodgeChanceFormula,
                                         DefaultCritChanceFormula, DefaultChanceCheck
Settings (internal)                    — the combat math element: damage types, crit multiplier and four slots
Controllers (internal)                 — calculations, modifier collection, settings check
```

Rules only calculate: the operation collects numbers from pawns and passes them as a ready input; the roll comes into the chance check as an argument. Only `RollChance` rolls, and only in battle; `RollChance` and `WriteChanceEvent` write to the frame journal, and only in a probe. Both a hit and a forecast use the other operations.

---

## Contract

### Operations

| Operation | Calculates | Answer |
|---|---|---|
| `GetCharacteristic(pawn, parameterKey)` | floor((pure base + additions) × (1 + sum of percents)) | ×100, not below 0 |
| `GetDamage(attacker, target, powerKey, multiplierPercent, sharePercent, isCritical, type)` | damage formula | ×100, whole units, not below 0 |
| `GetDamage(attacker, powerKey, multiplierPercent, sharePercent, isCritical, type)` | the same, resistances are 0 | the same |
| `GetResistedDamage(target, damage, type)` | damage formula: ready damage after the target's resistances | ×100, whole units, not below 0 |
| `GetCharacteristicKeys(pawn)` | which pawn parameters have a characteristic | keys in the order of the parameter map |
| `HasDamageType(type)` | whether the type is in the settings list | `bool`; "Undefined" — `false` |
| `GetDamageTypeNumber(type)` | the place of the type in the settings list | a number from 1, not ×100; a type that is "Undefined" or not in the list — exception |
| `GetDamageType(number)` | the type by its number | `DamageType`; no such number in the list — exception |
| `GetResistance(pawn, type)` | sum of resistances of one key; "Undefined" — resistance to any damage | whole percents, below 0 — vulnerability |
| `GetDamageShare(damage, sharePercent)` | floor(damage × share) | ×100, whole units: 20% of 9 is 1 |
| `GetHealing(recipient, amount, sharePercent)` | floor(amount × share × (1 + change of received healing)) | ×100, whole units, not below 0 |
| `GetDodgeChance(target, adjustment)` | dodge chance formula | whole percents, may be below 0 and above 100 |
| `GetCritChance(attacker, adjustment)` | crit chance formula | the same |
| `RollChance(metadata, target, indicator, chance, amount)` | ≤ 0 — "no", ≥ 100 — "yes", both without a roll or a record; otherwise exactly one roll in battle, "no" and an event record in a probe | `bool` |
| `WriteChanceEvent(metadata, target, indicator, chance, buffId, amount)` | a probe event record without a check; chance ≤ 0 — no record | — ; outside a probe — exception |

- `indicator` is the calling logic's own event key; `amount` is the value if the event happens, optional.
- The caller decides on the crit in `GetDamage`: `GetCritChance` gives the chance, `RollChance` rolls. The crit multiplier is the base one from the settings plus the attacker's additions, not below 100%.
- For life steal use only `GetHealing` from the health taken: with `GetDamageShare` rounding down happens twice. Revival and mana do not go through `GetHealing`.
- Rounding is always down. A characteristic — to whole units for a whole-unit parameter (all of them are in the sample map), otherwise to 0.01.
- `GetResistedDamage` does not add the attacker's boosts: the first calculation already took them. Rounding down happens twice, there and here, so the answer may be lower than the same direct hit.
- The damage type number is for fields that can store only a number. It relies on the order of the settings list: after rows are reordered, a stored number points to another type.
- `GetCharacteristic` — for the parameters from `GetCharacteristicKeys`: `hp.max`, `mana.max`, `attack`, `ability`, `luck`, `speed`. A resource or the turn countdown — exception. It calculates a new value, it does not read the current one; the moment value is not included.
- Damage and chances take power and luck from the pawn and do not recalculate them: whoever changed the set of effects writes the `GetCharacteristic` result to the pawn. If it is not written, the calculation silently uses the old value.
- Damage power and luck are taken as the game value of the parameter plus the moment value (`GetMoment`): do not add it a second time. `powerKey` is any parameter with a moment value, usually `attack` or `ability`.
- Values are read with the current frame accumulator: inside a wave calculation the answer includes what this frame has already written.
- Modifiers come from active carriers only. Inside an apply or remove root the answer still uses the previous composition, without an error.
- The pawn must be prepared: before preparation its values are 0, and damage comes out as zero without an error.

### Bundled rules

| Rule | Calculation | Parameter |
|---|---|---|
| `DefaultDamageFormula` | floor(coefficient × power × multiplier × share × crit multiplier × (1 + type boost) × (1 + any boost) × (1 − type resistance) × (1 − any resistance)); each bracket is not below 0. Ready damage: floor(damage × the same two resistance brackets) | `coefficient` = 100 (×100, that is 1: without multipliers damage equals power), above 0 |
| `DefaultDodgeChanceFormula` | floor(luck × 0.5) + additions + adjustment | `coefficient` = 50 (×100), not below 0 |
| `DefaultCritChanceFormula` | standard chance + additions + adjustment; luck is not used | `standardChance` = 5 (whole percents), from 0 to 100 |
| `DefaultChanceCheck` | one 100-sided die: "yes" if the result is not above the chance | — |

Damage example: power 25, multiplier 1.5, share 100%, no crit, type boost 20%, any-damage resistance 10%, coefficient 1 — 25 × 1.5 × 1.2 × 0.9 = 40.5, the answer is 40 units (4000). With a ×1.5 crit — 60.75, the answer is 60.
Dodge example: luck 25, addition +5, adjustment −10 — 12 + 5 − 10 = 7%.

### Modifier keys

| What it changes | Key | Modifier kind |
|---|---|---|
| a characteristic | the parameter's own key | addition ×100 or percent ×100 |
| attacker damage | `DamageModifierKeys.Boost(type)` | percent only |
| damage to the target | `DamageModifierKeys.Resist(type)` | percent only; below 0 — vulnerability |
| target dodge chance | `ChanceModifierKeys.Dodge` | addition only, percentage points ×100 |
| attacker crit chance | `ChanceModifierKeys.Crit` | addition only, percentage points ×100 |
| attacker crit multiplier | `DamageModifierKeys.CritMultiplier` | addition only, percentage points ×100 |
| received healing | `HealingModifierKeys.Received` | percent only; −100% and below — healing is 0 |

Contributions of one key add up, contributions of different damage keys multiply. A wrong kind — exception. Percents and points of these keys, except characteristics, are whole: a value not divisible by 100 is an exception. Damage keys are built by `DamageModifierKeys`: do not concatenate strings.

### Damage type

- `DamageType` is a field of an ability or a buff. Declare it with the initial value `new()`: `null` is not "Undefined".
- "Undefined" on a boost or resistance means damage of any type; on an ability its logic defines the meaning. `GetDamage`, `GetResistedDamage` and `GetDamageTypeNumber` accept a defined type only.
- The key is stored in the field data. After a type is renamed in the settings, it has to be picked again.
- **The field owner must connect the type self-check to its own** (`AddNested`). Otherwise a lost type is visible only in the inspector, and in the game boosts and resistances with it silently do nothing.

### A custom rule

An heir of `DamageFormula`, `DodgeChanceFormula`, `CritChanceFormula` or `ChanceCheck`:

- its own `[Serializable]`, a parameterless constructor, `[Preserve]` for IL2CPP;
- no mutable state: one instance serves all battles;
- **does not call `CombatMathBus`** — neither from the calculation nor from the violation list: the operation would call the rule again. Re-entering the same rule throws; inside a wave computation that sends the battle to "faulted";
- calculates in integers and `decimal`, no `float` or `double`; `long` arithmetic — in `checked`;
- lists fields with constraints in `Violations()`;
- `DamageFormula` answers two questions: `Calculate` — damage from power, `CalculateResisted` — ready damage after resistances. Treat resistances the same way in both;
- a `DamageFormula` answer in both cases is damage in whole units, from 0 to `long.MaxValue / 100`;
- a `ChanceCheck` calls the roll exactly once;
- moving or renaming the class — only with `[MovedFrom]`, otherwise the slot in the asset becomes empty.

### Settings

| Field | Rule | Default |
|---|---|---|
| `damageTypes` | a non-empty list without empty strings or duplicates; case-sensitive | `kinetic` |
| `damageFormula` | required | `DefaultDamageFormula` |
| `dodgeChanceFormula` | required | `DefaultDodgeChanceFormula` |
| `critChanceFormula` | required | `DefaultCritChanceFormula` |
| `critMultiplierPercent` | whole percents, not below 100 | 150 |
| `chanceCheck` | required | `DefaultChanceCheck` |

### Failures

A failure is an exception, not an answer: an empty argument, an unsuitable input, a broken modifier collection, a rule failure, an overflow, invalid settings. The message names the operation and, where they exist, the pawn and the key; an exception of a modifier source or a rule is kept in `InnerException`. From a wave calculation the exception takes the battle to "Faulted".

Settings are checked before the first calculation of a session. On a violation every operation fails except `GetResistance`, `GetCharacteristicKeys` and `WriteChanceEvent`, which do not need the settings; the message lists all violations at once.

### Checks

| Where | What is checked | Finding |
|---|---|---|
| battle settings asset self-check | type list, slots, rule classes and parameters | error |
| Data Tests **Battle** ([DataTests](../DataTests/README.en.md)) | the combat math element is in the battle settings; every damage type in trait presets is in the list | no asset, element or type — error |
| `DamageType` inspector | the picked type is in the settings list | error under the field |

---

## Limitations

- The bundled formula limit is about 79 billion damage per hit before resistances; above it — exception.
- A damage forecast does not know the moment value until the ability has written it: the number in a description may be lower than the hit.
- Dodge and crit chances are not clamped to 0–100: `RollChance` handles the edges, a view clamps them for display.
- Only a frame logic calls `RollChance`, with the metadata of that frame. Views, modifier sources, launch checks and plans do not: an extra roll shifts the sequence, and the battle stops being repeatable.
- Every call rounds down: a series of weak hits and healing in shares lose the fraction each time; a hit below one unit gives 0.
- A calculation from a modifier source during collection is forbidden: both the nested and the outer one fail.
- `DefaultChanceCheck` is meant for the "sum of dice" battle roll logic: another distribution within 1–100 cannot be detected.
- A lost type in a modifier key is not checked in the game: the field owner's self-check and the **Battle** data check find it.
- Settings do not change in battle: an edit of the same element in Play Mode is not checked again.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| No combat math element in the battle settings | exception on the first calculation, chance edges included |
| Damage type "Undefined" or not in the list in `GetDamage`, `GetResistedDamage`, `GetDamageTypeNumber` | exception |
| Multiplier, damage, healing amount or share below 0 | exception |
| `RollChance` without metadata, a target or an indicator | exception, in battle too, where no event is written |
| `RollChance` in a probe with another frame's metadata | the base rejects the record — exception; in battle the mistake is not visible |
| Resistance of 100% or more | damage 0 |
| Vulnerability (resistance below 0) | damage grows |
| A characteristic reduced by more than 100% | value 0 |
| The target is the attacker itself | normal calculation |
| Target `null` in the variant with a target | exception; there is a separate variant without a target |
| A dead target | damage is calculated: the check is up to the ability logic |
| A boost modifier of the "addition" kind | exception |
| A chance check rule rolled zero or two times | exception; the second die is not rolled |
| A rule class moved without `[MovedFrom]` | the slot is empty, every operation fails |
