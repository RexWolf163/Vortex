# ImpactWaveSystem (Unity)

**Namespace:** `Vortex.Unity.ImpactWaveSystem`
**Assembly:** `ru.vortex.unity.impactwave`
**Status:** experimental

> The package was built from a specification and checked by code reviews. Acceptance scenarios in Unity have not been run yet. The public surface may change.

---

## Purpose

Unity driver of the chained impact orchestrator. The core — bus, field, computation and log — is described in the `Core/ImpactWaveSystem` README.

Features:

- `ImpactWaveSettings` — settings asset: depth, width and frames-per-root limits (each with an enabled flag), yield budget in ms; error boxes in the inspector
- Asset self-check for data tests (`ISelfCheck`): an enabled limit is greater than 0, the budget is greater than 0
- `ImpactWaveDriver` — driver: limits snapshot from the asset, slice measurement via `Stopwatch`, yield until the next frame (`UniTask.NextFrame`)
- Session start in `SubsystemRegistration` — core state reset before scene consumer code (including entering Play without a domain reload)
- Driver connection on every launch (`[RuntimeInitializeOnLoadMethod]`)

---

## Dependencies

- `ru.vortex.core.impactwave` — core
- `ru.vortex.system` — `SystemController`, driver white list
- `ru.vortex.unity.CoreAssetsSystem` — `ICoreAsset`, asset auto-creation
- `ru.vortex.unity.datatests.selfcheck` — self-check contract
- UniTask — frame yielding

---

## Setup

1. Register `ImpactWaveDriver` as the driver of the `ImpactWaveBus` system in `DriverConfig`. `[Switched Off]` — the system is off.
2. The `ImpactWaveSettings` asset is created automatically in `Assets/Resources/Settings/`. There must be exactly one in `Resources`; otherwise the driver connection logs an error and throws, and the system is not ready.

| Parameter | Default | Meaning |
|---|---|---|
| `depth` | 8, on | how many child frames are nested below the root frame |
| `width` | 16, on | how many new-frame requests one frame executes |
| `framesPerRoot` | 128, on | total frames of one root |
| `budgetMs` | 6 | how much real time queue processing takes from an application frame before yielding |

Exceeding an enabled limit interrupts the whole root chain: error log, "limit exceeded" status, closed frames stay. Limits are read on driver connection and do not change at runtime.

---

## Startup order

1. `SubsystemRegistration` — the driver the core subscribed to in the previous session (including a connection that failed while reading limits) raises session start: the core drops readiness and resets state unconditionally. With a domain reload there is no driver yet — nothing to reset.
2. `Awake` of the first scene — the system is not ready yet: a launch logs an error and throws; wait for `ImpactWaveBus.OnInit`.
3. `AfterSceneLoad` — driver connection: limits snapshot, `Init` → `OnInit`, the system is ready.

---

## Limitations

- Yielding goes through the Unity player loop: outside Play, async processing does not progress normally.
- The asset is searched with `Resources.LoadAll` over the whole `Resources` folder.
- Do not launch computation from `SubsystemRegistration`: method order within one phase is undefined.