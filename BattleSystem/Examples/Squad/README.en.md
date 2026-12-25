# Squad (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.Squad` (`.Abstractions`, `.Controllers`, `.Logics`, `.Model`, `.Quests`, `.Settings`)
**Assemblies:** `ru.vortex.battle.examples.squad`; `ru.vortex.battle.examples.squad.datatests` — the data check (editor only)
**Platform:** Unity (project layer sample)
**Status:** sample

---

## Purpose

The player's squad: which heroes there are, how much experience they have and what they become next. The squad is a part of the game data and is saved with it.

Features:

- **Giving a hero** — from code or with the quest logic `AddPawnForPlayer`
- **Experience** — the level grows by a formula from a settings slot, up to the limit of the stage
- **Evolution** — a hero becomes its next stage: the conditions and the price in items are set in the character preset
- **Quest condition** `SquadHeroCondition` — the squad has a hero not below the given stage and level
- **A hero in a loaded battle** — the squad finds it for a battle that is built from a save
- **The squad data check («Отряд»)** — a loop in stages and the save point after a hero is given in a quest

Outside the package:

- Who goes to battle: the squad does not store the choice
- Experience for a battle: given by whoever processes the result
- Characteristics and abilities — [Character](../Character/README.en.md)
- The player's inventory — anyone who answers the `TradingInventory` request, for example [Player inventory](../PlayerInventory/README.en.md)

---

## Dependencies

- `ru.vortex.battle.examples.character`, `ru.vortex.battle.examples.characterbattle`, `ru.vortex.battle.examples.battle` — the character, the battle participant, finding participants when a battle is loaded
- `ru.vortex.battle.impactrules` — finding the settings asset
- `ru.vortex.sdk.game.core`, `ru.vortex.core.complexmodel`, `ru.vortex.save` — game data and saving
- `ru.vortex.sdk.game.quests` — the quest logic and condition
- `ru.vortex.core.conditionslogic`, `ru.vortex.unity.conditionslogic` — evolution conditions
- `ru.vortex.sdk.inventorysystem`, `ru.vortex.sdk.itemssystem`, `ru.vortex.sdk.shopsystem` — the evolution price
- `ru.vortex.database`, `ru.vortex.unity.database`, `ru.vortex.unity.CoreAssetsSystem`, `ru.vortex.unity.datatests.selfcheck`, `ru.vortex.unity.editortools`, `ru.vortex.unity.extensions`, `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`, `UniTask`

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE`, `USING_VORTEX_BATTLE_IMPACTS`, `USING_VORTEX_QUESTS`, `USING_VORTEX_ITEMS` and `USING_VORTEX_SHOP` defines. The squad data check also needs `USING_NANINOVELL`: it looks for script launching logics in quests.

The package starts by itself: before the scene is loaded it subscribes to game state changes and registers the hero search in the battle.

---

## Usage

A character can be a hero if its preset has the `HeroStage` extension:

| `HeroStage` field | Meaning |
|---|---|
| `maxLevel` | the level limit at this stage; experience keeps accumulating |
| `nextStage` | what the hero becomes; empty — the stage is the last one |
| `conditions` | when evolution is available; no conditions — always |
| `price` | items and amounts; empty — free |

```csharp
SquadController.AddHero(definitionGuid);                               // false — the reason is in the log

foreach (var hero in SquadController.Heroes)
{
    SquadController.AddExperience(hero, 120);
    if (SquadController.CanEvolve(hero))
        SquadController.Evolve(hero);                                  // the price is paid, the character is the new stage, level 1
}

SquadController.OnEvolved += (hero, previous, experience) => { };      // the subscriber decides what to carry over
```

Giving a hero in a quest: the "Add pawn for player" logic, a `SavePoint` right after it, then the script.

---

## Architecture

```
SquadController                       — heroes, giving, experience, evolution, the OnEvolved event
SquadHero                             — a hero: the character and experience; saved
HeroStage                             — a character preset extension: the hero stage
ExperienceFormula → SteppedExperienceFormula — the experience formula and the built-in implementation
BattleSystemSquadSettings             — the settings asset: the experience formula
Quests
  AddPawnForPlayer                    — a quest logic: give a hero
  SquadHeroCondition                  — a condition: the hero is in the squad
Controllers (internal)                — the hero's stages, the evolution price, finding a hero for a battle
DataTests                             — the squad data check, its own assembly
```

---

## Contract

### Squad

- The squad restores loaded heroes when the game goes to `Play`, always before `GameController.OnLoadGame`. So loading subscribers, for example quests, can read heroes whatever the order of subscription. Do not read heroes before `OnLoadGame`.
- A new game and loading create a new list. Do not keep references to the list and heroes between games: an operation with an outdated reference throws.
- One hero is given once. The same hero at another stage is still the same hero.
- A hero whose definition was removed from the database drops out of the squad on loading, with an error in the log.
- Every change is followed by the common game data event (`GameController.CallUpdateEvent`). The character itself notifies about its level.

### Experience

- The formula says how much experience in total a level needs. The answer grows strictly with the level, otherwise giving experience throws.
- The level rises at once by as much as the experience allows, but not above the stage limit. It never goes down.
- The built-in formula: moving to level N costs `basis + step × (N − 1)`, the costs are added up.

### Evolution

- The order: checking the conditions and the price → the new character → payment → replacement → `OnEvolved`.
- The `SquadHero` entry stays the same, the character changes; the level is 1 again, the experience is 0.
- The inventory notifies about the payment while the hero is still the previous one. Do not call squad operations from these events.
- Heroes do not evolve during a battle: a battle loaded from a save will not find the previous character in the squad and will not hand it the result.

### Quests

- `AddPawnForPlayer`: the hero is already in the squad — error in the log, the quest goes on; the hero cannot be given — exception, the quest ends with an error.
- `SquadHeroCondition` also accepts stages above the given one. The level is compared at the current stage. Outside a game and while loading the condition is not met.

### Settings

The `BattleSystemSquadSettings` asset; the editor creates it in `Resources/Settings` by itself.

| Field | Rule | Default |
|---|---|---|
| `experienceFormula` | required | `SteppedExperienceFormula` |
| `basis` | not less than 1 | 100 |
| `step` | not less than 0 | 50 |

### Checks

| Where | What is checked |
|---|---|
| self-checks (**Self Checks**) | the stage: level limit, next stage, conditions, price; the settings; the character in the quest logic and condition is picked and can be a hero |
| Data Tests, the squad check («Отряд») | stage references do not form a loop; after a hero is given, a `SavePoint` with its own key stands before the script |

---

## Edge cases

| Situation | Behaviour |
|---|---|
| The character preset has no `HeroStage` | the hero is not given, error in the log |
| The amount of experience is below 1 | `false`, error in the log |
| Evolution is not available | `false`, the price is untouched, the reason is in the log |
| Nobody has answered the inventory request | evolution with a price is not available, error in the log |
| The stages form a loop | exception |
| `HeroStage` was removed from the hero's preset | exception on experience and evolution |
