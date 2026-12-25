# Player inventory (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.PlayerInventory` (`.Controllers`, `.Model`, `.Settings`)
**Assembly:** `ru.vortex.battle.examples.playerinventory` + a part of the `ru.vortex.sdk.itemssystem` assembly (asmref)
**Platform:** Unity (project layer sample)
**Status:** sample

---

## Purpose

The player's inventory: one per game, saved with it, answers the inventory request. Abilities and evolution are paid from it, shop purchases are put into it.

Features:

- **Creation** — a new game gets an inventory made from the template in the settings, with the startup fill
- **Loading** — the contents come from the save, the restrictions and the stack policy come from the settings
- **Answer to the request** `TradingInventory.OnRequested` — for the shop, quests and other packages
- **Item categories** — `Currency` and `Resource`

Outside the package:

- Displaying the inventory
- Item operations and their restrictions — InventorySystem
- The items themselves — ItemsSystem

---

## Dependencies

- `ru.vortex.sdk.inventorysystem`, `ru.vortex.sdk.itemssystem`, `ru.vortex.sdk.shopsystem` — the inventory, items, the inventory request
- `ru.vortex.sdk.game.core`, `ru.vortex.core.complexmodel` — game data, a new game and loading
- `ru.vortex.database` — checking the items of the startup fill
- `ru.vortex.unity.CoreAssetsSystem` — auto-creation of the settings asset
- `ru.vortex.unity.datatests.selfcheck`, `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE`, `USING_VORTEX_ITEMS` and `USING_VORTEX_SHOP` defines. The item categories need the first two.

---

## Usage

The package starts by itself: before the scene is loaded it subscribes to game state changes, a new game, loading and the inventory request. Your code gets the inventory with a request:

```csharp
var inventory = TradingInventory.GetInventory();       // null — outside a game, while loading, or nobody has answered
if (inventory != null)
    ShowCount(inventory.CountOf(itemGuid));
```

Only one party answers the request. If the application already has a player inventory, this package is not needed.

---

## Architecture

```
PlayerInventoryController (internal)     — prepares the inventory for a game and answers the request
PlayerInventoryData (internal)           — the inventory in the game data
BattleSystemPlayerInventorySettings      — the settings asset: the inventory template and the self-check
ItemCategories (asmref into the items assembly) — the Currency and Resource categories
```

---

## Contract

- A new game and loading create a new inventory object: do not keep a reference between games.
- The restrictions and the stack policy also apply to a loaded game. Loading does not change the contents.
- The startup fill is given once — when the inventory is created: in a new game or on loading a save that had no inventory yet. It is added without checking the restrictions.
- The inventory is ready once the game goes to `Play`, always before the new game and loading events. So their subscribers, for example quests, see it whatever the order of subscription.

### Settings

The `BattleSystemPlayerInventorySettings` asset; the editor creates it in `Resources/Settings` by itself. It holds one inventory template: restrictions, the stack policy, the startup fill. The game does not change the template.

### Checks

The asset self-check (**Self Checks**): there is one asset in the `Resources` folders, there are no empty restrictions, the items of the startup fill are picked and exist in the database.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| A request outside a game or while loading | the answer is empty |
| A save without an inventory is loaded | a new one is created, with the startup fill |
| There is no settings asset or there are several | error in the log and an exception at the start of a game |
