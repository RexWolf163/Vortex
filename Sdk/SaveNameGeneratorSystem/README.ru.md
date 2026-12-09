# SaveNameGeneratorSystem

**Namespace:** `Vortex.Sdk.SaveNameGeneratorSystem`, `.Config`, `.Logics`, `.Buffer`, `.Handlers`
**Сборка:** `ru.vortex.sdk.savenamegenerator`
**Расширение Naninovel:** `Vortex.NaniExtensions.SaveNameGeneratorSystem`, сборка `ru.vortex.nani.savenamegenerator` (`Vortex/NaniExtensions/SaveNameGeneratorSystem/`)

## Активация

Пакет подключается через `SdkSettingsSystem`:

- Тоггл: `saveNameGeneratorSdk` в инспекторе ассета `SdkSettings` (по умолчанию выключен)
- Define-символ: `USING_VORTEX_SAVE_NAME_GENERATOR`
- Меню: `Tools → Vortex → Configs → SDK Settings`

Asmdef пакета содержит `defineConstraints: ["USING_VORTEX_SAVE_NAME_GENERATOR"]`. Расширение Naninovel собирается только при обоих дефайнах — `USING_VORTEX_SAVE_NAME_GENERATOR` и `USING_NANINOVELL`, — так что каждый из пакетов выключается независимо. Канон активации — `Vortex/Sdk/SdkSettingsSystem/README.ru.md`.

После включения тоггла и перекомпиляции ассет настроек `Assets/Resources/Settings/SaveNameGeneratorSettings.asset` создаёт контроллер Core Assets: при включённом авторежиме — на перезагрузке домена, иначе — пунктом `Tools → Vortex → Debug → Check Core Assets`.

## Назначение

Строка-имя сейва, сформированная по набору условий и записанная в метаблок сводки (`SaveSummary.Meta`). Условия — логики в ассете настроек, перечисленные по убыванию приоритета: имя даёт первая, вернувшая непустую строку; не ответила ни одна — имя по умолчанию из ассета.

Возможности:
- Список логик в инспекторе (`[SerializeReference]`), порядок списка — приоритет
- Имя по умолчанию и ключ метаблока — в ассете
- Запись на каждом запросе сохранения (`SaveController.OnSaveRequest`) — точкам сохранения о генераторе знать не нужно
- Имя — снимок момента запроса, даже если сохранение исполнится позже из очереди
- Логика буфера: строку задаёт вёрстка хэндлером на включении или код
- Логика Naninovel: имя по играющему сценарию через шаблон
- Свои логики — наследники `SaveNameLogic`

Вне ответственности:
- Отображение имени и его локализация — читатель сводки (UI списка сейвов)
- Тип сейва (`auto` / `manual`) — пакет SaveLoad, метаблок `kind`. Название по типу выводит читатель, когда имя — дефолтное
- Имя, передаваемое в `SaveController.Save(name)`, — пакет его не меняет
- Какое имя действует в момент сохранения при нескольких хэндлерах буфера — вёрстка (см. [Буфер имени](#буфер-имени))

## Зависимости

### Core
- `Vortex.Core.SaveSystem.Bus` — `SaveController` (`OnSaveRequest`, `AddMeta`)
- `Vortex.Core.SaveSystem.Abstraction` — `SaveSummary` (`GetMeta`)
- `Vortex.Core.System` — транзитивно, базовые типы шин

### Unity
- `Vortex.Unity.CoreAssetsSystem` — `ICoreAsset` (автосоздание ассета настроек)
- `Vortex.Unity.UI.UIComponents` — `UIComponent` (`SaveSlotNameView`)
- `Vortex.Unity.EditorTools.Attributes` — `[ClassFilter]`, `[AutoLink]` (`SaveSlotNameView`)

### Sdk
- `Vortex.Sdk.Core.GameCore` — `GameController.OnGameStateChanged`, `GameStates` (сброс буфера)
- `Vortex.Sdk.UIs.SaveLoad.Models` — `SaveSlotData` (`SaveSlotNameView`, только при `USING_VORTEX_SAVE_LOAD_WRAPPER`)
- `Vortex.Sdk.SdkSettingsSystem` — partial `SdkSettings` (тоггл активации)

### Расширение Naninovel
- `Vortex.NaniExtensions.Core` — `NaniWrapper` (`NaniIsPlaying`, `ScriptPlayer`)
- Naninovel Runtime — `Engine.Initialized`, `IScriptPlayer.PlayedScript`

## Использование

### Настройка

1. Включить тоггл в `SdkSettings`, дождаться перекомпиляции и создания ассета.
2. В `SaveNameGeneratorSettings`:
   - `metaKey` — ключ метаблока (по умолчанию `saveName`);
   - `defaultName` — имя, если ни одна логика не ответила; пусто — метаблок в этом случае не пишется;
   - `logics` — логики сверху вниз по убыванию приоритета.

Пример списка: `NaniScriptSaveNameLogic` → `BufferSaveNameLogic`, имя по умолчанию `Game`. Играет сценарий — имя по нему; нет — имя из буфера; буфер пуст — `Game`.

### Чтение имени

```csharp
SaveSummary summary = ...;
string name = SaveNameGenerator.GetName(summary);   // null — метаблока нет (сейв записан без генератора)
string kind = SaveKindController.GetKind(summary);  // пакет SaveLoad: auto / manual / null
```

Имя по умолчанию — сигнал читателю: вывести название с опорой на тип сейва (метаблок `kind`).

`SaveNameGenerator.MetaKey` — ключ метаблока из ассета (null — ассета нет), например для фильтра `SaveListView`.

### Имя в слоте списка сейвов

`SaveSlotNameView` — на префабе слота (или на панели выбранного сейва) рядом с `SaveView`: ссылка на источник `IDataStorage` (`[AutoLink]`), `UIComponent` для текста. Имя выводится как есть. Данные берёт из `SaveSlotData` хранилища на включении и на смене ссылки, как `SaveView`. Нет данных слота, метаблока или ассета настроек — пустой текст. Компилируется только при включённом пакете SaveLoad (`USING_VORTEX_SAVE_LOAD_WRAPPER`).

### Буфер имени

Хэндлер на объекте вёрстки задаёт имя на своём включении:

```
Панель локации «Порт»
└── SaveNameBufferHandler   saveName = "Порт"
```

Из кода:

```csharp
SaveNameBuffer.Set("Арена");   // null или пусто — снять имя
string current = SaveNameBuffer.Value;
```

Наследник хэндлера меняет источник строки:

```csharp
public class LocationSaveNameHandler : SaveNameBufferHandler
{
    [SerializeField] private LocationView location;

    protected override string GetName() => location.Title;
}
```

Буфер — одна строка, «последняя запись побеждает»: владельца, приоритета и стека у него нет. Какое имя действует в данный момент, определяет вёрстка — порядком включения хэндлеров. Выключение хэндлера буфер не трогает. На границе сессии (переход игры в `GameStates.Loading` — новая игра и загрузка сейва) буфер сбрасывается.

### Логика Naninovel

`NaniScriptSaveNameLogic` — поле `pattern` (по умолчанию `Nani_{0}`), `{0}` — ресурсный путь играющего скрипта (`Quests/Intro` → `Nani_Quests/Intro`). Логика применима, когда Naninovel играет (`NaniWrapper.NaniIsPlaying()`: плеер играет, виден выбор или идёт запуск скрипта) и текущий скрипт есть.

### Своя логика

```csharp
[Serializable]
public sealed class DifficultySaveNameLogic : SaveNameLogic
{
    [SerializeField] private string pattern = "{0}";

    // null или пусто — не применимо, опрос идёт к следующей логике
    public override string GetName() =>
        Difficulty.IsSet ? string.Format(pattern, Difficulty.Current) : null;
}
```

Логика вызывается синхронно внутри `SaveController.Save` — вызывать из неё `Save` нельзя (запрос будет отклонён с ошибкой в лог). Логика без состояния между вызовами: всё нужное она читает в момент вызова.

## Архитектура

```
Vortex/Sdk/SaveNameGeneratorSystem/
├── SaveNameGenerator.cs                    ← статический контроллер: подписка на OnSaveRequest, Generate, GetName
├── Config/
│   └── SaveNameGeneratorSettings.cs        ← ассет (ICoreAsset): metaKey, defaultName, logics
├── Logics/
│   ├── SaveNameLogic.cs                    ← база логики: GetName() → строка или null
│   └── BufferSaveNameLogic.cs              ← имя из буфера
├── Buffer/
│   └── SaveNameBuffer.cs                   ← статическая строка буфера, сброс на границе сессии
├── Handlers/
│   └── SaveNameBufferHandler.cs            ← запись в буфер на OnEnable, наследуемый
├── Views/
│   └── SaveSlotNameView.cs                 ← имя сейва в слоте списка (под USING_VORTEX_SAVE_LOAD_WRAPPER)
├── DefineSettings/
│   ├── SdkSettings.SaveNameGenerator.cs    ← partial-кусок SdkSettings (тоггл)
│   └── sdk.settings.system.ext.asmref
└── ru.vortex.sdk.savenamegenerator.asmdef

Vortex/NaniExtensions/SaveNameGeneratorSystem/
├── NaniScriptSaveNameLogic.cs              ← имя по играющему сценарию
└── ru.vortex.nani.savenamegenerator.asmdef ← дефайны генератора и Naninovel
```

Поток записи:

```
SaveController.Save(name)
  └── OnSaveRequest (синхронно, до очереди)
        └── SaveNameGenerator.AddName
              ├── нет ассета / пустой ключ → ошибка в лог, выход
              ├── Generate(): logics[0..n] → первая непустая строка, иначе defaultName
              └── непустой итог → SaveController.AddMeta(metaKey, имя)   ← метаданные запроса
```

## Компоненты

| Класс | Тип | Назначение |
|-------|-----|-----------|
| `SaveNameGenerator` | `static class` | `[RuntimeInitializeOnLoadMethod]` подписка на `SaveController.OnSaveRequest`. `Generate()` — имя для текущего момента (null — нет ассета). `GetName(SaveSummary)` — имя из сводки. `MetaKey` — ключ из ассета. Ассет читается из `Resources/Settings` и кэшируется |
| `SaveNameGeneratorSettings` | `ScriptableObject`, `ICoreAsset` | `MetaKey`, `DefaultName`, `Logics` (`IReadOnlyList<SaveNameLogic>`) |
| `SaveNameLogic` | `abstract class`, `[Serializable]` | `GetName()` → строка или null/пусто (не применимо) |
| `BufferSaveNameLogic` | `SaveNameLogic` | `SaveNameBuffer.Value` |
| `NaniScriptSaveNameLogic` | `SaveNameLogic` | `string.Format(pattern, PlayedScript.Path)`, если Naninovel играет; иначе null |
| `SaveNameBuffer` | `static class` | `Value`, `Set(string)`. Сброс до загрузки первой сцены (`SubsystemRegistration`) и на переходе игры в `GameStates.Loading` |
| `SaveNameBufferHandler` | `MonoBehaviour` | `saveName`; `OnEnable` → `SaveNameBuffer.Set(GetName())`. `protected virtual GetName()` и `OnEnable` — точки расширения |
| `SaveSlotNameView` | `MonoBehaviour` | Имя сейва из `SaveSlotData` хранилища → `UIComponent.SetText` как есть; подписан на `IDataStorage.OnUpdateLink`, на выключении текст очищается. Под `#if USING_VORTEX_SAVE_LOAD_WRAPPER` |
| `SdkSettings` (partial) | — | Поле `saveNameGeneratorSdk` с `[DefineSymbol("USING_VORTEX_SAVE_NAME_GENERATOR")]` |

## Контракт

### Вход
- Запрос сохранения — `SaveController.Save` любой точки сохранения
- Логики и их порядок, имя по умолчанию, ключ — ассет `SaveNameGeneratorSettings`
- Имя буфера — `SaveNameBufferHandler` (вёрстка) или `SaveNameBuffer.Set` (код)

### Выход
- Метаблок `metaKey` в сводке сейва со значением имени
- `SaveNameGenerator.GetName(summary)` — чтение

### Ответственность
| Кто | Отвечает за |
|-----|-------------|
| Пакет | опрос логик по приоритету и запись итога в метаблок |
| Логика | то, что она возвращает, и признак применимости (null / пусто) |
| Вёрстка | содержимое буфера: расстановку хэндлеров и порядок их включения |
| Читатель сводки | отображение и локализацию имени, вывод названия по типу сейва при имени по умолчанию |

### Гарантии
- Логики опрашиваются строго по порядку списка; берётся первая непустая строка
- Имя — снимок момента запроса: пишется в метаданные запроса и едет с операцией через очередь `SaveController`
- Исключение в логике не срывает сохранение: ошибка в лог, опрос идёт дальше; обработчики `OnSaveRequest` изолированы самим `SaveController`
- Подписка идемпотентна (`-=`/`+=`)
- Буфер пуст на старте приложения (в т.ч. при выключенной перезагрузке домена) и после каждой границы сессии
- Значения пишутся как есть: литерал это или ключ локализации — решает читатель

### Ограничения
- Ключ метаблока задаётся в ассете: после его смены имена старых сейвов по новому ключу не читаются (`GetName` вернёт null)
- Переключателя метаблока в `SaveSettings` нет — блок пишется всегда, когда имя непустое
- Логики вызываются синхронно в стеке `SaveController.Save`: `Save` из логики отклоняется, долгая работа в логике задерживает точку сохранения
- Пакет не меняет `SaveSummary.Name` — имя, переданное в `Save`, остаётся как есть

## Граничные случаи

| Ситуация | Поведение |
|----------|-----------|
| Нет ассета настроек | Ошибка в лог на каждом сохранении, сейв пишется без имени; `Generate` и `MetaKey` возвращают null |
| Пустой `metaKey` | Ошибка в лог на каждом сохранении, сейв пишется без имени |
| Ни одна логика не ответила, `defaultName` пуст | Метаблок не пишется |
| Пустая запись списка логик (пустой слот, тип логики потерян после выключения её сборки) | Ошибка в лог с номером записи, опрос идёт к следующей логике |
| Исключение в логике | Ошибка в лог с типом логики и стеком, опрос идёт к следующей логике |
| Слияние ожидающих сохранений одного слота в очереди | Имя — от последнего запроса, как у прочих метаблоков |
| Запрос сохранения отклонён (идёт или ждёт загрузка) | `OnSaveRequest` не поднимается, логики не вызываются |
| Сейв, записанный без генератора | `GetName` возвращает null; `SaveSlotNameView` выводит пустой текст |
| Пакет SaveLoad выключен | `SaveSlotNameView` не компилируется; остальной пакет работает |
| Несколько хэндлеров буфера включились в одном кадре | Действует включившийся последним; порядок `OnEnable` между ними Unity не гарантирует. By design — решается вёрсткой |
| Хэндлер буфера выключен | Буфер не меняется: имя держится до включения следующего хэндлера или сброса; к имени внешнего контекста буфер не возвращается. By design |
| Хэндлер остался включённым через загрузку сейва | После сброса на `Loading` имя заново не выставляется — до его повторного включения сейв получит имя от следующих логик или по умолчанию. By design — решается вёрсткой |
| Сохранение, пока новый скрипт Naninovel грузится через шлюз запуска | Naninovel считается играющим, текущим ещё числится прошлый скрипт — имя по прошлому сценарию. By design |
| Движок Naninovel не поднят (меню до первой игры) | `NaniScriptSaveNameLogic` не применима |
| Нет текущего скрипта (после новой игры) | `NaniScriptSaveNameLogic` не применима |
| Битый шаблон `pattern` (`string.Format` бросает) | Как исключение в логике: ошибка в лог, опрос идёт дальше |
