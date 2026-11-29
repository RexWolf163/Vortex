# DataTestsLocalization

> ⚠️ **Experimental package** — a companion of [DataTestsSystem](../../Unity/DataTestsSystem/README.en.md), which has not been battle-tested in production. Rules, categories and settings may change along with it without backwards compatibility.

**Namespace:** `Vortex.NaniExtensions.DataTestsLocalization`
**Assembly:** `ru.vortex.nani.datatests.localization` (Editor only, defineConstraints: `USING_NANINOVELL`)

---

## Purpose

Localization checks for the [DataTestsSystem](../../Unity/DataTestsSystem/README.en.md) package:

| Check | Menu `Tools/Vortex/Tests/…` | What it catches |
|---|---|---|
| Localization | `Localization` | Naninovel localization documents and the Vortex asset: keys, translation against the source, structure |
| Localization Keys | `Localization Keys` | `[LocalizationKey]` keys in prefabs, scenes and assets that `LocalizationPreset` does not have |
| Locale Fonts | `Locale Fonts` | Translation characters missing in the UI TMP fonts and their fallbacks |

What **Localization** checks for every locale:
- **Keys.** For script lines the key is the phrase itself (its id is a hash of the text), for Managed Text documents (`Gallery.txt` etc.) — the key in the source file. A key missing in the translation — "No translation"; a key or a document without a source in the translation — "without source".
- **Translation against the source:** markup, encoding and control characters, Cyrillic, verbatim match.
- **Structure:** locale folders, document headers, duplicate keys.
- **Vortex asset** (`LocalizationPreset`) matches what the "(Nani) Load data" command would build.

Out of scope:
- Translation quality and meaning (terms, tone, "Seals → seals the animal").
- Fixing data: the checks only read.
- Voice-over — the [Voice Presets](../../Sdk/DataTestsAudioLocalization/README.en.md) check.

---

## Dependencies

| Dependency | Purpose |
|---|---|
| `ru.vortex.unity.datatests` | Checks framework: `IDataCheck`, report models, menu, YAML parsing |
| Naninovel (`Elringus.Naninovel.Runtime`, `.Editor`) | Configuration, scripts registry, `ManagedTextUtils`, `ManagedTextLocalizer`, `ScriptLocalizer`, `CryptoUtils` |
| `ru.vortex.nani.localization` | `LocalizationPreset` type (fields are read via `SerializedObject`) |
| `ru.vortex.unity.localization` | `LocalizationKeyAttribute` — key field markup |
| `Unity.TextMeshPro` + TextCore `FontEngine` | Fonts, fallbacks, source font file glyphs |
| Odin Inspector (`Sirenix`) | Settings page |

---

## Usage

### Paths

All paths come from the Naninovel configuration:
- `LocalizationConfiguration`: localization root `Resources/Naninovel/<Loader.PathPrefix>`, source locale `SourceLocale`, languages `Languages`, record separator and annotation prefix;
- `ManagedTextConfiguration`: source documents `Resources/Naninovel/<Loader.PathPrefix>`, which documents are multiline;
- the Naninovel resources registry — `.nani` scripts.

A locale Managed Text document is `<root>/<locale>/<Text>/<document>.txt`, a script one — `<root>/<locale>/<Text>/Scripts/<script path>.txt`.

### "Verbatim match" exclusions

`Project Settings → Vortex/Data Tests/Localization` (`ProjectSettings/DataTestsLocalization.asset`, shared by the team):

| List | Effect |
|---|---|
| Languages (tags) | In this language a translation equal to the source is acceptable for all keys |
| Keys | For this key a match is acceptable in all languages |

The lists are empty by default. For excluded ones a match gives neither "Matches source" nor "Cyrillic". A translation that differs from the source is not affected by exclusions.

---

## Localization: categories

| Category | Severity | Condition |
|---|---|---|
| OK | ok | The record exists and passed all rules |
| Stale document | error | The `; source` line above the translation exists and differs from the current text — regenerate the documents with the Naninovel Localization window. A missing line is not a violation |
| id ≠ text hash | error | For a volatile id (`~…`) the hash of the text from the `; source` line does not equal the id |
| No translation | error | The key is missing in the document, the value is empty or the whole document is missing |
| Document without source | warning | A locale document without a source document or a registry script |
| Key without source | warning | A key in a locale document that the source does not have |
| Vortex asset stale | error | Keys, per-language texts or the language list of the asset differ from those built from files — run "(Nani) Load data" |
| Markup | error | See the rules below; also a broken escape in the source text |
| Encoding | error | U+FFFD character; `?` between Latin, Cyrillic or Greek letters; control characters in a file line (NUL and other C0 except tab; DEL; BOM inside the text) |
| Cyrillic | error | Cyrillic in a language without Cyrillic; letters the language does not have (`uk`: `ы э ё ъ`, `bg`: `ы э ё`) |
| Matches source | warning | The translation equals the source verbatim, and the source has letters of its alphabet |
| Structure | error | A locale folder not from the configuration languages or the `Locales` document; a source locale folder; the `<src> to <dst>` header does not match the folder |
| Duplicate key | error | A key repeats in one file |
| Unparsed | warning | The document failed the Naninovel parser; a registry entry without an asset; the script reference could not be built |

### Markup rules

What breaks display is caught, not a formatting difference:

| What | Rule |
|---|---|
| Tags | The set of names in the translation equals the source; a tag paired in the source is paired in the translation (`<b>` instead of `</b>` is an error). A different number of pairs is not an error |
| `{…}` | Match verbatim, as a multiset |
| `\n`, `\t` | The count matches |
| `\letter` | The translation has no `\letter` the source does not have; the source has no `\letter` except `\n`, `\t` |
| Brackets | The number of pairs matches; `[…]`, `［…］`, `【…】` are equivalent |
| Markdown | Paired `**text**`, `__text__` the source does not have (censoring like `f***` is not counted) |

---

## Localization Keys

The value of every `[LocalizationKey]` field in `.prefab`, `.unity`, `.asset` must be among the `LocalizationPreset` keys — case-insensitive, like the localization index. Otherwise the game shows `##!key!##`.

| Category | Severity | Condition |
|---|---|---|
| OK | ok | The key exists |
| Key not found | error | `LocalizationPreset` has no such key |

- Key field paths are built by reflection over the owner type (`LocalizationKeyFields`): public and `[SerializeField]` fields, nested `[Serializable]` classes and structs, string arrays and lists (`groups[].keys[]`). The type comes from `m_EditorClassIdentifier` or the script.
- Read are direct component or asset fields, `[SerializeReference]` objects (type from `references.RefIds[i].type`) and prefab instance overrides (the target type comes from the source prefab).
- A key next to `useLocalization: 0` is not checked — the text is shown as is; for overrides the flag override is looked up first, then the value in the source prefab. An empty key is not checked.
- Out of model: keys without the attribute (`UIComponent.SetText` with `useLocalization`), keys built in code (prefix + id, `string.Format`), overrides inside `[SerializeReference]` (`managedReferences[…]`).

---

## Locale Fonts

A finding is a "TMP font × locale" pair. Fonts are those referenced by TMP components of prefabs and scenes (`m_fontAsset`). There is no per-language font switching, so any text of any locale may end up in any UI font; knowingly unsuitable pairs (the debug console etc.) are closed with confirmed deviations.

| Category | Severity | Condition |
|---|---|---|
| OK | ok | All locale characters are present |
| Missing characters | error | Translation characters missing both in the font and its fallbacks (own `fallbackFontAssetTable`, then the global ones from TMP Settings). Details list the characters with codes, sample records and where the font is used |

- A glyph is counted as in a build: a static font — baked characters only; a dynamic one — baked (if the atlas is not cleared on build, `m_ClearDynamicDataOnBuild`) or a glyph in the source font file (`sourceFontFile`, via `FontEngine`). A dynamic font without a source file gives only what stays in the atlas.
- Texts: values of all documents in the locale folder; the source locale — Managed Text source documents and script lines.
- Whitespace, control and format characters (`ZWSP` etc.) are not checked.
- Each source font file is loaded into `FontEngine` once per run.

---

## Architecture

```
DataTestsLocalization/
├── LocalizationCheck.cs               ← Localization: collection, references, document comparison
├── LocalizationCategories.cs          ← Localization categories
├── NaniLocalizationPaths.cs           ← paths and parameters from the Naninovel configuration
├── LocalizationDocument.cs            ← document: Naninovel parsing, key lines, duplicates, header, control characters
├── TranslationRules.cs                ← translation and source rules
├── VortexAssetPass.cs                 ← "(Nani) Load data" replay and asset comparison
├── LocalizationFindings.cs            ← findings accumulator
├── LocalizationKeysCheck.cs           ← Localization Keys
├── LocalizationKeyFields.cs           ← [LocalizationKey] field paths per type, type resolution
├── LocaleFontsCheck.cs                ← Locale Fonts
├── LocalizationCheckSettings.cs       ← ScriptableSingleton: "verbatim match" exclusions
└── LocalizationCheckSettingsProvider.cs ← Project Settings → Vortex/Data Tests/Localization
```

The reference document is built by the same code that generates documents in Naninovel: `ManagedTextLocalizer` for Managed Text, `ScriptLocalizer` for scripts (from the compiled `.nani` asset). Every locale document is compared with the reference.

The Vortex asset pass replays `LocalizationPreset.LoadData` with its rules: a comment is a line starting with `;`, the key goes up to the first `:`, `\n` and `\t` in a value are real characters (as in `LanguageData`), an empty locale value keeps the base file text, TextAssets named like the base files are taken from a language folder. The asset is read via `SerializedObject`.

---

## Contract

### Input
- Naninovel configuration, scripts registry, Managed Text source documents, locale documents.
- `LocalizationPreset` assets; prefabs, scenes and assets (YAML); TMP fonts and their source files.
- `ProjectSettings/DataTestsLocalization.asset`; excluded folders from `DataTestsSettings`.

### Output
- Check reports. Files are not changed.

### Guarantees
- Every record of every locale without violations gives one "OK" finding; every violation is a separate finding of its category.
- The record line is known for locale document keys and YAML values — double click opens the file at it.

### Limitations
- Exactly one `Resources/Naninovel/<prefix>` root of each kind; otherwise the check fails listing what was found.
- Languages with a "foreign" letters table — only `uk` and `bg`.
- A truncated translation without U+FFFD (cut at a character boundary) is not detected.
- Locale Fonts does not know which text is shown in which font: it checks all pairs.

---

## Edge cases

| Situation | Behavior |
|---|---|
| A phrase in `.nani` was changed | New id — "No translation", old one — "Key without source" in all locales |
| A record was added to a document by hand, without `; source` | Not a violation |
| A locale document in an excluded folder | Skipped ("skipped" counter) |
| No locale document for a source | "No translation" for every key, details "no translation document" |
| `LocalizationPreset` has no languages file or path | "Structure" on the asset |
| `LocalizationPreset` not found | Localization Keys fails with a message |
| The override target is a nested prefab (`stripped`) | The key is not checked (the target type is unknown) |
| A font refers to itself through fallbacks | The cycle is cut, the character is searched further |
