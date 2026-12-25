# BattleSystem

**Namespaces:** `Vortex.BattleSystem.ImpactRules`, `Vortex.BattleSystem.Traits`
**Assemblies:** `ru.vortex.battle.impactrules` (base), `ru.vortex.battle.traits` (traits), `ru.vortex.battle.examples.*` (battle sample, one assembly per package)
**Platform:** Unity (SDK layer)
**Status:** experimental

> The subpackages were built from specifications and checked by code evaluations and by compiling outside the editor. Acceptance scenarios in Unity have not been run yet. The public surface may change.

---

## Purpose

The Vortex battle system: rules for applying battle impacts on top of the ImpactWave wave orchestrator. The system is split into layers: the base knows the pawn, its parameters, the wave and logic carriers; traits add buffs and abilities; concrete rules, strategies and game design live in the layers above, in concrete packages and in the project.

The core does not know the game's vocabulary: call kinds, journal tags and counter keys are opaque keys from the settings catalogs. Turns and rounds, game modes and phases, randomness, reporting and presentation belong to consumers.

---

## Glossary

Computation terms shared by the battle packages. Code names in the base do not change — the mapping is in the last column.

| Term | Meaning | In code |
|---|---|---|
| Frame | an ImpactWave computation portion: capsules → reactions → closing | — |
| Chain | a root and all its child frames, computed fully before the next root | — |
| Chain extension | a child frame requested by a reaction | `RequestChildFrame` |
| Root | an impact in the ImpactWave queue | `Root`, `RootView` |
| Queue | the ImpactWave root queue, in arrival order | — |
| Launch root | a root placed outside logics | `FirstRoot` |
| Act | a deliberate act: the launch root and the roots with its root's chain passed (ability launch steps) | — |
| Sub-action | a root placed by a logic; any derivative, including an ability launch from a logic | — |
| Flow | a root and all sub-actions grown from its frames; the root is the source of its flow, a sub-action is the source of a smaller branched flow | — |
| Wave | an act and all its sub-actions; computed when all its roots are computed | `BattleAction` |
| Wave counters | a pawn's event counters for a wave | action counters (`GetCounter`) |
| Probe | a computation by the same logics in separate slots of fields and counters: game values do not change; the ability forecast is built on it. It runs while the preview flag is raised | `ImpactWaveBus.IsPreview`, `CalculationKind.Preview` |
| Wave counter | a model's integer with its own value in a probe; no signatures and no rollback | `ImpactCounter` |
| Signature chain | the trail of initiators from the wave's launch root; always written in full | — |
| Wave field | an ImpactWave field: its value is changed only by the wave computation — frames via the accumulator | `ImpactField` |
| Wave parameter | a pawn parameter on wave fields | `Parameter` |
| Free parameter | a parameter the mechanic's owner changes directly on the model, outside the wave | — |
| Main thread | the program's execution thread | — |

---

## Composition

| Subpackage | Assembly | Contents | README |
|---|---|---|---|
| **ImpactRules** — base | `ru.vortex.battle.impactrules` | `BasePawn`, parameters, a set of logic carriers with membership (ghost, active, disabled), pawn commands, wave, probe, frame journal, carrier transitions, slot logics, loop protection | [ImpactRules/README.en.md](ImpactRules/README.en.md) |
| **Traits** — traits | `ru.vortex.battle.traits` | buffs and abilities on one base: trait presets, trait instance, command executor, a buff's newcomer check, plan-driven ability launch, launch probe, snapshot and restore | [Traits/README.en.md](Traits/README.en.md) |
| **Examples** — sample | `ru.vortex.battle.examples.*` | a turn-based battle of two sides on top of the base and traits, project layer; SDK-layer packages do not depend on it | below |

Sample packages, bottom up:

| Package | Assembly (`ru.vortex.battle.examples.…`) | Contents | README |
|---|---|---|---|
| **Vocabulary** | `vocabulary` | shared keys: parameters, flags, call kinds, journal tags | [README](Examples/Vocabulary/README.en.md) |
| **Pawn** | `pawn` | the pawn with a parameter map, birth and load, position, extensions | [README](Examples/Pawn/README.en.md) |
| **Logic base** | `logicbase` | logic bases for the packages above, the resource limit | [README](Examples/LogicBase/README.en.md) |
| **Battle** | `battle` | two sides, the battle lifecycle, outcome, rolls, snapshot | [README](Examples/Battle/README.en.md) |
| **TurnFlow** | `turnflow` | the countdown turn queue | [README](Examples/TurnFlow/README.en.md) |
| **Combat math** | `combatmath` | damage, healing, resistances, chances | [README](Examples/CombatMath/README.en.md) |
| **Ability logics** | `abilitylogics`, `abilitylogics.inventory` (the item price) | ability logics — price, targets, hit, support, applying buffs, conditions — and the ability forecast at the turn start and after every act | [README](Examples/AbilityLogics/README.en.md) |
| **Buff logics** | `bufflogics` | buff logics — duration, repeated application, effect, bleeding, health loss dampening — plus removing the buffs of dead pawns and recalculating characteristics | [README](Examples/BuffLogics/README.en.md) |
| **Character** | `character` | the character: preset, level, characteristic growth, unlocked abilities, innate traits | [README](Examples/Character/README.en.md) |
| **Character battle** | `characterbattle` | a battle participant made from a character: a hero or a mob | [README](Examples/CharacterBattle/README.en.md) |
| **AI** | `ai` | the AI turn: picking a mob's role by conditions, and the usual AI | [README](Examples/AI/README.en.md) |
| **Enemy squads** | `enemysquads` | enemy squads by key | [README](Examples/EnemySquads/README.en.md) |
| **Battlefields** | `battlefields` | battlefields: a key and a background prefab | [README](Examples/Battlefields/README.en.md) |
| **Player inventory** | `playerinventory` | the player's inventory in the game data | [README](Examples/PlayerInventory/README.en.md) |
| **Squad** | `squad`, `squad.datatests` (editor only) | the player's squad: heroes, experience, evolution; a quest logic and a quest condition; the squad data check («Отряд») | [README](Examples/Squad/README.en.md) |
| **Grammar** | `grammar` | building phrases from templates with substitutions | [README](Examples/Grammar/README.en.md) |
| **Battle UI** | `battleui`, `battleui.datatests` (editor only) | launching a battle for a script, the player's actions, the field, cards, the action menu, the battle log; the **Battle Game** data check | [README](Examples/BattleUi/README.en.md) |
| **DataTests** | `datatests` (editor only) | the **Battle** data check for Data Tests: abilities, buffs, characters, damage types, reactions and settings | [README](Examples/DataTests/README.en.md) |

---

## Layers and dependencies

```
ImpactWave (ru.vortex.core.impactwave)      — frames, chain, accumulators, root queue, limits
  └─ ImpactRules (base)                     — pawn, carriers, commands, wave, frame journal
       └─ Traits                            — buffs, abilities, launch, saving
            └─ concrete packages / project  — strategies, logics, game design, field owner, turn control
                 (samples — Examples)
```

- Dependencies point downward only: the base does not know about traits, traits do not know about concrete packages.
- The computation owner (the battle) implements `IPawnRoster` and `IFactSink`: the list of available pawns, the fact sink, the phase. It belongs to the project layer, not the SDK.
- Parameter and trait field values are changed only by ImpactWave frames and by restoring; the carrier set and carrier statuses — only by base commands.
- Current field values are saved; the state may be taken only while the ImpactWave queue is empty — an unfinished computation does not get into a save.
- A preview and an AI evaluation are a probe: the same computation in separate slots, without copying pawns. The computation owner decides when to run it and how to read the result.

---

## Setup

Both assemblies and the sample are gated by define symbols. The toggles are in SDK Settings:

| Toggle | Define | Enables |
|---|---|---|
| **Battle Impacts** (`ImpactRules/DefineSettings/SdkSettings.BattleImpacts.cs`) | `USING_VORTEX_BATTLE_IMPACTS` | the base and traits; without the symbol both assemblies are stripped entirely |
| **Battle Examples**, ExampleCode section (`Examples/DefineSettings/SdkSettings.BattleExamples.cs`) | `USING_VORTEX_EXAMPLES_BATTLE` | all sample packages; also needs `USING_VORTEX_BATTLE_IMPACTS` |

Some sample packages need more:

| Assembly (`ru.vortex.battle.examples.…`) | What else is needed |
|---|---|
| `abilitylogics.inventory`, `playerinventory` | `USING_VORTEX_ITEMS`, `USING_VORTEX_SHOP` |
| `squad`, and `battleui` along with it | `USING_VORTEX_QUESTS`, `USING_VORTEX_ITEMS`, `USING_VORTEX_SHOP` |
| `squad.datatests` | the same plus `USING_NANINOVELL` |

The toggle files compile into the SdkSettings assembly (via asmref), so a toggle stays available while the system is off.

With the toggle on, the editor creates the settings assets in `Resources/Settings` by itself:

| Asset | Menu | Without the asset |
|---|---|---|
| `BattleSystemImpactRulesSettings` | **Vortex/Settings/Battle Base** | registering the list of available pawns throws |
| `BattleSystemTraitsSettings` | **Vortex/Settings/Battle Traits** | the first ability launch that places a step throws |

All battle settings assets, including those of the sample packages, are found by type: the `Resources` subfolder and the file name do not matter. Exactly one asset of each type is required: two assets are the same error as none. The found asset is remembered until the end of the session.

Trait presets are created via **Database/Battle/Buff Trait** and **Database/Battle/Ability Trait**.

---

## Failure policy

- **ImpactRules** — FailFast: a contract violation is an error in the log and the operation stops; logic exceptions are not caught, the computation stays failed until it is reset (`ImpactWaveBus.ResetFault`) or a new session starts.
- **Traits** — "Balance": configuration and contract errors are loud; only old saves are handled softly (a missing preset, an unknown field key).

Details, edge cases and limitations are in the subpackage READMEs.

---

## Outside the base and traits

The sample shows some of this; the rest belongs to the project.

- Turn and round control, time moments, the field owner, battle sides
- Concrete strategies and logics: stacking, displacement, expiry, power, cost, attack phases
- Reporting and fact format, presentation, battle log
- AI
- The project's concrete pawn and its saving

---

## File structure

```
BattleSystem/
├── ImpactRules/                  (ru.vortex.battle.impactrules)
│   ├── Abstractions/             (ILogicCarrier, IModifierSource, IPawnRoster, IFactSink)
│   ├── Controllers/              (pawn commands, metadata, journal, carrier set, wave, root delegate)
│   ├── DefineSettings/           (Battle Impacts toggle — into the SdkSettings assembly)
│   ├── Execution/                (pawn capsule, base reactions)
│   ├── Logics/                   (SlotLogic, SlotList, capsule and reaction contexts)
│   ├── Model/                    (BasePawn, BattleAction, parameters, journal, RootView, base state)
│   └── Settings/                 (BattleSystemImpactRulesSettings, priority scale, catalogs)
├── Traits/                       (ru.vortex.battle.traits)
│   ├── Abstractions/, Bus/       (IFieldKeyUser, TraitsBus)
│   ├── Controllers/              (executor, ability launch, fields, modifiers, saving)
│   ├── Logics/                   (TraitReaction, TraitModifierLogic, check and plan strategies)
│   ├── Model/                    (TraitInstance, definitions, launch, snapshot)
│   ├── Presets/                  (TraitPreset, BuffPreset, AbilityPreset)
│   └── Settings/                 (BattleSystemTraitsSettings)
└── Examples/                     (battle sample; each package has its own assembly)
    ├── AbilityLogics/            (ability logics and the forecast; Inventory — the item price, its own assembly)
    ├── AI/                       (the AI turn)
    ├── Battle/                   (battle: sides, lifecycle, rolls, snapshot)
    ├── Battlefields/             (battlefields)
    ├── BattleUi/                 (battle presentation and the player's actions; DataTests — its own assembly)
    ├── BuffLogics/               (buff logics)
    ├── Character/                (the character)
    ├── CharacterBattle/          (a battle participant made from a character)
    ├── CombatMath/               (combat math)
    ├── DataTests/                (battle data check, editor only)
    ├── DefineSettings/           (sample toggle — into the SdkSettings assembly)
    ├── EnemySquads/              (enemy squads)
    ├── Grammar/                  (building phrases)
    ├── LogicBase/                (logic bases)
    ├── Pawn/                     (the pawn)
    ├── PlayerInventory/          (the player's inventory; ItemCategories goes into the items assembly)
    ├── Squad/                    (the player's squad; DataTests — its own assembly)
    ├── TurnFlow/                 (turn queue; BattlePart goes into the battle assembly)
    └── Vocabulary/               (shared keys)
```
