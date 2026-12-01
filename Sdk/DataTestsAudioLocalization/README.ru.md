# DataTestsAudioLocalization

> ⚠️ **Экспериментальный пакет** — спутник [DataTestsSystem](../../Unity/DataTestsSystem/README.ru.md), не прошёл обкатку в продуктовой эксплуатации. Правила и категории могут измениться вместе с ним без обратной совместимости.

**Namespace:** `Vortex.Sdk.DataTestsAudioLocalization`
**Сборка:** `ru.vortex.sdk.datatests.audio.localization` (только Editor, defineConstraints: `USING_VORTEX_AUDIO_LOCALIZATION_V2`)

---

## Назначение

Проверка «Voice Presets» (`Tools/Vortex/Tests/Voice Presets`) для пакета [DataTestsSystem](../../Unity/DataTestsSystem/README.ru.md): у каждого пресета озвучки [AudioLocalizationSystemV2](../AudioLocalizationSystemV2/README.ru.md) (`AudioLocaleDataPreset`) есть клип на каждый язык озвучки, ссылки клипов целы, заданы ключ текста `textGuid` и аудиоканал `channel`. Находка — пара «пресет × язык», плюс по находке на ключ и на канал пресета.

Вне ответственности:
- Адрессабельность клипов — проверка «Addressables».
- Наличие ключа `textGuid` в локализации — проверка «Localization Keys» ([DataTestsLocalization](../../NaniExtensions/DataTestsLocalization/README.ru.md)); пустой ключ она не проверяет, его ловит эта проверка.
- Содержимое клипа (длительность, громкость, тот ли это голос).

---

## Зависимости

| Зависимость | Назначение |
|---|---|
| `ru.vortex.unity.datatests` | Каркас проверок, разбор YAML, `AssetGuidResolver` |
| `ru.vortex.sdk.localization.audio.v2` | Тип `AudioLocaleDataPreset` (по нему опознаются ассеты) |

---

## Категории

| Категория | Тяжесть | Условие |
|---|---|---|
| OK | норма | Клип назначен, файл есть; ключ или канал задан |
| Нет языка | ошибка | Язык есть у других пресетов, но не у этого (или список `voices` пустой) |
| Нет клипа | ошибка | Хэндл не задан (`rid: -2`), прямой хэндл с пустой ссылкой, адрессабл без GUID |
| Потерянный клип | ошибка | GUID клипа без файла |
| Язык пустой или повторяется | ошибка | Пустой `language` или повтор — словарь голосов не соберётся (`ToDictionary`) |
| Нет ключа локализации | ошибка | `textGuid` пустой — реплика недостижима |
| Нет аудиоканала | ошибка | `channel` пустой — реплика немая |

**Языки озвучки** нигде не заданы в настройках, поэтому берутся из данных: все языки, встреченные в пресетах проекта.

---

## Архитектура

```
DataTestsAudioLocalization/
└── VoicePresetsCheck.cs   ← IDataCheck: разбор YAML пресетов, сопоставление голосов и хэндлов
```

Пресет читается из YAML без загрузки клипов: `voices[k].language` и `voices[k].audio.rid` связываются с объектами `references.RefIds[i]` по `rid`. Клип хэндла — `data.asset` у `DirectAssetHandle` или `data.reference.m_AssetGUID` у `AddressableAssetHandle`. Пустое значение `textGuid` и `channel` Unity пишет без значения, поэтому отсутствие непустого значения в YAML считается пустым полем.

---

## Граничные случаи

| Ситуация | Поведение |
|---|---|
| `USING_VORTEX_AUDIO_LOCALIZATION_V2` не задан | Сборка не компилируется, проверки нет |
| Пресет в исключённой папке | Не проверяется и не влияет на список языков |
| Во всём проекте один язык озвучки | «Нет языка» не возникает |
