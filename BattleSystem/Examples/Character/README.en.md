# Character (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.Character` (`.Abstractions`, `.Controllers`, `.Logics`, `.Model`, `.Presets`, `.Settings`)
**Assembly:** `ru.vortex.battle.examples.character`
**Platform:** Unity (project layer sample)
**Status:** sample

---

## Purpose

A character outside a battle: its definition in the database, current level, characteristics and abilities at that level. One definition serves all characters of that kind, heroes and mobs.

Features:

- **Character preset** — the class, the growth of six characteristics, the basic attack, other abilities with the levels they open at
- **Characteristics by level** — calculated by the growth formula from a settings slot
- **Open abilities** — at the current level
- **Innate traits and start buffs** — lists shared by all characters
- **Preset extensions** — data of other packages in the character preset
- **Saving** — the Id, the definition guid and the level
- **Inspector preview** — characteristics and abilities at a picked level

Outside the package:

- Experience, the squad and evolution — [Squad](../Squad/README.en.md)
- Taking part in a battle — [Character battle](../CharacterBattle/README.en.md)
- The meaning of a class: the package keeps only its key

---

## Dependencies

- `ru.vortex.battle.traits`, `ru.vortex.battle.impactrules` — definitions of abilities, buffs and traits, fixed point, finding the settings asset
- `ru.vortex.battle.examples.vocabulary` — characteristic keys
- `ru.vortex.database`, `ru.vortex.unity.database` — database records and picking them in the inspector
- `ru.vortex.unity.CoreAssetsSystem` — auto-creation of the settings asset
- `ru.vortex.unity.datatests.selfcheck`, `ru.vortex.unity.editortools`, `ru.vortex.unity.extensions`, `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines.

---

## Usage

Presets: **Create → Database → Battle → Character** and **Create → Database → Battle → Innate Trait**. A character record is always Singleton.

Creating a character, reading its numbers, changing the level:

```csharp
var character = ExampleCharacterController.Create(definitionGuid, level: 3);
if (character == null)
    return;                                                            // the reason is in the log

var attack = character.GetCharacteristic(ExampleParameterKeys.Attack) / 100;   // the answer is ×100
foreach (var abilityGuid in character.GetOpenAbilities())              // the first one is the basic attack
    Show(abilityGuid);

character.SetLevel(4);                                                 // lowering is allowed too; Level subscribers are notified
```

After a game is loaded — before the first use:

```csharp
if (!character.Restore())
    Drop(character);                                                   // the definition is no longer in the database
```

A custom growth formula:

```csharp
[Serializable, Preserve]
public sealed class SquareGrowth : GrowthFormula
{
    public override string Description => "Value = K + bonus × (level − 1)², rounded down";

    public override long Calculate(int k, float bonus, int level) =>
        (long)Math.Floor(k + (decimal)bonus * (level - 1) * (level - 1));     // decimal keeps the bonus fraction
}
```

Your own data in the character preset:

```csharp
[Serializable, Preserve]
public sealed class VoiceExtension : CharacterPresetExtension
{
    [SerializeField] private string voiceKey;

    public override string Description => "The character's voice";
    public string VoiceKey => voiceKey;
}

var voice = character.Definition.GetExtension<VoiceExtension>()?.VoiceKey;    // null — no such extension
```

---

## Architecture

```
ExampleCharacterController           — operations: create, level, restore, characteristic, abilities
ExampleCharacter                     — a character: Id, definition guid, level; saved
ExampleCharacterDefinition           — a definition: the working copy of the preset in the database
ExampleCharacterPreset               — the character preset, its self-check and preview
InnateTraitPreset, InnateTraitDefinition — an innate trait
CharacterComposition, CharacterAbility — the preset composition: growth, abilities, extensions
GrowthFormula → LinearGrowthFormula  — the growth formula and the built-in implementation
CharacterPresetExtension             — the base of preset extensions
BattleSystemCharacterSettings        — the settings asset
Controllers (internal)               — characteristic calculation, access to settings
```

---

## Contract

### Character

- Only the operations of the package write the level, under the owner key. The lowest level is 1; there is no upper limit here.
- A character does not store its characteristics and open abilities: they are calculated from the current level on every call.
- A loaded character is usable only after `Restore`. Before that `Definition` throws. Restoring does not notify level subscribers: read the level again after loading.
- The type name `ExampleCharacter`, its namespace, assembly and the names `Id`, `DefinitionGuid`, `Level` are the save format: do not change them.
- `Create` and `Restore` search the database for the definition: it must be loaded, and they are not meant to be called every frame.

### Characteristics

| Characteristic | Key | Lowest value |
|---|---|---|
| Health | `hp.max` | 1 |
| Mana | `mana.max` | 0 |
| Attack | `attack` | 0 |
| Ability power | `ability` | 0 |
| Luck | `luck` | 0 |
| Speed | `speed` | 0 |

- Each has K and a bonus per level. The built-in formula: `K + floor(bonus × (level − 1))`.
- Health is also multiplied by the health coefficient from the settings.
- The formula answers in whole units. An answer below the lowest value is an exception.

### Abilities

- The basic attack is required and open from the first level. It is always first in the lists.
- An ability listed twice appears in the list twice.

### Preset extensions

The package only stores them and returns them by exact type. A `CharacterPresetExtension` heir:

- has its own `[Serializable]`, a parameterless constructor, `[Preserve]` for IL2CPP;
- appears in a preset at most once per type;
- is deep-copied: `ReadOnlyCollection`, delegates, events, `AnimationCurve` and `Gradient` are not allowed in fields;
- is moved and renamed only with `[MovedFrom]`.

### Settings

The `BattleSystemCharacterSettings` asset; the editor creates it in `Resources/Settings` by itself.

| Field | Rule | Default |
|---|---|---|
| `classes` | a non-empty list without empty strings and repeats; case-sensitive | `Soldier`, `Guardian`, `Trikster`, `Support`, `Heal`, `Mage` |
| `growthFormula` | required | `LinearGrowthFormula` |
| `healthCoefficient` | how much health one unit of the characteristic gives; not less than 1 | 4 |
| `innateTraits` | innate traits of all characters; without empty strings and repeats | empty |
| `startBuffs` | buffs everyone starts a battle with; without empty strings and repeats. A buff that gets its strength from an ability does not fit: the battle would stop at the start | empty |

### Checks

| Where | What is checked |
|---|---|
| preset self-check, under the fields and in **Self Checks** | the record is Singleton; the class is in the settings; the data reaches the working copy; the growth is not below the allowed value; abilities are set and exist in the database; extensions are not repeated |
| settings asset self-check | there is one asset; the rules of the table above |
| Data Tests **Battle** ([DataTests](../DataTests/README.en.md)) | the character's basic attack has exactly one basic attack hit |

---

## Limitations

- A class renamed in the settings has to be picked in the presets again.
- The self-check looks for abilities in the database loaded into memory: it may not see one that has just been created.
- The level from a save is not checked.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| The level is below 1 | `Create` — `null`, `SetLevel` — `false` and the previous level; error in the log |
| The definition is not in the database | `Create` — `null`, `Restore` — `false`; error in the log |
| The level is the same | `true`, no notification |
| The key is not one of the six characteristics | exception |
| No settings asset, no growth formula, or the coefficient is below 1 | error in the log and an exception |
| A characteristic does not fit into the number | exception |
