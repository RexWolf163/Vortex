# DataTestsSystem

> ⚠️ **Экспериментальный пакет** — не прошёл обкатку в продуктовой эксплуатации. Контракт проверки, модели отчёта, формат журнала отклонений и состав категорий могут измениться без обратной совместимости.

**Namespace:** `Vortex.Unity.DataTestsSystem.*`
**Сборки (все только Editor, кроме `…selfcheck`):**

| Сборка | Состав | defineConstraints |
|---|---|---|
| `ru.vortex.unity.datatests` | Каркас, разбор YAML, проверки Missing Scripts, Broken References и Self Checks | — |
| `ru.vortex.unity.datatests.selfcheck` | Контракт самопроверки `ISelfCheck` для рантайм-кода и помощник единственности ассета в `Resources`. Сборка рантаймовая, содержимое — под `#if UNITY_EDITOR`: в билде она пустая | — |
| `ru.vortex.unity.datatests.addressables` | Addressables, Addressable Groups | `ENABLE_ADDRESSABLES` |
| `ru.vortex.unity.datatests.database` | Database GUIDs | — |
| `ru.vortex.unity.datatests.audio` | Sound Samples | — |
| `ru.vortex.unity.datatests.network` | Network Hosts | — |
| `ru.vortex.unity.datatests.localization` | Localization Keys, Locale Fonts; точка расширения текстов локалей `ILocaleTextSource` | — |
| `ru.vortex.unity.datatests.assetswap` | AssetSwap Targets | — |

---

## Назначение

Набор инструментов редактора для поиска типовых поломок данных: потерянных адрессаблов, пустых групп, ошибок локализации и т. п. Это не автотесты: проверка запускается вручную, читает файлы проекта и выдаёт отчёт со статистикой и списком проблем.

- Каркас: контракт проверки, неизменяемая модель отчёта, запуск с отменяемым прогресс-баром, окно отчёта, экспорт в текст.
- Подтверждённые отклонения: находку можно пометить допустимой («Игнорировать»); журнал общий для команды, отклонения, которые перестали встречаться, помечаются «возможно, устарело».
- Исправление: категория, которую проверка умеет чинить, получает кнопку «Исправить» — пакетно по всем находкам, кроме подтверждённых отклонений.
- Готовые проверки — таблица ниже. Доменные проверки живут в своих пакетах и подключаются к каркасу сами.

| Проверка | Меню `Tools/Vortex/Tests/…` | Пакет | Что ловит |
|---|---|---|---|
| Addressables | `Addressables` | этот, `Checks/Addressables` | `AssetReference` на неадрессабельный, удалённый ассет или группу не в билде |
| Addressable Groups | `Addressable Groups` | этот, `Checks/Addressables` | Пустые и потерянные группы |
| Missing Scripts | `Missing Scripts` | этот, `Checks/Assets` | Компонент или ScriptableObject без скрипта; файл скрипта без класса |
| Broken References | `Broken References` | этот, `Checks/Assets` | Ссылка на объект, которого нет в файле (Missing); переопределения без цели |
| Database GUIDs | `Database GUIDs` | этот, `Checks/Database` | Пустые и повторяющиеся GUID пресетов базы; при Addressables-драйвере базы — нарушения правила пресета базы (не Addressable, через папку, без метки базы, несколько меток базы, не в группе базы) |
| Sound Samples | `Sound Samples` | этот, `Checks/Audio` | Пресеты звуков без клипов, с пустыми слотами, с удалёнными клипами |
| Network Hosts | `Network Hosts` | этот, `Checks/Network` | Ошибки настроек связи активного сетевого драйвера; ошибки окружений всех ассетов настроек связи; http разрешён платформой или http-хосты при её запрете; поля `QueryTarget` с неизвестным или пустым хостом |
| Self Checks | `Self Checks` | этот, `Checks/SelfCheck` | Замечания самопроверок `ISelfCheck` у компонентов в префабах и открытых сценах и у ScriptableObject |
| AssetSwap Targets | `AssetSwap Targets` | этот, `Checks/AssetSwap` | Двойник цели подмены AssetSwap: другой ассет того же типа в папках `Resources`, которым подмена не управляет |
| Localization Keys | `Localization Keys` | этот, `Checks/Localization` | Ключи `[LocalizationKey]` в префабах, сценах и ассетах, которых нет в `LocalizationPreset` (любого драйвера локализации) |
| Locale Fonts | `Locale Fonts` | этот, `Checks/Localization` | Символы текстов локалей, которых нет в TMP-шрифтах UI и их fallback'ах |
| Localization | `Localization` | [DataTestsLocalization](../../NaniExtensions/DataTestsLocalization/README.ru.md) | Документы локализации Naninovel и ассет Naninovel-драйвера; там же — тексты Naninovel для Locale Fonts |
| Voice Presets | `Voice Presets` | [DataTestsAudioLocalization](../../Sdk/DataTestsAudioLocalization/README.ru.md) | Пресеты озвучки без языка, клипа, ключа локализации или аудиоканала |
| Nani Script Links | `Nani Script Links` | [NaniScriptLinks](../../NaniExtensions/NaniScriptLinks/README.ru.md) | Сироты, неиспользуемые метки, битые переходы сценариев |
| Nani Variables | `Nani Variables` | [CustomVariablesDashboard](../../NaniExtensions/CustomVariablesDashboard/README.ru.md) | Потеряшки переменных Naninovel, двойники по регистру |
| Nani Actors | `Nani Actors` | [DataTestsActors](../../NaniExtensions/DataTestsActors/README.ru.md) | Персонажи и фоны Naninovel без ресурса в реестре, записи на удалённые ассеты, обращения сценариев к ненастроенным акторам и незарегистрированным обликам |
| Nani Save Position Scripts | `Nani Save Position Scripts` | [NaniExtensions → SaveSystem](../../NaniExtensions/README.ru.md#savesystem) | Сценарии для сохранения позиции: варианты выбора не подряд, нет `@stop` после выбора, дубли стабильных id и меток `meta:SAVE`, пустые метки; «Исправить» — новые ключи |
| Nani Save Position Quests | `Nani Save Position Quests` | [NaniExtensions → SaveSystem](../../NaniExtensions/README.ru.md#savesystem) | `RunNaniScript` с сохранением позиции без ловящей `WaitStopNaniScript` после себя |
| Gallery | `Gallery` | [GallerySystem](../../Sdk/GallerySystem/README.ru.md) | Пустые и повторяющиеся имена карточек галереи; дополнительные проверки других сборок (`IGalleryDataCheck`), например фабрики катсцен |

Вне ответственности:
- Автоматическое исправление: прогон только читает проект; данные меняет лишь явная кнопка «Исправить» у категорий, которые проверка умеет чинить.
- Запуск в билде и CI-раннер: всё — редактор Unity.
- Хранение отчётов между сессиями: отчёт живёт в памяти до перекомпиляции.

---

## Зависимости

| Зависимость | Назначение |
|---|---|
| Редактор Unity | `AssetDatabase`, `TypeCache`, `EditorWindow`, `SettingsProvider`, `ScriptableSingleton` |
| Odin Inspector (`Sirenix`) | Отрисовка страницы настроек |
| `Unity.Addressables` + `Unity.Addressables.Editor` | Только сборка проверок Addressables |
| `Vortex.Unity.DatabaseSystem` | Только Database GUIDs: `IRecordPreset`; при `ENABLE_ADDRESSABLES` — `DatabasePresetAddressables` (правило пресета базы и приведение к нему) |
| `Vortex.Unity.AudioSystem` | Только Sound Samples: тип `SoundSamplePreset` |
| `Vortex.Core.NetworkSystem`, `Vortex.Unity.NetworkSystem` | Только Network Hosts: `Network.SelfCheckConfiguration`, типы `QueryTarget` и `NetworkSettingsAsset` |
| `Vortex.Unity.LocalizationSystem` | Только Localization Keys: `LocalizationKeyAttribute` — разметка полей-ключей. Типы пресетов локализации не подключаются |
| `Unity.TextMeshPro` + TextCore `FontEngine` | Только Locale Fonts: шрифты, fallback'и, глифы исходного файла шрифта |
| `Vortex.Unity.AssetSwapSystem` | Только AssetSwap Targets: группы подмены (`AssetSwapController.GetGroups`) и схема меток целей |

Каркас от Addressables не зависит: без `ENABLE_ADDRESSABLES` сборка проверок Addressables не компилируется, остальное работает.

---

## Использование

### Запуск

| Где | Что |
|---|---|
| `Tools/Vortex/Tests/<Проверка>` | Запустить проверку и открыть её отчёт |
| `Tools/Vortex/Tests/Run All` | Запустить все проверки подряд |
| `Tools/Vortex/Tests/Window` | Окно Data Tests |
| `Project Settings → Vortex/Data Tests` | Проверки столбиком: состояние, итог последнего прогона, «Запустить», «Отчёт» |
| `Project Settings → Vortex/Data Tests/Settings` | Исключённые папки, число подтверждённых отклонений |

Состояние проверки на странице Project Settings: серое — не запускалась в этой сессии; зелёное — нет строк с проблемами (подтверждённые не считаются); жёлтое — только предупреждения; красное — есть ошибки.

### Окно Data Tests

Вкладка **«Отчёт»**:
- выбор проверки, «Запустить», «Запустить все», «Экспорт», поиск по всем полям, «Настройки»;
- статистика: найдено, норма, предупреждения, ошибки, подтверждено, файлов (пропущено);
- «Фильтр категорий» — сворачиваемый столбик галочек с числом строк; «OK» по умолчанию скрыт, подтверждённые — тоже;
- список сгруппирован по категориям (сворачиваемые группы: ошибки → предупреждения → норма), внутри — по файлу и полю;
- у заголовка группы, которую проверка умеет исправлять, — кнопка «Исправить» (см. «Исправление»).

Клики по строке:

| Столбец | Клик | Двойной клик |
|---|---|---|
| Файл | Подсветить файл, выделить объект; в открытой сцене — объект в иерархии | Открыть (префаб, сцену; текст — на строке записи) |
| Владелец | Скопировать ключ владельца (тип компонента, тег локали…) | — |
| Поле | Скопировать путь поля / ключ записи | — |
| Цель | Подсветить ассет цели | — |

Текст, не помещающийся в столбец, обрезается многоточием: пути — с начала, остальное — с конца; полный текст и пояснение — в подсказке.

Вкладка **«Подтверждённые отклонения»** — журнал по проверкам с кнопкой «Проверять» (убрать из журнала); иконка ⚠ — при последнем прогоне находка не встретилась.

**Экспорт** сохраняет видимое (с учётом фильтров и поиска, включая свёрнутые группы) в `.txt` UTF-8 с BOM: шапка со статистикой и фильтром, затем строки через табуляцию — открывается и как текст, и в Excel.

### Подтверждённые отклонения

Кнопка «Игнорировать» у строки с проблемой переносит находку в журнал. Подтверждённая находка не входит в ошибки и предупреждения, а считается отдельно («Подтверждено»). Журнал — `ProjectSettings/DataTestsSettings.asset`, в контроле версий.

Находка опознаётся по ключу: категория + файл + объект в файле + владелец + поле. Текст цели и пояснение в ключ не входят — правка перевода или ссылки отклонение не отвязывает; переименование файла — отвязывает: старая запись станет «возможно, устарело», находка появится заново.

### Исправление

Кнопка «Исправить» у заголовка группы есть, если проверка реализует `IFixableCheck`, умеет чинить эту категорию и в ней есть находки вне журнала отклонений. Перед запуском — диалог: что будет сделано и сколько находок. Исправляются все находки категории (не только видимые по поиску), кроме подтверждённых отклонений; итог — в консоль; после исправления проверка перезапускается. В Play Mode кнопка неактивна.

Сейчас исправляется одна категория — «Переопределение без цели» в Broken References (см. ниже).

### Исключённые папки

`Project Settings → Vortex/Data Tests/Settings` → «Исключённые папки» — папки, которые проверки не просматривают (с подпапками). Список пустой по умолчанию; слот без папки — ошибка при запуске.

### Подключение своей проверки

```csharp
public sealed class MyCheck : IDataCheck
{
    public string Id => "my-check";
    public string Title => "My Check";

    private static readonly FindingCategory[] Categories =
    {
        new("ok", "OK", FindingSeverity.Ok),
        new("broken", "Сломано", FindingSeverity.Error),
    };

    public CheckReport Run(DataTestsSettings settings, ICheckProgress progress)
    {
        var findings = new List<CheckFinding>();
        var files = ProjectFiles.Collect(new[] { ".asset" }, settings);
        for (var i = 0; i < files.Count; i++)
        {
            if (progress.Report(files[i], (float)i / files.Count))
                throw new OperationCanceledException();
            // ... проверка файла, по находке на каждое проверенное значение:
            // findings.Add(new CheckFinding(new FindingLocation(path, fileId, owner, field, ownerKey, line),
            //     target, targetAssetPath, "broken", "пояснение"));
        }

        return new CheckReport(Id, Title, DateTime.Now, Categories, findings, files.Count, 0);
    }

    [MenuItem(DataTestsMenu.Root + "My Check", false, DataTestsMenu.ChecksPriority)]
    private static void RunFromMenu() => DataTestsMenu.RunAndShow<MyCheck>();
}
```

- Класс находит `TypeCache`, нужен открытый конструктор без параметров; `Id` уникален.
- На каждое проверенное значение — находка, в том числе «норма»: из них считается статистика.
- Доменная проверка — в своём пакете под своим define (как проверка локализации под `USING_NANINOVELL`).

Исправление — реализовать `IFixableCheck` вместо `IDataCheck`:

```csharp
public bool CanFix(string categoryId) => categoryId == "broken";

public string DescribeFix(string categoryId) => "Что изменится в проекте — текст диалога подтверждения.";

public string Fix(string categoryId, IReadOnlyList<CheckFinding> findings, IReadOnlyList<CheckFinding> ignored,
    ICheckProgress progress)
{
    // findings — к исправлению; ignored — подтверждённые отклонения той же категории, их не трогать.
    // Отмена — OperationCanceledException; возвращается итог для лога.
    return $"исправлено {findings.Count}";
}
```

### Самопроверка объекта (`ISelfCheck`)

Проверку, которой нужны знания о самом объекте, проще написать внутри класса, чем отдельной проверкой по YAML. MonoBehaviour или ScriptableObject реализует `ISelfCheck`, проверка «Self Checks» находит его экземпляры и собирает ответы в общий отчёт. Сборка рантайм-кода ссылается на `ru.vortex.unity.datatests.selfcheck`.

```csharp
public class MyView : MonoBehaviour
#if UNITY_EDITOR
    , ISelfCheck
#endif
{
    // Имя метода строкой: метод существует только в редакторе, nameof сломал бы билд
    [SerializeField, ValidateInput("ValidateItems")]
    private Item[] items = new Item[0];

#if UNITY_EDITOR
    public IReadOnlyList<SelfCheckIssue> SelfCheck() => CheckItems(items);

    // Тот же источник для инспектора
    private bool ValidateItems(Item[] value, ref string message)
    {
        var issues = CheckItems(value);
        message = string.Join("\n", issues.Select(issue => issue.Message));
        return issues.Count == 0;
    }

    private static List<SelfCheckIssue> CheckItems(Item[] value)
    {
        var issues = new List<SelfCheckIssue>();
        var registry = FindAnyObjectByType<Registry>(FindObjectsInactive.Include);
        if (registry == null)
            issues.Add(new SelfCheckIssue(nameof(items), SelfCheckIssueKind.NoContext,
                "Реестр не найден в открытых сценах — ссылки не проверены"));

        for (var i = 0; i < value.Length; i++)
            if (registry != null && !registry.Has(value[i].Id))
                issues.Add(new SelfCheckIssue($"{nameof(items)}[{i}]", SelfCheckIssueKind.Error,
                    $"{value[i].Id} нет в реестре"));
        return issues;
    }
#endif
}
```

- Интерфейс и тип замечания существуют только в редакторе: интерфейс подключается под `#if UNITY_EDITOR` вместе с методом.
- Пустой список — норма. Замечание — поле, вид (`Error`, `Warning`, `NoContext`) и сообщение.
- Контекст (связанные ассеты, объекты сцены) реализация собирает сама. Если для проверки не хватает данных, она возвращает `NoContext` с пояснением, а не норму.
- Путь поля входит в ключ подтверждённого отклонения: разные значения адресуются разными путями (`items[3]`), иначе «Игнорировать» у одного скроет все.
- Только чтение. Исключение не обрывает обход: оно становится находкой «Исключение», стек — в консоли.
- Простые сериализуемые классы корнями обхода не являются: их проверяет владелец. Вложенный класс (например, элемент `[SerializeReference]`) может сам реализовать `ISelfCheck`, а владелец добавит его замечания с префиксом пути: `issues.AddNested($"logic[{i}]", logic[i])` (`SelfCheckNesting`; объект без `ISelfCheck` пропускается).
- Ассет настроек, который редактор создаёт сам, а код берёт первым найденным, проверяет свою единственность в папках `Resources` (`SelfCheckResourcesDuplicates`): `issues.AddResourcesDuplicates(this)` в своём `SelfCheck` либо, если других правил нет, `SelfCheck() => SelfCheckResourcesDuplicates.Check(this)`. Ошибка — если ассет лежит в `Resources` и там же есть другой ассет точно такого же типа (наследники и одноимённые типы не считаются). Ассет вне `Resources` (например, вариант подмены AssetSwap) не проверяется и дублем не считается. Поиск идёт по всему проекту: из `OnValidate` и из отрисовки инспектора без кэша его не вызывать.

---

## Архитектура

```
DataTestsSystem/
├── Abstractions/
│   ├── IDataCheck.cs              ← контракт проверки
│   ├── IFixableCheck.cs           ← проверка, умеющая исправлять категории
│   └── ICheckProgress.cs          ← прогресс и отмена
├── Models/                        ← неизменяемые модели отчёта
│   ├── CheckReport.cs             ← категории, находки, статистика, объём файлов; самовалидация
│   ├── CheckFinding.cs            ← место, цель, категория, пояснение; Key
│   ├── FindingLocation.cs         ← файл, fileID, владелец (+ключ поиска), поле, строка
│   ├── FindingCategory.cs         ← Id, название, тяжесть
│   ├── FindingSeverity.cs         ← Ok / Warning / Error
│   └── CheckStatistics.cs         ← итог с учётом подтверждённых
├── Config/
│   ├── DataTestsSettings.cs       ← ScriptableSingleton: исключённые папки, журнал отклонений
│   └── IgnoredFinding.cs          ← запись журнала (снимок находки, признак «устарело»)
├── Controllers/
│   ├── DataTestsController.cs     ← поиск проверок, запуск, исправление, отчёты, журнал отклонений
│   ├── ProjectFiles.cs            ← сбор файлов проекта с учётом исключений
│   └── LocalObjectIds.cs          ← id объекта в файле: ассет — по базе ассетов, объект сцены — по GlobalObjectId
├── SelfCheck/                     ← сборка ru.vortex.unity.datatests.selfcheck (рантайм, под UNITY_EDITOR)
│   ├── ISelfCheck.cs              ← контракт самопроверки
│   ├── SelfCheckIssue.cs          ← замечание: поле, вид, сообщение
│   ├── SelfCheckIssueKind.cs      ← Error / Warning / NoContext
│   ├── SelfCheckNesting.cs        ← AddNested: замечания вложенного объекта с префиксом пути
│   └── SelfCheckResourcesDuplicates.cs ← единственность ассета в папках Resources
├── Views/
│   ├── DataTestsWindow.cs         ← окно: отчёт, отклонения
│   ├── DataTestsSettingsProvider.cs ← Project Settings: проверки и настройки
│   ├── DataTestsMenu.cs           ← меню Tools/Vortex/Tests
│   ├── FindingNavigation.cs       ← подсветка/открытие места
│   └── ReportTextExporter.cs      ← экспорт в .txt
├── Yaml/                          ← общий разбор YAML Unity для проверок
│   ├── UnityYamlReader.cs         ← документы, ссылки {fileID, guid}, скалярные значения, подпись владельца
│   └── AssetGuidResolver.cs       ← GUID → путь существующего ассета (кэш на прогон)
└── Checks/
    ├── Assets/                    ← в сборке каркаса
    │   ├── MissingScriptsCheck.cs
    │   ├── BrokenReferencesCheck.cs
    │   └── UnusedOverridesFixer.cs  ← пакетное Remove Unused Overrides
    ├── SelfCheck/                 ← в сборке каркаса
    │   └── SelfChecksCheck.cs
    ├── Addressables/              ← сборка ru.vortex.unity.datatests.addressables
    │   ├── AddressablesCheck.cs
    │   ├── AddressableGroupsCheck.cs
    │   ├── YamlAssetReferenceScanner.cs ← разбор AssetReference, SerializeReference и переопределений
    │   └── AssetReferenceOccurrence.cs
    ├── Database/                  ← сборка ru.vortex.unity.datatests.database
    │   └── GuidPresetsCheck.cs
    ├── Audio/                     ← сборка ru.vortex.unity.datatests.audio
    │   └── SoundSamplesCheck.cs
    ├── Network/                   ← сборка ru.vortex.unity.datatests.network
    │   ├── NetworkHostsCheck.cs
    │   ├── QueryTargetScanner.cs  ← разбор полей QueryTarget: поля, SerializeReference, переопределения
    │   ├── QueryTargetPaths.cs    ← пути полей QueryTarget в типе (рефлексия по правилам сериализации)
    │   └── QueryTargetOccurrence.cs
    ├── AssetSwap/                 ← сборка ru.vortex.unity.datatests.assetswap
    │   └── AssetSwapTargetsCheck.cs
    └── Localization/              ← сборка ru.vortex.unity.datatests.localization
        ├── LocalizationKeysCheck.cs
        ├── LocalizationKeyFields.cs ← пути полей [LocalizationKey] в типе, разрешение типов
        ├── LocaleFontsCheck.cs
        ├── ILocaleTextSource.cs   ← дополнительный источник текстов локалей + приёмник LocaleTextSink
        └── LocalizationPresetAssets.cs ← пресеты локализации любого драйвера: поиск и чтение через SerializedObject
```

Зависимости однонаправленные: окно и страница настроек → контроллер → проверки → модели. Окно только показывает: запуск, исправление и изменение журнала идут через контроллер. Модели неизменяемы, отчёт проверяет себя в конструкторе (уникальность категорий, ссылки находок на объявленные категории).

### Проверка Addressables (`AddressablesCheck`)

Просматривает `.prefab`, `.asset`, `.unity` под `Assets/` текстом YAML, объекты не загружает. Находит каждое значение `m_AssetGUID`:

| Форма | Пример в YAML |
|---|---|
| Поле `AssetReference`, в т. ч. в массивах и структурах | `prefabReference:` → `m_AssetGUID: …` |
| Внутри `[SerializeReference]` | `references.RefIds[i].data.reference.m_AssetGUID`; путь восстанавливается до поля, держащего `rid` |
| Переопределение в экземпляре префаба | `m_Modifications`: `propertyPath: …m_AssetGUID` + `value` |

| Категория | Тяжесть | Условие |
|---|---|---|
| OK | норма | Ассет есть, адрессабл, группа попадает в билд |
| Не адрессабл | ошибка | `AddressableAssetSettings.FindAssetEntry(guid, includeImplicit: true)` не нашёл запись |
| Группа не в билде | ошибка | У группы нет `BundledAssetGroupSchema` или выключен Include In Build |
| Потерян | ошибка | GUID не резолвится в файл |
| Пустая ссылка | предупреждение | `m_AssetGUID` пустой |
| Не разобрано | предупреждение | Значение не похоже на GUID, у переопределения нет `value`, `rid` без поля |

Файлы в бинарной сериализации пропускаются (счётчик «пропущено»).

### Проверка групп (`AddressableGroupsCheck`)

| Категория | Тяжесть | Условие |
|---|---|---|
| OK | норма | В группе есть записи |
| Пустая группа | предупреждение | Ни одной записи |
| Потерянная группа | ошибка | Настройки Addressables ссылаются на удалённый ассет группы |

### Разбор YAML (`UnityYamlReader`)

Общий для проверок разбор текстового YAML без загрузки объектов: документы (class ID, fileID, `m_Name`, `m_GameObject`, `m_Script`, `m_EditorClassIdentifier`, `m_SourcePrefab`), все ссылки `{fileID, guid, type}` — в полях, элементах списков и переопределениях префабов — с путём поля и строкой, и по запросу скалярные значения (в том числе элементы списков строк и пустые ссылки `{fileID: 0}`). Путь поля восстанавливается по отступам блочного YAML (`list[0].field`). `OwnerLabel` подписывает владельца («`Тип @ GameObject`», «`Тип «имя»`», «Экземпляр префаба X») и даёт ключ для копирования — имя типа.

### Missing Scripts (`MissingScriptsCheck`)

Каждая ссылка `m_Script` в `.prefab`, `.unity`, `.asset`, `.playable`.

| Категория | Тяжесть | Условие |
|---|---|---|
| OK | норма | Скрипт найден, класс есть |
| Missing Script | ошибка | GUID скрипта неизвестен проекту или ссылка пустая у MonoBehaviour |
| Класс не найден | ошибка | Файл скрипта есть, класса нет (имя файла ≠ имя класса, ошибка компиляции, класса нет в DLL) |

Имя бывшего класса в подписи — из `m_EditorClassIdentifier`, если Unity его сохранила.

### Broken References (`BrokenReferencesCheck`)

Каждая ссылка `{fileID, guid, type}` в префабах, сценах, ассетах, материалах, анимациях, контроллерах и т. п., кроме `m_Script`. Категории отражают то, что покажет инспектор:

| Категория | Тяжесть | Условие |
|---|---|---|
| OK | норма | Объект есть |
| Missing | ошибка | Файл цели есть, объекта с этим `fileID` в нём нет — инспектор показывает Missing |
| Переопределение без цели | предупреждение | Переопределение экземпляра префаба указывает на объект, которого в исходном префабе нет («Remove Unused Overrides») |
| None (ассета нет) | норма | Ассет удалён: инспектор показывает None — законное пустое значение, в YAML остался GUID |
| Не разобрано | предупреждение | `guid` не похож на GUID |

Наличие объекта проверяется для целей в текстовом YAML. Не проверяются под-объекты импортированных файлов (спрайты текстуры, меши модели) и файлы с экземплярами префабов: id унаследованных объектов вычисляет Unity, в файле их нет. Встроенные ресурсы Unity считаются целыми.

«Исправить» у «Переопределения без цели» (`UnusedOverridesFixer`): для каждого префаба и сцены из находок — встроенное `PrefabUtility.RemoveUnusedOverrides` на всех внешних экземплярах префабов в файле, затем сохранение файла (закрытая сцена открывается на время). Unity чистит экземпляр целиком и заодно удаляет переопределения свойств, которых нет в исходнике, — чуть шире категории. Пропускаются целиком:
- файл, где есть подтверждённое отклонение этой категории: отдельное переопределение не адресуется;
- файл, открытый с несохранёнными изменениями (сцена или режим префаба): сохранение записало бы чужие правки.

Ошибка в одном файле пишется в консоль и не прерывает остальные.

### Database GUIDs (`GuidPresetsCheck`)

Все ассеты-реализации `IRecordPreset` (кроме исключённых папок), не только загружаемые драйвером: пресет, который драйвер не загрузит, — тоже находка.

При активном Addressables-драйвере базы (и `ENABLE_ADDRESSABLES`) проверяется и правило пресета базы: своя запись в Addressables (не через папку — папки в Addressables не встраиваются), ровно одна метка из `DatabaseSettings.databaseLabels`, группа `DatabaseSettings.databaseGroup` (если задана). Правило и ответ даёт пакет базы — `DatabasePresetAddressables.GetState`; проверка знания о драйвере не держит. При Resources-драйвере проверяются только GUID.

| Категория | Тяжесть | Условие |
|---|---|---|
| OK | норма | У пресета нет ни одной находки: GUID уникален, при Addressables-драйвере — правило соблюдено |
| Дубль GUID | ошибка | Тот же GUID у другого пресета — обычно копия ассета (GUID задаётся инициализатором поля). При загрузке базы реестр записей держит первый пресет, индекс пресетов — последний |
| Пустой GUID | ошибка | GUID не задан |
| Не Addressable | ошибка | Addressables-драйвер: пресет не Addressable — драйвер его не загрузит |
| Через папку | ошибка | Addressables-драйвер: пресет Addressable только через запись папки. Не исправляется кнопкой — папку убрать из Addressables вручную (в ней может быть не только база), затем пометить пресет |
| Нет метки базы | ошибка | Addressables-драйвер: своя запись есть, но ни одной метки базы на ней нет — драйвер не загрузит |
| Несколько меток базы | ошибка | Addressables-драйвер: на записи больше одной метки базы — драйвер загрузит пресет по разу на каждую |
| Не в группе базы | ошибка | Addressables-драйвер: группа базы задана, а запись пресета в другой группе |

Цель находок правила — ожидаемые метки базы. Исправление — кнопка «Исправить» или пункт «Mark as DatabasePreset». Находки GUID и правила у одного пресета — отдельные строки (поле `guid` и `Addressables`); нарушение правила у пресета — одна строка, первое по порядку таблицы (приведение исправляет все разом).

«Исправить» у всех нарушений правила, кроме «Через папку», — то же, что пункт «Mark as DatabasePreset», одним кодом (`DatabasePresetAddressables.MarkAsDatabasePresets`): пресет приводится к правилу целиком — нет записи — создаётся в группе базы (не задана — в группе по умолчанию); на записи остаётся ровно одна метка базы (первая по порядку `databaseLabels` из стоящих, нет ни одной — первая метка базы); запись переносится в группу базы, если она задана. Пропускаются, с причиной в итоге в консоли:
- пресет с подтверждённым отклонением этой категории (файл целиком — пометка на уровне ассета);
- пресет, входящий в Addressables через папку: папку убрать из Addressables, иначе своя запись ассета задвоила бы его в сборке.

Нет меток базы, нет Addressable Asset Settings, группа базы задана, но не найдена или только для чтения — ничего не помечается, причина в итоге.

### Sound Samples (`SoundSamplesCheck`)

Пресеты `SoundSamplePreset` и `SoundSampleAddressablePreset` (по YAML, клипы не загружаются).

| Категория | Тяжесть | Условие |
|---|---|---|
| OK | норма | Все слоты с клипами |
| Нет клипов | ошибка | `audioClips` пустой — в рантайме null-клип |
| Пустой слот | ошибка | Слот без клипа (`{fileID: 0}` или пустой `m_AssetGUID`) |
| Потерянный клип | ошибка | GUID клипа без файла |

Адрессабельность клипов проверяет «Addressables».

### Network Hosts (`NetworkHostsCheck`)

Сначала — самопроверка конфигурации связи активного сетевого драйвера (`Network.SelfCheckConfiguration`, README `Core/NetworkSystem`): проверка ядра, затем драйвера. Текст ошибок проверка берёт из лога: на время вызова слушает `Application.logMessageReceived`. Настройки с ошибкой — одна находка, поля `QueryTarget` не проверяются: хосты не с чем сверить.

Затем — каждое поле `QueryTarget` в `.prefab`, `.asset`, `.unity` по YAML, без загрузки объектов:

| Форма | Как находится |
|---|---|
| Поле в компоненте или ScriptableObject, в т. ч. в массивах, списках и вложенных классах | Пути полей `QueryTarget` — рефлексией по типу скрипта, по правилам сериализации Unity |
| Внутри `[SerializeReference]` | Тип — из `references.RefIds[i].type`; путь восстанавливается до поля, держащего `rid` |
| Переопределение `…host` в экземпляре префаба | Тип поля — по объекту исходного префаба (`SerializedObject`); не определился (элемент, добавленный в экземпляре) — по совпадению пути с полем `QueryTarget` любого типа проекта, с пометкой |

Пустой хост Unity пишет без значения, поэтому присутствие цели определяется по полю `method`.

Отдельно — каждый ассет настроек связи проекта (`NetworkSettingsAsset`, кроме исключённых папок): ошибки его окружений и общего списка хостов (`EnvironmentErrors`, та же плашка инспектора). Так видны ассеты неактивных драйверов: самопроверка видит только ассет активного. Ошибки активного ассета при этом показаны дважды — в находке самопроверки и в находке ассета.

И настройка платформы «Allow downloads over HTTP» (`PlayerSettings.insecureHttpOption`; по ней Unity настраивает и cleartext на Android, и ATS на iOS). Ядро сети http не запрещает — это решает платформа:

| Настройка | Находка настройки | Адрес хоста `http://…` в ассете настроек |
|---|---|---|
| Not allowed | OK | ошибка «http-хост при запрете http» — запросы к хосту упадут |
| Development only | OK | предупреждение «http-хост при http только в development» — в релизной сборке запросы упадут |
| Always allowed | предупреждение «Платформа разрешает http» | без находок |

Хост, выключенный в окружении (галочка «Выкл», README `Unity/NetworkSystem`), запросов не получает: его адрес проверкой http пропускается, а пустой адрес у него — не ошибка окружения.

| Категория | Тяжесть | Условие |
|---|---|---|
| OK | норма | Самопроверка настроек прошла (одна находка со списком хостов); ассет настроек без ошибок; платформа запрещает http хотя бы в релизных сборках; хост поля есть в общем списке хостов |
| Настройки связи с ошибками | ошибка | Самопроверка вернула ошибку или драйвер не подключён; в пояснении — ошибки из лога |
| Ассет настроек связи с ошибками | ошибка | У ассета настроек есть ошибки окружений или общего списка хостов |
| Платформа разрешает http | предупреждение | «Allow downloads over HTTP» = Always allowed: http открытым текстом и в релизных сборках |
| http-хост при запрете http | ошибка | Адрес хоста `http://…`, а платформа http запрещает |
| http-хост при http только в development | предупреждение | Адрес хоста `http://…`, а платформа разрешает http только в development-сборках |
| Неизвестный хост | ошибка | Хоста нет в общем списке — запрос упадёт при запуске |
| Пустой хост | предупреждение | Хост не выбран |

Находка по настройкам привязана к ассету выбора драйверов (`DriverConfig`): какой ассет настроек у драйвера, проверка не знает — его имя есть в тексте ошибки. Не видны поля, которые сериализует Odin, и поля автосвойств с `[field: SerializeField]`.

### Self Checks (`SelfChecksCheck`)

Собирает ответы реализаций `ISelfCheck` (см. «Самопроверка объекта»):

| Где | Как находится |
|---|---|
| Типы | `TypeCache`: неабстрактные MonoBehaviour и ScriptableObject с `ISelfCheck` |
| `.prefab`, `.asset` | Отбор по тексту YAML: в файле есть GUID скрипта такого типа либо префаб вложен или унаследован от уже отобранного (`m_SourcePrefab`, транзитивно). Загружаются только отобранные файлы; в префабе проверяются все компоненты с `ISelfCheck`, включая вложенные экземпляры |
| Открытые сцены | Все загруженные сцены в текущем состоянии в памяти, с несохранёнными правками. Экземпляры префабов в сцене проверяются отдельно от префаба-ассета: у них свои переопределения. Новая сцена без файла — в столбце «Файл» её имя с пометкой «не сохранена», перехода по клику нет |

Префаб, открытый в Prefab Mode, проверяется по файлу на диске: несохранённые правки в нём не видны. Закрытые сцены не проверяются.

| Категория | Тяжесть | Условие |
|---|---|---|
| OK | норма | Самопроверка вернула пустой список (одна находка на экземпляр) |
| Ошибка | ошибка | Замечание `Error` |
| Предупреждение | предупреждение | Замечание `Warning` |
| Нет контекста | предупреждение | Замечание `NoContext`: проверку нельзя выполнить без недостающих данных |
| Исключение | ошибка | Самопроверка бросила исключение или вернула `null`; стек — в консоли |

Владелец — «`Тип @ путь/в/иерархии`» или «`Тип «имя»`», ключ владельца — имя типа; поле — `SelfCheckIssue.Field`, пояснение — сообщение замечания.

### AssetSwap Targets (`AssetSwapTargetsCheck`)

Цель подмены AssetSwap — ассет с меткой `AssetGroup{N}` группы из `AssetSwapController.GetGroups` ([AssetSwapSystem](../AssetSwapSystem/README.ru.md)). Метка сверяется точно: поиск Unity по метке — по подстроке. Папки и `.cs` целями не считаются, как и в самом AssetSwap.

Двойник — другой ассет точно такого же типа в папках `Resources`, не являющийся целью подмены. Подмена меняет только цель, а код, берущий ассет по типу (`Resources.LoadAll<T>`), может загрузить двойника с прежним содержимым.

| Категория | Тяжесть | Условие |
|---|---|---|
| OK | норма | У цели нет двойников; цель лежит вне папок `Resources`; цель — не `ScriptableObject` (причина — в пояснении) |
| Двойник цели | ошибка | В папках `Resources` есть другой ассет того же типа, не помеченный целью ни одной группы. Находка на каждого двойника |

- Двойники ищутся только у целей-`ScriptableObject`: для текстур, префабов и прочего «тот же тип в `Resources`» — обычное дело.
- Другая цель подмены (любой группы) двойником не считается: ею подмена управляет.
- Двойник в исключённой папке — тоже находка: в сборку он попадает. Цель в исключённой папке не проверяется.
- Файл находки — цель, владелец — её группы (`Comment (AssetGroupN)`), поле и цель находки — путь двойника.
- Правило поиска — общее с помощником самопроверки: `SelfCheckResourcesDuplicates.FindOthersInResources`.

### Пресеты локализации (`LocalizationPresetAssets`)

Обе проверки локализации работают с `LocalizationPreset` любого драйвера — файлового (Naninovel, `Vortex.NaniExtensions.LocalizationSystem`) и облачного (Google Sheets, `Vortex.Unity.LocalizationSystem`). Типы пресетов не подключаются: ассеты ищутся по имени класса (`t:LocalizationPreset`) и читаются через `SerializedObject` — у обоих драйверов данные лежат одинаково, `localeData[].key` и `localeData[].texts[].language / text`. Ассет с тем же именем класса без `localeData` пропускается. Найдено несколько пресетов — их данные объединяются.

Читается то, что сохранено в ассете: если ассет не перезагружен после правки источника («Load data» / «(Nani) Load data»), проверки видят старые данные. Совпадение ассета с файлами Naninovel проверяет Localization ([DataTestsLocalization](../../NaniExtensions/DataTestsLocalization/README.ru.md)).

### Localization Keys (`LocalizationKeysCheck`)

Значение каждого поля с `[LocalizationKey]` в `.prefab`, `.unity`, `.asset` должно быть среди ключей пресетов локализации — без учёта регистра, как индекс локализации. Иначе в игре покажется `##!ключ!##`.

| Категория | Тяжесть | Условие |
|---|---|---|
| OK | норма | Ключ есть |
| Ключ не найден | ошибка | Ключа нет ни в одном `LocalizationPreset` |

- Пути полей-ключей строятся рефлексией по типу владельца (`LocalizationKeyFields`): публичные и `[SerializeField]` поля, вложенные `[Serializable]`-классы и структуры, массивы и списки строк (`groups[].keys[]`). Тип — из `m_EditorClassIdentifier` или скрипта.
- Читаются прямые поля компонента или ассета, объекты `[SerializeReference]` (тип — из `references.RefIds[i].type`) и переопределения в экземплярах префабов (тип цели — по исходному префабу).
- Ключ рядом с `useLocalization: 0` не проверяется — текст выводится как есть; для переопределений сначала смотрится переопределение флага, затем значение в исходном префабе. Пустой ключ не проверяется.
- Ключи берутся из всех пресетов проекта, в том числе из исключённых папок: пресет — справочник ключей, а не проверяемый файл. Цель находок — первый найденный пресет.
- Вне модели: ключи без атрибута (`UIComponent.SetText` с `useLocalization`), ключи, собираемые в коде (префикс + id, `string.Format`), переопределения внутри `[SerializeReference]` (`managedReferences[…]`).

### Locale Fonts (`LocaleFontsCheck`)

Находка — пара «TMP-шрифт × локаль». Шрифты — те, на которые ссылаются TMP-компоненты префабов и сцен (`m_fontAsset`). Переключения шрифта по языку нет, поэтому любой текст любой локали может попасть в любой шрифт UI; осознанно неподходящие пары (отладочная консоль и т. п.) закрываются подтверждёнными отклонениями.

| Категория | Тяжесть | Условие |
|---|---|---|
| OK | норма | Все символы локали есть |
| Нет символов | ошибка | Символы текстов локали, которых нет ни в шрифте, ни в его fallback'ах (свои `fallbackFontAssetTable`, затем глобальные из TMP Settings). В пояснении — символы с кодами, примеры записей и где шрифт используется |

- Глиф считается как в билде: статический шрифт — только запечённые символы; динамический — запечённые (если атлас не очищается при сборке, `m_ClearDynamicDataOnBuild`) или глиф в исходном файле шрифта (`sourceFontFile`, через `FontEngine`). Динамический шрифт без исходного файла даёт только то, что сохранится в атласе.
- Тексты: записи пресетов локализации (локаль — язык записи; пресет в исключённой папке пропускается) и тексты дополнительных источников `ILocaleTextSource`. Тексты одной локали из разных источников объединяются по её имени.
- Пробельные, управляющие и форматные символы (`ZWSP` и т. п.) не проверяются.
- Каждый исходный файл шрифта загружается в `FontEngine` один раз за прогон.

**Дополнительные источники текстов.** Тексты, которых нет в пресете (например, реплики сценариев Naninovel), добавляет реализация `ILocaleTextSource` из любой сборки: `Collect(settings, sink)` сдаёт тексты в `LocaleTextSink.Add(locale, text, path, key)`, исключённые папки пропускает сама. Реализации находятся через `TypeCache`, нужен публичный конструктор без параметров. Исключение источника прерывает прогон. Пример — `NaniLocaleTextSource` ([DataTestsLocalization](../../NaniExtensions/DataTestsLocalization/README.ru.md)).

---

## Контракт

### Вход
- Файлы проекта под `Assets/` (кроме исключённых папок и того, что Unity не импортирует: сегменты с `.` в начале или `~` в конце).
- Конфигурация Addressables (для проверок Addressables).
- Открытые сцены в текущем состоянии (для Self Checks).
- Группы AssetSwap и метки целей на ассетах (для AssetSwap Targets).
- Ассеты `LocalizationPreset` любого драйвера и тексты источников `ILocaleTextSource`; TMP-шрифты и их исходные файлы (для проверок локализации).

### Выход
- Отчёт в окне и в Project Settings; файл экспорта.
- Запись — журнал отклонений и исключённые папки (`ProjectSettings/DataTestsSettings.asset`). Ассеты проекта меняет только «Исправить».

### Гарантии
- Каждое проверенное значение — ровно одна находка на нарушение (или одна «норма»).
- Отменённый прогон не меняет прежний отчёт.
- Отчёт с находкой на необъявленную категорию не создаётся (исключение в конструкторе).
- Исправление не получает подтверждённых отклонений к исправлению; после него проверка перезапускается.

### Ограничения
- Отчёты не переживают перекомпиляцию и перезапуск редактора.
- Проверки синхронные; на больших проектах прогон занимает время (прогресс-бар с отменой).
- Проверки по YAML не видят ссылок, созданных в коде, адресов строками и ассетов в `Packages/`.
- Self Checks загружает отобранные префабы и ассеты, поэтому медленнее проверок по YAML. Результат зависит от открытых сцен, если самопроверки берут контекст из них.
- Проверки локализации читают сохранённый `LocalizationPreset`: устаревший ассет даёт устаревшую картину. Locale Fonts не знает, какой текст в каком шрифте показывается: проверяет все пары.

---

## Граничные случаи

| Ситуация | Поведение |
|---|---|
| Проверка не запускалась | Окно и Project Settings показывают «не запускалась» |
| Две проверки с одним `Id` | Исключение при поиске проверок |
| Проверка вернула отчёт с чужим `Id` | Исключение, отчёт не сохраняется |
| Отмена в прогресс-баре | Прогон прерван, прежний отчёт остаётся; «Запустить все» прерывает и оставшиеся |
| Слот исключённых папок пуст или не папка | Исключение при запуске |
| Подтверждённая находка больше не встречается | Запись в журнале помечается «возможно, устарело» с датой прогона |
| Находка снова встретилась | Пометка «устарело» снимается |
| Нет `ENABLE_ADDRESSABLES` | Проверки Addressables не компилируются; каркас и остальные проверки работают |
| Нет Addressable Asset Settings | Проверка Addressables падает с подсказкой, где их создать |
| Database GUIDs: Resources-драйвер базы или нет `ENABLE_ADDRESSABLES` | Проверяются только GUID; категории правила остаются в легенде пустыми |
| Database GUIDs: Addressables-драйвер, метки в `DatabaseSettings` не заданы | Ни один пресет не проходит: «Не Addressable», «Через папку» или «Нет метки базы», цель — «метки базы не заданы в DatabaseSettings» |
| Database GUIDs: группа базы в `DatabaseSettings` не задана | Группа не проверяется — «Не в группе базы» не бывает |
| Database GUIDs, «Исправить» без меток базы, без Addressable Asset Settings или с ненайденной группой базы | Ничего не помечено, причина — в итоге в консоли |
| Database GUIDs: пресет в Addressables через папку | «Через папку», кнопкой не исправляется; папку убрать из Addressables, затем пометить |
| Отмена в прогресс-баре исправления | Исправленное остаётся, проверка перезапускается |
| «Исправить»: в файле есть подтверждённое отклонение категории | Файл пропущен целиком, причина — в итоге в консоли |
| «Исправить»: файл открыт с несохранёнными изменениями | Файл пропущен, причина — в итоге |
| Play Mode | Кнопка «Исправить» неактивна |
| Network Hosts: сетевой драйвер не подключён или настройки с ошибкой | Одна находка «Настройки связи с ошибками», поля `QueryTarget` не проверяются; ассеты настроек проверяются |
| Network Hosts: ассет настроек исправлен после неудачной инициализации драйвера | Ошибка «нужна переинициализация»: драйвер перечитывает ассет только при инициализации (перекомпиляция скриптов) |
| Self Checks: в проекте нет реализаций `ISelfCheck` | Пустой отчёт; открытые сцены считаются просмотренными |
| Self Checks: самопроверка бросила исключение или вернула `null` | Находка «Исключение», стек — в консоли; обход продолжается |
| Self Checks: сцена с несохранёнными правками | Проверяется состояние в памяти; сохранение — задача пользователя |
| AssetSwap Targets: групп нет или ни один ассет не помечен целью | Пустой отчёт |
| AssetSwap Targets: два ассета одного типа в `Resources`, оба — цели подмены | Двойниками не считаются |
| Localization Keys: `LocalizationPreset` не найден | Проверка падает с сообщением |
| Пресеты обоих драйверов в проекте | Ключи и тексты объединяются: ключ, который есть только в пресете неактивного драйвера, проходит Localization Keys |
| Цель переопределения — вложенный префаб (`stripped`) | Localization Keys: ключ не проверяется (тип цели не известен) |
| Locale Fonts: шрифт в fallback'е ссылается сам на себя | Цикл обрывается, символ ищется дальше |
| Locale Fonts: нет пресетов и источников текстов | Локалей нет — находок по шрифтам нет |

---

## Публичный API

| Член | Описание |
|---|---|
| `IDataCheck.Id`, `Title`, `Run(settings, progress)` | Контракт проверки |
| `IFixableCheck.CanFix(categoryId)`, `DescribeFix(categoryId)`, `Fix(categoryId, findings, ignored, progress)` | Исправление категории |
| `ICheckProgress.Report(info, progress)` | Шаг прогона; `true` — отменено |
| `DataTestsController.GetChecks()` / `GetCheck(id)` | Найденные проверки |
| `DataTestsController.Run(check)` / `Run<T>()` / `RunAll()` | Запуск; `Run` возвращает отчёт или `null` при отмене |
| `DataTestsController.GetReport(id)` / `GetStatistics(report)` | Последний отчёт и его итог с учётом подтверждённых |
| `DataTestsController.CanFix(id, categoryId)` / `CountFixable(id, categoryId)` / `Fix(id, categoryId)` | Исправление категории последнего отчёта и перезапуск проверки |
| `DataTestsController.Ignore(id, finding)` / `Unignore(id, key)` / `IsIgnored(id, finding)` / `GetIgnored()` | Журнал отклонений |
| `DataTestsController.OnReportChanged` / `OnIgnoredChanged` | События для окон |
| `DataTestsMenu.Root`, `ChecksPriority`, `RunAndShow<T>()` | Пункт меню своей проверки |
| `ProjectFiles.Collect(extensions, settings)` / `IsExcluded(path, settings)` | Файлы проекта с учётом исключений |
| `UnityYamlReader.Read(text, references, onScalar)` / `IsTextYaml(text)` | Разбор YAML: документы, ссылки, скалярные значения |
| `UnityYamlReader.OwnerLabel(doc, gameObjects, scriptNames, out ownerKey)` / `GameObjectNames(docs)` / `FormatPropertyPath(path)` | Подпись владельца и путь поля для находки |
| `AssetGuidResolver.TryResolve(guid, out path)` / `IsGuid(value)` | GUID → путь существующего ассета |
| `ISelfCheck.SelfCheck()` | Самопроверка объекта; пустой список — норма (только редактор) |
| `SelfCheckIssue(field, kind, message)`, `Field`, `Kind`, `Message` | Замечание самопроверки |
| `SelfCheckIssueKind.Error` / `Warning` / `NoContext` | Вид замечания |
| `SelfCheckNesting.AddNested(issues, fieldPath, nested)` | Добавить замечания вложенного `ISelfCheck` с префиксом пути |
| `SelfCheckResourcesDuplicates.AddResourcesDuplicates(issues, asset)` / `Check(asset)` | Ошибка, если ассет в папках `Resources` не единственный своего типа; `Check` — готовый ответ самопроверки для ассета без других правил |
| `SelfCheckResourcesDuplicates.FindOthersInResources(assetPath, type)` / `IsInResources(path)` | Другие ассеты точно такого же типа в папках `Resources`; лежит ли путь в папке `Resources` |
| `LocalObjectIds.Get(obj)` | Id объекта в файле для `FindingLocation.LocalFileId`: ассета и объекта открытой сцены |
| `ILocaleTextSource.Collect(settings, sink)` | Дополнительный источник текстов локалей для Locale Fonts |
| `LocaleTextSink.Add(locale, text, path, key)` | Сдать текст локали: символы и первое место, где каждый встретился |
