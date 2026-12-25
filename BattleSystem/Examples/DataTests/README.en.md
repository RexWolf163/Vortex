# DataTests (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.DataTests` (`.Parts`)
**Assembly:** `ru.vortex.battle.examples.datatests` (editor only)
**Platform:** Unity (project layer sample)
**Status:** sample

---

## Purpose

The battle data check for [DataTestsSystem](../../../Unity/DataTestsSystem/README.en.md). A single check — **Battle** — gathers the battle rules: abilities, buffs, characters and settings. The report groups findings by kind of problem.

What is checked:

- **Abilities** — a composition the battle would not accept, conditions above logics included; a limit on the number of uses
- **Buffs** — the composition: the duration and its reaction, repeated application, logics paired with their reactions (bleeding, health loss dampening), conditions above logics, who writes the strength, fields starting at zero
- **Characters** — exactly one basic attack hit in the basic attack
- **Damage types** — a type picked in any trait preset is in the combat math settings
- **Reactions** — their place in preset lists and the order of answering a hit
- **Settings** — the validator, key catalogues, launch step limit, act counters, combat math

Outside the package:

- Self-checks of presets and logics: the setup of each logic, empty slots, an empty newcomer check — shown by **Self Checks**
- The contents of the combat math element — the self-check of the battle settings asset
- Battles from scripts, names, descriptions and icons of battle records — the **Battle Game** check of the Battle UI package
- Hero stages and save points when a quest gives a hero — the squad check («Отряд») of the Squad package
- Fixing data: the check only reads assets

---

## Dependencies

- `ru.vortex.unity.datatests` — the check framework: `IDataCheck`, report, menu, excluded folders
- `ru.vortex.battle.examples.*` — `vocabulary`, `pawn`, `logicbase`, `battle`, `combatmath`, `abilitylogics`, `bufflogics`, `character`
- `ru.vortex.battle.impactrules`, `ru.vortex.battle.traits` — trait presets, logic lists, settings assets
- `ru.vortex.database`, `ru.vortex.unity.database` — the record database and presets
- `ru.vortex.unity.datatests.selfcheck` — the self-check of a damage type
- `ru.vortex.core.impactwave`, `ru.vortex.system`, `ru.vortex.unity.extensions`

Logic base, Combat math, Ability logics, Buff logics and Character open their internal types to this assembly (`InternalsVisibleTo`). The battle packages do not depend on DataTests.

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines.

---

## Usage

Menu **Tools/Vortex/Tests/Battle** or the Data Tests window, the **Battle** check. It has no settings of its own; Data Tests excluded folders apply to presets.

### Adding a rule

1. Create a class in `Parts` that implements `IBattleCheckPart`.
2. Declare the kinds of problems (`FindingCategory`) in `Problems`. Their Ids are unique across the whole section. `ok` and `no-settings-asset` are taken: these kinds are shared and must not be declared.
3. In `Run`, add findings with `BattleCheckRun.Add`. The normal result is `BattleCheckRun.Ok`.
4. Add an instance to the `Parts` list of the `BattleDataCheck` class.

```csharp
internal sealed class PawnExtensionsCheck : IBattleCheckPart
{
    private static readonly FindingCategory Empty = new("no-pawn-extensions", "No pawn extensions",
        FindingSeverity.Warning);

    public IReadOnlyList<FindingCategory> Problems { get; } = new[] { Empty };

    public void Run(BattleCheckRun run)
    {
        if (!run.TryLoadSettings<BattleSystemBattleSettings>(out var asset))
            return;

        var hasAny = asset.PawnExtensions.Count > 0;
        run.Add(BattleCheckRun.Locate(asset, nameof(asset.PawnExtensions)), nameof(asset.PawnExtensions),
            hasAny ? BattleCheckRun.Ok : Empty);
    }
}
```

`BattleCheckRun` gives a part everything it needs for a run:

| Operation | What it does |
|---|---|
| `FindPresets(types)` | paths of presets of the exact types, without excluded folders |
| `Load<T>(paths)` | loads presets one by one, shows progress, handles cancellation |
| `TryLoadSettings<T>(out asset)` | finds a settings asset by type; if there is none or several, adds the "no settings asset" finding itself |
| `Locate(asset, property)` | the location of a finding in a settings asset |
| `Add(location, target, category, details)` | adds a finding |

---

## Kinds of problems

The window shows the titles in Russian; they are given in parentheses.

| Kind | Severity | Condition | Rule |
|---|---|---|---|
| OK | ok | no violations | all |
| No settings asset («Нет ассета настроек») | error | the base, traits or battle settings asset is not found in the `Resources` folders, or there are several | all settings rules |
| Ability composed incorrectly («Способность собрана неверно») | error | the ability composition breaks battle rules; one finding per violation | `AbilityCompositionCheck` |
| Composition does not see the logic's target kind («Состав не видит вида цели логики») | error | a logic has a target kind field, but the kind does not get into the ability composition | `AbilityCompositionCheck` |
| Record database not reloaded («База записей не перечитана») | warning | a run in Play Mode: buffs are judged by the database the game has loaded | `AbilityCompositionCheck` |
| Buff composed incorrectly («Бафф собран неверно») | error | the buff composition breaks the rules of the [Buff logics](../BuffLogics/README.en.md) package; one finding per violation | `BuffCompositionCheck` |
| Damage type missing from the settings («Типа урона нет в настройках») | error | a trait preset uses a type that is not in the combat math list; one finding per field | `DamageTypeCheck` |
| Reaction answers no earlier than the hit result («Реакция отвечает не раньше итога удара») | warning | the priority of a hit reaction is not above the priority of the hit result | `HitReactionPriorityCheck` |
| Stacking strategy in the reaction list («Стратегия совмещения в списке реакций») | error | a `StackingStrategy` is in `Reactions` | `ReactionPlacementCheck` |
| Game reaction in the check list («Игровая реакция в списке сверки») | error | a `GameReaction` is in a buff's `NewcomerCheck` | `ReactionPlacementCheck` |
| Logic outside the list's family («Логика не из семейства списка») | error | a logic of another family is in the list | `ReactionPlacementCheck` |
| Validator slot is empty («Слот валидатора пуст») | error | the resource limit rule is off | `ValidatorSlotCheck` |
| Another validator in the slot («В слоте другой валидатор») | warning | not a `ResourceLimitValidator`: a replacement is allowed, but its rule is off | `ValidatorSlotCheck` |
| Key missing from the base catalogue («Ключа нет в каталоге основы») | error | a call kind or journal tag from Vocabulary is not in the catalogue: it cannot be picked in a preset | `VocabularyCatalogCheck` |
| Launch step limit is too low («Мал предел шагов запуска») | error | the limit is below the longest ability use; 0 means no limit | `LaunchStepLimitCheck` |
| No act counters per turn («Нет счётчиков действий за ход») | error | `TurnActionCounters` is not in the pawn extensions: the battle goes into the failed state on the first turn | `TurnActionCountersCheck` |
| No combat math element («Нет элемента «Математика боя»») | error | `CombatMathSettings` is not in the battle settings extensions: the first calculation throws | `CombatMathSettingsCheck` |
| Characters: basic attack preset not found («Персонажи: пресет обычной атаки не найден») | error | there is no ability with this guid among the checked presets | `CharacterBasicAttackCheck` |
| Characters: not exactly one basic attack hit in the basic attack («Персонажи: в обычной атаке не один удар обычной атаки») | error | the behaviour of the basic attack does not have exactly one `BasicAttackHit`: abilities based on the basic attack are calculated from it | `CharacterBasicAttackCheck` |
| Ability without a limit on uses («Способность без ограничения применений») | error | neither a price in mana, health or items (`ManaPrice`, `HealthPrice`, `ItemPrice`) nor a number of uses per turn (`ChargePrice`): an AI turn with such an ability may never end. A price in a share of health (`HealthSharePrice`) does not count: at low health it is zero | `AbilityLimitCheck` |

The warning "Reaction answers no earlier than the hit result" is a question, not a verdict: a preset does not show whether the reaction changes damage or only reads the result. If it changes damage, raise the priority; if it only reads, confirm the deviation. It is expected for buffs whose duration is measured in times damage is taken (`HitsDuration`): `BuffDurationReaction` only reads the result.

---

## Architecture

```
DataTests/
├── BattleDataCheck.cs     — the "Battle" check: rule list, report assembly, menu item
├── IBattleCheckPart.cs    — rule contract: kinds of problems and the run
├── BattleCheckRun.cs      — one run: findings, scanned files, loading presets and settings
├── PresetFiles.cs         — search for presets by exact type and for all trait preset types
└── Parts/                 — rules, one file each
```

---

## Contract

- Rules run in the order of the `Parts` list; they keep no state between runs and do not change assets.
- The record database is reloaded before abilities are scanned if there is at least one ability preset; in Play Mode it is not.
- A settings asset that is missing or not the only one gives one finding per run, even if several rules need it.
- The report shows the number of distinct files scanned.
- A repeated problem kind Id throws when the report is assembled.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| An exception in one rule | the whole run stops, the previous report stays |
| Cancellation | the previous report stays |
| An empty slot in a logic list of an ability or a buff | a composition error; the rest of the composition is not examined until the slot is filled |
| No combat math settings | damage types are not checked and get no "OK"; the missing settings have their own finding |
| A reaction without frame kinds | treated as answering a hit |
| A preset with the same name from another namespace | skipped: the type is matched exactly |
| No ability presets | the ability rules add nothing, the record database is not reloaded |
| A character has no basic attack set | skipped: the preset self-check reports it |
| The basic attack is in an excluded folder | "basic attack preset not found" |
