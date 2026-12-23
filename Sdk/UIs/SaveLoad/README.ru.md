# SaveLoad

**Namespace:** `Vortex.Sdk.UIs.SaveLoad`
**Assembly:** `ru.vortex.sdk.game.uis.saveload`

## Активация

Пакет подключается через `SdkSettingsSystem`:

- Тоггл: `saveLoadWrapperSdk` в инспекторе ассета `SdkSettings`
- Define-символ: `USING_VORTEX_SAVE_LOAD_WRAPPER`
- Меню: `Tools → Vortex → Configs → SDK Settings`

При выключенном тоггле define снимается из PlayerSettings, и пакет не компилируется (asmdef содержит `defineConstraints: ["USING_VORTEX_SAVE_LOAD_WRAPPER"]`). Канон активации — `Vortex/Sdk/SdkSettingsSystem/README.ru.md`.

## Назначение

UI-обёртка над `SaveController` (Core SaveSystem): представления списка сейвов, отдельного слота, всплывашка завершения сохранения, а также хэндлеры кнопок Save/Load/Remove. Дополнительно — захват скриншота сцены через многослойный композитинг камер и канвасов, превью и тип сейва как метаблоки сводки (`SaveSummary.Meta`).

Возможности:
- Список сейвов (`SaveListView`) с пулом слотов; чтение сводок и восстановление превью растянуты по кадрам
- Фильтры списка по метаданным сводки: ключ метаблока + регулярное выражение для значения; задаются в инспекторе, из кода (`SetFilter`/`ClearFilters`/`Refresh`) или хэндлером `SaveListFilterHandler`
- Слот-карточка (`SaveView`) с подсветкой фокуса, шаблоном имени `auto_N` / `manual_N` и локализованным текстом
- Кнопки Save/Load/Remove как `MonoBehaviour`-хэндлеры на `UIComponent`
- Всплывашка о новом сейве (`SaveCompleteView`) — сама хранилище `IDataStorage` с `SaveSlotData` этого сейва: к ней цепляются те же вьюшки, что к слоту списка
- Многослойный захват экрана (`CameraCaptureHandler`) с src_over блендингом через `Hidden/AlphaBlit`
- Превью сейва — метаблок `preview` (`SavePreviewController`): при включённой кнопке в `SaveSettings` (по умолчанию `Off`) снимается сам на начале каждого сохранения, JPEG High в base64, ширина не больше 960 пикселей. Старая форма — превью в имени через `||` — устарела и читается только для старых сейвов
- Тип сейва — метаблок `kind` (`SaveKindController`): `auto` / `manual`, точка сохранения передаёт его в `SaveKindController.Save`. Для старых сейвов тип берётся из префикса имени
- Префиксы имени и значения типа: `auto`, `manual` (`SavingSystemConstants`)
- Автосейвы (`AutoSaveWriter`): записывает запрошенный сейв игры и удаляет старые автосейвы сверх лимита

Вне ответственности:
- Хранение и сериализация сейвов (Core `SaveController`)
- Структура самого `SaveSummary` (Core `SaveSystem`)
- Сама модель UI-кнопок и пула (`Vortex.Unity.UI.UIComponents`, `PoolSystem`)
- Когда писать автосейв: момент выбирает `GameController` (`RequestSave`, `SaveLock` — см. README `Sdk/Core`)

## Зависимости

### Core
- `Vortex.Core.SaveSystem.Bus` — `SaveController` (`Save`, `Load`, `Remove`, `GetIndex`, `TryGetSummary`, `ReleaseSummaries`, `AddMeta`, `OnSaveRequest`, `OnSaveComplete`, `OnSaved`, `OnLoadComplete`, `OnRemove`, `GetNumberLastSave`). Операции идут через очередь `SaveController` (см. README Core SaveSystem)
- `Vortex.Core.SettingsSystem` — `Settings.Data()` (`LimitAutoSaves`, `AutoSavesCount`)
- `Vortex.Core.SaveSystem.Abstraction` — `SaveSummary` (`GetMeta`, `SetMeta`)
- `Vortex.Core.System.Abstractions` — `IDataStorage`
- `Vortex.Core.Extensions.ReactiveValues` — `StringData`
- `Vortex.Core.Extensions.DefaultEnums` — `SwitcherState`
- `Vortex.Core.LocalizationSystem` — `Translate`

### Unity
- `Vortex.Unity.UI.UIComponents` — `UIComponent` (`SetAction`, `SetText`, `SetSwitcher`)
- `Vortex.Unity.UI.PoolSystem` — `Pool`
- `Vortex.Unity.UI.Misc` — `DataStorage`
- `Vortex.Unity.UI.TweenerSystem` — `TweenerHub`
- `Vortex.Unity.AppSystem.System.TimeSystem` — `TimeController.Call`/`RemoveCall`
- `Vortex.Unity.TextureProcessingSystem` — `TextureToBase64`, `TryGetTexture`, `DownscaleToWidth`, `TextureEncodingRules`
- `Vortex.Unity.LocalizationSystem` — `[LocalizationKey]`
- `Vortex.Unity.EditorTools.Attributes` — `[ClassFilter]`, `[AutoLink]`

### Sdk
- `Vortex.Sdk.SdkSettingsSystem` — partial `SdkSettings` (тоггл активации)
- `Vortex.Sdk.Core.GameCore` — `GameController.OnRequestedSave`

### External
- UniTask — `UniTask`, `UniTask.WaitForEndOfFrame`, `Forget`
- Sirenix Odin Inspector — `[Button]`
- Шейдер `Hidden/AlphaBlit` (Always Included Shaders)

## Использование

### Сцена со списком сейвов

1. На корне UI разместить `SaveListView` со ссылками на `Pool` (префаб слота со `SaveView`) и `DataStorage` для текущего фокуса.
2. На префабе слота: `SaveView` с `[AutoLink]` на источник `IDataStorage`, ссылками на `slotButton` (`UIComponent`), `slotName`, `timestamp`, `RawImage slotImage` и ключи локализации `autoSavePattern` / `manualSavePattern`.
3. Кнопки `Load`/`Remove`: `LoadGameHandler` / `RemoveSaveGameHandler` с тем же `DataStorage`.

### Фильтры списка по метаданным

Фильтр — ключ метаблока сводки и регулярное выражение для его значения. Значение сверяется с выражением целиком (якоря `^…$` добавляются сами, регистр учитывается). В списке остаются сейвы, прошедшие **все** фильтры; без фильтров — все сейвы.

Отсутствующий метаблок считается пустой строкой — так одно выражение покрывает и сейвы, записанные до появления метаданных:

| key | pattern | В списке |
|-----|---------|----------|
| `gameMode` | `Main\|` | основная игра и старые сейвы без маркера |
| `gameMode` | `Dlc1` | только DLC1 |
| `gameMode` | `Dlc.*` | любые DLC |
| `kind` | `.+` | только сейвы с записанным типом |
| `gameMode` | `.*` | все — фильтр ничего не отсекает |

Для `kind` пустое значение у старого сейва значит «тип не записан», а не «ручной»: `manual|` пропустит и старые автосейвы. Тип старого сейва различим только по префиксу имени (`SaveKindController.GetKind`), фильтр же смотрит в метаданные.

Три способа задать фильтры:

1. **Инспектор `SaveListView`** — массив `filters`.
2. **Хэндлер `SaveListFilterHandler`** — ссылка на `SaveListView`, массив `{key, pattern}` и флаг `clearFilters` (по умолчанию включён: сначала снимает фильтры списка, в т.ч. из его инспектора). На включении выставляет фильтры и перестраивает список. Порядок включения со списком не важен: включённый список перестроится, выключенный соберётся при включении уже с фильтрами.
3. **Из кода:**

```csharp
saveList.ClearFilters();
saveList.SetFilter(GameModeSaveMeta.MetaKey, "Main|");    // прежние фильтры с этим ключом заменяются одним
saveList.SetFilter(SaveKindController.MetaKey, "manual|");
saveList.Refresh();                                        // SetFilter/ClearFilters список не перестраивают
```

Фильтры, заданные из кода или хэндлером, меняют экземпляр в рантайме и в префаб не попадают.

### Кнопка «Сохранить»

```csharp
// На GameObject с UIComponent (кнопкой) добавить SaveGameHandler.
// Имя сейва: manual_N; в сводке — метаблоки preview (снимок экрана) и kind = manual.
```

### Своя точка сохранения

```csharp
// Конец кадра обязателен: превью снимается синхронно на запросе сохранения (SaveController.OnSaveRequest).
// Ждать без привязки к объекту: корутина на выключенном GO умрёт, и ожидание не завершится
await UniTask.WaitForEndOfFrame();

// С типом — метаблок kind будет записан
var guid = await SaveKindController.Save(SavingSystemConstants.AutoName, $"{SavingSystemConstants.AutoName}_{day}");

// В обход SaveKindController — сейв без типа (превью и прочие метаблоки пишутся как обычно)
var guid2 = await SaveController.Save("custom");
```

Сохранение встаёт в очередь `SaveController` и может исполниться позже, но превью, тип и режим — снимок момента запроса: они пишутся на `OnSaveRequest` и едут вместе с операцией. `null` — запрос отклонён (идёт или ждёт загрузка), отменён удалением этого сейва или не удался. Новый сейв очередь не дедуплицирует: защиту от повторного клика держит сама точка сохранения (как `SaveGameHandler`).

### Автосейв

Чтобы сделать автосейв, достаточно попросить — ни точка сохранения, ни подключение в сцене не нужны:

```csharp
GameController.RequestSave();
```

Когда сохраняться можно, `AutoSaveWriter` пишет отдельный сейв `auto_N` типа `auto`. После удачной записи он удаляет самые старые автосейвы сверх лимита; ручные сейвы не затрагивает.

Лимит — группа «Автосейвы» в `SaveSettings`: «Ограничить число автосейвов» (по умолчанию включено; выключено — не лимитировано) и «Сколько хранить» (по умолчанию 3).

Под лимит попадают **все** сейвы типа `auto`, в том числе записанные своей точкой сохранения через `SaveKindController.Save(SavingSystemConstants.AutoName, …)`. Если такие сейвы удалять нельзя, дайте им другой тип.

### Захват экрана

```csharp
// На каждой камере / канвасе разместить CameraCaptureHandler,
// проставить priority (меньше — ниже).
// В Always Included Shaders добавить Hidden/AlphaBlit.

await UniTask.WaitForEndOfFrame();
var screenshot = CameraCaptureHandler.Capture();
// ... использовать ...
UnityEngine.Object.Destroy(screenshot);
```

### Превью и тип существующего сейва

```csharp
SaveSummary summary = ...;
Texture2D preview = SavePreviewController.GetPreview(summary); // метаблок preview, у старых сейвов — из имени; либо null
string kind = SaveKindController.GetKind(summary);             // метаблок kind, у старых сейвов — префикс имени; либо null
string pureName = summary.GetSavePureName();                   // у старых сейвов отрезает превью
```

Каждый вызов `GetPreview` создаёт новую текстуру: её уничтожает вызывающий. Прочитать её пиксели на процессоре нельзя.

Метаблоки `preview` и `kind` включаются и выключаются кнопками в `SaveSettings` (Unity SaveSystem, блок «Метаданные сейва»); по умолчанию `preview` — `Off`, `kind` — `On`. Кнопки и ключи (`SaveSettings.PreviewMetaKey`, `SaveSettings.KindMetaKey`) объявляет partial `SaveSettingsExt/SaveSettings.SaveLoad.cs` (asmref в `ru.vortex.unity.settings`, под `#if USING_VORTEX_SAVE_LOAD_WRAPPER`). Выключенное превью `SavePreviewController` не снимает; выключенный тип отбрасывает драйвер.

### Всплывашка о новом сейве

`SaveCompleteView` на `SaveController.OnSaved` прогоняет свои `TweenerHub` (Back→Forward) и берёт сводку записанного сейва по его GUID: имя по шаблону (`componentName`) и время (`componentTimestamp`) — если поля заданы.

Сама всплывашка — хранилище `IDataStorage`: `GetData<SaveSlotData>()` отдаёт данные этого сейва, смена сейва — `OnUpdateLink`. Поэтому к ней цепляются те же вьюшки, что к слоту списка, — с полем `source` на `SaveCompleteView`: например, имя из генератора (`SaveSlotNameView`), прогресс (`SaveSlotProgressView`), время игры (`SaveSlotPlayTimeView`).

- До первого сохранения после включения и после выключения данных нет (`GetData` — `null`): вьюшки показывают пусто.
- Прежние данные освобождаются при смене сейва и при выключении (`SaveSlotData.Dispose`, превью уничтожается).

## Архитектура

```
SaveLoad/
├── AutoSaveWriter.cs               ← автосейвы: запись запрошенного сейва, удаление старых сверх лимита
├── SavePreviewController.cs        ← метаблок preview: снимок на запросе сохранения, чтение (с запасным путём из имени)
├── SaveKindController.cs           ← метаблок kind: Save(kind, name), GetKind (с запасным путём из имени)
├── SaveSummaryReader.cs            ← чтение сводок всех сейвов порциями по кадрам
├── SaveNameFormatter.cs            ← отображаемое имя: шаблон auto_N / manual_N с локализацией
├── SavingSystemConstants.cs        ← префиксы и типы AutoName/ManualName
├── AlphaBlit.shader                ← Hidden/AlphaBlit (src_over)
├── DefineSettings/
│   ├── SdkSettings.SaveLoad.cs     ← partial-кусок SdkSettings (тоггл)
│   └── sdk.settings.system.ext.asmref
├── SaveSettingsExt/
│   ├── SaveSettings.SaveLoad.cs    ← partial SaveSettings: ключи и кнопки метаблоков preview/kind
│   └── ru.vortex.unity.settings.asmref
├── Handlers/
│   ├── CameraCaptureHandler.cs     ← многослойный захват экрана
│   ├── LoadGameHandler.cs          ← кнопка загрузки
│   ├── RemoveSaveGameHandler.cs    ← кнопка удаления
│   ├── SaveListFilterHandler.cs    ← фильтры списка сейвов на включении
│   └── SaveGameHandler.cs          ← кнопка сохранения (manual)
├── Models/
│   └── SaveSlotData.cs             ← враппер SaveSummary + lazy Texture2D, IDisposable
├── Views/
│   ├── SaveCompleteView.cs         ← всплывашка о новом сейве + IDataStorage его данных
│   ├── SaveListView.cs             ← список сейвов на Pool + фильтры по метаданным
│   └── SaveView.cs                 ← карточка одного слота
└── ru.vortex.sdk.game.uis.saveload.asmdef
```

## Компоненты

| Класс | Тип | Назначение |
|-------|-----|-----------|
| `SavePreviewController` | `static class` | Метаблок `MetaKey = "preview"`. Подписан на `SaveController.OnSaveRequest`: метаблок выключен — выход; иначе `CameraCaptureHandler.Capture()` → `EncodePreview` (снимок шире 960 пикселей сжимается до этой ширины с сохранением пропорций; JPEG High, base64) → `SaveController.AddMeta`, текстура уничтожается. `GetPreview(SaveSummary)` — из метаданных, иначе из имени по `\|\|`; битое превью — `LogError` с причиной и `null`. `GetSavePureName(this SaveSummary)`. `GetSaveNameWithPreview(Texture2D, string)` — `[Obsolete]`, старая форма |
| `SaveKindController` | `static class` | Метаблок `MetaKey = "kind"`. `Save(kind, name, guid?)` держит тип только на время синхронной постановки запроса и пишет его на `OnSaveRequest` — тип едет с запросом через очередь; `GetKind(SaveSummary)` — из метаданных, иначе из префикса имени (`auto`/`manual`), иначе `null` |
| `AutoSaveWriter` | `static class` | Подписан на `GameController.OnRequestedSave`: `SaveKindController.Save(AutoName, "auto_N")`. На `SaveController.OnSaved` автосейва удаляет самые старые по дате сверх `AutoSavesCount`, если включён `LimitAutoSaves`; сводки для этого читает через `SaveSummaryReader` |
| `SaveSummaryReader` | `internal static class` | `ReadAll(token)`: сводки всех читаемых сейвов, около 4 мс чтения за кадр. Уложилось в эту долю — завершается сразу. Сейв, удалённый во время чтения, в результат не попадает |
| `SaveNameFormatter` | `static class` | `GetDisplayName(this SaveSummary, autoKey, manualKey)`: тип в имени распознан целиком (`auto`/`manual`) — локализованный шаблон с индексом (и хвост через «: »), иначе чистое имя как есть |
| `SavingSystemConstants` | `static class` | Константы префиксов имени и значений типа: `AutoName = "auto"`, `ManualName = "manual"` |
| `SaveSlotData` | `class : IDisposable` | Враппер `SaveSummary` для `IDataStorage`. `Guid`, `Summary`, lazy `Preview` (Texture2D); `Dispose` уничтожает текстуру |
| `CameraCaptureHandler` | `MonoBehaviour` | Один слой захвата (Camera или Canvas). Самореестр `Handlers`, `priority` (0–10), `Render(RT)`, статический `Capture()` |
| `SaveGameHandler` | `MonoBehaviour` | Привязка кнопки `UIComponent` к `Save()`. Повторный клик, пока свой сейв не завершён, игнорируется. Ждёт конец кадра (`UniTask.WaitForEndOfFrame()`, без привязки к объекту — для снимка превью), вызывает `SaveKindController.Save(ManualName, "manual_N")` |
| `LoadGameHandler` | `MonoBehaviour` | Берёт `SaveSlotData` из `IDataStorage`, вызывает `SaveController.Load(guid)` |
| `RemoveSaveGameHandler` | `MonoBehaviour` | Подписан на `IDataStorage.OnUpdateLink`, вызывает `SaveController.Remove(guid)`. Публичный `RemoveSave()` (вход из UnityEvent) без данных — `LogError` и выход |
| `SaveListView` | `MonoBehaviour` | Читает сводки порциями (`SaveSummaryReader`), затем по одному за кадр заполняет `Pool` слотами в порядке убывания `UnixTimestamp`, пропуская сейвы, не прошедшие фильтры `filters` (метаблок + регулярное выражение, AND). Хранит `StringData _focused` и кладёт текущий `SaveSlotData` в `DataStorage`. Перезаполнение по `OnSaveComplete`/`OnLoadComplete`/`OnRemove` с сохранением фокуса. Публичные `SetFilter(key, pattern)`, `ClearFilters()`, `Refresh()`. При выключении разбирает список и отпускает сводки (`ReleaseSummaries`) через `TimeController.Call` |
| `SaveListFilterHandler` | `MonoBehaviour` | На `OnEnable` выставляет фильтры `{key, pattern}` на пролинкованный `SaveListView` (с предварительным `ClearFilters`, если отмечен `clearFilters`) и вызывает `Refresh()` |
| `SaveView` | `MonoBehaviour` | Карточка слота. Подписан на `_focused.OnUpdateData`, переключает `SwitcherState.On/Off` (фокуса может не быть). Имя — `SaveNameFormatter.GetDisplayName` |
| `SaveCompleteView` | `MonoBehaviour`, `IDataStorage` | Всплывашка по `SaveController.OnSaved`. Прогоняет массив `TweenerHub` (Back→Forward), выводит имя записанного сейва (`SaveNameFormatter.GetDisplayName`) и `Date`. Хранилище `SaveSlotData` этого сейва (`GetData`, `OnUpdateLink`) для вьюшек слота; прежние данные освобождает при смене и выключении |
| `SdkSettings` (partial) | — | Поле `saveLoadWrapperSdk` с `[ToggleButton]` и `[DefineSymbol("USING_VORTEX_SAVE_LOAD_WRAPPER")]` |

## Контракт

### Вход
- Слой захвата: `CameraCaptureHandler` с заданными `camera` или `canvas` и `priority`
- UI-кнопки сохранения/загрузки/удаления: `UIComponent` через `SetAction`
- Список сейвов: ключи — `SaveController.GetIndex(true)`, сводки — `SaveController.TryGetSummary(guid, out summary)` по одной
- Передача выбранного слота между View и хэндлерами — через `IDataStorage` (`DataStorage`-MonoBehaviour) с моделью `SaveSlotData`

### Выход
- Сохранение: `SaveKindController.Save(kind, name)` → `SaveController.Save(name)`; в сводку — метаблоки `preview` и `kind` через `SaveController.AddMeta`
- Загрузка/удаление: `SaveController.Load(guid)` / `SaveController.Remove(guid)`
- Превью слота: `RawImage.texture = SaveSlotData.Preview`
- Всплывашка: `SaveSlotData` записанного сейва через `IDataStorage` (`SaveCompleteView`)

### Гарантии
- `SaveListView` фильтрует индекс до сортировки и сортирует по убыванию `UnixTimestamp`
- Фокус `SaveListView` — выбор пользователя, на него опираются загрузка и удаление:
  - при включении — самый свежий из прошедших фильтры;
  - `Refresh()` (смена фильтров) — прежний, если прошёл фильтры, иначе самый свежий;
  - сохранение, загрузка, удаление (в т.ч. фоновые, напр. автосейв) — прежний; пропал из списка — фокуса нет, а не самый свежий: открытое подтверждение не удалит другой сейв
- Слот в фокусе публикуется в `DataStorage`, как только прочитаны сводки, до появления элементов. Пока сводки читаются, фокуса нет; когда они уже в памяти или их мало, чтение укладывается в тот же кадр
- Пересборка во время чтения сводок не теряет прежний фокус
- `SaveListView.Refresh()` на выключенном представлении ничего не делает — список соберётся при включении
- Пересборка, пришедшая во время построения списка, отменяет прежнюю сборку; отменённая состояние не трогает
- Выключение и включение `SaveListView` в одном кадре пересобирают список
- Выражение фильтра компилируется один раз и пересобирается только при смене текста
- `SaveSlotData.Preview` создаётся лениво, `Dispose` уничтожает `Texture2D`
- Выключенный `SaveListView` отписывается от событий, прерывает сборку, чистит пул и слоты, отпускает сводки (`SaveController.ReleaseSummaries`)
- `CameraCaptureHandler.Capture()` сортирует активные хэндлеры по `priority` (меньше — ниже), композитит через src_over
- `CameraCaptureHandler` и при сбое рендера восстанавливает режим Overlay-канваса, `targetTexture` камер и `RenderTexture.active`, освобождает временные RT и камеру
- `SaveGameHandler` ждёт конец кадра перед сохранением — снимок превью на `OnSaveRequest` идёт в консистентном пайплайне при вызове из EventSystem
- Тип сейва не утекает в чужой запрос: `SaveKindController.Save` держит его только на время синхронной постановки
- Превью, тип и режим — снимок момента запроса, даже если сохранение исполнится позже из очереди
- Старые сейвы (превью и тип в имени) читаются через запасной путь `GetPreview` / `GetKind`
- `RemoveSaveGameHandler` пере-инициализируется на `IDataStorage.OnUpdateLink`
- `SaveCompleteView` освобождает `SaveSlotData` прежнего сейва при смене сейва и при выключении
- Старые автосейвы удаляются только после удачной записи нового; только что записанный не удаляется, даже если часы перевели назад

### Ограничения
- Шейдер `Hidden/AlphaBlit` обязан быть в Always Included Shaders (Project Settings → Graphics)
- Один `CameraCaptureHandler` несёт ровно одну сущность: `camera` или `canvas`. При обоих null — `LogWarning`
- Для `Canvas.ScreenSpaceCamera` без `worldCamera` — `LogWarning`, слой пропускается
- Имя сейва не должно содержать подстроки `||`: `GetSavePureName` и запасной путь `GetPreview` режут по ней имя
- Точка сохранения обязана дождаться конца кадра перед `Save`: превью снимается синхронно на `OnSaveRequest`
- Возвращённую `Capture()` текстуру обязан уничтожить вызывающий код (`Destroy`)

## Граничные случаи

| Ситуация | Поведение |
|----------|-----------|
| Пустой индекс сейвов | `SaveListView` чистит пул, фокус не выставляется |
| Ни один сейв не прошёл фильтры | Как при пустом индексе |
| Сводка сейва не читается | Сейва нет в списке, причину пишет в лог драйвер |
| Сейв удалён, пока читаются сводки | В список не попадает |
| Невалидное регулярное выражение в фильтре | Ошибка в лог (ключ и текст выражения), фильтр не пропускает ни одного сейва |
| Несколько фильтров с одним ключом (в инспекторе) | Применяются все (AND); `SetFilter` по этому ключу оставит один |
| `SaveListFilterHandler` без ссылки на `SaveListView` | Ошибка в лог, фильтры не выставляются |
| Новый сейв (превью в метаданных) | `GetPreview` берёт метаблок `preview`, имя чистое |
| Старый сейв: `Name` с `||` | `GetPreview` берёт base64 после `||`, `GetSavePureName` отрезает его |
| Нет ни метаблока, ни `||` в имени | `GetPreview` возвращает `null`, `GetSavePureName` возвращает имя как есть |
| Сохранение без активных `CameraCaptureHandler` | Сейв пишется без метаблока `preview` |
| Сохранение в обход `SaveKindController` | Метаблока `kind` нет; `GetKind` пробует префикс имени |
| `GetKind` у сейва с произвольным именем без метаблока | `null` |
| Имя слота не подходит под шаблон `auto_N` / `manual_N` (тип сравнивается целиком: `autosave_3` — не автосейв) | Выводится чистое имя без локализации |
| `IDataStorage` без `SaveSlotData` | `LoadGameHandler` и `RemoveSaveGameHandler.RemoveSave` пишут `LogError` и выходят; кнопка `RemoveSaveGameHandler` отвязывается |
| Сейв в фокусе удалён (в т.ч. фоново) | После пересборки фокуса нет; Load/Remove без выбора — `LogError` |
| Сохранение при идущей или ожидающей загрузке | `SaveController.Save` возвращает `null`; `SaveGameHandler` пишет `LogError` |
| Повторный клик «Сохранить», пока свой сейв в очереди | Игнорируется |
| Автосейв не записан (сбой или загрузка в очереди) | Ошибка в лог, старые автосейвы остаются, повтора нет |
| Лимит автосейвов уменьшили | Лишние удаляются после следующего автосейва |
| Новый автосейв записан, пока идёт удаление старых | Прежнее чтение сводок прерывается, удаление начинается заново |
| Метаблок `kind` выключен в `SaveSettings` | Автосейвы узнаются по префиксу имени `auto`, лимит действует |
| Превью выключено в `SaveSettings` | Снимок не делается, сейв без метаблока `preview` |
| Битое превью (не base64 или не PNG/JPG) | `LogError` с именем, датой сейва и причиной; `GetPreview` возвращает `null` |
| `Capture()` без активных хэндлеров | `LogWarning`, возврат `null` |
| Изменение размера экрана между кадрами | `CameraCaptureHandler.Render` пересоздаёт `RenderTexture` |
| `Canvas.ScreenSpaceOverlay` | Захват через временную ортографическую камеру с `cullingMask = 1 << layer`, режим/`worldCamera`/`planeDistance` восстанавливаются |
| `SaveCompleteView` до первого сохранения после включения или выключена | `GetData` — `null`, вьюшки на ней показывают пусто |
| Disable `SaveListView` | Разбор списка и отпуск сводок запланированы через `TimeController.Call`, а не выполняются в `OnDisable`; включение в том же кадре снимает отложенный вызов и пересобирает список |
| Исключение при рендере слоя захвата | Канвас, камеры и `RenderTexture.active` восстанавливаются, временные ресурсы освобождаются, исключение уходит вызывающему |
