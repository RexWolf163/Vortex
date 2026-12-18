# BannersSystem

**Namespace:** `Vortex.Sdk.BannersSystem`
**Assembly:** `ru.vortex.sdk.banners`
**Status:** experimental

> The package is built from its spec (v2 — manifest sync) and checked by code reviews; compilation was checked with the compiler outside the editor. Compilation in Unity, the inspector look, and acceptance scenarios on Standalone and WebGL have not been run yet. The public surface may change.

---

## Purpose

Server-driven banners without a new build: a default set in the preset; a server manifest (image addresses, links, versions) through ResourceSync; the package downloads missing images itself and switches to a new manifest only once everything for it is downloaded; merging by mode, a rotator with key-mask filters, a single banner by key, and a click event.

Features:

- `BannerSetPreset` — the preset (core asset, one per project): manifest record key, file provider key, merge mode, default set, image reader
- `BannerSetProvider` — a ResourceSync provider of the "banner set" kind (manifest)
- `BannerFileProvider` — a ResourceSync provider of the "banner file" kind: downloads an image by its full address into the file storage
- Manifest sync: versions and file links are kept in the global save; new files are written next to the old ones; after confirmation the unneeded ones are deleted by the storage cleanup on the next start
- `BannersSyncProcess` — a loader process for waiting on the sync (the package does not register it)
- `BannerRotatorView` — carousel: timer switching, selection dots, white and black lists of key masks
- `BannerSingleView` — one banner by a preset key
- `BannerClickHandler` — layout reaction (`UnityEvent`) to a click on the banner with a given key
- `BannersBus.OnClick` — "banner with key X clicked" event for code
- `BannerImageReader` — seam "image field value → bytes"; by default `Base64BannerImageReader` (base64 or an `rsfile:<sha256>` link)
- `ISelfCheck` self-checks for the preset, rotator, single banner and handler; menu `Tools/Vortex/Configs/Banners Settings`

Out of scope:

- How the manifest is formed on the server
- Direct networking — only through ResourceSync providers
- Blocking the app load — by default the package does not hold it
- Social buttons

---

## Dependencies

- `ru.vortex.core.resourcesync`, `ru.vortex.unity.resourcesync` — provider runs, results, cache readiness, `[ResourceKey]`, content kinds, provider bases
- `ru.vortex.core.networksystem` — `Query` (full address)
- `ru.vortex.save` — global save module (`IGlobalData`)
- `ru.vortex.system` — `ProcessData`, `IProcess`
- UniTask — waiting on the sync
- `ru.vortex.extensions` — Vortex serializer, `StringExtFile` file storage (link source), `StringData`
- `ru.vortex.core.masksystem` — filter masks, link parsing (`UrlController`)
- `ru.vortex.unity.CoreAssetsSystem` — `ICoreAsset`, preset creation
- `ru.vortex.unity.datatests.selfcheck` — `ISelfCheck`
- `ru.vortex.unity.app` — `TimeController`
- `ru.vortex.unity.ui.misc` — `Pool`, `PoolItem`, `UIComponent`
- `ru.vortex.unity.editortools`, `ru.vortex.unity.extensions` — `AutoLink`, asset lookup for the menu
- Odin Inspector — dropdowns, info boxes

---

## Usage

### 1. Enabling the packages

Toggle `bannersSdk` in `SdkSettings` (define `USING_VORTEX_BANNERS`) and the ResourceSync toggle (`USING_VORTEX_RESOURCE_SYNC`). With the banners package off, the assembly does not compile and components on prefabs become Missing Script. Without ResourceSync there is no sync: the default set is shown (or the last confirmed manifest, if one is saved). `SdkSettings` variants in AssetSwap do not inherit the toggles — enable them there by hand.

### 2. Preset

Created in `Assets/Resources/Settings/` when the package is enabled (or via `Tools/Vortex/Debug/Check Core Assets`). Exactly one per project: zero, or two and more, is an error at game start.

| Field | Meaning |
|---|---|
| `resourceKey` | Key of a ResourceSync provider of the "banner set" kind (manifest). Empty — always the default set, no sync |
| `fileResourceKey` | Key of a ResourceSync provider of the "banner file" kind. Required when `resourceKey` is set: empty — sync is off (a self-check error and one error log at start) |
| `mode` | `ReplaceAll` — the whole server set; `ReplaceByKeyAddNew` — replace by key and add new banners; `ReplaceByKeyIgnoreNew` — replace by key without new ones |
| `banners` | Default set: key, image, hover image (optional), `http`/`https` link |
| `imageReader` | Display image reader; understands an `rsfile:` link (and base64) by default. Empty — a self-check error |

### 3. Server manifest

A "string → string" dictionary (the response body is a JSON object; the network body provider must read dictionaries, e.g. `NewtonsoftBodyProvider`):

| Key | Value | Required |
|---|---|---|
| `<key>.sprite` | full `http`/`https` address of the image | yes |
| `<key>.hover` | full address of the hover image | no |
| `<key>.link` | absolute `http`/`https` jump address | yes |
| `<key>.version` | banner version, an opaque string; no field — empty string | no |
| `order` | keys separated by `,` — display order (spaces are not trimmed) | no |

The banner key is everything before the last `.`; unknown fields and keys without `.` (other than `order`) are ignored. Images are PNG/JPG; the package does not check the format (a non-image shows up at display time). A new version is a mismatch of the version string (ordinal): the file is downloaded again even if the address is the same.

Manifest example — [Example/BannersManifest.example.json](Example/BannersManifest.example.json): three banners — the full field set (hover image, date version), no hover image (number version), required fields only (no version); `order` sets the order. Addresses are `example.com` placeholders.

### 4. ResourceSync providers

Add to the provider list of the ResourceSync asset:

- `BannerSetProvider` — a key (pick it in the preset's `resourceKey`), the manifest request target, mode **"on start and on request"** (`OnStartAndRequest`): the sync starts from the manifest result;
- `BannerFileProvider` — a key (pick it in `fileResourceKey`), mode "on request". The request address is the full image address from the manifest; a target host in the asset is still required (ResourceSync asset validation) but not used.

### 5. Waiting on the sync during load (optional)

The package does not hold the load. To make the loading screen wait for banners, register the process in the project:

```csharp
[RuntimeInitializeOnLoadMethod]
private static void Init() => Loader.Register(new BannersSyncProcess());
```

The process waits for the global save to be read (`WaitingFor`); progress is files to download and files finished with any result. **The wait never ends** if the ResourceSync bootstrap did not pass, the manifest provider does not run on start, the network never became ready, the banners preset has an error, or `resourceKey` and `fileResourceKey` are equal (possible only by editing the asset by hand).

### 6. Rotator

`BannerRotatorView` on a screen object; roots and pools are child objects:

- `banners` — pool, item is a prefab with `BannerItemView` (`UIComponent`: part 0 — image, 1 — hover; switcher `On` — current banner);
- `dots` — pool, item is a prefab with `BannerDotView` (switcher `On` — current);
- `content`, `dotsRoot` — display roots; **the dots root needs a `LayoutGroup`**: the pool places a new item far off screen;
- `step` — switch step (real-time seconds), `pauseMultiplier` — pause after a dot selection (step × multiplier, 3 by default);
- `white`, `black` — key masks; an empty list disables the filter, black wins over white.

### 7. Single banner

`BannerSingleView`: key — dropdown of preset keys; `fallback` — what to do when the confirmed manifest gives no banner for the key: `Hide` or `ShowPreset`. Key missing from the preset too — hide and log an error.

### 8. Reacting to a click

- Layout: `BannerClickHandler` — a preset key and a `UnityEvent`; fires only while enabled.
- Code: `BannersBus.OnClick += key => …`. A subscriber exception is logged and does not affect other subscribers or the link jump.

Click order: the event, then the link jump (WebGL — same tab, otherwise `Application.OpenURL`). A click on a selection dot does not raise the event.

### 9. Custom image reader

Needed only if the display image value is neither an `rsfile:` link nor base64. Display reads the confirmed manifest, where images are links to downloaded files, so a custom reader is usually not needed. Inherit `BannerImageReader` (or `Base64BannerImageReader` to read other values the default way) with `[Serializable]` and a parameterless constructor; override `TryGetBytes`. Synchronous, main thread; no mutable state — the instance is shared. The value form must differ from base64 and `rsfile:` (e.g., your own scheme with `:`).

---

## Architecture

| Part | Type | Role |
|---|---|---|
| Bootstrap | `BannersLoader` | before the first scene: the "Banners" link source, preset, controllers; when the ResourceSync cache is ready — sync start and subscription to results if it started (a start failure is handled by the orchestrator) |
| Bus | `BannersBus` | click event; display facades (display data is the confirmed manifest once the global save is read); progress (`SyncProgress`) and sync wait; orchestrator entry points |
| Record schema | `BannerRecordParser`, `BannerEntryFormat` | record format, key and address validity rules; record check and parsing in two forms — display and manifest |
| Display | `IBannerSetController`, `BannerSetController`, `BannerRecordReader` | reading the confirmed manifest into banners (images, ownership on refusal), merge and order, filter, object ownership |
| Sync | `IBannerSyncController`, `BannerSyncController`, `BannerManifest` | "no sync" decision, the parsed new manifest (file keys, resolved copy) — one parse per string, reconciling with downloaded files, download cycle, confirmation |
| State | `BannersSyncData`, `BannersSyncDataController` | global save module (`Vortex.Banners`) and its single writer |
| Providers | `BannerSetProvider`, `BannerFileProvider` | manifest; a file by full address → `rsfile:` |
| File key | `BannerFileKey` | unambiguous string `<version length>:<version><address>` ↔ pair; the file request argument and the key of the module dictionaries |
| Loader | `BannersSyncProcess` | sync wait for `Loader` |
| Click | `BannerClickController`, `BannerLinkOpener` | event → jump |
| Views | `BannerRotatorView`, `BannerItemView`, `BannerDotView`, `BannerSingleView` | snapshot on `OnEnable`, display, release on `OnDisable` |

Sync flow per session:

```
ResourceSync OnReady (save is read)
  └── Start: no ResourceSync / empty resourceKey / empty fileResourceKey → done
manifest result (outside the cycle)
  ├── success and valid → new manifest (Pending) + its files ∩ F
  ├── invalid → error log; failure → no change
  └── reconcile: no new one → done
                 all files of F present → confirm → done
                 otherwise → cycle: Request(file) for each missing one
file result (in the cycle, among the waited) → link into the new one's files; none waited →
  all files of F present → confirm; done
confirmation: the new one's files → into the confirmed, extra ones removed,
  confirmed := resolved copy (addresses → rsfile:), new := none
```

Display takes the confirmed manifest on the view's `OnEnable` and keeps it until `OnDisable`; new data shows on the next enable. Every call builds the set anew.

---

## Contract

### Sync

- A manifest failure keeps the confirmed manifest; if a new one exists, its files are downloaded.
- During the download cycle manifest results are skipped; after the cycle a new manifest result means a new reconcile.
- A new manifest is confirmed only when all its files are downloaded. A file that failed is a progress step; the new manifest waits for the next manifest result (usually the next start).
- New-version files are written next to the old ones: display of the confirmed one is unaffected. After confirmation the unneeded files lose their link and are deleted by the storage cleanup on the next start.
- The wait completes on any outcome, including an exception.

### Manifest rejection

An error log with the record key and reason; the new manifest is not accepted:

- the record does not parse as a dictionary; it has no banners;
- a banner key is empty or contains `,`;
- `.sprite` or `.link` is missing; the link or an image address (`.sprite`, `.hover` if present) is not an absolute `http`/`https` address;
- a key in `order` repeats or matches no banner (an empty `order` is rejected too).

### Set rejection at display

Any reason — default set and an error log, on every view enable: the confirmed manifest does not parse, or the reader failed to return an image (file deleted, not an image). Global save not read, `resourceKey` empty or no confirmed manifest — "no data", default set without a log.

### Merge and order

| Mode | Composition |
|---|---|
| `ReplaceAll` | manifest banners |
| `ReplaceByKeyAddNew` | preset with replacement by key (whole banner) + new manifest keys |
| `ReplaceByKeyIgnoreNew` | preset with replacement by key; new manifest keys ignored |

Order: `order` keys (keys dropped from the composition are skipped) → manifest banners outside `order` by key (ordinal) → preset banners outside `order` in preset order. A preset banner replaced by key counts as a manifest banner (second group).

### Image ownership

Textures and sprites from files belong to the view and are destroyed on its `OnDisable`; those dropped by merge and filter are destroyed at once. Preset sprites are never destroyed. Files on disk are held by the sync module (the "Banners" link source).

---

## Limitations

- The single banner does not apply the merge mode: with `ReplaceByKeyIgnoreNew` it may show a banner the rotator does not have.
- The click handler only handles preset keys.
- Rotator steps are not validated: `step ≤ 0` switches every frame.
- A duplicate preset key is caught by the self-check; with a valid manifest in by-key modes it throws.
- The manifest target host is disabled in the active network environment (`HostDisabled`) — no request, the confirmed manifest stays.
- Full image addresses bypass the network host rules (host disabling, environments). The network rejects an address with `#` or a login/password — the file is unavailable, the new manifest will not be confirmed.
- A file gone from disk while its link remains in the module (WebGL: the tab closed before syncing with IndexedDB; external cleanup) is not downloaded again by itself: display shows the default set with an error log until the server changes the version or address.
- A service key with a dot and no `.sprite` (e.g. `meta.updated`) rejects the whole manifest.
- Each downloaded file costs two global save commits (ResourceSync and banners); a run with the same manifest is an extra write.
- Unneeded files free disk space only on the next start.
- The sync wait may never end (Usage, section 5).
- Without a domain reload (Enter Play Mode Options) the "global save is read" flag stays from the previous run until the save loads — the first scene may show the previous session's set until the view is enabled again.

---

## File structure

```
BannersSystem/
├── Bootstrap/ (BannersLoader, BannersSyncProcess)
├── Bus/BannersBus.cs
├── Controllers/ (IBannerSetController, BannerSetController, BannerRecordParser, BannerRecordReader,
│                 IBannerSyncController, BannerSyncController, BannerManifest, BannersSyncDataController,
│                 BannerClickController, BannerLinkOpener)
├── DefineSettings/ (SdkSettings.Banners.cs, asmref)
├── Editor/ (BannerSetPresetFinder, MenuController)
├── Example/ (Banners.prefab, BannersManifest.example.json)
├── Handlers/BannerClickHandler.cs
├── Model/ (Banner, BannerFileKey, BannersSyncData, BannerMergeMode, BannerFallbackMode, BannerEntryFormat,
│           Content/BannerSetContent, Content/BannerFileContent)
├── Plugins/WebGL/VortexBannersOpenUrl.jslib
├── Presets/ (BannerSetPreset, BannerPresetEntry, BannerSetPresetErrors, self-check)
├── Providers/ (BannerSetProvider, BannerFileProvider)
├── Readers/ (BannerImageReader, Base64BannerImageReader)
└── Views/ (BannerRotatorView, BannerItemView, BannerDotView, BannerSingleView)
```
