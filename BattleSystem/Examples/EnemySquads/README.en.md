# Enemy squads (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.EnemySquads` (`.Controllers`, `.Model`, `.Settings`)
**Assembly:** `ru.vortex.battle.examples.enemysquads`
**Platform:** Unity (project layer sample)
**Status:** sample

---

## Purpose

Enemy squads: a key and a list of "character — level" in a settings asset. The package builds a ready side for a battle by the key.

Outside the package:

- Launching the battle and picking the squad
- Character definitions — [Character](../Character/README.en.md)
- Places on the field: the settings keep only the order of members

---

## Dependencies

- `ru.vortex.battle.examples.battle` — the battle participant, the limit of pawns per side
- `ru.vortex.battle.examples.character`, `ru.vortex.battle.examples.characterbattle` — a character and a mob participant made from it
- `ru.vortex.battle.impactrules` — finding the settings asset
- `ru.vortex.database`, `ru.vortex.unity.database` — character definitions and picking them in the inspector
- `ru.vortex.unity.CoreAssetsSystem` — auto-creation of the settings asset
- `ru.vortex.unity.datatests.selfcheck`, `ru.vortex.unity.editortools`, `ru.vortex.logger`, `ru.vortex.system`

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines.

---

## Usage

```csharp
var enemies = EnemySquadController.CreateSide("wolves");
if (enemies == null)
    return;                                            // no such squad or it is not built: the reason is in the log
var setup = new BattleSetup(players, enemies);
```

The database must be loaded by then.

---

## Architecture

```
EnemySquadController               — the enemy side by the squad key
EnemySquad, EnemySquadMember (internal) — a squad: a key and members; a member: a character and a level
BattleSystemEnemySquadsSettings    — the settings asset: the list of squads and the self-check
```

---

## Contract

- Members go in the order of the settings. Every call creates the characters anew.
- All members are mobs: the battle result is not handed to them.
- Mob numbers start from 1 and tell mobs apart only inside the squad. A mob of the same character on the other side may have the same number.
- A side is never incomplete: if one member is not created, the answer is `null`.

### Settings

The `BattleSystemEnemySquadsSettings` asset; the editor creates it in `Resources/Settings` by itself.

| Field | Rule | Default |
|---|---|---|
| `key` | not empty, not repeated; case-sensitive | — |
| `members` | from 1 to the limit of pawns per side in the battle settings | empty |
| `character` | the character definition exists in the database | — |
| `level` | not less than 1 | 1 |

### Checks

The asset self-check (**Self Checks**): there is one asset in the `Resources` folders, and the rules of the table above are met.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| There is no squad with this key | `null`, error in the log |
| The squad has no members | `null`, error in the log |
| The character definition is not in the database or the level is below 1 | `null`, error in the log with the member number |
| A key is repeated | the first squad is taken |
| There is no settings asset or there are several | exception |
