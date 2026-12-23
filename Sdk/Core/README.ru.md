# GameCore

**Namespace:** `Vortex.Sdk.Core.GameCore`
**Assembly:** `ru.vortex.sdk.game.core`

## Назначение

Центральная шина игровой сессии. Управляет состояниями игры (`Off`, `Play`, `Win`, `Fail`, `Paused`, `Loading`), хранит составную модель данных и предоставляет единый API для всех подсистем, работающих с игровым процессом.

Возможности:
- Управление жизненным циклом игры: запуск, пауза, выход
- Реализует `IReactiveData` — подписка через `OnUpdate` / `OnUpdateData`
- Составная модель `GameModel` — расширяемый контейнер через `IGameData`
- Реестр сервисов сессии (`IGameSessionService`) — ожидание готовности внешних движков перед `Play`
- Автоматическая пауза при потере фокуса приложением (отключается в настройках `GameSettings`)
- Сохранение и загрузка через `ISaveable` / `SaveController`
- Запрошенный сейв (`RequestSave`): любой код просит сохранить игру, сохраняется она, как только открыт замок `SaveLock`
- Сериализация / десериализация состояния (POCO-поля через `SerializeController`)
- Editor-режим: создание модели без запуска приложения

Вне ответственности:
- Конкретная игровая механика
- Визуальное представление
- Сохранение на диск (используется `SaveSystem` из Core)
- Имя, тип и число запрошенных сейвов — решает подписчик `OnRequestedSave` (в SDK — `AutoSaveWriter` пакета SaveLoad)

## Зависимости

### Core
- `Vortex.Core.System.Abstractions` — `Singleton<T>`
- `Vortex.Core.Extensions.ReactiveValues` — `IReactiveData`, `MultiLock` (`SaveLock`)
- `Vortex.Core.AppSystem.Bus` — `App`, `AppStates`
- `Vortex.Core.ComplexModelSystem` — `ComplexModel<T>`
- `Vortex.Core.SaveSystem` — `SaveController`, `ISaveable`
- `Vortex.Core.SettingsSystem` — `Settings` (`PauseOnUnfocus`); расширение `SettingsModel` — `Settings/Model` (asmref в `ru.vortex.settings`)

### Unity
- `Vortex.Unity.AppSystem.System.TimeSystem` — `TimeController.Accumulate`, `Timer` (`EnableGameDelayForChild`)
- `Vortex.Unity.UI.FocusRectSystem` — `FocusRectView` (`FocusRectPauseHandler`)
- `Vortex.Unity.SettingsSystem` — `SettingsPreset` для `GameSettings` (`Settings/Presets`, asmref в `ru.vortex.unity.settings`)
- `Vortex.Unity.SaveSystem` — partial `SaveSettings` с настройками автосейвов (`Settings/Presets`, тот же asmref)
- `Cysharp.Threading.Tasks` — `UniTask` (save/load)

## Использование

### Запуск и завершение игры

```csharp
GameController.NewGame();           // Off → Loading → (ждём IGameSessionService) → Play, вызов OnNewGame
GameController.SetPause(true);      // Play → Paused
GameController.SetPause(false);     // Paused → Play
GameController.WinGame();           // Play/Paused → Win  (терминальный исход; сессия и данные сохраняются)
GameController.FailGame();          // Play/Paused → Fail (терминальный исход; сессия и данные сохраняются)
GameController.ExitGame();          // → Off, разблокировка NewGame
```

`WinGame()`/`FailGame()` переводят игру в терминальный исход **только из активной сессии** (`Play`/`Paused`) — из `Off`/`Loading` вызов игнорируется. Сессию не закрывают: данные остаются (в т.ч. для статистики и показа результата), закрытие — отдельным `ExitGame()`. Переход поднимает `OnGameStateChanged`, на который штатно реагируют квесты/UI/каты/сейв.

`NewGame()` — синхронная обёртка над `NewGameAsync()`. Между вызовом и фактическим переходом в `Play` может пройти несколько кадров, если зарегистрированы сервисы сессии. Если нужно дождаться завершения — используется async-вариант:

```csharp
await GameController.NewGameAsync(cancellationToken);
```

### Регистрация данных пакета

```csharp
public class MyPackageData : GameModel.IGameData
{
    public int Score { get; set; }
}

// В контроллере пакета:
var data = GameController.Get<MyPackageData>();
```

### Подписка на изменения данных

```csharp
// Рекомендуемый способ (static event)
GameController.OnUpdate += OnDataUpdated;
GameController.OnUpdate -= OnDataUpdated;

// Вызов обновления с батчингом (несколько вызовов за кадр схлопываются в один)
GameController.CallUpdateEvent();
```

### Подписка на состояния

```csharp
GameController.OnGameStateChanged += () =>
{
    var state = GameController.GetState();
    // ...
};
```

### Сохранение и загрузка

`GameController` реализует `ISaveable` и автоматически регистрируется в `SaveController`.

```
Загрузка: Off → Loading → Init() → Deserialize(POCO) → (ждём IGameSessionService) → Play → OnLoadGame
```

- `Init()` создаёт структуру модели (все `IGameData`-реализации через `Activator.CreateInstance`)
- `Deserialize` загружает POCO-поля поверх существующих объектов (не пересоздаёт словарь)
- Не-POCO поля (события, ссылки) сохраняются от `Init()`
- `GameModel.BeforeDeserialization` создаёт backup `Index` на случай ошибки десериализации
- Перед переходом в `Play` ожидаются все зарегистрированные `IGameSessionService` (см. ниже)

### Запрошенный сейв

Системе, которой нужно сохранить игру (автосейв по событию, выданная покупка), не нужно знать, можно ли сохраняться прямо сейчас. Она просит, а контроллер сохраняет при первой возможности:

```csharp
GameController.RequestSave();

// Кто запрещает сохранение — держит замок
GameController.SaveLock.Lock(this);
GameController.SaveLock.Unlock(this);

// Кто пишет сейв — подписчик; событие приходит в конце кадра, превью можно снимать сразу
GameController.OnRequestedSave += WriteAutoSave;
```

Из вёрстки замок держит `SaveLockHandler`: пока компонент включён, запрошенный сейв ждёт. Вешается на то, посреди чего сохраняться нельзя, — например, на окно боя.

- Замок открыт — сейв идёт в конце текущего кадра. Закрыт — запрос ждёт, пока не уйдёт последний держатель.
- Запросы, пришедшие до начала записи, дают один сейв. На время записи любого сейва замок держит сам контроллер, поэтому запрос во время записи даст новый сейв сразу после неё: в нём будет всё, что изменилось по ходу.
- Один запрос — одна попытка: при сбое записи повтора нет. Об удачной записи сообщает `SaveController.OnSaved`.
- Выход из игры, `Win` / `Fail`, новая игра и загрузка снимают неисполненный запрос.
- Прямых сохранений (`SaveController.Save`, кнопка «Сохранить») замок не касается.

Чтобы дождаться сейва, в который попало своё изменение, следить нужно не за любым `OnSaved`, а за сохранением, начатым (`SaveController.OnSaveStart`) после изменения: сейв, который уже писался в этот момент, мог собрать данные раньше.

### Сервисы сессии

Любой пакет, чья готовность обязательна перед началом игровой сессии (загрузка движка, удалённый конфиг, ассет-провайдер и т. п.), реализует `IGameSessionService` и регистрируется в `GameController`. Тогда `GameController` дожидается `IsReady = true` перед каждым переходом в `Play` после `NewGame`/`OnLoad`.

```csharp
public sealed class MyEngineSessionService : IGameSessionService
{
    public bool IsReady => MyEngine.Initialized;
    public string Name => "MyEngine";

    [RuntimeInitializeOnLoadMethod]
    private static void Register()
        => GameController.RegisterSessionService(new MyEngineSessionService());
}
```

Опрос — раз в 100ms. **Тайм-аута нет** (fail-fast): сервис, который никогда не выставит `IsReady`, навсегда заблокирует переход в `Play` — это лучше тихого входа в `Play` с неготовым движком и скрытых багов в билде. В debug-логе видно, какой именно сервис ожидается: `[GameController] Awaiting session service: {Name}`.

Типовой случай — `ExampleGameSessionService`, который оборачивает движок/подсистему уровня приложения и регистрирует её как сервис сессии. Сам `Sdk/Core` не знает о конкретных движках: ожидание готовности живёт в адаптере, реализующем `IGameSessionService`.

### Учёт времени

Два независимых счётчика с разным временем жизни.

| Счётчик | Что считает | Где хранится |
|---|---|---|
| `PlayTime` | Время конкретного прохождения — строго пока состояние игры `Play` | В теле сейва (`GameTimeData.PlaySeconds`) |
| `AppTime` | Суммарное время в приложении за все запуски | Глобальное хранилище (`AppTimeData`), отпечаток кладётся в сейв |

```csharp
var played = GameController.PlayTime;        // TimeSpan, вне игры — Zero
var total  = GameController.AppTime;         // TimeSpan
var since  = GameController.SessionStarted;  // DateTime, default если прохождение не начато

// Отметка события на шкале прохождения
Analytics.Track("quest_done", GameController.PlayTime);
```

**Время прохождения** принадлежит слоту: при загрузке принимает значение сейва, при новой игре начинается с нуля. Растёт только в `Play` — пауза, загрузка и выход из игры счёт останавливают. Значение фиксируется в сейв вместе с незавершённым отрезком, поэтому сохранение прямо из игры не теряет накопленного.

**Время приложения** идёт непрерывно от `AppStates.Running` до завершения приложения. Потеря фокуса счёт **не останавливает** (но провоцирует запись — ОС может убить свёрнутое приложение). Значение фиксируется в глобальное хранилище (`GlobalSaveController.Commit<AppTimeData>()`) раз в минуту, при потере фокуса и при завершении; в двух последних случаях хранилище пишет сразу.

> Учёт событийный — работы в кадре нет, накопление идёт на переходах состояний. Живого тика для UI нет: потребитель опрашивает геттер сам.

Осознанные решения, зафиксированные чтобы не пересматривать:

- счётчик приложения — модуль глобального хранилища `AppTimeData`, а не прямая запись в `PlayerPrefs`: хранилище даёт атомарную запись, немедленную запись при потере фокуса и завершении и резервные копии без собственного кода;
- прежний ключ `PlayerPrefs` `Vortex.GameTime.AppSeconds` переносится однократно и удаляется, когда следующий запуск прочитал перенесённое значение из хранилища: удаление гарантированно идёт после успешной записи;
- счётчик приложения живёт в SDK.Game, а не в ядре, потому что это данные аналитики для потребителей SDK, а не инфраструктура системного времени (`AppModel` держит точку отсчёта).

## Архитектура

```
GameController (Singleton, IReactiveData, ISaveable, static API)
├── GameModel (ComplexModel<IGameData>)
│   ├── State: GameStates
│   └── Dictionary<Type, IGameData>   ← пакеты регистрируют свои данные
├── SessionServices (HashSet<IGameSessionService>)
│                                       ← реестр движков, готовности которых
│                                          ждёт GameController перед Play
├── OnNewGame                          ← событие новой игры
├── OnGameStateChanged                 ← событие смены состояния
├── OnLoadGame                         ← событие завершения загрузки
├── RequestSave() / SaveLock           ← запрошенный сейв и его замок (MultiLock)
├── OnRequestedSave                    ← пора записать запрошенный сейв
├── OnUpdate / OnUpdateData            ← реактивная подписка (IReactiveData)
├── CallUpdateEvent()                  ← батчинг через TimeController.Accumulate
└── Serialize / Deserialize            ← JSON сериализация (POCO-поля)
```

### Компоненты

| Класс | Тип | Назначение |
|-------|-----|-----------|
| `GameController` | `Singleton<T>`, `IReactiveData`, `ISaveable`, partial, static | Шина управления игрой |
| `GameModel` | `ComplexModel<IGameData>` | Составная модель данных |
| `GameTimeData` | `IGameData` | Тайминги в теле сейва: время прохождения, дата его начала, отпечаток времени приложения |
| `AppTimeData` | `IGlobalData` | Суммарное время в приложении — модуль глобального хранилища (ключ `Vortex.AppTime`) |
| `IGameSessionService` | `interface` | Контракт сервиса игровой сессии — `IsReady` + `Name` |
| `GameStates` | `enum` | Off, Play, Win, Fail, Paused, Loading |
| `GameStateHandler` | `MonoBehaviour` | `UIStateSwitcher` по состоянию игры |
| `GameStateCondition` | `UnityUserInterfaceCondition` | Условие показа UI по состоянию |
| `GameMenuHandler` | `MonoBehaviour` | Обработчик кнопок меню (NewGame, Pause, Exit) |
| `EnableGameDelayForChild` | `MonoBehaviour` | Аналог `EnableDelayForChild` на `Timer`: дети выключаются при создании и включаются через `delay` после включения объекта; на паузе игры (`Paused`) отсчёт заморожен, после снятия досчитывается остаток; выключение объекта выключает детей и снимает отсчёт; вне игры дети включаются сразу |
| `FocusRectPauseHandler` | `MonoBehaviour` | Заморозка `FocusRectView` на паузе игры: `Paused` — плавный переход View стоит (`FocusRectView.SetPause`), остальные состояния — идёт; выключение хэндлера отпускает View |
| `SaveLockHandler` | `MonoBehaviour` | Пока включён, держит замок запрошенного сейва (`GameController.SaveLock`). Ручное сохранение не запрещает |
| `GameSettings` | `SettingsPreset` | Настройки игровой сессии (см. «Настройки») |
| `SaveSettings` (partial) | — | Настройки автосейвов в общем ассете `SaveSettings` (см. «Настройки автосейвов») |

### Настройки — `GameSettings`

Пресет настроек `Resources/Settings/GameSettings.asset`: создаётся автоматически при загрузке редактора, значения копируются в `SettingsModel` (`Settings.Data()`). Найти — меню `Tools → Vortex → Configs → Game Settings`.

| Поле | По умолчанию | Назначение |
|------|--------------|-----------|
| `pauseOnUnfocus` | вкл | Потеря фокуса приложением (`AppStates.Unfocused`) ставит идущую игру на паузу (`SetPause(true)`). Выключено — игра продолжает идти; приложение в `Unfocused` переходит как прежде (глобальное хранилище пишется сразу). В редакторе потерю фокуса дополнительно глушит `ignorePauseInEditor` в `DebugSettings` |

### Настройки автосейвов

Группа «Автосейвы» в ассете `SaveSettings` (меню `Tools → Vortex → Configs → Save Settings`). Поля объявлены здесь (`Settings/Presets/SaveSettings.AutoSaves.cs`), исполняет их тот, кто пишет запрошенный сейв, — `AutoSaveWriter` пакета SaveLoad.

| Поле | `SettingsModel` | По умолчанию | Назначение |
|------|-----------------|--------------|-----------|
| `limitAutoSaves` | `LimitAutoSaves` | вкл | Ограничить число автосейвов. Выключено — не лимитировано, старые не удаляются |
| `autoSavesCount` | `AutoSavesCount` | `3` | Сколько хранить, не меньше 1. Видно при включённом ограничении |

### Partial-расширения

`GameController` — partial-класс. Другие пакеты расширяют его, не модифицируя основной файл:
- `QuestControllerExtEditor` подписывается на `OnEditorGetData`
- Проект может добавить свои partial-расширения

## Контракт

### Вход
- `App.OnStateChanged` — реакция на глобальные состояния приложения
- `GameModel.IGameData` — маркер для регистрации данных в составной модели
- `IGameSessionService` — контракт сервиса, готовности которого ждёт `GameController` перед `Play`

### Выход
- `GameController.GetState()` — текущее состояние
- `GameController.Get<T>()` — доступ к зарегистрированным данным
- `GameController.RegisterSessionService(service)` / `UnregisterSessionService(service)` — регистрация сервиса сессии
- `GameController.OnGameStateChanged` — событие смены состояния
- `GameController.OnNewGame` — событие новой игры
- `GameController.OnLoadGame` — событие завершения загрузки
- `GameController.OnUpdate` — static подписка на обновление данных (проксирует `OnUpdateData`)
- `GameController.CallUpdateEvent()` — вызов `OnUpdateData` с батчингом через `TimeController.Accumulate`
- `GameController.NewGameAsync(token)` — async-вариант `NewGame()` с ожиданием сервисов сессии
- `GameController.WinGame()` / `GameController.FailGame()` — завершить текущую игру победой/поражением (`Play`/`Paused` → `Win`/`Fail`); вне активной сессии игнорируется, сессию не закрывает
- `GameController.RequestSave()` — попросить сохранить игру при первой возможности
- `GameController.SaveLock` (`MultiLock`) — замок запрошенного сейва: `Lock(holder)` / `Unlock(holder)`
- `GameController.OnRequestedSave` — пора записать запрошенный сейв; поднимается в конце кадра
- `GameController.PlayTime` (`TimeSpan`) — время текущего прохождения с учётом незавершённого отрезка
- `GameController.AppTime` (`TimeSpan`) — суммарное время в приложении за все запуски
- `GameController.SessionStarted` (`DateTime`) — дата начала текущего прохождения

### Editor

`GameControllerExtEditor` — editor-API для инструментов: `EditorModules()` (модули модели: тип → экземпляр), `EditorResetModule(type)`, `EditorResetAll()`, `EditorCommit()`. Опирается на `ComplexModel.GetEditorIndex()` и `ComplexModel.EditorResetModule(type)`, рефлексию не использует.

### Гарантии
- `NewGame()` блокируется до вызова `ExitGame()` (lock-механизм)
- Перед переходом в `Play` (после `NewGame` и `OnLoad`) `GameController` ждёт готовности всех зарегистрированных `IGameSessionService` без тайм-аута (fail-fast)
- При `AppStates.Unfocused` — автоматическая пауза, если включена `GameSettings.pauseOnUnfocus`
- При `AppStates.Stopping` — очистка ресурсов
- Смена состояния на то же самое — игнорируется (нет лишних событий)

### Ограничения
- Один экземпляр `GameController` на приложение
- `ExitGame()` обязателен перед повторным `NewGame()`
- `_data` создаётся лениво — fail-fast при вызове `GetState()` до инициализации

## Окно Game Data

`Tools/Vortex/SaveData/Game Index` (`GameCore/Editor/GameDataIndexWindow.cs`). Режим зависит от Play Mode. Рядом, в том же подменю, — окно глобального хранилища `Global Index`.

**Вне Play Mode — индекс модулей проекта.** Все реализации `GameModel.IGameData` (`TypeCache`): тип, сборка, значения по умолчанию (только чтение). Отмечаются проблемы, из-за которых модель пропустит модуль:

- нет публичного конструктора без параметров — модуль не будет создан;
- открытый generic-тип — модель его не создаст;
- ошибка создания экземпляра — с текстом исключения.

«Обновить» пересобирает индекс; после перекомпиляции он пересобирается сам.

**В Play Mode — содержимое модели с правкой на лету.** Модули по типу (`GameController.EditorModules()`):

- изменённое значение сразу записывается в модуль, следом идёт `CallUpdateEvent` — подписчики (view, условия квестов) реагируют штатно;
- «Сбросить» у модуля пересоздаёт его со значениями по умолчанию, «Сбросить всё» (с подтверждением) пересобирает модель целиком, как при новой игре;
- в заголовке — текущее `GameStates`; вне сессии (`Off`) выводится подсказка, что новая игра пересоберёт модель.

**Чем отличается от окна `Global Index`.** У модели игры нет ключей — модули адресуются типом, поэтому дублей быть не может и колонки ключа нет. Нет и кнопки «Настройки»: своего ассета настроек у модели нет. Главное же отличие — модель живёт только в сессии и попадает на диск вместе с сейвом: правки из окна сами по себе ничего не записывают. Вне Play Mode обращение к модели создаёт временный экземпляр, поэтому там показаны значения по умолчанию.

**Какие свойства видны.** Ровно те, что сохраняет сериализатор: getter и setter, публичный getter или `[IsPOCO]`, без `[NotPOCO]`. Список свойств и поля значений даёт общий `EditorTools/DataTools/PocoInspector.cs` — тот же, что у окна `Global Index`. Простые типы (`bool`, `int`, `long`, `float`, `double`, `string`, `enum`) редактируются, остальное показывается строкой сериализатора только для чтения.

Поле, помеченное `[NotPOCO]`, в окне не появится. Если модуль нужно читать по имени, а не по идентификатору, заводится отдельное POCO-свойство — так сделано у квестов (`QuestModel.QuestName`).

## Граничные случаи

| Ситуация | Поведение |
|----------|-----------|
| `NewGame()` без предшествующего `ExitGame()` | Вызов игнорируется (lock) |
| `SetPause(true)` при `State != Play` | Игнорируется |
| `SetPause(false)` при `State != Paused` | Игнорируется |
| `GetState()` до первой инициализации | NRE — fail-fast by design |
| `Get<T>()` для незарегистрированного типа | Возврат `null` из `ComplexModel` |
| Потеря фокуса (`Unfocused`) | Автоматический `SetPause(true)`, если включена `GameSettings.pauseOnUnfocus` |
| Потеря фокуса при выключенной `pauseOnUnfocus` | Игра остаётся в `Play`, счёт `PlayTime` идёт |
| Потеря фокуса во время игры | Игра уходит в `Paused`, счёт `PlayTime` останавливается. Возобновление — только явным `SetPause(false)`: игрок снимает паузу осознанно, автовозобновления нет by design |
| Потеря фокуса и время приложения | `AppTime` продолжает идти; попутно значение фиксируется в глобальное хранилище, запись сразу |
| Сохранение прямо из `Play` | В сейв попадает время с учётом незавершённого отрезка |
| `RequestSave()` вне `Play` / `Paused` | Ошибка в лог, запрос отклонён |
| Запрошенный сейв, а на `OnRequestedSave` нет подписчика | Ошибка в лог, запрос снят |
| Замок закрыли в том же кадре, до записи | Запрос ждёт открытия |
| Держатель замка так и не отпустил его | Запрошенный сейв не пишется до конца сессии; ручное сохранение работает |
| Загрузка сейва старого формата (без `GameTimeData`) | Нули; `SessionStartedAt` проставляется датой этой загрузки |
| Перевод системных часов назад | Отрицательная дельта отбрасывается — счётчики не уменьшаются |
| Отрицательное значение в `AppTimeData` или мусор в старом ключе `PlayerPrefs` при переносе | Трактуется как `0` (fail-soft: аналитический счётчик не роняет приложение) |
| Глобальное хранилище не загружено (нет драйвера) | `AppTime` каждый запуск считается с нуля; фиксации отклоняются с ошибкой в лог |
| `PlayTime` вне игры (`Off`, `Loading`, edit-mode) | `TimeSpan.Zero` |
| `Stopping` | `Dispose()` контроллера |
| Editor-режим (не Play Mode) | `GetData()` создаёт временную модель, вызывает `OnEditorGetData` |
| `IGameSessionService.IsReady` навсегда `false` | Loader зависает в `Loading` до отмены token (fail-fast) |
| Сервис не зарегистрирован, реестр пуст | `WaitForSessionServices` мгновенно возвращает |
| Cancellation в процессе ожидания сервисов | Пробрасывается `OperationCanceledException`, `Play` не наступит |
