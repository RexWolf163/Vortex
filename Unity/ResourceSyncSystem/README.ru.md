# ResourceSyncSystem (Unity)

**Пространство имён:** `Vortex.Unity.ResourceSyncSystem`
**Сборка:** `ru.vortex.unity.resourcesync`
**Статус:** экспериментальный

> Пакет собран по ТЗ и проверен оценками кода. Компиляция в редакторе Unity, сценарии приёмки и запросы к реальному серверу пока не проводились. Открытая поверхность может измениться.

---

## Назначение

Unity-слой обновления ресурсов с сервера. Ядро — шина, кэш и контракты — описано в README `Core/ResourceSyncSystem`.

Возможности:

- `ResourceSyncSettings` — ассет настроек: список провайдеров и предел длины записи, плашка ошибок в инспекторе
- `ResourceProvider<TContent>` — базовый класс провайдера: ключ, режим запуска, цель запроса, вид содержимого
- Провайдеры комплекта: `StringProvider` (текст UTF-8) и `TextureProvider` (картинка PNG или JPG)
- Вьюшки комплекта: `ResourceTextView` и `ResourceSpriteView` — показ записи по ключу, пока данных нет — значение по умолчанию
- `ResourceRequestHandler` — запуск провайдера из кнопки или `UnityEvent`
- `[ResourceKey]` — выпадающий список ключей провайдеров с фильтром по виду содержимого
- Самозапуск при загрузке приложения: проверка ассета, передача провайдеров ядру

Вне зоны ответственности:

- Хосты и окружения — сетевые настройки (README `Unity/NetworkSystem`)
- Провайдеры и вьюшки для конкретных задач (баннеры, подмена данных Database) — пакеты-потребители

---

## Зависимости

- `ru.vortex.core.resourcesync` — шина, кэш, контракт провайдера
- `ru.vortex.unity.networksystem` — `QueryTarget`, выпадающий список хостов
- `ru.vortex.unity.CoreAssetsSystem` — `ICoreAsset`, создание ассета
- `ru.vortex.unity.ui.misc` — `UIComponent` во вьюшках
- `ru.vortex.unity.editortools` — `AutoLink`, `ClassLabel`, выпадающие списки
- `ru.vortex.extensions`, `ru.vortex.unity.extensions` — расширения
- Odin Inspector — плашка и отрисовщик ключа

---

## Использование

### Включение и ассет

1. Включить пакет: SdkSettings → тумблер ResourceSync (define `USING_VORTEX_RESOURCE_SYNC`).
2. Ассет `ResourceSyncSettings` создаётся в `Assets/Resources/Settings/` при авторежиме создания ассетов редактора. Иначе — меню `Tools/Vortex/Debug/Check Core Assets`. Открыть ассет — `Tools/Vortex/Configs/ResourceSync Settings`.
3. Добавить провайдеры в список, задать ключ, режим запуска и цель (метод, хост из списка, путь).
4. Предел длины записи в символах — 0 означает «без предела».

Ассет должен быть один, внутри `Resources/` и вне папок `Editor/`. Ошибки настроек видны плашкой над списком; при запуске те же ошибки — fast-fail, ни один провайдер не работает:

- пустой элемент списка (в том числе с потерянным типом);
- пустой или повторяющийся ключ;
- цель не задана или хост пуст;
- два ассета и больше.

Неизвестное имя хоста — fast-fail сетевого ядра при отправке. Для провайдера «при старте» это неудача на первом запуске.

### Свой провайдер

```csharp
[Serializable]                               // обязательно: атрибут не наследуется
public sealed class NewsProvider : ResourceProvider<TextContent>
{
    [SerializeField] private string channel;  // свои поля — любые

    protected override void CreateQuery(Query query, string data)
    {
        // Метод, хост и путь уже поставлены по цели. Не отправлять и не освобождать запрос
        query.SetParameter("channel", channel).SetParameter("lang", data ?? "en");
    }

    public override ResourceParseResult Parse(Query completed, string data, string cached)
    {
        switch (completed.Outcome.Value)
        {
            case QueryOutcome.Success:
                return ResourceParseResult.Success(Encoding.UTF8.GetString(completed.Result.Bytes ?? new byte[0]));
            case QueryOutcome.NotModified:
                return cached != null
                    ? ResourceParseResult.Success(cached)
                    : ResourceParseResult.Failed("304 без записи.");
            default:                         // в том числе Cancelled — только отказ
                return ResourceParseResult.Failed($"Итог сети: {completed.Outcome.Value}.");
        }
    }
}
```

- Наследовать только `ResourceProvider<TContent>`: вид содержимого задаётся типом. Свой вид — наследник `ResourceContent`.
- Переименование или перенос класса — через `[MovedFrom]`, иначе элемент ассета потеряет тип.
- Экземпляр живёт в ассете: рабочее состояние (очередь, объединение запросов) — не в сериализуемых полях.
- Правила реализации — в README `Core/ResourceSyncSystem`, раздел «Провайдер».

### Вьюшки

Добавить `ResourceTextView` или `ResourceSpriteView` на объект с `UIComponent`, выбрать ключ из списка, задать позицию (−1 — все части) и значение по умолчанию.

- Включение → готовность кэша → запись есть — её значение, нет — значение по умолчанию.
- Удача своего ключа — новое значение. Неудача — показ не меняется.
- При выключенном пакете — значение по умолчанию. Компоненты есть всегда: сцены и префабы не теряют скрипт.

**`ResourceTextView`** ставит текст как есть. У `UIComponent` нужно снять `useLocalization`, иначе текст из кэша будет принят за ключ локализации.

**`ResourceSpriteView`**: base64 → байты → своя текстура → свой спрайт.

- Запись не декодировалась — спрайт по умолчанию и предупреждение в лог.
- Владение: у каждой вьюшки своя текстура и спрайт. Прежние уничтожаются при замене значения, свои — при уничтожении вьюшки. Спрайт по умолчанию вьюшке не принадлежит.
- Цена памяти — одна текстура на вьюшку: несколько вьюшек с одним ключом держат несколько копий.

### Запуск из UI

`ResourceRequestHandler`: ключ (`[ResourceKey]`) и `data` в полях.

- `Request()` — ключ и `data` из полей.
- `Request(string data)` — для `UnityEvent<string>`.

### Атрибут ключа

```csharp
[SerializeField, ResourceKey]                        // все ключи
private string anyKey;

[SerializeField, ResourceKey(typeof(TextureContent))] // только провайдеры вида «текстура»
private string imageKey;
```

Ключ не из списка отмечается в инспекторе. Если ассетов настроек два и больше, отрисовщик падает с ошибкой.

### Подробный лог

DebugSettings → Log Settings → тумблер ResourceSync. Работает при включённом общем режиме отладки.

---

## Архитектура

```
ResourceSyncSystem/
├── Attributes/ResourceKeyAttribute.cs       # есть всегда
├── Bootstrap/ResourceSyncLoader.cs          # самозапуск, BeforeSceneLoad
├── Controllers/
│   ├── ResourceSyncSettingsController.cs    # общая проверка ассета (запуск и плашка)
│   └── ImageHeaderController.cs             # размер PNG/JPG по заголовку
├── Debug/                                   # partial DebugSettings: тумблер лога
├── DefineSettings/                          # partial SdkSettings: тумблер пакета
├── Editor/                                  # отрисовщик ключа, поиск ассета, меню
├── Handlers/ResourceRequestHandler.cs       # есть всегда
├── Model/Content/                           # виды содержимого: ResourceContent, TextContent, TextureContent
├── Presets/ResourceSyncSettings.cs
├── Providers/                               # база, StringProvider, TextureProvider
└── Views/                                   # ResourceTextView, ResourceSpriteView — есть всегда
```

Самозапуск:

```
BeforeSceneLoad (пакет включён)
  ├── найти ассет: ровно один, иначе fast-fail
  ├── общая проверка: ошибки → fast-fail с номером и ключом элемента
  └── ResourceSyncBootstrap.Initialize(providers, maxEntryLength) → ядро
```

---

## Контракт

### Провайдеры комплекта

Оба провайдера аргумент запуска `data` не используют. Удача и 304 определяются по итогу сети (`Outcome`), а не по коду ответа.

| Провайдер | Удача | 304 | Остальное |
|---|---|---|---|
| `StringProvider` | Тело как строгий UTF-8; BOM снимается; пустое тело — пустая строка; невалидный UTF-8 — неудача. Charset из `Content-Type` не учитывается | Прежняя запись; без записи — неудача | Неудача |
| `TextureProvider` | Тело — PNG или JPG со сторонами не больше `maxSide`; значение — base64 исходных байтов | Прежняя запись; без записи — неудача | Неудача |

`TextureProvider`:

- Размер читается из заголовка, без декодирования: огромная картинка не занимает память.
- Сигнатура проверяется и при `maxSide = 0`: не картинка — неудача.
- JPEG поддерживается с маркерами SOF0–SOF2 (базовый, расширенный, прогрессивный). Остальные варианты JPEG — неудача.
- Формат «строка = base64 байтов PNG/JPG» — контракт пары `TextureProvider` ↔ `ResourceSpriteView`.

### Рост сохранения

Запись хранится в глобальном сохранении, а оно переписывается целиком при каждой фиксации. base64 больше исходной картинки примерно на треть. Большие текстуры стоит ограничивать: `maxSide` у `TextureProvider` и предел длины записи в ассете.

---

## Ограничения

| Ограничение | Причина |
|---|---|
| Выключение пакета теряет кэш | Глобальное сохранение отбрасывает данные модуля без типа |
| Варианты `SdkSettings.asset` AssetSwap не знают тумблера пакета | Вариант создан до пакета: при смене издателя define может сняться. Включить тумблер в каждом варианте |
| Текст вьюшки не локализуется | Значение приходит с сервера готовым; язык — аргумент `data` своего провайдера |
| Play без перезагрузки домена не поддерживается | Статическое состояние ядра не сбрасывается |

---

## Граничные случаи

| Ситуация | Поведение |
|---|---|
| Ассета нет | Fast-fail самозапуска; `OnReady` не наступит |
| Два ассета | Fast-fail самозапуска и отрисовщика ключа |
| Ошибка в списке провайдеров | Плашка в редакторе; fast-fail при запуске, ни один провайдер не работает |
| Картинка больше `maxSide` | Неудача провайдера, кэш прежний |
| Испорченная запись текстуры в кэше | Спрайт по умолчанию, предупреждение в лог |
| Две вьюшки спрайта с одним ключом | У каждой своя текстура; выключение одной не ломает другую |
| Пакет выключен | Вьюшки показывают значения по умолчанию; `Request` обработчика — неудача «пакет выключен»; ассет остаётся без скрипта, данные на диске сохраняются |
