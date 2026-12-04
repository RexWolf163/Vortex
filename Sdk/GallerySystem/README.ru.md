# GallerySystem

**Пакет:** SDK-каркас галлереи + Unity-виджет пула

| Часть | Namespace | Assembly |
|---|---|---|
| Контракт | `Vortex.Sdk.GallerySystem.*` | `ru.vortex.sdk.gallery` |
| Виджет | `Vortex.Sdk.GallerySystem.View.*` | `ru.vortex.sdk.gallery.view` |
| Настройки сборки | `Vortex.Sdk.GallerySystem.View.Config.*` | `ru.vortex.sdk.gallery.view` |

Физически лежат вместе: `Assets/Vortex/Sdk/GallerySystem/` — контракт и компараторы, `View/` — виджет пула и виджет карточки, `View/Config/` — ассет настроек.

---

## Назначение

Универсальный галлерейный пул: SDK-часть задаёт контракт `IGalleryEntry` и точку сортировки `IGalleryEntryComparer`, Unity-часть предоставляет виджет `GalleryView`, который собирает записи из `Database`, фильтрует их и наполняет `Pool` из `Vortex.Unity.UI.PoolSystem`, и готовый виджет карточки `GalleryCardView`. Разблокировка — вне ответственности пакета: статус меток управляется извне через `RecordMarksBus`, пакет только читает.

Возможности:

- Тонкий контракт из пяти членов: `GuidPreset`, `Icon`, `Name`, `Show()`, `Hide()`.
- Синхронные `Show`/`Hide` — асинхронка (загрузка ассетов, запуск сценариев) на ответственности реализации.
- Инспектор-настройка «одной сцены галлереи»: набор меток, белый/чёрный список типов, чёрный список guid, оверрайды превью, сортировщик, режим показа закрытых.
- Настройка уровня сборки `GallerySettings`: тоггл «Открыть галерею» — все карточки открыты без учёта меток. Для модераторских и премиум редакций — вариант ассета через `AssetSwapSystem`.
- Focus и Show разведены: Focus обновляет реактив выбранного guid и статик-память «последней просмотренной», Show вызывает сама карточка.
- Готовый виджет карточки `GalleryCardView`: превью, твинеры закрытого и выбранного состояния, точки привязки `Show()` и `SetFocus()` для кнопок префаба.
- Внешний позиционер `Open(guid)` — для механик поиска/навигации.
- Заглушка пустого пула через `TweenerHub` (Vortex-native, опциональна).
- Выпадашки `GalleryView` в инспекторе — на `[ValueSelector]` от Vortex, без Odin. `GallerySettings` использует Odin (`[LabelText]`, отрисовка `[ToggleButton]`).

Вне ответственности:

- Хранение факта «разблокирована» — это `RecordMarksSystem`. Пакет метки не пишет; тоггл `GallerySettings` подменяет их только при чтении.
- Показ конкретного контента карточки (fullscreen viewer, nani-скрипт) — реализация `Show()` в модели пакета-поставщика.
- Механизм поиска карточки — консьюмер использует `Open(guid)` и `LastViewedGuid`, но что именно они значат — вне пакета.
- Загрузка тяжёлых ассетов — на consumer'ах (карточки-спрайты через `AssetHandle<Sprite>`, стори через путь `Naninovel.Script`).
- Выбор редакции сборки — подмена `GallerySettings` делается `AssetSwapSystem` руками или скриптом сборки.

---

## Зависимости

| Зависимость | Часть | Назначение |
|-------------|---|-----------|
| `Vortex.Core.LocalizationSystem` (`StringExt.TryTranslate`) | SDK | Компаратор `GalleryEntrySortByLocalizedName` |
| `Vortex.Core.DatabaseSystem` (`Database.GetRecords`) | View | Источник моделей |
| `Vortex.Sdk.RecordMarksSystem` (`RecordMarksBus`, `RecordMarksSettings`) | View | Чтение статуса меток + список доступных меток для инспектора |
| `Vortex.Core.Extensions.ReactiveValues` (`StringData`, `BoolData`) | View | Реактивы для highlight и lock-состояния |
| `Vortex.Core.System.Abstractions` (`IDataStorage`) | View | Источник данных `GalleryCardView` (обычно `PoolItem`) |
| `Vortex.Unity.DatabaseSystem.Attributes` (`DbRecord`) | View | Выпадашки для `deniedGuids` и `iconOverrides` |
| `Vortex.Unity.EditorTools.Attributes` (`ValueSelector`, `AutoLink`, `ClassFilter`, `ToggleButton`) | View | Инспектор-выпадашки, авто-биндинги, тоггл настроек |
| `Vortex.Unity.UI.PoolSystem` (`Pool`, `PoolItem`) | View | Механика пула |
| `Vortex.Unity.UI.TweenerSystem` (`TweenerHub`) | View | Заглушка пустого пула, состояния карточки |
| `Vortex.Unity.UI.UIComponents` (`UIComponent`) | View | Превью карточки |
| `Vortex.Unity.CoreAssetsSystem` (`ICoreAsset`) | View | Автосоздание `GallerySettings` в `Resources/Settings/` |
| Sirenix Odin Inspector | View | `[LabelText]` и отрисовка `[ToggleButton]` в `GallerySettings` |
| Unity Engine | обе | `Sprite`, `MonoBehaviour`, `ScriptableObject` |

---

## Настройка

### `GalleryView` в инспекторе

| Поле | Описание |
|---|---|
| `marks` | Одно или несколько mark-имён из `RecordMarksSettings`. Карточка открыта, если хотя бы одной из этих меток помечен её guid. Пустой список — все карточки закрыты (если галерею не открывает `GallerySettings`). |
| `allowedTypes` | Белый список FullName реализаций `IGalleryEntry`. Пустой — все допустимы. |
| `deniedTypes` | Чёрный список FullName. |
| `deniedGuids` | Точечные исключения guid'ов. |
| `lockedMode` | `Hide` — закрытые не в пуле; `ShowAsLocked` — в пуле, `isLocked=true`. При открытой через `GallerySettings` галерее закрытых нет, режим ни на что не влияет. |
| `sorter` | FullName реализации `IGalleryEntryComparer` или `None` (`GalleryView.NoSorter`, по умолчанию) — без сортировки (порядок как из Database — не гарантирован). Пусто — не настроено: в инспекторе `[NULL]`, при сборке пула warning, без сортировки. |
| `resetSelectionWhenLastViewedAbsent` | Сбрасывать highlight в `null`, если последняя просмотренная карточка не в текущем пуле. По умолчанию вкл; выкл — highlight сохраняет прежнее значение. |
| `iconOverrides` | Список `(guid, Sprite)` — заменить иконку модели на «эту» для конкретной сцены. |
| `pool` | `Pool` из `Vortex.Unity.UI.PoolSystem`. |
| `stubTweener` | Опциональный `TweenerHub`. Forward при пустом пуле, Back — при непустом. |

Перед использованием — добавить нужные mark-имена в `RecordMarksSettings` (`Tools → Vortex → Record Marks → Settings`) в `slotMarks[]` (per-slot) или `globalMarks[]` (per-account).

### `GallerySettings` — настройки уровня сборки

ScriptableObject в `Assets/Resources/Settings/GallerySettings.asset`. Реализует `ICoreAsset` — создаётся автоматически (`Tools → Vortex → Debug → Check Core Assets`, либо при включённом авто-режиме — на перезагрузке домена). Ручное создание — `Create → Vortex → Settings → Gallery`. Читается из `Resources` по пути `Settings/GallerySettings`.

| Поле | Описание |
|---|---|
| `openGallery` («Открыть галерею») | Все карточки во всех `GalleryView` открыты, независимо от `marks` и отметок `RecordMarksSystem`. По умолчанию выкл. |

Подмена только при чтении: `GalleryView` считает карточку открытой, но метки не пишет. Сборка с выключенным тогглом снова видит замки по сохранённым отметкам, а сохранения игрока не меняются.

Редакции сборки (модераторская, премиум с предоткрытым артом) получают свой вариант ассета через `AssetSwapSystem`:

1. `Project Settings → Vortex/AssetSwap`: выделить `Resources/Settings/GallerySettings.asset` и привязать его к группе как цель (`New Group` или `Add label to Selected`).
2. Положить в Editor-папки копии ассета с тем же именем файла — например `Assets/Editor/AssetSwapVariants/<группа>/Variant1/GallerySettings.asset` (тоггл выкл) и `…/Variant2/GallerySettings.asset` (тоггл вкл), привязать каждую к своему варианту (`Add Variant` / `Add label`).
3. `Validate`, затем перед сборкой — `Apply` нужного варианта. Из внешнего билдера — `AssetSwapController.ApplyFromCommandLine -assetSwap <группа>:<вариант>`.

GUID ассета при подмене не меняется — ссылки и `Resources.Load` продолжают работать.

### Consumer-модель (пример)

```csharp
public class MyCardModel : Record, IGalleryEntry
{
    // GuidPreset, Name, Description и Icon уже есть у Record — повторно не объявлять.
    // Собственные данные — публичное свойство с internal-сеттером, имя как у свойства пресета:
    // RecordPreset<T>.GetData() копирует их общим ObjectExtCopy.CopyFrom по имени,
    // свой CopyFrom у модели он не вызовет.
    public string ContentPath { get; internal set; }

    // Каталог статичен — в сейв не пишется. Статус «разблокирована» живёт в RecordMarksSystem.
    public override string GetDataForSave() => null;
    public override void LoadFromSaveData(string data) { }

    public void Show() { /* ваш viewer */ }
    public void Hide() { /* ваш closer */ }
}

public class MyCardPreset : RecordPreset<MyCardModel>
{
    [SerializeField] private string contentPath;
    public string ContentPath => contentPath;   // имя совпадает со свойством модели
}
```

Пресет — singleton-запись Database (Addressable с меткой базы данных). Дальше `GalleryView` в сцене подхватит модель через Database — регистрировать пакет вручную не нужно. Готовые поставщики — `GallerySpritesSystem` (арт) и `GalleryStoriesSystem` (nani-сценарии).

---

## Архитектура

```
[SDK-часть]
    IGalleryEntry            — контракт единицы контента
    IGalleryEntryComparer    — маркёр сортировщика
    Comparers/               — коробочные компараторы

[View-часть]
    GallerySettings (SO, Resources/Settings) — тоггл «Открыть галерею» уровня сборки

    GalleryView (MonoBehaviour)
        │
        ├── OnEnable → RefreshPool (или по RecordMarksBus.OnReady, если bus ещё не готов)
        │       │
        │       ├─→ Database.GetRecords(typeof(IGalleryEntry))
        │       │
        │       ├─→ GallerySettings.OpenGallery — открыта ли галерея целиком
        │       │
        │       ├─→ filter (allowedTypes ∩ ¬deniedTypes ∩ ¬deniedGuids ∩ (OpenGallery ∪ marks) ∩ lockedMode)
        │       │
        │       ├─→ sort (IGalleryEntryComparer или без)
        │       │
        │       ├─→ если пусто: stubTweener.Forward()
        │       │
        │       └─→ pool.AddItem(preview, isLocked, selectedGuid, entry, callbacks) × N
        │
        ├── HandleFocus(guid) — обновление selectedGuid + LastViewedGuid
        │
        ├── HandleShow(guid)  — точка расширения для наследников (базовая — no-op)
        │
        └── Open(guid)        — внешний позиционер

    GalleryCardView (MonoBehaviour, на префабе карточки)
        ├── OnEnable / IDataStorage.OnUpdateLink → Relink: читает 5 компонентов data-массива
        ├── isLocked     → lockedTweener   (Forward — закрыта, Back — открыта)
        ├── selectedGuid → selectedTweener (Forward — guid совпал с entry.GuidPreset)
        ├── Show()      → entry.Show() + callbacks.OnShow()
        └── SetFocus()  → callbacks.OnFocus()
```

---

## Контракт (SDK)

### `IGalleryEntry`

```csharp
public interface IGalleryEntry
{
    string GuidPreset { get; }   // из RecordPreset<T>.GuidPreset
    Sprite Icon { get; }         // из RecordPreset<T>.Icon
    string Name { get; }         // из RecordPreset<T>.Name (raw, до локализации)
    void Show();
    void Hide();
}
```

- Реализуется **на модели-Record**, не на пресете-SO: `Database.GetRecords(typeof(IGalleryEntry))` возвращает модели.
- Модель должна иметь `RecordType == Singleton` — `Database.GetRecords` работает только по singleton'ам.
- `Show`/`Hide` синхронные. Если реализация запускает асинхронку, она сама владеет её жизненным циклом.
- Реализация **не должна** трогать `RecordMarksBus` — статус меток управляется извне.

### `IGalleryEntryComparer`

```csharp
public interface IGalleryEntryComparer : IComparer<IGalleryEntry> { }
```

Пустой маркёр над `IComparer<IGalleryEntry>`. Любой класс, реализующий его, автоматически попадает в выпадашку `sorter` виджета `GalleryView`. Без маркёра reflection-скан пришлось бы натаскивать на условия «`IComparer<>` c параметром `IGalleryEntry`» и рисковать притянуть системные типы.

### Коробочные компараторы

- **`GalleryEntrySortByRawName`** — `string.Compare(x.Name, y.Name, InvariantCultureIgnoreCase)`. Порядок стабилен на любой пользовательской локали.
- **`GalleryEntrySortByLocalizedName`** — `x.Name.TryTranslate()` vs `y.Name.TryTranslate()`, `CurrentCultureIgnoreCase`. При отсутствии перевода деградирует к raw-порядку.

Consumer-пакеты могут добавлять свои компараторы — попадут в выпадашку автоматически.

---

## API виджета

### Публичный

```csharp
public void Open(string guid);
public static string LastViewedGuid { get; }
```

- `Open(guid)` — устанавливает фокус на карточке в текущем пуле. Если guid не найден — warning без изменений.
- `LastViewedGuid` — сессионный статик, общий на все инстансы. Пишется при Focus и Open, живёт до перезапуска приложения (не сериализуется).

### Наследование

`HandleShow(string guid)` — `protected virtual`. Переопределите для нотификации обрамляющего UI после того, как карточка вызвала свой `entry.Show()` и `callbacks.OnShow()`.

### `GallerySettings`

```csharp
public bool OpenGallery { get; }   // тоггл «Открыть галерею»
```

---

## Префаб карточки

Префаб-карточка ставится в поле `preset` (`PoolItem` корня префаба) компонента `Pool`. `GalleryView` кладёт в каждый `PoolItem` data-массив:

| Тип | Что значит |
|---|---|
| `Sprite` | превью-иконка (с учётом `iconOverrides`) |
| `BoolData` | isLocked → визуальное состояние закрытой карточки (силуэт/blur/grayscale — на дизайне) |
| `StringData` | selectedGuid — общий реактив на все PoolItem, сравнение с `entry.GuidPreset` даёт highlight |
| `IGalleryEntry` | entry — `GuidPreset` для highlight, `Show()` для кнопки «Смотреть» |
| `GalleryPoolCallbacks` | `OnFocus` / `OnShow` — карточка вызывает на своих жестах |

Data-массив: `{ Sprite, BoolData, StringData, IGalleryEntry, GalleryPoolCallbacks }`. Виджеты префаба читают его через `PoolItem.GetData<T>()`. `GalleryPoolCallbacks` — обёртка: `GetData<T>()` ищет по типу, два отдельных `Action` были бы неразличимы.

### `GalleryCardView` — готовый виджет карточки

Ставится на префаб карточки, данные читает сам, переподписывается при переиспользовании `PoolItem` под другую карточку (`OnUpdateLink`).

| Поле | Описание |
|---|---|
| `storage` | `IDataStorage` с данными карточки — обычно `PoolItem` корня (`AutoLink`) |
| `preview` | `UIComponent`, в который кладётся превью-`Sprite` |
| `lockedTweener` | `TweenerHub`: Forward — карточка закрыта, Back — открыта |
| `selectedTweener` | `TweenerHub`: Forward — `selectedGuid` совпал с guid карточки, Back — нет |

| Метод | Куда привязать |
|---|---|
| `Show()` | кнопка «Смотреть» / клик по карточке: `entry.Show()`, затем `callbacks.OnShow()` |
| `SetFocus()` | ховер / select-жест: `callbacks.OnFocus()` → `GalleryView` обновит highlight и `LastViewedGuid` |

Свой виджет вместо `GalleryCardView` пишется по тому же data-массиву: на фокус — `callbacks.OnFocus()`, на «Смотреть» — `entry.Show()` и `callbacks.OnShow()`, трактовка `isLocked` — на дизайне.

---

## Edge cases

| Ситуация | Поведение |
|---|---|
| Модель без `RecordType == Singleton` | `Database.GetRecords` не вернёт её — карточка не появится в галлерее. |
| `Icon == null` | Если override не задан, PoolItem получит `null`-Sprite — визуальная реакция на дизайне префаба. |
| `Name` — пустая строка | Raw-компаратор поставит запись в начало; локализованный компаратор — как повезёт с `TryTranslate("")` (обычно пустая строка). |
| `Show` бросает исключение | `GalleryView` и `GalleryCardView` не оборачивают вызов — исключение уйдёт наверх; реализация обязана быть безопасной. |
| Клик по закрытой карточке | `GalleryCardView.Show()` `isLocked` не проверяет — блокировка клика у закрытых, если нужна, на префабе. |
| Две модели с одинаковым `GuidPreset` | Database не даст такому случиться (guid уникален). |
| `RecordMarksBus.IsReady == false` при OnEnable | Подписка на `OnReady`, отложенное `RefreshPool`. При закрытии виджета подписка снимается. |
| Метка поставлена, пока галерея открыта | Пул не перестраивается (на `OnMarked` виджет не подписан) — карточка откроется при следующем `OnEnable`. |
| `GallerySettings` не найден в `Resources/Settings` | Warning при сборке пула, галерея работает по меткам — без настройки арт не раскрывается. |
| `OpenGallery` включён | Все карточки открыты, `lockedMode` не влияет; метки не пишутся и не читаются. |
| `OpenGallery` переключён в рантайме | Применится при следующем `RefreshPool` (ассет читается на каждую сборку пула). |
| `Database.GetRecords` пуст, либо всё отфильтровано | Пустой пул → `stubTweener.Forward()`. |
| `sorter` не найден в домене / не реализует `IGalleryEntryComparer` | Warning + порядок как из Database. |
| `sorter` пустой (не выбран ни тип, ни `None`) | Warning + порядок как из Database. |
| `LastViewedGuid` отсутствует в текущем пуле | При `resetSelectionWhenLastViewedAbsent` (по умолчанию) — `selectedGuid` сбрасывается в `null`; при выключенном — сохраняет прежнее значение. |
| `Open(guid)` — guid не в пуле | Warning, состояние не меняется. |
| `pool == null` | LogError при OnEnable, дальнейшая работа отменена. |
| `GalleryCardView.storage` не `IDataStorage` | LogError при OnEnable, карточка не привязывается. |
| Fast Enter Play | Статик `_lastViewedGuid` сохраняется (по конвенции проекта); подписки очищаются в OnDisable. |
