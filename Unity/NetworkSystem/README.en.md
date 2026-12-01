# NetworkSystem (Unity)

**Namespace:** `Vortex.Unity.NetworkSystem`
**Assembly:** `ru.vortex.unity.networksystem`
**Status:** experimental

> The package was built from a spec. The asset's inspector view, dropdowns and tooltips have not been checked. Drivers: UnityWebRequest is in this assembly (`Drivers/Uwr`, see its README); the mock is a separate assembly (`Drivers/Mock`, see its README).

---

## Purpose

The Unity layer of the network module: the network settings asset, JSON body providers and the verbose log switch. Request logic lives in `ru.vortex.core.networksystem`.

Features:

- `NetworkSettingsAsset` — an abstract `ScriptableObject` with network settings; implements the core's `INetworkSettings`. The concrete asset is declared by a driver as a subclass
- `JsonUtilityBodyProvider` — a body provider on `JsonUtility`; the default in a new asset
- `NewtonsoftBodyProvider` — a body provider on Newtonsoft Json, in a separate assembly
- `[HostField]` — a string field attribute: a dropdown of host names from the network settings
- `QueryTarget` — a serializable request target for handler fields: method, host name, path; creates the request
- The `Network Logs` switch in debug settings

Out of scope:

- Sending requests, the queue, retries, authorization — the core
- Transport — a driver

---

## Dependencies

- `ru.vortex.core.networksystem`, `ru.vortex.core.masksystem`
- `ru.vortex.system`, `ru.vortex.app` — UnityWebRequest driver registration and the application exit signal
- `ru.vortex.unity.editortools` — the searchable dropdown for `[HostField]` (editor only)
- Odin Inspector — inspector attributes
- `com.unity.nuget.newtonsoft-json` — only for the `ru.vortex.unity.networksystem.newtonsoft` assembly: it is compiled when the package is installed (the `VORTEX_NETWORK_NEWTONSOFT` symbol)

---

## Usage

### Settings asset

| Group | Field | Default |
|---|---|---|
| Where to connect | shared list of host names | empty |
| | environments: a key and host addresses by names from the shared list | empty |
| | active environment — a dropdown of environment keys | — |
| Request defaults | attempt timeout, seconds | 30 |
| | retry policy: attempts / base / multiplier / max / jitter / `Retry-After` | 3 / 1 s / 2 / 30 s / 0.2 / yes |
| | default headers | empty |
| | HTTP method of simple requests | `Post` |
| | default body provider | `JsonUtilityBodyProvider` |
| | "address mask → body provider" exceptions | empty |
| Load limits | concurrently running requests | 4 |
| | request body / response size | 10 MB / 20 MB |
| Protection | "address mask → authorization provider" rules | empty |
| | follow redirects for requests with authorization | no |
| | masked header and parameter names | `Authorization` |
| | body length in the log, characters | 1024 |

Rules are checked top to bottom until the first match. All environments must have the same set of host names — it is defined by the shared list. An error in the settings is a fast-fail when the driver connects.

Host addresses may be `http` or `https`. Whether http is allowed in a build is decided by the platform: the Unity "Allow downloads over HTTP" setting (Player Settings), Android and iOS policies. If it allows http, the Network Hosts check gives a warning (the `Unity/DataTestsSystem` README). A token never goes over http: an authorization rule that matches an http address is a fast-fail.

Each host address in an environment has a "Выкл" (Off) checkbox: the host is disabled in this environment, requests to it are not sent and complete at once with `HostDisabled` (the `Core/NetworkSystem` README); the address is not used or checked and may be empty. This turns a site off for environments where it does not work or must not interfere; the consumer gets "no data" without an error (ResourceSync — the cache does not change).

In the inspector, an InfoBox above the environments lists composition errors: an empty or duplicate environment key, an environment without addresses, a name not from the shared list, an empty address of a non-disabled host, no address for a name from the list. The "Синхронизировать" (Sync) button adds the missing names from the shared list to every environment with an empty address; extra names are not removed. The same errors are part of the driver self-check (`SelfCheckConfiguration`), so the Network Hosts check shows them too (the `Unity/DataTestsSystem` README).

### Asset setup example

Two servers (`api` — the game API, `cdn` — banner delivery) in three environments:

```
Куда обращаться (Where to connect)
  Host Names:            api
                         cdn
  Environments:
    Key: dev             api  → https://dev-api.example.com
                         cdn  → https://dev-cdn.example.com
    Key: mock            api  → https://mock.local
                         cdn  → https://mock.local
    Key: prod            api  → https://api.example.com
                         cdn  → https://cdn.example.com
  [Синхронизировать]
  Active Environment Key: prod
```

Fill order: names in "Host Names" → environments with keys → "Синхронизировать" (every environment gets `api` and `cdn` rows with empty addresses) → addresses → the active environment. A request names only the host; the core takes the address from the active environment, so switching environments touches neither code nor handlers.

### Request target in a handler: `QueryTarget`

A handler stores where and with which method to call — a `QueryTarget`; the request is created on call: `Query` is single-use and is not stored in a field.

| Field | Meaning | Default |
|---|---|---|
| `method` | HTTP method | `Get` |
| `host` | host name from the shared list of the network settings — a `[HostField]` dropdown | empty |
| `path` | path relative to the host address, no parameters; taken as is | empty |

The target has no scheme, address or port: they come from the active environment by host name, so switching environments does not touch handlers. Parameters, body and handlers are set in the chain of the created request. The target does not validate values: an unknown host name is a fast-fail when the request is launched.

```csharp
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Unity.NetworkSystem.Model;

public class BannersLoadHandler : MonoBehaviour
{
    [SerializeField] private QueryTarget banners = new(QueryMethod.Get, "cdn", "banners");
    [SerializeField] private QueryTarget events = new(QueryMethod.Post, "api", "events");
}
```

In the prefab YAML (the method is the enum value number: `Get` = 0, `Post` = 1, `Put` = 2, `Patch` = 3, `Delete` = 4, `Head` = 5):

```yaml
  banners:
    method: 0
    host: cdn
    path: banners
  events:
    method: 1
    host: api
    path: events
```

**Alternative — three separate fields.** When a target is inconvenient (e.g. code sets the method, and the inspector holds only the host and path), declare the fields separately, the host with `[HostField]`:

```csharp
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Unity.NetworkSystem.Attributes;

public class BannersLoadHandler : MonoBehaviour
{
    [SerializeField] private QueryMethod method = QueryMethod.Get;
    [SerializeField, HostField] private string host;           // dropdown: api, cdn
    [SerializeField] private string path = "banners";          // relative to the host, no parameters
}
```

```yaml
  method: 0
  host: cdn
  path: banners
```

The request is built from them with the core chain — `Network.Create(method).SetHost(host).SetPath(path)` (namespaces `Vortex.Core.NetworkSystem.Bus` and `.Controllers`); the rest is as in "Calling a request".

Inside a settings asset `[HostField]` takes names from that asset's shared list; elsewhere — from the shared lists of all network settings assets in the project. A name missing from the list is drawn red with a "нет в настройках связи" (not in network settings) mark; "×" clears the field. A typo not caught in the inspector is a fast-fail when the request is launched: "unknown host name".

### Calling a request

The handler's targets, a request with waiting and reading the response:

```csharp
using Cysharp.Threading.Tasks;
using Vortex.Core.NetworkSystem.Controllers;   // the SetParameter/… chain, Send, WaitAsync, Read, GetResult
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;

private async UniTaskVoid Load()
{
    var query = banners.CreateQuery()           // method, host and path from the target; the address — from the active environment
        .SetParameter("lang", "en")             // parameters — separate from the path
        .SetToken(destroyCancellationToken)     // destroying the handler cancels the request
        .Send();

    await query.WaitAsync();                    // cancellation, timeout, errors — an outcome, not an exception
    if (query.Outcome.Value == QueryOutcome.Success)
    {
        var read = query.Read<BannerList>();    // response body via the body provider from the settings
        if (read.Status == ReadStatus.Success)
            Show(read.Value);
        else
            Debug.LogWarning($"Banners not parsed: {read.Message}");
    }
    else
        Debug.LogWarning($"Banners not loaded: {query.Outcome.Value}, code {query.Result?.StatusCode}");

    query.GetResult();                          // take the request out of the registry — exactly once
}
```

Without waiting — a handler and auto-release; `GetResult` is not called then:

```csharp
events.CreateQuery()
    .SetObject(new EventDto { name = "banner_shown" })   // body — an object via the body provider
    .SetAutoRelease(true)                                // leaves the registry on completion by itself
    .OnOutcome(q => Debug.Log($"Event: {q.Outcome.Value}"))
    .Send();
```

Without a target the request is built with the same core chain: `Network.Create(method).SetHost(host).SetPath(path)` — `CreateQuery()` does exactly this. Retries, timeout, headers and authorization come from the network settings unless the request sets its own. More on requests — in the `Core/NetworkSystem` README.

### Verbose logs

Debug settings → `Log Settings` → `Network Logs`. Takes effect when the general debug mode is on.

---

## Architecture

```
Unity/NetworkSystem/
├── Attributes/  HostFieldAttribute
├── Config/      NetworkSettingsAsset and its list entries
├── Editor/      HostFieldAttributeDrawer — Odin drawer (#if UNITY_EDITOR)
├── Model/       QueryTarget — a request target for handler fields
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
- **The body provider cannot flatten.** `GET` or `HEAD` with an object is a fast-fail when the request is launched.
