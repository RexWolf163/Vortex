# Logic base (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.LogicBase` (`.Logics`, `.Model`, `.Settings`; editor — `.Editor.DataTests`)
**Assembly:** `ru.vortex.battle.examples.logicbase` + editor `ru.vortex.battle.examples.logicbase.editor`
**Platform:** Unity (project layer sample)
**Status:** sample

> Built from the spec and checked by code evaluations. Acceptance scenarios have not been run in Unity yet. The public surface may change.

---

## Purpose

The base for trait logics of the battle sample: common rules for when trait reactions run, and the frame result by resource limit. Ability and buff packages write heirs and describe only the meaning of a reaction.

Features:

- **Game reaction** (`GameReaction`) — a trait reaction template: pawn preparation frames (`base.init`) and birth phase frames never reach the heir
- **Stacking strategy** (`StackingStrategy`) — a buff newcomer-check template: decides the fate of a new trait on its own pawn, birth included
- **Frame result validator** (`ResourceLimitValidator`) — in the base validator slot: trims pawn resources (`hp`, `mana` and any other resource of the map) down to their limiter value
- **Strict flag** — a broken limit contract is a loud failure in tests and an error in the log in a build; the build variant is set by AssetSwap
- **Shared data** — `BuffData` (strength and source pawn of an applied buff) and `PriceInfluence` (a trait's influence on an ability price): exchanged by packages that do not know each other
- **Self-checks** — a family reaction priority is at least 1
- **Data checks** (Data Tests) — logics stay in their trait preset lists; the Logic base validator is in the base slot

Outside the package:

- Concrete reactions and strategies — Ability logics, Buff logics
- Rounding of whole-unit parameters — each Combat math formula for its own result
- Whether to answer a dead or impersonal source (the Observer) — each heir

---

## Dependencies

- `ru.vortex.battle.impactrules` — `SlotLogic`, `ValidatorLogic`, reaction context, frame metadata, parameters and in-frame value
- `ru.vortex.battle.traits` — `TraitReaction`, `TraitInstance`, trait presets
- `ru.vortex.battle.examples.vocabulary` — birth phase key `ExampleRosterPhases.Birth`, the price shift tag
- `ru.vortex.core.impactwave` — parameter accumulator (`SetAccumulator`)
- `ru.vortex.unity.CoreAssetsSystem` — settings asset auto-creation
- `ru.vortex.unity.datatests.selfcheck` — self-check (editor only)
- `ru.vortex.logger`, `ru.vortex.system` — log
- Editor assembly: `ru.vortex.unity.datatests`, `ru.vortex.unity.database`, `ru.vortex.unity.extensions`

The assemblies compile only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines.

**Required setup:** in the base settings asset `Resources/Settings/BattleSystemImpactRulesSettings`, put the `ResourceLimitValidator` logic into the **Validator** slot with priority 0. An empty slot silently turns the resource limit rule off — the **Battle Validator Slot** data check reports it.

Package settings — the `Resources/Settings/BattleSystemLogicBaseSettings` asset; the editor creates it by itself (menu **Vortex/Settings/Battle Logic Base**).

---

## Usage

Game reaction — the heir answers only game frames:

```csharp
[Serializable, Preserve]
public sealed class ThornsReaction : GameReaction
{
    public override Type SourceType => typeof(ExamplePawn);
    public override Type TargetType => typeof(ExamplePawn);
    public override string Description => "Thorns";

    protected override void Respond(in ReactionContext context, TraitInstance own)
    {
        if (context.Source is IImpersonalSource)
            return;                                   // Observer wave: no source pawn
        // the reaction meaning: accumulators with the frame signature, own trait fields, a child frame, pawn commands
    }
}
```

Stacking strategy — in a buff newcomer-check list:

```csharp
[Serializable, Preserve]
public sealed class RefuseDuplicate : StackingStrategy
{
    public override Type SourceType => null;
    public override Type TargetType => null;
    public override string Description => "The same buff again — refuse";

    protected override void Decide(in ReactionContext context, TraitInstance newcomer, TraitInstance own)
    {
        if (newcomer.PresetId != own.PresetId)
            return;                                   // decides by the trait composition only
        // refuse, displace the own trait or grow the stack — by Traits means
    }
}
```

An heir checks its own parameters in the family self-check step:

```csharp
protected override void SelfCheckGameReaction(List<SelfCheckIssue> issues)
{
    // issues on own fields; the family has already checked priority ≥ 1
}
```

Strict flag per build — `BattleSystemLogicBaseSettings` asset variants in an AssetSwap group: strict in the editor (default), soft in a build.

---

## Architecture

```
GameReaction (abstract)         — sealed game frame filter → Respond(context, own)
StackingStrategy (abstract)     — sealed filter of the apply root on the own pawn → Decide(context, newcomer, own)
TraitReactionOwner (internal)   — rule "a family reaction owner is a trait"
FamilySelfCheck (internal)      — rule "a family reaction priority ≥ 1" (editor)
ResourceLimitValidator (internal) — frame result by resource limit; base validator slot
BuffData, PriceInfluence        — buff data for the apply root; price influence for the forecast journal
BattleSystemLogicBaseSettings   — settings asset: strict flag
Controllers (internal)          — settings asset access
Editor/DataTests                — ReactionPlacementCheck, ValidatorSlotCheck
```

The frame filter is sealed: an heir does not override it. Logics are stateless; the validator keeps nothing between frames.

---

## Contract

### Game reaction

1. Frame kinds are filtered by `TraitReaction` from the preset list.
2. Pawn preparation frame (`base.init`) — exit, in any phase.
3. Birth phase frame — exit.
4. Otherwise — `Respond` with the own trait. The reaction owner is not a trait — exception.

Observer waves (turn start and end, tick) reach the heir: poisons and regenerations rely on them. The heir checks an impersonal or dead source itself.

### Stacking strategy

1. Frame kind — the apply root (`base.apply`): required by the Traits newcomer-check list rule.
2. The root actual target is not the own pawn — exit.
3. The root executor is not a trait (a carrier attached bypassing traits) — exit.
4. Otherwise — `Decide` with the newcomer (a ghost trait) and the own trait. The phase is not checked: the strategy works at birth too.

The decision is by the pawn trait composition (`context.OwnerPawn.Carriers`) and the newcomer only. Growing a stack right from the check is impossible (the field has not changed in the frame yet) — only with a new root.

### Frame result validator

The base calls it for every available pawn in every frame, priority 0 — last after reactions with priority ≥ 1. For each resource with a limiter in the pawn map:

| Resource in frame | Resource accumulator | Action |
|---|---|---|
| not above the limiter | — | nothing |
| above | not empty | accumulator — down to the limiter in-frame value |
| above | empty | limit contract violation |

A violation: the limiter was lowered but the resource was not trimmed — that is the duty of the logic that lowered the limiter. Strict mode — `InvalidOperationException` (calculation fault, battle "Faulted"); soft — an error in the log in every such frame, the calculation goes on. A pawn without resources (the Observer) — no action. The validator does not touch the pure base and places no roots or frames.

### Shared data

- `BuffData` — executor data of a buff's apply root. It lives for one root and is not saved: what a buff needs longer it moves to its trait fields. Strength is whole percents or units, not ×100; the buff defines the meaning. The source may be impersonal.
- `PriceInfluence` — resource, percents and units; a trait writes it to the forecast frame journal with the `ability.price.shift` tag by a reaction with priority strictly above 400. Influences on one resource add up: percents first, then units.

### Settings

| Field | Rule | Default |
|---|---|---|
| `strict` | strict mode: exception; otherwise — an error in the log | strict |

No asset — an error in the log and an exception on the first violation, regardless of the flag.

### Checks

| Where | What is checked | Finding |
|---|---|---|
| logic self-check | family reaction priority ≥ 1 | error |
| Data Tests **Battle Reaction Placement** | trait preset reaction list — game reactions only; buff newcomer-check list — stacking strategies only | error on a foreign logic |
| Data Tests **Battle Validator Slot** | the base validator slot holds `ResourceLimitValidator` | empty slot / no asset — error; another validator — warning |

---

## Limitations

- The validator trims only a resource touched in the frame: the base rejects a write into an untouched field in the reaction phase.
- If the resource was touched in the frame, a limit contract violation is trimmed silently and not reported.
- The placement of logics in preset lists is checked only in the editor, on a Data Tests run; at runtime the lists are not distinguished.
- Soft mode leaves the resource above the limiter until the first frame that changes it; Pawn will not take a battle snapshot meanwhile.
- The base does not limit heir re-entry through its own child frames — that is the heir's concern.
- The package has no concrete reactions or strategies.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| Pawn preparation frame in battle (future summon) | the game reaction is silent |
| Applying a buff at birth | the stacking strategy runs |
| Healing above the maximum | trimmed to the maximum at the frame result |
| Lowering the maximum without trimming the resource | strict — calculation fault; soft — error in the log |
| A carrier attached bypassing traits is applied to a pawn | the strategy skips the frame |
| A family reaction on a carrier that is not a trait | exception |
| A stacking strategy in a preset reaction list | placement check error |
| Empty base validator slot | the limit rule does not work; slot check error |
