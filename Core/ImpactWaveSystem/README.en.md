# ImpactWaveSystem (Core)

**Namespace:** `Vortex.Core.ImpactWaveSystem`
**Assembly:** `ru.vortex.core.impactwave`
**Platform:** .NET Standard 2.1+
**Status:** experimental

> The package was built from a specification and checked by code reviews. Acceptance scenarios in Unity have not been run yet. The public surface may change.

---

## Purpose

Orchestrator of chained impacts. A source impacts targets with a capsule, participants answer with reactions, reactions request new impacts — the orchestrator unfolds this into a chain of frames, computes it fully and returns a log.

Features:

- `ImpactWaveBus` — bus: an asynchronous root call (computation never starts before the call returns, the outcome goes to handlers), a synchronous call (one root's chain before returning), busy and fault flags
- `ImpactField` — wave participant field: value, per-frame change accumulator, preview slot
- `ImpactCounter` — wave counter: an integer whose write is visible at once, with a preview slot
- **Preview** — a root computed by the same rules that writes to preview slots and leaves real values unchanged
- Consumer contracts: participant, source, capsule, reaction, request collector
- A frame is an indivisible portion: capsules → reactions by priority → closing (accumulators added to values) → child frames depth-first
- Loop protection: an initiator reaction cannot start a new frame if its signature is already among the branch signatures; three limits (depth, width, frames per root)
- FIFO root queue; asynchronous processing yields the application frame by a time budget
- `ImpactRootLog` — root log: status and frame records (changes of fields with edits, dropped requests)

Out of scope:

- Preparing participant models, result presentation events — consumer
- Value arithmetic and scale (`long` overflow is not checked) — consumer
- What a preview means for the logics (randomness, presentation, events) and resetting slots before it — consumer
- Looping via external launch of new roots — whoever launches
- Settings asset, time measurement and frame yielding — driver `ru.vortex.unity.impactwave`

---

## Dependencies

- `ru.vortex.system` — system controller base (`SystemController`), driver
- `ru.vortex.extensions` — `BoolData` (busy flag)
- `ru.vortex.logger` — error log
- UniTask — frame yielding

Without a driver (`[Switched Off]` in the driver configuration) the system is off: a launch logs an error and throws.

---

## Usage

A participant model exposes fields and reactions; a source also exposes a capsule.

```csharp
public sealed class Unit : IImpactSource
{
    public readonly ImpactField Health = new ImpactField(100); // the initial value — right at creation
    public IReadOnlyList<ImpactField> Fields { get; }
    public IReadOnlyList<IImpactReaction> Reactions { get; }
    public IImpactCapsule Capsule { get; }          // null — cannot be a source
}

public sealed class Hit : IImpactCapsule
{
    public void Apply(object target, object metadata)
    {
        if (target is Unit unit)                    // a missing target arrives as null
            unit.Health.AddAccumulator(-10, this);  // edit signature — any non-null object
    }
}
```

Launching a root (after the system is ready — `ImpactWaveBus.OnInit`):

```csharp
ImpactWaveBus.RunQueued(attacker, targets, metadata, OnLog, OnFailed);  // asynchronous; both handlers are required
if (!ImpactWaveBus.RunImmediate(attacker, targets, metadata, OnLog))    // synchronous, no yielding
    Debug.Log("busy, the root was not computed");
```

Preview — compute the outcome without changing values:

```csharp
unit.Health.ResetPreview();                          // slots of all participants — before the first preview root
ImpactWaveBus.RunQueued(attacker, targets, metadata, OnPreviewLog, OnFailed, kind: CalculationKind.Preview);

void OnPreviewLog(ImpactRootLog log) => Show(unit.Health.GetPreview());
```

---

## Architecture

```
ImpactWaveBus (SystemController)          — public entry, busy flag, fault and its reset, preview scope, session start, driver connection
  └─ ImpactWaveController (static partial) — root call, state reset, queue and processing (.Queue)
       └─ ImpactFrameController            — root computation frame by frame
            ├─ ImpactFrameInput            — validity of source and targets, participant set
            ├─ ImpactRequestCollector      — validation of one reaction's requests
            └─ ImpactLogController         — log snapshots
ImpactFieldController                      — field operations: accumulator writes, preview slot reset and read; core steps
ImpactCounterController                    — counter operations: write, preview slot reset and read
CalculationScope                           — read scope: real values or preview slots
ImpactWaveState (internal static)          — read kind, frame phase, busy flag, fault, queue, slice, limits
IImpactWaveDriver                          — limits, budget slice, yielding, session start
```

The state is written by the computation controller; the phase of the running frame — by the frame computation, the read kind — by the scope. Working models are internal; the field, the counter, the request and the log are public.

---

## Contract

### Bus `ImpactWaveBus`

| Member | Behaviour |
|---|---|
| `RunQueued(source, targets, metadata, onLog, onFailed, token, kind)` | asynchronous call. From an idle orchestrator processing starts on the next application frame, when busy the root goes to the end of the queue. Exactly one handler runs, once, before the next root starts: `onLog` — the log with a status, `onFailed` — the exception that leaves no log. A handler exception goes to the error log |
| `RunImmediate(source, targets, metadata, onLog)` | synchronous call: this root's chain without yielding, before returning; the log goes to the handler before idle. When busy or from the idle notification — error log and `false`. Roots queued along the way are not included: their processing starts on the next application frame. The kind is always live |
| `IsBusy`, `OnBusyChanged` | roots are being processed or a root waits in the queue (including the frame waiting for the start and the moment a log is issued) |
| `OpenPreview()`, `IsPreviewRead` | a preview scope outside a frame — for code that continues a preview between roots; whether it is open now |
| `IsFaulted`, `FaultCause` | the system is faulted: a capsule, reaction or driver exception stopped processing; `IsBusy` stays `true`, there is no idle. Without a fault the cause is `null` |
| `OnFaulted` | fault entry: synchronously from processing, after waiting roots are removed and before the exception reaches the root owner; subscribers are cleared at session start |
| `ResetFault()` | reset the fault — only from a fault and not while entering it (not from `OnFaulted` and not from handlers of waiting roots), otherwise an error in the log and `false`. The state is reset as at session start, then `OnFaultReset`, and the busy flag is cleared last. Participant models of the broken computation are not restored — discard them |
| `OnFaultReset` | fault reset for dependent systems — before the busy flag is cleared. Not cleared at session start: subscribe at subsystem registration, re-subscribe by unsubscribing first |

An exception of a subscriber to any bus event goes to the error log and does not affect computation.

Entry failures log an error and throw to the caller: system not ready or faulted (`InvalidOperationException`; when faulted — with the cause as the inner exception), empty source, source without a capsule, empty targets, a missing handler (`ArgumentException` and heirs). A missing target (`null` in the list) is allowed — the capsule handles it. Launch only from the main thread.

### Field `ImpactField`

- The constructor sets the initial value. After that only the core changes the **value** — by closing a frame of a live root. Nobody can write the value directly.
- **Accumulator** — value change within a frame. Capsules and reactions write it (`SetAccumulator`, `AddAccumulator`) with a signature; `false` means the write was rejected, with an error in the log. To set exactly X, write X − `Value` into the accumulator.
- A write is rejected when: the signature is empty; no frame is being computed or the system is faulted; the accumulator is 0 in the reactions phase (a reaction edits a change but does not start one).
- A field is identified by reference: do not copy or recreate it in the model.

### Counter `ImpactCounter`

A number that needs no accumulator: how many times something happened. `SetValue` acts at once and at any moment; there is no signature or log record, and a root fault does not roll the write back. The orchestrator does not see counters: the consumer resets the slot before a preview.

### Preview

- A root of kind `CalculationKind.Preview` writes frame results to preview slots. Inside its frames the `Value` of a field or counter returns the slot; the accumulator is shared. Log records show slot changes. The kind is one for the whole root, child frames included.
- Before the first preview root the caller resets the slots of all participants (`ResetPreview`). The reset is rejected inside a frame and while faulted.
- Read the result with `GetPreview`: the log handler runs outside the preview scope.
- Between roots, read slots under `using var scope = ImpactWaveBus.OpenPreview();`. It cannot be opened inside a frame, while faulted or from an idle orchestrator — it throws. A scope cannot be carried across `await`.
- From an open preview scope only a preview root can be placed: a live one logs an error and throws.

### Reaction and collector

- Priority — integer, **greater runs first**; ties — source, then targets in order, then order in the participant list.
- Signature — repeated-initiation lock: a request of a reaction whose signature is already among the branch signatures is dropped and recorded in the frame record.
- The collector lives only during the reaction call. A request is rejected (error log) for an empty reaction signature, a source or targets not among root participants, a source without a capsule, empty targets.
- A root remembers the source capsule at the call, a child frame — at the request: the frame runs with that capsule.

### Frame cycle

1. Root frame counter and its limit; participant accumulators are checked and cleared (a non-empty one — error log).
2. "Capsules" phase: the source capsule — for every target entry.
3. "Reactions" phase: reactions of all participants in one list, by priority.
4. Closing: the accumulator is added to the value (in a preview — to the slot); frame record — only fields with edits.
5. Request filter by branch signatures; width and depth limits; child frames are resolved fully, in order.

### Modes and budget

- Asynchronous processing yields the application frame when the slice budget is exhausted — between frames and between roots. The token is checked at root start and at frame boundaries.
- Cancelling the token of a waiting root removes it from the queue ("cancelled by token" log). All waiting roots cancelled before the start — no processing, busy is cleared on the next frame.
- A synchronous call never yields and has no token.

### Session start and driver

- State is reset unconditionally at session start (including entering Play without a domain reload), before scene consumer code; do not launch from `SubsystemRegistration`.
- Driver connection reads the limits; before it the system is not ready — wait for `OnInit`.
- The driver type is fixed by the driver configuration white list; the driver is connected once per session, and connection does not touch computation state.

### Log `ImpactRootLog`

Statuses: "completed", "limit exceeded", "cancelled by token". Frame records: depth, author, source, targets, metadata, field changes (value before, edits, value after), dropped authors. An issued log is immutable.

---

## Limitations

- FailFast — delivery, not handling: the system does not log a capsule or reaction exception on its own behalf; it delivers it to the root owner — to `onFailed` (asynchronous call) or to the caller (synchronous). State is not restored, the system enters a **fault**: waiting roots complete with a fault exception, new calls until `ResetFault` or the next session start log an error and throw; both carry the original exception as the inner one.
- Whoever placed an asynchronous root is responsible for its exception: if `onFailed` ignores it, only `FaultCause` tells the reason.
- Roots waiting in the queue at session start and at a fault reset are removed without calling handlers.
- `OnBusyChanged` is an event without arguments; the current value is `IsBusy`. An asynchronous call from the idle notification makes the system busy at once; a subscriber reached later sees `true` — its idle comes after the new computation. Subscribers are cleared at session start — subscribe after session start.

---

## Edge cases

| Case | Behaviour |
|---|---|
| Enabled limit ≤ 0 | applied literally: interruption at the first check (the asset self-check reports it as an error in the editor) |
| Budget ≤ 0 | yield after every frame |
| A limit is exceeded | the root's chain is interrupted as a whole: error log, "limit exceeded" status, closed frames stay |
| Reaction without a signature | it is called; its requests are rejected with an error |
| Call from a reaction, a capsule or an outcome handler | asynchronous — the root goes to the end of the queue; synchronous — `false` |
| `RunImmediate` in the same frame after `RunQueued` from an idle orchestrator | `false`: the orchestrator is busy from the asynchronous call on |
| Exception of the `onLog` handler of a synchronous call | goes to the caller; the root is computed by then |
| Slot reset while a running preview root is paused | not rejected, but spoils the preview result — the caller is responsible |
