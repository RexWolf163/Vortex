# Vortex SDK

**Namespace:** `Vortex.Sdk.*`
**Layer:** 3 (AppSDK)
**Packages:** 16 (Core, Quests, MiniGamesSystem, AudioLocalizationSystem, CharacterViewSystem, EffectSpawnSystem, ItemsSystem, InventorySystem, MapLevels, RewardsSystem, ShopSystem, OnlineShopSystem, RebindSystem, SdkSettingsSystem, UIs/RoofTransparentSystem, UIs/SaveLoad)

---

## What is SDK

SDK is the third layer of Vortex architecture. If Core defines "how an application works" and Unity adapts it to the engine, then SDK answers the question **"what is a game"**.

This is where concepts absent from both Core and Unity appear: game sessions, winning and losing, quests, mini-games. These are not abstractions — they are concrete domain logic shared across a family of projects.

SDK relies on both lower layers. It uses `Singleton` and `ComplexModel` from Core, `Timer` and `MonoBehaviourSingleton` from Unity. But neither Core nor Unity knows anything about SDK — the dependency is strictly unidirectional.

---

## Why a Separate Layer

Game session logic could have been implemented directly in each project. But then every new project would start by copying the same `GameController`, the same states, the same pause-on-focus-loss behavior. SDK eliminates this duplication.

At the same time, SDK does not bind to a specific game. `GameController` manages states but has no idea what a "level" or "character" is. `QuestController` runs quests, but each quest's logic is defined in the project. `MiniGamesSystem` provides a mini-game lifecycle but does not dictate how it looks.

SDK is a contract: "in our projects, a game works like this." Everything unique to a specific product lives above, in the AppLocale layer.

---

## Architectural Role

### GameController as the Central Bus

`GameController` is the heart of SDK. It is a static singleton controller that owns `GameModel` — a composite model of all game data.

Any package can register its data in `GameModel` via the `IGameData` marker interface. Quests store `QuestModels` there, mini-games store `MiniGamesStatisticsData`. Access is through `GameController.Get<T>()`. This extends the Database bus pattern to the game session level.

### States as Language

Six `GameStates` — `Off`, `Play`, `Win`, `Fail`, `Paused`, `Loading` — permeate the entire SDK. UI display conditions (`GameStateCondition`), state switchers (`GameStateHandler`), mini-games (mirrored `MiniGameStates`) — everything is bound to this enumeration.

State changes only through the controller. UI observes but does not decide.

### Extensibility via Partial Classes

`GameController` and `QuestController` are partial classes. Packages extend them without modifying the main file. `QuestControllerExtEditor` adds editor logic, `QuestControllerExtIndex` adds index queries. The same principle as `SettingsModel` in Core.

---

## Contents

| Package | Assembly | Purpose |
|---------|----------|---------|
| **Core** | `ru.vortex.sdk.game.core` | Game session: states, pause, serialization, reactive data model |
| **Quests** | `ru.vortex.sdk.game.quests` | Quest system: conditions, async logic execution, autorun |
| **MiniGamesSystem** | `ru.vortex.sdk.minigames` + concrete games | Mini-game framework: Hub → Controller → Data → View |
| **AudioLocalizationSystem** | `ru.vortex.sdk.localization.audio` | Localized line voice-over: binds voice to Sound by language |
| **AudioAdvancedControl** *(experimental)* | `ru.vortex.sdk.audio.advancedcontrol` | Controllable, unloadable audio bound to an object's lifetime: music in the cover-music slot and sound loops, clips behind `AssetHandle` |
| **CutsceneSystem** *(experimental)* | — (assets only) | A content prefab example for `Vortex.Unity.CutsceneSystem`: a sprite cutscene base with an old → current transition and audio slots |
| **CharacterViewSystem** | `ru.vortex.sdk.playablecharacter` | Playable character: bus, controllers, view, save/load |
| **EffectSpawnSystem** | `ru.vortex.sdk.effectspawn` | Spawns visual effects from a catalog by key through a pool |
| **ItemsSystem** | `ru.vortex.sdk.itemssystem` | Item with an authored property set: access by purpose interface, `OnChanged` event for reactivity |
| **InventorySystem** | `ru.vortex.sdk.inventorysystem` | Embeddable inventory: constraints via a verifier set, mass/volume/stack/container properties, packed save through the items bus |
| **MapLevels** | `ru.vortex.sdk.maplevels` | Streaming map levels: switching, load/unload |
| **RewardsSystem** | `ru.vortex.sdk.game.rewards` | Rewards system |
| **ShopSystem** | `ru.vortex.sdk.shopsystem` | Transactional purchase engine: order → payment → delivery, journal in the save, restoration and cancellation |
| **OnlineShopSystem** | `ru.vortex.sdk.onlineshopsystem` | Real-money purchases through the edition's store: rights to goods in the global storage, checks against the list of paid items, delivery through `ShopSystem` logics |
| **RebindSystem** | `ru.vortex.sdk.rebind` | Key rebinding core: slots per device group, conflicts within a map, press capture, diff snapshot |
| **SdkSettingsSystem** | `sdk.settings.system` | SDK-package activation config via define symbols |
| **UIs/RoofTransparentSystem** | `ru.vortex.sdk.ui.rooftransparent` | Roof transparency when the character is occluded |
| **UIs/SaveLoad** | `ru.vortex.sdk.game.uis.saveload` | Save/load UI wrapper |

---

## Layer Boundaries

SDK **defines**:
- What a game session is and how it is managed
- Quest lifecycle — from start conditions to completion
- Mini-game lifecycle — from configuration to statistics
- Extension contract via `IGameData` and partial classes

SDK **does not define**:
- Specific rules and mechanics of a project
- Quest content and logic
- Visual design and UI
- Resource and scene management (that is the Unity layer)
