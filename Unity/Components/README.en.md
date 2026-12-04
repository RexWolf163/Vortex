# Components

**Namespace:** `Vortex.Unity.Components`
**Assembly:** `ui.vortex.unity.components`

## Purpose

A set of ready-made MonoBehaviour components for common tasks: binding data to UI, scene management, declarative lifecycle callbacks, persistent containers.

Capabilities:
- Declarative binding of text, sprites, and actions to `UIComponent` via Inspector
- Language switching with active language visual indication
- Async scene loading and unloading with dropdown selection
- Lifecycle events (`Awake`, `OnDestroy`, `OnEnable`, `OnDisable`) via `UnityEvent` without code
- Persistent container with duplication protection across scene changes
- `UiComponentDashboard` editor panel (experimental) — a "remote control" for the control scripts of a complex UI element, without crawling the tree

Out of scope:
- Application loading logic (see `LoaderSystem/`)
- Business logic and controllers

## Dependencies

| Dependency | Purpose |
|------------|---------|
| `Vortex.Core.AppSystem` | `App.GetState()`, `App.OnStart`, `AppStates` |
| `Vortex.Core.LocalizationSystem` | `Localization`, `Translate()`, `SetCurrentLanguage()` |
| `Vortex.Unity.UI.UIComponents` | `UIComponent`, `UIComponentText`, `UIComponentButton`, `UIComponentGraphic`, `[UIComponentLink]` |
| `Vortex.Unity.UI.StateSwitcher` | `StateItem` — base of `TextSwitch` |
| `Vortex.Unity.AppSystem` | `TimeController` — deferred scene loading |
| `Vortex.Unity.LocalizationSystem` | `[LocalizationKey]`, `[Language]` — key selection attributes |
| `Vortex.Unity.EditorTools` | `[AutoLink]`; `DrawingUtility.DrawSelector` — key and language selection on the dashboard panel |
| `Vortex.Unity.Extensions` | `RichTextHelpBox` — messages on the dashboard panel (editor only) |
| Odin Inspector | `[Button]`, `[TitleGroup]`, `[ValueDropdown]`; dashboard panel — `[OnInspectorGUI]`, `[InfoBox]`, `[HorizontalGroup]`, `SirenixEditorGUI` |

---

## Architecture

```
Components/
├── LoaderSystem/              # Launch and loading visualization (separate README)
├── Misc/
│   ├── Controls/              # Data binding to UIComponent
│   │   ├── SetTextComponent       # Text (with localization)
│   │   ├── SetSpriteComponent     # Sprite
│   │   ├── SetActionComponent     # Action (UnityEvent → button)
│   │   ├── SetLocaleHandler       # Language switcher
│   │   └── IUIComponentControl    # Control script contract (internal)
│   ├── StateSwitcher/
│   │   └── TextSwitch             # StateItem: text on a UIComponent
│   ├── MBHandlers/
│   │   └── MonoBehaviourEventsHandler  # Declarative lifecycle events
│   └── NotDestroyableSystemContainer   # DontDestroyOnLoad with duplication guard
├── SceneControllers/          # Scene loading/unloading
│   ├── SceneHandler               # Abstract base
│   ├── LoadSceneHandler           # Single/Additive loading
│   └── UnloadSceneHandler         # Unloading
└── UiComponentDashboardSystem/  # "Remote control" panel of a complex UI element (experimental)
    ├── UiComponentDashboard       # Component: index + panel (ExtEditor, editor only)
    └── Editor/                    # Groups, control script views, view registry
```

---

## Misc/Controls — UIComponent Data Binding

Four components for declarative `UIComponent` configuration via Inspector. Each sits on the GameObject of its own `UIComponent` (the `uiComponent` field). Components with `position` address a part inside the `UIComponent`: an index `≥ 0` is a single part; `-1` means all parts of that type for `SetTextComponent` and `SetSpriteComponent`, and the first button for `SetActionComponent` (`SetAction` without a position takes part `0`).

### SetTextComponent

Sets fixed or localized text. `[ExecuteInEditMode]` — text is visible in the editor without running.

| Field | Type | Description |
|-------|------|-------------|
| `key` | `string` | Localization key (`[LocalizationKey]` — dropdown) |
| `useLocalization` | `bool` | `true` — `key.Translate()`, `false` — raw string |
| `uiComponent` | `UIComponent` | Target component (`[AutoLink]`) |
| `position` | `int` | `UIComponentText` index (-1 = all texts) |

Subscribes to `Localization.OnLocalizationChanged`, `Localization.OnInit`, `App.OnStart`. Updates automatically on language change. The `Set Locale` button re-applies the text.

### SetSpriteComponent

Sets a fixed sprite. One-time assignment on `OnEnable`; the `Set Sprite` button re-applies it.

| Field | Type | Description |
|-------|------|-------------|
| `sprite` | `Sprite` | Target sprite |
| `uiComponent` | `UIComponent` | Target component (filled in `OnValidate` in the editor if empty) |
| `position` | `int` | `UIComponentGraphic` index (-1 = all graphics) |

### SetActionComponent

Binds `UnityEvent` to a `UIComponent` button click with the chosen pointer button on `OnEnable` (`SetAction(action, position, button)`). On `OnDisable`, removes the action of that pointer button (sets `null`). Two components can be put on one button — for LMB and for RMB: the actions do not overwrite each other.

| Field | Type | Description |
|-------|------|-------------|
| `events` | `UnityEvent` | Click callbacks |
| `uiComponent` | `UIComponent` | Target component (`[AutoLink]`) |
| `position` | `int` | `UIComponentButton` index (-1 = first button) |
| `button` | `ClickButton` | Pointer button: `Left` (LMB, default) or `Right` (RMB — only on a part with `AdvancedButton`, otherwise `Debug.LogWarning` and the action is not bound) |

### SetLocaleHandler

Language switch button. On click, calls `Localization.SetCurrentLanguage()`. Displays the localized language name and an optional switcher indicator for the active language. The `Set Locale` button re-applies the caption.

| Field | Type | Description |
|-------|------|-------------|
| `uiComponent` | `UIComponent` | Target component |
| `language` | `string` | Language code (`[Language]` — dropdown) |
| `useSwitch` | `bool` | Show `SwitcherState.On/Off` for active language |

### IUIComponentControl contract

An `internal interface` in `Misc/Controls`: the target `UIComponent` (`Target`) and an entry point that re-applies the script's persistent setting (`Apply`). All four scripts implement it explicitly — the contract is invisible outside the assembly, and the scripts' behavior is unchanged.

| Script | `Target` | `Apply()` |
|--------|----------|-----------|
| `SetTextComponent` | `uiComponent` | same as the `Set Locale` button |
| `SetSpriteComponent` | `uiComponent` | same as the `Set Sprite` button |
| `SetLocaleHandler` | `uiComponent` | same as the `Set Locale` button |
| `SetActionComponent` | `uiComponent` | empty: the script's effect is binding a handler at runtime; in edit mode the handler is not persisted |

`UiComponentDashboard` uses the contract to find control scripts and to call `Apply` in `Apply All`.

---

## Misc/StateSwitcher — StateItems for UIStateSwitcher

### TextSwitch

A `StateItem` for `UIStateSwitcher`: when the owning state activates, it sets a fixed text on a `UIComponent` (modeled after `SetTextComponent`). `DefaultState()` sets an empty string.

| Field | Type | Description |
|-------|------|-------------|
| `key` | `string` (`[LocalizationKey]`) | Text or localization key |
| `useLocalization` | `bool` (default `true`) | `true` → `key.Translate()`, `false` → `key` as-is |
| `uiComponent` | `UIComponent` | Target text component |
| `position` | `int` (`[UIComponentLink(UIComponentText)]`) | `< 0` — into all text fields, otherwise a single one by index |

In the `UIStateSwitcher` inspector dropdown the entry is registered as **Text → Switch Text**.

---

## MonoBehaviourEventsHandler

Declarative MonoBehaviour lifecycle event binding via `UnityEvent` in Inspector.

| Field | Invoked in |
|-------|-----------|
| `onAwake` | `Awake()` — if the component is enabled |
| `onDestroy` | `OnDestroy()` — if the component is enabled |
| `onEnable` | `OnEnable()` |
| `onDisable` | `OnDisable()` |

Allows designers to configure lifecycle reactions without writing scripts.

---

## NotDestroyableSystemContainer

Persistent container (`DontDestroyOnLoad`) with key-based duplication protection.

| Field | Type | Description |
|-------|------|-------------|
| `key` | `string` | Unique container identifier |

On `Awake`, searches for all `NotDestroyableSystemContainer` instances, including inactive ones. If another with the same `key` is found — destroys itself. Otherwise — calls `DontDestroyOnLoad`. Protects against duplicates when launching from an arbitrary scene in the editor.

---

## SceneControllers

Components for scene management via Inspector.

### SceneHandler (abstract)

Base class. The `sceneName` field with dropdown selection from Build Settings (`@DropDawnHandler.GetScenes()`). Abstract `Run()` method with `[Button]` for Inspector testing.

### LoadSceneHandler

Async scene loading via `TimeController.Accumulate` (guards against scene flicker when launching from the editor). The `additiveMode` field switches between `LoadSceneMode.Single` and `LoadSceneMode.Additive`. On destroy, the deferred call is removed.

### UnloadSceneHandler

Async scene unloading by name.

---

## UiComponentDashboard (experimental)

> **Experimental:** the panel is built; acceptance in Unity against the spec scenarios has not been completed yet.

A component on the root of a complex UI element. It collects child `UIComponent`s into an index and shows them on its inspector panel as collapsible groups named after the layer. Each group lists the `Misc/Controls` control scripts of that layer with their current settings: an edit on the panel is written straight into the script, and an external edit of the script shows up on the panel right away. The goal is to configure the element during layout without crawling the tree. At runtime the component does nothing.

### How to use

1. Add `UiComponentDashboard` to the root of the element.
2. Press `Scan` — the index receives every `UIComponent` of the subtree (root included, inactive ones too), except the subtrees of nested dashboards.
3. Expand the group of the layer you need and edit the control scripts' settings.
4. Press `Apply All` to make the scripts apply their settings to the parts.

### Panel

| Element | Purpose |
|---------|---------|
| `Scan` | Rebuild the index and the nested dashboards list (one Undo step, prefab override). The button is red when the index is stale: a deleted element, the set differs from the tree, or the set of nested dashboards changed |
| `Apply All` | Each control script of the index applies its setting to the part once; targets are marked dirty. No Undo. Nested dashboards are not touched. Works in Play Mode too |
| Group sorting | `Hierarchy` — top-down tree traversal, `Alphabetical` — by layer name. Changes only the display order, not the index. Per dashboard |
| Explanation | Groups with scripts are "layout constants"; groups marked "dynamic" have no scripts — their content is set by code |
| Nested dashboards | A list of links; a click selects the dashboard in the hierarchy. Hidden when there are none |
| Groups | One per `UIComponent` of the index, collapsed by default. Header — layer name (with a grey path from the root when names repeat), "dynamic" and "inactive" labels, a `Ping` button |
| Script entries | A collapsible box per script (expanded by default): type, `#N` when there are several scripts of one type, `Ping` |

Control script views:

| Script | Controls |
|--------|----------|
| `SetTextComponent` | key (selection from localization), key translation preview, `useLocalization`, position |
| `SetSpriteComponent` | sprite, position |
| `SetActionComponent` | `UnityEvent`, position |
| `SetLocaleHandler` | language (selection), `useSwitch` |

Position is an integer slider from `-1` to the last part of the required type, plus a field with the selected part. Editing through the panel equals editing in the regular inspector: Undo, prefab override, `OnValidate`.

---

## Edge Cases

| Situation | Behavior |
|-----------|----------|
| `SetTextComponent` / `SetSpriteComponent` / `SetActionComponent` without `UIComponent` | `LogError`, component does not function |
| `SetTextComponent` before `Localization` initialization | Empty string; updates on `Localization.OnInit` |
| `SetLocaleHandler` — current language matches `language` | Switcher = `On`, repeated `SetCurrentLanguage` call is harmless |
| `NotDestroyableSystemContainer` with empty `key` | `LogError`, but `DontDestroyOnLoad` is still called |
| Two `NotDestroyableSystemContainer` with same `key` | The second destroys itself in `Awake` |
| `position = -1` in Set components | `SetTextComponent` / `SetSpriteComponent` — all parts of that type; `SetActionComponent` — the first button |
| Dashboard: deleted index element before `Scan` | `Scan` is red; the deleted element's group is not built, a warning with their count is shown above the groups; `Apply All` skips it |
| Dashboard: a script's reference is empty or points to a foreign `UIComponent` | The entry shows an error line; `Apply All` skips such a script |
| Dashboard: several `UIComponent`s on one GameObject | A layout error: the group header shows a red «несколько UIComponent» ("several UIComponents") label, the body shows an error line |
| Dashboard: a control script without a view | The entry shows «Вида нет» ("No view") |
| Dashboard: two scripts of one type on a layer with the same position (including `-1`) | A warning in the group: they write into the same part, the last one wins |
| Dashboard: two views for one script type | Configuration error: `LogError` and an exception on every group rebuild |
| Dashboard: several objects selected | The panel shows only the hint "Select one dashboard" |
