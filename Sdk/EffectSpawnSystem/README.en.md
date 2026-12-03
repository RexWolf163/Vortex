# EffectSpawnSystem

**Namespace:** `Vortex.Sdk.EffectSpawnSystem.*`
**Assembly:** `ru.vortex.sdk.effectspawn`

---

## Purpose

Pool of GameObjects for "fire-and-forget" visual effects (explosions, sparks, hits, dust). Spawn → play → auto-return to pool, no allocations on the hot path.

The visual side is driven by `TweenerHub` on the prefab (it triggers Animator/Spine/ParticleSystem). The pool itself doesn't know what plays the effect — it just calls `Forward`/`Back` on the `TweenerHub` on activation/deactivation.

---

## Dependencies

| Dependency | Purpose |
|---|---|
| `Vortex.Sdk.Core.GameCore` | `GameController.OnGameStateChanged`, `GameStates.Paused` — to broadcast pause to active effects |
| `Vortex.Unity.UI.TweenerSystem` | `TweenerHub` — animation side of the effect |

---

## Usage

### Simplest — bullet explodes

```csharp
public class Bullet : MonoBehaviour
{
    [SerializeField] private GameObject explosionPrefab;

    private void OnCollisionEnter(Collision c)
    {
        // position = bullet.position (default), rotation = identity (default)
        EffectSpawn.Spawn(transform, explosionPrefab);
        Destroy(gameObject);
    }
}
```

### By key from the catalog with custom rotation

```csharp
public class Weapon : MonoBehaviour
{
    [EffectKey] [SerializeField] private string muzzleFlash;
    [EffectKey] [SerializeField] private string impactSparks;

    // Default position (muzzle.position), default rotation (identity)
    private void Fire(Transform muzzle) => EffectSpawn.Spawn(muzzle, muzzleFlash);

    // Custom position (hit point) and rotation (aligned to surface normal)
    private void OnImpact(Transform owner, Vector3 hitPoint, Vector3 normal)
        => EffectSpawn.Spawn(owner, impactSparks, hitPoint, Quaternion.LookRotation(normal));
}
```

### With an effect target

```csharp
public class Caster : MonoBehaviour
{
    [EffectKey] [SerializeField] private string bolt;

    // The effect is parked and appears at the caster; the target (enemy) goes to the effect's components —
    // e.g. EffectTargetTransformHandler or EffectTargetSpineHandler put their object on it
    private void Cast(Transform enemy) => EffectSpawn.Spawn(transform, bolt, effectTarget: enemy);
}
```

### Catalog registration

Registration is **automatic** — no bootstrap code required. `EffectSpawn.RegisterCatalog()` is marked `[RuntimeInitializeOnLoadMethod]` and loads the singleton catalog at startup via `AssetDatabaseExt.GetSingletonAsset<EffectsCatalog>()`. It is enough to have a single `EffectsCatalog` asset in the project. There is no parameterized overload and no `UnregisterCatalog`.

### EffectsLayer in the scene

```
Scene Root
├── World
│   ├── Player
│   ├── Enemy
│   └── ...
└── Visuals
    └── EffectsLayer  (EffectsLayer component, Target = self)
        └── (all scene effects park here)
```

If a particular enemy needs effects to stay local (move with it):
```
Enemy
├── EffectsLayer  (Target = LocalEffects)
│   └── LocalEffects
│       └── (effects spawned on this enemy park here)
└── Mesh
```

---

## Architecture

### Two-layer storage (lazy auto-create)

```
[EffectVoid]                          ← root, active, DontDestroyOnLoad
    └── Storage                       ← child, INACTIVE — all idle instances live here
            ├── ExplosionPrefab(Clone)    (parent inactive → child does not Update)
            ├── DustPrefab(Clone)
            └── ...
```

The pool's root GameObject is named `[EffectVoid]` and carries the `EffectPool` component. It is created **lazily** on first access from `EffectSpawn` (modeled after `MapLevelsController.VoidParent`). No scene objects placed manually — the pool appears when needed.

**Idle**: child of inactive `Storage` → `activeInHierarchy = false` → `Update`/`OnEnable` are not called. No manual `SetActive` anywhere.

**Active**: on `Spawn`, the instance is moved from `Storage` to the active target — Unity itself fires `OnEnable` on `EffectView`.

**Return**: on `Release`, the instance is moved back to `Storage` — Unity itself fires `OnDisable`.

### Resolving the parent for an active effect

`Spawn` requires a `target` — the consumer's `Transform`. Where the effect actually parents in the hierarchy:

```
1. owner.GetComponentInParent<EffectsLayer>()      ← walk up looking for the marker
2. layer != null:
   ├── layer.Target != null  → park into layer.Target
   └── layer.Target == null  → park into layer.transform
3. layer == null              → fallback: park into target itself
```

The effect is set as **last sibling** (`SetAsLastSibling`).

### Effect placement

| Parameter | Default | Source |
|---|---|---|
| World position | `target.position` | `Spawn` parameter `position?` if provided |
| World rotation | `Quaternion.identity` | `Spawn` parameter `rotation?` if provided |

```csharp
// Defaults: position = target.position, rotation = identity
EffectSpawn.Spawn(target, prefab);

// Custom position (e.g., hit point), default rotation
EffectSpawn.Spawn(target, prefab, position: hitPoint);

// Custom rotation (e.g., aligned to surface normal), default position
EffectSpawn.Spawn(target, prefab, rotation: Quaternion.LookRotation(normal));

// Both overridden
EffectSpawn.Spawn(target, prefab, hitPoint, Quaternion.LookRotation(normal));
```

`target` remains required: it's used to look up the `EffectsLayer` in the parent chain (where to park) and as the source of the default position when one is not passed explicitly.

### EffectsLayer — parking marker

An empty marker component placed in the scene (modeled after `MapsView`). Marks "park effects of any descendant here". Optional `Target` field — where to actually place; if not set — the marker's own transform.

Typical scenarios:
- Single `EffectsLayer` at the scene root — all scene effects go there.
- `EffectsLayer` on a sub-scene root (logically convenient) with `Target` pointing to a child `Visuals/EffectsParent` (visually convenient).
- `EffectsLayer` on an enemy → its own hits attach to the local node, not somewhere up the scene.

### EffectView — on the prefab

```
EffectView (RequireComponent TweenerHub)
  ├── duration: float                 — active cycle length, unscaled time; ≤ 0 — no auto-release
  ├── tweenerHub: TweenerHub
  ├── Target: Transform               — effect target from the spawn (effectTarget), null — no target
  │
  ├── OnEnable  → enabled=true, _spawnTime=Time.unscaledTime, tweenerHub.Forward()
  │              + checks EffectSpawn.IsPaused → starts in _paused=true if game already paused
  ├── OnDisable → tweenerHub.Back(skip:true)
  ├── Update    → counts duration in unscaled time, accumulates _pausedAccum during pause,
  │               on threshold calls Release(); duration ≤ 0 — no countdown
  └── Release() → enabled=false (flag "already released this cycle")
                  + EffectSpawn.Release(this)
```

No `LifetimeStrategy`/`maxPoolSize`/`prewarmCount`/`useUnscaledTime` — only `duration` and the `TweenerHub` link. Activation always through `OnEnable` (the parent stack provides this automatically).

### Effect target (`effectTarget`)

Every spawn method (`Spawn` ×3, `SpawnWithData` ×2) takes an optional last parameter `Transform effectTarget` — the effect's target for its components: what it hits, what it follows. The target does not affect parking or the effect's position — those are still set by `target`.

- The pool writes the target into `EffectView.Target` before the effect components' `OnEnable` and clears it after the return to the pool (after their `OnDisable` — the target is still available there).
- How to use the target is up to the effect: the pool and `EffectView` never read it.

Ready-made "effect object on the target" handlers (namespace `Vortex.Sdk.EffectSpawnSystem.Handlers`):

| Handler | Where | What it puts on the target |
|---|---|---|
| `EffectTargetTransformHandler` | this package | the given `Transform` (field `follower`) |
| `EffectTargetSpineHandler` | `SpineExtensions/Effects` (assembly `ru.vortex.spine.effects`) | a Spine bone: a `SkeletonUtilityBone` object in Override mode with position enabled |

Shared behavior (base `EffectTargetFollowerBase`):
- field `effect` — the `EffectView` whose target sets the position; empty — the parents' `EffectView` is filled in on validation;
- target set — on `OnEnable` and then every frame (`Update`, execution order −1) the object is placed at the target's world position;
- no target — the object returns to its original local position in the prefab: a pooled effect does not inherit the previous cycle's target;
- target destroyed while the effect is active — the object stays at its last position;
- setup error (no effect or object; for the Spine handler — the bone is not in Override or has no position) — `Debug.LogError` when the effect is enabled, the object is left untouched for this cycle.

### Ending the effect from its components (`duration` ≤ 0)

By default the effect ends by the `EffectView.duration` timer. When the effect defines its own end (e.g. the end of an animation), `duration` is set to 0 or less: there is no timer, and an effect component ends it by calling `EffectView.Release()`.

| Handler | Where | When it ends the effect |
|---|---|---|
| `EffectReleaseOnSpineCompleteHandler` | `SpineExtensions/Effects` (assembly `ru.vortex.spine.effects`) | the first Spine `Complete` event on the skeleton's channel after the handler is enabled |
| `EffectReleaseOnEnableHandler` | this package (`Vortex.Sdk.EffectSpawnSystem.Handlers`) | when its object is enabled — in the next `Update` |

`EffectReleaseOnEnableHandler` does not end the effect in `OnEnable` itself: returning to the pool reparents the effect, and Unity forbids changing the hierarchy while an object is being activated. Disabling the handler before `Update` cancels the release. Field `effect` — the `EffectView`; empty — the parents' `EffectView` is filled in on validation.

**Safety net.** Without a timer, an effect that did not end normally (the animation did not finish, a setup error) never returns to the pool. The safety layer is `EnableGameDelayForChild` (`Vortex.Sdk.Core.UIHandlers`) with a disabled child carrying `EffectReleaseOnEnableHandler`:

```
Effect (root, EffectView: duration = 0)
├── … (visuals, normal-end handlers)
└── [SafetyTimer]     ← EnableGameDelayForChild, delay — with a margin over the normal length
    └── Release       ← EffectReleaseOnEnableHandler, disabled
```

- `EnableGameDelayForChild` counts the delay with the game `Timer`: on `GameStates.Paused` the countdown is frozen, after unpausing the remainder is counted. Pause stops only the safety net — Spine animations run on their own time.
- A normal end returns the effect to the pool — the layer is disabled and the countdown is removed.
- `EnableGameDelayForChild` also runs in the editor outside Play Mode (enables children in an open prefab); the release handler does not fire in the editor.

### Recommended effect prefab layout

```
Effect (prefab root)
├── EffectView + TweenerHub                      ← on the root
├── SkeletonGraphic / ParticleSystem / Image     ← visual layer
│   └── … (Forward/Back animation via TweenerHub)
└── [Sound] (GameObject)
    └── AudioHandler
        ├── Audio Source: None (no local AudioSource)
        ├── Audio Sample: <DbRecord(Sound) — sample GUID>
        ├── Channel: sfx
        └── Play On Enable: ✓
```

**Why this shape:**
- Visual and audio are separate child nodes. Audio is independent from animation — easy to mute/swap without touching the visual.
- `AudioHandler` without a local `AudioSource` relays the sound through `AudioController.PlaySound` → pool from `AudioPlayer`. Effects don't spawn extra `AudioSource`s and don't require manual source-lifecycle management.
- `Play On Enable: ✓` — sound fires exactly when the effect is activated via `EffectSpawn.Spawn(...)` (the child `[Sound]`'s `OnEnable` runs synchronously with the root activation).
- The node is named with square brackets — `[Sound]` — to visually separate the "system sound layer" from the visual hierarchy in the Hierarchy window.

One effect = one prefab with three layers (visual, sound, `EffectView`/`TweenerHub`). Effect cascades (e.g. hit-effect followed by a glow) are assembled as multiple `Spawn` calls of different prefabs from the same anchor.

### EffectsCatalog — index by key

```
EffectsCatalog : ScriptableObject
  ├── effects: GameObject[]
  ├── Keys → IReadOnlyList<string>     ← prefab.name of each
  ├── GetPrefab(key)
  └── ScanProject() / Validate()        — Editor-only
```

Registered automatically: `EffectSpawn.RegisterCatalog()` (`[RuntimeInitializeOnLoadMethod]`) loads the singleton catalog at startup via `AssetDatabaseExt.GetSingletonAsset<EffectsCatalog>()`. There is no parameterized overload and no `UnregisterCatalog`.

The `[EffectKey]` attribute on a string field draws a popup of `EffectSpawn.AllKeys`. In Editor mode without registration, the drawer collects the union of keys from all `EffectsCatalog` assets in the project (via `AssetDatabase`). The key is optional — the first popup entry is `[NONE]` (value `""`), so the field may be left empty without auto-writing the first available effect.

### EffectSpawn — Bus

```
EffectSpawn (static)
  ├── RegisterCatalog()                       ← [RuntimeInitializeOnLoadMethod], auto-loads the singleton catalog
  ├── AllKeys → IReadOnlyList<string>
  ├── IsPaused → GameController.GetState() == Paused
  │
  ├── Spawn(target, prefab)  → EffectView     ← target is required
  ├── Spawn(target, key)     → EffectView
  ├── Spawn(rectTarget, key) → EffectView     ← UI variant: random spread within rect
  ├── SpawnWithData(target, prefab|key, data) → EffectView   ← data into the effect's DataStorage before OnEnable
  │      (all Spawn/SpawnWithData: optional effectTarget → EffectView.Target)
  ├── Release(view)
  │
  └── (static-ctor)
      └── GameController.OnGameStateChanged += OnGameStateChanged
              ├── Paused  → Pool.PauseAll()
              └── else    → Pool.ResumeAll()
```

`Spawn`'s first parameter is `target` — without it the API is not callable (`Debug.LogError` + null). The UI overload `Spawn(RectTransform target, string key, ...)` additionally spreads the position randomly within `target.rect`.

---

## Flow

```
GAME-CODE
    | EffectSpawn.Spawn(bullet.transform, "Explosion")
    v
[Bus] catalog.GetPrefab("Explosion") → prefab
    v
[Pool] Acquire:
    ├── stack.Pop() or Instantiate(prefab, Storage)
    ├── view.Target = effectTarget                  ← effect target (may be null)
    ├── ResolveLayerTarget(target): GetComponentInParent<EffectsLayer> → Target | layer.transform | target
    ├── view.transform.SetParent(layer)             ← parent active → Unity fires OnEnable
    ├── SetAsLastSibling
    ├── SetPositionAndRotation(position ?? target.position, rotation ?? Quaternion.identity)
    ↓
[Unity] OnEnable fires automatically:
    ├── enabled = true (reset from previous cycle)
    ├── _spawnTime = Time.unscaledTime
    ├── _paused = EffectSpawn.IsPaused              ← when spawned during pause, freezes immediately
    ├── tweenerHub.Forward()
    ↓
[View.Update] every frame:
    ├── if (_paused) _pausedAccum += unscaledDeltaTime; return;
    ├── if (now - _spawnTime - _pausedAccum >= duration) Release();
    ↓
[View.Release] enabled = false → EffectSpawn.Release(this)
    ↓
[Pool] Return:
    ├── _activePrefab.Remove(view)
    ├── view.transform.SetParent(Storage)            ← parent inactive → Unity fires OnDisable
    ├── view.Target = null                           ← after the effect components' OnDisable
    ├── _idle[prefab].Push(view)
    ↓
[Unity] OnDisable fires automatically:
    └── tweenerHub.Back(skip: true)                   ← snap animation back to the start
```

On `GameController.OnGameStateChanged` → `Paused`:
```
[Bus] OnGameStateChanged() → state == Paused
    ↓
[Pool] PauseAll: foreach view in _activePrefab → view.OnPause() → _paused = true
    ↓
[View.Update] starts accumulating _pausedAccum, no Release
```

On unpause — `Pool.ResumeAll`, `_paused = false`, the duration counter resumes.

---

## Edge cases

| Scenario | Behavior |
|---|---|
| `Spawn(null, ...)` | `Debug.LogError` + null. target is required by contract |
| `Spawn(target, prefab=null)` | `Debug.LogError` + null |
| `Spawn(target, "unknown-key")` | `Debug.LogError` + null. Key not found in catalog |
| `Spawn(target, key)` without a registered catalog | `Debug.LogError` + null. Spawn-by-prefab still works |
| `[EffectKey]` field holds a key missing from current catalogs | Drawer renders the field red with the marker «⚠ X (missing)» and a popup next to it; the value is **not** rewritten until the designer picks an entry explicitly |
| `[EffectKey]` field left empty | Stored as `""` (the `[NONE]` option). A Spawn with such a key produces `Debug.LogError` — handle on the caller's side |
| Prefab without `EffectView` | `Debug.LogError` + Destroy of the instance; null returned |
| `EffectsLayer.Target` not set | Parking into the marker's transform |
| `EffectsLayer` on an inactive object | `GetComponentInParent` skips it (default), fallback to target |
| Multiple `EffectsLayer`s in the parent chain | Closest one wins (default `GetComponentInParent` behavior) |
| Spawn during `GameStates.Paused` | `OnEnable` immediately freezes the view (`_paused = true`); the duration counter waits for unpause |
| Double `view.Release()` | Second call: `enabled` is already false → early return |
| TweenerHub pause | Not implemented in v1 — TweenerHub continues to play. Depends on Pause/Resume support in TweenerHub (TODO) |
| `Object.Destroy(view.gameObject)` from outside | Next Acquire `_idle.Pop()` returns a null reference, Pool drops it and Instantiates a new one |
| Editor domain reload | Static fields reset, `_pool = null`, lazy-create on next Spawn |
| Spawn without `effectTarget` | `EffectView.Target == null`; target handlers return their object to the prefab's original position |
| Target destroyed while the effect is active | `EffectView.Target` becomes Unity-null; target handlers leave the object at its last position |
| `duration` ≤ 0 and no component ever called `Release()` | the effect never returns to the pool; a safety layer is needed (see "Ending the effect from its components") |

---

## Editor side of the catalog

`EffectsCatalog` uses Odin attributes directly on the SO — there is no separate `CustomEditor`:

- `[InfoBox]` on the `effects` array explaining "key = prefab.name";
- `[Button] Scan Project` — `AssetDatabase.FindAssets("t:Prefab")` + filter by `GetComponent<EffectView>()`, adds new ones without removing existing, result logged to Console;
- `[Button] Validate` — checks for null entries, missing `EffectView`, name duplicates; result is `Debug.Log` (success) or `Debug.LogError` (list of issues);
- `[ShowInInspector] IndexPreview` — read-only dictionary "key → asset path", always visible in the inspector under the buttons; rendered by Odin's DictionaryDrawer.

`EffectKeyAttributeDrawer` — popup of all keys. Sources:
- if a catalog is registered in `EffectSpawn` → uses `AllKeys`;
- otherwise (Editor mode without registration) → unions keys from all `EffectsCatalog` assets in the project via `AssetDatabase`.

Popup behaviour:
- **Optionality.** The first entry is always `[NONE]` (value `""`). An empty value is not auto-rewritten to «the first available» on draw.
- **Source symmetry.** Both branches (bus and AssetDatabase) go through one pipeline: `Distinct → OrderBy(Ordinal) → Insert(0, "")`. Empty keys found inside a catalog are filtered out so `[NONE]` is not duplicated.
- **Fail-loud on an invalid key.** If a field holds a key that is no longer present in the source (the effect was removed, renamed, or the catalog was unloaded), the drawer does **not** silently rewrite the value. The field is highlighted red with the marker «⚠ X (missing)» and a popup is drawn next to it for an explicit replacement. The write happens only after the designer clicks an entry in the popup — until then the previous value is preserved in serialized data, and the «there used to be key X» fact remains visible in the git diff.
- **Empty catalogs.** When `keys.Length == 0` (no `EffectsCatalog` assets exist in the project), the drawer falls back to a plain `EditorGUI.PropertyField` plus a warning `HelpBox`.

---

## Public API

```csharp
namespace Vortex.Sdk.EffectSpawnSystem.Bus
{
    public static class EffectSpawn
    {
        public static IReadOnlyList<string> AllKeys { get; }
        public static bool IsPaused { get; }

        [RuntimeInitializeOnLoadMethod]
        public static void RegisterCatalog(); // auto-loads the singleton catalog via AssetDatabaseExt.GetSingletonAsset<EffectsCatalog>()

        public static EffectView Spawn(Transform target, GameObject prefab,
            Vector3? position = null, Quaternion? rotation = null, Transform effectTarget = null);
        public static EffectView Spawn(Transform target, string key,
            Vector3? position = null, Quaternion? rotation = null, Transform effectTarget = null);
        public static EffectView Spawn(RectTransform target, string key,
            Vector3? deltaPosition = null, Quaternion? rotation = null,
            Transform effectTarget = null); // UI variant: random spread within rect
        public static EffectView SpawnWithData(Transform target, GameObject prefab, object data,
            Vector3? position = null, Quaternion? rotation = null, Transform effectTarget = null);
        public static EffectView SpawnWithData(Transform target, string key, object data,
            Vector3? position = null, Quaternion? rotation = null, Transform effectTarget = null);
        public static void Release(EffectView view);
    }
}

namespace Vortex.Sdk.EffectSpawnSystem.Components
{
    public class EffectView : MonoBehaviour
    {
        public float Duration { get; }   // ≤ 0 — no auto-release
        public Transform Target { get; } // effect target from the spawn; set by the pool
        public void Release();
    }

    public sealed class EffectsLayer : MonoBehaviour
    {
        public Transform Target { get; }
    }
}

namespace Vortex.Sdk.EffectSpawnSystem.Catalog
{
    public class EffectsCatalog : ScriptableObject
    {
        public IReadOnlyList<string> Keys { get; }
        public IReadOnlyList<GameObject> Effects { get; }
        public GameObject GetPrefab(string key);
    }
}

namespace Vortex.Sdk.EffectSpawnSystem.Attributes
{
    public class EffectKeyAttribute : PropertyAttribute { }
}

namespace Vortex.Sdk.EffectSpawnSystem.Handlers
{
    public abstract class EffectTargetFollowerBase : MonoBehaviour
    {
        protected abstract Transform Follower { get; }
        protected virtual string CheckSetup(); // null — setup is valid, otherwise the reason
    }

    public sealed class EffectTargetTransformHandler : EffectTargetFollowerBase { }

    public sealed class EffectReleaseOnEnableHandler : MonoBehaviour { } // Release() in Update after enabling
}
```

`EffectPool` is internal, not part of the public API.
