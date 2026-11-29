# NetworkSystem (Unity)

**Namespace:** `Vortex.Unity.NetworkSystem`
**Assembly:** `ru.vortex.unity.networksystem`
**Status:** experimental

> The package was built from a spec and compiled in the editor. The asset's inspector view, dropdowns and tooltips have not been checked. Drivers: UnityWebRequest is in this assembly (`Drivers/Uwr`, see the [README](Drivers/Uwr/README.en.md)); the mock is a separate assembly (`Drivers/Mock`, see the [README](Drivers/Mock/README.en.md)).

---

## Purpose

The Unity layer of the network module: the network settings asset, JSON body providers and the verbose log switch. Request logic lives in `ru.vortex.core.networksystem`.

Features:

- `NetworkSettingsAsset` — an abstract `ScriptableObject` with network settings; implements the core's `INetworkSettings`. The concrete asset is declared by a driver as a subclass
- `JsonUtilityBodyProvider` — a body provider on `JsonUtility`; the default in a new asset
- `NewtonsoftBodyProvider` — a body provider on Newtonsoft Json, in a separate assembly
- The `Network Logs` switch in debug settings

Out of scope:

- Sending requests, the queue, retries, authorization — the core
- Transport — a driver

---

## Dependencies

- `ru.vortex.core.networksystem`, `ru.vortex.core.masksystem`
- `ru.vortex.system`, `ru.vortex.app` — UnityWebRequest driver registration and the application exit signal
- Odin Inspector — inspector attributes
- `com.unity.nuget.newtonsoft-json` — only for the `ru.vortex.unity.networksystem.newtonsoft` assembly: it is compiled when the package is installed (the `VORTEX_NETWORK_NEWTONSOFT` symbol)

---

## Usage

### Settings asset

| Group | Field | Default |
|---|---|---|
| Where to connect | environments: a key and host addresses by name | empty |
| | active environment — a dropdown of environment keys | — |
| Request defaults | attempt timeout, seconds | 30 |
| | retry policy: attempts / base / multiplier / max / jitter / `Retry-After` | 3 / 1 s / 2 / 30 s / 0.2 / yes |
| | default headers | empty |
| | HTTP method of simple requests | `Post` |
| | default body provider | `JsonUtilityBodyProvider` |
| | "address mask → body provider" exceptions | empty |
| Load limits | concurrently running requests | 4 |
| | request body / response size | 10 MB / 20 MB |
| Protection | addresses allowed over http | empty |
| | "address mask → authorization provider" rules | empty |
| | follow redirects for requests with authorization | no |
| | masked header and parameter names | `Authorization` |
| | body length in the log, characters | 1024 |

Rules are checked top to bottom until the first match. All environments must have the same set of host names. An error in the settings is a fast-fail when the driver connects.

### Verbose logs

Debug settings → `Log Settings` → `Network Logs`. Takes effect when the general debug mode is on.

---

## Architecture

```
Unity/NetworkSystem/
├── Config/      NetworkSettingsAsset and its list entries
├── Providers/   JsonUtilityBodyProvider
├── Newtonsoft/  NewtonsoftBodyProvider — a separate assembly
├── Debug/       the log switch (partial DebugSettings)
└── Drivers/     AttemptState and ResponseFileController (shared by drivers),
                 Uwr/ — the UnityWebRequest driver, Mock/ — the mock, a separate assembly
```

The asset stores serializable entries and builds immutable core types from them on demand. The built values are cached and reset when the asset changes.

---

## Contract

### Body providers

| | `JsonUtilityBodyProvider` | `NewtonsoftBodyProvider` |
|---|---|---|
| What is serialized | public fields and private ones with `[SerializeField]`, except read-only fields | properties and fields by Newtonsoft rules |
| Root | an object only; a collection, string, number, `bool` or enum is a fast-fail | any |
| Flattening for `GET` and `HEAD` | by top-level serializable fields, plus `DateTime` and `decimal` | by top-level properties; enums by name |
| A nested object or collection when flattening | a programmer error | a programmer error |
| Settings | — | its own; the project's `JsonConvert.DefaultSettings` has no effect |

Both skip the UTF-8 byte order mark when parsing and return the read result in `ReadResult<T>`, without exceptions.

### Limitations

- `JsonUtility` does not report an error on JSON of a different shape: the read returns an object with empty values.
- `JsonUtility` does not write `DateTime`, `decimal`, dictionaries or properties to JSON.
- Editing the asset in Play Mode is not supported: settings are read when the driver connects.

---

## Edge Cases

- **The Newtonsoft package was removed.** The provider assembly is not compiled; the reference to it in the asset becomes empty, and settings validation fails fast.
- **The active environment is not in the list.** A fast-fail when the driver connects.
- **The body provider cannot flatten.** `GET` or `HEAD` with an object is a fast-fail when the request is launched.
