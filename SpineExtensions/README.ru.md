# SpineExtensions

Мост между фреймворком Vortex и Spine (Esoteric Software). Содержит подпакеты, использующие `Spine.Unity` напрямую и потому вынесенные за пределы основных слоёв.

## Назначение

- Tween-логика, переключающая состояния скелета синхронно с `TweenerHub` — одиночная и взвешенная случайная
- Скраб Spine-анимации по `FloatData` (привязка трека к параметру 0..1)
- Реакция Spine-скелетов на смену `GameStates` (заморозка на паузе/загрузке)
- Переключение скина скелета через `UIStateSwitcher`
- Рассинхрон однотипных анимаций (случайный сдвиг по времени трека)
- Модель ссылки на анимацию (`SpineAnimationLink`: имя, трек, цикл) с выбором из скелета и тестовым запуском в инспекторе
- Цепочка «вход → целевая» (`AnimationChain`): целевая анимация через вход, выбранный по текущей анимации канала, с самопроверкой, выбором имён из скелета в инспекторе и хэндлером запуска по включению объекта

Все Tween- и Scrub-классы реализованы парой `SkeletonGraphic` (UGUI) / `SkeletonAnimation` (MeshRenderer) поверх общей generic-базы.

Вне ответственности: рантайм Spine, импорт ассетов, рендеринг скелетов.

## Активация

Пакет активируется через `SdkSettingsSystem`: ассет `SdkSettings` (`Vortex → Configs → SDK Settings`), тоггл **`spineExt`**. Тоггл помечен `[DefineSymbol("USING_SPINE")]` и при изменении синхронизирует символ `USING_SPINE` в Scripting Define Symbols всех платформ.

Сборка `ru.vortex.spine` имеет `defineConstraints: ["USING_SPINE"]` — при выключенном тоггле модуль не компилируется, в плеер не попадает и `Spine.Unity` не загружает. Partial-расширение `SdkSettings` лежит в `DefineSettings/SdkSettings.Spine.cs` и собирается только когда сборка `sdk.settings.system` присутствует (через `.asmref`).

## Сборка

Единый asmdef на весь модуль: **`ru.vortex.spine`** (в корне `SpineExtensions/`). Исключения — подпакеты со своими сборками, чьи ссылки остальному модулю не требуются:
- `Cutscenes` — `ru.vortex.spine.cutscene` (пакет катсцен, звук, база);
- `Effects` — `ru.vortex.spine.effects` (пакет эффектов `ru.vortex.sdk.effectspawn`).

## Подпапки

| Подпапка | Назначение |
|----------|-----------|
| TweenerSystem | `TweenLogic`-реализации: одиночная и взвешенная случайная анимация для `SkeletonGraphic` и `SkeletonAnimation` |
| UIs | Хэндлеры сцены: скраб-анимация по `FloatData`, заморозка Spine/`Animator` по `GameStates`, рассинхрон, переключатели скина и порядка `MeshRenderer`, включение объекта по завершении анимации (`ActivateOnSpineCompleteHandler`) |
| Addressable | Addressable-поддержка Spine: типизированная ссылка `AssetReferenceSkeletonDataAsset`, гейт слоёв по готовности скелета `SpineReadyGateHandler` |
| Links | Модель ссылки на анимацию `SpineAnimationLink`, атрибут `MasterLink`, общие редакторские помощники выпадашек; Odin-drawer'ы с выпадашками анимаций и отладочным запуском. Подпапка `AnimationChains` — цепочка «вход → целевая» `AnimationChain`: модель с самопроверкой, контроллер `Play` / `PlayInstant`, хэндлер запуска по `OnEnable`, drawer'ы |
| DefineSettings | Partial-расширение `SdkSettings` с тогглом `spineExt` (`USING_SPINE`) |
| Effects | Spine-хэндлеры эффектов `EffectSpawnSystem`: `EffectTargetSpineHandler` — кость Spine на цели эффекта; `EffectReleaseOnSpineCompleteHandler` — конец эффекта по завершении анимации. Своя сборка `ru.vortex.spine.effects` |
| [Cutscenes](Cutscenes/README.ru.md) *(экспериментальный)* | Spine-реализация катсцен для `CutsceneSystem`: автопереход фазы по концу анимации, звуки событий. Своя сборка `ru.vortex.spine.cutscene` |

## Зависимости

| Зависимость | Назначение |
|-------------|-----------|
| `spine-unity` | `SkeletonGraphic`, `SkeletonAnimation`, `AnimationState`, `SkeletonData`, `TrackEntry` |
| `ru.vortex.unity.ui.misc` | Базовый `TweenLogic`, `DataStorageView<T>`, `StateItem` |
| `ru.vortex.extensions` | `IsNullOrWhitespace`, `ActionExt`, `ReactiveValue`/`FloatData` |
| `ru.vortex.unity.editortools` | Атрибуты `[ValueSelector]`, `[AutoLink]`, `[ClassFilter]`, `[ClassLabel]` |
| `ru.vortex.unity.app` | `TimeController` (планирование re-roll и рассинхрона) |
| `ru.vortex.sdk.game.core` | `GameController`, `GameStates` |
| `ru.vortex.system` | базовые абстракции (через ссылку asmdef) |
| `sdk.settings.system` (через `.asmref`) | partial `SdkSettings` + `[DefineSymbol]` |
| `Unity.Addressables` | `AssetReferenceT<SkeletonDataAsset>` (подпапка `Addressable/`, под `#if ENABLE_ADDRESSABLES`) |
| `ru.vortex.unity.assetcachesystem` | загрузка addressable-скелетов через `AssetCache` (опционально) |
| `UniTask` | асинхронная загрузка addressable-ассетов |
| `ru.vortex.unity.datatests.selfcheck` | `ISelfCheck`, `SelfCheckIssue` — самопроверка `AnimationChain` (код только в редакторе) |
| Sirenix Odin Inspector | `[InfoBox]`, `[OnValueChanged]`, `[OnInspectorGUI]`, `[HideReferenceObjectPicker]` |
| `ru.vortex.sdk.effectspawn` | только подпакет `Effects` (своя сборка): `EffectView.Target` и `Release()`, база `EffectTargetFollowerBase` |

> Модуль одновременно опирается на сборки слоя 2 (Unity) и слоя 3 (Sdk). Это сделано осознанно: единая сборка под `USING_SPINE` проще в управлении, изоляция от остального фреймворка обеспечивается constraint'ом, а не разделением слоёв.

---

## TweenerSystem

**Namespace:** `Vortex.SpineExtensions.TweenerSystem`

Все классы — `TweenLogic`-реализации, вызываемые из `TweenerHub`. Каждое семейство построено как `Base<TSkeleton>` + два готовых `[Serializable]`-подкласса:

| Класс | Базовый | Тип скелета |
|-------|---------|-------------|
| `SpineAnimationLogic` | `SpineAnimationLogicBase<SkeletonGraphic>` | UGUI |
| `SpineSkeletonAnimationLogic` | `SpineAnimationLogicBase<SkeletonAnimation>` | MeshRenderer |
| `SpineAnimationRandomLogic` | `SpineAnimationRandomLogicBase<SkeletonGraphic>` | UGUI |
| `SpineSkeletonAnimationRandomLogic` | `SpineAnimationRandomLogicBase<SkeletonAnimation>` | MeshRenderer |

Поле `skeleton` в базе ограничено `[ClassFilter(typeof(IAnimationStateComponent), typeof(IHasSkeletonDataAsset))]` — оба интерфейса задаются Spine и общие для UGUI- и Mesh-вариантов.

### SpineAnimationLogicBase&lt;T&gt; — одиночная анимация

Бинарный принцип переключения:
- `value == 0` → idle-анимация `animationIdle0`
- `value == 1` → idle-анимация `animationIdle1`
- промежуточное значение и переход вперёд → анимация `animationFrw`, далее `animationIdle1`
- промежуточное значение и переход назад → анимация `animationBack`, далее `animationIdle0`

Если соответствующая анимация не указана (или `[NONE]`) — переключение в эту сторону пропускается.

| Поле | Тип | Описание |
|------|-----|----------|
| `skeleton` | `TSkeleton` | Целевой скелет |
| `animationChannel` | `byte` (0..10) | Канал AnimationState (track index) |
| `animationIdle0` | `string` (selector) | Анимация в положении Back |
| `animationIdle1` | `string` (selector) | Анимация в положении Forward |
| `animationFrw` | `string` (selector) | Анимация перехода в Forward |
| `animationBack` | `string` (selector) | Анимация перехода в Back |
| `skipIfNotEqual` | `bool` | Запускать переход только если активна совпадающая исходная idle-анимация |

`SwitchOn` / `SwitchOff` управляют активностью `skeleton.gameObject` (соответствует `TweenPreset.offOnStartPoint/EndPoint`).

В Editor-режиме `[ValueSelector("GetListAnimations")]` подтягивает список из `skeleton.SkeletonDataAsset`, плюс пункт `[NONE]`.

### SpineAnimationRandomLogicBase&lt;T&gt; — взвешенная случайная анимация

Поведение идентично одиночной версии, но каждое из четырёх полей анимации — массив `SpineAnimationVariant` (имя + вес 0..100). При переключении конкретная анимация выбирается случайным образом с вероятностью, пропорциональной весу.

| Поле | Тип | Описание |
|------|-----|----------|
| `skeleton` | `TSkeleton` | Целевой скелет |
| `animationChannel` | `byte` (0..10) | Канал AnimationState |
| `animationsIdle0` | `SpineAnimationVariant[]` | Варианты idle в Back |
| `animationsIdle1` | `SpineAnimationVariant[]` | Варианты idle в Forward |
| `animationsFrw` | `SpineAnimationVariant[]` | Варианты перехода в Forward |
| `animationsBack` | `SpineAnimationVariant[]` | Варианты перехода в Back |
| `skipIfNotEqual` | `bool` | Запускать переход, только если активна одна из вариантов исходного idle |

**Idle re-roll.** Если массив idle содержит более одного варианта, после установки idle планируется `TimeController.Call` на длительность анимации — по истечении выбирается новый случайный вариант, и цикл повторяется. Это даёт «живой» idle с чередующимися вариациями. Отмена планируется на каждое новое переключение (`CancelIdleReroll` → `TimeController.RemoveCall(this)`).

**Инспектор.** `SpineAnimationVariant` рендерится через `[ClassLabel("$Label")]` с пометкой имени и расчётной долей вероятности (`weight / Σweights`). Пересчёт долей запускается через `[OnValueChanged]`; при смене `skeleton` массивы получают свежий список имён.

### Граничные случаи (общие для обоих семейств)

| Ситуация | Поведение |
|----------|-----------|
| Анимация перехода не задана / массив пуст | Переключение в эту сторону пропускается |
| `skipIfNotEqual = true`, активна другая анимация | Переход не запускается |
| Idle-анимация пустая | На канал ставится `SetEmptyAnimation` |
| Повторный вызов во время перехода | Игнорируется (флаг `_isRunningState`) |
| Сумма весов вариантов ≤ 0 | Анимация не выбирается, переход отменяется |

---

## UIs

**Namespace:** `Vortex.SpineExtensions.UIs`

### SpineAnimationScrubHandler / SpineSkeletonAnimationScrubHandler

Хэндлер «скраб»: привязывает позицию трека Spine-анимации к значению `FloatData` (0..1). Реализованы парой над общей базой `SpineAnimationScrubHandlerBase<TSkeleton>`, наследующей `DataStorageView<FloatData>` (источник данных — любой `IDataStorage`).

Анимация ставится на канал с `TimeScale = 0` (штатный ход замораживается), а `TrackTime` выставляется руками в `OnDataUpdated`:

```
track.TrackTime = Mathf.Clamp01(Data.Value) * track.Animation.Duration;
```

Spine применяет позу в `LateUpdate`.

| Поле | Тип | Описание |
|------|-----|----------|
| `skeleton` | `TSkeleton` | Целевой скелет |
| `animationName` | `string` (selector) | Анимация на скраб-треке |
| `channel` | `byte` (0..10) | Канал AnimationState |
| `source` | `IDataStorage` (от `DataStorageView`) | Источник `FloatData` |

В `DeInit` трек очищается через `SetEmptyAnimation`.

| Подкласс | Тип скелета |
|----------|-------------|
| `SpineAnimationScrubHandler` | `SkeletonGraphic` (UGUI) |
| `SpineSkeletonAnimationScrubHandler` | `SkeletonAnimation` (MeshRenderer) |

### SpinePauseHandler

`MonoBehaviour`-хэндлер, останавливающий скелет на паузе/загрузке. Поддерживает одновременно `SkeletonGraphic` и `SkeletonAnimation` на одном объекте — оба поля привязываются через `[AutoLink]`.

Механика заморозки различается по типу скелета: `SkeletonGraphic` управляется штатным флагом `freeze`, `SkeletonAnimation` — отключением самого MonoBehaviour (`enabled = false`). Когда компонент выключен, Unity не вызывает у него ни `Update`, ни `LateUpdate`, и `AnimationState` физически не двигается, кто бы что снаружи ни писал в поля.

> `timeScale = 0` и `updateMode = UpdateMode.Nothing` намеренно не используются. В проектах со внешним поллингом Spine-актёров (типичный кейс — Naninovel-character: его update-цикл каждый кадр пишет в `timeScale` нужное себе значение для fast-forward / skip-mode) обе настройки затираются за 1–2 кадра, и скелет продолжает анимироваться. `enabled = false` Unity-механизм поллер обратно включить не может — внешние системы работают через свой Actor-слой, а не через прямой доступ к Spine-компонентам, поэтому ссылку на конкретный MonoBehaviour не держат.

| Поле | Тип | Описание |
|------|-----|----------|
| `spine` | `SkeletonGraphic` | UGUI-скелет (опционально) |
| `spineAnimation` | `SkeletonAnimation` | Mesh-скелет (опционально) |

Реакция на `GameController.OnGameStateChanged`:

| `GameStates` | `spine.freeze` | `spineAnimation.enabled` |
|--------------|----------------|--------------------------|
| `Off`, `Play`, `Win`, `Fail` | `false` | `true` |
| `Loading`, `Paused` | `true` | `false` |

Подписка/отписка — в `OnEnable`/`OnDisable`.

### SpineRandomizationStart

Хэндлер для рассинхрона однотипных анимаций: при `OnEnable` через `TimeController.Accumulate` ставится в очередь вызов, который сдвигает `TrackTime` текущего трека на случайное значение в диапазоне `[0; Animation.Duration]`. Используется, когда на сцене несколько одинаковых скелетов и их фазы нужно развести.

| Поле | Тип | Описание |
|------|-----|----------|
| `skeletonGraphic` | `SkeletonGraphic` | UGUI-скелет (опционально), `[AutoLink]` |
| `skeletonAnimation` | `SkeletonAnimation` | Mesh-скелет (опционально), `[AutoLink]` |
| `channelAnimation` | `int` (0..10) | Канал, на котором сдвигается трек |

Отмена запланированного вызова — в `OnDisable` (`TimeController.RemoveCall(this)`).

### SpineSkinSwitch

`StateItem` для `UIStateSwitcher`: при срабатывании состояния назначает указанный скин скелету.

| Поле | Тип | Описание |
|------|-----|----------|
| `skin` | `string` (selector) | Имя скина из `SkeletonData.Skins` |
| `spine` | `SkeletonGraphic` | Целевой скелет |

В `Set()` вызывается `Skeleton.SetSkin` + `SetSlotsToSetupPose` + `UpdateMesh`. В DropDown инспектора `UIStateSwitcher` пункт регистрируется как **Animator Control → Switch Spine Skin**.

### SpineAnimationSwitch

`StateItem` для `UIStateSwitcher`: при срабатывании состояния запускает указанную анимацию на скелете. Поддерживает `SkeletonGraphic` и `SkeletonAnimation` (взаимоисключающие поля).

| Поле | Тип | Описание |
|------|-----|----------|
| `animationName` | `string` (selector) | Имя анимации из `SkeletonData.Animations`; первым в списке идёт `[NONE]` — очистка канала вместо запуска |
| `spine` | `SkeletonGraphic` | UGUI-скелет (взаимоисключающе с `spineAnimation`) |
| `spineAnimation` | `SkeletonAnimation` | Mesh-скелет (взаимоисключающе с `spine`) |
| `channel` | `int` (0..10) | Канал AnimationState |
| `loop` | `bool` | Зацикливание (по умолчанию `true`) |

В `Set()` на назначенном скелете вызывается `AnimationState.SetAnimation(channel, animationName, loop)`, либо — если выбран `[NONE]` — `SetEmptyAnimation(channel, 0)` (мгновенная очистка канала). `DefaultState()` пуст — на default-состоянии анимация сама не сбрасывается (для сброса задайте отдельное состояние с `[NONE]`). В DropDown инспектора `UIStateSwitcher` пункт регистрируется как **Animator Control → Switch Spine Animation**.

### AnimatorPauseHandler

`MonoBehaviour`-хэндлер «заморозки» Unity-`Animator` (не Spine) по состоянию игры. Цель привязывается через `[AutoLink]`.

| Поле | Тип | Описание |
|------|-----|----------|
| `animator` | `Animator` | Целевой аниматор, `[AutoLink]` |

Реакция на `GameController.OnGameStateChanged`:

| `GameStates` | Действие |
|--------------|----------|
| `Off`, `Play`, `Win`, `Fail` | `UnPause()` — восстановление сохранённого `animator.speed` |
| `Loading`, `Paused` | `Pause()` — сохранение текущей скорости, `animator.speed = 0` |

Подписка — в `OnEnable` (с немедленным вызовом), отписка и `UnPause()` — в `OnDisable`. Методы `Pause`/`UnPause` доступны как Odin-кнопки (`[Button, HorizontalGroup]`).

### MeshRendererOrderSwitch

`StateItem` для `UIStateSwitcher`: при срабатывании состояния выставляет `sortingOrder` для массива `MeshRenderer`, в `DefaultState()` возвращает `0`.

| Поле | Тип | Описание |
|------|-----|----------|
| `order` | `int` (`[Min(1)]`) | Порядок сортировки при активном состоянии |
| `meshRenderers` | `MeshRenderer[]` | Целевые рендереры |

В DropDown инспектора `UIStateSwitcher` пункт регистрируется как **Animator Control → Switch MeshRenderer Order**.

### ActivateOnSpineCompleteHandler — включение объекта по завершении анимации

При включении хэндлера выключает `target`, ждёт первое событие Spine `Complete` на канале `channel` скелета `skeleton` и через `delay` секунд включает `target`. Один раз за включение; таймера-объекта нет — событие скелета плюс отсчёт задержки в `Update`.

| Поле | Тип | Описание |
|------|-----|----------|
| `skeleton` | `Component` (`[ClassFilter(typeof(IHasSkeletonDataAsset))]`) | Скелет Spine (`SkeletonGraphic` / `SkeletonAnimation`), чьё завершение анимации ждём |
| `channel` | `int` (`[Min(0)]`) | Канал (track) |
| `delay` | `float` (`[Min(0)]`) | Задержка после завершения, секунды игрового времени (`Time.deltaTime`, как у скелета); 0 — сразу |
| `target` | `GameObject` | Что включается |

- Хэндлер — единственный, кто управляет активностью `target`: сам выключает его при каждом включении, поэтому объект из пула не начинает цикл включённым.
- Анимацию скелета не запускает — это забота держателя (например, `AnimationChainOnEnableHandler`). Состояние анимации берётся через `SpineCompat` и создаётся при первом обращении, так что подписка работает и до `Awake` скелета.
- Выключение хэндлера до срабатывания отменяет ожидание. Пауза игры задержку не останавливает (как и анимацию Spine).
- Скелет без состояния анимации или пустой `target` — `Debug.LogError` при включении, `target` не включится.

---

## Addressable

**Namespace:** `Vortex.SpineExtensions.Addressable`

Поддержка загрузки Spine-скелетов через Addressables — чтобы тяжёлый `SkeletonDataAsset` (атлас + меши + анимации) не висел в памяти всё время, а подтягивался по требованию.

### AssetReferenceSkeletonDataAsset (`#if ENABLE_ADDRESSABLES`)

Типизированная concrete-обёртка `AssetReferenceT<SkeletonDataAsset>` (встроенной у Addressables нет, как и для `AudioClip`). `[Serializable]`, конструктор от `string guid`. Используется в полях, где скелет линкуется addressable-ссылкой вместо прямой ссылки на `SkeletonDataAsset` — пикер в инспекторе фильтруется по `SkeletonDataAsset`, ассет грузится по требованию.

### SpineReadyGateHandler

`MonoBehaviour`-гейт: держит набор UI-слоёв выключенными, пока скелет не получит свой `skeletonDataAsset` (типичный кейс — скелет грузится addressable-ссылкой асинхронно, и слой нельзя показывать до готовности).

| Поле | Тип | Описание |
|------|-----|----------|
| `skeletonAnimation` | `SkeletonAnimation` | Mesh-скелет (опционально), `[AutoLink]` |
| `skeletonGraphic` | `SkeletonGraphic` | UGUI-скелет (опционально), `[AutoLink]` |
| `targets` | `GameObject[]` | Слои, гейтируемые по готовности скелета |

Жизненный цикл:
- `Awake` — выключает все `targets` (рекомендуется и в редакторе держать их выключенными; есть Editor-кнопка `PreparingForStart` для этого).
- `OnEnable` — ставит `Check` в очередь `TimeController.Accumulate`.
- `Check` — если у назначенного скелета `skeletonDataAsset == null` (ещё не загружен), перепланирует себя на следующий тик; как только данные есть — включает все `targets`.
- `OnDisable` — снимает `TimeController.RemoveCall(this)` и снова выключает `targets`.

> Гейт проверяет **только** появление `skeletonDataAsset`, не отслеживает потерю данных после загрузки. Это вход-гейт, не наблюдатель.

### SpineAnimationLogicBase и asmdef

Сборка `ru.vortex.spine` под коммитом получила ссылки на `Unity.Addressables`, `ru.vortex.unity.assetcachesystem`, `UniTask` (для addressable-загрузки скелетов). Логика самих `TweenLogic`-классов (`SpineAnimationLogicBase` и т. д.) не изменилась — это только подготовка сборки под addressable-подпапку. `defineConstraints: ["USING_SPINE"]` сохранён; addressable-специфичный код дополнительно guard'ится `#if ENABLE_ADDRESSABLES`.

---

## Links

**Namespace:** `Vortex.SpineExtensions.Links`

### SpineAnimationLink — модель ссылки на анимацию

`[Serializable]`-класс: строго данные, удобные для линковки в инспекторе. Запуск по ним делает держатель — код, который читает поля; тип сам ничего не проигрывает.

| Член | Тип | Описание |
|------|-----|----------|
| `Animation` | `string` | Имя анимации скелета; пусто — не задана |
| `Track` | `int` | Трек запуска (≥ 0) |
| `Loop` | `bool` | Запуск в цикле (по умолчанию `false`) |
| `IsEmpty` | `bool` | Анимация не задана |

Конструктор `SpineAnimationLink(animation, track, loop = false)` — для значений по умолчанию в полях.

```csharp
[SerializeField] private SkeletonGraphic spine;

[SerializeField, MasterLink(nameof(spine))]
private SpineAnimationLink idle = new("idle", 0, true);

private void PlayIdle()
{
    if (!idle.IsEmpty)
        spine.AnimationState.SetAnimation(idle.Track, idle.Animation, idle.Loop);
}
```

### MasterLink — связь со скелетом

`[MasterLink("fieldName")]` на поле `SpineAnimationLink`: имя поля того же объекта со ссылкой на скелет — `SkeletonGraphic` или `SkeletonAnimation` (любой компонент с `IAnimationStateComponent` и `IHasSkeletonDataAsset`). Для элемента массива владелец — объект, в котором лежит массив.

### Инспектор (Odin-drawer, только редактор)

Одна строка: анимация | трек | Loop | Play/Stop.

- **С `MasterLink`** — анимация выбирается из анимаций скелета (поисковый попап, `[NONE]` — не задана); кнопка Play / Stop.
- **Без атрибута** — имя анимации текстовым полем, кнопки нет.
- Поле `MasterLink` не найдено или содержит не скелет — ошибка под строкой; пустое поле — не ошибка (выпадашки нет, имя текстом).

Отладочный запуск — только в Play Mode (в редакторе кнопка неактивна):
- **Play** — `SetAnimation` на треке и с циклом из полей, трек запуска запоминается.
- **Stop** — `SetEmptyAnimation` (mix 0) на запомненном треке.
- Stop показывается, пока на запомненном треке стоит именно запущенная из инспектора запись; анимация доиграла сама или её сменил код — снова Play.

Отладка не меняет данные ссылки и в билд не попадает.

### AnimationChain — цепочка «вход → целевая»

Код лежит в подпапке `Links/AnimationChains/`; подпапка — сегмент неймспейса:

| Подпапка | Namespace | Содержимое |
|----------|-----------|-----------|
| `Model` | `Vortex.SpineExtensions.Links.AnimationChains.Model` | `AnimationChain` (+ partial `AnimationChain.SelfCheck.cs`), `AnimationChainEntry` |
| `Controllers` | `Vortex.SpineExtensions.Links.AnimationChains.Controllers` | `AnimationChainController` — методы-расширения `Play` / `PlayInstant` |
| `Handlers` | `Vortex.SpineExtensions.Links.AnimationChains.Handlers` | `AnimationChainOnEnableHandler` — запуск цепочек по `OnEnable` |
| `Editor` | `Vortex.SpineExtensions.Links.AnimationChains.Editor` | `AnimationChainDrawer`, `AnimationChainEntryDrawer` (под `#if UNITY_EDITOR`; своей сборки у папки нет) |

`[Serializable]`-модель перехода к целевой анимации не более чем через одну входящую — на одном канале одного скелета. Скелет и канал модель держит сама: имена выбираются из анимаций этого скелета, опечатки и анимации чужого скелета исключены. Во время игры модель не меняется и состояния выполнения не хранит; запуск — методы-расширения `AnimationChainController`.

| Член | Тип | Описание |
|------|-----|----------|
| `Skeleton` | `Component` | Скелет Spine (`SkeletonGraphic` / `SkeletonAnimation`); поле с `[ClassFilter(typeof(IHasSkeletonDataAsset))]` |
| `Channel` | `int` | Канал (track), `[Min(0)]` |
| `Target` | `string` | Целевая анимация, обязательна |
| `Loop` | `bool` | Цикл целевой (по умолчанию `true`) |
| `DefaultIncoming` | `string` | Вход, если условие не нашлось; пусто — сразу целевая |
| `Entries` | `IReadOnlyList<AnimationChainEntry>` | Условные входы; срабатывает первая совпавшая строка |

`AnimationChainEntry` — строка `{Condition} => {Incoming}`: анимация канала в момент запуска ⇒ анимация входа (пусто — сразу целевая). Пустое условие не срабатывает никогда (ошибка самопроверки). Условие, равное целевой, допустимо.

Конструкторы для значений по умолчанию: `AnimationChain(target, defaultIncoming = "", loop = true, channel = 0)` — скелет назначается только в инспекторе; `AnimationChainEntry(condition, incoming)`.

```csharp
using Vortex.SpineExtensions.Links.AnimationChains.Controllers; // Play / PlayInstant
using Vortex.SpineExtensions.Links.AnimationChains.Model;       // AnimationChain

[SerializeField] private AnimationChain stand = new("idle_stand");

public void StandUp() => stand.Play();        // вход по текущей анимации канала, затем idle_stand
public void StandNow() => stand.PlayInstant(); // сразу idle_stand
```

#### Запуск (`AnimationChainController`)

- **`Play()`** — вход выбирается по текущей записи канала:
  - пустой канал (записи нет или на нём служебная пустая анимация) — вход по умолчанию, строки не просматриваются;
  - иначе — первая строка, чьё условие равно имени текущей анимации (ordinal, пустые условия пропускаются); не нашлась — вход по умолчанию;
  - пустой вход — как `PlayInstant`;
  - иначе вход ставится без цикла (`SetAnimation`, очередь канала сбрасывается), а целевая — в очередь (`AddAnimation`) с задержкой, равной длительности входа. Целевая стартует строго по окончании входа, смешивание по настройкам скелета идёт после — от последнего кадра входа. Штатная задержка 0 запустила бы целевую раньше на время смешивания, и короткий вход «съелся» бы.
- **`PlayInstant()`** — сразу целевая (`SetAnimation`). «Instant» значит «без входа», а не «без смешивания»: смешивание — по настройкам скелета.
- **Текущая запись** — последняя поставленная на канал, даже если ещё смешивается; доигравшая нецикловая анимация, держащая последний кадр, — тоже текущая. Повторный `Play` во время входа ищет в таблице вход прошлого запуска. Чтобы из целевой не проигрывать вход повторно, добавьте строку `{целевая} => [NONE]`.
- **Поставил и отпустил.** Подписок, состояния и отмены нет; методы ничего не возвращают — на события подписывайтесь через сам скелет.

#### Граничные случаи

| Ситуация | Поведение |
|----------|-----------|
| Скелет пуст или уничтожен; у компонента нет состояния анимации (не скелет или данные не загружены); канал < 0; целевая пуста или её нет в скелете; выбранного входа нет в скелете | `Debug.LogError` с причиной, целевой, каналом и именем скелета (контекст лога — скелет); канал не трогается. Держатель цепочке неизвестен — ищется по стеку вызова |
| Данные скелета ещё не назначены или не загружены (например, addressable `SkeletonDataAsset` до готовности) | ошибка «нет состояния анимации», отложенного запуска нет. Ранний вызов (например, из `Awake` другого компонента) при назначенных данных работает: Spine инициализирует скелет при первом обращении к состоянию |
| Внешний `SetAnimation` / `SetEmptyAnimation` / `ClearTrack` до старта целевой | Spine убирает целевую из очереди |
| Внешний `AddAnimation` после возврата из `Play` | встаёт после целевой |
| Обработчик события Spine, разосланного внутри `SetAnimation` входа, сам меняет канал (в том числе `AddAnimation` или вложенный запуск) | целевая не ставится — побеждает вложенный вызов |
| Запуск из обработчика `Start` записи того же канала, который снова ставит ту же анимацию | рассылка событий Spine не завершается (зависание, рост памяти) — ошибка потребителя |
| Скелет выключен | очередь стоит; после включения вход доиграет и начнётся целевая. Прервать переход — забота держателя: перезаписать канал в своём `OnDisable` |
| Очень большой номер канала | верхней границы нет: Spine выделяет массив каналов по номеру и проходит его каждый кадр |

#### AnimationChainOnEnableHandler — запуск по включению

`MonoBehaviour`-держатель списка цепочек `chains`: при каждом `OnEnable` вызывает `Play()` для каждой цепочки в порядке списка. Ошибки конфигурации цепочки пишет в лог контроллер, канал при этом не трогается. Начатый переход при выключении хэндлера не прерывается.

| Поле | Тип | Описание |
|------|-----|----------|
| `chains` | `AnimationChain[]` | Цепочки, запускаемые при включении, в порядке списка |
| `disableOnComplete` | `bool` | Выключить свой GameObject, когда все запущенные цепочки разрешились |

**`disableOnComplete`.** Таймеров нет — только события записей Spine. После `Play()` хэндлер находит на канале запись целевой (в очереди за входом или сразу на канале) и подписывается на её `Complete` и `Dispose`:
- **доиграла** — первый `Complete` записи (у цикловой целевой — конец первого цикла; в том числе если её прервали, но она доиграла во время смешивания);
- **сорвалась** — запись ушла в `Dispose`, не доиграв: убрана из очереди внешним `SetAnimation` / `ClearTrack`, перекрыта следующей цепочкой того же канала, прервана и снята. Сорванная цепочка не ожидается;
- когда ждать больше нечего (все доиграли или сорвались) — `gameObject.SetActive(false)`. Повторное включение объекта запускает цепочки заново.

| Ситуация | Поведение |
|----------|-----------|
| Запуск цепочки не состоялся (ошибка конфигурации, запись канала не изменилась) | цепочка в ожидание не попадает |
| К концу `OnEnable` ждать нечего (ни одна цепочка не запустилась, список пуст или все сорвались уже при запуске следующих) | объект остаётся включённым: во время активации Unity не даёт менять активность, а отложенного выключения нет |
| Объект выключили снаружи до завершения | подписки снимаются в `OnDisable`, ожидание сбрасывается |
| Скелет на том же GameObject | выключится вместе с хэндлером |

- Реализует `ISelfCheck` (только редактор): замечания всех цепочек с путями `chains[i].…` — компонент проверяется обходом «Self Checks» сам.
- Скелет с данными из Addressables, ещё не загруженными на момент `OnEnable`, даст ошибку «нет состояния анимации» без отложенного запуска. Включайте хэндлер после готовности скелета (например, на объекте из `targets` у `SpineReadyGateHandler`).

#### Самопроверка (`ISelfCheck`, только редактор)

`AnimationChain` реализует `ISelfCheck` (partial-файл `Model/AnimationChain.SelfCheck.cs`). Простой сериализуемый класс корнем обхода «Self Checks» не является — держатель добавляет замечания цепочки сам. Тот же метод — источник плашек инспектора.

```csharp
#if UNITY_EDITOR // ISelfCheck, SelfCheckIssue и AddNested существуют только в редакторе
public IReadOnlyList<SelfCheckIssue> SelfCheck()
{
    var issues = new List<SelfCheckIssue>();
    issues.AddNested(nameof(stand), stand);
    return issues;
}
#endif
```

| Случай | Вид | Путь |
|--------|-----|------|
| Скелет пуст или не скелет Spine | `Error` | `skeleton` |
| Данные скелета не назначены или не читаются — имена не проверяются | `NoContext` | `skeleton` |
| Канал < 0 | `Error` | `channel` |
| Целевая пуста | `Error` | `target` |
| Имени нет в скелете | `Error` | `target`, `defaultIncoming`, `entries[i].condition`, `entries[i].incoming` |
| Условие пусто | `Error` | `entries[i].condition` |
| Условие повторяется (срабатывает первая строка) | `Error` на каждом повторе после первого | `entries[i].condition` |

Необязательную незаполненную цепочку в самопроверку держателя не добавляйте: пустые скелет и целевая дадут ошибки.

#### Инспектор (Odin, только редактор)

- Скелет и канал — штатной отрисовкой Odin; строка цели — имя | Loop; вход по умолчанию — выпадашка с `[NONE]`.
- Пары — штатный список Odin, каждая строка `[условие] => [вход]` (у входа — `[NONE]`).
- Имена выбираются из анимаций скелета (поисковый попап); без скелета Spine — текстом. Сохранённое имя, которого нет в скелете, выглядит как заглушка — ошибку показывает плашка.
- Плашки самопроверки: ошибки одним блоком, предупреждения и «нет контекста» — другим.
- Кнопки **Play** / **PlayInstant** — только при назначенном скелете Spine, активны в Play Mode; вызывают те же методы контроллера, данные не меняют, в билд не попадают.
- Нечитаемые данные скелета (например, не переэкспортированный после перехода на Spine 4.3) прерывают отрисовку исключением — редакторский fast-fail.

Общие помощники drawer'ов `SpineAnimationLink` и `AnimationChain` (`internal`, только редактор; лежат в `Links/`, namespace `Vortex.SpineExtensions.Links` — из `AnimationChains` видны без `using`): `SpineSkeletonLookup` — признак «скелет Spine» и владелец свойства с пропуском списков; `SpineAnimationPopup` — выпадашка имён анимаций или текстовое поле.

---

## Effects

**Namespace:** `Vortex.SpineExtensions.Effects` · **Сборка:** `ru.vortex.spine.effects` (ссылки: `ru.vortex.sdk.effectspawn`, `ru.vortex.spine`, `ru.vortex.unity.editortools`, `spine-unity`, `spine-csharp`; `defineConstraints: USING_SPINE`)

### EffectTargetSpineHandler — кость Spine на цели эффекта

Хэндлер префаба эффекта `EffectSpawnSystem`: пока эффект активен, каждый кадр ставит объект кости Spine в мировую позицию цели эффекта (`EffectView.Target`, параметр спауна `effectTarget`). Наследник `EffectTargetFollowerBase` из пакета эффектов: поведение без цели, при потере цели и при ошибке настройки — общее, см. README `EffectSpawnSystem`, раздел «Цель эффекта».

| Поле | Тип | Описание |
|------|-----|----------|
| `effect` | `EffectView` | Эффект, чья цель задаёт позицию; пусто — `EffectView` родителей |
| `bone` | `SkeletonUtilityBone` | Объект кости под внешним управлением |

Кость выводится под внешнее управление средствами spine-unity:
1. На объект скелета (`SkeletonGraphic` / `SkeletonAnimation`) — `SkeletonUtility`; под ним корень костей `SkeletonUtility-SkeletonRoot`.
2. Под корнем — объект с `SkeletonUtilityBone`: имя кости, режим **Override**, включена **позиция** (поворот и масштаб — по задаче).
3. Ссылку на этот объект — в поле `bone` хэндлера.

Скелет берёт позицию кости из объекта в фазе `UpdateLocal`, поверх анимации. Хэндлер выполняется с порядком −1 — раньше компонентов Spine, поэтому кость встаёт на цель в том же кадре. Дальше её подхватывают констрейнты скелета: например, IK, нацеливающий снаряд на кость цели.

Кость не в режиме Override или без позиции — ошибка настройки: лог при включении эффекта, кость в этом цикле не трогается.

### EffectReleaseOnSpineCompleteHandler — конец эффекта по завершении анимации

Первое событие Spine `Complete` на канале `channel` скелета `skeleton` после включения хэндлера возвращает эффект в пул (`EffectView.Release()`). Таймеров нет — только событие скелета. Для эффекта, который заканчивается только так, `EffectView.duration` ставится в 0 (без автозавершения); страховку от «зависшего» эффекта — см. README `EffectSpawnSystem`, раздел «Завершение эффекта компонентами».

| Поле | Тип | Описание |
|------|-----|----------|
| `effect` | `EffectView` | Эффект, который завершается; пусто — `EffectView` родителей |
| `skeleton` | `Component` (`[ClassFilter(typeof(IHasSkeletonDataAsset))]`) | Скелет, чьё завершение анимации заканчивает эффект |
| `channel` | `int` (`[Min(0)]`) | Канал (track) |

- Анимацию скелета не запускает — это забота держателя (например, `AnimationChainOnEnableHandler`: Spine сам проигрывает начальную анимацию только при первой инициализации, эффекту из пула её нужно запускать заново).
- Нет эффекта или у скелета нет состояния анимации — `Debug.LogError` при включении, эффект этим хэндлером не завершается.

Пример последовательного эффекта (префаб `PersephoneAttackBolt`): `cast` играет при спауне; `ActivateOnSpineCompleteHandler` по его концу + 0,1 с включает `slash`; `EffectReleaseOnSpineCompleteHandler` по концу `slash` завершает эффект; страховочный слой `[SafetyTimer]` завершает его, если штатный конец не наступил.

---

## Установка

1. Импортировать Spine Unity Runtime (Esoteric Software).
2. Открыть `Vortex → Configs → SDK Settings` и включить тоггл **`spineExt`**. Символ `USING_SPINE` добавится во все платформы автоматически.
3. После включения сборка `ru.vortex.spine` начнёт компилироваться.

Выключение тоггла снимает символ и отключает SpineExtensions целиком без правок кода.
