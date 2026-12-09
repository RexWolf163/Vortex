# QuestProgress

**Namespace:** `Vortex.Sdk.QuestProgress`
**Сборка:** `ru.vortex.sdk.questprogress`

## Активация

Своего тоггла в `SdkSettings` нет: пакет собирается вместе с пакетом квестов (asmdef содержит `defineConstraints: ["USING_VORTEX_QUESTS"]`, тоггл `questsSdk`). Вывод в слоте сохранения дополнительно требует пакет SaveLoad (`USING_VORTEX_SAVE_LOAD_WRAPPER`) — без него вьюшки нет, остальное работает.

## Назначение

Прогресс прохождения по квестам: процент веса успешно завершённых квестов от суммарного веса квестов из списка настроек. Значение реактивное, пересчитывается само, пишется метаблоком в сводку сейва и выводится в слоте списка сохранений.

Возможности:
- Список учитываемых квестов с весами — ассет `QuestProgressSettings`
- Прогресс 0..100 — `QuestProgressController.Progress` (`IntData`, менять может только контроллер)
- Пересчёт на новой игре, загрузке и обновлении квестов
- Метаблок `progress` в сводке сейва (`SaveSummary.Meta`) с кнопкой в `SaveSettings`
- Ассет настроек создаётся сам при первом запросе в редакторе — только при включённой кнопке метаблока
- Вьюшка слота сохранения `SaveSlotProgressView`

Вне ответственности:
- Состояния квестов и их запуск (`Sdk.Quests`)
- Хранение сейвов и сводок (Core `SaveSystem`), список сейвов и слоты (`Sdk.UIs.SaveLoad`)
- Вывод текущего прогресса в игровом UI — потребитель читает `Progress` сам

## Зависимости

### Core
- `Vortex.Core.SaveSystem.Bus` — `SaveController.AddMeta`, `OnSaveRequest`
- `Vortex.Core.SaveSystem.Abstraction` — `SaveSummary.GetMeta` (вьюшка слота)
- `Vortex.Core.Extensions.ReactiveValues` — `IntData`
- `Vortex.Core.System.Abstractions` — `IDataStorage` (вьюшка слота)
- `Vortex.Core.LocalizationSystem` — `Translate` (шаблон вьюшки слота)

### Unity
- `Vortex.Unity.SaveSystem.Presets` (сборка `ru.vortex.unity.settings`) — `SaveSettings.IsMetaEnabled`, `[SaveMetaBlock]`
- `Vortex.Unity.DatabaseSystem` — `[DbRecord]`
- `Vortex.Unity.UI.UIComponents` — `UIComponent.SetText` (вьюшка слота)
- `Vortex.Unity.EditorTools.Attributes` — `[ClassFilter]`, `[AutoLink]`
- `Vortex.Unity.LocalizationSystem` — `[LocalizationKey]`
- `Vortex.Unity.Extensions` — базовый тип `SaveSettings` (транзитивно)

### Sdk
- `Vortex.Sdk.Core.GameCore` — `GameController` (`OnNewGame`, `OnLoadGame`, `Get<QuestModels>`)
- `Vortex.Sdk.Quests` — `QuestController.OnUpdateData`, `QuestModels`, `QuestModel`, `QuestState`
- `Vortex.Sdk.UIs.SaveLoad` — `SaveSlotData` (только вьюшка слота, под `USING_VORTEX_SAVE_LOAD_WRAPPER`)

### External
- Odin Inspector — `[HideLabel]`, `[HorizontalGroup]`, `[BoxGroup]`

## Использование

### Настройки

Ассет — `Resources/QuestProgressSettings.asset` (`QuestProgressSettings`). Пункта меню создания нет: при первом запросе настроек в редакторе контроллер создаёт ассет сам в `Assets/Resources`, если кнопка метаблока прогресса в `SaveSettings` включена (`Tools → Vortex → Configs → Save Settings`, блок «Метаданные сейва»). Запрос происходит при первом пересчёте — на новой игре или загрузке в Play Mode.

В ассете — список «квест + вес»: квест выбирается из базы (`[DbRecord(typeof(QuestModel))]`), вес — целое ≥ 0, по умолчанию 10.

```
процент = сумма весов успешно завершённых × 100 / сумма весов всех квестов списка   (целочисленно, с округлением вниз)
```

Успешно завершённый — в состоянии `Reward` (награда ждёт выдачи) или `Completed`. `Failed` не засчитывается. Округление вниз даёт 100 только когда завершены все квесты списка.

### Прогресс в коде

```csharp
var progress = QuestProgressController.Progress.Value;   // 0..100
QuestProgressController.Progress.OnUpdate += OnProgress; // реактивно
QuestProgressController.Refresh();                       // пересчитать вручную (обычно не нужно)
```

`Progress` закрыт на владельца (owner-lock): его можно отдавать в общий `DataStorage`, изменить его снаружи нельзя.

### Метаблок в сводке сейва

На каждом запросе сохранения (`SaveController.OnSaveRequest`) контроллер пишет метаблок `SaveSettings.ProgressMetaKey` (`"progress"`) — текущий прогресс целым числом строкой в инвариантной культуре. Значение — снимок момента запроса, даже если сохранение исполнится позже из очереди.

```csharp
var progress = summary.GetMeta(SaveSettings.ProgressMetaKey);   // "75"; null — блока нет (старый сейв, блок выключен)
```

Кнопка блока объявлена в partial `SaveSettingsExt/SaveSettings.QuestProgress.cs` (asmref в `ru.vortex.unity.settings`, под `#if USING_VORTEX_QUESTS`), **по умолчанию `Off`**: блок не пишется, а ассет настроек не создаётся, пока кнопку не включат в `Save Settings`. Выключенный блок отбрасывает драйвер сейвов; выключенная кнопка также запрещает создание ассета настроек.

### Прогресс в слоте сохранения

На префаб слота списка (`SaveView` пакета SaveLoad) или на панель выбранного сейва добавить `SaveSlotProgressView`:
- `source` — хранилище с `SaveSlotData` (подставляется само, `[AutoLink]`) — то же, что у `SaveView`;
- `progressText` — `UIComponent` для текста;
- `progressPattern` — ключ локализации шаблона вывода (`[LocalizationKey]`, как `autoSavePattern` / `manualSavePattern` у `SaveView`), `{0}` — прогресс; например, ключ с текстом `{0}%`. Текст шаблона — в источнике локализации проекта.

## Архитектура

```
QuestProgress/
├── QuestProgressController.cs        ← расчёт, подписки, метаблок, загрузка и создание ассета настроек
├── QuestProgressSettings.cs          ← ассет: список «квест + вес»
├── Views/
│   └── SaveSlotProgressView.cs       ← прогресс сейва в слоте (под USING_VORTEX_SAVE_LOAD_WRAPPER)
├── SaveSettingsExt/
│   ├── SaveSettings.QuestProgress.cs ← partial SaveSettings: ключ и кнопка метаблока progress
│   └── ru.vortex.unity.settings.asmref
└── ru.vortex.sdk.questprogress.asmdef
```

Пакет — одно производное значение, поэтому точка входа — статический контроллер: без отдельной шины, без интерфейса и без агрегатора данных (`XData`). Подмена реализации не подразумевается. Пакет — расширение: SaveLoad и Quests о нём не знают.

## Компоненты

| Класс | Тип | Назначение |
|-------|-----|-----------|
| `QuestProgressController` | `static class` | `Progress` (`IntData` 0..100, owner-lock), `Refresh()`, `ResourcePath`. Подписан на `GameController.OnNewGame` / `OnLoadGame` и `QuestController.OnUpdateData` (пересчёт), `SaveController.OnSaveRequest` (метаблок). Настройки загружает при первом запросе; в редакторе (`#if UNITY_EDITOR`) создаёт недостающий ассет |
| `QuestProgressSettings` | `ScriptableObject` | `Quests` — массив `Entry` (`Quest` — GUID, `Weight` — int ≥ 0) |
| `SaveSlotProgressView` | `MonoBehaviour` | Прогресс сейва из `SaveSlotData` хранилища: на `OnEnable` и `OnUpdateLink` читает метаблок, зажимает в 0..100, выводит по локализованному шаблону (`progressPattern.Translate()`); `OnDisable` — пустой текст |
| `SaveSettings` (partial) | — | `ProgressMetaKey = "progress"`, поле-кнопка `progressMeta` с `[SaveMetaBlock]`, по умолчанию `Off` |

## Контракт

### Вход
- Ассет `QuestProgressSettings` в `Resources` (`ResourcePath`)
- Состояния квестов текущей игры — индекс `GameController.Get<QuestModels>().Index` по GUID
- События: `GameController.OnNewGame`, `OnLoadGame`, `QuestController.OnUpdateData`, `SaveController.OnSaveRequest`
- Кнопка метаблока `progress` в `SaveSettings`
- Вьюшка слота: `SaveSlotData` из `IDataStorage`, метаблок `progress` его сводки

### Выход
- `QuestProgressController.Progress` — прогресс 0..100
- Метаблок `progress` в сводке каждого нового сейва
- Текст прогресса в слоте сохранения
- В редакторе — созданный ассет `Assets/Resources/QuestProgressSettings.asset`

### Гарантии
- Пересчёт на новой игре, загрузке и каждом `QuestController.OnUpdateData` (в том числе на завершении квеста)
- 100 — только когда завершены все квесты списка с ненулевым весом
- `Progress` меняет только контроллер
- Метаблок — значение на момент запроса сохранения
- Ассет настроек создаётся только в редакторе и только при включённой кнопке метаблока
- Ошибка в лог об отсутствии ассета — только в билде и только при включённой кнопке, один раз за запуск

### Ограничения
- Значение не сохраняется в тело сейва: оно выводится из состояний квестов
- Ответ «есть ли ассет» запоминается до следующего запуска игры: кнопка, включённая посреди Play Mode, создаст ассет при следующем запуске
- Метаблок читается из файла сейва: значение, отредактированное в файле, вьюшка покажет как есть (в пределах 0..100). На игру это не влияет — прогресс текущей игры считается заново по квестам; защищать нечего, граница доводки — разбор целого и зажатие в диапазон

## Граничные случаи

| Ситуация | Поведение |
|----------|-----------|
| Ассета нет, кнопка метаблока выключена | Молча, прогресс 0 |
| Ассета нет, кнопка включена, редактор | Ассет создаётся при первом запросе (лог «Создан ассет настроек прогресса»), прогресс по пустому списку — 0 |
| Ассета нет, кнопка включена, билд | `LogError`, прогресс 0 |
| Пустой список или сумма весов 0 | Прогресс 0 |
| Игра не начата (индекса квестов нет) | Прогресс 0 |
| Квест из списка не найден в индексе текущей игры (удалён из базы) или запись без квеста | Вес входит в сумму, завершённым не считается — 100 недостижимо, пока список не поправлен |
| Квест в `Failed` | Не засчитывается |
| Кнопка метаблока выключена | Блок `progress` в сводку не пишется (отбрасывает драйвер) |
| Слот: нет `SaveSlotData`, нет блока (старый сейв) или значение не целое | Пустой текст |
| Слот: значение вне 0..100 | Зажимается в диапазон |
| Слот: ключа шаблона нет в локализации | Выводится `##!ключ!##` (как у шаблонов имени `SaveView`) |
| Нет `USING_VORTEX_SAVE_LOAD_WRAPPER` | `SaveSlotProgressView` не компилируется; расчёт и метаблок работают |
| Нет `USING_VORTEX_QUESTS` | Пакет и кнопка метаблока не компилируются |
