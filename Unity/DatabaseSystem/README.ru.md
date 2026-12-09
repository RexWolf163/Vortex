# DatabaseSystem (Unity)

Unity-реализация драйверов базы данных, пресеты, атрибуты.

## Назначение

Платформенная адаптация `Database`: загрузка пресетов из Resources / Addressables, ScriptableObject-пресеты записей, атрибут для type-safe выбора записей в Inspector, настройки Addressable-меток.

- Два драйвера: `ResourcesDriver` и `AddressablesDriver`
- `DatabaseDriverBase` — общая логика (DRY)
- `RecordPreset<T>` — ScriptableObject-шаблон для записей
- `DbRecordAttribute` — фильтрация записей по типу/режиму в Inspector
- `DatabaseSettings` — конфигурация Addressable-меток
- Partial-расширение `Record` — добавление `Icon` (Sprite)

Вне ответственности: логика хранения, доступ по GUID, сохранение — это Core (Layer 1).

## Зависимости

- `Vortex.Core.DatabaseSystem` — `Database`, `Record`, `IDriver`, `RecordTypes`
- `Vortex.Core.LoaderSystem` — `Loader`, `IProcess`
- `Vortex.Core.SettingsSystem` — `Settings`, `SettingsModel`
- `Vortex.Core.Extensions` — `Crypto.GetNewGuid()`, `AddNew()`
- `Cysharp.Threading.Tasks` — `UniTask`
- `Sirenix.OdinInspector` — редакторские атрибуты
- `UnityEngine.AddressableAssets` (опционально, за `ENABLE_ADDRESSABLES`)

---

## Использование

### 1. Создание пресета

```csharp
[CreateAssetMenu(menuName = "Database/Product")]
public class ProductPreset : RecordPreset<ProductRecord>
{
    [SerializeField] private float price;
    [SerializeField] private int quantity;

    public float Price => price;
    public int Quantity => quantity;
}
```

Для корректной работы `CopyFrom()` данные должны быть доступны через публичные свойства-геттеры с именами, совпадающими со свойствами `Record`.

### 2. Настройка ResourcesDriver

Пресеты размещаются в `Assets/Resources/Database/`. Драйвер назначается в `DriverConfig`.

### 3. Настройка AddressablesDriver

1. В ассете `DatabaseSettings` указать метки в `databaseLabels`
2. Назначить драйвер в `DriverConfig`
3. Опционально: выбрать группу базы в `databaseGroup` — тогда правило пресета базы требует, чтобы записи пресетов лежали в ней
4. Пометить пресеты: пункт **Mark as DatabasePreset** (см. «Редакторские инструменты»), кнопка «Исправить» проверки Data Tests «Database GUIDs» или вручную в окне Addressables по правилу пресета базы (см. ниже). Уже существующие записи собрать в группу базы — кнопкой **«Перенести все записи базы в группу»**

**Правило пресета базы** (Addressables-драйвер): у пресета своя запись в Addressables — не через папку (папки в Addressables не встраиваются); на записи ровно одна метка из `databaseLabels` (с двумя драйвер загрузит пресет дважды); запись в группе `databaseGroup`, если она задана. Драйвер в рантайме правило не проверяет — грузит всё, что несёт метку базы; правило проверяет Data Tests «Database GUIDs» и применяют пометка и «Исправить».

### 4. Атрибут DbRecord

```csharp
[SerializeField, DbRecord(typeof(Sound))]
private string audioSample;
```

### 5. Editor API

```csharp
#if UNITY_EDITOR
var driver = Database.GetDriver() as IDriverEditor;
driver?.ReloadDatabase();
var preset = driver?.GetPresetForRecord(guid);
#endif
```

---

## Драйверы

### DatabaseDriverBase

Internal static класс — общая логика для обоих драйверов.

```
DatabaseDriverBase
├── _recordsLink              — Dictionary<string, Record> (ссылка на реестр Database)
├── _multiInstanceRecordsLink — HashSet<string> (ссылка на MultiInstance GUID)
├── _resourcesIndex           — Dictionary<string, IRecordPreset> (кеш пресетов)
├── SetIndex()                — получение ссылок на реестры
├── PutData(IRecordPreset)    — добавление пресета в кеш + запись в реестр
├── AddRecord()               — маршрутизация: Singleton → _recordsLink, MultiInstance → _multiInstanceRecordsLink
├── GetNewRecord<T>(guid)     — создание экземпляра из пресета
├── GetNewRecords<T>()        — все MultiInstance копии по типу
├── CheckPresetType<T>(guid)  — проверка соответствия типа
└── Clean()                   — очистка всех кешей
```

### ResourcesDriver

Загрузка из `Resources/Database/`.

```
DatabaseDriver (Singleton<DatabaseDriver>, IDriver, IProcess)
├── DatabaseDriver.cs                    — IDriver API, делегирование к DatabaseDriverBase
├── DatabaseDriverExtLoadingSystem.cs    — IProcess: Register, RunAsync
└── DatabaseDriverExtEditor.cs           — IDriverEditor: ReloadDatabase, GetPresetForRecord
```

**Загрузка:**
1. `[RuntimeInitializeOnLoadMethod]` → `Database.SetDriver(Instance)` + `Loader.Register(Instance)`
2. `RunAsync()` → `Resources.LoadAll("Database")` → фильтрация по `IRecordPreset` → `PutData()` для каждого
3. `CallOnInit()` → `Database.OnInit`

**WaitingFor:** `Type.EmptyTypes` — нет зависимостей.

### AddressablesDriver

Загрузка через Addressables API по меткам.

Структура аналогична `ResourcesDriver`. Код за `#if ENABLE_ADDRESSABLES`.

**Загрузка:**
1. `[RuntimeInitializeOnLoadMethod]` → `Database.SetDriver(Instance)` + `Loader.Register(Instance)`
2. `RunAsync()` → чтение меток из `Settings.Data().DatabaseLabels`
3. Для каждой метки: `Addressables.LoadAssetsAsync<IRecordPreset>(label, null)`
4. Все загруженные пресеты → `PutData()`
5. `CallOnInit()` → `Database.OnInit`
6. `finally` → `Addressables.Release(handle)` для каждого handle

**Требования:**
- Пакет `com.unity.addressables` (define `ENABLE_ADDRESSABLES` устанавливается автоматически через `DefinitionManager`)
- Метки указаны в `DatabaseSettings.databaseLabels`
- Пустой массив меток — лог ошибки, загрузка не выполняется

---

## RecordPreset\<T\>

Abstract ScriptableObject — шаблон данных для записей.

```
RecordPreset<T> (SoData, IRecordPreset) where T : Record, new()
├── type          — RecordTypes (Singleton / MultiInstance)
├── guid          — string (Crypto.GetNewGuid())
├── nameRecord    — string (auto-rename файла при изменении)
├── description   — string
├── icon          — Sprite
├── GetData()     — new T() + CopyFrom(this)
├── CheckRecordType<TU>() / CheckRecordType(Type)
├── ResetGuid()   — [Editor] генерация нового GUID
└── OnNameChanged() — [Editor] переименование ассета
```

### IRecordPreset

```csharp
interface IRecordPreset
{
    RecordTypes RecordType { get; }
    string GuidPreset { get; }
    string Name { get; }
    Record GetData();
    bool CheckRecordType<TU>() where TU : Record;
    bool CheckRecordType(Type type);
}
```

### Record (partial, Unity)

Partial-расширение Core-класса `Record`, добавляет:
```csharp
public Sprite Icon { get; protected set; }
```

---

## DbRecordAttribute

Атрибут для `string`-полей — type-safe picker записей в Inspector.

```csharp
[DbRecord]                                              // все записи
[DbRecord(typeof(ProductRecord))]                       // по типу
[DbRecord(RecordTypes.Singleton)]                       // по режиму
[DbRecord(typeof(TemplateRecord), RecordTypes.MultiInstance)] // тип + режим
```

Свойства:
- `RecordClass` — тип записи (default: `Record`)
- `RecordType` — nullable `RecordTypes` (default: `null` — все)

---

## DatabaseSettings

`SettingsPreset` для конфигурации Addressables-драйвера.

- `databaseLabels` — `string[]`, метки Addressable-ассетов
- В Editor: `[ValueDropdown("GetLabels")]` — dropdown из всех меток, назначенных ассетам в Addressable Asset Settings
- `databaseGroup` — `string`, группа Addressables для записей базы. Хранится GUID группы (переименование группы выбор не ломает). В Editor — dropdown групп Addressable Asset Settings по именам, без групп только для чтения (Built In Data). Нужна только редактору (правило пресета базы, пометка, перенос), драйвер её не читает. Не задана — группа правилом не проверяется, новые записи — в группу по умолчанию
- Кнопка **«Перенести все записи базы в группу»** (Editor, активна при выбранной группе) — `DatabasePresetAddressables.MoveDatabaseEntriesToGroup(databaseGroup)`; число перенесённых записей — в лог, ошибки — `Debug.LogError`
- `SettingsModelExtDatabase` (partial `SettingsModel`) — свойства `DatabaseLabels` и `DatabaseGroup`

## Редакторские инструменты

- `RecordPreset.ResetGuid()` — кнопка генерации нового GUID
- `RecordPreset.OnNameChanged()` — автоматическое переименование файла ассета. При попытке задать имя, начинающееся не с буквы (цифра, символ, пробел), подставляется `DefaultName` — защита от невалидных имён ассетов, которые ломают C#-кодогенерацию.
- `RecordPreset` debug-поле `_data` — показывает текущее состояние записи в инспекторе в Play-режиме. Кешируется на 1 секунду (`DebugDataRefreshInterval`) — для глаза «живо», для процессора — раз в секунду, без аллокаций `CopyFrom` на каждый OnGUI. Скрыто для MultiInstance-пресетов и в Edit-режиме.
- `DbRecordAttribute` — picker с фильтрацией по типу и режиму. **Кеш:** список имён/GUID'ов общий для полей с одинаковыми настройками атрибута и не пересобирается на каждый OnGUI — это критично для инспектора с несколькими `[DbRecord]`-полями над большой базой (например, Sound-каталог с сотнями записей): без кеша FPS падает на порядок. База перезагружается (`ReloadDatabase()`) только после событий, которые могли её изменить: изменение проекта (создание/удаление/импорт ассетов), правка свойств пресета БД, Undo/Redo, смена Play Mode и сигнал драйвера `IDriverEditor.OnEditorDatabaseChanged`. Событие лишь помечает базу «грязной»; перезагрузка — при следующей отрисовке поля, одна на все поля и не чаще раза в секунду. Лаг видимости правки в выпадашке — до 1 сек.
- `IDriverEditor.ReloadDatabase()` — обновление кеша без перезапуска
- `IDriverEditor.GetPresetForRecord(guid)` — получение пресета по GUID
- `IDriverEditor.OnEditorDatabaseChanged` — сигнал «состав базы в редакторе мог измениться». **Addressables-драйвер** поднимает его на правках Addressables, меняющих состав базы, — запись создана, добавлена, перенесена, удалена или изменена (в том числе смена меток), удалена группа или метка, пакетная правка: эти правки меняют группы в памяти, и до сохранения на диск событий проекта о них нет. Без сигнала добавленный в Addressables пресет не появлялся бы в выпадашке `[DbRecord]` до сохранения проекта. **Resources-драйвер** его не поднимает: его база — файлы папки, их изменения видны по событиям проекта. Выпадашка подписывается на сигнал действующего драйвера при первой отрисовке (на загрузке редактора драйвер может быть ещё не зарегистрирован), при смене драйвера подписка переносится. Ассет без метки базы в базу не входит — и в выпадашке не появится.
- Кодогенерация: `Assets/Create/Vortex Templates/Record`, `Assets/Create/Vortex Templates/Preset for Record`
- **Mark as DatabasePreset** (`MarkAsDatabasePresetMenu`, только Addressables) — пункт контекстного меню ассетов в окне Project (`Assets/Mark as DatabasePreset`, работает на всё выделение) и меню инспектора ассета (⋮). Приводит пресеты базы (`IRecordPreset`) к правилу пресета базы (`MarkAsDatabasePresets`, см. ниже): своя запись в Addressables, ровно одна метка базы, группа базы. Ассет, входящий в Addressables через папку, пропускается с предупреждением в консоли: папку надо убрать из Addressables (папки не встраиваются), иначе своя запись ассета задвоила бы его в сборке. Пункт доступен, только когда активен Addressables-драйвер базы и метки заданы.
- `DatabasePresetAddressables` (только Addressables, `UNITY_EDITOR && ENABLE_ADDRESSABLES`) — правило пресета базы и его применение: `IsDriverActive` (активен ли этот драйвер), `Labels` (метки базы из `DatabaseSettings` — без пустых и повторов, в порядке настроек; не заданы — пустой массив), `GroupGuid` (группа базы, не задана — пусто), `GetState(assetPath, labels, groupGuid)` → `PresetAddressablesState`: `Valid` (соответствует правилу), `NotAddressable`, `ViaFolder` (Addressable только через запись папки), `NoDatabaseLabel`, `SeveralDatabaseLabels`, `WrongGroup` (запись не в группе базы; пустой `groupGuid` — не проверяется). `MarkAsDatabasePresets(assetPaths, skipped = null)` — приведение к правилу: нет записи — создаётся в группе базы (не задана — в группе по умолчанию); на записи остаётся ровно одна метка базы — первая по порядку `databaseLabels` из уже стоящих, нет ни одной — первая метка базы (отсутствующая в настройках Addressables создаётся); запись переносится в группу базы, если она задана. Возвращает число приведённых; без настроек Addressables, без меток, с ненайденной группой базы или группой только для чтения — `InvalidOperationException`. Путь без ассета и ассет, входящий в Addressables через папку, пропускаются; причины — в `skipped`, если передан. Это единственная реализация приведения: её вызывают и пункт **Mark as DatabasePreset**, и кнопка «Исправить» проверки Data Tests «Database GUIDs», которая по `GetState` находит нарушения правила ([DataTestsSystem](../DataTestsSystem/README.ru.md)). `GetGroups()` — группы Addressables, доступные для переноса (имя, GUID; без групп только для чтения). `MoveDatabaseEntriesToGroup(groupGuid)` — перенос всех записей базы в группу: явные записи пресетов базы (`IRecordPreset`), несущие хотя бы одну метку базы. Записи папок (даже с меткой базы — папка не пресет) и записи других ассетов не трогаются; записи, уже стоящие в группе, и записи групп только для чтения — тоже. Возвращает число перенесённых; без настроек Addressables, без меток, с ненайденной группой или группой только для чтения — `InvalidOperationException`.

### Preset for Record — генерация свойств

Контракт иммутабельности сгенерированных свойств:

| Тип свойства Record | Поле Preset | Свойство Preset |
|---------------------|-------------|-----------------|
| Примитив / иммутабельный | `T field` | `=> field` |
| `List<T>` (T иммутабельный) | `T[] field` | `=> new List<T>(field)` |
| `List<T>` (T ссылочный) | `T[] field` | `=> new List<T>(Array.ConvertAll(field, e => e.DeepCopy()))` |
| Массив иммутабельных (`T[]`) | `T[] field` | `=> (T[])field.Clone()` |
| Массив ссылочных / прочие ссылочные | `T field` | `=> field.DeepCopy()` |

Иммутабельность определяется через `ObjectExtDeepClone.IsImmutable` (примитивы + платформенные типы `SimpleTypeMarker`).

## Граничные случаи

| Ситуация | Поведение |
|----------|-----------|
| Пустая папка `Resources/Database` | Драйвер инициализируется без данных, `OnInit` вызывается |
| Пустой `databaseLabels` (Addressables) | Лог ошибки, загрузка не выполняется; пункт **Mark as DatabasePreset** неактивен |
| Несколько меток в `databaseLabels` | Пометка оставляет на записи одну: первую по порядку из уже стоящих, нет ни одной — первую метку базы |
| На записи пресета две метки базы | Драйвер загружает пресет дважды (`Singleton` — перезапись, `MultiInstance` — лог ошибки о дубле GUID); Data Tests — «Несколько меток базы», пометка снимает лишние |
| **Mark as DatabasePreset** на ассете, входящем в Addressables через папку | Пропущен, предупреждение в консоли; папку убрать из Addressables, затем пометить |
| Выбранной `databaseGroup` нет в Addressables | Пометка и «Исправить» — `InvalidOperationException` («группа не найдена»), ничего не меняется; выбрать группу заново |
| Перенос в группу: запись папки с меткой базы | Не трогается — папка не пресет; пресеты внутри неё (без своих записей) не переносятся |
| Перенос в группу: запись не-пресета с меткой базы | Не трогается |
| Перенос в группу: выбранной группы больше нет в Addressables | Лог ошибки, ничего не переносится |
| **Mark as DatabasePreset** при выбранной `databaseGroup` | Новая запись создаётся в группе базы, существующая переносится в неё |
| Дубликат GUID в Singleton | `AddNew` — последний перезаписывает |
| Дубликат GUID в MultiInstance | Лог ошибки, GUID не добавляется повторно |
| `GetNewRecord` с несуществующим GUID | `null` + лог ошибки |
| `CheckRecordType` с несовпадающим типом | `false` |
| `SetDriver` возвращает `false` | Экземпляр уничтожается (`Dispose()`) |
| Переименование пресета в дубликат | Суффикс `(N)`, лог ошибки |
| `CancellationToken` при загрузке | Загрузка прерывается, `OnInit` не вызывается |
