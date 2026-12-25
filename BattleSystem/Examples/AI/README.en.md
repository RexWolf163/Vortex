# AI (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.AI` (`.Abstractions`, `.Bus`, `.Conditions`, `.Logics`, `.Model`, `.Settings`)
**Assembly:** `ru.vortex.battle.examples.ai`
**Platform:** Unity (project layer sample)
**Status:** sample

---

## Purpose

Pawn AI: plays for the sides that are given to it. It decides by the forecasts and trials of abilities, so it sees the same numbers as the player.

Features:

- **AI list** — rows of "conditions — weight — AI"; a mob takes one of the suitable rows on its first turn and keeps it until the end of the battle
- **Own list** — a character may have its own list instead of the common one
- **Usual AI** (`UsualAi`) — heals, hits, buffs; the settings define the role
- **Battle conditions** — the class of the acting pawn, the level of the player's pawns
- **Wait lock** (`AiBus.WaitLock`) — the battle view asks the AI to wait
- **Extension** — your own AIs and conditions as heirs

Outside the package:

- Forecasts and trials — [AbilityLogics](../AbilityLogics/README.en.md)
- The turn queue — [TurnFlow](../TurnFlow/README.en.md)
- Displaying the AI turn — the battle view

---

## Dependencies

- `ru.vortex.battle.examples.battle`, `ru.vortex.battle.examples.pawn` — the battle, the turn, the pawn
- `ru.vortex.battle.examples.abilitylogics`, `ru.vortex.battle.examples.combatmath` — forecasts, trials, number keys
- `ru.vortex.battle.examples.character`, `ru.vortex.battle.examples.characterbattle` — classes and the AI list in the character preset
- `ru.vortex.battle.examples.vocabulary`, `ru.vortex.battle.traits`, `ru.vortex.battle.impactrules`, `ru.vortex.core.impactwave`
- `ru.vortex.core.conditionslogic`, `ru.vortex.unity.conditionslogic` — row conditions
- `ru.vortex.sdk.game.core` — the game timer of the pause
- `ru.vortex.database`, `ru.vortex.unity.database`, `ru.vortex.unity.datatests.selfcheck`, `ru.vortex.unity.editortools`, `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`, `UniTask`

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines.

**Required setup** — in `BattleSystemBattleSettings`:

- `BattleAiSettings` — among the extensions of the battle settings;
- `SelectedAi` — in the list of pawn extensions (`pawnExtensions`).

---

## Usage

The package starts by itself. The sides, the pause and the common list are set in `BattleAiSettings`. A character's own list is the `CharacterAiList` extension in its preset.

The battle view asks the AI to wait:

```csharp
AiBus.WaitLock.Lock(this);             // until the view has caught up with the battle
AiBus.WaitLock.Unlock(this);           // and always on disable
```

Finding out whether the AI plays for a side:

```csharp
var isAi = BattleBus.GetExtension<BattleAiSettings>()?.IsControlled(BattleBus.CurrentTurn.Side) ?? false;
```

Your own AI — the first ability that has someone to hit:

```csharp
[Serializable, Preserve]
public sealed class SimpleAi : PawnAi
{
    public override string Description => "Takes the first ability that has a target among enemies";

    public override async UniTask<AiDecision> Decide(AiSituation situation)
    {
        foreach (var forecast in situation.Forecasts)
        {
            if (!forecast.Answer.IsAllowed)
                continue;
            foreach (var enemy in situation.Enemies)
            {
                var trial = await situation.RunTrial(forecast, new[] { enemy });
                if (trial.Answer.IsAllowed)
                    return AiDecision.Use(trial);
            }
        }

        return AiDecision.EndTurn("nobody to hit");
    }
}
```

Your own row condition:

```csharp
[Serializable, Preserve]
public sealed class PawnLevelCondition : BattleCondition
{
    [SerializeField, Min(1)] private int from = 1;

    protected override string GetLabel() => $"Pawn level from {from}";
    protected override bool Check(ExamplePawn pawn) => pawn.Level >= from;
}
```

---

## Architecture

```
AiBus                                — the wait lock
PawnAi → UsualAi                     — the choice rule and the usual AI
AiSituation, AiDecision              — the situation with trials and the decision
BattleCondition                      — the base of battle conditions
  PawnClassCondition                 — the class of the acting pawn
  PlayerLevelCondition               — the level of the player's pawns: average or highest
AiList, AiRow (data)                 — a list of rows: key, weight, conditions, AI
SelectedAi                           — the key of the row the pawn got; saved with the battle
BattleAiSettings                     — an extension of the battle settings
CharacterAiList                      — a character preset extension: its own list
Controllers (internal)               — the AI turn, the row choice, trials
```

---

## Contract

### AI turn

1. A pawn of a side under the AI starts its turn — the AI waits for the forecasts of its abilities.
2. The forecasts are ready — it keeps a pause in game time: the pause stands still while the game is paused.
3. It asks the AI for a decision. Options are compared by trials, one per raise of the preview flag.
4. It waits until the wait lock is free, then launches the ability or ends the turn.
5. After an ability the forecasts are recalculated, and everything repeats.

- A new recalculation, the end of the turn and leaving the "battle" state break the current step: its decision is not applied.
- The preview flag is raised while a trial runs. Battle operations called from outside (victory, exile) are rejected in these frames: repeat them when the flag is lowered.
- The lock does not stop an ability that is already launched, and the AI goes on thinking under the lock. An abandoned lock stops the battle.
- An exception in the AI turn moves the battle to "Fault".

### Choosing a row

- The conditions of the rows are checked; among the suitable ones, one battle die is rolled for the sum of weights.
- The pawn keeps the key of the row it got (`SelectedAi`): it is saved with the battle.
- An own list replaces the common one completely. If no row is suitable, the battle goes to "Fault", so leave one row without conditions.
- Renaming a key makes games saved in the middle of a battle impossible to continue.

### Usual AI

The order of `UsualAi` decisions:

1. **Urgent healing** — allies whose health is below the threshold; among healing abilities — the one that gives more per unit of price.
2. **Healing without loss** — if the setting says "before others".
3. **The first useful ability**, from expensive to cheap:
   - a hit — the first enemy class in the order, and in it the target with the largest share of health taken;
   - healing — if nobody healed hits the health maximum;
   - buffs — if there is a target without this buff; buffs from the unconditional list do not wait for a target;
   - other — if the trial has shown that the ability changes something.
4. Nothing useful — the end of the turn.

The price is mana and health together; charges do not count. On a tie the first one wins: an ability by the pawn's order, a target by the order in the composition.

### Heirs

- `PawnAi` only decides: it does not launch abilities, end the turn or touch the preview flag. One object serves all pawns of the row, so it keeps no state. It awaits only trials and lets the cancellation exception through.
- `BattleCondition` is checked once, during the pawn's turn. A check outside a turn throws: do not put such conditions in quest lists, even though the menu shows them.
- Both need their own `[Serializable]`, a parameterless constructor and `[Preserve]`; moving and renaming only with `[MovedFrom]`.

### Settings

`BattleAiSettings`:

| Field | Rule | Default |
|---|---|---|
| `sides` | sides under the AI: 0 — the player, 1 — the enemy; no repeats | 1 |
| `pauseSeconds` | the pause before each action, not less than 0 | 0.6 |
| `commonList` | the common list, not empty | empty |

A list row:

| Field | Rule | Default |
|---|---|---|
| `key` | not empty, not repeated in the list | — |
| `weight` | from 1; the sum of weights in a list is not more than 255 | 100 |
| `conditions` | empty — always suitable | empty |
| `ai` | required | `UsualAi` |

`UsualAi`:

| Field | Meaning | Default |
|---|---|---|
| `attackOrder` | whom to hit first — classes in order; the rest go after | `Heal`, `Mage`, `Trikster` |
| `healOrder` | whom to heal and buff first | empty |
| `healthThreshold` | the urgent healing threshold, % | 30 |
| `fullHeal` | healing without loss: in the common order or before others | in the common order |
| `repeatedBuffs` | buffs applied even if they already hang on the target | empty |

### Checks

Self-checks (**Self Checks**): the sides and the pause; `SelectedAi` is among pawn extensions; the list is not empty, keys are not repeated, the sum of weights is within the limit; a row has a key, a weight, conditions and an AI; the threshold, classes and buffs of `UsualAi`; the limits of conditions.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| No `BattleAiSettings` in the battle settings | exception on the first turn: the battle goes to "Fault" |
| No `SelectedAi` among pawn extensions | the battle goes to "Fault" on the mob's first turn |
| The list has no row with the remembered key | the battle goes to "Fault" |
| The battle has rejected a launch the trial allowed | error in the log, the turn ends |
| The pawn has no abilities | the turn ends |
| Someone else lowered the preview flag during a trial | the battle goes to "Fault" |
