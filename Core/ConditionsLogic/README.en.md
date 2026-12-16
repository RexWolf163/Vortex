# ConditionsLogic (Core)

**Namespace:** `Vortex.Core.ConditionsLogic.*`
**Assembly:** `ru.vortex.core.conditionslogic` (`noEngineReferences: true` — Unity API cannot get into the assembly)

## Purpose

Condition-checking logic: an atomic condition, condition groups with fold schemes and subscription policies, the fold of a composite condition (gate), and an observation point for the check. Domain-neutral: what a condition checks and whom its subscriptions wake up is decided by the subclass.

This is a **stateless model package**: no bus, controller, config or presets. Condition storage (serialization, inspector) lives in the Unity layer (`ru.vortex.unity.conditionslogic`, see its README) or in any plain C# list.

- Condition: `Check()` + subscriptions `InitListeners()` / `DisposeListeners()`
- Three group schemes: lazy AND without regression tracking, strict AND/OR, one-shot AND/OR without subscriptions
- Composite condition fold: OR / NOT(NOR) / XOR / AND
- Observation hook over the check tree (for monitors and debugging)

## Dependencies

None — `System.*` only.

## Model

```
ConditionLogic (abstract)                ← a single condition
├── Check() : bool
├── InitListeners()
└── DisposeListeners()

ConditionsGroup (abstract)               ← a group held by an owner
├── Conditions : IReadOnlyList<ConditionLogic>   (storage — in the subclass)
├── Check() : bool
├── OneShotGroup                         ← AND/OR, no subscriptions
└── ReactiveConditionsGroup              ← DisposeListeners(), InitAllListeners()
    ├── LazyAndGroup                     ← lazy AND without regression tracking
    └── StrictGroup                      ← AND/OR, whole chain, subscribes to all

GroupMode     { And, Or }                ← group fold
ConditionMode { Or, Not, Xor, And }      ← gate fold (do not reorder values)

ConditionsFold (static)                  ← Gate / ShortCircuit / Full
ConditionsTrace (static) + IConditionsObserver   ← observation hook
```

## Group Schemes

| Scheme | Check | Subscriptions | Empty group |
|---|---|---|---|
| `LazyAndGroup` | AND left to right up to the first `false` (the "blocker") | Blocker only; each condition's subscriptions are removed before it is checked, and those of conditions right of the blocker are removed without a check (the blocker may have moved left) | `true` |
| `StrictGroup` | AND or OR over the **whole** chain — every condition is checked even when the answer is already known | **All** conditions after every check; kept until the owner calls `DisposeListeners()`, including when the group is met | `true` |
| `OneShotGroup` | AND or OR with short-circuit | **None** — `InitListeners()` is never called | `true` |

An empty group is met in any mode: "no conditions — no restrictions".

### Lazy AND without regression tracking (`LazyAndGroup`)

Exactly one subscription is active at any moment — on the blocker. When it opens, its subscription wakes the owner; the re-check moves the subscription to the next blocker. Hence:
- **atomicity** — one subscription at a time;
- **determinism** — the blocker is unambiguous (leftmost);
- **no regression tracking** — already met conditions are not listened to. If such a condition becomes false again, only the next check woken by something else (usually the blocker) will notice.

To track met conditions turning false — use `StrictGroup`.

### Strict group (`StrictGroup`)

Catches a change in **any** condition, including a met one turning false, at the cost of subscribing to all. Checking the whole chain also gives the observer every condition's result (lazy schemes leave conditions after the deciding one unchecked).

### One-shot group (`OneShotGroup`)

Checked strictly on an external signal — when the owner calls `Check()` itself (filling a shop window, picking a line, launching a minigame). There is no tracking.

### Subscriptions outside the scheme

`ReactiveConditionsGroup.InitAllListeners()` subscribes all conditions regardless of the scheme (each one's previous subscriptions are removed first) — for an owner that temporarily needs to track any change. `DisposeListeners()` removes all conditions' subscriptions — called by the owner when the group is no longer tracked.

## Gate Fold (`ConditionsFold.Gate`)

A composite condition (gate) is itself a `ConditionLogic` and lives inside a group or another gate. The fold short-circuits; an empty set is treated **logically**:

| Mode | True when | Empty set |
|---|---|---|
| `Or` | any is true | `false` |
| `Not` | none is true (NOR) | `true` |
| `Xor` | exactly one is true | `false` |
| `And` | all are true | `true` |

A gate subscribes to all its children (the answer can change from any of them); for the group the gate is a single condition, so the group's scheme is unaffected. The gate implementation with storage is `LogicGateCondition` in the Unity layer.

`ConditionsFold.ShortCircuit` and `ConditionsFold.Full` are the group folds by `GroupMode` (short-circuit and whole chain); the group schemes use them internally.

## Observation (`ConditionsTrace`)

Every scheme checks a nested condition only through `ConditionsTrace.CheckAt(conditions, index)`. If `ConditionsTrace.Observer` is set, it receives paired `Enter(index)` … `Exit(result)` calls across the whole tree (gates inside groups produce nested pairs).

- There is one observer per application. The owner of a check sets it for the duration of that check and clears it afterwards; the package never sets it.
- Without an observer, `CheckAt` is just `Check()`.
- A custom composite condition (gate-like) must check its children through `CheckAt`, otherwise the observer will not see its subtree.

## Usage

```csharp
// A condition (the domain level decides whom to wake)
public class LevelReached : ConditionLogic
{
    private bool _subscribed;

    public override bool Check() => Player.Level >= 10;

    // Owner.Recheck — the owner's re-check entry point (for quests — QuestController.CheckQuestStartConditions)
    public override void InitListeners()
    {
        DisposeListeners();
        Player.OnLevelUp += Owner.Recheck;
        _subscribed = true;
    }

    // Only its own subscription is removed: Owner.Recheck is a delegate shared by all instances
    public override void DisposeListeners()
    {
        if (!_subscribed)
            return;
        Player.OnLevelUp -= Owner.Recheck;
        _subscribed = false;
    }
}

// A group in plain C#: storage is any list
public class Requirements : StrictGroup
{
    private readonly List<ConditionLogic> _conditions = new();
    public override GroupMode Mode => GroupMode.And;
    public override IReadOnlyList<ConditionLogic> Conditions => _conditions;
}
```

In Unity, ready-made serializable groups and the gate are in `ru.vortex.unity.conditionslogic`.

## Contract

- `ConditionLogic.Check()` is synchronous and side-effect free. `DisposeListeners()` with no subscriptions is a no-op: schemes call it on unsubscribed conditions too. If the handler is shared by several instances (a static method, a shared source), the condition must remember its own subscription — an unconditional `-=` would remove another instance's subscription to the same event.
- Whom a condition's subscriptions wake is decided by the subclass; the package never re-checks on its own.
- Group schemes' `Check()` is `sealed`: the scheme is fixed by the type, a subclass only provides storage (and `Mode`).
- The order of `Conditions` is the check order.

## Constraints

- Single-threaded, synchronous; no async conditions.
- `null` entries are not skipped — `NullReferenceException` on check.
- An exception from `Check()` is not caught: the observer's `Enter/Exit` pair stays open — the observer's owner closes its own context (e.g. in `finally`).

## Edge Cases

| Situation | Behavior |
|---|---|
| Empty group (any scheme, any mode) | `true` |
| Empty gate | By mode logic: `Or`/`Xor` — `false`, `Not`/`And` — `true` |
| `LazyAndGroup`: a met condition becomes false again | Not noticed until the next check woken by another condition |
| `StrictGroup`: group is met | All conditions' subscriptions stay until the owner calls `DisposeListeners()` |
| `OneShotGroup` in a reactive scenario | No subscriptions; no reaction — checked only on call |
| Gate inside a `OneShotGroup` | Its `InitListeners()` is never called — no subscriptions |
