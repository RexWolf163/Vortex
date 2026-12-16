# SpineExtensions

Мост между фреймворком Vortex и Spine (Esoteric Software). Содержит подпакеты, использующие `Spine.Unity` напрямую и потому вынесенные за пределы основных слоёв.

## Назначение

- Tween-логика, переключающая состояния скелета синхронно с `TweenerHub` — одиночная и взвешенная случайная
- Скраб Spine-анимации по `FloatData` (привязка трека к параметру 0..1)
- Реакция Spine-скелетов на смену `GameStates` (заморозка на паузе/загрузке)
- Переключение скина скелета через `UIStateSwitcher`
- Переход скелета в анимированное состояние цепочкой анимаций через `UIStateSwitcher` — с учётом исходной анимации канала, колбеками шагов и цепочки (`SpineAnimationSequenceSwitch`)
- Рассинхрон однотипных анимаций (случайный сдвиг по времени трека)
- Модель ссылки на анимацию (`SpineAnimationLink`: имя, трек, цикл) с выбором из скелета и тестовым запуском в инспекторе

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
| UIs | Хэндлеры сцены: скраб-анимация по `FloatData`, заморозка Spine/`Animator` по `GameStates`, рассинхрон, переключатели скина, анимации, цепочки анимаций и порядка `MeshRenderer`, включение объекта по завершении анимации (`ActivateOnSpineCompleteHandler`) |
| Addressable | Addressable-поддержка Spine: типизированная ссылка `AssetReferenceSkeletonDataAsset`, гейт слоёв по готовности скелета `SpineReadyGateHandler` |
| Links | Модель ссылки на анимацию `SpineAnimationLink`, атрибут `MasterLink`, общие редакторские помощники выпадашек; Odin-drawer'ы с выпадашками анимаций и отладочным запуском |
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
| `ru.vortex.unity.app` | `TimeController` (планирование re-roll и рассинхрона), `Timer` (время шага цепочки) |
| `ru.vortex.sdk.game.core` | `GameController`, `GameStates` |
| `ru.vortex.unity.conditionslogic`, `ru.vortex.core.conditionslogic` | `OneShotConditions` — условия входа цепочки анимаций |
| `ru.vortex.system` | базовые абстракции (через ссылку asmdef) |
| `sdk.settings.system` (через `.asmref`) | partial `SdkSettings` + `[DefineSymbol]` |
| `Unity.Addressables` | `AssetReferenceT<SkeletonDataAsset>` (подпапка `Addressable/`, под `#if ENABLE_ADDRESSABLES`) |
| `ru.vortex.unity.assetcachesystem` | загрузка addressable-скелетов через `AssetCache` (опционально) |
| `UniTask` | асинхронная загрузка addressable-ассетов |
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

### SpineAnimationSequenceSwitch

`StateItem` для `UIStateSwitcher`: переводит скелет в анимированное состояние цепочкой анимаций с учётом исходного состояния канала. Целевое состояние — последний шаг списка. В DropDown инспектора `UIStateSwitcher` пункт регистрируется как **Animator Control → Spine Animation Sequence**.

| Поле | Тип | Описание |
|------|-----|----------|
| `spine` | `SkeletonGraphic` | UGUI-скелет (взаимоисключающе с `spineAnimation`; если заданы оба, цепочка идёт на `spine`) |
| `spineAnimation` | `SkeletonAnimation` | Mesh-скелет |
| `steps` | `SpineSequenceStep[]` | Шаги по порядку |
| `loopLast` | `bool` | Последний шаг в цикле (по умолчанию); выключено — застывает на последнем кадре |
| `onSequenceComplete` | `UnityEvent` | *Дополнительно.* Колбек завершения цепочки |
| `channel` | `int` (0..10) | *Дополнительно.* Канал AnimationState |
| `waitCycleEnd` | `bool` | *Дополнительно.* Первый шаг — в очередь за концом текущего цикла канала (смешивание заканчивается на конце цикла); выключено — сразу |
| `conditions` | `OneShotConditions` | *Дополнительно.* Условия входа; проверяются один раз в `Set()` |

`SpineSequenceStep` — шаг цепочки:

| Поле | Тип | Описание |
|------|-----|----------|
| `animation` | `string` (selector) | Анимация шага, выбор из анимаций скелета |
| `duration` | `float` (≥ 0) | Время шага. `0` — до конца анимации по событию Spine `Complete` (у последнего шага — конец первого цикла). Больше 0 — столько секунд от старта шага по `Timer`; на паузе игры (`GameStates.Paused`) отсчёт заморожен |
| `onComplete` | `UnityEvent` | Колбек завершения шага |

**`Set()`:**
1. Условия входа не выполнены — ничего, колбеков нет.
2. Ошибка настройки (нет шагов, скелета, состояния анимации или анимации шага в скелете) — `Debug.LogError`, канал не трогается.
3. На канале уже стоит последняя анимация списка (сравнение по имени, флаг цикла не учитывается) — ранний выход: очередь канала за ней снимается, `onSequenceComplete` вызывается в конце кадра (вне переключения свитчера).
4. Иначе шаги проигрываются по очереди (`SetAnimation`; первый шаг с `waitCycleEnd` — `AddAnimation` за текущей записью). По окончании шага ставится следующий и вызывается `onComplete` завершённого; по окончании последнего — его `onComplete` и `onSequenceComplete`.

**Поведение:**
- Окончание шага по событию `Complete` обрабатывается в ближайшем `LateUpdate` `TimeController` (`TimeController.Accumulate`; Spine обновляется в `Update`, так что обычно это тот же кадр): колбеки не вызываются внутри рассылки событий Spine, шаг с анимацией нулевой длины не завершается в той же рассылке, где поставлен.
- Срыв: на записи текущего шага пришёл `Interrupt` (на канал поставили чужую анимацию) или `Dispose` (запись снята, `ClearTrack`) — цепочка отменяется молча, дальнейших колбеков нет.
- `DefaultState()` и `Dispose()` отменяют цепочку (подписки, таймер, отложенные вызовы); шаг, ещё ждущий в очереди Spine (`waitCycleEnd`), снимается из очереди. Играющую анимацию канала не трогают — её задаёт следующее состояние.
- Если `onComplete` последнего шага отменил цепочку (например, переключил свитчер), `onSequenceComplete` не вызывается.
- Вне Play Mode `Set()` сразу ставит последний шаг (предпросмотр позы), без условий и колбеков.
- `Clone()` (дублирование состояния в редакторе) условия не копирует: их элементы — `[SerializeReference]`.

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
- Анимацию скелета не запускает — это забота держателя. Состояние анимации берётся через `SpineCompat` и создаётся при первом обращении, так что подписка работает и до `Awake` скелета.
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

Помощники drawer'а (`internal`, только редактор; лежат в `Links/`): `SpineSkeletonLookup` — признак «скелет Spine» и владелец свойства с пропуском списков; `SpineAnimationPopup` — выпадашка имён анимаций или текстовое поле.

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

- Анимацию скелета не запускает — это забота держателя (Spine сам проигрывает начальную анимацию только при первой инициализации, эффекту из пула её нужно запускать заново).
- Нет эффекта или у скелета нет состояния анимации — `Debug.LogError` при включении, эффект этим хэндлером не завершается.

Пример последовательного эффекта (префаб `PersephoneAttackBolt`): `cast` играет при спауне; `ActivateOnSpineCompleteHandler` по его концу + 0,1 с включает `slash`; `EffectReleaseOnSpineCompleteHandler` по концу `slash` завершает эффект; страховочный слой `[SafetyTimer]` завершает его, если штатный конец не наступил.

---

## Установка

1. Импортировать Spine Unity Runtime (Esoteric Software).
2. Открыть `Vortex → Configs → SDK Settings` и включить тоггл **`spineExt`**. Символ `USING_SPINE` добавится во все платформы автоматически.
3. После включения сборка `ru.vortex.spine` начнёт компилироваться.

Выключение тоггла снимает символ и отключает SpineExtensions целиком без правок кода.
