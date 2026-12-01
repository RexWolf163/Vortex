# NetworkSystem — mock driver

**Namespace:** `Vortex.Unity.NetworkSystem.Drivers.Mock`
**Assembly:** `ru.vortex.unity.networksystem.mock`
**Status:** experimental

> Built from a spec. The settings asset is created automatically and passes the driver's validation. An end-to-end run of requests in Play Mode and the acceptance scenarios have not been done.

---

## Purpose

A network simulator for the `ru.vortex.core.networksystem` core. Instead of going to the network, it answers with preconfigured responses. Lets you test offline mode, server errors, a slow network, "fail twice, succeed on the third try" and an expired token without a server.

Features:

- Rules: which requests to catch (address mask, method) and how to answer each attempt of a request
- Reactions: an HTTP response, a transport error or "no response"; delay and transfer duration with smooth progress
- Random rule failures, in percent
- Transport capabilities declared to the core are toggles in the asset: you can test the core's "driver cannot do this" refusals without a WebGL build
- Runtime tweaks from the `MockNetworkPanel`: offline, delay multiplier, forced status and error, enabling and disabling rules

Out of scope:

- Request logic, retries, authorization, outcomes — the core
- Following 3xx redirects: the mock returns the code as is
- The panel UI: assembled from ready-made buttons

---

## Dependencies

- `ru.vortex.core.networksystem`, `ru.vortex.core.masksystem` — the driver contract, address masks
- `ru.vortex.unity.networksystem` — the base settings asset, `AttemptState`, `ResponseFileController`
- `ru.vortex.system` — `Singleton<T>`, driver registration
- `ru.vortex.unity.extensions` — `MonoBehaviourSingleton<T>` for the panel
- `ru.vortex.settings` — the verbose logs toggle
- Odin Inspector — asset layout

---

## Usage

### Enabling the mock

1. `Tools/Vortex/Configs/Drivers Config` → for the `Network` system select `MockNetworkDriver` → **Save Config**.
2. In the editor the driver registers itself after recompilation. If there is no asset, `Assets/Resources/Settings/MockNetworkSettings.asset` is created with minimal settings: the shared host list is `api`, the `mock` environment has the address `api` → `https://mock.local` and is the active one. Only the selected driver creates its asset.
3. To return to the production driver, select `UwrNetworkDriver` and **Save Config** again. The mock asset is not deleted.

### `MockNetworkSettings` asset

Inherits the common connection settings (`NetworkSettingsAsset`, see the `Unity/NetworkSystem` README) and adds the fields below.

**Hosts.** The mock's shared host list repeats the list of the production asset (`UwrNetworkSettings`): a name missing from the mock asset is a fast-fail "unknown host name" while the mock is on. The host dropdown in handlers shows names from all settings assets at once and does not highlight such a mismatch. Filling — as in the `Unity/NetworkSystem` README. Mock addresses never reach the network, rule masks are only matched against them: `https://mock.local` for every host works, different addresses — if rules must tell hosts apart. The http ban applies under the mock too, so keeping mock addresses on https is simpler.

Mock fields:

| Group | Field | Default |
|---|---|---|
| Mock responses | default reaction — for attempts no rule matched | response 404, delay 0.1 s |
| | rules — top to bottom until the first match | empty |
| Transport capabilities | download to file / body from files / forbid redirects | yes / yes / yes |
| | headers that cannot be set | empty |

Upload and download progress are always available in the mock.

**Rule** (`MockRule`):

| Field | Meaning |
|---|---|
| id | the panel refers to the rule by it; non-empty and unique |
| enabled by default | the rule's state until the panel toggles it |
| address mask | `[SerializeReference] Mask`; matched against the address normalized as in the core: scheme, lowercase host, non-default port, path without query |
| method filter | "any" or exactly one method |
| reactions | in attempt order; at least one |
| failure percent | 0…100: the share of attempts that get a transport error instead of the reaction |

**Reaction** (`MockReaction`):

| Field | Meaning |
|---|---|
| kind | response / transport error / no response |
| HTTP code, headers, body | for the "response" kind only; code 100…599; the body is the `TextAsset` if set, otherwise the text |
| delay, s | until the outcome; a finite number ≥ 0 |
| transfer duration, s | progress goes from 0 to 1; a finite number ≥ 0 |

Example of a "503, 503, 200" scenario: a rule with three reactions — two of the "response" kind with code 503 and one with code 200.

### Mock panel

`MockNetworkPanel` is a `MonoBehaviourSingleton` with methods for `UnityEvent`:

| Method | Action |
|---|---|
| `SetOffline(bool)`, `ToggleOffline()` | offline: every attempt is a transport error; network reachability is "no" |
| `SetLatencyMultiplier(float)` | multiplier for reaction delays and durations; a finite number ≥ 0, 0 means instant responses |
| `ForceStatus(int)` | forced status 100…599 with an empty body |
| `ForceTransportError()` | forced transport error |
| `ClearForced()` | clear the forced status and error |
| `EnableRule(string)`, `DisableRule(string)` | enable or disable a rule on top of the asset |
| `ResetAll()` | return the tweaks to the initial state |

Tweaks live only in the current run and are not written to the asset. An invalid value or an unknown id logs a warning and leaves the tweaks unchanged. If the mock is not connected, a warning is logged and nothing changes.

### Verbose logs

Debug settings → `Network Logs`: one line per attempt — request number, attempt number, behavior source (rule, random failure, default reaction, offline, forced mode). The mock never logs the address, headers or body. The "no rule for URL" warning is always logged.

---

## Conditional compilation

All mock code except the panel class is under `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. A release build has no driver. If the mock is still selected in DriverConfig, no driver connects, and the first request fails with the core error "network driver is not connected". The panel class exists in every build so a scene component does not lose its script, but its methods are empty in release.

---

## Architecture

```
Drivers/Mock/
├── Config/        MockNetworkSettings asset, MockRule, MockReaction, MockHeaderEntry, enums
├── Model/         MockTweaks — runtime tweaks; MockAttemptPlan — immutable attempt plan
├── Controllers/   MockTweaksController — tweak operations
│                  MockSettingsController — asset validation
│                  MockReactionController — attempt plan selection
├── Abstractions/  IMockTweaksSource — tweak source for the panel
├── Bus/           MockNetworkBus — the tweak source slot
├── Handlers/      MockNetworkPanel
├── Editor/        editor registration, asset creation
├── MockNetworkDriver(.ExtRun).cs
└── MockAttempt.cs
```

Driver initialization: disconnect from the panel slot → asset (in the editor outside Play Mode — create it if missing) → load exactly one asset from `Resources` → validate → store settings and capabilities → reset tweaks → connect to the slot → write the settings into the core cell through the link (`SetSettingsLink`) → ready signal; on it the core validates the settings. Re-initializing the same instance takes the same path. If the mock validation fails, the driver keeps its previous settings and the panel slot stays empty. If the core rejects the settings, the network stays not ready while the panel slot is already connected.

Registration has two entry points: `[RuntimeInitializeOnLoadMethod]` at application start, and a deferred editor call after import and compilation (in Play Mode it is postponed until the editor returns to Edit Mode). The core accepts the driver only if it is selected in DriverConfig.

---

## Contract

### Choosing an attempt's behavior

By priority:

1. offline → transport error;
2. forced transport error;
3. forced status → response with an empty body;
4. the first active rule matching by method and mask. A rule is active if the tweaks have not disabled it and it is enabled in the asset or by the tweaks. Attempt `n` gets reaction `n`; past the end of the list it gets the last one. Counting is per request and includes the retry after a 401. A random failure replaces the reaction with a transport error with the same timings;
5. the default reaction plus a "no rule for URL" warning.

Tweaks are read when the attempt is created. Reaction timings are multiplied by the multiplier. Branches 1–3 have zero timings.

### Attempt

- A missing body segment file → "body file not found" immediately, overriding any plan, including offline and "no response".
- "No response" → the attempt never completes; the core's timeout aborts it.
- A reaction body larger than the response limit → "size exceeded" after the delay and transfer, like a normal response.
- A 2xx response with a target file → the body is kept in memory and written to the target path only by the "save response file" operation (same procedure as the production driver, `ResponseFileController`). A non-2xx response → body in memory.
- `Abort()` on a created or running attempt → "done" with the transport error "attempt aborted".
- No tick of its own: the attempt advances when the core polls `IsDone`.

### Asset validation

Fast-fail on initialization, at the first error. The message names the asset, rule, reaction, field, value and range. Checked:

- the rule id is non-empty and unique (`Ordinal` comparison);
- the mask is set and valid;
- a rule has at least one reaction;
- the failure percent is 0…100;
- every reaction's delay and duration are finite and ≥ 0;
- a "response" reaction has a code of 100…599 and non-empty header names.

The code of other reaction kinds and the method under the "any" filter are not checked: those fields are hidden and have no effect.

### Configuration self-check

`SelfCheckConfiguration()` — the second wave of the self-check after the core check (the `Core/NetworkSystem` README, "Configuration self-check"). No side effects: the asset is not created, tweaks and the panel slot are not touched. Checked:

- exactly one asset in the `Resources` folders;
- the mock settings — as on initialization (above);
- the found asset is the one the driver was initialized with; otherwise a "reinitialization required" error;
- in the editor — the asset's InfoBox errors (host and environment composition).

Result: `null` on an error (the text is in the log); in the editor — the shared host name list, in a development build — an empty list. The capabilities and forbidden headers snapshot is not compared with the asset: after editing them a reinitialization is required.

---

## Limitations

- Editing the asset in Play Mode is not supported: rules are read on initialization, and validation is not repeated in Play Mode.
- The asset is loaded with `Resources.LoadAll<MockNetworkSettings>("")`, which loads every asset in every `Resources` folder.
- Saving a response file writes the body twice (staging file, then replace), synchronously within a frame.
- In a release build the mock asset stays in `Resources` without its class. What exactly ends up in the build is an acceptance check.

---

## Edge cases

- **No asset in Play Mode or in a build.** Fast-fail on initialization: the asset is created only in the editor outside Play Mode.
- **More than one asset in `Resources`.** Fast-fail with the list of names.
- **The path of the asset to create is taken** (for example, by an asset of a deleted class). The asset is not created, and loading reports "not found in Resources".
- **The asset is outside `Resources`.** It does not count: a new one is created in `Assets/Resources/Settings`.
- **An error in the asset in the editor.** The driver's exception shows in the console and in the DriverConfig info box. See the `Unity/DriverManagerSystem` README.
- **Play Mode without a domain reload.** Not supported (TZ-1 threat model): tweaks from Play Mode may persist in the editor.
