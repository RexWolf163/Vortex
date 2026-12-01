# DataTestsAudioLocalization

> ⚠️ **Experimental package** — a companion of [DataTestsSystem](../../Unity/DataTestsSystem/README.en.md), which has not been battle-tested in production. Rules and categories may change along with it without backwards compatibility.

**Namespace:** `Vortex.Sdk.DataTestsAudioLocalization`
**Assembly:** `ru.vortex.sdk.datatests.audio.localization` (Editor only, defineConstraints: `USING_VORTEX_AUDIO_LOCALIZATION_V2`)

---

## Purpose

The "Voice Presets" check (`Tools/Vortex/Tests/Voice Presets`) for the [DataTestsSystem](../../Unity/DataTestsSystem/README.en.md) package: every [AudioLocalizationSystemV2](../AudioLocalizationSystemV2/README.en.md) voice preset (`AudioLocaleDataPreset`) has a clip for every voice language, clip references are intact, and the `textGuid` text key and the `channel` audio channel are set. A finding is a "preset × language" pair, plus one finding for the key and one for the channel of each preset.

Out of scope:
- Whether the `textGuid` key exists in the localization — the "Localization Keys" check ([DataTestsLocalization](../../NaniExtensions/DataTestsLocalization/README.en.md)); it does not check an empty key, this check catches that.
- Clip content (duration, volume, whether it is the right voice).

---

## Dependencies

| Dependency | Purpose |
|---|---|
| `ru.vortex.unity.datatests` | Checks framework, YAML parsing, `AssetGuidResolver` |
| `ru.vortex.sdk.localization.audio.v2` | `AudioLocaleDataPreset` type (assets are recognized by it) |

---

## Categories

| Category | Severity | Condition |
|---|---|---|
| OK | ok | The clip is assigned, the file exists; the key or the channel is set |
| No language | error | Other presets have the language, this one does not (or the `voices` list is empty) |
| No clip | error | The handle is not set (`rid: -2`), a direct handle with an empty reference, an addressable without a GUID |
| Missing clip | error | The clip GUID has no file |
| Language empty or repeated | error | Empty `language` or a repeat — the voices dictionary cannot be built (`ToDictionary`) |
| No localization key | error | `textGuid` is empty — the line is unreachable |
| No audio channel | error | `channel` is empty — the line is silent |

**Voice languages** are not set anywhere in the settings, so they come from data: all languages found in the project presets.

---

## Architecture

```
DataTestsAudioLocalization/
└── VoicePresetsCheck.cs   ← IDataCheck: preset YAML parsing, matching voices to handles
```

A preset is read from YAML without loading clips: `voices[k].language` and `voices[k].audio.rid` are linked to the `references.RefIds[i]` objects by `rid`. The handle clip is `data.asset` of `DirectAssetHandle` or `data.reference.m_AssetGUID` of `AddressableAssetHandle`. Unity writes an empty `textGuid` or `channel` without a value, so the absence of a non-empty value in YAML counts as an empty field.

---

## Edge cases

| Situation | Behavior |
|---|---|
| `USING_VORTEX_AUDIO_LOCALIZATION_V2` is not defined | The assembly is not compiled, there is no check |
| A preset in an excluded folder | Not checked and does not affect the language list |
| The whole project has one voice language | "No language" never occurs |
