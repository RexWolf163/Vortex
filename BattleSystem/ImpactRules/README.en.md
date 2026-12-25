# BattleImpactRules (BattleSystem)

**Namespace:** `Vortex.BattleSystem.ImpactRules`
**Assembly:** `ru.vortex.battle.impactrules`
**Platform:** Unity (SDK layer)
**Status:** experimental

> Built from a specification and checked by code evaluations. Acceptance scenarios in Unity have not been run yet. The public surface may change.

---

## Purpose

Battle impact rules on top of ImpactWave: the pawn, its parameters, the wave as the unit of application, logic carriers (buffs, abilities) and slot logics. The base layer sits between concrete mechanics and the wave orchestrator: it knows who takes part in the computation, what to execute, what numbers a participant has and who reacts to what.

Features:

- `BasePawn` — abstract pawn: parameters from the heir's map (ordinary, limiter, resource), keys of individual counters, a set of logic carriers with membership, a permanent capsule
- Pawn commands (`PawnCommandController`) — the only entry into the computation: place a root, attach, detach, disable, enable a carrier, reject a ghost, init, fill from a save
- **Wave** (`BattleAction`) — the unit of application: a root placed outside logics plus every root spawned from the logics of its frames; holds per-wave event counters of pawns ("hits", "buffs applied", "buffs removed", own keys)
- **Frame journal** — a channel between the logics of a frame: one-shot records (author, tags, content) in the metadata; the tag dictionary is extended in the settings
- Carrier **transitions** (apply, remove, disable, enable) are decided by the journal of the root frame: a protection refuses a transition with its own "forbid transition" record
- Slot logics (`SlotLogic`) — behaviour steps with preset parameters: capsule phase by call kinds and reaction phase with priority
- Loop protection: a signature chain from the launch root, with a length limit
- Root view (`RootView`) — tracking a placed root and its wave
- **Probe** — a wave placed while the ImpactWave preview flag is raised: computed by the same rules in preview slots, real values and the carrier set do not change, facts do not go outside
- For views — the reactive parameter value `Parameter.Current` and the carrier set event `OnCarriersChanged`

Out of scope:

- Trait instances (buffs, abilities), stacks, removal rules, ability launch and attack phases — the upper layer (BattleTraits)
- Pawn availability: why a pawn is unavailable (death, hiding, leaving the battle) and what happens to it — the computation owner
- Concrete logics, modifier aggregation rules, rounding, randomness — peripheral logics
- Reporting and fact format, game modes and phases — consumers
- Pawn saving — the heir

---

## Dependencies

- `ru.vortex.core.impactwave` — orchestrator: frames, chain, accumulators, root queue, limits, preview flag
- UniTask — an assembly reference; the package itself awaits nothing, ImpactWave yields the frames
- `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`
- `ru.vortex.unity.CoreAssetsSystem` — base settings asset
- `ru.vortex.database`, `ru.vortex.unity.database` — presets with slot lists
- `ru.vortex.unity.datatests.selfcheck` — data self-checks in the editor
- Odin Inspector — preset and settings editors

The assembly compiles only with the `USING_VORTEX_BATTLE_IMPACTS` define — the **Battle Impacts** toggle in SDK Settings (`DefineSettings/SdkSettings.BattleImpacts.cs`; it gates BattleTraits and the battle example as well). Without the define the assembly is stripped entirely.

Settings asset: `BattleSystemImpactRulesSettings` (menu **Vortex/Settings/Battle Base**); with the toggle on, the editor creates it in `Resources/Settings` by itself. Without it, registering the list of available pawns throws.

The asset is found by type (`SettingsAssetFinder`); packages on top of the base use the same search:

- any subfolder of any `Resources` folder will do, the file name does not matter;
- exactly one asset is required: with none or several, no asset is returned and the error states the reason;
- the found asset is remembered until the end of the session; in the editor — until project files change.

---

## Usage

The heir defines a pawn by a parameter map, its own counter keys and initial values. Initial values are passed only to the constructor: after that the computation changes them.

```csharp
public sealed class Hero : BasePawn
{
    // values — for every key of the map, ×100; null — all zeros
    public Hero(IReadOnlyList<ParameterDefinition> map, IReadOnlyDictionary<string, long> values)
        : base(map, new[] { "hero.combo" }, values) { }
}
```

The computation owner (the battle) registers the list of available pawns — one per session:

```csharp
PawnRosterController.Register(battleRoster);   // IPawnRoster: Pawns, FactSink, Phase
```

Filling and init — before the computation:

```csharp
hero.FillCarrier(savedBuff, CarrierStatus.Active);   // carrier from a save
hero.Init();                                         // the first computation with the pawn: errors of its logics show up
```

Wave and transitions:

```csharp
var root = attacker.PlaceRoot(ability, "game.hit", new[] { target }, hitData, OnHitDone);
root.Action.OnCompleted += _ => Debug.Log("the hit and everything it spawned are computed");

target.AttachCarrier(poison);        // ghost → apply root → active or removed
target.DetachCarrier(poison);        // remove root
target.DisableCarrier(poison);       // global disable
```

A protection logic refuses an application with a record in the journal of the apply root frame:

```csharp
protected override void ExecuteReaction(in ReactionContext context)
{
    if (context.Metadata.CallKind == CallKinds.Apply && IsPoison(context.Metadata.Executor))
        context.Metadata.AddRecord(new[] { JournalTags.ForbidTransition }, null);
}
```

A probe — compute a hit without landing it. The kind of a wave is set by the ImpactWave preview flag; the command has no such argument:

```csharp
if (!ImpactWaveBus.IsBusy && !ImpactWaveBus.IsPreview)
{
    ImpactWaveBus.SetPreview(true);              // may be raised only while ImpactWave is free
    var probe = attacker.PlaceRoot(ability, "game.hit", new[] { target }, hitData, null);
    if (probe == null)
        ImpactWaveBus.SetPreview(false);
    else
        probe.Action.OnCompleted += wave =>
        {
            if (wave.IsCancelled)
                return;                          // the flag is already lowered, there is no result
            if (!wave.IsBroken)
                Show(target.GetParameter("hp").GetPreview());
            ImpactWaveBus.SetPreview(false);     // whoever raised it lowers it
        };
}
```

---

## Architecture

```
BasePawn (abstract)                 — ImpactWave participant and source: parameters, carrier set, capsule, base reactions
  PawnCommandController             — pawn commands: checks, metadata, ImpactWave call, rollback
  RootDelegateController            — base work on a root's result, in a fixed order
  CallMetadataController            — single builder of root and child-frame metadata; current frame
  ChildFrameController              — placing a child frame from a reaction
  PreviewController                 — rules under the preview flag: the kind of a new wave, what may not be placed, cancellation, an incomplete probe
  ParameterValueController          — reactive parameter values for views
  JournalController                 — frame journal and the transition rule
  CarrierSetController              — carrier set records, the "membership allows kind" rule
  ActionController                  — wave accounting: running roots, counter sets, completion
  PawnCapsule, *Reaction (Execution) — pawn capsule and base reactions (apply and remove effects, validator)
SlotLogic (abstract)                — slot logic; ILogicCarrier — logic carrier; IModifierSource — modifier source
BattleSystemImpactRulesSettings     — priority scale, validator, signature chain limit, call kind catalog, tag dictionary
SettingsAssetFinder (static)        — finds a settings asset by type, once per session
```

Values are changed only by ImpactWave; the carrier set and membership — only by base commands and the delegate.

---

## Contract

### Pawn and availability

- The list of available pawns comes from the computation owner (`IPawnRoster`); the base only knows "available / not". A pawn missing from the list at frame time runs neither its capsule nor its reactions — even in roots placed earlier; hits on it are recorded with a "target unavailable" fact.
- A pawn that becomes available mid-computation needs no init: its values are in effect from its creation.

### Carrier membership

| Membership | Gives reactions and modifiers | Executor |
|---|---|---|
| ghost (`Ghost`) — not counted | no | only in its own transition: the apply root and its effects frame |
| active (`Active`) | yes | any consumer roots and child frames; its own disable and removal |
| disabled (`Disabled`) — not counted | no | only its own transitions: enable, removal |

Membership changes only between roots — by the delegate and synchronous commands. The set of entries itself changes mid-frame too: `AttachCarrier` adds a ghost and `RejectGhost` removes it, including from a logic and from synchronous code under it (fact and event subscribers). `pawn.Carriers` is a live view, not a snapshot: a logic that iterates it and calls pawn commands or records a fact under the loop iterates a copy (`new List<CarrierEntry>(pawn.Carriers)`) — otherwise the enumerator throws and the computation faults. For views there is a derived state `entry.GetDisplayState()`: connecting, canceled, active, disabled, removing, removal canceled (a transition is shown from the start of its root).

### Commands

| Command | Behaviour |
|---|---|
| `PlaceRoot(executor, callKind, targets, data, onComplete, inherit)` | a consumer-kind root; the executor is an active carrier of the source pawn; live or probe is decided by the preview flag |
| `AttachCarrier(carrier, data, inherit)` | the carrier enters as a ghost, "apply" root |
| `DetachCarrier` / `DisableCarrier` / `EnableCarrier` | "remove" / "disable" / "enable" roots |
| `RejectGhost(ghost)` | remove a ghost without a root — only from a logic of the wave that attached it, and not from a frame of its own apply root |
| `Init()` | synchronous init root; `false` — the orchestrator is busy, the idle notification is running, the preview flag is raised or the contract is violated |
| `FillCarrier(carrier, status)` | a carrier from a save outside the computation, immediately active or disabled; refused while the preview flag is raised |

A command from a logic (and from synchronous code under it — fact and event subscribers) places a **sub-action** of the current wave with its signature chain; outside logics — a new wave. Parts of another root's metadata (`RootInheritance`) are passed only outside logics. To learn whether a frame is running — `CallMetadataController.TryGetCurrentFrame`. A failed check — an error in the log and an empty reference; an ImpactWave refusal in the call itself — the command's work is rolled back and the exception reaches the caller.

### Carrier transition

1. The capsule of the transition root adds a "transition executed" record to the journal (none on exits without execution).
2. A protection refuses the transition with a "forbid transition" record in the journal of the apply or remove root frame; it cannot be withdrawn.
3. The base effects reaction (priority 100) places the effects frame; its capsule decides, by the closed frame 0, whether the transition is allowed and, if so, adds "effects executed".
4. The delegate accepts an apply or a removal if "transition executed" and "effects executed" are present and "forbid transition" is not. Disable and enable — if "transition executed" is present. Otherwise membership stays (a ghost is removed).

### Probe

- The kind of computation is a state of the whole system: `ImpactWaveBus.IsPreview`. Raised — any new wave becomes a probe; lowered — live. The base does not switch the flag, it only follows it; `PreviewController.CurrentKind` tells which kind a wave would get now, a created wave has its own `BattleAction.Kind`.
- The flag may be raised only while ImpactWave is free (`ImpactWaveBus.SetPreview`); whoever raised it lowers it. There are no live roots under the flag: a root does not join a wave of the other kind — an error in the log.
- While the flag is raised, carriers are not attached, detached, disabled or enabled, a pawn is neither initialised nor filled — an error in the log.
- Lowering the flag cancels the running probe: `IsCancelled`, there is no result. Completion comes for a cancelled one as well, and so do the root continuations: check `IsCancelled` before placing the next root of a chain.
- Read the result in `OnCompleted` of the wave, before the flag is lowered: under it `Value` of fields and wave counters (`ImpactCounter`) returns the probe result, `RealValue` — the real number. Lowering drops the slots. Root logs — `BattleAction.RootLogs`, the same as for a live wave.
- The next wave may be placed under the same flag: it continues from the result of the previous one.

### Incomplete computation

`BattleAction.IsBroken` — the wave was not computed to the end. Live or probe — a root hit an ImpactWave limit (depth, width, frame count): the continuation of that root already sees the flag. Probe only — also a refusal by the signature chain limit, an exception of the continuation or a subscriber of its root, and a mark from a system above the base (`PreviewController.MarkIncomplete`). The other roots are computed further and completion comes as usual: the consumer decides what to do with an incomplete battle. A broken probe may be cancelled as well: look for the cause in `IsBroken` first.

### For views

- `parameter.Current` — the reactive value of a parameter: updated after every root that changed the pawn's fields and when the preview flag is lowered. Under the flag it shows the probe result. Subscribe to `OnUpdate`, take the initial number from `Value`; computations read the fields, not this.
- `parameter.GetPreview()` — the expected value: under the preview flag — the probe result, without it — the real one.
- `pawn.OnCarriersChanged` — the carrier set or the status of one of the carriers changed: once per pawn when a root completes. Filling outside the computation does not raise the event by itself; the event does not report a carrier's own fields (charges, duration).

### Frame journal and tags

- Records are only appended and never change; the base fills in the author; only a logic of its own frame writes (`metadata.AddRecord(tags, content)`). A child does not inherit the parent's journal. The first record of every frame is the calculation kind (live or probe), followed by the executor data of the placement, if passed.
- System tags (`JournalTags`): "calculation kind", "transition executed", "effects executed", "placement data" — base only; "forbid transition" — protections. Other tags are added by the consumer to the settings dictionary; their meaning and handling are the consumer's concern.
- The journal is a channel between the logics of a frame, not a report: numbers go through ImpactWave fields, outward events — through facts (`metadata.RecordFact(fact)`). A probe's fact is not passed to the sink.

### Root delegate

On a root log, for any status: deferred field publication and counter sets for available pawns → carrier transition → reactive parameter values and the carrier event → the caller's continuation → "root completed" → wave accounting (the last root — "wave completed", counter sets removed). The delegate is the outcome handler passed to ImpactWave with the root: it runs before the next root starts, so the delegate's changes already apply in the next root. In a probe the continuation and "root completed" see its intermediate result: the preview flag is still raised.

### Logics and helpers

- `SlotLogic`: call kinds from the settings catalog, reaction priority (higher — earlier), understood pawn types. Whether a logic is a reaction is decided by the list it stands in. Steps — `ExecuteCapsule(in CapsuleContext)`, `ExecuteReaction(in ReactionContext)`; a step that is called but not overridden throws.
- Parameters: `PureInFrame`, `ValueInFrame`, `WriteValueTarget` (writes the target as a difference, capsule phase). Values are fixed point ×100 (`FixedPoint`).
- Modifiers: `pawn.CollectModifiers(key, buffer)` — from active source carriers; the collection is flat, a source only returns data.
- Wave counters: `pawn.GetCounter(key)` — only by a logic of its own frame.
- Child frame: `ChildFrameController.RequestChildFrame(in context, …)` — only from a reaction while its call is alive.

---

## Limitations

- FailFast failure policy: a contract violation — an error in the log and the operation stops; logic exceptions are not caught — ImpactWave passes them to the root's failure handler, the base logs them; there is no delegate, the root and the wave stay "running" forever, the computation is faulted until the ImpactWave fault is reset (`ImpactWaveBus.ResetFault`) or the next session. The base handles the fault reset on its own — deferred field publication of the broken root is dropped; pawns of the broken computation (carriers mid-transition, waves "running" forever) are not restored — the computation owner discards them and unregisters its pawn roster.
- An exception from the caller's continuation, a subscriber or a carrier's reaction collection in the delegate — a loud failure: an error in the log, the rest of the delegate does not run. The computation is not faulted; a live wave stays "running" forever, a probe is broken but still completes.
- Logics are synchronous: a command from deferred code (await, timer) runs outside the frame and starts a new wave.
- A modifier source and reaction collection do not call pawn commands — refused (collecting flag).
- Main thread only.

---

## Edge cases

| Case | Behaviour |
|---|---|
| Pawn unavailable at frame time | the capsule records a "target unavailable" fact with a reason, no logics; the transition is not accepted |
| The effects frame was not placed (signature chain limit, ImpactWave limit) | error in the log; the transition is not accepted — as if forbidden |
| A ghost or a disabled carrier as the executor of a consumer root | the command refuses; at frame time — "target unavailable: removed" |
| Reattaching a carrier while the old apply root is queued | a new record with its own root; the old root runs with "removed" and does not touch the new record |
| Rejecting a ghost outside logics (including an ImpactWave pause mid-root) | refused, error in the log |
| Signature chain longer than the limit | the request is not placed, error in the log; a probe is marked broken |
| The chain of another root is passed, but its wave is already completed or cancelled | the root is not placed, error in the log |
| The preview flag is lowered in the middle of a probe | its roots are removed, the continuations and the completion come with the "cancelled" status |
| Logic type mismatch | error in the log, the capsule exits; the transition is not accepted |
