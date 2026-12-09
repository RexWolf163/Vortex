# PlayTime

**Namespace:** `Vortex.Sdk.PlayTime`
**Сборка:** `ru.vortex.sdk.playtime`

## Активация

Своего тоггла в `SdkSettings` нет и дефайнов у сборки нет: пакет собирается всегда, как `Sdk.Core` (GameCore), от которого берёт время. Вывод в слоте сохранения требует пакет SaveLoad (`USING_VORTEX_SAVE_LOAD_WRAPPER`) — без него вьюшки нет, запись метаблока работает.

## Назначение

Время прохождения в метаданных сейва: на каждом запросе сохранения в сводку (`SaveSummary.Meta`) пишется метаблок `playTime`, а вьюшка показывает его в слоте списка сохранений — без загрузки самого сейва.

Возможности:
- Метаблок `playTime` — время прохождения в целых секундах, с кнопкой в `SaveSettings`
- Вьюшка слота сохранения `SaveSlotPlayTimeView` с локализованным шаблоном (часы, минуты, секунды)

Вне ответственности:
- Учёт времени — `GameController.PlayTime` (`Sdk.Core`, `GameControllerExtTime`): своего счётчика у пакета нет
- Хранение сейвов и сводок (Core `SaveSystem`), список сейвов и слоты (`Sdk.UIs.SaveLoad`)
- Общее время в приложении (`GameController.AppTime`) — в сводку не пишется

## Зависимости

### Core
- `Vortex.Core.SaveSystem.Bus` — `SaveController.AddMeta`, `OnSaveRequest`
- `Vortex.Core.SaveSystem.Abstraction` — `SaveSummary.GetMeta` (вьюшка слота)
- `Vortex.Core.System.Abstractions` — `IDataStorage` (вьюшка слота)
- `Vortex.Core.LocalizationSystem` — `Translate` (шаблон вьюшки слота)

### Unity
- `Vortex.Unity.SaveSystem.Presets` (сборка `ru.vortex.unity.settings`) — `[SaveMetaBlock]`
- `Vortex.Unity.UI.UIComponents` — `UIComponent.SetText` (вьюшка слота)
- `Vortex.Unity.EditorTools.Attributes` — `[ClassFilter]`, `[AutoLink]`
- `Vortex.Unity.LocalizationSystem` — `[LocalizationKey]`
- `Vortex.Unity.Extensions` — базовый тип `SaveSettings` (транзитивно)

### Sdk
- `Vortex.Sdk.Core.GameCore` — `GameController.PlayTime`
- `Vortex.Sdk.UIs.SaveLoad` — `SaveSlotData` (только вьюшка слота, под `USING_VORTEX_SAVE_LOAD_WRAPPER`)

### External
- Odin Inspector — `[BoxGroup]`

## Использование

### Метаблок в сводке сейва

На каждом запросе сохранения (`SaveController.OnSaveRequest`) `PlayTimeSaveMeta` пишет метаблок `SaveSettings.PlayTimeMetaKey` (`"playTime"`) — `GameController.PlayTime` в целых секундах строкой в инвариантной культуре. Значение — снимок момента запроса, даже если сохранение исполнится позже из очереди.

Время прохождения идёт только в состоянии `Play` (пауза, в т. ч. от расфокуса, его останавливает) и при загрузке принимает значение слота — подробности в README `Sdk.Core`. Вне игры (`Off`, `Loading`) `PlayTime` — ноль.

```csharp
var seconds = summary.GetMeta(SaveSettings.PlayTimeMetaKey);   // "4521"; null — блока нет (старый сейв, блок выключен)
```

Кнопка блока — в `SaveSettings` (`Tools → Vortex → Configs → Save Settings`, блок «Метаданные сейва»), объявлена в partial `SaveSettingsExt/SaveSettings.PlayTime.cs` (asmref в `ru.vortex.unity.settings`), **по умолчанию `Off`**: блок не пишется, пока кнопку не включат. Выключенный блок отбрасывает драйвер сейвов.

### Время в слоте сохранения

На префаб слота списка (`SaveView` пакета SaveLoad) или на панель выбранного сейва добавить `SaveSlotPlayTimeView`:
- `source` — хранилище с `SaveSlotData` (подставляется само, `[AutoLink]`) — то же, что у `SaveView`;
- `playTimeText` — `UIComponent` для текста;
- `playTimePattern` — ключ локализации шаблона (`[LocalizationKey]`, как `autoSavePattern` / `manualSavePattern` у `SaveView`). Подстановки: `{0}` — целые часы (могут быть больше 24), `{1}` — минуты 0..59, `{2}` — секунды 0..59. Пример текста ключа: `В игре: {0}ч {1}мин {2}сек`; ведущие нули — форматом подстановки, например `{0}:{1:00}:{2:00}`.

## Архитектура

```
PlayTime/
├── PlayTimeSaveMeta.cs               ← метаблок playTime на запросе сохранения
├── Views/
│   └── SaveSlotPlayTimeView.cs       ← время сейва в слоте (под USING_VORTEX_SAVE_LOAD_WRAPPER)
├── SaveSettingsExt/
│   ├── SaveSettings.PlayTime.cs      ← partial SaveSettings: ключ и кнопка метаблока playTime
│   └── ru.vortex.unity.settings.asmref
└── ru.vortex.sdk.playtime.asmdef
```

Своего состояния у пакета нет: время считает `GameController`, пакет только переносит его в сводку и показывает. Поэтому точка входа — статический класс без шины, интерфейса и модели данных. Пакет — расширение: GameCore и SaveLoad о нём не знают (GameCore не может ссылаться на SaveLoad — SaveLoad сам зависит от GameCore).

## Компоненты

| Класс | Тип | Назначение |
|-------|-----|-----------|
| `PlayTimeSaveMeta` | `static class` | Подписан на `SaveController.OnSaveRequest`: `AddMeta(PlayTimeMetaKey, целые секунды GameController.PlayTime)` |
| `SaveSlotPlayTimeView` | `MonoBehaviour` | Время сейва из `SaveSlotData` хранилища: на `OnEnable` и `OnUpdateLink` читает метаблок, разбирает секунды, выводит по локализованному шаблону (`playTimePattern.Translate()`) часами, минутами и секундами; `OnDisable` — пустой текст |
| `SaveSettings` (partial) | — | `PlayTimeMetaKey = "playTime"`, поле-кнопка `playTimeMeta` с `[SaveMetaBlock]`, по умолчанию `Off` |

## Контракт

### Вход
- `GameController.PlayTime` на момент запроса сохранения
- Событие `SaveController.OnSaveRequest`
- Кнопка метаблока `playTime` в `SaveSettings`
- Вьюшка слота: `SaveSlotData` из `IDataStorage`, метаблок `playTime` его сводки

### Выход
- Метаблок `playTime` в сводке каждого нового сейва
- Текст времени в слоте сохранения

### Гарантии
- Метаблок — значение на момент запроса сохранения, целые секунды (дробная часть отбрасывается)
- Часы в выводе не переходят в дни: 30 часов — это `{0}` = 30

### Ограничения
- Сейвы, записанные до пакета, блока не имеют: время в их слоте не выводится, хотя в теле сейва оно есть (`GameTimeData.PlaySeconds`) — тело для списка не загружается
- Метаблок читается из файла сейва: значение, отредактированное в файле, вьюшка покажет как есть (отрицательное — как 0). На игру это не влияет — после загрузки время берётся из тела сейва; защищать нечего, граница доводки — разбор целого и зажатие снизу

## Граничные случаи

| Ситуация | Поведение |
|----------|-----------|
| Сохранение вне игры (`Off`, `Loading`) | Пишется `0` |
| Кнопка метаблока выключена | Блок `playTime` в сводку не пишется (отбрасывает драйвер) |
| Слот: нет `SaveSlotData`, нет блока (старый сейв) или значение не целое | Пустой текст |
| Слот: отрицательное значение | Выводится как 0 |
| Слот: ключа шаблона нет в локализации | Выводится `##!ключ!##` (как у шаблонов имени `SaveView`) |
| Нет `USING_VORTEX_SAVE_LOAD_WRAPPER` | `SaveSlotPlayTimeView` не компилируется; запись метаблока работает |
