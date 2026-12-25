# Character battle (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.CharacterBattle`
**Assembly:** `ru.vortex.battle.examples.characterbattle`
**Platform:** Unity (project layer sample)
**Status:** sample

---

## Purpose

A battle participant made from a character (`CharacterParticipant`): turns the character's level, characteristics and abilities into pawn birth data. The character does not know about the battle, the battle does not know about the character.

Features:

- **Hero** — the battle recognises it by the character Id and finds it on loading from a save
- **Mob** — a nameless participant; one character can give several
- **Definition by pawn** — which character the pawn was born from

Outside the package:

- The composition of the sides — whoever launches the battle
- Finding a hero by guid when a battle is loaded — the owner of the characters ([Squad](../Squad/README.en.md))
- A reward for the battle — there is none here: the participant does not process the battle result

---

## Dependencies

- `ru.vortex.battle.examples.battle` — `IBattleParticipant`
- `ru.vortex.battle.examples.character` — the character, innate traits and start buffs
- `ru.vortex.battle.examples.pawn`, `ru.vortex.battle.examples.vocabulary` — pawn birth data, parameter keys
- `ru.vortex.battle.impactrules`, `ru.vortex.database`, `ru.vortex.extensions`, `ru.vortex.system`

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines.

---

## Usage

```csharp
var players = heroes.Select(hero => CharacterParticipant.CreateHero(hero)).ToArray();
var enemies = new[] { CharacterParticipant.CreateMob(wolf, 1), CharacterParticipant.CreateMob(wolf, 2) };
var setup = new BattleSetup(players, enemies);
```

The name, portrait and other character data by pawn:

```csharp
var definition = CharacterParticipant.GetDefinition(pawn);     // for a hero, for a mob, and after loading a battle
```

---

## Contract

- A participant is created anew for every battle. The pawn is born with the level the character has at that moment: a level raised later does not affect it.
- The battle tells friends from enemies by the side in the composition, not by the choice "hero or mob".
- One hero is put into the composition once: the battle skips a participant with a repeated guid.
- Mobs of one definition must have different numbers on both sides. A repeat is not checked here.
- Instead of a name the pawn gets the definition guid, a mob gets `guid#number`. This string is seen in battle journals.

| Birth data | Where from |
|---|---|
| class, level | the character |
| `hp.max`, `mana.max`, `attack`, `ability`, `luck`, `speed` | characteristics at the current level |
| traits | in order: open abilities (the first is the basic attack), innate traits, start buffs |

---

## Edge cases

| Situation | Behaviour |
|---|---|
| No character is given | exception |
| A hero has no Id | exception: the character data is not loaded yet |
| The character is not restored after loading | exception when the birth data is built |
| The character definition is not in the database | `GetDefinition` throws |
