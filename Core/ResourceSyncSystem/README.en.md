# ResourceSyncSystem (Core)

**Namespace:** `Vortex.Core.ResourceSyncSystem`
**Assembly:** `ru.vortex.core.resourcesync`
**Platform:** .NET Standard 2.1+
**Status:** experimental

> The package was built from a spec and checked by code reviews. It has not yet been run through the acceptance scenarios or tested against a real server. The public surface may change.

---

## Purpose

Updates game data from a server without shipping a new build. A provider requests the data and turns the response into a string. The last successful response is kept in the global save and is available in later launches and offline.

Features:

- `ResourceSync` — bus: start a provider by key, read a cache entry, cache readiness, result event
- `IResourceProvider` — provider contract: build the query, parse the response into a string or a refusal
- `ResourceResult` — run result: key, argument, query, value or failure reason
- Cache "provider key → string" in the global save; entries of providers removed from the settings are purged at startup
- Two separate readiness states: the cache is readable offline, queries go out only once the network is ready
- One cache writer. Every run with a known key ends with exactly one result event

Out of scope:

- Transport, queue, retries, timeouts — the network core (`Vortex.Core.NetworkSystem`)
- String format and response content validation — provider and consumer
- Settings asset, provider base class, kit providers and views — `ru.vortex.unity.resourcesync`
- Protecting the cache from player edits

---

## Dependencies

- `ru.vortex.core.networksystem` — `Network`, `Query`
- `ru.vortex.save` — `GlobalSaveController`, cache module `IGlobalData`
- `ru.vortex.core.statevalve` — readiness valves
- `ru.vortex.system` — system controller base: network readiness (`Network.OnInit`)
- `ru.vortex.logger`, `ru.vortex.settings`, `ru.vortex.extensions` — log, verbose log toggle, extensions
- UniTask — waiting for the query and deferred result delivery

Enabled by a toggle in SdkSettings (define `USING_VORTEX_RESOURCE_SYNC`). The bus, the provider contract and the result types always exist. The cache and the controller compile only when the package is enabled.

---

## Usage

Consumer: read the cache first, then subscribe to updates.

```csharp
private void OnEnable() => ResourceSync.OnReady += Show;

private void OnDisable()
{
    ResourceSync.OnReady -= Show;            // removes from the queue if readiness has not happened yet
    ResourceSync.OnResult -= OnResult;
}

private void Show()
{
    Apply(ResourceSync.TryGet("news", out var value) ? value : null);   // null — preset data
    ResourceSync.OnResult -= OnResult;
    ResourceSync.OnResult += OnResult;
}

private void OnResult(ResourceResult result)
{
    if (result.Key == "news" && result.Value != null)
        Apply(result.Value);                 // failure — display unchanged
}
```

On-request run (the `data` argument is passed to the provider):

```csharp
ResourceSync.Request("news", "ru");
```

**Control by complex conditions** is a special case of the on-request run. Your own handler in the application code watches the conditions (quests, game state) and calls `ResourceSync.Request(key, data)`.

---

## Architecture

```
ResourceSyncSystem/
├── Bus/
│   ├── ResourceSync.cs                  # bus (always present)
│   ├── ResourceSyncExtGates.cs          # readiness valves, OnReady queue
│   └── ResourceSyncBootstrap.cs         # self-start entry for the Unity layer
├── Controllers/
│   ├── ResourceSyncController*.cs       # commit controller: init, run, log
│   └── ResourceCacheController.cs       # read, write and purge of the cache module
├── Model/
│   ├── ResourceResult.cs                # run result
│   ├── ResourceParseResult.cs           # provider verdict
│   ├── ResourceCacheData.cs             # global save module
│   └── Enums/ResourceLaunchMode.cs
├── Providers/IResourceProvider.cs       # provider contract
├── Debug/                               # partial SettingsModel: ResourceSyncDebugMode
└── ResourceSyncTools.cs                 # fail-fast and safe log
```

Provider run flow:

```
Request(key, data)
  ├── unknown key / package not initialized → exception to the caller, no event
  ├── cache or network not ready → failure ("cache not ready" / "network not ready"), cache untouched
  ├── provider.CreateQuery(data) → Send → WaitAsync → GetResult
  ├── provider.Parse(query, data, cached)
  ├── line breaks → "\n"; length limit; XML-valid characters
  ├── value changed → write to the in-memory module + Commit
  └── OnResult(result)                    — always after Request returns
```

---

## Contract

### Bus `ResourceSync`

| Member | Behavior |
|---|---|
| `Request(key, data)` | Starts a provider. Exactly one `OnResult` event, always after the call returns. `null` or empty key, unknown key, call before the package is initialized — exception to the caller, no event |
| `TryGet(key, out value)` | Whether an entry exists. An empty string is an entry. `null` key — exception |
| `OnReady` | Deferred subscription to cache readiness: before readiness the handler is queued and called once; after — called immediately |
| `OnResult` | Shared result event of every provider; the consumer filters by key. A subscriber exception is logged and does not affect the others |

With the package disabled: `TryGet` → `false`; `OnReady` runs immediately; `Request` raises a "package disabled" failure.

### Consumer contract

1. In `OnReady` read the cache (`TryGet`), then subscribe to `OnResult`. Reading before readiness is a consumer error.
2. Cache data takes priority over the built-in preset; how to merge is up to the consumer.
3. The event arrives right after the response. The cache entry is for the next session.
4. The kit views are the reference implementation (README `Unity/ResourceSyncSystem`).

### Readiness

- **Cache** — the global save is read, settings are validated, stale entries are removed. The cache is shown offline too.
- **Network** — the network core has its driver and settings: by network readiness (`Network.OnInit`), which the network declares after checking the driver settings. Before that `Request` gives a "network not ready" failure, without an exception. "On start" providers wait for this readiness.
- Each readiness only opens during a launch.
- No network or save driver — the package does not crash: the corresponding readiness simply never comes.
- Self-start failed (settings asset error) — `OnReady` never comes.

### Provider `IResourceProvider`

Implemented through the Unity-layer base class `ResourceProvider<TContent>`: the settings asset does not accept a direct interface implementation.

| Member | Meaning |
|---|---|
| `Key` | Cache entry key and address for `Request`. Non-empty, unique, constant during a launch |
| `LaunchMode` | `OnRequest` — on request only; `OnStartAndRequest` — also once at startup |
| `CreateQuery(data)` | A new, unsent query. Sending, waiting and taking are owned by the package |
| `Parse(completed, data, cached)` | Verdict on **any** completed query: `ResourceParseResult.Success(value)` or `Failed(error)`. The provider decides what success is (404 — "no data yet", 304 — the previous entry `cached`) |

Rules for implementations:

- **Response order is not guaranteed**: the network queue orders starts, not completions. A provider that appends data merges it with the current entry through `cached` at parse time.
- A repeated run while the previous query of the same provider is in flight is not merged by the package. Own queueing and batching are up to the provider.
- **Response content validation** before success is the provider's job. The length limit and the cache write are the package's; the provider does not truncate the string.
- The package gives no shared context (app version, platform, language) — the provider gets it itself.
- An expected refusal is `Failed`. An exception from any method is turned into a failure and a log error; other providers keep working.
- `Parse` also receives a cancelled query (`Cancelled`, application exit). The only sensible verdict for it is a refusal: the cache should not change on exit.

### Result `ResourceResult`

| Field | Meaning |
|---|---|
| `Key`, `Data` | Whose result and with which argument; for a startup run `Data = null` |
| `Outcome` | The network query outcome (`QueryOutcome`). `null` — not sent |
| `Response` | The server response (network `Result`: code, headers, body, message) — read-only. `null` — not sent or no response. The query itself is not given to subscribers: sending and release are owned by the package |
| `Value` | The string on success (may be empty), already written to the in-memory cache. `null` — failure |
| `Error` | Failure reason outside the network: not ready, package disabled, exception, parse refusal, limit, invalid characters. Network reasons are in `Outcome` and `Response` |

### Cache

- Global save module with key `Vortex.ResourceSync`; the key does not change after release.
- No entry — "nothing". An entry (an empty string included) — the last successful result. `null` in the save reads as "no entry".
- A failure does not change the entry. A success with the same value does not rewrite the save.
- Line breaks `\r\n` and `\r` are converted to `\n` before the limit check and the write: that is how the save stores strings. The value in the cache, in the result and in `cached` of the next parse is already converted.

### Log

- Errors are always logged: exceptions, limit exceeded, invalid characters, provider contract violations.
- Verbose log — by the `DebugSettings` toggle (`ResourceSyncDebugMode`): key, `data`, network outcome and code, value length, reason, duration.
- The value content is never logged.

---

## Limitations

| Limitation | Reason |
|---|---|
| Length limit and save growth | The save is rewritten entirely on every commit. Large entries should be capped by the limit in the settings asset |
| A string with characters invalid in XML 1.0 is a failure | Such a character would break the write of the whole global save |
| Lowering the limit in a new version does not purge old long entries | Loaded data is not fixed up; the next successful response replaces the entry |
| Disabling the package loses the cache | The save drops data of a module with no type; re-enabling starts with an empty cache |
| A provider key equal to the string `null` is lost when the save is read | A property of the save serializer; keys are set by the developer |
| A failure deferred to the next frame may not reach subscribers on application exit | There may be no frames after exit |

---

## Edge cases

| Situation | Behavior |
|---|---|
| Offline, 5xx, parse refusal | Failure with a reason, cache unchanged |
| Exit during a query | The core cancels the query (`Cancelled`) → failure, cache unchanged |
| Network disabled (`Network.IsEnabled = false`) | `NetworkDisabled` in `Outcome`, cache unchanged |
| Exception in `CreateQuery` / `Parse` | Failure, log error; other providers keep working |
| Provider sent or released the query itself | Contract error in the log, failure |
| `OnResult` subscriber exception | Logged; the write and notification of others are not broken |
| Provider removed from the settings | Its entry is removed at the next launch |
| Save change subscriber exception during commit | Logged; the in-memory write is done, the result is delivered |
