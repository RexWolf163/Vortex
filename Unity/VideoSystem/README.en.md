# VideoSystem (Unity)

Unity driver implementation for the video system.

## Purpose

Platform adaptation of `VideoController`: screen resolution and display mode management via `UnityEngine.Screen`, settings persistence in `PlayerPrefs`, UI components for resolution and mode selection.

- Collecting available device resolutions, deduplicated and limited by monitor capabilities
- Filtering screen modes by platform
- Applying resolution and mode via `Screen.SetResolution`; in `FullScreenWindow` — always the desktop resolution
- Settings save/load through `PlayerPrefs`
- Inspector components: resolution and mode dropdowns

Out of scope: graphics quality, VSync, frame rate, render settings.

## Dependencies

- `Vortex.Core.VideoSystem` — `VideoController` bus, `IVideoDriver`, `ScreenMode`
- `Vortex.Core.System` — `Singleton<T>`
- `Vortex.Core.Extensions` — `ActionExt` (`AddNew`)
- `Vortex.Core.LocalizationSystem` — `StringExt.Translate()` (mode name localization)
- `Vortex.Unity.UI.Misc` — `DropDownComponent`

---

## Usage

### Minimal Setup

The driver registers automatically via `[RuntimeInitializeOnLoadMethod]`. No additional actions required.

### Video Settings UI

1. Create a `DropDownComponent` on the scene
2. Add `ScreenResolutionHandler`, assign the `DropDownComponent` reference
3. For modes — add `ScreenModeHandler`, assign `DropDownComponent`, populate `whiteList` with desired modes
4. If needed — set `localeTagPrefix` for mode name localization

### Mode Localization

Localization keys are formed as `{localeTagPrefix}{ScreenMode}`:

```
# Example with localeTagPrefix = "settings.video."
settings.video.FullScreenWindow    → Fullscreen Window
settings.video.Windowed            → Windowed
settings.video.ExclusiveFullScreen → Exclusive Fullscreen
settings.video.MaximizedWindow     → Maximized Window
```

---

## VideoDriver

`IVideoDriver` implementation. Partial class across three files.

### Architecture

```
VideoDriver (Singleton<VideoDriver>, IVideoDriver)
├── VideoDriver.cs              — Init/Destroy, resolution collection, modes, Set/Get, applying to the screen
├── VideoDriverExtLoading.cs    — [RuntimeInitializeOnLoadMethod] auto-registration, Save/Load
└── VideoDriverExtMonitor.cs    — native mode and desktop resolution of the primary monitor
```

### Selected vs. Applied Resolution

The driver stores the resolution selected by the player separately from what is applied to the screen:

| Mode | Applied |
|------|---------|
| `FullScreenWindow` | Desktop resolution of the primary monitor |
| Others | Selected resolution |

- `SetResolution()` in `FullScreenWindow` only saves the selection, the picture does not change
- `SetScreenMode()` applies the saved selection when switching from `FullScreenWindow` to another mode
- `GetResolution()` and `PlayerPrefs` always hold the selected resolution, not the applied one
- On initialization in `FullScreenWindow` the desktop resolution is applied again: Unity restores the previous resolution, while the desktop may have changed

### Contract

**Input:**
- Automatic registration via `[RuntimeInitializeOnLoadMethod]`
- Controller registry references via `SetLinks()` (called in `OnDriverConnect`)

**Output:**
- Populated `AvailableResolutions` and `AvailableScreenModes` registries in `VideoController`
- `OnInit` event after initialization
- Settings in `PlayerPrefs` (key `VideoSettings`)

**Save format:**

```
{resolution};{screenModeByte}
```

Example: `1920x1080;1`

`resolution` — string in `{width}x{height}` format. `screenModeByte` — numeric `ScreenMode` value.

**Guarantees:**
- Resolutions are deduplicated by `width × height` (refresh rate ignored)
- On Windows, resolutions above the primary monitor's native mode (virtual DSR/VSR modes) are excluded from the list
- Modes are filtered by platform via conditional compilation
- Loading with `try/catch` — on corrupt data, settings reset to current screen parameters
- Settings are saved on every resolution or mode change

**Limitations:**
- If `VideoController.SetDriver` returns `false` — instance is destroyed (`Dispose()`)
- Native mode and desktop resolution are taken from the primary monitor, even if the game window is on another one
- Outside Windows the monitor's native mode is not detected (the list is not limited by it), and `Screen.currentResolution` is used as the desktop resolution

---

### Platform Mode Filtering

| ScreenMode | Windows | macOS | Linux | Other |
|------------|---------|-------|-------|-------|
| `FullScreenWindow` | + | + | + | + |
| `Windowed` | + | + | + | - |
| `MaximizedWindow` | + | + | - | - |
| `ExclusiveFullScreen` | + | - | - | - |

---

## Handlers

UI components for video settings. Work with `DropDownComponent`.

### ScreenModeHandler

Screen mode dropdown with filtering and localization.

```
ScreenModeHandler (MonoBehaviour)
├── dropDownComponent: DropDownComponent   — dropdown UI
├── localeTagPrefix: string                — localization key prefix
└── whiteList: ScreenMode[]               — allowed modes
```

**Behavior:**
- `Awake` — builds whitelist from `ScreenMode` array
- `OnEnable` — queries available modes from `VideoController`, filters by whitelist, localizes names (`"{prefix}{mode}".Translate()`), passes to `DropDownComponent` with current index
- On selection — calls `VideoController.SetScreenMode()`

### ScreenResolutionHandler

Screen resolution dropdown.

```
ScreenResolutionHandler (MonoBehaviour)
├── dropDownComponent: DropDownComponent   — dropdown UI
└── _list: string[]                        — resolution list copy
```

**Behavior:**
- `OnEnable` — copies resolution list from `VideoController`, passes to `DropDownComponent` with current index
- On selection — calls `VideoController.SetResolution()`
- In `FullScreenWindow` the dropdown stays active and shows the selected resolution, not the applied one

---

## Edge Cases

| Scenario | Behavior |
|----------|----------|
| First launch (no save) | Current screen parameters used and saved |
| Saved resolution unavailable | On initialization the desktop resolution becomes the selected one, or the largest available if it is not in the list; saved, `Debug.LogWarning` |
| `SetResolution` with a resolution not in the list | `Debug.LogError`, the selection does not change |
| Desktop resolution not detected in `FullScreenWindow` | The selected resolution is applied |
| Resolution list is empty | Nothing is applied to the screen on initialization; `SetScreenMode` throws `KeyNotFoundException` if the selected resolution has to be applied |
| Corrupt data in `PlayerPrefs` | `try/catch` → reset to current screen parameters |
| Empty `whiteList` in `ScreenModeHandler` | Empty dropdown list |
| `OnEnable` before `VideoController.OnInit` | Empty registries — dropdown is empty |
