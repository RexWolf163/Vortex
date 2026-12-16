# UIBuilder

**Namespace:** `Vortex.Unity.UI.UIBuilder`
**Assembly:** `ru.vortex.unity.ui.uibuilder` (Editor only)

## Purpose

An editor layout tool: in one action it creates a ready UI layer from a primitive prefab under the selected object — a `UIComponent` container, the primitive instance inside, collected parts, and the required `Set*Component`s with their links. A separate item builds an interface window skeleton (`UserInterface` with a tweener, a cover and a container) and, optionally, its preset in the database.

Features:
- A primitive catalog per folder (including subfolders), picked from a dropdown grouped by subfolder
- Hierarchy context menu: `Vortex Primitives/Create Text`, `Vortex Primitives/Create Button`, `Vortex Primitives/Create UserInterface`
- Window parameters depend on the selected primitive: a section is shown only if the primitive has the matching part
- Module settings on the `Project Settings → Vortex/UIBuilder` page; the file lives outside `Assets` and never ships in a build
- One Undo entry for the whole creation; a build error rolls back what was created
- New element kinds and sections can be added without touching the core

Out of scope:
- The primitives themselves and their structure (project prefabs)
- Runtime behaviour of `UIComponent` and `Set*Component` (`UIComponents`, `Components`)

## Dependencies

| Dependency | Purpose |
|------------|---------|
| `ru.vortex.unity.ui.misc` | `UIComponent` and its parts (`UIComponentText/Graphic/Button`) |
| `ui.vortex.unity.components` | `SetTextComponent`, `SetSpriteComponent`, `SetActionComponent` |
| `ru.vortex.unity.localization` | `[LocalizationKey]` — key selector in the locale section |
| `ru.vortex.unity.editortools` | `SearchablePopup` — primitive dropdown |
| `ru.vortex.unity.uiprovider` | Create UserInterface: `UserInterface`, `UserInterfacePreset` |
| `ru.vortex.unity.database` | Create UserInterface: marking the preset for the database (`DatabasePresetAddressables`, with `ENABLE_ADDRESSABLES`) |
| `ru.vortex.unity.assetcachesystem` | Create UserInterface: `DataStorageTransport` — the content loader (with `ENABLE_ADDRESSABLES`) |
| `ru.vortex.unity.virtualcursorsystem` | Create UserInterface: `FocusGroup` on the container (with `USING_VORTEX_CURSOR`) |
| Odin Inspector | Drawing settings and sections (`PropertyTree`, `[FolderPath]`, `[ValueDropdown]`) |

The AssetCacheSystem and VirtualCursorSystem assemblies compile only with their symbols; without a symbol the matching component is not added, everything else works.

---

## Usage

1. `Project Settings → Vortex/UIBuilder` — set the primitive folder for each module, optionally the default prefab, name and size.
2. Right-click an object in the Hierarchy → `Vortex Primitives/Create Text` or `Create Button`.
3. In the window pick a primitive, the layer name, fill in the sections → «Создать» (Create).

Interface window: right-click an object in the Hierarchy → `Vortex Primitives/Create UserInterface` → fill in the fields (see "Creating an interface") → «Создать» (Create).

---

## Architecture

```
UIBuilder/
├── UIBuilderController.cs          # Core: module discovery, menu item → window, layer build
├── UIBuilderSettings.cs            # ScriptableSingleton in ProjectSettings/, sync with modules
├── UIBuilderSettingsProvider.cs    # Project Settings → Vortex/UIBuilder page
├── UIBuilderCreateWindow.cs        # Creation parameters window
├── UIBuilderCatalog.cs             # Prefab catalog of a folder (with subfolders)
├── UserInterfaceCreateWindow.cs    # Create UserInterface: menu item, window, remembered choice
├── UserInterfaceBuilder.cs         # Create UserInterface: window skeleton and preset build
├── Shortcuts/                      # Layout hotkeys (shared code — EditorTools/HierarchyTools)
│   ├── BackgroundLayerShortcut.cs  # Alt+I — Background layer with an Image
│   ├── ServiceLayerShortcut.cs     # Ctrl+Alt+W — empty [Service] layer without a RectTransform
│   ├── TweenerHubShortcut.cs       # Alt+T / Ctrl+Alt+T — TweenerHub on the object / as a layer
│   └── UIStateSwitcherShortcut.cs  # Alt+S / Ctrl+Alt+S — UIStateSwitcher on the object / as a layer
├── Base/
│   ├── UIBuilderModule.cs          # Element kind module (+ generic UIBuilderModule<TSettings>)
│   ├── UIBuilderModuleSettings.cs  # Common module settings
│   └── UIBuilderSection.cs         # Creation parameters section
├── Modules/
│   ├── TextModule.cs               # Text + TextModuleSettings
│   └── ButtonModule.cs             # Button + ButtonModuleSettings
└── Sections/
    ├── LocaleSection.cs            # UIComponentText → SetTextComponent
    ├── IconSection.cs              # UIComponentGraphic → SetSpriteComponent
    └── ActionSection.cs            # UIComponentButton → SetActionComponent
```

### Module (`UIBuilderModule`)

An element kind: its own settings (`SettingsType`), title (`Title`), section set (`CreateSections()`) and build step (`Apply`). Stateless; requires a parameterless constructor. The core discovers non-abstract subclasses via `TypeCache`. A module declares its own menu item — a static `[MenuItem]` that calls `UIBuilderController.Open<TModule>`.

| Module | Menu | Sections | Default layer name |
|--------|------|----------|--------------------|
| `TextModule` | `Vortex Primitives/Create Text` | Locale | `Text` |
| `ButtonModule` | `Vortex Primitives/Create Button` | Locale, Icon, Action | `Button` |

### Settings (`UIBuilderSettings`, `UIBuilderModuleSettings`)

`UIBuilderSettings` is a `ScriptableSingleton` stored in `ProjectSettings/VortexUIBuilderSettings.asset`: outside `Assets`, never in a build, kept in VCS. It holds one `UIBuilderModuleSettings` per module (`[SerializeReference]`).

Common module settings fields:

| Field | Type | Description |
|-------|------|-------------|
| `folder` | `string` (`[FolderPath]`) | Primitive folder, scanned with subfolders. Empty — module not configured |
| `defaultPrefab` | `GameObject` (`[ValueDropdown]`) | Primitive preselected when the window opens. Picked from the folder catalog |
| `defaultLayerName` | `string` | Name of the created layer. The subclass sets the default via its constructor |
| `defaultSize` | `Vector2` | Size of the created layer (`sizeDelta`), `240 × 80` by default |

Besides module settings, the page has a **Background Layer (Alt+I)** block: `backgroundColor` — the `Image` color of the layer created by `Add BackgroundLayer`, black by default.

**Sync** (`Sync`) runs when the settings page opens and when settings of a missing module are requested:
- adds settings for modules that have none;
- removes entries whose class is not found, settings of modules that no longer exist, and duplicates (the first one is kept);
- every removal is logged, changes are saved to disk.

### Section (`UIBuilderSection`)

A shared piece of creation parameters bound to a `UIComponent` part type (`PartType`). Section fields (`[SerializeField]`) are drawn by Odin. Instances are recreated on every primitive selection and are not saved.

| Section | Part | Fields | Adds |
|---------|------|--------|------|
| `LocaleSection` | `UIComponentText` | `localeKey` (`[LocalizationKey]`), `useLocalization = false` | `SetTextComponent` with the key, if the key is set |
| `IconSection` | `UIComponentGraphic` | `icon` | `SetSpriteComponent` with the sprite, if the sprite is set |
| `ActionSection` | `UIComponentButton` | `addAction = true` | `SetActionComponent`, if checked |

`AddLinked<T>` adds the component and explicitly sets `uiComponent` and `position = -1` (all parts of the type); component-specific fields are written through `SerializedObject`.

### Layer build

```
<active selected object>
└── <layer name>        RectTransform (sizeDelta = defaultSize), UIComponent, Set*Component
    └── <primitive instance>   prefab link kept, unchanged
```

1. Undo group.
2. The layer is created **inactive** — `SetTextComponent` (`[ExecuteInEditMode]`) must not enable before its `UIComponent` link is set.
3. Primitive instance via `PrefabUtility.InstantiatePrefab`.
4. Parts are collected by the private editor method `UIComponent.Init` via reflection (the `UIComponents` package is not modified).
5. `module.Apply`: sections that have parts of their type after collection.
6. The layer is activated, the Undo group collapsed, the created layer selected.

## Creating an interface (Create UserInterface)

`Vortex Primitives/Create UserInterface` — an interface window skeleton modelled on `Hub.prefab`, under the active selected object. This is not a module: an interface has no primitive and no sections, so the window and the build are its own (`UserInterfaceCreateWindow`, `UserInterfaceBuilder`).

### Window fields

| Field | Description |
|-------|-------------|
| Название (Name) | Name of the interface root and, if created, of the preset asset. Starts with a letter, valid as a file name |
| Подложка-крышка: Твинер (Cover: Tweener) | Cover `TweenPreset`. Required |
| Подложка-крышка: Цвет (Cover: Color) | Cover `Image` color, transparent white by default |
| Основной контейнер: Твинер (Container: Tweener) | Container `TweenPreset`. Required |
| Основной контейнер: Префаб содержимого (Container: Content prefab) | Prefab asset the container loads on open. May be left empty and filled in the loader later. Only with `ENABLE_ADDRESSABLES` |
| Создать отдельный ассет (Create a separate asset) | Create an interface preset in the database |
| Папка ассета (Asset folder) | Folder of the new preset (when checked). Required |

The tweeners and the asset folder are empty the first time and remembered afterwards: the last choice is stored per user in this project (`EditorUserSettings`, the `UserSettings/` folder, not in VCS). Color, name, prefab and the checkbox are not remembered. While data is missing, a hint under the fields says what exactly, and Create is disabled.

### Structure

```
<Name>              RectTransform stretched to the parent; UserInterface (preset, tweeners → [StartTweener])
├── [StartTweener]  Transform; TweenerHub: cover CanvasOpacityLogic, container CanvasOpacityLogic
├── Background      Image (color from the window, Maskable off, Raycast Target on) + CanvasGroup
└── Container       CanvasGroup + FocusGroup + DataStorageTransport (content prefab, default cache group)
```

Objects take the parent's Layer and are stretched to the root.

| Tween | Layer | Forward delay | Back delay | Raycast at start and in motion | Raycast at end |
|-------|-------|---------------|------------|--------------------------------|----------------|
| Cover | `Background` | 0 | 1 s | yes | yes |
| Container | `Container` | 0 | 0 | no | yes |

- The cover blocks input under the interface while visible; the container accepts input only once fully shown. On close the cover leaves one second after the container starts fading.
- A layer is created inactive if its tween preset switches the object off at the start point (`offOnStartPoint`) — the tweener switches it on; otherwise the layer stays active. The initial `CanvasGroup` alpha is the preset curve value at zero.
- Private fields of `TweenerHub`, `CanvasOpacityLogic`, `UserInterface` and `DataStorageTransport` are written through `SerializedObject`; a missing field throws `InvalidOperationException` naming it.

### Interface preset

When the checkbox is on:
1. `<Name>.asset` is created in the folder — a `UserInterfacePreset` with record name `<Name>`; its record GUID is set into `UserInterface.preset` right away.
2. If the Addressables database driver is active, the preset is marked for the database by the same code as **Mark as DatabasePreset** (`DatabasePresetAddressables.MarkAsDatabasePresets`): own entry, database label and group. After marking, the editor database index is reloaded.
3. Marking failed — a warning with the reason is logged; the interface and the asset stay, mark it manually.

Without the checkbox `UserInterface.preset` stays empty.

### Build

1. Undo group.
2. Root, `[StartTweener]`, `Background`, `Container`; tweener setup.
3. Preset (if requested) and `UserInterface`.
4. Layers activated per tween presets, root registered in Undo, root selected, group collapsed — undone in one step.
5. An error in steps 2–4 destroys the created root, deletes the preset asset and logs the exception.
6. Marking the preset for the database — after a successful build, outside the rollback.

## Add BackgroundLayer hotkey

`Alt+I` (`Tools/Vortex/UI/Add BackgroundLayer`) — adds a child `Background` layer with an `Image` to every selected object in the scene or an open prefab:
- color — `backgroundColor` from the settings (black by default); Maskable off, Raycast Target on;
- the layer is first in the hierarchy (drawn under the other children), `RectTransform` stretched to the parent;
- pressing again adds another layer; new layers are selected; undone in one step;
- assets in the Project window are not affected. A parent without a `RectTransform` has nothing to stretch to.

## Add Service Layer hotkey

`Ctrl+Alt+W` (`Tools/Vortex/UI/Add Service Layer`) — adds an empty child `[Service]` layer for service components to every selected object in the scene or an open prefab:
- the layer is first in the hierarchy, at the zero point, on a plain `Transform` — the `RectTransform` is removed even if the parent is a UI object;
- the layer has no components;
- calling again adds another layer; new layers are selected; undone in one step;
- assets in the Project window are not affected.

The `TweenerHub` (`Alt+T` / `Ctrl+Alt+T`) and `UIStateSwitcher` (`Alt+S` / `Ctrl+Alt+S`) hotkeys live here too — described in the `TweenerSystem` and `StateSwitcher` READMEs. Target selection, Undo grouping and layer creation for all commands are shared code in `EditorTools/HierarchyTools/HierarchyLayers.cs`.

## Extension

A new element kind is three classes in any editor assembly referencing `ru.vortex.unity.ui.uibuilder`:

```csharp
[Serializable]
public sealed class ImageModuleSettings : UIBuilderModuleSettings
{
    public ImageModuleSettings() : base("Image") { }
}

public sealed class ImageModule : UIBuilderModule<ImageModuleSettings>
{
    private const string MenuPath = "GameObject/Vortex Primitives/Create Image";

    public override string Title => "Image";

    public override IEnumerable<UIBuilderSection> CreateSections()
    {
        yield return new IconSection();
    }

    [MenuItem(MenuPath, true)]
    private static bool OpenValidate() => UIBuilderController.CanOpen();

    [MenuItem(MenuPath, false, 3)]
    private static void Open(MenuCommand command) => UIBuilderController.Open<ImageModule>(command);
}
```

A custom section is a `UIBuilderSection` subclass with `PartType`, `Title` and `Apply`; the module lists it in `CreateSections()`. For a non-standard build, override `UIBuilderModule.Apply`.

---

## Edge cases

| Situation | Behaviour |
|-----------|-----------|
| `folder` is empty | The menu item opens the `Vortex/UIBuilder` page, warning in the log |
| `folder` does not exist | Window: "folder not found", creation disabled; `defaultPrefab` — empty list |
| Folder has no prefabs | Window: "no prefabs in folder", creation disabled |
| `defaultPrefab` empty or outside the catalog | No primitive selected, Create disabled until one is picked |
| No active selected object | Menu item disabled |
| Several objects selected | Created only under the active one; repeated context-menu calls are skipped |
| Parent without `RectTransform` | Layer is created, warning in the log |
| Section shown, but parts belong to a nested `UIComponent` of the primitive | Section skipped, warning in the log |
| `UIComponent.Init` not found (renamed) | `MissingMethodException` logged, creation rolled back |
| A `Set*Component` field not found | `InvalidOperationException` naming the field, creation rolled back |
| Domain reload with the window open | The window closes |
| Module removed from code | Its settings are removed on the next sync, logged |
| Field added to settings after the file was saved | May load as the type default (e.g. `defaultSize = 0 × 0`) — set it manually |
| Create UserInterface: the folder already has an asset with this name | Create disabled, hint in the window |
| Create UserInterface: the remembered tween or folder was deleted | The field is empty, pick again |
| Create UserInterface: content prefab is empty | The loader is created with an empty reference — fill it in the inspector before running |
| Create UserInterface: content prefab is not addressable | The window does not check; content will not load when the interface opens |
| Create UserInterface: database labels not set or database group not found | The preset is created and assigned but not marked; warning in the log |
| Create UserInterface: database driver is Resources | The preset is not marked; placing it in `Resources/Database` is up to the developer |
| Create UserInterface: no `ENABLE_ADDRESSABLES` / `USING_VORTEX_CURSOR` | The loader / `FocusGroup` is not added, warning in the log; the prefab field is hidden in the window |
