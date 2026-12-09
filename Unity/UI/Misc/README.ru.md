# UI Misc

**Namespace:** `Vortex.Unity.UI.Misc`
**Сборка:** `ru.vortex.unity.ui.misc`

## Назначение

Утилитарные UI-компоненты общего назначения: расширенная кнопка, счётчики, слайдер с анимацией, контейнер данных, вспомогательные MonoBehaviour.

---

## Компоненты

### AdvancedButton

Расширенная кнопка с режимами клика, визуальными состояниями и корректной работой внутри `ScrollRect`. Реализует `IPointerEnterHandler`, `IPointerExitHandler`, `IPointerDownHandler`, `IPointerUpHandler`, `IPointerClickHandler`.

Визуальные состояния (через `UIStateSwitcher`): Free, Hover, Pressed.

| Режим клика | Где обрабатывается | Защита от scroll-drag |
|---|---|---|
| `OnTap` | `OnPointerDown` (мгновенный отклик) | нет (по дизайну — клик до движения) |
| `OnUpInBorders` | `OnPointerClick` (release над тем же объектом) | ✅ автоматически (Unity не вызовет `OnPointerClick`, если EventSystem распознала жест как drag) |
| `OnUpAnywhere` | `OnPointerUp` (любой release на этом объекте) | нет (по контракту режима — release где угодно) |
| `OnClick` | `OnPointerClick` + проверка времени `< TimeForClickMs (200мс)` | ✅ автоматически |

`OnUpInBorders` и `OnClick` идут через канонический `IPointerClickHandler` Unity: EventSystem сама определяет, что это клик, а не drag, по превышению `EventSystem.pixelDragThreshold`. Если кнопка лежит в `ScrollRect`, при скролле родитель получит drag, и `OnPointerClick` на кнопке не вызовется — клик корректно подавится без таймеров и собственных порогов.

Если нужен собственный порог дистанции — выставляется глобально через `EventSystem.current.pixelDragThreshold` (Unity-настройка, влияет на всё UGUI).

**Фильтр кнопки указателя.** Кнопка принимает только ЛКМ и ПКМ — `ClickButton.Left` / `ClickButton.Right` (кнопка определяется по `PointerEventData.button`), и из них — отмеченные в поле `buttons` (`ClickButtonMask`, мультивыбор, по умолчанию обе; проверка — `Accepts(ClickButton)`). События остальных кнопок (СКМ и т.п.) и неотмеченных игнорируются целиком: ни визуала, ни клика. Фильтр действует и на программное нажатие: `Press(ClickButton)` неотмеченной кнопкой — ничего, `Press()` (ЛКМ) при снятом `Left` — тоже, поэтому хоткеи (`InputActionHandler`, `KeyboardHandler`) такую кнопку не нажмут. Действие, привязанное к неотмеченной кнопке (`AddOnClick(action, button)` — через него привязывают `UIComponentButton` и `SetActionComponent`), подписывается, но не сработает, пока кнопку не отметят: при привязке — `Debug.LogWarning`. `onClick[]` из инспектора не проверяется.

| Кнопка указателя | Клик | Виртуальный курсор (`VirtualCursorInputModule`) |
|---|---|---|
| ЛКМ (`ClickButton.Left`) | `OnClick` + `onClick[]` | `PointerAction.BaseClick`; Submit фокус-навигации |
| ПКМ (`ClickButton.Right`) | `OnAltClick` | `PointerAction.ContextClick` |
| СКМ и прочие | — (игнор) | `PointerAction.AltClick` |

Режим фиксации клика общий для обеих кнопок. Нажатие отслеживается по каждой кнопке отдельно; визуал Pressed — пока зажата хотя бы одна. `OnPressed` / `OnReleased` — нажатие и отпускание любой принимаемой кнопки.

Events (Action): `OnClick` (ЛКМ), `OnAltClick` (ПКМ), `OnPressed`, `OnReleased`, `OnHover`, `OnExit`.
UnityEvents (массивы): `onClick[]` (ЛКМ), `onHover[]`, `onExit[]`.
Внешнее управление: `Press()` / `Release()` — ЛКМ, перегрузки `Press(ClickButton)` / `Release(ClickButton)` — выбранной кнопкой (с учётом фильтра `buttons`); `Accepts(ClickButton)` — учитывает ли кнопка эту кнопку указателя; `AddOnClick(UnityAction)` / `RemoveOnClick(UnityAction)` — клик ЛКМ, перегрузки `AddOnClick(UnityAction, ClickButton)` / `RemoveOnClick(UnityAction, ClickButton)` — клик выбранной кнопки (ПКМ — `OnAltClick`).

Особенности:
- `OnPointerEnter` сохраняет визуал Pressed, если кнопка ещё прижата (сценарий «нажали → увели за пределы → вернули обратно»).
- `AddOnClick` идемпотентен по паре «действие + кнопка»: повторная подписка того же `UnityAction` на ту же кнопку игнорируется (`_wrappedActions`-словарь), `RemoveOnClick` корректно снимет wrapper. Одно действие можно подписать на обе кнопки.
- Внешний `Press()`/`Release()` работает в режиме `OnClick`: смещение считается нулевым, проверка времени остаётся. `Release()` идемпотентен — no-op, если эта кнопка не была нажата.
- `OnEnable` сбрасывает флаги нажатия всех кнопок, вызывает `uiStateSwitcher.ResetStates()` и переводит визуал в `Free`. Это исключает ситуацию «кнопку выключили во время удержания → при следующем включении она снова показывает Pressed». `OnDisable` лишь сбрасывает `_inBorders`, реальная инициализация состояния происходит в `OnEnable`.

### ClickButton

Enum кнопки указателя для клика `AdvancedButton` и привязки действий (`UIComponentButton`, `SetActionComponent`): `Left` (ЛКМ → `OnClick`), `Right` (ПКМ → `OnAltClick`). Расширяемый: новая кнопка — новое значение, её бит в `ClickButtonMask` и её обработка в `AdvancedButton`.

### ClickButtonMask

`[Flags]`-набор кнопок указателя — фильтр `AdvancedButton.buttons`: `None`, `Left`, `Right`; бит значения — `1 << (int)ClickButton`.

### DataStorage

Универсальный контейнер данных. Реализует `IDataStorage : IDataSource`. FIFO-поиск по типу.

```csharp
storage.SetData(myModel);                    // полная замена всех данных → OnUpdateLink
storage.SetData(new[] { a, b });             // полная замена набором       → OnUpdateLink
storage.AddData(extraData);                  // добавление/замена по типу    → OnUpdateLink не вызывается
var model = storage.GetData<MyModel>();      // поиск по типу
storage.OnUpdateLink += ReBindAll;           // переподцепить все ссылки
```

`OnUpdateLink` — link-level: вызывается только при полной замене содержимого (`SetData`), которая инвалидирует ранее полученные через `GetData<T>()` ссылки. `AddData` не инвоцирует событие, поскольку существующие ссылки остаются валидными.

**Точки расширения для наследников:**
- `Data` (`protected`) — прямой доступ к внутреннему списку из подклассов. Использовать осторожно: запись мимо `SetData`/`AddData` не инвоцирует `OnUpdateLink`.
- `dataSwitcher` (`protected`) — управление визуальным состоянием из подкласса.
- `OnEnable()` / `OnDisable()` (`virtual`) — переопределяются в наследниках для подключения дополнительной логики (например, реактивного слоя). Используется, в частности, `DataStorageTransport` (`AssetCacheSystem`), который грузит префаб по addressable-ссылке в `OnEnable` и освобождает в `OnDisable`.

### DataCapturer

Late-binding мост: `MonoBehaviour`-источник + имя реактивного свойства → `IDataStorage`. Реализует `IDataStorage : IDataSource`. Конфигурируется в инспекторе; в редакторе выпадающий список свойств собирается через рефлексию по типу `IReactiveData` (включая `IntData`/`BoolData`/`FloatData`/любых наследников `ReactiveValue<T>`).

```csharp
// На префабе:
//   source   = ссылка на любой MonoBehaviour-источник
//   property = имя свойства (выбирается через ValueSelector с фильтром IReactiveData)

// Потребитель (Pool-итем, generic-handler и т.п.):
capturer.OnUpdateLink += () =>
{
    var data = capturer.GetData<IntData>();  // ссылка на ReactiveValue
    data.OnUpdate += v => UpdateView(v);     // подписка на value-level
};
```

Жизненный цикл:
- `Awake` — кеширует `PropertyInfo`. При отсутствии свойства логирует ошибку, выключает компонент (`enabled = false`) и не подписывается на источник.
- Если источник реализует `IDataSource`, подписывается на его `OnUpdateLink` для отслеживания пересоздания реактивных полей.
- `Start` — первый `RefreshLink()` после всех `Awake` сцены, потребители успевают подписаться.
- `RefreshLink` сравнивает новую и старую ссылки через `ReferenceEquals` и инвоцирует `OnUpdateLink` только при реальной смене ссылки.
- `OnDestroy` — отписка от источника, зануление кеша.

Ниша: связки, которые нельзя зашить через `[UIComponentLink]` (атрибутная привязка в коде виджета) — например, generic Pool-итемы, виджеты-шаблоны, сборка связки в инспекторе на префабе. Источник всегда `MonoBehaviour` — для `ScriptableObject`-настроек/пресетов используется прямая `[SerializeField]`-ссылка, не `DataCapturer`.

### CounterViewBase&lt;T&gt; (abstract)

Базовый компонент для отображения счётчика с минимумом/максимумом/текущим значением, набором слайдеров, пульсацией и пороговыми визуальными состояниями. Извлечение чисел из модели и подписка на её реактивные поля — на подклассе; база берёт на себя lifecycle, рендер и переключение состояний.

Наследник реализует:
- `int GetValue()` — текущее значение
- `int GetMinValue()` — минимум диапазона
- `int GetMaxValue()` — максимум диапазона
- `void Init()` — подписка на реактивные поля `Data`
- `void DeInit()` — симметричная отписка (должна быть идемпотентной: `-= handler` на пустом event — no-op, а обращения к внутренней ссылке на модель — под null-guard, потому что `DeInit` может быть вызван до первого `Init`)

Доступ к модели через `protected T Data`. Ссылка автоматически переустанавливается базой при `UpdateLink` (при полной смене содержимого storage'а).

**Lifecycle:**
- `OnEnable` → подписка на `IDataStorage.OnUpdateLink` + `switcher.Set(Empty)` + однократный `UpdateLink()` для первичной инициализации.
- `UpdateLink` (внутренний) при каждом сигнале от storage: `DeInit()` → перезабор `Data` → null-guard → синхронизация кэша значения → `Init()` → refresh всех блоков (min/max/value/switcher/sliders). Единый путь и для первого enable, и для последующих re-link'ов — подписки подкласса переезжают на актуальную модель без утечек.
- `OnDisable` → отписка от `OnUpdateLink` + `DeInit()`.

Поля инспектора (все опциональные — компонент работает с любым подмножеством):

| Группа | Поле | Что делает |
|---|---|---|
| Source | `sourceValue` | `IDataStorage` (через `ClassFilter`+`AutoLink`) — источник модели данных |
| Min Value UI | `min` (UIComponent), `patternMin = "{0}"` | Текстовый виджет минимума и его паттерн форматирования |
| Max Value UI | `max` (UIComponent), `patternMax = "{0}"` | Текстовый виджет максимума |
| Current Value UI | `value` (UIComponent), `patternValue = "{2} < {0} < {1}"` | Текстовый виджет текущего значения. Получает три аргумента: `{0}` = value, `{1}` = max, `{2}` = min |
| — | `sliders` (`SliderView[]`) | Массив анимированных слайдеров — каждый обновляется теми же (value, max, min) |
| — | `tweenPulsation` (TweenerHub) | Pulse-анимация на изменение значения |
| — | `switcher` (UIStateSwitcher по enum `CounterStates`) | Пороговые визуальные состояния |
| Анимации | `onUp` / `onDown` | Анимировать при росте / убывании значения |

Пороги `CounterStates` (по проценту заполнения диапазона):

| Состояние | Условие |
|---|---|
| `Empty` | `value == minValue` |
| `Less20` | < 20% диапазона |
| `Less50` | < 50% |
| `Less80` | < 80% |
| `Less100` | ≥ 80% и < `maxValue` |
| `Fill` | `value == maxValue` |

API наследника:
- `UpdateValue()` / `UpdateMinValue()` / `UpdateMaxValue()` — подкласс дёргает эти методы из своей подписки на реактивное поле, чтобы протолкнуть refresh соответствующего блока UI.

### CounterViewAdvanced

Автономный компонент под типовой сценарий «три отдельных `IDataStorage`, в каждом лежит `IntData`». **Не наследник** `CounterViewBase<T>` — независимая реализация того же UI-поведения (те же пороги `CounterStates`, тот же pulse-tween, те же format-паттерны) с тремя раздельными источниками, самостоятельно подписывающимися на `IntData.OnUpdate` для value/min/max.

Особенности vs. `CounterViewBase<T>`:
- Три источника вместо одного (`sourceValue` / `sourceMin` / `sourceMax`) — удобно, когда min/max живут в отдельных моделях или свойствах.
- Один `SliderView` вместо массива.
- Не требует подкласса — работает out-of-the-box, если данные представлены как `IntData`.
- Ограничен `IntData` — для доменной модели с не-int полями или произвольным вычислением значений использовать `CounterViewBase<T>` с подклассом.

### SliderView

Анимированный Slider через `AsyncTween`.

```csharp
sliderView.Set(0.75f, 1f);   // value, max
```

| Поле | Тип | Описание |
|------|-----|----------|
| `slider` | `Slider` | Целевой слайдер |
| `delay` | `float` | Задержка перед анимацией (`[Range(0, 3)]`) |
| `duration` | `float` | Длительность анимации (0..1 сек) |
| `ease` | `EaseType` | Тип easing |

Пропускает обновление если value и max не изменились.

### SliderStepHandler

Пошаговое изменение слайдера: публичные `Up()` / `Down()` сдвигают значение на шаг `step` — долю диапазона или единицы значения, по `mode`. Вызываются из UnityEvent — кнопок, `InputActionHandler` (например, на скролл или клавиши слоя, включаемого по ховеру слайдера) и т.п.

| Поле | Тип | Описание |
|------|-----|----------|
| `slider` | `Slider` | Целевой слайдер (`[AutoLink]`) |
| `mode` | `StepMode` | В чём задан шаг: `RangeShare` — доля диапазона (`normalizedValue ± step`), `Value` — единицы значения (`value ± step`). По умолчанию `RangeShare` |
| `step` | `float` | Шаг за один вызов, `[Min(0)]`. По умолчанию 0.1 (с `RangeShare` — 10% диапазона) |

Значение выставляется через сам слайдер: границы `minValue`/`maxValue`, `wholeNumbers` и `onValueChanged` работают как при перетаскивании — изменение подхватывают настройки и откат (`RollbackControl`). При `wholeNumbers` шаг меньше единицы значения округляется — `Up`/`Down` могут не сдвинуть значение. На границе диапазона слайдер клампит значение; не изменилось — `onValueChanged` нет.

### PointerEventsHandler

Раздельное чтение UGUI-событий указателя в UnityEvent'ы — для случаев, где нужны отдельные нажатие и отпускание (удержание): у `Button` и `AdvancedButton` в инспекторе есть только клик. Нужен raycast-target `Graphic` на объекте или его детях.

| Поле | Событие |
|------|---------|
| `onPointerDown` | Нажатие над объектом |
| `onPointerUp` | Отпускание после нажатия на объекте — где бы ни был указатель |
| `onPointerClick` | Клик: нажатие и отпускание над объектом, без drag |
| `onPointerEnter` | Указатель вошёл на объект |
| `onPointerExit` | Указатель ушёл с объекта |

Кнопка указателя не фильтруется — события приходят от любой (ЛКМ/ПКМ/СКМ, тач).

Можно ставить на объект с `AdvancedButton`: UGUI отдаёт событие всем обработчикам первого объекта по иерархии — кнопка ведёт свой визуал и клик, хэндлер отдаёт раздельные нажатие и отпускание. Если объект выключили во время удержания, `onPointerUp` не придёт (UGUI не шлёт Up выключенному объекту).

### AutoRectSetter

Автонастройка RectTransform через Inspector. `[ExecuteAlways]` — работает и в Editor, и в Play.

Настраиваемые параметры (каждый включается toggle):
- Borders (left, top, right, bottom, posZ)
- Anchors (anchorMin, anchorMax)
- Pivot
- Rotation (localEulerAngles)

`Apply()` — применить настройки. `ReadFromCurrent()` — захватить текущие значения RectTransform.

### RawImageAspectHandler

Выставляет `AspectRatioFitter.aspectRatio` по пропорциям текстуры `RawImage`: ширина / высота показываемой области с учётом `uvRect`. Режим вписывания (`aspectMode`) задаётся на самом фиттере. `[ExecuteAlways]` — работает и в Editor, и в Play.

| Поле | Тип | Описание |
|------|-----|----------|
| `rawImage` | `RawImage` | Источник текстуры (`[AutoLink]`) |
| `fitter` | `AspectRatioFitter` | Целевой фиттер (`[AutoLink]`) |

Пересчёт — на `OnEnable` и по событиям графики `RawImage`: смена текстуры (`RegisterDirtyMaterialCallback`) и смена `uvRect` (`RegisterDirtyVerticesCallback`); опроса каждый кадр нет — подходит для текстур, назначаемых из кода (превью сейва в слоте и т.п.). Пропорция пишется, только если изменилась. `Refresh()` — пересчитать вручную.

### EnableDelayForChild

Отложенная активация дочерних объектов.

| Поле | Тип | Описание |
|------|-----|----------|
| `delay` | `float` | Задержка (0..10 сек) |

`Awake` — деактивирует всех детей. `OnEnable` — планирует активацию через `TimeController.Call()`. `OnDisable` — деактивирует. Помечен `[ExecuteInEditMode]`: в эдиторе вне Play-режима активация детей происходит мгновенно (без задержки) — для превью раскладки.

### ScrollRectResetHandler

Сброс `ScrollRect` в начальную позицию (`normalizedPosition = Vector2.one`) при `Start`.

### LoaderWaitingHandler

Хэндлер «не показывать UI, пока не догрузятся ресурсы». Принимает массив `MonoBehaviour[]`-объектов (в инспекторе фильтруется атрибутом `[ClassFilter(typeof(INeedDelay))]`) и `UIStateSwitcher`, привязанный к enum `DelayedState` (`Waiting`, `Ready`).

Внутри использует `DelayedObserver` (`Vortex.Core.System.Models`) — ждёт готовности всех `INeedDelay`. По завершении переключает состояние в `Ready`. На каждую ошибку пишет `Debug.LogError` с типом упавшего источника.

```
OnEnable
  ├── stateSwitcher.Set(Waiting)
  └── new DelayedObserver(delayed, OnReady, OnError, callOnError)
       ├── OnReady → stateSwitcher.Set(Ready)
       └── OnError → Debug.LogError("[LoaderWaitingHandler] loading failed for {Type}")

OnDisable
  └── observer.Dispose()
```

Параметры:
- `delayed` (`MonoBehaviour[]` + `ClassFilter`) — компоненты-источники задержки. В инспектор можно положить только объекты, реализующие `INeedDelay`.
- `callOnError` (`bool`, по умолчанию `true`) — при `true` `Ready` поднимется даже после ошибок; при `false` состояние останется `Waiting` навсегда при первой же ошибке.
- `stateSwitcher` (`UIStateSwitcher`) — должен быть сконфигурирован под enum `DelayedState`.

Типичное использование: укладывается рядом с UI-блоком, который зависит от Spine/Audio/Addressable-загрузок. На время ожидания UI скрыт/заменён лоадером, после готовности — раскрывается.

### Bool2StateSwitcherHandler / Int2StateSwitcherHandler

Гонят `UIStateSwitcher` по реактивному значению из связанного `IDataStorage` (потребители, логику не содержат).

- **`Bool2StateSwitcherHandler`** — по `BoolData`: `true` → `SwitcherState.On`, `false` → `Off`. Свитчер конфигурируется под enum `SwitcherState`.
- **`Int2StateSwitcherHandler`** — по `IntData`: номер состояния = `IntData.Value` (свитчер без enum-привязки, любой номер).

Оба: источник — `storage` (`MonoBehaviour` + `[ClassFilter(typeof(IDataStorage))]` + `[AutoLink]`). Переподключаются по `OnUpdateLink` и реагируют на `OnUpdateData` (данные могут прийти, например, через `DataStorageTransport`). Подписка/relink в `OnEnable`, отписка в `OnDisable`. Отсутствие `IDataStorage`/`UIStateSwitcher` — `LogError`.

### Bool2ActiveHandler

Включает и выключает слой по `BoolData` из связанного `IDataStorage`: `true` — слой включён, `false` — выключен. Облегчённый вариант `Bool2StateSwitcherHandler` без свитчера. Пример — слой «в фокусе» у элемента карусели (`CarouselSystem/`).

| Поле | Описание |
|---|---|
| `storage` | Источник `BoolData` (`MonoBehaviour` + `[ClassFilter(typeof(IDataStorage))]` + `[AutoLink]`) |
| `layer` | Слой — отдельный `GameObject`, не сам объект хэндлера и не его предок |

Жизненный цикл — как у `Bool2StateSwitcherHandler`. Слой — сам хэндлер или его предок (выключив себя, хэндлер не включится обратно), слой не задан или нет `IDataStorage` — `LogError`, хэндлер не подписывается. Пока данных нет, слой остаётся как есть. Инверсии нет.

### DropDown

Компонент выпадающего списка. Состоит из четырёх классов:

- `DropDownComponent` — контроллер: toggle open/close, конфигурация через `SetList(texts, callback, value)`. Поддержка сортировки (`sorting`), `UnityEvent<int> onSelected`, `closeOnSelected`, `scrollSensitivity`, перебор `Prev`/`Next` с флагом `cyclic`. При сортировке строит прямую (`_map`) и обратную (`_mapBack`) карту индексов сортированного → оригинального порядка. Позиция списка перевыставляется на **каждый** открыв (по точке привязки под текущее направление), а не кешируется от первого — список не отстаёт от сдвинувшейся кнопки.
- `DropDownList` — Pool-based список, scroll-позиционирование к выбранному элементу через `ScrollRect.normalizedPosition` (сброс выполняется и на повторном открытии с тем же составом, а не только через `OnEnable` от `SetActive`). Кеширует хэш текстов (`string.Join`) — при том же составе обновляет только `Current` и скролл, не пересоздавая пул. Поле `directionSwitcher` (`UIStateSwitcher`) переключает визуальное состояние под направление раскрытия.
- `DropDownItem` — элемент списка. Получает `DropDownListModel` и `IntData` (индекс) через `IDataStorage`. Визуально выделяет текущий элемент через `UIComponent.SetSwitcher(SwitcherState.On/Off)`. Подписывается на `OnUpdateData` для обновления. `IsSelected` — пункт выбран (читает, например, `FocusDropDownSelected` из VirtualCursorSystem; название — с расчётом на будущий мультивыбор).
- `DropDownListModel` — `IReactiveData` модель: callbacks (select, close), тексты, текущий выбор, `closeOnSelected`, `ScrollSensitivity`. `Dispose()` очищает подписчиков.

**Направление раскрытия (`DropDownDirection`).** Enum `{ RightDown, RightTop, LeftDown, LeftTop }` (горизонталь + вертикаль; порядок значений = порядок состояний свитчера, RightDown = 0 … LeftTop = 3). По умолчанию — `RightDown` (справа-вниз). Флаг `autoOrientation` включает автоопределение: экранная позиция базовой точки `target` (через `RectTransformUtility.WorldToScreenPoint`, камера канваса; для Overlay — `null`) сравнивается с центром экрана — кнопка левее центра раскрывает список вправо, выше центра — вниз (и наоборот), чтобы он уходил к центру, а не за край. При включённом флаге в инспекторе (Odin `[ShowIf]`) появляются три доп-точки привязки `targetRightTop` / `targetLeftDown` / `targetLeftTop`; отсутствующая точка фолбечится на обязательную `target` (RightDown). Вычисленное направление уходит в `DropDownList.Set(...)`, где `directionSwitcher` принимает соответствующее состояние; поле помечено `[StateSwitcher(typeof(DropDownDirection))]` — в инспекторе состояния свитчера подписываются значениями enum (RightDown = 0 … LeftTop = 3).

**Перебор без раскрытия (`Prev` / `Next`).** Публичные методы сдвигают выбор на одну позицию — для списков, которые листают стрелками или геймпадом вместо раскрытия. Шаг идёт по **видимому** порядку: сдвигается номер в сортированном списке, то есть в том порядке, в каком пункты стоят в раскрытом списке; при выключенной `sorting` видимый и исходный порядки совпадают. Дальше работает обычный `Select(...)` — индекс приводится к исходному через `_mapBack`, вызываются `_callback`, `onSelected` и `OnValueSelected`, обновляется текст на кнопке; список, раскрытый в этот момент, переподхватывает новое выделение. Флаг `cyclic` задаёт поведение на границах: включён — с последнего пункта шаг вперёд уводит на первый (и наоборот), выключен — шаг не делается вовсе, без вызова колбэков. Вызов до инициализации сам прогоняет `SetList(dataList, null)` — так же, как это делает `OpenList`.

API:
```csharp
dropDown.SetList(texts, OnSelect, currentValue);  // конфигурация
dropDown.SetValue(3);                              // программное переключение
dropDown.Next();                                   // шаг по видимому порядку
dropDown.Prev();
int idx = dropDown.GetValue();                     // оригинальный индекс
string text = dropDown.GetValueItem();             // текст выбранного
```

Callback `Select()` всегда возвращает оригинальный (не сортированный) индекс через `_mapBack`.

Список инстанцируется в `Canvas` при первом открытии, при закрытии деактивируется, при уничтожении контроллера — уничтожается.

---

## Зависимости

| Зависимость | Назначение |
|-------------|-----------|
| `Vortex.Unity.UI.StateSwitcher` | `UIStateSwitcher` — визуальные состояния `AdvancedButton` |
| `Vortex.Unity.UI.TweenerSystem.UniTaskTweener` | `AsyncTween`, `EaseType` — анимация `SliderView` |
| `Vortex.Unity.AppSystem` | `TimeController` — отложенные вызовы |
| `Vortex.Core.System` | `IDataSource`, `IDataStorage`, `IReactiveData` |
| `Vortex.Core.Extensions.ReactiveValues` | `ReactiveValue<T>`, `IntData`, `BoolData`, `FloatData` — фильтр свойств `DataCapturer` |
| `Vortex.Core.Extensions` | `ActionExt.Fire()` |
| Sirenix Odin Inspector | `ValueSelector`, `FoldoutGroup` — UX `DataCapturer` |
| TextMeshPro | TMP в `CounterView` |

---

## Граничные случаи

| Ситуация | Поведение |
|----------|-----------|
| `AdvancedButton.OnClick` в режиме `OnClick`/`OnUpInBorders` внутри `ScrollRect` | При скролле `OnPointerClick` не вызывается — клик подавляется автоматически |
| `AdvancedButton.OnClick` в режиме `OnUpAnywhere` внутри `ScrollRect` | Срабатывает на любой release (по контракту режима, без защиты от drag) |
| `AdvancedButton.Press()` / `Release()` извне | Работает без pointer-событий (ЛКМ; с `ClickButton` — выбранной кнопкой); в режиме `OnClick` смещение считается нулевым, проверка времени применяется |
| `AdvancedButton.AddOnClick(action)` повторно с тем же `action` и той же кнопкой | Игнорируется (идемпотентно); `RemoveOnClick` всё равно снимет wrapper |
| `AdvancedButton`: нажатие СКМ (или другой кнопкой, кроме ЛКМ/ПКМ) | Игнорируется: ни визуала Pressed, ни клика, ни `OnPressed`/`OnReleased` |
| `AdvancedButton`: нажатие кнопкой, снятой в `buttons` (указателем или `Press`) | Игнорируется так же, как СКМ |
| `AdvancedButton.AddOnClick(action, button)` с кнопкой, снятой в `buttons` | Действие подписано, но не срабатывает; `Debug.LogWarning` при привязке |
| `AdvancedButton`: старый префаб без поля `buttons` | Значение по умолчанию — обе кнопки, поведение не меняется |
| `AdvancedButton`: клик ПКМ | `OnAltClick`; `OnClick` и `onClick[]` не вызываются |
| `AdvancedButton.OnPointerEnter` после exit с зажатой кнопкой | Визуал возвращается в Pressed, не в Hover |
| `CounterViewBase.OnEnable` при пустом источнике | NRE на `StorageValue.OnUpdateLink += ...` (fail-fast) |
| `DataStorage.GetData<T>()` — тип не найден | Возвращает `null` |
| `DataStorage.AddData()` — добавление | `OnUpdateLink` не вызывается (link-level не нарушен) |
| `DataCapturer` — свойство переименовано или отсутствует | `Debug.LogError` + `enabled = false`; `Start`/`RefreshLink` не выполняются |
| `DataCapturer` — источник реализует `IDataSource` | Подписка на `OnUpdateLink` источника, `RefreshLink` при сигнале |
| `DataCapturer.RefreshLink` — ссылка не изменилась | `OnUpdateLink` не вызывается (`ReferenceEquals`) |
| `DataCapturer` — `source` или property не заданы в инспекторе | NRE в `Awake` (fail-fast по канону) |
| `SliderView.Set()` — те же value/max | Обновление пропускается |
| `EnableDelayForChild` — `OnDisable` до срока | Дети деактивируются, таймер снимается |
| `AutoRectSetter` в Editor | Обновляется при `OnValidate` |
| `RawImageAspectHandler`: текстуры нет или её высота (с учётом `uvRect`) нулевая | Пропорция фиттера не меняется |
| `RawImageAspectHandler`: `rawImage` или `fitter` не заданы | NRE в `OnEnable` (fail-fast) |
| `DropDownComponent.Prev()` / `Next()` на границе списка, `cyclic` выключен | Шаг не делается, колбэки не вызываются |
| `DropDownComponent.Prev()` / `Next()` до первого `SetList` или открытия | Сам вызывает `SetList(dataList, null)`; при пустом `dataList` — тихий выход |
| `DropDownComponent.Prev()` / `Next()` при включённой `sorting` | Шаг по видимому (сортированному) порядку; в колбэки уходит оригинальный индекс |
