# NetworkSystem (Core)

**Namespace:** `Vortex.Core.NetworkSystem`
**Assembly:** `ru.vortex.core.networksystem`
**Platform:** .NET Standard 2.1+
**Status:** experimental

> The package was built from a spec and checked by code reviews. Drivers — UnityWebRequest and the mock (the `Unity/NetworkSystem` README). End-to-end request runs in Play Mode and requests to a real server have not been done. The public surface may change.

---

## Purpose

The core of HTTP and HTTPS exchange: building a request, queueing, retries, authorization, progress observation and reading the response. Transport is plugged in as a driver.

Features:

- `Network` — the entry point: request creation, one-line simple methods, the registry of active requests, the network switch, token source registration
- `Query` — the request model: parameters, observable state, outcome and progress, the response
- Chained building: address (a host from settings or a full URL, path, parameters), five body kinds, headers, timeout, retries, cancellation, a response file, handlers
- A queue with a limit on concurrently running requests
- Policy-based retries with growing delay, jitter and `Retry-After` support
- Authorization by "address mask → provider" rules: the token comes from a source registered by game code; after a 401 response there is one retry with a new token
- Reading the response body into an object on demand, through a body provider
- Logs with masking of header, parameter and form field values
- A connection configuration self-check for editor data checks: the core check, then the driver's

Out of scope:

- Transport (`UnityWebRequest`, mock) — a driver, a separate package
- The settings asset and JSON providers — `ru.vortex.unity.networksystem`
- Storing and refreshing the token — the token source in game code
- Cookies, response caching, certificate pinning — platform transport
- Validating response content — the consumer

---

## Dependencies

- `ru.vortex.system` — `SystemController`, `Singleton`
- `ru.vortex.extensions` — reactive values (`EnumData`, `FloatData`), `ActionExt`
- `ru.vortex.core.masksystem` — address masks in rules
- `ru.vortex.logger`, `ru.vortex.settings`, `ru.vortex.app` — logs, the verbose log switch, the exit event
- UniTask — awaiting

---

## Usage

A request with a result:

```csharp
var query = Network.Create(QueryMethod.Get)
    .SetHost("api")                 // host name from the network settings
    .SetPath("profile")
    .SetParameter("id", 42)
    .Send();

await query.WaitAsync();            // cancellation, timeout and errors are an outcome, not an exception
if (query.Outcome.Value == QueryOutcome.Success)
{
    var read = query.Read<Profile>();
    if (read.Status == ReadStatus.Success)
        Show(read.Value);
}

query.GetResult();                  // take the request out of the registry; once
```

A fire-and-forget request and the simple methods:

```csharp
Network.Create(QueryMethod.Post)
    .SetHost("api").SetPath("events")
    .SetObject(new EventDto { name = "start" })
    .SetAutoRelease(true)           // leaves the registry by itself on completion
    .OnOutcome(q => Log(q.Outcome.Value))
    .Send();

Network.Send("api", "events", new EventDto { name = "start" });
var done = await Network.SendAsync("api", "login", new LoginDto());
```

A token source (the key is the one named by the authorization provider in settings):

```csharp
Network.RegisterTokenSource("main", (needNew, exit) => auth.GetTokenAsync(needNew, exit));
```

---

## Architecture

```
Core/NetworkSystem/
├── Bus/            Network — the entry point and request execution (partial files)
├── Controllers/    request building and operations, address, body, headers, retries, logs
├── Model/          Query, QueryRegistry, Result, ReadResult, RetryPolicy, UrlData; Body/, Enums/
├── Config/         network settings interfaces, "mask → provider" rules
├── Driver/         PreparedAttempt, AttemptResult, INetworkAttempt, BodySegment
├── Providers/      BodyProvider, AuthProvider — abstractions
└── INetworkDriver.cs
```

- **The model is passive.** `Query` holds data; only `Network` writes to it. Reactive fields are locked with an owner key.
- **A single writer.** Only the request's own execution changes its progress. Consumer operations on an unfinished request leave a request for it.
- **Write first, notify after.** A transition is written in full, then handlers and subscribers are called.
- **The driver is thin.** It performs one attempt; the queue, retries, timeout and authorization live in the core.

---

## Contract

### State and outcome

States (`QueryState`): `Building` → `Queued` → `Running` ⇄ `WaitingRetry` → `Completed` → `Released`.

| Outcome (`QueryOutcome`) | When |
|---|---|
| `Success` | a 2xx response |
| `NotModified` | a 304 response |
| `Redirect` | a 3xx response, the redirect was not followed |
| `ClientError` | a 4xx response; the token was not obtained |
| `ServerError` | a 5xx response |
| `Network` | a transport error; an internal execution error |
| `Timeout` | an attempt or the wait for a token exceeded the timeout |
| `SizeExceeded` | the request body or the response is over the limit |
| `BodyError` | a multipart part file is missing at send time |
| `ResponseFileError` | a 2xx response was received but could not be saved to the target path (no directory, file locked, no space); a local failure — never retried, the response status and headers stay in `Result` |
| `Cancelled` | the external cancellation token, `Release` before completion, application exit |
| `NetworkDisabled` | `Network.IsEnabled == false` |
| `HostDisabled` | the request host is disabled in the active environment: nothing was sent, no response, no retries |

Completion order: `Result` → `Outcome` → outcome handler → `State = Completed` → state handler.

### Request operations

| Operation | Rule |
|---|---|
| `Send` | only for a request being built; a second launch is a fast-fail. Execution starts on the next frame |
| `WaitAsync` | waits for completion; throws nothing for the request outcome |
| `GetResult` | available once the outcome is assigned, once; a fast-fail for an auto-release request |
| `Release` | a completed request is released; for an unfinished one it is a cancel request — outcome `Cancelled` on the nearest frame |
| `Read<T>` | once `Result` exists; a fast-fail with a response file; the result is returned in `ReadResult<T>` |

Writing to a request after launch is a fast-fail.

### Address: host name and environments

- `SetHost(name)` — the address base is taken by host name from the active environment of the network settings; `SetUrl(fullUrl)` — a full address bypassing environments. Each resets the other. The path is joined with exactly one slash; parameters go through `SetParameter`, not inside the path. A path joined to a full address with `?` parameters is a fast-fail in `Send`: the path would end up inside a parameter value.
- An environment (`NetworkEnvironment`) is a key, "host name → address" pairs and the names of hosts disabled in it (`DisabledHosts`). The active environment is chosen in the settings and does not change at runtime.
- **Disabled host.** A request to a host disabled in the active environment (`SetHost`) is not sent: the address is not built or checked, there is no body or rules, and on the next frame the request completes with `HostDisabled`, without retries. It is not an error — only the verbose log mentions it; the consumer decides what to do without data. This turns a host off for environments where the site does not work or must not interfere. A request by full address (`SetUrl`) is not affected by environments.
- All environments have the same set of host names, so code and handlers name a host and do not depend on the environment. The core checks this when the driver connects (fast-fail): an empty or duplicate environment key, a duplicate host name, an address of a non-disabled host that is not absolute `http`/`https` or contains a login and password, `?` parameters or a `#` fragment, a disabled host missing from the environment's hosts, a name set that differs from other environments, the active environment not found.
- How host names and environments are set in the asset and how to pick a host in a handler field — the `Unity/NetworkSystem` README.
- A name missing from the active environment is a fast-fail in `Send`: "unknown host name".

### Retries and authorization

- Retries are allowed by default only for `GET`; `SetRetry` changes this per request.
- Delay: `min(base × multiplier^(n−1), max)` with jitter. `Retry-After` (seconds or an HTTP date) not above the max delay sets the delay; above it, retries stop.
- A request with authorization gets its token before taking a slot. Calls to one source run one at a time and are shared; the wait for a token is limited by the attempt timeout.
- After a 401 there is one retry with a new token, outside the policy count.
- A request with authorization does not follow redirects by default. A token is never sent over http.

### Logs

Verbose logs are enabled by a debug settings switch. An unsuccessful outcome is always logged as a warning, except `Cancelled`, `NetworkDisabled` and `HostDisabled`. Values of masked names and authorization headers are replaced.

### Configuration self-check

`Network.SelfCheckConfiguration()` — for editor data checks (the Network Hosts check in the `Unity/DataTestsSystem` README). If a driver is connected but the network is not initialized (`IsInit == false`), the result is `null` with a driver connection error: the reason was logged on connection, and after the fix a reinitialization (script recompilation) is required; the waves do not run. Otherwise there are two waves:

1. The core checks the settings the driver provides, the same way as on connection.
2. Only if the first one passed — `INetworkDriver.SelfCheckConfiguration()`: the driver adds what the core cannot see — its own settings source, transport parameters, and that the source provides the same settings object the core has checked.

| Result | When |
|---|---|
| `null` | No driver is connected, its connection failed, or an error was found; the text is in the log |
| Host names | No errors, editor |
| Empty list | No errors, outside the editor: host names are not exposed at runtime |

The driver method alone is not a full check. The state of the network and the driver does not change.

### Limitations

- Main thread only. Waits poll once per frame through `UniTask.Yield()` — the Unity player loop is required.
- `http` and `https` only. The core does not decide whether `http` is allowed — that is a platform setting (in Unity — "Allow downloads over HTTP", Android and iOS policies). A token never goes over `http`.
- No driver change at runtime: replacing it with another instance is a fast-fail.
- Body and response byte arrays are passed by reference, without a copy.
- Entering Play Mode without a domain reload is not supported: static state survives the run.

---

## Edge Cases

- **`Release` or `GetResult` from a completion handler.** The request is only marked; it leaves the registry after the notifications are sent.
- **Application exit from a handler.** Processed after the current transition has been fully sent out.
- **Exit with an untaken request.** `GetResult` on such a request works once even after the exit.
- **Cancellation on the last frame of an attempt.** Cancellation beats the result: outcome `Cancelled`, the response file is not saved.
- **The token source returned empty or threw.** Outcome `ClientError`; after a 401 the 401 response stays in `Result`.
- **The token source hangs.** Requests under that key end by timeout; there is no second call to the source.
- **An exception in a handler or subscriber.** Logged; the transition is not interrupted.
- **A repeated parameter name in the chain.** The value is replaced in place, and a warning is logged.
- **An unknown host name.** `Send` throws, the request stays in building and does not enter the registry.
- **Subscribing to `Network.OnInit`.** On connection the core gives the driver a link to its settings cell (`INetworkDriver.SetSettingsLink`, like the database index) and subscribes to the driver's own ready signal before the base does. During initialization the driver writes its settings through the link and reports readiness; the core validates them before the base declares the system ready. So the network is ready for `Send` in any `Network.OnInit` handler, whatever the subscription order. An error in the settings aborts the driver initialization: `OnInit` does not fire.
- **Network not initialized.** While `Network.IsInit == false` (no driver connected, its initialization in progress or failed), any call into the network is a fast-fail "network not ready". Reconnecting resets the settings first: changing the driver suspends the package.
- **Response file path.** An empty path, one with invalid characters or one pointing to a directory is a fast-fail in `Send`. The disk state is not checked at launch: a missing directory, a locked file or no space gives the `ResponseFileError` outcome after the response, without a retry.
