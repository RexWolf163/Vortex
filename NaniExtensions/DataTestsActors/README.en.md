# DataTestsActors

> ⚠️ **Experimental package** — a companion of [DataTestsSystem](../../Unity/DataTestsSystem/README.en.md), which has not been battle-tested in production. Rules and categories may change along with it without backwards compatibility.

**Namespace:** `Vortex.NaniExtensions.DataTestsActors`
**Assembly:** `ru.vortex.nani.datatests.actors` (Editor only, defineConstraints: `USING_NANINOVELL`)

---

## Purpose

Naninovel character and background resources check for the [DataTestsSystem](../../Unity/DataTestsSystem/README.en.md) package:

| Check | Menu `Tools/Vortex/Tests/…` | What it catches |
|---|---|---|
| Nani Actors | `Nani Actors` | Characters and backgrounds without a resource in the Naninovel registry, records pointing to deleted assets, script references to unconfigured actors and unregistered appearances |

Why: in the editor Naninovel finds an actor resource even without a record in the resources registry (`EditorResources`), in a build it does not. A character without a record works in the editor, while in a build the script fails during preload. The quest that started the script gets closed and the player ends up in an empty hub.

What is checked:
- **Configured actors.** Every character (`CharactersConfiguration`) and background (`BackgroundsConfiguration`) whose implementation needs a resource has a record in the resources registry, and the record points to an existing asset.
- **Script references.** Every character and background used by `@char`, `@back` and a line author is configured, and an appearance of an actor with a resource per appearance (sprite background, sprite character) is in the registry.

Out of scope:
- Resource type: whether the record holds a prefab with the right component or a texture.
- Appearances of single-resource actors (a Generic character appearance is an animator trigger, a Spine one is an animation): they are not described by resources.
- `@hide`, `@show` and similar commands: their id may be a printer, a choice handler or another actor.
- Printers, choice handlers and other actors besides characters and backgrounds.
- Fixing data: the check is read-only.

---

## Dependencies

| Dependency | Purpose |
|---|---|
| `ru.vortex.unity.datatests` | Check framework: `IDataCheck`, report models, menu, `ProjectFiles`, `AssetGuidResolver` |
| Naninovel (`Elringus.Naninovel.Runtime`, `.Editor`) | Actor and script configurations, `EditorResources`, `ActorResourcesAttribute`, script commands |

---

## Usage

Menu `Tools/Vortex/Tests/Nani Actors` or the `Project Settings → Vortex/Data Tests` page. The check has no settings; Data Tests excluded folders apply to scripts.

### Whether an actor needs a resource

By the `ActorResourcesAttribute` of the actor implementation — the same way the Naninovel resources editor decides:

| Implementation attribute | What is needed | Example |
|---|---|---|
| No attribute or a `null` type constraint | Nothing | `NarratorCharacter` |
| Single resource (`allowMultiple: false`) | A `{prefix}/{id}` record | `GenericCharacter`, `SpineCharacter` — a prefab |
| Multiple (`allowMultiple: true`) | At least one appearance record `{prefix}/{id}/{appearance}` | `SpriteBackground`, `SpriteCharacter` — appearance textures |

Records are looked up by full path across the whole registry, regardless of category: when building, Naninovel registers resources by path, and a record's category does not affect loading.

### Script references

Scripts are taken from the Naninovel registry (scripts category); a file missing from the project is skipped — [Nani Script Links](../NaniScriptLinks/README.en.md) catches it. Collected from commands:

| Source | id | Appearance |
|---|---|---|
| `@char Id.Appearance` / `id:` / `appearance:` | `Id` | `Appearance` |
| `@back "Appearance"` / `id:` / `appearance:` | `id:` or `MainBackground` | nameless parameter or `appearance:` |
| Line `Author: …` | author | — |

One finding per unique "kind — id — appearance" combination in a script, at its first line. Expression values (`{…}`) and id masks (`*`) are skipped. An appearance matching the name of an actor pose or a shared pose is not treated as a resource.

Naninovel loads an actor that is not in the configuration by the default metadata. If a resource exists for it there (or none is needed), the reference is OK, marked "default metadata".

---

## Categories

| Category | Severity | Condition |
|---|---|---|
| OK | ok | The resource exists and points to an asset; no resources are needed; the script reference resolves |
| No resource | error | A configured actor needs a resource but there is no `{prefix}/{id}` record; an actor with a resource per appearance has no appearances at all |
| Lost resource | warning | A registry record of a configured actor points to a non-existent asset. If no script refers to it, nothing breaks in the game: the record can be removed in Naninovel → Resources |
| Script: lost resource | error | A script refers to an appearance whose record points to a non-existent asset: the appearance will not load in the game |
| Not configured | error | A script refers to an actor that is not in the configuration, and the default metadata gives no resource |
| No appearance | error | An appearance of an actor with a resource per appearance is not in the registry (`@back "Name"` without a `MainBackground/Name` texture) |
| Unknown implementation | warning | The actor implementation type is not found — whether a resource is needed is unknown |

If a record or an actor differs only by letter case, the details include a hint with the variant found.

Finding location:
- configured actor — the configuration asset, owner "Персонаж «id»" / "Фон «id»", field — the id or the appearance name;
- script reference — the `.nani` file at the line, field — the command and the appearance (double click opens the script at the line).

---

## Architecture

```
DataTestsActors/
├── ActorsCheck.cs          ← Nani Actors: configured actors, script references, categories
└── ActorScriptUsages.cs    ← script references to characters and backgrounds from @char, @back and the line author
```

A script is read from the compiled Naninovel asset (`Script.ExtractCommands`), without a custom parser: id and appearance are taken from command parameters the same way the command computes them at execution.

---

## Contract

### Input
- Naninovel character, background and script configurations; the `EditorResources` registry.
- Script assets from the registry; excluded folders from `DataTestsSettings`.

### Output
- The Nani Actors check report. Files are not changed.

### Guarantees
- Every configured actor gives one finding (an actor with a resource per appearance — one finding per appearance, or a single "No resource").
- Every unique script reference gives one finding.

### Limitations
- Appearances given by an expression and actors by mask are not checked.
- Asset existence is checked by GUID; asset type is not.

---

## Edge cases

| Situation | Behaviour |
|---|---|
| `@back` without `id:` | Main background `MainBackground` |
| Appearance matches a pose name | Treated as a pose, the appearance resource is not checked |
| Actor not configured, the default metadata gives a resource | OK, marked "default metadata" |
| Record is in another registry category | Found: lookup by path |
| Script in an excluded folder | Not read |
| Script registry record without a file | Script skipped (Nani Script Links catches it) |
