# SpineExtensions — Cutscenes

> ⚠️ **Экспериментальный пакет** — спутник [CutsceneSystem](../../Unity/CutsceneSystem/README.ru.md), который не прошёл обкатку в продуктовой эксплуатации. Состав и настройки хэндлеров может измениться вместе с ним без обратной совместимости.

**Namespace:** `Vortex.SpineExtensions.Cutscenes`
**Сборка:** `ru.vortex.spine.cutscene` (defineConstraints: `USING_SPINE`)

---

## Назначение

Всё, что относится к Spine-реализации катсцен для [`CutsceneSystem`](../../Unity/CutsceneSystem/README.ru.md). Сам пакет катсцен про Spine не знает; здесь лежат хэндлеры, которые ставятся в префаб контента.

- `SpineCutsceneAutoNext` — автопереход узла графа катсцены по концу анимации.
- `SpineCutsceneEventSounds` — звуки на события анимации.
- `SpineCutsceneReadyGate` — плавный вход катсцены после готовности скелета.

Хэндлеры принимают `SkeletonGraphic` либо `SkeletonAnimation`: задаётся одно поле из двух. Если заданы оба, берётся `SkeletonGraphic`.

Вне ответственности:

- Запуск анимации фазы — это `SpineAnimationSwitch` в состоянии свитчера контента.
- Заморозка скелета на паузе — `SpinePauseHandler`.

У подпакета своя сборка, а не общая `ru.vortex.spine`: ему нужны ссылки на пакет катсцен, звук и базу, которые остальным Spine-расширениям не требуются.

---

## Зависимости

| Зависимость | Назначение |
|---|---|
| `spine-unity`, `spine-csharp` | скелет, `AnimationState`, события |
| `Vortex.Unity.CutsceneSystem` | `CutsceneContentHandler`: `Next` — сигнал автоперехода, `AddSound` — учёт звуков событий |
| `Vortex.Core.AudioSystem`, `Vortex.Unity.AudioSystem` | `AudioController.PlaySoundWithControl`, тип записи `Sound` |
| `Vortex.Core.DatabaseSystem`, `Vortex.Unity.DatabaseSystem` | `[DbRecord]` — выбор записи звука |
| `Vortex.Unity.UI.TweenerSystem` | `TweenerHub` — проявление контента у `SpineCutsceneReadyGate` |
| `Vortex.Sdk.GallerySystem` | только префаб образца UI-Spine: метка галереи (`GalleryCardNameStorage`, `GalleryCardMarkHandler`); код пакета от неё не зависит |

---

## SpineCutsceneAutoNext

Когда текущая анимация трека отыграла проход, шине уходит сигнал «дальше». Сигнал идёт через хэндлер контента (`CutsceneContentHandler.Next()`): тот называет шине показанный узел графа, и сигнал от узла, с которого граф уже ушёл, отбрасывается. В графе у такого узла переход «по `Next`».

| Поле | Назначение |
|---|---|
| `content` | хэндлер контента катсцены, через него уходит сигнал |
| `skeletonGraphic` / `skeletonAnimation` | скелет катсцены |
| `track` | трек, конец анимации которого ждём |

- Работает, пока включён, и срабатывает **один раз за включение**.
- **Держит замок «дальше»** шины (через `CutsceneContentHandler.Lock`): берёт его на включении, отпускает при срабатывании и на выключении. Пока замок заперт, команды сценария `@cutscene_Play` и `@cutscene_Next` ждут конца анимации — игрок её не прервёт, а промотка текста не уведёт граф с этого узла раньше времени.
- Анимация идёт по игровому времени скелета (`unscaledTime` выключен в образцах), поэтому при ускорении — промотке Naninovel — конец, а с ним и замок, наступают раньше.
- Ставится на объект, который включает состояние фазы с автопереходом (`GameObjectsSwitch`). В фазах, ждущих команды, его быть не должно.
- Учитывается только текущая анимация трека: уходящая в миксе анимация сигнал не даёт.
- На паузе скелет заморожен, поэтому сигнала нет.

---

## SpineCutsceneEventSounds

На событие скелета играет запись звука из базы.

| Поле | Назначение |
|---|---|
| `content` | хэндлер контента катсцены — держит звуки событий |
| `skeletonGraphic` / `skeletonAnimation` | скелет катсцены |
| `sounds` | таблица: имя события → запись `Sound` |

- Имя события выбирается из списка событий скелета.
- Звуки событий лёгкие и повторяются между катсценами, поэтому берутся из общей базы и вместе с контентом не выгружаются.
- Событие без строки в таблице или с пустым звуком пропускается.
- **Каждый звук отдаётся на учёт хэндлеру контента** (`CutsceneContentHandler.AddSound`, см. «Звуки контента» в [CutsceneSystem](../../Unity/CutsceneSystem/README.ru.md)). Смена фазы звук не обрывает; закрытие показа — останавливает.
- **Пауза.** Скелет на паузе заморожен (`SpinePauseHandler`) — новых событий нет. Уже звучащие звуки встают на паузу, если вёрстка подаёт хэндлеру контента `PauseSounds` / `UnpauseSounds` — в образцах это объект `[PauseControl]` (см. «Пример»). Без него звук на паузе доигрывает.

---

## SpineCutsceneReadyGate

Плавный вход катсцены после готовности скелета. Данные скелета (`SkeletonDataAsset.GetSkeletonData`) разбираются в главном потоке при первом включении слоя скелета; у крупного JSON это заметный фриз кадра, после которого контент появлялся рывком. Гейт держит контент скрытым, пока скелет не готов, и затем проявляет его твинером.

| Поле | Назначение |
|---|---|
| `content` | хэндлер контента катсцены — через него запирается «дальше» |
| `skeletonGraphic` / `skeletonAnimation` | скелет катсцены |
| `reveal` | `TweenerHub` входа: в начальной точке контент скрыт, вперёд — проявляется |
| `frames` | сколько кадров после разбора скелета контент ещё скрыт — запас на первую отрисовку; по умолчанию 2 |

1. На включении запирает «дальше» шины (`CutsceneContentHandler.Lock`): команды сценария `@cutscene_Play` и `@cutscene_Next` ждут, пока катсцена станет видна.
2. Каждый кадр проверяет данные скелета. Не разобраны — запускает разбор сам (если слой скелета ещё не включён). Ассет скелета не назначен — ждёт.
3. После разбора выжидает `frames` кадров, затем `reveal.Forward()` и отпускает замок.

- Работает один раз за включение; ставится на корень префаба контента.
- Кадр разбора остаётся тяжёлым — гейт прячет его, а не убирает. Быстрее всего разбирается бинарный экспорт скелета (`.skel`).
- **Пресет твинера `reveal` — без `offOnStartPoint`.** Иначе твинер выключит скрываемый объект, слой скелета не включится и не разберётся.
- `TweenerHub` при включении сам ставит начальную точку — контент скрыт без отдельной настройки. Заодно скрывается кадр исходной позы скелета до первой анимации.

Вёрстка (как в образце UI-Spine, см. «Пример»): гейт — на корне, скрывается контейнер слоёв контента, твинер входа — вне контейнера.

```
<корень контента>       SpineCutsceneReadyGate (reveal → [LoadingTweenerHub])
├── [LoadingTweenerHub] TweenerHub: CanvasOpacityLogic → CanvasGroup контейнера, пресет без offOnStartPoint
└── Container           CanvasGroup; слои контента
```

Подходит только для UI-Spine (скелет под канвасом): `CanvasGroup` на World-Spine — мировые меши (`MeshRenderer`) — не действует.

## Пример

Два образца префаба контента Spine-катсцены — по способу отображения скелета:

| Образец | Отображение | Корень | Скелет |
|---|---|---|---|
| `Example/baseSpine42Cutscene.prefab` | **World-Spine** — скелет в мире (`MeshRenderer`); собран на Spine 4.2 | `Transform` | `SkeletonAnimation` |
| `Example/baseSpine43Cutscene.prefab` | **UI-Spine** — скелет под канвасом; собран на Spine 4.3 | `RectTransform` | `SkeletonGraphic` + `SkeletonAnimation` на одном объекте |

### Образец World-Spine

```
baseSpine42Cutscene     StateGraphView, CutsceneContentHandler, UIStateSwitcher
├── [AudioControl]      AdvancedMusicHandler, SpineCutsceneEventSounds; выключен
├── [AutoNextControl]   SpineCutsceneAutoNext; выключен
├── spine               SkeletonAnimation, SpinePauseHandler; выключен
└── [PauseControl]      UIStateSwitcher, GameStateHandler
```

| Состояние | Элементы |
|---|---|
| `End` | пусто — состояние конечного узла графа |
| `Phase 1 (auto next)` | `GameObjectsSwitch` (`spine`, `[AudioControl]`); `SpineAnimationSwitch` без `loop`; `GameObjectsSwitch` (`[AutoNextControl]`) — фаза уходит дальше сама по концу анимации |
| `Phase 2 (loop)` | `GameObjectsSwitch` (`spine`, `[AudioControl]`); `SpineAnimationSwitch` с `loop` — фаза ждёт команды «дальше» |

- **Порядок элементов состояния важен:** сначала включение `spine`, потом `SpineAnimationSwitch`. Скелет создаёт `AnimationState` при включении объекта.
- **Плавного входа нет:** `SpineCutsceneReadyGate` проявляет контент через `CanvasGroup`, а на меши он не действует.

### Образец UI-Spine

Слои контента собраны в `Container`; свитчер контента и твинер входа — отдельными объектами вне него.

```
baseSpine43Cutscene     StateGraphView, CutsceneContentHandler, SpineCutsceneReadyGate,
                        GalleryCardNameStorage, GalleryCardMarkHandler
├── [UIStateSwitcher]   UIStateSwitcher — свитчер контента (на него ссылается StateGraphView)
├── [LoadingTweenerHub] TweenerHub: CanvasOpacityLogic → CanvasGroup контейнера (SpineCutsceneReveal)
└── Container           CanvasGroup
    ├── [TweenerHub]    TweenerHub: CanvasOpacityLogic → CanvasGroup скелета (SpineCutsceneShow)
    ├── [AudioControl]  AdvancedMusicHandler, SpineCutsceneEventSounds; выключен
    ├── [AutoNextControl] SpineCutsceneAutoNext; выключен
    ├── [PauseControl]  UIStateSwitcher, GameStateHandler
    └── SkeletonGraphic SkeletonGraphic, SkeletonAnimation, SpinePauseHandler, CanvasGroup; выключен
```

| Состояние | Элементы |
|---|---|
| `End` | пусто — состояние конечного узла графа |
| `act_1_intro` | `GameObjectsSwitch` (`[AudioControl]`); `SpineAnimationSwitch` без `loop`; `GameObjectsSwitch` (`[AutoNextControl]`); `TweenerHubSwitch` (`[TweenerHub]`) — фаза уходит дальше сама по концу анимации |
| `act_1_loop` | `GameObjectsSwitch` (`[AudioControl]`); `SpineAnimationSwitch` с `loop`; `TweenerHubSwitch` (`[TweenerHub]`) — фаза ждёт команды «дальше» |

- **Вход.** Корень появляется со скрытым `Container` (`[LoadingTweenerHub]` в начальной точке), замок «дальше» заперт `SpineCutsceneReadyGate`. После разбора скелета и `frames` кадров контейнер проявляется (`SpineCutsceneReveal`: 0 → 1 за 0,2 с, без выключения объекта), замок отпускается.
- **Слой скелета** по умолчанию выключен; включает и проявляет его `[TweenerHub]` (`SpineCutsceneShow`: 0 → 1 за 0,2 с, в начальной точке объект выключен) — элементом `TweenerHubSwitch` состояния фазы; на выходе из фаз — гасит. Анимацию `SpineAnimationSwitch` ставит раньше, ещё на выключенном слое: состояние анимации Spine 4.3 создаётся при обращении и при включении объекта не пересоздаётся.
- **Пресеты** `SpineCutsceneReveal` и `SpineCutsceneShow` лежат в `Example/` рядом с образцами.
- **Метка галереи** — `GalleryCardNameStorage` и `GalleryCardMarkHandler` на корне (см. GallerySystem); имя карточки фабрика ставит по ключу катсцены.

### Общее для обоих образцов

- **`[AutoNextControl]` выключается без задержки**, остальные объекты — с отложенным выключением. Поэтому автопереход взводится заново в каждой фазе, а скелет и звук между фазами не перезапускаются.
- **Звук** — хэндлеры [`AudioAdvancedControl`](../../Sdk/AudioAdvancedControl/README.ru.md) из SDK. На `[AudioControl]` — музыка (`AdvancedMusicHandler`) и таблица звуков событий. Эмбиента в образцах нет: эмбиент фазы — дочерний слой `[AudioControl]` с `AdvancedSoundHandler`, его включает состояние фазы элементом `GameObjectsSwitch` с отложенным выключением.
- **Пауза.** Скелет замораживает `SpinePauseHandler` по `GameStates.Paused`; музыку и эмбиент — сами хэндлеры `AudioAdvancedControl`. Звуки событий ставит на паузу `[PauseControl]`: `GameStateHandler` ведёт его свитчер по `GameStates`, в состоянии `Paused` элемент `EventFire` зовёт `CutsceneContentHandler.PauseSounds()`, в `Play` — `UnpauseSounds()`. Остальные состояния пусты. Пауза ставится только из `GameStates.Play`: вне игровой сессии (`Off`) её нет.
- **Граф катсцены** в образцах не задан: у каждой катсцены свой. `StateGraphView` в режиме `Restart` без задержки переключения.

### Своя катсцена

1. Выбрать образец по отображению: в мире — World-Spine, под канвасом — UI-Spine. Создать вариант префаба (`Prefab Variant`).
2. Назначить `SkeletonDataAsset` в скелет: у World-Spine — `SkeletonAnimation`, у UI-Spine — `SkeletonGraphic`.
3. В состояниях фаз выбрать анимации вместо заглушки `[NONE]`; новая фаза — новое состояние.
4. Создать граф катсцены (`Database/State Graph`): узел на каждое состояние с тем же именем, включая `End`; фазы связать переходами «по `Next`», последнюю — с `End`. Назначить граф в `StateGraphView`. Кнопка Sync у View сверяет состояния с узлами.
5. На `[AudioControl]` заполнить таблицу звуков событий и клипы музыкального хэндлера; эмбиент фаз — слоями (см. выше).

Все шаги умеет делать [фабрика ассетов](../../../Plugins/AssetFactory/README.ru.md); слои эмбиента она заводит и включает сама.

### Ограничения образцов

- Пока скелет не назначен, свитчер в редакторе пишет ошибку проверки состояний.
- Музыкальный хэндлер образца World-Spine с автозапуском (в образце UI-Spine `autoStart` выключен) и пустым списком клипов при включении пишет `Debug.LogError` «Список клипов пуст». Без музыки у него выключается `autoStart` (фабрика делает это сама) либо он удаляется. Убирать `[AudioControl]` из списков `GameObjectsSwitch` нельзя: на нём же таблица звуков событий и слои эмбиента.
- Сменить отображение (мир ↔ канвас) в готовой катсцене — значит заменить компонент скелета и ссылки на него в хэндлерах и состояниях вручную; проще пересоздать катсцену от другого образца.

Образец спрайтовой катсцены лежит в [`Sdk/CutsceneSystem`](../../Sdk/CutsceneSystem/README.ru.md).

---

## Граничные случаи

| Ситуация | Поведение |
|---|---|
| Не задан ни один скелет | `NullReferenceException` при включении |
| У скелета нет данных | `NullReferenceException` при включении |
| Анимация трека сменилась до конца прохода | ждётся конец новой анимации |
| Анимация не доигрывает (пустая, трек не задан) | сигнала нет; замок «дальше» заперт, пока объект не выключат — команды сценария ждут |
| Событие встречается в таблице дважды | играет первая строка; если звук в ней пуст, не играет ничего |
| У `SpineCutsceneEventSounds` не задан `content` (копия образца, а не вариант) | `NullReferenceException` на первом событии со звуком |
| В варианте префаба нет `[PauseControl]` | звуки событий на паузе доигрывают; скелет и звуки `AudioAdvancedControl` встают на паузу как обычно |
| `SpineCutsceneReadyGate`: скелет не читается | ошибка в лог, контент проявляется как есть — катсцена не зависает |
| `SpineCutsceneReadyGate`: ассет скелета так и не назначен | контент скрыт, замок «дальше» заперт, пока контент не выключат |
| `SpineCutsceneReadyGate`: у пресета `reveal` включён `offOnStartPoint` | твинер выключает скрываемый объект; на корне контента — выключается весь контент |
