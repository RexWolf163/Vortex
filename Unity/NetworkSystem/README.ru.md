# NetworkSystem (Unity)

**Пространство имён:** `Vortex.Unity.NetworkSystem`
**Сборка:** `ru.vortex.unity.networksystem`
**Статус:** экспериментальный

> Пакет собран по ТЗ. Вид ассета в инспекторе, выпадающие списки и подсказки не проверялись. Драйверы: UnityWebRequest — в этой сборке (`Drivers/Uwr`, см. его README); мок — отдельная сборка (`Drivers/Mock`, см. его README).

---

## Назначение

Unity-слой сетевого модуля: ассет настроек связи, провайдеры тела на JSON и переключатель подробных логов. Логика запросов — в `ru.vortex.core.networksystem`.

Возможности:

- `NetworkSettingsAsset` — абстрактный `ScriptableObject` с настройками связи; реализует `INetworkSettings` ядра. Конкретный ассет объявляет драйвер-наследник
- `JsonUtilityBodyProvider` — провайдер тела на `JsonUtility`; стоит по умолчанию в новом ассете
- `NewtonsoftBodyProvider` — провайдер тела на Newtonsoft Json, в отдельной сборке
- `[HostField]` — атрибут string-поля: выпадающий список имён хостов из настроек связи
- `QueryTarget` — сериализуемая цель запроса для полей хэндлеров: метод, имя хоста, путь; создаёт запрос
- Переключатель `Network Logs` в отладочных настройках

Вне зоны ответственности:

- Отправка запросов, очередь, повторы, авторизация — ядро
- Транспорт — драйвер

---

## Зависимости

- `ru.vortex.core.networksystem`, `ru.vortex.core.masksystem`
- `ru.vortex.system`, `ru.vortex.app` — регистрация драйвера UnityWebRequest и сигнал выхода из приложения
- `ru.vortex.unity.editortools` — выпадающий список с поиском для `[HostField]` (только в редакторе)
- Odin Inspector — атрибуты инспектора
- `com.unity.nuget.newtonsoft-json` — только для сборки `ru.vortex.unity.networksystem.newtonsoft`: она собирается, если пакет установлен (символ `VORTEX_NETWORK_NEWTONSOFT`)

---

## Использование

### Ассет настроек

| Группа | Поле | По умолчанию |
|---|---|---|
| Куда обращаться | общий список имён хостов | пусто |
| | окружения: ключ и адреса хостов по именам из общего списка | пусто |
| | активное окружение — список из ключей окружений | — |
| Значения запроса по умолчанию | таймаут попытки, секунды | 30 |
| | политика повторов: попыток / база / множитель / максимум / разброс / `Retry-After` | 3 / 1 с / 2 / 30 с / 0.2 / да |
| | заголовки по умолчанию | пусто |
| | HTTP-метод простых запросов | `Post` |
| | провайдер тела по умолчанию | `JsonUtilityBodyProvider` |
| | исключения «маска адреса → провайдер тела» | пусто |
| Ограничения нагрузки | одновременно выполняющихся запросов | 4 |
| | размер тела запроса / ответа | 10 МБ / 20 МБ |
| Защита | правила «маска адреса → провайдер авторизации» | пусто |
| | следовать редиректам для запросов с авторизацией | нет |
| | скрываемые имена заголовков и параметров | `Authorization` |
| | длина тела в логе, символов | 1024 |

Правила проверяются сверху вниз до первого совпадения. У всех окружений должен быть одинаковый набор имён хостов — он задаётся общим списком. Ошибка в настройках — fast-fail при подключении драйвера.

Адреса хостов могут быть `http` и `https`. Разрешён ли http в сборке, решает платформа: настройка Unity «Allow downloads over HTTP» (Player Settings), политики Android и iOS. Если она разрешает http, проверка Network Hosts выдаёт предупреждение (README `Unity/DataTestsSystem`). Токен по http не уходит в любом случае: правило авторизации, совпавшее на http-адресе, — fast-fail.

У каждого адреса хоста в окружении — галочка «Выкл»: хост выключен в этом окружении, запросы к нему не уходят и сразу завершаются итогом `HostDisabled` (README `Core/NetworkSystem`); адрес при этом не используется и не проверяется, может быть пустым. Так сайт отключается для окружений, где он не работает или не должен вмешиваться; потребитель получает «нет данных» без ошибки (ResourceSync — кэш не меняется).

В инспекторе над окружениями — InfoBox с ошибками состава: пустой или повторяющийся ключ окружения, окружение без адресов, имя не из общего списка, пустой адрес у невыключенного хоста, нет адреса для имени из списка. Кнопка «Синхронизировать» добавляет в каждое окружение недостающие имена из общего списка с пустым адресом; лишние имена не удаляет. Те же ошибки входят в самопроверку драйвера (`SelfCheckConfiguration`), поэтому их показывает и проверка Network Hosts (README `Unity/DataTestsSystem`).

### Пример оформления ассета

Два сервера (`api` — игровой API, `cdn` — раздача баннеров) в трёх окружениях:

```
Куда обращаться
  Host Names:            api
                         cdn
  Environments:
    Key: dev             api  → https://dev-api.example.com
                         cdn  → https://dev-cdn.example.com
    Key: mock            api  → https://mock.local
                         cdn  → https://mock.local
    Key: prod            api  → https://api.example.com
                         cdn  → https://cdn.example.com
  [Синхронизировать]
  Active Environment Key: prod
```

Порядок заполнения: имена в «Host Names» → окружения с ключами → «Синхронизировать» (в каждом окружении появятся строки `api` и `cdn` с пустым адресом) → адреса → активное окружение. Запрос называет только имя хоста; адрес ядро берёт из активного окружения, поэтому смена окружения не трогает ни код, ни хэндлеры.

### Цель запроса в хэндлере: `QueryTarget`

Хэндлер хранит, куда и каким методом обращаться, — `QueryTarget`; запрос создаётся при вызове: `Query` одноразовый и в поле не хранится.

| Поле | Смысл | По умолчанию |
|---|---|---|
| `method` | HTTP-метод | `Get` |
| `host` | имя хоста из общего списка настроек связи — выпадающий список `[HostField]` | пусто |
| `path` | путь относительно адреса хоста, без параметров; берётся как есть | пусто |

Схемы, адреса и порта в цели нет: они берутся из активного окружения по имени хоста, поэтому смена окружения не трогает хэндлеры. Параметры, тело, обработчики задаются в цепочке созданного запроса. Значения цель не проверяет: неизвестное имя хоста — fast-fail при запуске запроса.

```csharp
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Unity.NetworkSystem.Model;

public class BannersLoadHandler : MonoBehaviour
{
    [SerializeField] private QueryTarget banners = new(QueryMethod.Get, "cdn", "banners");
    [SerializeField] private QueryTarget events = new(QueryMethod.Post, "api", "events");
}
```

В YAML префаба (метод — номер значения enum: `Get` = 0, `Post` = 1, `Put` = 2, `Patch` = 3, `Delete` = 4, `Head` = 5):

```yaml
  banners:
    method: 0
    host: cdn
    path: banners
  events:
    method: 1
    host: api
    path: events
```

**Альтернатива — три отдельных поля.** Когда цель неудобна (например, метод задаёт код, а в инспекторе только хост и путь), поля объявляются по отдельности, хост — с `[HostField]`:

```csharp
using Vortex.Core.NetworkSystem.Model.Enums;
using Vortex.Unity.NetworkSystem.Attributes;

public class BannersLoadHandler : MonoBehaviour
{
    [SerializeField] private QueryMethod method = QueryMethod.Get;
    [SerializeField, HostField] private string host;           // выпадающий список: api, cdn
    [SerializeField] private string path = "banners";          // относительно хоста, без параметров
}
```

```yaml
  method: 0
  host: cdn
  path: banners
```

Запрос из них собирается цепочкой ядра — `Network.Create(method).SetHost(host).SetPath(path)` (пространства имён `Vortex.Core.NetworkSystem.Bus` и `.Controllers`); дальше всё как в разделе «Вызов запроса».

`[HostField]` внутри ассета настроек берёт имена из его общего списка, в остальных местах — из общих списков всех ассетов настроек связи проекта. Имя, которого нет в списке, рисуется красным с пометкой «нет в настройках связи»; «×» очищает поле. Опечатка в имени, не пойманная в инспекторе, — fast-fail при запуске запроса: «неизвестное имя хоста».

### Вызов запроса

Цели хэндлера, запрос с ожиданием и чтением ответа:

```csharp
using Cysharp.Threading.Tasks;
using Vortex.Core.NetworkSystem.Controllers;   // цепочка SetParameter/…, Send, WaitAsync, Read, GetResult
using Vortex.Core.NetworkSystem.Model;
using Vortex.Core.NetworkSystem.Model.Enums;

private async UniTaskVoid Load()
{
    var query = banners.CreateQuery()           // метод, хост и путь из цели; адрес — из активного окружения
        .SetParameter("lang", "ru")             // параметры — отдельно от пути
        .SetToken(destroyCancellationToken)     // уничтожение хэндлера отменяет запрос
        .Send();

    await query.WaitAsync();                    // отмена, таймаут, ошибки — итог, а не исключение
    if (query.Outcome.Value == QueryOutcome.Success)
    {
        var read = query.Read<BannerList>();    // тело ответа через провайдер тела из настроек
        if (read.Status == ReadStatus.Success)
            Show(read.Value);
        else
            Debug.LogWarning($"Баннеры не разобраны: {read.Message}");
    }
    else
        Debug.LogWarning($"Баннеры не загружены: {query.Outcome.Value}, код {query.Result?.StatusCode}");

    query.GetResult();                          // забрать запрос из реестра — ровно один раз
}
```

Без ожидания — обработчик и автоосвобождение; `GetResult` тогда не вызывается:

```csharp
events.CreateQuery()
    .SetObject(new EventDto { name = "banner_shown" })   // тело — объект через провайдер тела
    .SetAutoRelease(true)                                // сам покинет реестр по завершении
    .OnOutcome(q => Debug.Log($"Событие: {q.Outcome.Value}"))
    .Send();
```

Без цели запрос собирается так же цепочкой ядра: `Network.Create(method).SetHost(host).SetPath(path)` — `CreateQuery()` делает ровно это. Повторы, таймаут, заголовки и авторизация берутся из настроек связи, если запрос не задал своё. Подробно о запросе — в README `Core/NetworkSystem`.

### Подробные логи

Отладочные настройки → `Log Settings` → `Network Logs`. Действует при включённом общем режиме отладки.

---

## Архитектура

```
Unity/NetworkSystem/
├── Attributes/  HostFieldAttribute
├── Config/      NetworkSettingsAsset и элементы его списков
├── Editor/      HostFieldAttributeDrawer — Odin-drawer (#if UNITY_EDITOR)
├── Model/       QueryTarget — цель запроса для полей хэндлеров
├── Providers/   JsonUtilityBodyProvider
├── Newtonsoft/  NewtonsoftBodyProvider — отдельная сборка
├── Debug/       переключатель логов (partial DebugSettings)
└── Drivers/     AttemptState и ResponseFileController (общие для драйверов),
                 Uwr/ — драйвер UnityWebRequest, Mock/ — мок, отдельная сборка
```

Ассет хранит сериализуемые элементы и по требованию собирает из них неизменяемые типы ядра. Собранное кэшируется и сбрасывается при изменении ассета.

---

## Контракт

### Провайдеры тела

| | `JsonUtilityBodyProvider` | `NewtonsoftBodyProvider` |
|---|---|---|
| Что сериализуется | открытые поля и закрытые с `[SerializeField]`, кроме полей только для чтения | свойства и поля по правилам Newtonsoft |
| Корень | только объект; коллекция, строка, число, `bool`, enum — fast-fail | любой |
| Плоская раскладка для `GET` и `HEAD` | по сериализуемым полям верхнего уровня, плюс `DateTime` и `decimal` | по свойствам верхнего уровня; enum — по имени |
| Вложенный объект или коллекция в раскладке | ошибка программиста | ошибка программиста |
| Настройки | — | свои; `JsonConvert.DefaultSettings` проекта не влияют |

Оба пропускают метку порядка байт UTF-8 при разборе и возвращают исход чтения в `ReadResult<T>`, без исключений.

### Ограничения

- `JsonUtility` на JSON другой формы не сообщает об ошибке: чтение вернёт объект с пустыми значениями.
- `JsonUtility` не пишет в JSON `DateTime`, `decimal`, словари и свойства.
- Правка ассета в Play Mode не поддерживается: настройки читаются при подключении драйвера.

---

## Граничные случаи

- **Удалён пакет Newtonsoft.** Сборка провайдера не собирается; ссылка на него в ассете становится пустой, и проверка настроек выдаёт fast-fail.
- **Провайдер тела не умеет плоскую раскладку.** `GET` или `HEAD` с объектом — fast-fail при запуске запроса.
