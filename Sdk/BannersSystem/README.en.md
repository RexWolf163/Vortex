# BannersSystem

**Namespace:** `Vortex.Sdk.BannersSystem`
**Assembly:** `ru.vortex.sdk.banners`
**Status:** experimental

> The package is built from its spec and checked by code reviews. Compilation in Unity, the inspector look, and acceptance scenarios on Standalone and WebGL have not been run yet. The public surface may change.

---

## Purpose

Server-driven banners without a new build: a default set in the preset, a server set from the ResourceSync cache, merging by mode, a rotator with key-mask filters, a single banner by key, and a click event.

Features:

- `BannerSetPreset` — the preset (core asset, one per project): ResourceSync record key, merge mode, default set, record image reader
- `BannerRotatorView` — carousel: timer switching, selection dots, white and black lists of key masks
- `BannerSingleView` — one banner by a preset key
- `BannerClickHandler` — layout reaction (`UnityEvent`) to a click on the banner with a given key
- `BannersBus.OnClick` — "banner with key X clicked" event for code
- `BannerImageReader` — seam "image field value → bytes"; by default `Base64BannerImageReader`: base64 or an `rsfile:<sha256>` file link (via `StringExtFile`)
- `BannerSetProvider` — a ResourceSync provider of the `BannerSetContent` kind: receives the record from the server, moves images to files by default (the record keeps links)
- `ISelfCheck` self-checks for the preset, rotator, single banner and handler; menu `Tools/Vortex/Configs/Banners Settings`

Out of scope:

- How the record is formed on the server
- Networking — the package only reads the ResourceSync cache
- Social buttons

---

## Dependencies

- `ru.vortex.core.resourcesync`, `ru.vortex.unity.resourcesync` — cache read, readiness, `[ResourceKey]`, base kind `ResourceContent`, provider base `DictionaryProvider<TContent>`
- `ru.vortex.core.networksystem` — `Query` in the provider base signatures
- `ru.vortex.core.masksystem` — filter masks, link parsing (`UrlController`)
- `ru.vortex.unity.CoreAssetsSystem` — `ICoreAsset`, preset creation
- `ru.vortex.unity.datatests.selfcheck` — `ISelfCheck`
- `ru.vortex.extensions` — Vortex serializer (dictionary protocol), `StringData`
- `ru.vortex.unity.app` — `TimeController`
- `ru.vortex.unity.ui.misc` — `Pool`, `PoolItem`, `UIComponent`
- `ru.vortex.unity.editortools` — `AutoLink`
- `ru.vortex.unity.extensions` — asset lookup for the menu
- Odin Inspector — dropdowns, info boxes

---

## Usage

### 1. Enabling the package

Toggle `bannersSdk` in `SdkSettings` (define `USING_VORTEX_BANNERS`). With the package off, the assembly does not compile and components on prefabs become Missing Script. `SdkSettings` variants in AssetSwap do not inherit the toggle — enable it there by hand.

### 2. Preset

Created in `Assets/Resources/Settings/` when the package is enabled (or via `Tools/Vortex/Debug/Check Core Assets`). Exactly one per project: zero, or two and more, is an error at game start.

| Field | Meaning |
|---|---|
| `resourceKey` | ResourceSync record key of the "banner set" kind. Empty — always the default set |
| `mode` | `ReplaceAll` — the whole server set; `ReplaceByKeyAddNew` — replace by key and add new banners; `ReplaceByKeyIgnoreNew` — replace by key without new ones |
| `banners` | Default set: key, image, hover image (optional), `http`/`https` link |
| `imageReader` | Record image reader; base64 PNG/JPG by default |

### 3. Server record

A "string → string" dictionary in the Vortex serializer format (ResourceSync dictionary protocol):

| Key | Value | Required |
|---|---|---|
| `<key>.sprite` | image — value for the reader | yes |
| `<key>.hover` | hover image | no |
| `<key>.link` | absolute `http`/`https` address | yes |
| `order` | keys separated by `,` — display order (spaces are not trimmed) | no |

The banner key is everything before the last `.`; unknown fields and keys without `.` (other than `order`) are ignored.

The record is received by `BannerSetProvider`: add it to the provider list of the ResourceSync asset (key, request target, launch mode) and pick this key in the preset's `resourceKey`. The response body is a dictionary (the network body provider must read dictionaries, e.g. `NewtonsoftBodyProvider`). base64 images are stored as separate files by default (`storeImagesInFiles`), the cache keeps `rsfile:<sha256>` links: the save does not grow and the reader understands the link itself. Unused files are cleaned up later, on the next start (the `Unity/ResourceSyncSystem` README). The provider does not validate the record schema — parsing at display time does. If the host is disabled in the active network environment (`HostDisabled`), no request is made and the cache does not change — the previous record or the default set is shown.

### 4. Rotator

`BannerRotatorView` on a screen object; roots and pools are child objects:

- `banners` — pool, item is a prefab with `BannerItemView` (`UIComponent`: part 0 — image, 1 — hover; switcher `On` — current banner);
- `dots` — pool, item is a prefab with `BannerDotView` (switcher `On` — current);
- `content`, `dotsRoot` — display roots; **the dots root needs a `LayoutGroup`**: the pool places a new item far off screen;
- `step` — switch step (real-time seconds), `pauseMultiplier` — pause after a dot selection (step × multiplier, 3 by default);
- `white`, `black` — key masks; an empty list disables the filter, black wins over white.

### 5. Single banner

`BannerSingleView`: key — dropdown of preset keys; `fallback` — what to do when a valid record has no banner for the key: `Hide` or `ShowPreset`. Key missing from the preset too — hide and log an error.

### 6. Reacting to a click

- Layout: `BannerClickHandler` — a preset key and a `UnityEvent`; fires only while enabled.
- Code: `BannersBus.OnClick += key => …`. A subscriber exception is logged and does not affect other subscribers or the link jump.

Click order: the event, then the link jump (WebGL — same tab, otherwise `Application.OpenURL`). A click on a selection dot does not raise the event.

### 7. Custom image reader

Needed only if the image value is neither base64 nor an `rsfile:` link (the default reader understands both). Inherit `BannerImageReader` (or `Base64BannerImageReader` to read other values the default way) with `[Serializable]` and a parameterless constructor; override `TryGetBytes`. Synchronous, main thread; no mutable state — the instance is shared. The value form must differ from base64 and `rsfile:` (e.g., your own scheme with `:`).

---

## Architecture

| Part | Type | Role |
|---|---|---|
| Bootstrap | `BannersLoader` | before the first scene: preset, controller, cache-ready flag (`ResourceSync.OnReady`) |
| Bus | `BannersBus` | click event; state for views; reading the cache record (cache ready, key set) |
| Contract | `IBannerSetController` | rotator set with filter, single banner, release; stateless |
| Implementation | `BannerSetController`, `BannerRecordParser` | record parsing and validation, merge and order, filter, object ownership |
| Click | `BannerClickController`, `BannerLinkOpener` | event → jump |
| Views | `BannerRotatorView`, `BannerItemView`, `BannerDotView`, `BannerSingleView` | snapshot on `OnEnable`, display, release on `OnDisable` |

A view takes the set on `OnEnable` and keeps it until `OnDisable`; new server data shows on the next enable. Every call builds the set anew.

---

## Contract

### Set rejection

Any reason — default set and an error log with the record key and reason, on every view enable:

- the record does not parse as a dictionary;
- the record has no banners;
- a banner key is empty or contains `,`;
- a banner lacks `.sprite` or `.link`; the link is not an absolute `http`/`https` address;
- a key in `order` repeats or matches no record banner (an empty `order` is rejected too);
- the reader failed to return `.sprite` or an existing `.hover` (images of all record banners are read).

Cache not ready, `resourceKey` empty or no record — "no data", default set without a log.

### Merge and order

| Mode | Composition |
|---|---|
| `ReplaceAll` | record banners |
| `ReplaceByKeyAddNew` | preset with replacement by key (whole banner) + new record keys |
| `ReplaceByKeyIgnoreNew` | preset with replacement by key; new record keys ignored |

Order: `order` keys (keys dropped from the composition are skipped) → record banners outside `order` by key (ordinal) → preset banners outside `order` in preset order. A preset banner replaced by key counts as a record banner (second group).

### Image ownership

Record textures and sprites belong to the view and are destroyed on its `OnDisable`; those dropped by merge and filter are destroyed at once. Preset sprites are never destroyed.

---

## Limitations

- The single banner does not apply the merge mode: with `ReplaceByKeyIgnoreNew` it may show a banner the rotator does not have.
- The click handler only handles preset keys.
- Rotator steps are not validated: `step ≤ 0` switches every frame.
- A duplicate preset key is caught by the self-check; with a valid record in by-key modes it throws.
- Without a domain reload (Enter Play Mode Options) the cache-ready flag may stay open from the previous run — ResourceSync does not reset its state.

---

## File structure

```
BannersSystem/
├── Bootstrap/BannersLoader.cs
├── Bus/BannersBus.cs
├── Controllers/ (IBannerSetController, BannerSetController, BannerRecordParser, BannerClickController, BannerLinkOpener)
├── DefineSettings/ (SdkSettings.Banners.cs, asmref)
├── Editor/ (BannerSetPresetFinder, MenuController)
├── Handlers/BannerClickHandler.cs
├── Model/ (Banner, BannerMergeMode, BannerFallbackMode, BannerEntryFormat, Content/BannerSetContent)
├── Plugins/WebGL/VortexBannersOpenUrl.jslib
├── Presets/ (BannerSetPreset, BannerPresetEntry, BannerSetPresetErrors, self-check)
├── Providers/BannerSetProvider.cs
├── Readers/ (BannerImageReader, Base64BannerImageReader)
└── Views/ (BannerRotatorView, BannerItemView, BannerDotView, BannerSingleView)
```
