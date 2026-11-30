# ResourceSyncSystem (Unity)

**Namespace:** `Vortex.Unity.ResourceSyncSystem`
**Assembly:** `ru.vortex.unity.resourcesync`
**Status:** experimental

> The package was built from a spec and checked by code reviews. It has not yet been compiled in the Unity editor, run through the acceptance scenarios, or tested against a real server. The public surface may change.

---

## Purpose

Unity layer of server resource updates. The core — bus, cache and contracts — is described in README `Core/ResourceSyncSystem`.

Features:

- `ResourceSyncSettings` — settings asset: provider list and entry length limit, error box in the inspector
- `ResourceProvider<TContent>` — provider base class: key, launch mode, query target, content kind
- Kit providers: `StringProvider` (UTF-8 text) and `TextureProvider` (PNG or JPG image)
- Kit views: `ResourceTextView` and `ResourceSpriteView` — show the entry by key, a default value until data arrives
- `ResourceRequestHandler` — start a provider from a button or `UnityEvent`
- `[ResourceKey]` — dropdown of provider keys filtered by content kind
- Self-start on application load: asset validation, providers handed to the core

Out of scope:

- Hosts and environments — network settings (README `Unity/NetworkSystem`)
- Task-specific providers and views (banners, Database data override) — consumer packages

---

## Dependencies

- `ru.vortex.core.resourcesync` — bus, cache, provider contract
- `ru.vortex.unity.networksystem` — `QueryTarget`, host dropdown
- `ru.vortex.unity.CoreAssetsSystem` — `ICoreAsset`, asset creation
- `ru.vortex.unity.ui.misc` — `UIComponent` in views
- `ru.vortex.unity.editortools` — `AutoLink`, `ClassLabel`, dropdowns
- `ru.vortex.extensions`, `ru.vortex.unity.extensions` — extensions
- Odin Inspector — error box and key drawer

---

## Usage

### Enabling and the asset

1. Enable the package: SdkSettings → ResourceSync toggle (define `USING_VORTEX_RESOURCE_SYNC`).
2. The `ResourceSyncSettings` asset is created in `Assets/Resources/Settings/` when the editor's automatic asset creation is on. Otherwise use `Tools/Vortex/Debug/Check Core Assets`. Open the asset with `Tools/Vortex/Configs/ResourceSync Settings`.
3. Add providers to the list; set the key, launch mode and target (method, host from the list, path).
4. Entry length limit in characters — 0 means "no limit".

There must be exactly one asset, inside `Resources/` and outside `Editor/` folders. Settings errors are shown in a box above the list; at startup the same errors fail fast and no provider runs:

- empty list element (including one with a lost type);
- empty or duplicate key;
- target not set or empty host;
- two or more assets.

An unknown host name fails fast in the network core on send. For an "on start" provider this is a failure on the first run.

### Custom provider

```csharp
[Serializable]                               // required: the attribute is not inherited
public sealed class NewsProvider : ResourceProvider<TextContent>
{
    [SerializeField] private string channel;  // own fields — anything

    protected override void CreateQuery(Query query, string data)
    {
        // Method, host and path are already set from the target. Do not send or release the query
        query.SetParameter("channel", channel).SetParameter("lang", data ?? "en");
    }

    public override ResourceParseResult Parse(Query completed, string data, string cached)
    {
        switch (completed.Outcome.Value)
        {
            case QueryOutcome.Success:
                return ResourceParseResult.Success(Encoding.UTF8.GetString(completed.Result.Bytes ?? new byte[0]));
            case QueryOutcome.NotModified:
                return cached != null
                    ? ResourceParseResult.Success(cached)
                    : ResourceParseResult.Failed("304 without an entry.");
            default:                         // Cancelled included — refusal only
                return ResourceParseResult.Failed($"Network outcome: {completed.Outcome.Value}.");
        }
    }
}
```

- Inherit only `ResourceProvider<TContent>`: the content kind is set by the type. A custom kind is a `ResourceContent` subclass.
- Rename or move the class with `[MovedFrom]`, otherwise the asset element loses its type.
- The instance lives in the asset: keep working state (queue, batching) out of serialized fields.
- Implementation rules — README `Core/ResourceSyncSystem`, section "Provider".

### Views

Add `ResourceTextView` or `ResourceSpriteView` to an object with `UIComponent`, pick a key from the list, set the position (−1 — all parts) and a default value.

- Enable → cache ready → entry exists — its value, otherwise — the default value.
- Success for its key — new value. Failure — display unchanged.
- With the package disabled — the default value. The components always exist: scenes and prefabs do not lose the script.

**`ResourceTextView`** sets the text as is. Turn off `useLocalization` on the `UIComponent`, otherwise the cached text is treated as a localization key.

**`ResourceSpriteView`**: base64 → bytes → own texture → own sprite.

- The entry did not decode — default sprite and a log warning.
- Ownership: each view has its own texture and sprite. The previous ones are destroyed when the value changes, its own — when the view is destroyed. The default sprite does not belong to the view.
- Memory cost — one texture per view: several views with the same key keep several copies.

### Start from UI

`ResourceRequestHandler`: key (`[ResourceKey]`) and `data` in fields.

- `Request()` — key and `data` from the fields.
- `Request(string data)` — for `UnityEvent<string>`.

### Key attribute

```csharp
[SerializeField, ResourceKey]                        // all keys
private string anyKey;

[SerializeField, ResourceKey(typeof(TextureContent))] // "texture" providers only
private string imageKey;
```

A key not in the list is marked in the inspector. With two or more settings assets the drawer fails with an error.

### Verbose log

DebugSettings → Log Settings → ResourceSync toggle. Works when the general debug mode is on.

---

## Architecture

```
ResourceSyncSystem/
├── Attributes/ResourceKeyAttribute.cs       # always present
├── Bootstrap/ResourceSyncLoader.cs          # self-start, BeforeSceneLoad
├── Controllers/
│   ├── ResourceSyncSettingsController.cs    # shared asset validation (startup and error box)
│   └── ImageHeaderController.cs             # PNG/JPG size from the header
├── Debug/                                   # partial DebugSettings: log toggle
├── DefineSettings/                          # partial SdkSettings: package toggle
├── Editor/                                  # key drawer, asset lookup, menu
├── Handlers/ResourceRequestHandler.cs       # always present
├── Model/Content/                           # content kinds: ResourceContent, TextContent, TextureContent
├── Presets/ResourceSyncSettings.cs
├── Providers/                               # base, StringProvider, TextureProvider
└── Views/                                   # ResourceTextView, ResourceSpriteView — always present
```

Self-start:

```
BeforeSceneLoad (package enabled)
  ├── find the asset: exactly one, otherwise fail-fast
  ├── shared validation: errors → fail-fast with element index and key
  └── ResourceSyncBootstrap.Initialize(providers, maxEntryLength) → core
```

---

## Contract

### Kit providers

Neither provider uses the `data` run argument. Success and 304 are judged by the network outcome (`Outcome`), not by the status code.

| Provider | Success | 304 | Otherwise |
|---|---|---|---|
| `StringProvider` | Body as strict UTF-8; BOM stripped; empty body — empty string; invalid UTF-8 — failure. Charset from `Content-Type` is ignored | Previous entry; no entry — failure | Failure |
| `TextureProvider` | Body is PNG or JPG with sides not larger than `maxSide`; value — base64 of the original bytes | Previous entry; no entry — failure | Failure |

`TextureProvider`:

- The size is read from the header without decoding: a huge image takes no memory.
- The signature is checked even with `maxSide = 0`: not an image — failure.
- JPEG is supported with SOF0–SOF2 markers (baseline, extended, progressive). Other JPEG variants are a failure.
- The format "string = base64 of PNG/JPG bytes" is the contract of the `TextureProvider` ↔ `ResourceSpriteView` pair.

### Save growth

The entry lives in the global save, which is rewritten entirely on every commit. base64 is about a third larger than the original image. Cap large textures: `maxSide` on `TextureProvider` and the entry length limit in the asset.

---

## Limitations

| Limitation | Reason |
|---|---|
| Disabling the package loses the cache | The global save drops data of a module with no type |
| AssetSwap `SdkSettings.asset` variants do not know the package toggle | The variant predates the package: switching the publisher may drop the define. Enable the toggle in every variant |
| View text is not localized | The value comes from the server ready to show; the language is the `data` argument of your provider |
| Play without domain reload is not supported | The core's static state is not reset |

---

## Edge cases

| Situation | Behavior |
|---|---|
| No asset | Self-start fails fast; `OnReady` never comes |
| Two assets | Self-start and the key drawer fail fast |
| Error in the provider list | Error box in the editor; fail-fast at startup, no provider runs |
| Image larger than `maxSide` | Provider failure, cache unchanged |
| Corrupted texture entry in the cache | Default sprite, log warning |
| Two sprite views with the same key | Each has its own texture; disabling one does not break the other |
| Package disabled | Views show default values; the handler's `Request` is a "package disabled" failure; the asset stays without a script, data on disk is kept |
