# NetworkSystem — UnityWebRequest driver

**Namespace:** `Vortex.Unity.NetworkSystem.Drivers.Uwr`
**Assembly:** `ru.vortex.unity.networksystem`
**Status:** experimental

> Built from a spec. Requests to a real server and platform builds, including WebGL, have not been tested. The WebGL capabilities in the table below are assumptions verified by acceptance.

---

## Purpose

The transport for the `ru.vortex.core.networksystem` core on top of `UnityWebRequest`. Translates an attempt prepared by the core into a Unity request, and the outcome back into a core result. Contains no request logic: queue, retries, authorization, timeouts and outcomes stay in the core.

Features:

- Body from memory, or file segments joined into a temporary file
- Downloading the response to a file with safe replacement of the consumer's file
- Aborting reception when the response exceeds the limit: while receiving and by the declared length
- Redirect limit from the asset, and forbidding redirects for a single attempt
- A temporary files folder per run, cleanup of abandoned folders
- `User-Agent` in the form `<product name>/<version>`

Out of scope:

- Status classification, retries, authorization — the core
- Cookies, certificate pinning, proxies, resumable downloads

---

## Dependencies

- `ru.vortex.core.networksystem`, `ru.vortex.core.masksystem`
- `ru.vortex.system` — `Singleton<T>`, driver registration
- `ru.vortex.app` — the application exit signal (`App.OnExit`)
- Odin Inspector — asset layout

---

## Usage

### Enabling the driver

1. `Tools/Vortex/Configs/Drivers Config` → for the `Network` system select `UwrNetworkDriver` → **Save Config**.
2. In the editor the driver registers itself after recompilation. If there is no asset, `Assets/Resources/Settings/UwrNetworkSettings.asset` is created. A new asset is empty — no hosts, no environments: until you fill them in, the asset's InfoBox shows composition errors, and the core reports a settings validation error when the driver connects, such as "active environment key is empty". This is expected.
3. Only the selected driver creates its asset. Switching to the mock does not delete it.

### `UwrNetworkSettings` asset

The common connection settings (`NetworkSettingsAsset`, see the `Unity/NetworkSystem` README) plus the transport fields below.

**Hosts.** The production asset defines the host names the game uses; the mock asset repeats this list. How to fill hosts and environments and what the InfoBox checks — the `Unity/NetworkSystem` README, "Settings asset" section. The addresses here are real: the request goes to the host address of the active environment. Whether UnityWebRequest lets an http address through is decided by the Unity "Allow downloads over HTTP" setting.

Transport fields:

| Group | Field | Default |
|---|---|---|
| UnityWebRequest transport | redirect limit per attempt, ≥ 0; 0 forbids redirects | 32 |

On WebGL the limit is not applied: the browser follows redirects with its own limit.

### Capabilities by platform

| Capability | Desktop and mobile | WebGL |
|---|---|---|
| Download to file | yes | no |
| Body from files | yes | no |
| Upload progress | yes | yes |
| Download progress | yes; only with `Content-Length`, otherwise 0 | same |
| Forbid redirects per attempt | yes | no |
| Headers that cannot be set | Accept-Charset, Accept-Encoding, Access-Control-Request-Headers, Access-Control-Request-Method, Connection, Content-Length, Date, Dnt, Expect, Host, Keep-Alive, Origin, Referer, Te, Trailer, Transfer-Encoding, Upgrade, Via, X-Unity-Version | same list + Cookie, Cookie2, User-Agent |
| Network reachability | `Application.internetReachability` ≠ "not reachable" | same |

The core refuses an unsupported feature before sending instead of "silently not working".

### WebGL: CORS

Requests come from the browser, so the server must answer with CORS headers for the game page's origin; without them the browser withholds the response and the attempt ends with a transport error. The driver cannot see response headers the browser did not expose to scripts. If `Content-Length` is not visible, download progress is 0 and the limit is checked only against the received amount. What is visible on a particular server is an acceptance check. The browser follows redirects. The design relies on it dropping the authorization header on a redirect to another host — verified on a build.

---

## Architecture

```
Drivers/
├── AttemptState.cs                attempt states (shared with the mock)
├── ResponseFileController.cs      moving the response body to the target path (shared with the mock)
└── Uwr/
    ├── UwrNetworkSettings.cs      the asset
    ├── UwrNetworkDriver(.ExtRun).cs
    ├── UwrAttempt.cs              a single attempt
    ├── UwrRunFolder.cs            the run's temporary files folder
    └── Editor/                    editor registration, asset creation
```

Registration has two entry points: `[RuntimeInitializeOnLoadMethod]` at application start, and a deferred editor call after import and compilation. The core accepts the driver only if it is selected in DriverConfig.

Initialization: asset (in the editor outside Play Mode — create it if missing) → load exactly one asset from `Resources` → validate the redirect limit → run folder (first initialization only) → in Play Mode delete foreign folders → write the settings into the core cell through the link (`SetSettingsLink`) → ready signal; on it the core validates the settings, a validation error aborts initialization and the network stays not ready. Re-initializing the same instance re-reads the asset. It does not touch the run folder or running attempts.

The self-check (`SelfCheckConfiguration`) is the second wave after the core check (the `Core/NetworkSystem` README, "Configuration self-check"), without side effects: the asset is not created, the run folder is not touched. It checks: exactly one asset in `Resources`, the redirect limit, whether this is the asset the driver was initialized with (otherwise a "reinitialization required" error), in the editor — the asset's InfoBox errors (host and environment composition). Result: `null` on an error (the text is in the log); in the editor — the shared host name list, outside the editor — an empty list.

### Run folder

`temporaryCachePath/VortexNetwork/<run id>/`. The directory appears on disk with the first temporary file. Files get unique names, so the editor, a build and a project clone on one machine do not interfere. On application exit (`App.OnExit`) the folder is deleted as far as possible. On initialization in Play Mode, foreign subfolders not written to for more than 24 hours are deleted. Busy files are skipped, and an inaccessible folder does not stop the cleanup of the others.

---

## Contract

### Attempt `UwrAttempt`

Lifecycle: created → running → done → disposed. Run once. "Abort" and "dispose" are allowed in any state and repeatedly. No tick of its own: the attempt advances when the core polls `IsDone`. On entering "done" the Unity request is released immediately.

- **Body.** Bytes only — sent from memory. File segments present — at start all segments are joined into a temporary file, and the body is sent from it. An empty body — no upload handler. The request's `Content-Type` is also set on the upload handler.
- **Segment file not found** → "body file not found", nothing is sent. Other I/O failures at start → a transport error with a message, not an exception.
- **Response limit.** The received amount is compared with the limit on every poll. Exceeded → reception is aborted, "size exceeded". A declared length above the limit → the same, without waiting for the body. The length counts only for responses with a body: the method is not `HEAD`, the code is not 1xx, 204, 304. Tolerance — the amount received within one frame.
- **Outcome.** An HTTP code with `Success` or `ProtocolError` → a response; a 3xx with a transport error (redirects forbidden, limit exhausted) → also a response. Anything else → a transport error with Unity's text. The core classifies the code.
- **Response to file.** 2xx → the body stays in the temporary file and is moved to the target path only by the "save response file" operation. Non-2xx → the body is read into memory and the temporary file is deleted: the core saves the file only on success, and the consumer needs the error body.
- **`Abort()`** on a created or running attempt → "done" with the transport error "attempt aborted".
- Unity's built-in timeout is 0: the core handles timeouts.

### Saving the response file (`ResponseFileController`)

The body is copied to a staging file next to the target, then this file replaces the target (`File.Replace` with a backup of the old one) or is moved into place (`File.Move`) if there was no target. A failed replace restores the previous file. Any I/O failure → `false` with a message; the consumer's file is not corrupted. The target directory is not created: its absence is a failure. The staging and backup files are named `.vortex-network-<guid>.partial` and `.backup`.

### Logs

The driver never logs addresses, headers or bodies: the core does that, masking secrets.

---

## Limitations

- **Joining a body from files is synchronous:** a large file stalls the frame when the attempt starts.
- **Saving the response file is synchronous and writes the body twice:** a copy to the staging file, then the replace.
- **A response to memory** (`DownloadHandlerBuffer`) is accumulated in full up to the limit. Whether Unity reserves memory by the declared length before the first poll has not been verified — an acceptance check.
- `Expect: 100-continue` cannot be turned off: the header is in the cannot-be-set list, and `useHttpContinue` is left at its default.
- `User-Agent` is taken from `Application.productName` as is, including spaces and non-ASCII characters. The request's header wins: if the request sets its own `User-Agent`, the driver does not set one.
- The asset is loaded with `Resources.LoadAll<UwrNetworkSettings>("")`, which loads every asset in every `Resources` folder.
- The limit is checked only when the core polls: while the main loop is stalled (for example, a minimized application), the overrun is bounded by the pause, not by a frame.

---

## Edge cases

- **No asset in Play Mode or in a build.** Fast-fail on initialization.
- **More than one asset in `Resources`.** Fast-fail with the list of names.
- **A negative redirect limit.** Fast-fail on initialization: in Unity a negative value means "unlimited".
- **Another instance deleted the run folder.** The directory is recreated before the next temporary file. Races between instances over the temporary folder are outside the threat model.
- **Exit while the core releases attempts later.** The folder is deleted as far as possible; a leftover empty directory is picked up by the next run's cleanup.
