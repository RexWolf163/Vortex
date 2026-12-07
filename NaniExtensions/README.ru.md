# NaniExtensions

Мост между фреймворком Vortex и визуальной новеллой Naninovel. Содержит подпакеты разных слоёв.

## Назначение

- Трансляция настроек громкости Vortex в Naninovel
- Управление Nani-сценами из Vortex (пауза, стоп, сброс акторов)
- Многоканальная локализация (общий язык, диалоги, озвучка)
- Инструменты редактора: панель переменных Naninovel, валидатор связей сценариев

Вне ответственности: Naninovel-скрипты, контент сцен, настройка Spine-ассетов.

## Подпакеты

| Подпакет | Сборка | Слой | Назначение |
|----------|--------|------|-----------|
| [Core](Core/) | `ru.vortex.nani.core` | 3 | `NaniWrapper` — ленивый доступ к сервисам Naninovel |
| [AudioSystem](AudioSystem/) | `ru.vortex.nani.audiosystem` | 3 | Трансляция громкости, управление Nani-аудио, `NaniVoicePlayBus` |
| [CutsceneSystem](CutsceneSystem/README.ru.md) *(экспериментальный)* | `ru.vortex.nani.cutscenes` | 3 | Команды сценария для катсцен: `@cutscene_Play`, `@cutscene_Next`, `@cutscene_Stop`, `@cutscene_Skip` |
| [LocalizationSystem](LocalizationSystem/) | `ru.vortex.nani.localization` | 2 | Драйвер локализации с каналами |
| [QuestSystem](QuestSystem/) | `ru.vortex.nani.quests` | 3 | Условие квеста `NaniPlayerState` — реакция на старт/стоп Nani-плеера; логики квеста по переменным Naninovel: `NaniVariableValueComparation` (сравнение), `NaniVariableValueWait` (ожидание сравнения), `NaniExpressionComparation` (выражение Naninovel с кнопкой проверки формулы); логики квеста по сценариям: `RunNaniScript` (запуск сценария через `NaniWrapper.PlayScript`, реализует `INaniScriptLaunch`), `WaitStopNaniScript` (ожидание остановки сценария; с `waitSubScripts` — и сценариев, куда он ушёл переходами, см. ниже) (`defineConstraints`: `USING_VORTEX_QUESTS`, `USING_NANINOVELL`) |
| [SaveSystem](SaveSystem/) | `ru.vortex.nani.saves` | 3 | `NaniDataSaveController` — сохранение/восстановление Nani-переменных через `GameController` |
| [Misc](Misc/) | `ru.vortex.nani.misc` | 3 | Точечные хэндлеры сцены (активный говорящий, баббл, эмоции, ZPosition, тестовые тулзы галереи, отключение ввода Naninovel, управление плеером сценариев) |
| [CustomVariablesDashboard](CustomVariablesDashboard/) | `ru.vortex.nani.variables.dashboard` (+ `.editor`) | 3 | Панель переменных Naninovel: значения в Play Mode, карта связей со сценариями `.nani` и квестами Vortex, «потеряшки». Контракт `INaniVariableReference` для объектов квеста |
| [NaniScriptLinks](NaniScriptLinks/) | `ru.vortex.nani.script.links` (+ `.editor`) | 3 | Валидатор связей сценариев `.nani`: сироты (никто не запускает и не переходит), неиспользуемые метки, битые ссылки `@goto`/`@gosub`/`@choice`, исключения. Контракт `INaniScriptLaunch` для логик квеста, запускающих сценарий |

Активация всего семейства Nani-пакетов — через символ `USING_NANINOVELL`, который выставляется тогглом `naninovellExt` (`SdkSettings`, атрибут `[DefineSymbol("USING_NANINOVELL")]`).

---

## Core

**Namespace:** `Vortex.NaniExtensions.Core`

`NaniWrapper` — статический класс с lazy-кешированным доступом к сервисам Naninovel через `Engine.GetService<T>()`.

### Доступные сервисы

`AudioManager`, `StateManager`, `L10N`, `CommunityL10N`, `ScriptPlayer`, `BackgroundManager`, `CharacterManager`, `TextPrinterManager`, `ChoiceHandlerManager`, `UnlockableManager`, `UIManager`, `VariablesManager`, `InputManager`

### Жизненный цикл

- `[RuntimeInitializeOnLoadMethod]` — подписка на `GameController.OnNewGame`, `OnLoadGame`, `OnGameStateChanged`
- `OnNewGame` → `ScriptPlayer.Stop()` + `ResetNani()` + `VariablesManager.ResetAllVariables()`, сброс `ChainRootScript`
- `OnLoadGame` → `ScriptPlayer.Stop()` + `ScriptPlayer.ResetService()` + `ResetNani()`, сброс `ChainRootScript` — `ResetService` даёт чистый baseline плеера **только на загрузке** (движок здесь готов, после `WaitForSessionServices`); фикс «script not loaded» на сценарии «проигран → Нани выгрузила → загрузка сейва без рестарта движка». В общий `ResetNani` не выносится (там валилось на teardown-путях)
- `GameStates.Off/Win/Fail` → `ScriptPlayer.Stop()` + `ResetNani()`, сброс `ChainRootScript`

### API

| Метод | Описание |
|-------|----------|
| `ResetNani()` | Остановка всего аудио, сброс переменных, скрытие бэкграундов, персонажей, текстовых принтеров, сброс выборов |
| `PlayScript(path, beforeLoad, token)` | Единая точка запуска скрипта под локом — см. ниже |
| `IsStartingScript` | `true` пока шлюз `PlayScript` захвачен (идёт `Load`, `Play` ещё не вызван) |
| `ChainRootScript` | Корень цепочки сценариев: путь последнего запуска через `PlayScript`; `null` после новой игры, загрузки и выхода из сессии — см. «Корень цепочки» |
| `NaniIsPlaying()` | `true` если **идёт запуск через `PlayScript`**, ScriptPlayer играет **или видим хэндлер выбора** (обе дополнительные проверки несущие — см. ниже) |
| `MuteInput(holder)` / `UnmuteInput(holder)` | Отключение ввода Naninovel, пока держит хотя бы один держатель — см. ниже |

### PlayScript — шлюз запуска

Запускать скрипт следует **только** через `NaniWrapper.PlayScript`, а не `ScriptPlayer.LoadAndPlay` напрямую.

`LoadAndPlay` — это `await IScriptLoader.Load(path)` плюс `ScriptPlayer.Play(path)`, и между ними асинхронное окно: внутри `Load` идёт preload акторов (инстанцирование префабов, загрузка аппиренсов) — десятки кадров. В этом окне `ScriptPlayer.Playing` ещё `false`, то есть плеер выглядит свободным. При `ResourcePolicy.Optimistic` очередной `Load` начинается с `UnloadAll()`, который отпускает держателей ассета, уже подготовленного первым вызовом. Первый доходит до `Play` и падает на `Failed to get '<path>' resource of type 'Naninovel.Script': not loaded`.

`PlayScript` сериализует запуски: пока один вызов не прошёл путь `Load → Play`, остальные ждут на шлюзе. Флаг шлюза учтён в `NaniIsPlaying()`, поэтому ждущие «пока Нани освободится» (например `RunNaniScript`) не проскакивают в окно. Шлюз снимается и на исключении — упавшая загрузка не блокирует последующие запуски.

`beforeLoad` выполняется **после** захвата шлюза и **до** `Load` — туда выносится подготовка, которая вне лока порвала бы чужой цикл (типовой случай: `ScriptPlayer.ResetService()` у галереи). `token` отменяет только ожидание шлюза; уже начатый `Load` не прерывается.

**Границы.** Лок держит лишь запуски, идущие через `PlayScript`. Синхронные сбросы плеера мимо него — `OnLoadGame` (`ScriptPlayer.ResetService()`) и `OnStateChanged` на `Off/Win/Fail` — шлюз не ждут: загрузка сейва или выход из сессии ровно в окне `Load→Play` по-прежнему способны оборвать запуск.

**Корень цепочки.** `PlayScript` после `beforeLoad` и до `Load` записывает путь в `ChainRootScript` — так ждущие уже в окне `Load→Play` видят, чья цепочка стартует. Переходы `@goto`/`@gosub`/`@return`, в том числе из `@choice … goto:`, корень не меняют: сценарии, куда они увели, — продолжение той же цепочки. Корень меняется только шлюзом, поэтому запуск мимо него (`LoadAndPlay` напрямую — инструменты редактора, меню и консоль Naninovel) неотличим от перехода и для корня вне модели. Корень говорит, чем запущена цепочка, а не что играет сейчас: играет ли что-то — `NaniIsPlaying()`. Опора — `WaitStopNaniScript` с `waitSubScripts`.

### MuteInput — отключение ввода Naninovel

Нужен вводу текста поверх Nani-сцены. Naninovel подписан на экшены ввода напрямую, поэтому заглушки шины ввода (`InputMapMuteHandler`) его не перекрывают. Блокирующий UI Naninovel (`AddBlockingUI`) тоже не подходит: у Submit, Cancel и Delete в конфигурации ввода стоит `AlwaysProcess` — это ровно Enter, Esc и Backspace поля ввода.

Отключение держится по держателям (`MultiLock`): первый держатель запоминает `IInputManager.ProcessInput` и выключает его, последний возвращает запомненное значение. Из вёрстки — `NaniInputMuteHandler` (см. Misc).

**Это костыль** — `ProcessInput` общий флаг без владельца:
- флаг входит в состояние игры Naninovel — сохранение игры во время отключения запишет `false`;
- загрузка сейва или `@processInput` во время отключения меняют флаг, а уход последнего держателя перезапишет их значение запомненным;
- держатель, пришедший до готовности движка, ничего не отключает; если движок уничтожен к уходу последнего держателя — возвращать флаг некому.

### События воспроизведения

```csharp
public static event Action OnNaniStart;   // воспроизведение скрипта началось
public static event Action OnNaniStop;     // воспроизведение остановилось (устаканилось)
```

Оба выводятся из `ScriptPlayer.OnPlay`/`OnStop`, но фильтруются через `NaniIsPlaying()` и **однокадровый settle-дебаунс**, чтобы не сообщать о транзиентных остановах:

- **`@if` / `goto` / смена скрипта** уходят в `ScriptPlayer.Resume()`, который синхронно зовёт `Stop()` (→ `OnStop`, `Playing == false`) и тут же пересоздаёт play-routine (→ `OnPlay`, `Playing == true`) в одном кадре. Репортить эту пару — значит стрелять ложным `OnNaniStop`/`OnNaniStart` на каждом ветвлении.
- Поэтому **останов подтверждается через кадр**: решение откладывается, и на следующем кадре `NaniIsPlaying()` перепроверяется — если воспроизведение возобновилось (Resume пересоздал routine), останов гасится; встречный `OnPlay` в том же кадре тоже снимает назначенную проверку. **Старт репортится мгновенно** (и снимает отложенный останов).
- **Реальный останов** (`Stop()` без последующего `Resume`) остаётся `false` и в следующем кадре → `OnNaniStop` (с задержкой в один кадр).
- **Проверка на choice в `NaniIsPlaying()` остаётся** — видимый хэндлер выбора считается «играет». Это отдельный, многокадровый случай (`@stop` + показанные варианты): воспроизведение стоит `false` много кадров, пока ждём выбор, и однокадровый дебаунс его не покрывает. Без choice-проверки `OnNaniStop` летел бы на каждом выборе. Проверяются **все** актёры хэндлеров выбора, а не первый: при кастомном хэндлере (`@choice handler:X`) актёров несколько, их порядок зависит от очерёдности создания, и видимым может оказаться не первый — тогда выбор ошибочно считался остановом.
- **Проверка на `IsStartingScript` в `NaniIsPlaying()`** закрывает третий многокадровый случай — окно между `Load` и `Play` (см. `PlayScript`). Побочный эффект по контракту событий: пока шлюз занят, `OnNaniStop` не выстрелит, потому что отложенное подтверждение останова тоже опирается на `NaniIsPlaying()`. По смыслу верно (смена скрипта — не останов), но сдвигает тайминг подписчиков.

Контракт: `OnNaniStop` приходит на кадр позже; синхронная пара `Stop→Play` (в т.ч. смена скрипта через `Play()`) трактуется как продолжение воспроизведения и не даёт start/stop. Если нужен сигнал именно на **смену** скрипта — подписывайтесь на `ScriptPlayer.OnPlay` напрямую (другой `PlayedScript`).

### NaniSessionService

Адаптер `Naninovel.Engine` под контракт `IGameSessionService` из `Sdk/Core`. Регистрируется автоматически через `[RuntimeInitializeOnLoadMethod]`. После регистрации `GameController` дожидается `Engine.Initialized` перед каждым переходом в `Play` (после `NewGame` и `OnLoad`). До этого ожидание было жёстко зашито в `Sdk/Core` — теперь Sdk/Core не знает о Naninovel, и зависимость живёт исключительно здесь.

```csharp
public sealed class NaniSessionService : IGameSessionService
{
    public bool IsReady => Engine.Initialized;
    public string Name => "Naninovel.Engine";
}
```

### LogicChainsExt — `NaninovelInitialized`

Условие для логических цепочек (`LogicChainsSystem`), лежит в `Core/LogicChainsExt/`. Наследник `UnityCondition`, ждёт `Engine.Initialized` (через `Engine.OnInitializationFinished`).

Симметрично условию `SystemsLoaded` из `ru.vortex.unity.logicconditions` (которое ждёт `App.Running`): поставленные **на один коннектор** вместе они дают конъюнкцию — переход цепочки происходит только когда готовы обе подсистемы, и Vortex, и Naninovel, независимо от того, кто финишировал первым. Типовое применение — этап «Waiting Loading» цепочки-загрузчика приложения (детальный пример — в README `LogicChainsSystem (Unity)`).

Появляется в дропдаунах условий цепочки автоматически, пока подключён `ru.vortex.nani.core`.

---

## AudioSystem

**Namespace:** `Vortex.NaniExtensions.AudioSystem`, `Audio`

### NaniVortexAudioConnector

Трансляция настроек громкости каналов Vortex → Naninovel.

- Каналы (`bgm`, `sfx`, `voice`, `voiceCutscene`) загружаются из `AudioChannelsConfig` через partial-расширение `AudioChannelsConfigExtNani`
- При `GameStates.Off` — изменение настроек сразу проецируется в Nani
- При запущенной игре — только через явные вызовы `GetNaniBgmVolume()`, `GetNaniSfxVolume()`, `GetNaniVoiceVolume()`
- `SetCutsceneMode(bool)` — переключает источник громкости голоса между `voiceChannel` и `voiceCutsceneChannel`

### AudioNaniController

Управление Nani-аудио из Vortex.

| Метод | Описание |
|-------|----------|
| `StopNaniMusic()` | Пауза текущего BGM, сохранение пути в `PausedMusicPath` |
| `PlayNaniMusic()` | Возобновление BGM из `PausedMusicPath` |
| `StopNaniVoice()` | Остановка голоса |
| `StopNaniSfx()` | Остановка всех SFX |

### AudioChannelsConfigExtNani

Partial-расширение `AudioChannelsConfig` (сборка `ru.vortex.unity.audiosystem.ext`). Добавляет 4 поля с атрибутом `[AudioChannelName]` для маппинга Nani-каналов на Vortex-каналы.

### NaniVoicePlayBus

Шина событий начала/завершения реплики персонажа. Объединяет два источника — `ITextPrinterManager` и `IAudioManager` — в единый контракт:

```csharp
public static event Action<string> OnVoiceStart;   // authorId говорящего
public static event Action<string> OnVoiceStop;    // authorId говорящего
```

Воспроизведение voice детектируется поллингом `IAudioManager.GetPlayedVoice()`. Шина корректно ловит:
- конец voice (path → null);
- смену voice на другого актора (pathA → pathB) даже без null-окна между ними;
- «тихий переход» (тот же автор продолжает с новой voice-дорожкой — аниматор остаётся в Forward, ни Stop, ни Start не эмитятся);
- реплику без voice — Stop эмитится в `PrintFinished`, чтобы подписчик не залипал в состоянии «говорит» при отсутствии следующей `PrintStarted` (конец диалога, пауза на выбор).

Алгоритм:
1. `OnPrintStarted` — закрытие предыдущей реплики (если без voice), эмит `OnVoiceStart`, старт/продолжение поллинга, немедленная реконсиляция через `PollVoice()` (voice мог уже играть к моменту события: `@print` awaitит `PlayVoice` до фаер'инга).
2. Поллинг через `TimeController.AddCallback` ловит любые transitions path и эмитит `OnVoiceStop` / запоминает нового автора как cached.
3. `OnPrintFinished` — `OnVoiceStop`, если у завершившейся реплики не было собственной voice. Если voice играет — закрытие через поллинг (voice имеет право продолжаться после печати текста).
4. `OnNaniStop` / `App.OnExit` — `FlushAll`, закрытие всех открытых реплик.

Жизненный цикл: подписки в `App.OnStart`, отписка в `App.OnExit`. Не требует регистрации/инициализации со стороны проекта.

---

## QuestSystem

**Namespace:** `Vortex.NaniExtensions.QuestSystem` (логики — `.Logics`)
**Сборка:** `ru.vortex.nani.quests`

### WaitStopNaniScript

Логика квеста, ждущая остановки сценария.

| Поле | Описание |
|------|----------|
| `scriptPath` | Путь реестра Naninovel. Пусто — ждать остановки любого текущего сценария |
| `waitSubScripts` | Только при заполненном пути, по умолчанию включено. Ждать и сценарии, в которые указанный ушёл через `@goto`/`@gosub`/`@return` (в том числе из выбора): любой файл цепочки, запущенной этим путём через шлюз (`NaniWrapper.ChainRootScript`) |

Гейт держится, пока Naninovel занят (`NaniIsPlaying()`) и идёт ожидаемый сценарий:
- пустой путь — любой;
- указанный путь — текущий файл совпадает с ним; с `waitSubScripts` — или корень цепочки совпадает с ним;
- запуск указанного пути через шлюз, ещё не дошедший до `Play` (корень уже его, а играет прежний файл), тоже считается — при любом `waitSubScripts`.

Указанный сценарий не идёт в момент старта логики — гейт проходится сразу. Без `waitSubScripts` переход в другой файл открывает гейт. Пути сравниваются без учёта регистра — как это делает Naninovel при `@goto`.

Состояние пересчитывается только по событиям: подтверждённый останов (`NaniWrapper.OnNaniStop`) и смена сценария (`ScriptPlayer.OnPlay` — переход или чужой запуск через шлюз). Опрос `NaniIsPlaying()` в цикле не годится: после выбора с переходом в другой файл новый файл грузится несколько кадров, пока плеер не играет, и опрос мог бы открыть гейт посреди перехода.

Граничные случаи:

| Ситуация | Поведение |
|----------|-----------|
| `@goto`/`@gosub`/`@return` в другой файл, `waitSubScripts` включён | Гейт держится: переход идёт внутри проигрывания, пара `Stop→Play` синхронна и не даёт `OnNaniStop` |
| Переход со сбросом состояния (`reset` у `@goto`/`@return`, `ResetOnGoto` в настройках Naninovel) | Вне модели: сброс останавливает плеер дольше кадра, гейт может открыться раньше конца цепочки |
| Цепочку сменил чужой запуск через шлюз | Корень меняется — гейт открывается |
| Запуск мимо шлюза (`LoadAndPlay` напрямую) | Считается продолжением цепочки: корень не меняется |

---

## Misc

**Namespace:** `Vortex.NaniExtensions.Misc`
**Сборка:** `ru.vortex.nani.misc`

Точечные хэндлеры для интеграции Nani-сцены с проектным UI и логикой. Каждый — самостоятельный MonoBehaviour, вешается на UI-объекты сцены и работает поверх `NaniWrapper`/`NaniVoicePlayBus`.

| Хэндлер | Что делает |
|---|---|
| `ActiveCharacterHandler` | Отслеживает «кто говорит» через `NaniVoicePlayBus.OnVoiceStart/Stop` и переключает визуал активного актора (StateSwitcher / выделение). |
| `CharacterVoiceTweenerHandler` | Связывает `NaniVoicePlayBus` с `TweenerHub` на персонаже: Forward на старте voice, Back на завершении. |
| `LookCharacterHandler` | Поворот персонажа на текущего говорящего (источник — `NaniVoicePlayBus`). |
| `VisibilityCharacterHandler` | Скрытие/показ персонажей по правилам сцены (на основе `CharacterManager.GetActor`/`Appearance`). |
| `DialogBubbleSwitcher` | Переключатель состояний диалогового баббла (типы реплик, эмоции, фон). |
| `BubblePositionTarget` | Якорь позиции баббла относительно мирового объекта (актор/слот). |
| `TextBubbleResizer` | Динамический размер баббла под длину текста реплики (после `OnPrintStarted`). |
| `ZPositionSwitch` | Переключение Z-позиции по доменному стейту (Active/Inactive говорящий). |
| `ResetAllGalleryCardsHandler` | Editor-инструмент: сбрасывает прогресс открытых карт галереи в `UnlockableManager` (для тестирования сцен галереи в чистом состоянии). |
| `AutoPlaySwitcher` | Тоггл «авто-режима» Naninovel. Привязывается к `UIComponent` (Switcher On/Off). На клике переключает `IScriptPlayer.SetAutoPlayEnabled(!cached)`, по событию `OnAutoPlay` синхронизирует визуал с реальным состоянием плеера. |
| `SkipDialogueSwitcher` | Тоггл «скип-режима» диалогов. Кроме собственного состояния учитывает `PlayerSkipMode`: при `Everything` скип всегда доступен, иначе — только если текущая позиция уже была воспроизведена (`Player.HasPlayed(path, index+1)`). Дополнительный `UIStateSwitcher` (`enableSwitcher`) показывает «доступно/недоступно» — для затемнения кнопки на ещё непрочитанных репликах. По `OnStop` (смене скрипта) скип принудительно сбрасывается. |
| `NaniInputMuteHandler` | Отключает ввод Naninovel, пока объект включён (`NaniWrapper.MuteInput` / `UnmuteInput`). Вешается на слой, который показывается на время ввода текста, рядом с заглушками карт шины ввода. |
| `NaniScriptPlayerHandler` | Управление плеером сценариев через `NaniWrapper` — публичные методы для UI и `EventFire`, в Play Mode — кнопки инспектора (Odin). См. ниже. |

### NaniScriptPlayerHandler

Сценарий для `Play` задаётся строкой пути реестра (`scriptPath`, выпадашка `ResourcePopup`), а не ссылкой на ассет `Script`: Naninovel выгружает ассет по ходу проигрывания, и ссылка стала бы fake-null.

| Метод | Что делает |
|---|---|
| `Play()` | запускает `scriptPath` с начала через `NaniWrapper.PlayScript` (шлюз запусков); идущий сценарий сменяется |
| `Stop()` | полный останов — `ScriptPlayer.ResetService()`: прерывает проигрывание, отменяет выполняемые команды, сбрасывает ожидание ввода, авточтение, промотку и текущий сценарий |
| `Resume()` | возобновляет с текущей команды сценарий, остановленный им самим (`@stop`) |
| `SetSkip(bool)` | включает / выключает промотку |
| `SetAutoPlay(bool)` | включает / выключает авточтение |
| `SetWaitingForInput(bool)` | включает / выключает ожидание ввода перед следующей командой |

- **Почему `Stop` — `ResetService`, а не `ScriptPlayer.Stop()`.** Голый `Stop()` только обрывает цикл проигрывания. Остановка на реплике оставляет `WaitingForInput`, и следующий запущенный сценарий стоит на первой команде до клика игрока: плеер `Playing`, `NaniIsPlaying()` истинно, запуски через `RunNaniScript` ждут бесконечно.
- **После `Stop` возобновлять нечего:** сценарий сброшен, `Resume` пишет ошибку в лог.
- **Видимый выбор и принтеры `Stop` не скрывает.** Остановка на выборе оставляет его на экране, и `NaniIsPlaying()` остаётся истинным. Полная зачистка сцены — `NaniWrapper.ResetNani()` (гасит заодно весь звук Naninovel и скрывает актёров) — в хэндлер не входит.
- До инициализации движка любой метод ничего не делает и пишет ошибку в лог; `Play` с пустым путём — тоже.
- Кнопки инспектора активны только в Play Mode.

