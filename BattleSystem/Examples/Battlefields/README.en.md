# Battlefields (BattleSystem Examples)

**Namespace:** `Vortex.BattleSystem.Examples.Battlefields` (`.Controllers`, `.Model`, `.Settings`)
**Assembly:** `ru.vortex.battle.examples.battlefields`
**Platform:** Unity (project layer sample)
**Status:** sample

---

## Purpose

Battlefields: a list of "key — background prefab" and the field picked for the running battle.

Features:

- **A list of fields** in a settings asset; the prefab is a direct reference or comes through Addressables (`AssetHandle<GameObject>`)
- **The field of a battle** (`BattlefieldData`) — a battle extension: the key is set at the start and is saved with the battle
- **A reference by key** — `BattlefieldController.GetPrefab`

Outside the package:

- Loading, showing and releasing the background — the battle view
- Which field to pick — whoever launches the battle

---

## Dependencies

- `ru.vortex.battle.examples.battle` — `IBattleExtension`, the battle start composition
- `ru.vortex.battle.impactrules` — finding the settings asset
- `ru.vortex.core.assethandle` — the prefab reference
- `ru.vortex.unity.CoreAssetsSystem` — auto-creation of the settings asset
- `ru.vortex.unity.datatests.selfcheck`, `ru.vortex.unity.editortools` — self-check and inspector labels
- `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`, `UniTask`

The assembly compiles only with the `USING_VORTEX_EXAMPLES_BATTLE` and `USING_VORTEX_BATTLE_IMPACTS` defines.

**Required setup:** `BattlefieldData` must be in the list of battle extensions (`battleExtensions`) in `BattleSystemBattleSettings`.

---

## Usage

Picking a field at the start of a battle:

```csharp
var setup = new BattleSetup(players, enemies, new IBattleExtension[] { new BattlefieldData("forest") });
```

Showing the background of the running battle:

```csharp
var key = BattleBus.Data.GetExtension<BattlefieldData>().Key;
if (key.Length == 0)
    return;                                            // a battle without a background
var handle = BattlefieldController.GetPrefab(key);
if (handle == null)
    return;                                            // the reason is already in the log
var prefab = await handle.LoadAsync(token);
// ... show it; after removing the background, release: handle.Release()
```

---

## Architecture

```
BattlefieldController              — a prefab reference by key
BattlefieldData                    — a battle extension: the key of the picked field
Battlefield (internal)             — a settings row: a key and a reference
BattleSystemBattlefieldsSettings   — the settings asset: the list of fields and the self-check
```

---

## Contract

- The field key is set when `BattlefieldData` is created and does not change later. No field passed — the key is empty, the battle runs without a background.
- `BattlefieldData` does not check whether a field with this key exists: `GetPrefab` tells that.
- `GetPrefab` returns the same reference on every call with this key. So one owner loads and releases it, and releases it only after the loading has finished.
- The type name `BattlefieldData`, its namespace, assembly and property name are the save format: do not change them.

### Settings

The `BattleSystemBattlefieldsSettings` asset; the editor creates it in `Resources/Settings` by itself.

| Field | Rule |
|---|---|
| `key` | not empty, not repeated; case-sensitive |
| `prefab` | the way of loading is picked, the prefab is set |

### Checks

The asset self-check (**Self Checks**): there is one asset in the `Resources` folders, keys are set and not repeated, prefab references are set.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| There is no field with this key | `null`, error in the log |
| The way of loading is not picked | `null`, error in the log |
| A key is repeated | the first field is taken |
| There is no settings asset or there are several | exception |
| `BattlefieldData` is not in the list of battle extensions | `GetExtension` throws |
