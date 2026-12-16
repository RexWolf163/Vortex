# ConditionsLogic (Unity)

**Namespace:** `Vortex.Unity.ConditionsLogic.Model`
**Assembly:** `ru.vortex.unity.conditionslogic`

## Purpose

Unity layer over Core `ConditionsLogic`: serializable condition groups and a composite condition (gate) configured in the inspector via `[SerializeReference]`, plus a base for domain conditions with an inspector label. Scheme, fold, subscription and observation logic is described in the Core README (`Vortex/Core/ConditionsLogic/README.en.md`); this package only adds storage and presentation.

## Dependencies

- `ru.vortex.core.conditionslogic` — `ConditionLogic`, group schemes, `ConditionsFold`, `GroupMode`, `ConditionMode`
- **Odin Inspector** — inspector attributes

## Condition Hierarchy

```
ConditionLogic                  Core   Check / InitListeners / DisposeListeners
└─ UnityConditionLogic          Unity  type label in the inspector
   ├─ LogicGateCondition        Unity  composite condition
   ├─ QuestConditionLogic       SDK    quest abstraction level (INV-7 contract)
   └─ other domain conditions   SDK+
```

Domain conditions derive from `UnityConditionLogic` (or their own domain level above it): this way a list element always has a label in the inspector, and the list does not collapse for conditions without fields.

## Components

| Class | Base (Core) | Purpose |
|---|---|---|
| `UnityConditionLogic` | `ConditionLogic` | Base for domain conditions: inspector label is the type name; a subclass may override `GetLabel()` |
| `LogicGateCondition` | `UnityConditionLogic` | Composite condition: `mode : ConditionMode` (OR / NOT=NOR / XOR / AND) + nested `conditions`. Fold — `ConditionsFold.Gate`; subscribes to all children. Nests into groups and other gates |
| `LazyAndConditions` | `LazyAndGroup` | Group with lazy AND without regression tracking: only the first unmet condition is subscribed |
| `StrictConditions` | `StrictGroup` | AND/OR group (`mode`) checking the whole chain and subscribing to all conditions |
| `OneShotConditions` | `OneShotGroup` | AND/OR group (`mode`) without subscriptions — checked only when the owner calls it |

Group fields: `name` (organizational name, does not affect logic), `mode` (strict and one-shot only), `conditions` (`[SerializeReference] ConditionLogic[]`). Public access is read-only: `Name`, `Mode`, `Conditions`.

## Usage

```csharp
// Reactive block: the switcher is on while all conditions are met; also catches regressions
[SerializeField] private StrictConditions conditions = new();

private void OnEnable()  { Refresh(); }           // Check() subscribes all conditions
private void OnDisable() { conditions.DisposeListeners(); }
private void Refresh()   { switcher.Set(conditions.Check() ? SwitcherState.On : SwitcherState.Off); }
// Refresh is called from the re-check point that the conditions' subscriptions wake
```

```csharp
// One-shot check: a shop item block, AND between groups — at the owner
[SerializeField] private OneShotConditions[] groups = new OneShotConditions[0];

public bool IsOpen() => groups.All(g => g.Check());
```

A gate inside a group — e.g. "quest A is complete AND (has item X OR won the minigame)":
`LazyAndConditions{ [ QuestCompleted(A), LogicGateCondition{ Or, [ HasItem(X), WonMiniGame ] } ] }`.

## Contract

- Condition storage is a fresh array per instance (`new ConditionLogic[0]`), not `Array.Empty<>()`: a shared instance under `[SerializeReference]` aliases groups (Odin shows "Reference to …").
- Serialized field names (`name`, `mode`, `conditions`) are part of the asset format; renaming breaks existing data.
- Do not reorder `ConditionMode` values — the gate mode is serialized as a number.

## Edge Cases

| Situation | Behavior |
|---|---|
| Empty group | Met (any scheme, any mode) |
| Empty gate | By mode logic: `Or`/`Xor` — `false`, `Not`/`And` — `true` |
| `null` in `conditions` | `NullReferenceException` on check — remove the empty slot in the inspector |
| A field-less condition in a list | Shown with its type label (`UnityConditionLogic`); a condition deriving from `ConditionLogic` directly has no label |
