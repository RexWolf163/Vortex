# BattleTraits (BattleSystem)

**Namespace:** `Vortex.BattleSystem.Traits`
**Assembly:** `ru.vortex.battle.traits`
**Platform:** Unity (SDK layer)
**Status:** experimental

> Built from a specification and checked by code evaluations. Acceptance scenarios in Unity have not been run yet. The public surface may change.

---

## Purpose

Pawn traits on top of BattleImpactRules: buffs and abilities share one base. A trait is a set of rules (slot logics) and its own numbers (fields: stack, duration, power) attached to a pawn. Buffs and abilities differ by how they reach a pawn and how they start working: a buff meets newcomers, an ability is launched step by step by its plan.

Features:

- Trait presets in Vortex Database: buff and ability; behaviour and reaction slot lists, trait wave field declarations; editor self-checks of the composition
- **Trait instance** (`TraitInstance`) — a base logic carrier and modifier source; public read: id, preset id, owner, field value
- **Executor** (`TraitCommandController`) — the only entry: attach, detach, disable, enable a trait; check and launch an ability
- **Newcomer check** of a buff: active buffs of the pawn meet a newcomer in its apply root and refuse it, give way or grow their own stack
- **Ability launch**: availability check → plan asked step by step → every step is a root of one action; the caller gets a launch object with the outcome
- **Launch probe**: the same plan and the same checks computed in preview slots — real values do not change
- **Save keeper**: a snapshot of a pawn's traits and restoring it in the same order and status
- Package settings: a launch step limit

Out of scope:

- Concrete strategies and logics: stacking, displacement, expiry, power, cost, attack phases — concrete packages above
- Turn and round, time moments, granted skills, innate traits — consumers
- Where and which trait sets are saved — the save owner
- Showing traits — views

---

## Dependencies

- `ru.vortex.battle.impactrules` — the base: pawn, carrier set, commands, frame journal
- `ru.vortex.core.impactwave` — orchestrator: frames, accumulators, root queue, preview flag
- UniTask — reporting exceptions from a launch step continuation to the unobserved-exception handler
- `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`
- `ru.vortex.database`, `ru.vortex.unity.database` — trait presets
- `ru.vortex.unity.CoreAssetsSystem` — package settings asset
- `ru.vortex.unity.datatests.selfcheck` — editor self-checks
- Odin Inspector — preset and settings editors

The assembly compiles only with the `USING_VORTEX_BATTLE_IMPACTS` define — the **Battle Impacts** toggle in SDK Settings (it gates the base as well). When the toggle is on, the editor creates the `BattleSystemTraitsSettings` asset in `Resources/Settings` (menu **Vortex/Settings/Battle Traits**) by itself. The asset is found by type: any `Resources` subfolder will do, but exactly one asset is required. With none or several, the first ability launch that places a step throws.

---

## Usage

Attach and remove traits — from a logic (a sub-action of the current wave) or from outside logics (a new action):

```csharp
var definition = Database.GetRecord<BuffDefinition>(poisonGuid);
var root = target.AttachTrait(definition, poisonPower);   // ghost → apply root → active or removed

var trait = (TraitInstance)root.Metadata.Executor;          // the attached trait
trait.DetachTrait("expired");                               // remove root; the reason is the "placement data" record
trait.DisableTrait();
```

Check and launch an ability:

```csharp
var answer = ability.CheckLaunch(candidates);              // advisory: "no" with a reason or "yes" with allowed targets
if (!answer.IsAllowed)
    return;

var launch = ability.LaunchAbility(candidates, selected);
if (launch.IsFinished)
    OnLaunchFinished(launch);                               // rejected, or "end" at step 0
else
    launch.OnFinished += OnLaunchFinished;                  // completed, interrupted or aborted later
```

A probe is the same call while the ImpactWave preview flag is raised; read the result in `OnFinished`, before the flag is lowered:

```csharp
ImpactWaveBus.SetPreview(true);                             // only while ImpactWave is free
var probe = ability.LaunchAbility(candidates, selected);
if (probe.IsFinished)
    ImpactWaveBus.SetPreview(false);                        // rejected, or there were no steps — no result
else
    probe.OnFinished += launch =>
    {
        if (launch.Outcome == LaunchOutcome.Cancelled)
            return;                                         // the flag is already lowered
        if (launch.Outcome == LaunchOutcome.Completed)
            Show(target.GetParameter("hp").GetPreview());
        ImpactWaveBus.SetPreview(false);                    // whoever raised it lowers it
    };
```

A plan strategy answers step by step:

```csharp
[Serializable]
public sealed class DoubleStrike : LaunchPlanStrategy
{
    public override string Description => "Two hits on the selected targets";

    protected override LaunchStep Next(LaunchContext launch) =>
        launch.StepIndex < 2 ? LaunchStep.Step("game.hit", launch.SelectedTargets, null) : LaunchStep.End();
}
```

A logic writes to a trait field through the input of its frame:

```csharp
trait.AddToField("stack", 100, in context);   // ×100; in the reaction phase only adds to a started change
```

Save and restore:

```csharp
var snapshots = TraitsBus.TakeSnapshot(pawn);   // only while the ImpactWave queue is empty
TraitsBus.Restore(newPawn, snapshots);          // on a pawn without carriers, before its init
```

---

## Architecture

```
TraitPreset<T> → BuffPreset, AbilityPreset   — Database presets; TraitDefinition → BuffDefinition, AbilityDefinition (records)
TraitInstance                                — trait on a pawn: base carrier and modifier source, public read
TraitCommandController                       — executor: attach, detach, disable, enable, check, launch
AbilityLaunchController (internal)           — launch flow: plan, steps, continuation, outcomes
LaunchCheckController (internal)             — ability availability: active or not, the check answer, target validity
StrategyCallController (internal)            — the "waiting for a strategy answer" flag: changing commands are refused
AbilityLaunch, LaunchOutcome, LaunchContext  — launch result for the caller; launch read for the plan
TraitReaction, TraitModifierLogic            — logic abstractions: reaction (frame kinds filter), modifier logic
LaunchCheckStrategy, LaunchPlanStrategy      — ability strategy abstractions
TraitFieldController                         — field write channel for logics
TraitsBus, TraitSaveController (internal)    — launch events for observers; snapshot and restore
BattleSystemTraitsSettings, TraitsSettingsController — package settings: launch step limit
```

Trait field values change only through ImpactWave frames and restore; the trait set and membership — only through base commands.

---

## Contract

### Traits

- A new trait always enters through a new apply root as a ghost with zero fields; the package's service logic writes declared start values first in that root.
- A buff's newcomer check is a list of reactions on the "apply" frame kind only; a refusal is a "forbid transition" record in the journal of the apply root frame. A displacement is the trait removing itself with a reason.
- Removal reason: an opaque key (`null` — no reason, empty string — refused) and caller data, passed as the "placement data" record of the remove root frame.
- Strategies and modifier logics only read: commands, writes to pawn parameters and trait fields, modifier collection are forbidden (contract). While the executor waits for a strategy answer, changing commands are refused (error in the log, `null`); launching from a strategy — "aborted".

### Ability launch

| Outcome (`LaunchOutcome`) | When | Bus event |
|---|---|---|
| `Rejected` + key | before steps: not active (`traits.inactive`), the check said "no" (strategy key), check contract violation (`traits.check-contract-violation`), selected targets not allowed (`traits.invalid-targets`); before return | `OnLaunchRejected` |
| `Completed` | the plan answered "end": at step 0 — before return; later — after the launch wave completes | `OnLaunchCompleted` |
| `Interrupted` | before asking the plan, the ability is not in its pawn's set or not active; after the wave completes | `OnLaunchCompleted` |
| `Aborted` | the base refused a step, the plan answered undefined or exceeded the step limit, an exception in the step continuation, a launch from a strategy; immediately | none |
| `Aborted` | the launch wave was not computed to the end (`BattleAction.IsBroken`): a root of the wave hit an ImpactWave limit, including a root of another trait; after the wave completes, some steps are already executed | none |
| `Cancelled` | probe only: the preview flag was lowered before its end; not an error, the probe can be repeated by raising the flag again. A broken wave and a plan error take priority — then `Aborted` | none |
| `Running` forever | a step root failed (a logic exception), or a subscriber of another launch broke the wave completion broadcast | none |

- One launch object per call (also rejected); the outcome changes once. Order: outcome → `OnFinished` → bus event. Subscribing to a finished launch is ignored — read `IsFinished` first.
- Steps after the first take the whole common part of the launch root: the launch is one act, and together with its sub-actions — one wave.
- Live or probe is decided by the preview flag at the moment of the launch; a launch keeps its kind in `AbilityLaunch.Kind`. A probe raises no bus events with any outcome. After the first step any outcome of it, "aborted" included, is set after the wave completes.
- `AbilityLaunch.Action` is empty if there were no steps (such a probe has no result in the slots) and after the launch is finished: the wave is released right after the bus event. Take what you need from it in `OnFinished` or in the event.
- A launch placed by a logic from inside a probe is part of that probe. A trait cannot be attached, detached, disabled or enabled while the flag is raised — an error in the log, `null`.
- An exception in a step continuation does not leave it: the launch is aborted, the exception goes to the UniTask unobserved-exception handler, the wave completes normally.
- A launch check called from its own check strategy (directly or through other abilities) throws `InvalidOperationException` with the chain of requests. Asking for another ability's check is allowed.

### Save

- A snapshot — only while the ImpactWave queue is empty; only package traits in "active" or "disabled"; values are field values at the moment of the snapshot.
- Restore — outside the computation, on a pawn with an empty carrier set: every snapshot is checked first, then all instances are created, then the set is filled in snapshot order with the saved status.
- Database must be loaded before a restore: the package neither waits for it nor checks it. Before that every trait would be skipped while the answer stays `true`.
- Preset missing from Database — the trait is skipped with a warning; a snapshot key not declared by the preset — dropped with a warning; a declared key missing from the snapshot — the start value.

---

## Limitations

- Balanced failure policy: configuration and contract errors are loud (self-check, error in the log, exception); soft handling only for old saves (missing preset, unknown key).
- Bus events and launch outcomes are delivered synchronously, subscriber exceptions are not isolated: an exception before return reaches the caller, an exception in the wave completion broadcast leaves other launches of the wave running forever. Subscriber resilience is the consumer's concern.
- Direct base commands from a strategy are not caught — the read-only rule is a contract.
- Main thread only.

---

## Edge cases

| Case | Behaviour |
|---|---|
| Ability removed or disabled between steps | "interrupted" after the wave completes |
| Plan without "end" | aborted after the step limit (default 64, `0` — no limit: the wave and the queue run forever) |
| Launch from a logic (counterattack) | a sub-action of the initiator's wave; "completed" when the whole wave is computed |
| Simultaneous launches of one ability | allowed; told apart only by the launch object |
| Restore when a base fill fails mid-way | exception to the caller; already filled traits stay — discard the pawn |
| Package settings asset missing, or several of them | the first launch that places a step throws |
