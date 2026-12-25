# Ability logics (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.AbilityLogics` (`.Logics`, `.Targets`, `.Bus`, `.Model`, `.Abstractions`, `.Inventory`)
**Assemblies:** `ru.vortex.battle.examples.abilitylogics`; `ru.vortex.battle.examples.abilitylogics.inventory` — the item price
**Platform:** Unity (project layer sample)
**Status:** sample

> Built from the spec and checked by code evaluations; the scenarios were checked outside Unity. Acceptance scenarios in battle have not been run yet. The public surface may change.

---

## Purpose

The logics from which the abilities of the battle sample are assembled in the inspector: what an ability costs, whom and how it strikes, whom it heals and which buffs it applies. The package also calculates in advance what a pawn can use on its turn, and shows how a use would end.

Features:

- **Price** — mana, charges, a share of health, an item from the inventory; traits of pawns can change the price or forbid the use
- **Targets** — nine kinds: picked by the player, defined by the position in battle, or random
- **Hit** — from a characteristic, a share of the basic attack or a share of ability power, in a series of up to 60 hits; bonuses to damage and crit chance
- **After a hit** — execution, vampirism
- **Support** — healing, mana, revival, debuff removal, mana for a kill
- **Buffs** — applied at the end of the use or after every landed hit
- **Conditions** — a chance, a health threshold of the target and dodging a buff: separate logics in the slots right above the one they govern
- **Forecast** — whether the ability can be used, on whom, with what chances and at what price; recalculated by itself
- **Trial** — how a use on the picked targets would end, without changing the battle
- **Numbers for descriptions** — damage, chances, buff strength and duration, price
- **Mana per turn** — an innate trait that restores mana at the start of a turn
- **Composition check** — the battle does not accept an ability that is assembled incorrectly, and the **Battle** data check shows it in advance

Outside the package:

- Damage, healing and chance formulas — [Combat math](../CombatMath/README.en.md)
- What a buff does and when it ends — [Buff logics](../BuffLogics/README.en.md)
- When to use which ability — the player through the UI, or AI
- Displaying numbers, targets and animations — views

---

## Dependencies

- `ru.vortex.battle.examples.battle` — the battle index, the current turn, the preview flag, a carrier on the Observer
- `ru.vortex.battle.examples.combatmath` — damage, healing, chance rolls, damage types
- `ru.vortex.battle.examples.logicbase` — the reaction base, `BuffData`, `PriceInfluence`
- `ru.vortex.battle.examples.pawn`, `ru.vortex.battle.examples.vocabulary` — the pawn, parameter keys, call kinds, journal tags
- `ru.vortex.battle.impactrules`, `ru.vortex.battle.traits` — traits, capsules, reactions, launching abilities
- `ru.vortex.database`, `ru.vortex.unity.database` — buffs by id and picking them in the inspector
- `ru.vortex.core.impactwave`, `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`, `UniTask`
- `ru.vortex.unity.datatests.selfcheck`, `ru.vortex.unity.editortools` — self-check and inspector titles

The item price (`ItemPrice`) has its own assembly: only it needs `ru.vortex.sdk.inventorysystem`, `ru.vortex.sdk.itemssystem` and `ru.vortex.sdk.shopsystem`.

The assemblies compile only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines; the item price also needs `USING_VORTEX_ITEMS` and `USING_VORTEX_SHOP`.

The package starts by itself at the start of a session: it registers a carrier on the Observer and subscribes to turns and launches. Nothing has to be called.

**Required setup:**

- the "action counters" (`TurnActionCounters`) in the list of pawn extensions in `BattleSystemBattleSettings`;
- for the item price: the local battle inventory (`BattleInventory`) in the list of battle extensions in the same asset. Without it a price request throws;
- in the base catalogue — the call kinds `example.hit`, `example.hit.after`, `example.ability.forecast`, `example.ability.payment`, `example.ability.support`, `example.ability.finish`, `example.ability.recharge`, `example.mana.regen` and the journal tags from `ExampleJournalTags`. The **Battle** data check shows whether the catalogue is complete.

---

## Usage

### Assembling an ability

Create a preset: **Create → Database → Battle → Ability Trait**. The required part:

| Place in the preset | What to add | Frame kind | Priority |
|---|---|---|---|
| Reactions | `AvailabilityResult` | `example.ability.forecast` | 400 |
| Reactions, if there is a hit | `HitResult` | `example.hit` | 200 |
| Reactions, if there is a charge price | `ChargeRecovery` | `example.turn.start` | 100 |
| Reactions, if there is a random target kind | `RandomTargetsChoice` | `example.ability.forecast` | 200 |
| Launch check | `AbilityLaunchCheck` | — | — |
| Launch plan | `AbilityLaunchPlan` | — | — |

The plan sets the number of hits, from 1 to 60. The rest is behaviour logics. The call kinds a logic answers are picked in its slot; the self-check says what is missing or extra.

**Price** — the kinds `example.ability.forecast` and `example.ability.payment`:

| Logic | What is paid | What else is needed |
|---|---|---|
| `ManaPrice` | mana, a fixed amount; all mana may be spent | — |
| `ChargePrice` | one charge; the setting is the number of uses per turn | the kind `example.ability.recharge`, the field `ability.charge`, the reaction `ChargeRecovery` |
| `HealthPrice` | health, a fixed amount; the last unit cannot be spent | — |
| `HealthSharePrice` | a share of current health, rounded down; the last unit cannot be spent | — |
| `ItemPrice` | an item from the player's inventory: pick the item and the amount | the battle extension `BattleInventory` |

Different prices in one ability are all paid, but there is at most one logic per resource. So `HealthPrice` and `HealthSharePrice` are not used together. Two different items are two resources.

**Hit** — the kinds `example.ability.forecast` and `example.hit`:

| Logic | Damage |
|---|---|
| `BasicAttackHit` | a characteristic × a multiplier, of the picked damage type. In the pawn's first ability this is its basic attack |
| `AttackShareHit` | a share of the pawn's basic attack, of the same damage type; not used in the first ability |
| `AbilityPowerHit` | a share of ability power (`ability`), of the picked damage type; does not depend on the basic attack; not used in the first ability |

For a hit, pick the target kind, whether it can be dodged, and an adjustment to the dodge chance. Damage types come from the list in the combat math settings.

**Hit bonuses** — no kinds, the place in the list does not matter:

| Logic | What it adds | To which hits |
|---|---|---|
| `WoundedBonus` | to the damage share if the target's health is below a threshold; the threshold is `HealthThreshold` right above it, required | of its target kind |
| `ProtectedBonus` | to the damage share if the target has a shield or positive resistance | of its target kind |
| `CritChanceBonus` | to the crit chance | all |

**Other logics:**

| Logic | When | What it does | Kinds |
|---|---|---|---|
| `ExecuteTarget` | after a hit | kills a living target whose health is strictly below a threshold; does not work on a boss. `HealthThreshold` right above it is required, `Chance` is optional | `example.hit.after` |
| `Vampirism` | after a hit | heals the hero by a share of the health taken | `example.hit.after` |
| `HealTarget` | support | heals a living target by a share of its maximum | `example.ability.support` |
| `RestoreMana` | support | restores a share of maximum mana to a living target | `example.ability.support` |
| `ReviveTarget` | support | revives a dead target with a share of health; `Chance` right above it is optional | `example.ability.support`, `example.ability.forecast` |
| `DispelDebuffs` | support | removes the given number of random debuffs | `example.ability.support`, `example.ability.forecast` |
| `ManaOnKill` | support | gives the hero a share of maximum mana once if the hits have killed anyone | `example.ability.support` |
| `CritDiscount` | finish | every crit makes the next use cheaper by the given mana; needs the field `ability.discount` | `example.ability.forecast`, `example.ability.payment`, `example.ability.finish` |
| `ApplyBuff` | finish or after a hit | applies a buff — see below | `example.ability.forecast` and the kind of its mode |

Logics of one step work in the order of slots. Revival usually stands below healing and mana: then the revived pawn keeps exactly the given share of health. If it stands above, the pawn gets the healing and mana too.

### Picking targets

| Target kind | Who | Picked by |
|---|---|---|
| `EnemyTarget` | one living enemy | the player |
| `AllyTarget` | one living ally, except the hero | the player |
| `AllyOrSelfTarget` | one living ally or the hero | the player |
| `FallenAllyTarget` | one dead ally | the player |
| `SelfTarget` | the hero | — |
| `AllAlliesTarget` | all living allies, the hero included | — |
| `AllEnemiesTarget` | all living enemies | — |
| `AdjacentEnemiesTarget` | living neighbours of the picked enemy; only together with `EnemyTarget` | — |
| `RandomEnemiesTarget` | up to N different living enemies, except the picked one | chance |

- Every logic of an ability has its own target kind. Equal kinds in one ability must have equal settings.
- The player picks at most one pawn per side. The kinds of one side merge into one choice, and each logic works only if the picked pawn suits it. For example, `HealTarget` with `AllyOrSelfTarget` and `ReviveTarget` with `FallenAllyTarget` are one choice of an ally: a living one is healed, a dead one is revived.
- The kinds of two hits must not overlap: only one hit logic of an ability can strike a given pawn.

### Applying a buff

`ApplyBuff`: on whom, which buff, with what strength and when.

| Mode | When | Kind |
|---|---|---|
| `Finish` | at the finish, on every living target | `example.ability.finish` |
| `FinishIfHit` | at the finish, once per target that at least one hit has landed on | `example.ability.finish` |
| `EachHit` | after every landed hit | `example.hit.after` |

Strength is a whole number from 1, not ×100: per cent or units, the buff decides. 0 is allowed only if the buff does not use strength.

Conditions go into the slots right above `ApplyBuff`, in any order:

- `Chance` — the chance to apply. Without it the buff is always applied.
- `BuffDodge` — the target can dodge the buff. The chance is the same as for dodging a hit, plus the adjustment from this condition. Without it buffs are not dodged.

The dodge is checked first, then the chance — anew for every application. Dodging a buff is not linked to dodging a hit: in the `Finish` mode a target that has dodged the hit can still get the buff.

### Adding a condition

A condition is a logic with one number that governs the nearest logic below:

| Condition | Number | Goes above |
|---|---|---|
| `Chance` | the chance, 1–100% | `ApplyBuff`, `ExecuteTarget`, `ReviveTarget`; in buffs — `HealthLossDampening` |
| `HealthThreshold` | the target's health is strictly below this share of the maximum, 1–100% | `ExecuteTarget`, `WoundedBonus` — required |
| `BuffDodge` | an adjustment to the dodge chance, percentage points | `ApplyBuff` |

Several conditions in a row govern the same logic; a condition kind is not repeated above it. Two logics cannot share one chance: each has its own condition and its own roll.

An example — the `IronPunisher` ability: a hit of 140% of the basic attack; an enemy with health below 25% is executed with a chance of 30%.

| Preset list | Logics in order |
|---|---|
| Behaviour | `ManaPrice` 12, `AttackShareHit` 140%, `HealthThreshold` 25%, `Chance` 30%, `ExecuteTarget` |
| Reactions | `AvailabilityResult` 400, `HitResult` 200 |
| Check and plan | `AbilityLaunchCheck`, `AbilityLaunchPlan` for 1 hit |

### Basic attack

A pawn's basic attack is its first ability, and it must have exactly one `BasicAttackHit`: `AttackShareHit` and bleeding calculate their damage from it. Read its parameters with `PawnBasicAttack.GetMeasure(pawn)`.

### Restoring mana per turn

An innate trait: `ManaRegen` in the behaviour (the kind `example.mana.regen`), `ManaRegenReaction` in the reactions (the kind `example.turn.start`, priority 100). At the start of a turn a living owner gets its mana characteristic minus a penalty: a fixed one and one for every attack and every skill of the previous turn. While the owner has the `mana.regen.blocked` flag, mana is not restored — such a flag comes, for example, from a buff with `MarkBuff`.

### Reading the forecast and using an ability

```csharp
private void OnEnable() => AbilityLogicsBus.OnForecastsUpdated += Show;      // the pawn's forecasts are ready
private void OnDisable() => AbilityLogicsBus.OnForecastsUpdated -= Show;

private void Show(ExamplePawn pawn)
{
    foreach (var forecast in AbilityLogicsBus.GetForecasts(pawn))
    {
        var isAllowed = forecast.Answer.IsAllowed;            // refused — the reason is in Answer.ReasonKey
        var price = forecast.Answer.Lines;                    // the price with trait influences, by resource
        var choices = forecast.SelectableTargets;             // one choice per side; an empty list — no target to pick
    }
}

private void Use(AbilityForecast forecast, IReadOnlyList<ExamplePawn> targets)
{
    if (!forecast.IsActual || !forecast.Answer.IsAllowed || BattleBus.CurrentTurn.IsEnding)
        return;
    var launch = forecast.Ability.LaunchAbility(targets, targets);
    if (launch.Outcome is LaunchOutcome.Rejected or LaunchOutcome.Aborted)
        Debug.LogError($"The launch has failed: {launch.ReasonKey}");        // no recalculation follows it
}
```

One subscriber launches for a pawn, the others only read. The caller guards against a second launch while the first is running.

The list of abilities without forecasts is `AbilityLogicsBus.GetAbilities(pawn)`: in trait order, the first one is the basic attack. It suits a view that does not need a forecast yet.

### Finding out how a use would end

```csharp
BattleBus.SetPreview(true);
AbilityLogicsBus.RunTrial(forecast.Ability, targets, trial =>
{
    if (trial == null)
        return;                                               // cancelled: the flag was lowered earlier
    foreach (var outcome in trial.Pawns)
        ShowChange(outcome.Pawn, outcome.HealthChange, outcome.ManaChange, outcome.IsKilled);   // ×100
    foreach (var chance in trial.Events)
        ShowChance(chance.Target, chance.Indicator, chance.Chance);          // crit, dodge, buff and other chances
});
```

Whoever raised the preview flag lowers it — `BattleBus.SetPreview(false)`. While it is raised, the pawns' parameters show the result of the trial.

### Showing numbers in a description

`AbilityLogicsBus.GetValues(ability)` returns numbers ×100 in the order of logics, the price comes last. Each number has the type of the logic that named it and, if it comes from a buff, the buff effect (`BuffEffect`). Damage is without a crit and without the target's resistances.

The number of a logic that governs another one — a condition or a buff's trigger counter — comes under the effect of the logic it stands above.

Which numbers a buff will give can be found out without a pawn: `AbilityLogicsBus.GetBuffValueSources(behaviour)` names the buff's logics that have a number and the effect it will come under. The numbers themselves are not there: they depend on the pawn and the strength.

### Changing the price or forbidding the use

A trait of any pawn answers `example.ability.forecast` with a reaction of priority strictly above 400 and writes to the frame journal:

- a price influence — the tag `ability.price.shift`, the content `PriceInfluence(resource, percent, units)`. The resource key is in the price logic (`AbilityPrice.Resource`);
- a ban — the tag `ability.forbidden`, the content is a string with the reason key. It comes in `Answer.ReasonKey`.

### A custom hit bonus

```csharp
[Serializable, Preserve]
public sealed class HealthyBonus : HitContributionLogic
{
    [SerializeField] private int bonusPercent = 20;

    public override string Description => $"A target with full health: {bonusPercent:+0;-0;0}% to the damage share.";
    protected override string Tag => ExampleJournalTags.HitPower;            // or HitCritShift for the crit chance

    protected override int GetValue(ExamplePawn attacker, ExamplePawn target, DamageType damageType) =>
        target.GetParameter(ExampleParameterKeys.Hp).ValueInFrame() >=
        target.GetParameter(ExampleParameterKeys.HpMax).ValueInFrame()
            ? bonusPercent
            : 0;                                              // read only: no rolls and no writes
}
```

A custom hit (`AbilityHit`) and a custom target kind (`TargetKind`, `RandomTargetKind`) are added from another package in the same way. The heirs of `AbilityPrice`, `SupportLogic` and `LogicCondition` live only in this package.

---

## Architecture

```
AbilityLogicsBus                             — access point: forecasts, trials, numbers, conditions of buff logics
Logics
  *Price                                     — price: how much it costs and how to pay
  BasicAttackHit, AttackShareHit,
  AbilityPowerHit                            — hit
  *Bonus                                     — hit bonuses
  ExecuteTarget, Vampirism                   — after a hit
  HealTarget, RestoreMana, ReviveTarget,
  DispelDebuffs, ManaOnKill                  — support
  ApplyBuff, CritDiscount                    — buffs and the discount for the next use
  Chance, HealthThreshold, BuffDodge         — conditions
  AvailabilityResult, HitResult,
  ChargeRecovery, RandomTargetsChoice        — reactions that carry the use
  AbilityLaunchCheck, AbilityLaunchPlan      — the launch check and the order of steps
  ManaRegen, ManaRegenReaction               — mana per turn
  ActionCount*, LaunchStepSignal             — the service on the Observer
Targets                                      — target kinds
Inventory                                    — a separate assembly
  ItemPrice                                  — the item price
  BattleInventory                            — the local battle inventory: how many items are spent
Abstractions
  AbilityPrice, HealthCost, AbilityHit,
  SupportLogic, HitContributionLogic,
  LogicCondition                             — bases of logics
  TargetKind, RandomTargetKind               — bases of target kinds
  ITargetKindUser, IConditionUser            — "has a target kind", "works under conditions"
  IGoverningLogic                            — "I belong to the nearest logic below": conditions and the buff counter
  IAbilityValueSource, IBuffValueSource,
  IBuffStrengthUser                          — numbers for descriptions; "the buff needs strength"
Model                                        — the forecast, answer, trial, step data, keys
Controllers (internal, except PawnBasicAttack) — composition, targets, price, hit, forecast, trial
Carriers, Bootstrap (internal)               — the service carrier and its registration at session start
```

A logic instance is shared by all pawns with this ability, so logics have no mutable fields. Remaining charges and the accumulated discount are in the fields of the trait.

---

## Contract

### The course of a use

`forecast with payment → hit × N → support → finish`

1. **Forecast.** Price logics name the amounts, traits name influences and bans, `AvailabilityResult` gives the answer. Allowed — random targets are picked and the price is paid. Refused — the use ends without losses.
2. **Hits.** Each strikes the targets alive at that moment. A landed hit is followed by the "after hit" frame.
3. **Support**, then **finish**.

A step without logics or targets is skipped. The hero's death does not stop the use. Targets are picked once, at the beginning.

### Price

- The total: `max(0, floor(amount × (100 + Σ percent) / 100 + Σ units))`.
- The `CritDiscount` discount is spent in full, even if it exceeds the price.
- `ItemPrice` spends items in the local battle inventory (`BattleInventory`): what is available is what the player has minus what this battle has spent.
- The spent items leave the player's inventory when the finished battle is saved — both after a victory and after a defeat. A battle that is started over or abandoned spends no items.
- The enemy cannot pay with items: it will not use such an ability. A trial does not spend items.

### Hit

- The order: bonuses → dodge → crit → damage → trait reactions (priority strictly above 200) → `HitResult`. It drops the fraction and records the health taken.
- Every hit of a series and every target has its own rolls.
- The damage share with bonuses does not go below 0.
- Vampirism and mana for a kill count what the hits have taken. They do not see executions.

### Forecast

- Recalculated at the start of a "control" turn, after every launch and after any pawn is exiled. It is not calculated on request. While the preview flag is raised, the recalculation waits.
- As soon as a launch starts calculating, the pawn's forecasts are marked as outdated (`IsActual`), and `OnForecastsOutdated` comes. They can be shown but not used for decisions.
- `Numbers` has the number of hits, the chances of dodge, crit, buff and revival, the number of random targets and of removed debuffs. Dodge and crit chances may be outside 0–100. Damage, healing and death are shown by the trial.
- The buff chance already includes the target's dodge.

### Trial

- Needs the preview flag raised and an actual forecast with the answer "allowed", otherwise it throws.
- A chance below 100% is not rolled: an event with the chance comes in `Events` instead. The damage in the result is without a crit and without a dodge.
- A random kind strikes all possible targets, and `RandomShares` tells how many it will actually strike.
- A trait may forbid the use on a particular target. The forecast does not show that, the trial does — in `Answer`.
- The next trial under the same raised flag continues the previous one, and they share the result. To compare options, lower the flag between trials and raise it again. Ask for a new trial after the answer of the previous one.
- The answer comes at most once. If the battle has gone to "Faulted", there is no answer. The flag cannot be raised from the "cancelled" answer — only on the next frame.

---

## Checks

| Where | What is checked |
|---|---|
| preset self-check | kinds and priorities of logics, values within limits, target kinds, the buff and the item exist in the database |
| the battle and Data Tests **Battle**, "Ability composed incorrectly" («Способность собрана неверно») | everything from the self-check and how logics combine: one of each required reaction; the plan is `AbilityLaunchPlan`; target kinds are compatible, hits do not overlap; bonuses, after-hit logics and `FinishIfHit` have a suitable hit; conditions stand above logics that accept them; one price per resource; at most one `ManaOnKill` and one `CritDiscount`; at most one `ReviveTarget` and one `DispelDebuffs` per pawn; `EachHit` stands below an execution of the same target kind |
| Data Tests **Battle**, "Ability without a usage limit" («Способность без ограничения применений») | there is a price in mana, health, charges or items: otherwise an AI turn may never end. The health share price does not count: with low health it is zero |
| Data Tests **Battle**, "Reaction answers no earlier than the hit result" («Реакция отвечает не раньше итога удара») | a trait that changes damage answers with a priority above 200 |

---

## Limitations

- The composition rules do not forbid a free ability: limiting it with a charge is up to the game design.
- The composition rules do not check the values of a custom hit or bonus from another package: their self-check does, and in battle the hit throws, possibly after the payment.
- A custom launch check judges each pawn separately. A combination of targets is forbidden by a trait — with a ban in the forecast frame.
- During a battle nothing else should spend the items that abilities are paid with. If they disappear between the answer "allowed" and the payment, the battle goes to "Faulted". If by the end of the battle there are fewer items than were spent, that item is not taken at all, error in the log.
- Do not remove the basic attack from a pawn: the next ability with such a hit silently becomes the basic attack.
- A subscriber of `OnForecastsOutdated` only reads: the event comes from inside a calculation.
- A `MonoBehaviour` subscriber unsubscribes itself: a static event keeps it alive.
- Do not rename the fields of logics: preset data depends on them. Move or rename a class only with `[MovedFrom]`.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| The hero is dead or blocked, there is no one to pick, not enough of a resource | refused with a reason from `AbilityRefusalReasons` |
| The share of health is less than one unit | the price is 0 |
| A target dies in the middle of a series | the next hits strike the remaining living ones |
| No living targets are left | the hits end, support and finish are carried out |
| There is no neighbour next to the picked enemy, or it is dead | no neighbours are sought beyond it |
| There are fewer living enemies than `RandomEnemiesTarget` asks for | all are taken, without a roll |
| There are fewer debuffs than `DispelDebuffs` asks for | all are removed |
| A target dies before a buff is applied | the buff is not applied |
| An execution has worked, an `EachHit` buff stands below | the target does not get the buff |
| A pawn has no abilities | the forecast event comes, the list is empty |
| A forecast subscriber throws | logged, the other subscribers are called, the battle goes to "Faulted" |
| Wrong targets are passed | exception on the first step |
| Loading in the middle of a turn | forecasts are calculated anew; charges, the discount and action counters are the same as before |
