# Battle UI (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.BattleUi` (`.Config`, `.Controllers`, `.Handler`, `.Models`, `.View`, `.View.Show`)
**Assemblies:** `ru.vortex.battle.examples.battleui`; `ru.vortex.battle.examples.battleui.datatests` — the data check (editor only); parts of the `ru.vortex.settings` and `ru.vortex.unity.debug` assemblies (asmref)
**Platform:** Unity (project layer sample)
**Status:** sample

---

## Purpose

Displays the battle and takes the player's input. The package launches a battle for a script, puts pawns on the field, plays hits, keeps the log and passes the player's actions to the battle.

Features:

- **Launching a battle** — in one call: build the sides, start, wait for closing, get the outcome
- **Show** — the calculation becomes a story for pawns: who used an ability, on whom and how it ended
- **Pawns** — animations by states, hit choreography, hit effects
- **Player actions** — picking an ability and targets, a trial on hover, passing the turn
- **Layout** — the action menu, the turn strip, fighter cards, ability numbers and icons, buffs
- **Battle log** — phrases by templates, colours, blacklists of events and buffs
- **The "Battle Game" data check**

Outside the package:

- Battle calculation and rules — the packages below; the show only reads the battle
- Prefabs of the window, the field and pawns — the project's layout
- The script command that launches a battle — the project layer

---

## Dependencies

- Sample packages: `battle`, `abilitylogics`, `bufflogics`, `ai`, `pawn`, `character`, `characterbattle`, `squad`, `enemysquads`, `battlefields`, `grammar`, `vocabulary` (`ru.vortex.battle.examples.…`)
- `ru.vortex.battle.impactrules`, `ru.vortex.battle.traits`, `ru.vortex.core.impactwave`
- `ru.vortex.sdk.choreography`, `ru.vortex.sdk.effectspawn` — pawn movement and effects
- `ru.vortex.uiprovider`, `ru.vortex.unity.uiprovider`, `ru.vortex.unity.ui.misc` — windows and layout components
- `ru.vortex.unity.assetcachesystem`, `ru.vortex.core.assethandle`, `Unity.Addressables`, `Unity.ResourceManager` — loading prefabs
- `ru.vortex.localization`, `ru.vortex.save`, `ru.vortex.settings` — translations, player preferences, debug settings
- `ru.vortex.database`, `ru.vortex.unity.database`, `ru.vortex.unity.CoreAssetsSystem`, `ru.vortex.unity.datatests.selfcheck`, `ru.vortex.unity.editortools`, `ru.vortex.unity.extensions`, `ru.vortex.unity.app`, `ru.vortex.extensions`, `ru.vortex.extenums`, `ru.vortex.system`
- `spine-csharp`, `spine-unity`, `UniTask`, `UniTask.Addressables`

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines. The player's squad also brings in `USING_VORTEX_QUESTS`, `USING_VORTEX_ITEMS` and `USING_VORTEX_SHOP`.

**Required setup:**

- `BattlefieldData` is among the battle extensions (`BattleSystemBattleSettings`);
- `BattleSystemBattleUiSettings` has the field prefab and the "character → pawn prefab" lists;
- the battle window opens by the `BattleGameStateCondition` condition, and `BattleViewContainer` marks the place of the field in it;
- the battle UI layer has a `BattleIconsHandler` with icon lists.

---

## Usage

Running a battle and getting the outcome:

```csharp
var outcome = await BattleLaunchController.Run("wolves", "forest", token);   // keys of the enemy squad and the field
if (outcome == BattleOutcome.None)
    return;                                                                  // the battle has not started: see the log
var isWon = outcome == BattleOutcome.Win;
```

The player's side is the first heroes of the squad in order, as many as a side can hold. The call waits until the player closes the result window; "start over" does not interrupt the wait.

Health on the screen is not the same as health in the calculation:

```csharp
BattleShowBus.OnShownChanged += Refresh;

void Refresh() => label.text = (BattleShowBus.GetShownHealth(pawn) / 100).ToString();   // changes at the moment of the hit
```

To hold actions in the battle during an intro, use the `BattleStartLockHandler` component or the `AiBus.WaitLock` lock directly. It stops both the AI and the player.

---

## Architecture

```
Controllers
  BattleLaunchController      — launching a battle, closing it and "start over"
  PlayerChoiceController      — player actions: ability, targets, launch, passing the turn
  PlayerTrialController       — a trial on hover: who dies, whose health or mana changes
  AbilityValuesCache          — ability numbers for display
  AbilityTextController       — "icon — text" blocks and the description with numbers
  BattleLog (internal)        — the battle log
View/Show
  BattleShowBus               — the show bus: what is calculated and what of it is already on the screen
  AbilityShow, AbilityShowTarget — the show of one use and its target
  PawnHit, PawnBuffChange     — a hit and a buff change
  PawnShowData                — the pawn in the prefab storage
View
  BattleViewContainer         — the place of the field in the window
  BattleFieldView             — the field background
  BattleFieldPlayerView, BattleFieldEnemiesView — the sides of the field
  PlayerPawnView, EnemyPawnView — pawn animation states
  PawnChoreographyHandler     — links a pawn with the choreographer
  BattleUiHub                 — UI state shared by different prefabs
  ActionMenu                  — the action menu
  BattleLog                   — the log panel
  Handlers                    — cards, the turn strip, health, mana, buffs, effects, targeting
Config                        — settings assets: show, phrases, icons, ability numbers, scale
DataTests                     — the "Battle Game" data check, its own assembly
```

---

## Contract

### Launch

- One battle runs at a time. Everything needed is checked before the start: heroes, the squad, the field, pawn prefabs. Something is missing — `None`.
- `Run` starts the battle on the next frame. So a script may call it right when the game is loaded: by then the battle from the save has been accepted, and the new one replaces it.
- `Exit` closes a finished battle and gives the outcome, `Restart` drops it and starts the same battle with new sides. In an unfinished battle both log an error.
- A faulted battle closes only together with the game: the launch goes on waiting.
- Cancelling the wait does not close the battle. Cancellation and a battle that went out together with the game give `OperationCanceledException`.
- The names of `BattleOutcome` values get into scripts: do not rename them.

### Show

The calculation is ready before the hit. The show of one use goes like this:

1. `OnShowCreated` — the use is calculated, the pawn queues up for the attack.
2. `StartAttack` → `OnAttackStarted` — the pose has reached the screen, the animation starts.
3. `Hit` → `OnTargetShown`, `OnHit`, `OnBuffChanged` — the animation hit: health on the screen changes.
4. `Finish` — the animation is over: everything not yet shown is shown.

- One show runs at a time. A new use closes the previous show.
- Turns and turn waves calculated in the middle of a show reach the screen after it: `OnTurnShown`, `ShownMover`.
- While the field is not built and while a show runs, the bus holds the AI wait lock. The same lock closes the player's input.
- An exception of a bus event subscriber goes to the log, the other subscribers get the event. If a subscriber of the `IsShowing` flag or of the lock throws, the battle goes to "Faulted".
- The bus only reads the battle. An `OnShowCreated` handler is called from inside the calculation: battle operations called from it are rejected.

### Player actions

- Only `PlayerChoiceController` acts for the player's pawns; the menu and pawns pass clicks to it.
- Actions are accepted while the input is open (`IsInputOpen`): the turn of a pawn controlled by the player, the forecasts are ready, the lock is free. Closed — a click does nothing.
- An ability without target selection launches at once. The others need one target on each side where a target is picked: the last one launches the ability.
- A trial keeps its result after the pointer leaves, until the choice changes or the input closes. Dodge and a possible crit are not included.

### A pawn on the field

What a pawn prefab needs:

- `DataStorage` on the root: `PawnShowData` and a reference to the place in the slot go there;
- `PlayerPawnView` or `EnemyPawnView` with a state switcher; every state layer, even a rest one, calls `CompleteAnimation` when its animation is over;
- `PointSlave` — the pawn follows its slot;
- `PawnChoreographyHandler` — which choreographer chains to play for which abilities. `onChainCompleted` comes at the end of a state or a hit, `onPrepareCompleted` at the end of the preparation for a hit. The preparation waits until the current state has played out;
- `BattleStrikeHandler` — the hit event from the choreography: on all targets or on a target by number;
- optionally `HitVfxHandler`, `AttackVfxHandler`, `PawnBuffsView`, `FighterHpHandler`, `TargetView`, `FatalDamageView`, `ToggleTargetHandler`.

Enemies stand in the slots of their places for the whole battle. Of the player's pawns only those concerned are on the field: the acting one, participants of the show, possible targets. Each side needs at least as many slots as pawns per side in the battle settings.

### Battle log

- An entry appears when the event is already on the screen. On a language change the texts are rebuilt.
- Phrases are in `BattleGrammarSettings`. A phrase key is the event type: `TurnStart`, `BuffApplied`; a hit adds its outcome (`Hit.Crit`), the result adds who won (`BattleResult.Win`). The log does not show a phrase marked `Ignore`.
- The `BattleLogView` panel does not show event types from `blackList` and anything about buffs from `buffBlackList`. Icons have their own buff list (`PawnBuffsView`).
- The panel visibility is a player preference shared by all saves.

### Failures

A failure after which the battle cannot go on moves it to "Faulted". The reason is in the log and in `BattleBus.Data.FailureReason`; for UI failures its text usually starts with «Интерфейс боя:» ("Battle UI:").

An exception leads to "Faulted" when it happens:

- while building the pawns of a side or the field background — on the next frame;
- while the player launches an ability or passes the turn;
- during a trial on hover;
- in a subscriber of `IsShowing` or of the wait lock — at the start and at the end of a show.

Log only, the battle goes on:

- an exception of a show bus event subscriber;
- the battle has rejected an ability launch or passing the turn — the input opens again.

On any exit from the battle, "Faulted" included, the bus closes the show and releases its lock. The result screen (`BattleResultHandler`) shows `Fault`; "close" and "start over" do nothing on it.

### Settings

| Asset | Creation menu | What it sets |
|---|---|---|
| `BattleSystemBattleUiSettings` | created by itself; **Vortex/Settings/Battle UI** | the field prefab, lists of pawn prefabs |
| `BattleGrammarSettings` | created by itself | log phrases, colours by ability type, name keys of fighters, abilities and buffs |
| `PrefabBinder` | **BattleGame/Battle Game Prefabs Settings** | character → pawn prefab (Addressables) |
| `AbilityIconBinder` | **BattleGame/Battle Ability Icons** | ability icons by button view |
| `BuffIconBinder` | **BattleGame/Battle Buff Icons** | buff icons |
| `FighterIconBinder` | **BattleGame/Battle Fighter Icons** | fighter icons |
| `AbilityValueGroups` | **BattleGame/Battle Ability Value Groups** | which ability numbers to show and how |
| `PawnScaleSettings` | **BattleGame/Pawn Scale Settings** | pawn scale by height on the field |

- Quick access to the first two: **Assets/Find Configs/Battle UI** and **Assets/Find Configs/Battle Grammar**.
- An icon is picked in this order: the asset list → the icon of the database record → the fallback icon of the asset.
- A number group without an icon gives no block and serves only the description: `{group key}` in the translation is replaced with its numbers. A number without a group is not shown.
- In the debug settings, **Battle Log Ignored** (visible when **Battle Logs** is on) prints the phrases the log has skipped to the console.

### Checks

| Where | What is checked |
|---|---|
| self-checks (**Self Checks**) | the show settings are filled; there is one phrase asset; icon lists have no repeats and lost records; the field has enough slots for a side |
| Data Tests **Battle Game** | the squad and the field of every `@battle {squad} field:{field}` command in Naninovel scripts exist in the settings; heroes and members of the called squads have a pawn prefab; records have translations and icons; keys in descriptions have something to be replaced with, and ability numbers belong to groups |

---

## Edge cases

| Situation | Behaviour |
|---|---|
| A battle is already running | the second `Run` gives `None`, the first one is not affected |
| A save made in the middle of a battle is loaded | the window does not open while the battle awaits load confirmation |
| The choreographer has not started a hit | the show closes at once, error in the log: the turn does not hang |
| There is no field on the screen | the show of a use closes at once |
| A pawn's attack animation did not turn on because of an exception | error in the log only; the show does not close, and the battle stands still |
| Building a side or the background of the field threw an exception | "Faulted" |
| A side of the field is missing from the prefab or disabled | nobody acts in the battle: the lock is not released |
| `Exit` or `Restart` without a battle launched by `Run` | exception |
