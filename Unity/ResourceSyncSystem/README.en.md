# ResourceSyncSystem (Unity)

**Namespace:** `Vortex.Unity.ResourceSyncSystem`
**Assembly:** `ru.vortex.unity.resourcesync`
**Status:** experimental

> The package was built from a spec and checked by code reviews. It has not yet been run through the acceptance scenarios or tested against a real server. The public surface may change.

---

## Purpose

Unity layer of server resource updates. The core — bus, cache and contracts — is described in README `Core/ResourceSyncSystem`.

Features:

- `ResourceSyncSettings` — settings asset: provider list and entry length limit, error box in the inspector
- `ResourceProvider<TContent>` — provider base class: key, launch mode, query target, content kind
- Kit providers: `StringProvider` (UTF-8 text), `TextureProvider` (PNG or JPG image) and `DictionaryContentProvider` ("string → string" dictionary via the network body provider); `DictionaryProvider<TContent>` — the base of dictionary providers for your own kinds
- Images as separate files (`storeInFile` on `TextureProvider`, `storeImagesInFiles` on dictionary providers): the entry keeps an `rsfile:<sha256>` link, so images do not grow the save; storage and reading — `StringExtFile` (the `Unity/Extensions` README)
- Kit views: `ResourceTextView` (localized text from a "language → translation" dictionary) and `ResourceSpriteView` (image) — show the entry by key, a default value until data arrives
- `ResourceRequestHandler` — start a provider from a button or `UnityEvent`
- `[ResourceKey]` — dropdown of provider keys filtered by content kind
- Self-start on application load: asset validation, providers handed to the core

Out of scope:

- Hosts and environments — network settings (README `Unity/NetworkSystem`)
- Task-specific providers and views (banners, Database data override) — consumer packages

---

## Dependencies

- `ru.vortex.core.resourcesync` — bus, cache, provider contract
- `ru.vortex.core.networksystem` — `Query`, reading the response body (`Read`)
- `ru.vortex.unity.networksystem` — `QueryTarget`, host dropdown
- `ru.vortex.unity.CoreAssetsSystem` — `ICoreAsset`, asset creation
- `ru.vortex.unity.ui.misc` — `UIComponent` in views
- `ru.vortex.unity.editortools` — `AutoLink`, `ClassLabel`, dropdowns
- `ru.vortex.localization`, `ru.vortex.unity.localization` — current language, key translation, localization readiness (`Localization.OnInit`), `[LocalizationKey]` in `ResourceTextView`
- `ru.vortex.system` — system controller base (localization readiness)
- `ru.vortex.extensions` — the Vortex serializer (the "dictionary" kind format), extensions
- `ru.vortex.unity.extensions` — extensions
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

### Standard usage schemes

#### A single piece of art: a logo, a background, a shop item icon

One image — one provider — one cache entry.

1. Provider `TextureProvider`: a key (e.g. `logo`), the target — the image address, `maxSide` — by the slot size, mode `OnStartAndRequest` to check for an update on every start.
2. View `ResourceSpriteView` on an object with `UIComponent` (a part with an `Image`): a key from the list, the position, the default sprite — the built-in art.
3. Behavior: first launch and offline without an entry — the built-in art; success — the new art right away; later launches — the art from the cache, before the network is ready and without it.

> **Batch replacement — a separate system.** The scheme is meant for single pieces of art. If many images are replaced (all shop icons, a banner rotator), write a batch system instead: one request gets the list (a manifest) and serves the whole set. Otherwise N providers mean N requests on every start (hitting the network's concurrent request limit and spamming the server) and N entries in the global save, which is rewritten entirely on every commit.

#### A banner caption, a news or information line

The server returns a "language → text" dictionary, the view shows the translation for the current language.

1. The server response is a JSON object: `{"en": "Summer sale!", "ru": "Летняя распродажа!"}`. Language codes are as in `Localization.GetCurrentLanguage()`, case does not matter.
2. Network settings: a rule "host address mask → `NewtonsoftBodyProvider`". `JsonUtilityBodyProvider` does not read dictionaries — the resource provider gets an empty dictionary and refuses.
3. Provider `DictionaryContentProvider`: a key (e.g. `news`), the target, mode `OnStartAndRequest`. To start by a condition — `OnRequest` plus `ResourceRequestHandler` or your own handler calling `ResourceSync.Request`.
4. View `ResourceTextView` on an object with `UIComponent` (a part with text): a key from the list, the position, `defaultKey` — the localization key of the built-in text, the view's `useLocalization` on. **Turn off `useLocalization` on the `UIComponent`**: the view translates.
5. Behavior: no entry — the translated default key; an entry — the translation for the current language; language change — the translation is picked again; no current language in the entry — the default key and a log error.

If the server returns another format (e.g. a string to split with `Split`), write your own provider of the `DictionaryContent` kind: it turns the response into a dictionary and writes it with the Vortex serializer (the kind contract, see "Contract"). The view stays the same.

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

    // Standard base verdict: Success — own body parsing; 304 — the previous entry (none — refusal);
    // anything else, Cancelled included — refusal
    public override ResourceParseResult Parse(Query completed, string data, string cached) =>
        ParseByOutcome(completed, cached,
            query => ResourceParseResult.Success(Encoding.UTF8.GetString(query.Result.Bytes ?? new byte[0])));
}
```

- `ParseByOutcome` is the standard verdict by network outcome; a provider with another rule (e.g. 304 is a refusal) writes its own `switch` on `completed.Outcome`.
- Inherit only `ResourceProvider<TContent>`: the content kind is set by the type. A custom kind is a `ResourceContent` subclass.
- Rename or move the class with `[MovedFrom]`, otherwise the asset element loses its type.
- The instance lives in the asset: keep working state (queue, batching) out of serialized fields.
- Implementation rules — README `Core/ResourceSyncSystem`, section "Provider".

### Views

Add `ResourceTextView` or `ResourceSpriteView` to an object with `UIComponent`, pick a key from the list, set the position (−1 — all parts) and a default value.

- Enable → cache ready → entry exists — its value, otherwise — the default value.
- Success for its key — new value. Failure — display unchanged.
- With the package disabled — the default value. The components always exist: scenes and prefabs do not lose the script.
- An exception while showing — a log error and this update is aborted: the display stays, subscriptions stay intact. The view keeps updating.

**`ResourceTextView`** — localized text from an entry of the `DictionaryContent` kind ("language → translation").

- The view translates, not the `UIComponent`: turn off `useLocalization` on the `UIComponent`, otherwise the translation from the entry is treated as a localization key (an inspector box reminds of this). If the same `UIComponent` has other translated text positions, move them to separate components in the layout.
- No entry — the default key `defaultKey`: translated when the view's `useLocalization` is on, as in `SetTextComponent`.
- An entry — the translation for the current language is set as is. The language is looked up case-insensitively.
- No current language in the entry, or the entry did not parse — the default key right away and a log error. There is no fallback to another language.
- The display is refreshed on language change and localization readiness (`Localization.OnInit`: the driver declares it after the index is loaded). No text is set before localization is ready.

**`ResourceSpriteView`**: value (base64 or an `rsfile:` file link) → bytes → own texture → own sprite (`StringExtFile.TryGetTexture`, `CreateSprite`).

- The entry did not decode — default sprite and a log warning.
- Ownership: each view has its own texture and sprite. The previous ones are destroyed when the value changes, its own — when the view is destroyed. The default sprite does not belong to the view. On an exception the new texture is destroyed and the previous one stays.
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
├── Model/Content/                           # content kinds: ResourceContent, TextContent, TextureContent, DictionaryContent
├── Presets/ResourceSyncSettings.cs
├── Providers/                               # base, StringProvider, TextureProvider, DictionaryProvider<T>, DictionaryContentProvider
└── Views/                                   # ResourceTextView, ResourceSpriteView — always present
```

Self-start:

```
BeforeSceneLoad (package enabled)
  ├── find the asset: exactly one, otherwise fail-fast
  ├── shared validation: errors → fail-fast with element index and key
  ├── ResourceSyncBootstrap.Initialize(providers, maxEntryLength) → core
  ├── StringExtFile.RegisterLinkSource("ResourceSync", provider entries)
  └── OnReady → StringExtFile.CleanFiles() (cleanup by all link sources)
```

### Data delivery pipeline

```
                          Server
                              │ HTTP response
                              ▼
┌──────────────────────────────────────────────────────────┐
│ 1. Network core · Core/NetworkSystem                     │
├──────────────────────────────────────────────────────────┤
│ Query: queue, retries, timeout, authorization            │
│ network outcome (Outcome) + raw bytes (Result.Bytes)     │
│ Read<T>() → body provider by host mask                   │
│   (JsonUtilityBodyProvider / NewtonsoftBodyProvider)     │
│ ▸ server response format ↔ body provider                 │
└─────────────────────────────┬────────────────────────────┘
                              │ completed Query, taken from the registry
                              ▼
┌──────────────────────────────────────────────────────────┐
│ 2. Resource provider · ResourceSyncSettings              │
├──────────────────────────────────────────────────────────┤
│ Parse(query, data, cached) → string | refusal            │
│ StringProvider            — UTF-8 text                   │
│ TextureProvider           — base64 | rsfile: file        │
│ DictionaryContentProvider — dictionary (Vortex)          │
│ ▸ content kind: string format ↔ view                     │
└─────────────────────────────┬────────────────────────────┘
                              │ ResourceParseResult; refusal → cache unchanged
                              ▼
┌──────────────────────────────────────────────────────────┐
│ 3. ResourceSync core · Core/ResourceSyncSystem           │
├──────────────────────────────────────────────────────────┤
│ CRLF/CR → LF · length limit · XML 1.0 characters         │
│ cache write (memory) → global save Commit                │
│ OnResult(ResourceResult) — exactly one event             │
│ next launch: save → OnReady → TryGet                     │
└─────────────────────────────┬────────────────────────────┘
                              │ OnResult now · cache on later launches
                              ▼
┌──────────────────────────────────────────────────────────┐
│ 4. View · Views or a consumer package                    │
├──────────────────────────────────────────────────────────┤
│ ResourceSpriteView — base64|file → Texture2D → Sprite    │
│ ResourceTextView   — dictionary → language → text        │
│ no entry / failure — default value                       │
│ exception — log, display unchanged                       │
└─────────────────────────────┬────────────────────────────┘
                              │
                              ▼
                         UIComponent
```

Two format contracts split the pipeline into links that change independently:

- **server response format ↔ network body provider** — chosen in the network settings by host mask; the resource provider does not depend on the body format;
- **entry string format ↔ view** — set by the content kind (`[ResourceKey(typeof(…))]`): another server format means another resource provider of the same kind, the view stays the same.

A failure at any link before the write (network, parsing, limit, characters) is a failure event; the cache and the display do not change. A provider exception is turned into a failure by the core; a view exception aborts only that view's update.

---

## Contract

### Kit providers

Kit providers do not use the `data` run argument. Success and 304 are judged by the network outcome (`Outcome`), not by the status code. A refusal on data is a failure with a reason, not an exception; a provider exception is also turned by the core into a failure and a log error, the cache does not change.

| Provider | Success | 304 | Otherwise |
|---|---|---|---|
| `StringProvider` | Body as strict UTF-8; BOM stripped; empty body — empty string; invalid UTF-8 — failure. Charset from `Content-Type` is ignored | Previous entry; no entry — failure | Failure |
| `TextureProvider` | Body is PNG or JPG with sides not larger than `maxSide`; value — base64 of the original bytes, with `storeInFile` — an `rsfile:<sha256>` file link | Previous entry; no entry — failure | Failure |
| `DictionaryContentProvider` (`DictionaryProvider<TContent>`) | Body is read into `Dictionary<string, string>` via `Query.Read` (the body provider comes from the network settings); pairs with a `null` value are dropped; with `storeImagesInFiles`, image values (base64 PNG/JPG) go to files and the dictionary keeps links; value — the dictionary in the Vortex serializer format | Previous entry; no entry — failure | Failure |

The `HostDisabled` network outcome (the host is disabled in the active environment, the `Unity/NetworkSystem` README) is, like other unsuccessful outcomes, turned by the kit providers into a failure without an error log: the cache does not change, views show the previous entry or the default.

`DictionaryContentProvider`:

- The body provider is chosen by the network settings by address mask. A dictionary needs a provider that reads dictionaries (`NewtonsoftBodyProvider`); the package does not depend on the body format.
- Failure: empty body, body not parsed, empty dictionary (including after dropping `null`), the string is not read back by the Vortex serializer.
- The format "string = a non-empty `string → string` dictionary in the `SerializeProperties` format" is the contract of the `DictionaryContent` kind. `ResourceTextView` reads it with `DeserializeProperties<Dictionary<string, string>>`.

`TextureProvider`:

- The size is read from the header without decoding: a huge image takes no memory.
- The signature is checked even with `maxSide = 0`: not an image — failure.
- JPEG is supported with SOF0–SOF2 markers (baseline, extended, progressive). Other JPEG variants are a failure.
- The format "string = base64 of PNG/JPG bytes or an `rsfile:<sha256>` link" is the contract of the `TextureProvider` ↔ `ResourceSpriteView` pair.

### Your own dictionary kind

A `[Serializable]` heir of `DictionaryProvider<TContent>` only sets the content kind; parsing, 304 and moving images to files are done by the base. The default of the "images to files" checkbox for a new provider is set through the base constructor `DictionaryProvider(bool storeImagesInFiles)`. Example — `BannerSetProvider` of the banners package.

### Save growth and image files

The entry lives in the global save, which is rewritten entirely on every commit. base64 is about a third larger than the original image. Cap large textures: `maxSide` on `TextureProvider` and the entry length limit in the asset — or store them as files.

Images in files (`storeInFile`, `storeImagesInFiles`):

- A file is `persistentDataPath/ResourceFiles/<sha256 of the content>`; identical bytes share one file, the file of the current entry is never overwritten.
- Cleanup is deferred: when the cache becomes ready at startup (before this run's provider responses), files not referenced by any registered link source of the storage are deleted (`StringExtFile.RegisterLinkSource`, README `Unity/Extensions`). The entries of the asset's providers are one of the sources (registered by bootstrap); a package that keeps its own links (e.g. banners) registers its own. A delete failure is an error log; work goes on. A source failure is an error log naming the owner; this run's cleanup is skipped.
- A missing file behind a link (deleted by hand) — the value is unreadable: a view shows the default, banners reject the set.
- WebGL: after writes and deletes the storage is synced with IndexedDB (`FS.syncfs`).

---

## Limitations

| Limitation | Reason |
|---|---|
| Disabling the package loses the cache | The global save drops data of a module with no type |
| AssetSwap `SdkSettings.asset` variants do not know the package toggle | The variant predates the package: switching the publisher may drop the define. Enable the toggle in every variant |
| `ResourceTextView` does not fall back to another language of the entry | No translation for the current language — the default key right away; choosing a spare language is the server's job (send all languages) |
| `JsonUtilityBodyProvider` does not read dictionaries | A `JsonUtility` limitation; for the dictionary host — a rule with `NewtonsoftBodyProvider` in the network settings |
| Batch art replacement with a pack of providers | A request and an entry per provider; for sets — a separate batch system (see "Standard usage schemes") |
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
| Dictionary host on `JsonUtilityBodyProvider` | Provider failure "dictionary is empty", cache unchanged |
| The dictionary entry did not parse | Default key, log error |
| No current language in the entry | Default key, log error (on every display until the entry is fixed) |
| An exception in a view while showing | Log error, display unchanged, subscriptions intact |
| Package disabled | Views show default values; the handler's `Request` is a "package disabled" failure; the asset stays without a script, data on disk is kept |
