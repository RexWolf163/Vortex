# System (Core)

**Namespace:** `Vortex.Core.System.Abstractions`, `Vortex.Core.System.Abstractions.Timers`, `Vortex.Core.System.Abstractions.SystemControllers`, `Vortex.Core.System.ProcessInfo`, `Vortex.Core.System.Enums`, `Vortex.Core.System`, `Vortex.Core.System.Models`
**Assembly:** `ru.vortex.system`
**Platform:** .NET Standard 2.1+

---

## Purpose

Foundational abstractions package of the framework. Defines base patterns used by all other systems: singleton, system controller with driver architecture, process interface for async loading, and calendar-based timer.

Capabilities:

- `Singleton<T>` — generic singleton with lazy initialization
- `SystemController<T, TD>` — controller with pluggable driver and initialization queue
- `ISystemDriver` — interface for platform-dependent drivers
- `DriversGenericList` — white-list of valid controller → driver pairs
- `DriverInitRegistry` / `DriverInitState` — per-system driver connection marks: whether connection started and whether it completed
- `IProcess` / `ProcessData` — interface and data for async processes in `Loader`
- `DateTimeTimer` — `DateTime`-based timer, works offline
- `SystemModel` — base class for data models
- `IDataSource` — contract for a data source exposing references to data objects, with a link-replacement event (`OnUpdateLink`)
- `IDataStorage : IDataSource` — typed getter `GetData<T>()` on top of the source
- `AppStates` — application state enumeration
- `INeedDelay` — "object is not yet ready" contract (resource loading, async initialization, etc.)
- `DelayedObserver` — observer over a set of `INeedDelay`: waits for all to become ready, aggregates errors

Out of scope:

- Concrete driver implementations — Unity layer
- Process loader (`Loader`) — `LoaderSystem`
- Concrete system controllers — separate packages

---

## Dependencies

| Dependency | Purpose |
|------------|---------|
| UniTask | `UniTask`, `CancellationToken` (in `IProcess`) |

This package has no dependencies on other Vortex packages. It is the root dependency for the entire framework.

---

## Usage

### Creating a system controller

```csharp
public interface IMyDriver : ISystemDriver
{
    string LoadConfig();
}

public class MySystem : SystemController<MySystem, IMyDriver>
{
    protected override void OnDriverConnect()
    {
        var config = Driver.LoadConfig();
    }

    protected override void OnDriverDisconnect() { }
}
```

### Using DateTimeTimer

```csharp
var timer = new DateTimeTimer(TimeSpan.FromMinutes(30));

if (!timer.IsComplete())
{
    var remains = timer.GetTimeRemains();
    Console.WriteLine($"Remaining: {remains.Minutes}m {remains.Seconds}s");
}
```

### Deferred system subscription

```csharp
Database.OnInit += () =>
{
    // Called immediately if Database is already initialized
    // Or deferred until initialization
    var record = Database.GetRecord<MyRecord>("id");
};
```

### IProcess for Loader

```csharp
public class MyDriver : Singleton<MyDriver>, IMyDriver, IProcess
{
    public ProcessData GetProcessInfo() => _processData;

    public async UniTask RunAsync(CancellationToken ct)
    {
        _processData = new ProcessData("My System") { Size = 10, Progress = 0 };
        // loading ...
    }

    public Type[] WaitingFor() => new[] { typeof(Database) };
}
```

### Waiting for a group of loaders (DelayedObserver)

```csharp
INeedDelay[] loaders = { spineLoader, audioLoader, sceneLoader };

var observer = new DelayedObserver(
    loaders,
    callbackGood:   () => stateSwitcher.Set(DelayedState.Ready),
    callbackOnError: failed => Debug.LogError($"Failed: {failed.GetType().Name}"),
    callOnError: true   // proceed and invoke callbackGood even after errors
);

// On handler destruction — detach from any still-pending objects:
observer.Dispose();
```

---

## Architecture

### Singleton\<T\>

```
Singleton<T> where T : Singleton<T>, new()
  ├── Instance → T                           ← lazy, new T() + OnInstantiate()
  ├── Dispose() → OnDispose(), _instance = null
  ├── OnInstantiate() (virtual)
  └── OnDispose() (virtual)
```

Generic singleton with lazy initialization. On first `Instance` access, creates an instance via `new T()` and calls `OnInstantiate()`. `Dispose()` is protected, calls `OnDispose()` and nullifies the instance.

### SystemController\<T, TD\>

```
SystemController<T, TD> : Singleton<T>, ISystemController
  where T : SystemController<T, TD>, new()
  where TD : ISystemDriver

  ├── IsInit: bool (static)
  ├── OnInit: Action (static event)          ← initialization wait queue
  ├── Driver: TD (static, protected)
  ├── SetDriver(TD) → bool
  │    ├── WhiteList validation
  │    ├── If driver exists → Disconnect → Destroy → Connect → Init
  │    └── If slot empty → Connect → Init
  ├── HasDriver() → bool
  ├── GetDriverType() → Type
  ├── OnDriverConnect() (abstract)
  ├── OnDriverDisconnect() (abstract)
  └── CallOnInit() → IsInit = true, flush InitQueue
```

Central framework pattern. Each system (Database, Settings, Log, etc.) inherits from `SystemController`. The driver is a platform-dependent implementation (`ISystemDriver`) connected externally.

#### Driver Connection Lifecycle

```
SetDriver(driver)
  ├── driver == null → false
  ├── WhiteList does not contain pair → false
  ├── DriverInitRegistry.MarkStarted(T)
  ├── Driver exists and != driver
  │    ├── Driver.OnInit -= CallOnInit
  │    ├── OnDriverDisconnect()
  │    ├── Driver.Destroy()
  │    ├── Driver = driver
  │    ├── OnDriverConnect()
  │    ├── Driver.OnInit += CallOnInit
  │    ├── Driver.Init()
  │    ├── DriverInitRegistry.MarkCompleted(T)
  │    └── return false (replacement)
  └── Driver is null
       ├── Driver = driver
       ├── OnDriverConnect()
       ├── Driver.OnInit += CallOnInit
       ├── Driver.Init()
       ├── DriverInitRegistry.MarkCompleted(T)
       └── return true (initial setup)
```

#### DriverInitRegistry — connection marks

A static registry keyed by system type: `GetState(Type systemType)` → `DriverInitState`.

| State | When |
|-------|------|
| `NotStarted` | `SetDriver` was never called for the system, or the white-list rejected the driver |
| `Started` | connection started but did not complete: an exception in `OnDriverConnect`, the driver's `Init()`, or `OnInit` handlers invoked from `Init()` |
| `Completed` | `Init()` returned |

Only `SetDriver` writes; tools read (for example, the DriverConfig info box). Marks live in the domain: a domain reload clears them, and they are never written to assets. The driver contract (`ISystemDriver`) is unchanged. `Completed` means "`Init()` returned": a driver that signals readiness later, asynchronously, reaches `Completed` before `IsInit`.

#### OnInit — Deferred Subscription

`OnInit` is a custom event accessor. Subscribing before initialization (`IsInit == false`) adds the callback to `InitQueue`. Subscribing after initialization invokes the callback immediately. `CallOnInit()` executes all accumulated callbacks and clears the queue.

#### DriversGenericList — WhiteList

Auto-generated file. Contains `Dictionary<string, string>` — pairs of `AssemblyQualifiedName` of system controller → `AssemblyQualifiedName` of allowed driver. `SetDriver` rejects drivers not in the list.

`SystemController` loads the WhiteList via reflection (`Type.GetType("Vortex.Core.System.DriversGenericList")`) on first `SetDriver` call, caching the result in a static field.

Special value `"[off]"` instead of a driver name means the system is disabled — no driver will be accepted.

### ISystemDriver

```
ISystemDriver
  ├── OnInit: Action (event)
  ├── Init()                                 ← called after SetDriver
  └── Destroy()                              ← called on disconnect
```

### IProcess / ProcessData

```
IProcess
  ├── GetProcessInfo() → ProcessData
  ├── RunAsync(CancellationToken) → UniTask
  └── WaitingFor() → Type[]                  ← dependencies (null = none)

ProcessData
  ├── Name: string
  ├── Progress: int
  └── Size: int
```

Interface for async processes registered with `Loader`. `WaitingFor()` returns an array of controller types that must complete loading first. `ProcessData` is mutable (no encapsulation, for performance).

### DateTimeTimer

```
DateTimeTimer
  ├── Start: DateTime
  ├── End: DateTime
  ├── Duration: TimeSpan
  ├── IsComplete() → End <= UtcNow
  ├── IsStarted() → Start <= UtcNow
  ├── GetTimeRemains() → TimeSpan            ← Zero if complete, Duration if not started
  ├── GetTimeLeft() → TimeSpan               ← Duration if complete, Zero if not started
  └── ToString()                             ← "DateTimeTimer from {Start} to {End} (duration: {Duration})"
```

Timer based on `DateTime.UtcNow`. Works offline — independent of Update loop. Three constructors: `(DateTime end)`, `(TimeSpan duration)`, `(DateTime start, DateTime end)`.

### INeedDelay / DelayedObserver

```
INeedDelay
  ├── OnReady: Action<INeedDelay> (event)    ← successful completion
  ├── OnError: Action<INeedDelay> (event)    ← error completion
  ├── IsCompleted: bool                       ← completed (success or error)
  └── IsFailed: bool                          ← completed with error

DelayedObserver : IDisposable
  new (INeedDelay[] observables, Action callbackGood,
       Action<INeedDelay> callbackOnError = null, bool callOnError = false)
  ├── _observables: HashSet<INeedDelay>      ← not yet finished
  ├── on each OnReady → removed from the set
  │    └── set empty + no errors (or callOnError=true) → callbackGood
  ├── on each OnError → unsubscribe, callbackOnError(observable), mark _hasError
  └── Dispose() → mass unsubscribe
```

Observer over a collection of asynchronous "not-ready / ready" objects. Useful for "do not show UI until assets are loaded", "wait for all Addressable handles before scene start" and similar scenarios.

Constructor specifics:
- Already-`IsCompleted` objects in the array are not subscribed to. Failed ones synchronously trigger `callbackOnError`.
- If after filtering completed objects nothing is left to observe — `callbackGood` is invoked synchronously.
- `callOnError` flag: with `false` (default) if any object completes with an error — `callbackGood` is NOT invoked even after the rest finish. With `true` — `callbackGood` is always invoked when the set becomes empty.

### Auxiliary Types

| Type | Purpose |
|------|---------|
| `SystemModel` | Abstract base class for data models (empty, for typing) |
| `ISystemController` | Marker interface for system controllers |
| `IDataSource` | Data source contract: `OnUpdateLink` event (link-level — references to exposed data have been recreated or replaced) |
| `IDataStorage : IDataSource` | Typed data access: `GetData<T>() where T : class` |
| `AppStates` | Enum: `None`, `Unfocused`, `WaitSettings`, `Starting`, `Running`, `Loading`, `Saving`, `Stopping` |

---

## Contract

### Singleton\<T\>

| Guarantee | Description |
|-----------|-------------|
| Single instance | `_instance` created once |
| Lazy initialization | Instance does not exist until first `Instance` access |
| `Dispose` nullifies | Subsequent `Instance` access creates a new instance |

### SystemController\<T, TD\>

| Guarantee | Description |
|-----------|-------------|
| WhiteList validation | `SetDriver` rejects unregistered drivers |
| `OnInit` — safe subscribe | Subscribing after initialization triggers immediate invocation |
| Driver replacement | Old `Destroy()`, new `Init()` |
| Connection mark | After the white-list — `Started`; after `Init()` returns — `Completed`; an exception leaves `Started` and propagates |
| `IsInit` set once | After `CallOnInit` — `true` permanently |

### Constraints

| Constraint | Reason |
|------------|--------|
| `Singleton<T>` is not thread-safe | No `lock` / `volatile` |
| `DriversGenericList` is auto-generated | Manual edits will be overwritten |
| `ProcessData` has public fields | Optimization, programmer's responsibility |
| `DateTimeTimer` has no Pause/Resume | Fixed Start/End only |
| `IProcess.WaitingFor()` returns types | Not instances, but `Type[]` for topological sorting |
| `IDataSource.OnUpdateLink` is link-level | Only signals replacement/recreation of references exposed through `IDataStorage.GetData<T>()`. Does NOT signal internal state changes of previously exposed objects, nor addition of new ones without replacing existing |
| `INeedDelay` does not re-fire | Any object completes exactly once — either `OnReady` or `OnError`. After that `IsCompleted=true` permanently |
| `DelayedObserver` stores subscriptions in a `HashSet` | Repeated occurrences of the same `INeedDelay` in the array are ignored (protection from double-subscription) |

---

## Edge Cases

| Scenario | Behavior |
|----------|----------|
| `SetDriver(null)` | Returns `false`, driver unchanged |
| `SetDriver` with type not in WhiteList | Returns `false` |
| `SetDriver` again with same instance | `Driver.Equals(driver)` → skip replacement, `Init()` called |
| Exception in the driver's `Init()` | Propagates to the caller; `DriverInitRegistry.GetState` → `Started` until the next successful `SetDriver` |
| Subscribe to `OnInit` after initialization | Callback invoked immediately |
| `DateTimeTimer` with `end < start` | Negative `Duration`, `IsComplete()` immediately `true` |
| `DateTimeTimer` — time before `Start` | `GetTimeRemains()` → `Duration`, `GetTimeLeft()` → `Zero` |
| `Dispose()` singleton + re-access `Instance` | New instance via `new T()` |
| `ProcessData.Progress > Size` | No validation, programmer's responsibility |
| `WaitingFor()` → `null` | Process has no dependencies |
| `DelayedObserver` with empty array | `callbackGood` invoked synchronously in the constructor |
| `DelayedObserver` with already-`IsCompleted` objects | Such objects are not subscribed to. Failed ones synchronously trigger `callbackOnError`. If nothing remains to observe — `callbackGood` invoked immediately |
| `DelayedObserver` + error + `callOnError=false` | `callbackGood` will NOT be invoked even if remaining objects complete successfully |
| Duplicate `INeedDelay` in `DelayedObserver` array | Ignored (`HashSet`), subscription happens once |
