# Components

**Namespace:** `Vortex.Unity.Components`
**Сборка:** `ui.vortex.unity.components`

## Назначение

Набор готовых MonoBehaviour-компонентов для типовых задач: привязка данных к UI, управление сценами, декларативные lifecycle-callback'и, персистентные контейнеры.

Возможности:
- Декларативная привязка текста, спрайтов и действий к `UIComponent` через Inspector
- Переключение языка с визуальной индикацией активного
- Асинхронная загрузка и выгрузка сцен с выбором из dropdown
- Lifecycle-события (`Awake`, `OnDestroy`, `OnEnable`, `OnDisable`) через `UnityEvent` без кода
- Персистентный контейнер с защитой от дублирования при смене сцен
- Редакторская панель `UiComponentDashboard` (experimental) — «пульт» управляющих скриптов сложного UI-элемента без обхода дерева

Вне ответственности:
- Логика загрузки приложения (см. `LoaderSystem/`)
- Бизнес-логика и контроллеры

## Зависимости

| Зависимость | Назначение |
|-------------|-----------|
| `Vortex.Core.AppSystem` | `App.GetState()`, `App.OnStart`, `AppStates` |
| `Vortex.Core.LocalizationSystem` | `Localization`, `Translate()`, `SetCurrentLanguage()` |
| `Vortex.Unity.UI.UIComponents` | `UIComponent`, `UIComponentText`, `UIComponentButton`, `UIComponentGraphic`, `[UIComponentLink]` |
| `Vortex.Unity.UI.StateSwitcher` | `StateItem` — база `TextSwitch` |
| `Vortex.Unity.AppSystem` | `TimeController` — отложенный запуск загрузки сцены |
| `Vortex.Unity.LocalizationSystem` | `[LocalizationKey]`, `[Language]` — атрибуты выбора ключей |
| `Vortex.Unity.EditorTools` | `[AutoLink]`; `DrawingUtility.DrawSelector` — выбор ключа и языка на панели дашборда |
| `Vortex.Unity.Extensions` | `RichTextHelpBox` — сообщения на панели дашборда (только редактор) |
| Odin Inspector | `[Button]`, `[TitleGroup]`, `[ValueDropdown]`; панель дашборда — `[OnInspectorGUI]`, `[InfoBox]`, `[HorizontalGroup]`, `SirenixEditorGUI` |

---

## Архитектура

```
Components/
├── LoaderSystem/              # Запуск и визуализация загрузки (отдельный README)
├── Misc/
│   ├── Controls/              # Привязка данных к UIComponent
│   │   ├── SetTextComponent       # Текст (с локализацией)
│   │   ├── SetSpriteComponent     # Спрайт
│   │   ├── SetActionComponent     # Действие (UnityEvent → кнопка)
│   │   ├── SetLocaleHandler       # Переключатель языка
│   │   └── IUIComponentControl    # Контракт управляющего скрипта (internal)
│   ├── StateSwitcher/
│   │   └── TextSwitch             # StateItem: текст на UIComponent
│   ├── MBHandlers/
│   │   └── MonoBehaviourEventsHandler  # Декларативные lifecycle-события
│   └── NotDestroyableSystemContainer   # DontDestroyOnLoad с защитой от дублей
├── SceneControllers/          # Загрузка/выгрузка сцен
│   ├── SceneHandler               # Абстрактная база
│   ├── LoadSceneHandler           # Single/Additive загрузка
│   └── UnloadSceneHandler         # Выгрузка
└── UiComponentDashboardSystem/  # Панель-«пульт» сложного UI-элемента (experimental)
    ├── UiComponentDashboard       # Компонент: индекс + панель (ExtEditor, только редактор)
    └── Editor/                    # Группы, виды управляющих скриптов, реестр видов
```

---

## Misc/Controls — привязка данных к UIComponent

Четыре компонента для декларативной настройки `UIComponent` через Inspector. Каждый стоит на GameObject своего `UIComponent` (поле `uiComponent`). Компоненты с `position` адресуют часть внутри `UIComponent`: индекс `≥ 0` — одна часть; `-1` у `SetTextComponent` и `SetSpriteComponent` — все части данного типа, у `SetActionComponent` — первая кнопка (`SetAction` без позиции берёт часть `0`).

### SetTextComponent

Устанавливает фиксированный или локализованный текст. `[ExecuteInEditMode]` — текст виден в редакторе без запуска.

| Поле | Тип | Описание |
|------|-----|----------|
| `key` | `string` | Ключ локализации (`[LocalizationKey]` — dropdown) |
| `useLocalization` | `bool` | `true` — `key.Translate()`, `false` — raw-строка |
| `uiComponent` | `UIComponent` | Целевой компонент (`[AutoLink]`) |
| `position` | `int` | Индекс `UIComponentText` (-1 = все тексты) |

Подписывается на `Localization.OnLocalizationChanged`, `Localization.OnInit`, `App.OnStart`. Обновляется автоматически при смене языка. Кнопка `Set Locale` — повторно выставить текст.

### SetSpriteComponent

Устанавливает фиксированный спрайт. Одноразовое присвоение при `OnEnable`; кнопка `Set Sprite` — повторно выставить.

| Поле | Тип | Описание |
|------|-----|----------|
| `sprite` | `Sprite` | Целевой спрайт |
| `uiComponent` | `UIComponent` | Целевой компонент (в редакторе заполняется в `OnValidate`, если пуст) |
| `position` | `int` | Индекс `UIComponentGraphic` (-1 = вся графика) |

### SetActionComponent

Привязывает `UnityEvent` к клику кнопки `UIComponent` выбранной кнопкой указателя при `OnEnable` (`SetAction(action, position, button)`). При `OnDisable` снимает действие этой кнопки указателя (устанавливает `null`). На одну кнопку можно повесить два компонента — на ЛКМ и на ПКМ: действия не перетирают друг друга.

| Поле | Тип | Описание |
|------|-----|----------|
| `events` | `UnityEvent` | Callback'и на клик |
| `uiComponent` | `UIComponent` | Целевой компонент (`[AutoLink]`) |
| `position` | `int` | Индекс `UIComponentButton` (-1 = первая кнопка) |
| `button` | `ClickButton` | Кнопка указателя: `Left` (ЛКМ, по умолчанию) или `Right` (ПКМ — только у части с `AdvancedButton`, иначе `Debug.LogWarning` и действие не привязано) |

### SetLocaleHandler

Кнопка переключения языка. При нажатии вызывает `Localization.SetCurrentLanguage()`. Отображает локализованное название языка и опциональный switcher-индикатор активного языка. Кнопка `Set Locale` — повторно выставить подпись.

| Поле | Тип | Описание |
|------|-----|----------|
| `uiComponent` | `UIComponent` | Целевой компонент |
| `language` | `string` | Код языка (`[Language]` — dropdown) |
| `useSwitch` | `bool` | Показывать `SwitcherState.On/Off` для активного языка |

### Контракт IUIComponentControl

`internal interface` в `Misc/Controls`: целевой `UIComponent` (`Target`) и вход повторного выставления постоянной настройки (`Apply`). Все четыре скрипта реализуют его явно — снаружи сборки контракт не виден, поведение скриптов не меняется.

| Скрипт | `Target` | `Apply()` |
|--------|----------|-----------|
| `SetTextComponent` | `uiComponent` | то же, что кнопка `Set Locale` |
| `SetSpriteComponent` | `uiComponent` | то же, что кнопка `Set Sprite` |
| `SetLocaleHandler` | `uiComponent` | то же, что кнопка `Set Locale` |
| `SetActionComponent` | `uiComponent` | пусто: эффект скрипта — привязка обработчика при запуске, в edit-mode обработчик не сохраняется |

По контракту `UiComponentDashboard` находит управляющие скрипты и вызывает `Apply` в `Apply All`.

---

## Misc/StateSwitcher — StateItem'ы для UIStateSwitcher

### TextSwitch

`StateItem` для `UIStateSwitcher`: при срабатывании состояния выставляет фиксированный текст на `UIComponent` (по образцу `SetTextComponent`). В `DefaultState()` ставит пустую строку.

| Поле | Тип | Описание |
|------|-----|----------|
| `key` | `string` (`[LocalizationKey]`) | Текст или ключ локализации |
| `useLocalization` | `bool` (по умолчанию `true`) | `true` → `key.Translate()`, `false` → `key` как есть |
| `uiComponent` | `UIComponent` | Целевой компонент текста |
| `position` | `int` (`[UIComponentLink(UIComponentText)]`) | `< 0` — во все текстовые поля, иначе — в одно по индексу |

В DropDown инспектора `UIStateSwitcher` пункт регистрируется как **Text → Switch Text**.

---

## MonoBehaviourEventsHandler

Декларативная привязка lifecycle-событий MonoBehaviour через `UnityEvent` в Inspector.

| Поле | Вызывается в |
|------|-------------|
| `onAwake` | `Awake()` — если компонент включён |
| `onDestroy` | `OnDestroy()` — если компонент включён |
| `onEnable` | `OnEnable()` |
| `onDisable` | `OnDisable()` |

Позволяет дизайнерам настраивать реакции на lifecycle без написания скриптов.

---

## NotDestroyableSystemContainer

Персистентный контейнер (`DontDestroyOnLoad`) с ключевой защитой от дублирования.

| Поле | Тип | Описание |
|------|-----|----------|
| `key` | `string` | Уникальный идентификатор контейнера |

При `Awake` ищет все экземпляры `NotDestroyableSystemContainer`, включая неактивные. Если найден другой с тем же `key` — уничтожает себя. Иначе — вызывает `DontDestroyOnLoad`. Защищает от дублей при запуске из произвольной сцены в редакторе.

---

## SceneControllers

Компоненты для управления сценами через Inspector.

### SceneHandler (абстрактный)

Базовый класс. Поле `sceneName` с dropdown-выбором из Build Settings (`@DropDawnHandler.GetScenes()`). Абстрактный метод `Run()` с `[Button]` для тестирования в Inspector.

### LoadSceneHandler

Асинхронная загрузка сцены через `TimeController.Accumulate` (защита от мерцания сцены при запуске из редактора). Поле `additiveMode` переключает между `LoadSceneMode.Single` и `LoadSceneMode.Additive`. При уничтожении отложенный вызов снимается.

### UnloadSceneHandler

Асинхронная выгрузка сцены по имени.

---

## UiComponentDashboard (experimental)

> **Experimental:** панель собрана, приёмка в Unity по сценариям ТЗ ещё не пройдена.

Компонент на корне сложного UI-элемента. Собирает дочерние `UIComponent` в индекс и показывает их на своей панели инспектора складывающимися группами по имени слоя. В группе — управляющие скрипты `Misc/Controls` этого слоя с их текущими настройками: правка на панели сразу записывается в скрипт, внешняя правка скрипта сразу видна на панели. Задача — настраивать элемент при вёрстке без «ползания по дереву». В рантайме компонент ничего не делает.

### Как пользоваться

1. Повесить `UiComponentDashboard` на корень элемента.
2. Нажать `Scan` — в индекс попадут все `UIComponent` поддерева (корень включительно, неактивные тоже), кроме поддеревьев вложенных дашбордов.
3. Раскрыть группу нужного слоя и править настройки управляющих скриптов.
4. Нажать `Apply All`, чтобы скрипты выставили свои настройки на части.

### Панель

| Элемент | Назначение |
|---------|-----------|
| `Scan` | Пересобрать индекс и список вложенных дашбордов (один шаг Undo, prefab-оверрайд). Кнопка красная, если индекс устарел: удалённый элемент, набор отличается от дерева или изменился набор вложенных дашбордов |
| `Apply All` | Каждый управляющий скрипт индекса один раз выставляет свою настройку на часть; цели помечаются изменёнными. Без Undo. Вложенные дашборды не затрагиваются. Работает и в Play Mode |
| Сортировка групп | `Hierarchy` — по обходу дерева сверху вниз, `Alphabetical` — по имени слоя. Меняет только порядок вывода, индекс не меняет. Своя для каждого дашборда |
| Пояснение | Группы со скриптами — «константы вёрстки»; группы с меткой «динамическая» скриптов не имеют, их содержимое выставляет код |
| Вложенные дашборды | Список ссылок; клик выделяет дашборд в иерархии. Скрыт, если вложенных нет |
| Группы | По одной на `UIComponent` индекса, по умолчанию свёрнуты. Заголовок — имя слоя (при совпадении имён — серый путь от корня), метки «динамическая» и «неактивен», кнопка `Ping` |
| Записи скриптов | Своя складывающаяся коробка на каждый скрипт (по умолчанию развёрнута): тип, номер `#N` при нескольких скриптах одного типа, `Ping` |

Виды управляющих скриптов:

| Скрипт | Органы управления |
|--------|-------------------|
| `SetTextComponent` | ключ (выбор из локализации), превью перевода ключа, `useLocalization`, позиция |
| `SetSpriteComponent` | спрайт, позиция |
| `SetActionComponent` | `UnityEvent`, позиция |
| `SetLocaleHandler` | язык (выбор), `useSwitch` |

Позиция — целочисленный слайдер от `-1` до последней части нужного типа и поле с выбранной частью. Правка через панель равна правке в обычном инспекторе: Undo, prefab-оверрайд, `OnValidate`.

---

## Граничные случаи

| Ситуация | Поведение |
|----------|-----------|
| `SetTextComponent` / `SetSpriteComponent` / `SetActionComponent` без `UIComponent` | `LogError`, компонент не работает |
| `SetTextComponent` до инициализации `Localization` | Пустая строка; обновится по `Localization.OnInit` |
| `SetLocaleHandler` — текущий язык совпадает с `language` | Switcher = `On`, повторный вызов `SetCurrentLanguage` безвреден |
| `NotDestroyableSystemContainer` с пустым `key` | `LogError`, но `DontDestroyOnLoad` всё равно вызывается |
| Два `NotDestroyableSystemContainer` с одним `key` | Второй уничтожает себя в `Awake` |
| `position = -1` в Set-компонентах | `SetTextComponent` / `SetSpriteComponent` — все части данного типа; `SetActionComponent` — первая кнопка |
| Дашборд: удалённый элемент индекса до `Scan` | `Scan` красная; группа удалённого элемента не строится, над группами — предупреждение с их числом; `Apply All` его пропускает |
| Дашборд: ссылка скрипта пуста или указывает на чужой `UIComponent` | В записи — строка-ошибка; `Apply All` такой скрипт пропускает |
| Дашборд: несколько `UIComponent` на одном GameObject | Ошибка вёрстки: в заголовке группы — красная метка «несколько UIComponent», в теле — строка-ошибка |
| Дашборд: управляющий скрипт без вида | В записи — «Вида нет» |
| Дашборд: два скрипта одного типа на слое с одной позицией (включая `-1`) | Предупреждение в группе: пишут в одну часть, побеждает последний |
| Дашборд: два вида на один тип скрипта | Ошибка конфигурации: `LogError` и исключение при каждой пересборке групп |
| Дашборд: выделено несколько объектов | Панель показывает только подсказку «Выберите один дашборд» |
