# ShopSystem

Sdk-пакет фреймворка Vortex: транзакционный движок покупок. Заказ → оплата → выдача, каждый переход фиксируется событием в append-only журнал внутри сейва. Незавершённые покупки восстанавливаются после перезагрузки, идущая покупка прерывается с возвратом оплаты.

## Назначение

- Проведение покупки как стейт-машины с фиксацией каждого перехода в журнал
- Полиморфные логики оплаты и выдачи (`[SerializeReference]`) — обе стороны сделки определяет проект
- Необязательная логика подтверждения намерения перед заказом (UI-диалог, серверный ack)
- Политика поведения после оплаты (`AfterpayMode`), общая на игру: автовыдача с откатом, удержание для повтора, ожидание подтверждения игроком
- Восстановление незавершённых покупок при загрузке сейва — свёрткой журнала
- Отмена идущей покупки: прерывание процесса по токену и возврат оплаты
- Рантайм-индексы для запросов: открытые / готовые к получению / зависшие покупки, история по покупке и по товару
- Готовые логики оплаты: `FreeLogic` (нулевая цена)
- Готовые логики выдачи: `BundleDelivery` (несколько товаров на одну покупку)
- Готовые логики подтверждения: `UIConfirmation` (окно `UIProvider`, см. [Бридж с UI](#бридж-с-ui))

Вне ответственности:

- Конкретные правила списания и выдачи (кошелёк, инвентарь, энтайтлменты) — наследники `PaymentLogic` / `DeliveryLogic` в проекте
- Витрина и UI покупки — потребитель подписывается на реактивное состояние операции
- Серверная верификация платежей: пакет не знает о протоколах, сетевая логика сама сверяет факт списания по `PurchaseGuid`
- Композиция нескольких правил оплаты — у товара одна логика оплаты и одна логика выдачи; несколько правил оплаты собираются одной комбинированной логикой. На стороне выдачи композиция встроена: `BundleDelivery` (см. [Набор](#набор-bundledelivery)). Лимит на количество — не логика, а свойство предмета (`LimitedProperty`), его чтит выдача в инвентарь через верификаторы `CanAdd`

## Зависимости

| Зависимость | Назначение |
|-------------|-----------|
| `ru.vortex.system` | `SystemController`, `Singleton`, `ISystemDriver` |
| `ru.vortex.database` | `Database`, `Record` — каталог товаров |
| `ru.vortex.extensions` | `ListData` / `EnumData`, `InitValve`, `Crypto`, `[POCO]` |
| `ru.vortex.unity.database` | `RecordPreset<T>` — пресет товара |
| `ru.vortex.unity.extensions` | `SoData` — база `RecordPreset` |
| `ru.vortex.unity.editortools` | `[ToggleButton]` в тумблере `SdkSettings` |
| `ru.vortex.unity.CoreAssetsSystem` | `ICoreAsset` — автосоздание ассета настроек |
| `ru.vortex.sdk.game.core` | `GameController`, `GameModel.IGameData`, `PlayTime` / `AppTime` |
| `ru.vortex.apploader` | `Loader` — каталог наполняется этапом загрузчика (`RunAsync`) |
| `ru.vortex.uiprovider` | `UIProvider` — окно подтверждения `UIConfirmation` |
| `ru.vortex.sdk.itemssystem`, `ru.vortex.sdk.inventorysystem` | Бридж с инвентарём (за `USING_VORTEX_ITEMS`) |
| UniTask | Асинхронные логики оплаты и выдачи |
| Sirenix Odin Inspector | `[SerializeReference]`-пикер, `[InfoBox]`, `[HideReferenceObjectPicker]` |

Assembly: `ru.vortex.sdk.shopsystem`. Весь код пакета закрыт `#if USING_VORTEX_SHOP`; символ включается тумблером `shopSdk` в ассете `SdkSettings`.

## Использование

### 1. Ассет настроек

`ShopSettings` реализует `ICoreAsset` и создаётся автоматически в `Assets/Resources/Settings/`. Если автосоздание выключено — `Tools → Vortex → Debug → Check Core Assets`. В ассете выбирается `AfterpayMode`.

### 2. Регистрация драйвера

В ассете `DriverConfig`: **Reload** → для системы `ShopBus` выбрать драйвер `ShopController` → **Save Config**. Без записи в конфиге `SetDriver` отклонит регистрацию, и обращения к шине упадут с `NullReferenceException`.

### 3. Логики и товары

Реализовать наследников `PaymentLogic` и `DeliveryLogic` (см. API Reference), пометив классы `[Serializable]` — иначе они не появятся в `[SerializeReference]`-пикере.

Товар: `Assets → Create → Database → ShopItem`. В пресете задать обе логики, при необходимости — логику подтверждения (`ConfirmationLogic`, пусто — без подтверждения) и `hiddenInShowcase`. Пресет регистрируется в `Database` как обычная запись.

### 4. Покупка

```csharp
public async void OnBuyClicked(string itemGuid)
{
    if (ShopBus.IsBusy)
    {
        ui.ShowBusyHint();
        return;
    }

    var operation = await ShopBus.Buy(itemGuid, count: 1);
    if (operation == null) return;                 // неизвестный товар

    switch (operation.State.Value)
    {
        case PurchaseState.Delivered: ui.ShowSuccess();          break;
        case PurchaseState.Ready:     ui.ShowClaimButton(operation); break;
        case PurchaseState.Pending:   ui.ShowRetryButton(operation); break;
        case PurchaseState.NotStarted:
        case PurchaseState.Cancelled: ui.ShowRefusal();          break;
    }
}
```

### 5. Реакция UI на состояние

`ShopOperation.State` реактивен — UI подписывается и не опрашивает:

```csharp
private void Bind(ShopOperation operation)
{
    operation.State.OnUpdate += OnStateChanged;
}

private void OnStateChanged(PurchaseState state) => view.Apply(state);
```

### 6. Незавершённые покупки

Восстановление открытых покупок запускается автоматически при загрузке: `Ordered` и `Paid` доигрываются, `Pending` получает одну попытку выдачи (по политике `AfterpayMode`), `Ready` не трогается. UI показывает то, что осталось в равновесии:

```csharp
foreach (var operation in ShopOperationsBus.GetReady())
    ui.AddClaimCard(operation);       // → ShopBus.ConfirmDelivery(operation)

foreach (var operation in ShopOperationsBus.GetOpen())
    if (operation.State.Value == PurchaseState.Pending)
        ui.AddRetryCard(operation);   // → ShopBus.RetryDelivery(operation)
```

### 7. Отмена

```csharp
ShopBus.CancelWithRefund(operation);
```

Прерывает процесс, если он идёт по этой покупке, дожидается размотки и затем возвращает оплату (`Paid` / `Ready` / `Pending`) либо закрывает заказ как `Cancelled` (`Ordered`).

## Архитектура

### Конфигурация и каталог

```
ShopItemPreset (ScriptableObject)             ← конфиг дизайнера
   ├─ [SerializeReference] PaymentLogic       ← списание / возврат
   ├─ [SerializeReference] DeliveryLogic      ← выдача
   ├─ [SerializeReference] ConfirmationLogic  ← подтверждение намерения (необязательно)
   └─ hiddenInShowcase
            │  CopyFrom при построении записи (RecordTypes.Singleton)
            ▼
      ShopItemModel : Record  ──────────────► каталог: ShopBus.Instance.ShopItems
```

### Две шины

Проводка и учёт разделены: одна шина меняет состояние сделки, вторая только читает данные.

| Шина | Домен | Состав |
|------|-------|--------|
| `ShopBus` | Проводка | `Buy`, `BuyForget`, `ConfirmDelivery`, `RetryDelivery`, `CancelWithRefund`, `RestoreOperation`, `IsBusy`, каталог |
| `ShopOperationsBus` | Учёт (read-only) + реактив | `GetOpen`, `GetReady`, `GetStuck`, `GetOperation`, `GetHistory`, `GetPurchaseHistory`, `GetGoodsHistory`; события `OnOperationStateChanged`, `OnNewOperationStarted`, `OnOperationCompleted` |

### Данные и восстановление

```
ShopController (драйвер ShopBus)
       │  каждый переход состояния
       ▼
ShopTransactionEvent ──► ShopOperations.Events      ← журнал, входит в тело сейва
                                │
                                │  свёртка на NewGame / OnLoad
                                ▼
        Operations          — свёрнутая покупка по PurchaseGuid
        Transactions        — события по PurchaseGuid
        GoodsOperations     — покупки по ItemGuid
                                │
                                ▼
                    открытые покупки доигрываются автоматически
```

Источник истины — журнал `Events`. Три индекса производны от него, в сейв не входят и пересобираются при каждой загрузке. Журнал и списки индексов закрыты owner-ключом контроллера: извне пакета их не изменить.

### Стейт-машина

```
Buy: CanPay → CanDelivery → Confirm (если задана) ──отказ──► NotStarted (в журнал не пишется)
   │ все пройдены
   ▼
Ordered ──оплата ok──► Paid ──┬─ AfterpayMode.Ready ────────► Ready ──ConfirmDelivery──► Delivered
   │                          │
   │ оплата отклонена         ├─ выдача успешна ────────────► Delivered
   ▼                          │
Cancelled                     └─ выдача недоступна/сорвалась:
                                    Pending  → Pending ──RetryDelivery──► Delivered
                                    Rollback → возврат ──► Refunded (успех) / Failed (отказ)
                                    Ready    → состояние не меняется
```

`Ordered` и `Paid` прогоняются автоматически. `Ready` и `Pending` — равновесные: автопрогон на них останавливается. `Ready` двигает только `ConfirmDelivery`. `Pending` двигает `RetryDelivery`, а также восстановление при загрузке — одной попыткой выдачи. Оба состояния `CancelWithRefund` переводит в возврат.

## Ключевые концепции

| Концепция | Описание |
|-----------|----------|
| Товар (`ShopItemModel`) | Неизменяемая запись каталога с двумя логиками. Строится из `ShopItemPreset`, тип записи — `Singleton` |
| Логика оплаты (`PaymentLogic`) | Списание и возврат. Обязательна; бесплатный товар — `FreeLogic`, не `null` |
| Логика выдачи (`DeliveryLogic`) | Передача товара игроку. Обязательна; несколько товаров на покупку — `BundleDelivery` |
| Логика подтверждения (`ConfirmationLogic`) | Подтверждение намерения перед заказом. Необязательна: `null` — без подтверждения; отказ → `NotStarted`. Вызывается только в пути покупки, витриной — нет |
| Операция (`ShopOperation`) | Рантайм-модель покупки с реактивным `State` (`EnumData<PurchaseState>`) |
| Опорные значения (`PayValue` / `BuyValue`) | При заказе — `GetCount()` логик, то есть значение на пачку (у `FreeLogic` — 1). Логика вправе переписать их при оплате или выдаче: встроенные логики инвентаря пишут итог сделки (× число пачек), в наборе `BuyValue` остаётся от последнего элемента, который его пишет. Поэтому события одной покупки могут нести разные значения |
| Событие (`ShopTransactionEvent`) | Неизменяемая запись журнала: состояние, значения сделки, три оси времени |
| Журнал (`Events`) | Append-only список событий со сквозным `Sequence`. Источник истины, входит в сейв |
| Политика (`AfterpayMode`) | Что делать после оплаты, если выдача не состоялась. Глобальна на игру |

## Состояния покупки

| Состояние | Смысл | Терминальное |
|-----------|-------|--------------|
| `Ordered` | Заказ заведён, предпроверки и подтверждение пройдены, оплата не проводилась | — |
| `Paid` | Оплата подтверждена | — |
| `Ready` | Оплачено, выдача ждёт подтверждения игроком | — (равновесное) |
| `Pending` | Выдача сорвалась, покупка удерживается для повтора | — (равновесное) |
| `Delivered` | Товар выдан | да |
| `Refunded` | Оплата возвращена | да |
| `Cancelled` | Оплата не прошла, ничего не списано | да |
| `Failed` | Ни выдать, ни вернуть: у товара нет логик либо возврат отклонён | да |
| `NotStarted` | Прерывание на предпроверках или отказ подтверждения. **В журнал не пишется** | — |

## Политика AfterpayMode

Применяется к автоматической выдаче из `Paid`, к `RetryDelivery` и к попытке выдачи `Pending` при восстановлении: при `Rollback` неудачный повтор возвращает оплату, при `Pending` и `Ready` покупка остаётся в `Pending`. Под политику не попадает только `ConfirmDelivery`: при неудаче покупка остаётся в `Ready`.

| Режим | Поведение |
|-------|-----------|
| `Rollback` | Автовыдача. При отказе — возврат оплаты (`Refunded`, при отклонённом возврате — `Failed`) |
| `Pending` | Автовыдача. При отказе — удержание в `Pending` для внешнего повтора |
| `Ready` | Автовыдачи нет: `Paid` сразу переводится в `Ready`, выдачу инициирует игрок |

## Критические требования

1. **Обе логики обязательны.** Товар без `PaymentLogic` или `DeliveryLogic` нефункционален: покупка закрывается как `Failed` до списания. Бесплатный товар собирается отдельной логикой (`FreeLogic`), а не `null`-ссылкой.
2. **Из `Ready` выдачу инициирует только игрок.** Восстановление и автопрогон `Ready` не двигают — иначе подтверждение обходится при перезагрузке.
3. **Каждый шаг обязан менять состояние или заканчиваться в равновесии.** Логика, вернувшая `false` без последующего перехода, зациклила бы автопрогон. Поэтому возврат оплаты терминализует всегда: успех → `Refunded`, отказ → `Failed`.
4. **Один активный интерактивный процесс.** `Buy` / `BuyForget` / `ConfirmDelivery` / `RetryDelivery` отбиваются, пока предыдущий не завершился. Проверять заранее — `ShopBus.IsBusy`. Восстановление после загрузки под этот флаг не попадает (см. «Ограничения»).
5. **Отмена не отменяет возврат.** Токен отмены прокидывается в `CanPay` / `MakePay` / `CanDelivery` / `MakeDelivery`, но **не** в `MakeRefund`: компенсирующее действие обязано доиграть до конца.
6. **Для несетевой оплаты переход `Ordered → Paid` держать синхронным.** Сетевая логика обязана быть готова свериться по `PurchaseGuid` после прерывания или перезапуска.

## Контракт

### Вход

- Ассет `ShopSettings` с выбранным `AfterpayMode` (создаётся автоматически, см. «Использование»)
- Ассеты `ShopItemPreset` с заполненными логиками оплаты и выдачи, зарегистрированные в `Database`
- Драйвер `ShopController`, назначенный `ShopBus` в `DriverConfig`
- Загруженная игровая сессия: журнал живёт в `GameModel`

### Выход

- `ShopBus.Buy` / `BuyForget` → `ShopOperation` с реактивным `State`, либо `null` (занято или неизвестный товар)
- Журнал `ShopOperations.Events` в теле сейва
- Запросы `ShopOperationsBus` — срезы по индексам
- Статик-события `ShopOperationsBus`: `OnOperationStateChanged` (любой коммит), `OnNewOperationStarted` (создание), `OnOperationCompleted` (терминал)

### Гарантии

- Каждый переход состояния фиксируется ровно одним событием со сквозным монотонным `Sequence`
- Событие самодостаточно: содержит guid покупки и товара, состояние, значения сделки и три оси времени (UTC-секунды, `PlayTime`, `AppTime`)
- Журнал закрыт owner-ключом: мутация возможна только из контроллера пакета
- Индексы полностью восстанавливаются из журнала при каждой загрузке; при нарушении сквозной нумерации в лог пишется ошибка
- Автопрогон завершается на терминальном состоянии, на равновесии (`Ready` / `Pending`) или на отмене. Исключение — исключение логики в выдаче или возврате из `Paid` (см. «Ограничения»)
- Исключение логики в остальных шагах не рвёт процесс: логируется, покупка остаётся в текущем состоянии. В предпроверке или подтверждении — покупка не начинается и в журнал не пишется (возвращённая операция остаётся в начальном `Ordered`); в оплате — покупка остаётся `Ordered` и видна в `GetOpen`; в выдаче из `Pending` / `Ready` — остаётся в своём равновесии
- Отмена не оставляет промежуточных состояний: процесс разматывается до границы состояния, и только потом принимается решение о возврате

### Ограничения

- **Один активный процесс.** Параллельные интерактивные покупки не поддерживаются.
- **`NotStarted` не журналируется.** Покупка, отклонённая предпроверками, не попадает ни в один индекс.
- **Политика не снапшотится.** Открытая покупка доигрывает по текущему значению `AfterpayMode`, а не по тому, что действовало при заказе.
- **Одна логика оплаты на товар.** Комбинации правил собираются внутри одной логики.
- **Исключение в выдаче или возврате из `Paid` — осознанный fail-fast.** При политиках `Rollback` и `Pending` покупка остаётся в `Paid`, и автопрогон повторяет шаг без выхода: с синхронными логиками главный поток зависает, ошибка повторяется в логе. Так сбой выдачи после оплаты не проходит молча на тестировании. Если такая покупка попала в сейв (асинхронная оплата), зависание повторится при загрузке. При политике `Ready` логика из `Paid` не вызывается.
- **Набор не атомарен.** У логик выдачи нет отката: если элемент `BundleDelivery` отказал после оплаты, уже выданные элементы остаются у игрока. Совместную предпроверку дают только логики, переопределившие проверку с резервом (см. [Набор](#набор-bundledelivery)).
- **Статики `ShopBus` не защищены от отсутствующего драйвера** (кроме `IsBusy`): обращение до регистрации даёт `NullReferenceException`.
- **Восстановление не отменяемо и не занимает `IsBusy`.** Оно идёт на локальном токене, под `CancelWithRefund` не попадает и интерактивные вызовы не блокирует. Со встроенными синхронными логиками оно завершается внутри загрузки; с асинхронными может идти параллельно с интерактивным процессом.

## API Reference

```csharp
// ── Проводка ──────────────────────────────────────────────────────────────
// Первый параметр — guid ТОВАРА (ShopItemModel.GuidPreset), не покупки
UniTask<ShopOperation> ShopBus.Buy(string itemGuid, int count);
ShopOperation          ShopBus.BuyForget(string itemGuid, int count);

void ShopBus.ConfirmDelivery(ShopOperation operation);   // из Ready
void ShopBus.RetryDelivery(ShopOperation operation);     // из Pending
void ShopBus.CancelWithRefund(ShopOperation operation);  // прерывание + возврат
void ShopBus.RestoreOperation(ShopOperation operation);  // доигрывание открытой

bool ShopBus.IsBusy;                                     // пред-проверка занятости
IReadOnlyDictionary<string, ShopItemModel> ShopBus.Instance.ShopItems;

// Готовность: InitValve — только Subscribe/Unsubscribe, оператора += нет
ShopBus.OnReady.Subscribe(OnShopReady);

// ── Учёт (read-only) ──────────────────────────────────────────────────────
IReadOnlyList<ShopOperation> ShopOperationsBus.GetOpen();    // Ordered/Paid/Ready/Pending
IReadOnlyList<ShopOperation> ShopOperationsBus.GetReady();   // ждут подтверждения
IReadOnlyList<ShopOperation> ShopOperationsBus.GetStuck();   // Failed — на разбор

ShopOperation                       ShopOperationsBus.GetOperation(string purchaseGuid);
ListData<ShopTransactionEvent>      ShopOperationsBus.GetHistory();
ListData<ShopTransactionEvent>      ShopOperationsBus.GetPurchaseHistory(string purchaseGuid);
ListData<ShopOperation>             ShopOperationsBus.GetGoodsHistory(string itemGuid);

ShopOperationsBus.OnReady.Subscribe(OnDataReady);

// ── Реактив операций (статик-события шины; подписчик отписывается сам) ─────
// Поднимаются по успешной записи коммита; на загрузке (пересборка индексов) НЕ переигрывают историю.
ShopOperationsBus.OnOperationStateChanged += op => { }; // любой коммит: смена состояния ИЛИ создание
ShopOperationsBus.OnNewOperationStarted   += op => { }; // «чистое» создание — первый коммит операции
ShopOperationsBus.OnOperationCompleted    += op => { }; // «чистый» терминал: Delivered/Refunded/Cancelled/Failed

// ── Логика оплаты (реализуется в проекте) ────────────────────────────────
public class GoldPayment : PaymentLogic
{
    [SerializeField] private int price = 100;

    public override int GetCount() => price;

    public override UniTask<bool> CanPay(string guid, int count, CancellationToken ct)
        => UniTask.FromResult(Wallet.Gold >= price * count);

    public override UniTask<bool> MakePay(ShopOperation operation, CancellationToken ct)
        => UniTask.FromResult(Wallet.TrySpend(price * operation.RequestedCount));

    // Токена отмены нет: возврат обязан доиграть до конца. Сумма — от своей цены, как у
    // PayWithItemsPayment: PayValue логика вправе переписать итогом сделки (см. «Опорные значения»)
    public override UniTask<bool> MakeRefund(ShopOperation operation)
        => UniTask.FromResult(Wallet.Refund(price * operation.RequestedCount));
}

// ── Логика выдачи (реализуется в проекте) ────────────────────────────────
public class ItemDelivery : DeliveryLogic
{
    [SerializeField] private string itemId;
    [SerializeField] private int amount = 1;

    public override int GetCount() => amount;

    public override UniTask<bool> CanDelivery(string guid, int count, CancellationToken ct)
        => UniTask.FromResult(Inventory.HasSlots(amount * count));

    public override UniTask<bool> MakeDelivery(ShopOperation operation, CancellationToken ct)
        => UniTask.FromResult(Inventory.Give(itemId, amount * operation.RequestedCount));

    // Необязательно: проверка в наборе вместе с другими элементами, делящими тот же ресурс
    public override UniTask<bool> CanDelivery(string guid, int count, DeliveryReservation reservation,
        CancellationToken ct)
    {
        var claimed = reservation.Claims<List<int>>(Inventory);   // слоты, заявленные до этого элемента
        var mine = amount * count;
        if (!Inventory.HasSlots(claimed.Sum() + mine))
            return UniTask.FromResult(false);
        claimed.Add(mine);
        return UniTask.FromResult(true);
    }
}
```

## Граничные случаи

| Ситуация | Поведение |
|----------|-----------|
| Ассет `ShopSettings` отсутствует | Исключение при подключении драйвера (fail-fast на старте) |
| Драйвер не назначен в `DriverConfig` | `SetDriver` возвращает `false`; обращения к статикам `ShopBus` → `NullReferenceException` |
| Два пресета с одинаковым guid | Исключение при наполнении каталога (`RunAsync`, этап загрузчика): каталог наполнен частично, `OnReady` не открывается |
| Неизвестный `itemGuid` в `Buy` | Лог ошибки, возврат `null` |
| Товар без логики оплаты или выдачи | Покупка сразу закрывается как `Failed` с записью в журнал, списания нет |
| Повторный вызов при активном процессе | Предупреждение в лог; `Buy` / `BuyForget` → `null`, `Confirm` / `Retry` → без действия |
| Предпроверка отклонила покупку | `NotStarted`, в журнал не пишется, в индексах отсутствует |
| Логика бросила исключение | Логируется, покупка остаётся в текущем состоянии (подробно — «Гарантии»). В выдаче или возврате из `Paid` при `Rollback` / `Pending` — повтор шага без выхода (fail-fast, см. «Ограничения») |
| Отмена во время оплаты | Логика получает `OperationCanceledException`; по факту состояния — возврат либо `Cancelled` |
| Отмена до записи заказа (`BuyForget`, идут предпроверки или подтверждение) | Процесс прерывается, в журнал пишется `Cancelled` без предшествующего `Ordered` |
| Возврат отклонён логикой | Покупка закрывается как `Failed` и попадает в `GetStuck` |
| Товар пропал/сломан к моменту восстановления | Лог ошибки, покупка не прогоняется и остаётся в текущем состоянии |
| Нарушена сквозная нумерация журнала | Ошибка в лог один раз, свёртка продолжается |
| Запрос к `ShopOperationsBus` до загрузки сессии | `GetOpen` → `null`, остальные геттеры → `null` |
| Огромная цена × количество пачек | Опорные значения и все умножения бриджа считаются в `long` (`PayValue`/`BuyValue`, агрегатные операции инвентаря). Переполнение `int` в отрицательное (и бесплатная покупка на нём) исключено |
| `BundleDelivery` пуст или с пустым элементом (утрачен тип) | Ошибка в лог, `CanDelivery` → `false`: покупка не начинается |
| Элемент `BundleDelivery` отказал после оплаты | Ошибка с индексом элемента; выданные ранее остаются; покупка идёт по `AfterpayMode`. `RetryDelivery` в том же сеансе выдаёт только оставшиеся элементы, после перезапуска — все заново |
| Выдаваемое не вмещается в инвентарь | `CanDelivery` отклоняет покупку **до оплаты** (`CanAdd` — тихая проба без создания предмета, по верификаторам). Стандартное «нет места». При оплате из того же инвентаря непотраченная валюта на момент проверки считается занимающей место — сперва освободить, потом купить. `AddCount` вдобавок атомарен (откат), так что дублирования нет и на редком пути отказа после оплаты. В наборе элементы `AddToInventoryDelivery` проверяются вместе: партии в один инвентарь делят одно место (см. [Набор](#набор-bundledelivery)) |

## Набор (`BundleDelivery`)

Одна покупка выдаёт несколько товаров. Набор — логика выдачи со списком других логик выдачи (`[SerializeReference] DeliveryLogic[]`), у каждой свои настройки: предмет в инвентарь, параметр героя, DLC — что угодно. Наборы вкладываются друг в друга.

| Шаг | Поведение |
|-----|-----------|
| `CanDelivery` (до оплаты) | Совместная проверка: все элементы, включая вложенные наборы, проверяются с одним резервом (`DeliveryReservation`); один отказ — покупка не начинается |
| `MakeDelivery` | Элементы выдаются по порядку списка; на первом отказе — ошибка с индексом и `false` |
| Повторная выдача (`RetryDelivery`) | Элементы, уже выданные по этому `PurchaseGuid`, пропускаются. Память живёт до конца сеанса и очищается при полной выдаче |
| `GetCount()` | `1` — набор одна пачка; количество каждого товара задаёт его собственная логика |
| `GetItemGuid()` | `null` — логика не предметная; состав для UI — `Items` |

Отката у логик выдачи нет, поэтому отказ в середине набора оставляет выданные элементы у игрока. Предпроверка всех элементов до оплаты делает этот путь редким; поэтому память выданных элементов не сохраняется, и после перезапуска `RetryDelivery` выдаёт набор заново целиком.

**Совместная проверка.** Элементы набора могут делить один ресурс: место в инвентаре, лимит предмета. Проверенные по отдельности, они проходили бы предпроверку, а вместе не помещались: первый выдавался бы, второй отказывал уже после оплаты, а при `Rollback` игрок получал бы и возврат, и выданное. Поэтому набор проверяет элементы с общим резервом:

- `DeliveryReservation` — заявки элементов, уже прошедших проверку. Хранятся по паре «ресурс + тип заявки»; что это за ресурс, знает только логика, которая пишет заявку. Резерв живёт одну проверку и ничего не бронирует на деле.
- `DeliveryLogic.CanDelivery(guid, count, reservation, ct)` — проверка с резервом. По умолчанию вызывает обычную `CanDelivery`: логика ни с кем ресурс не делит. Логика, делящая ресурс, переопределяет её: проверяет себя вместе с заявками и при успехе дописывает свою.
- `AddToInventoryDelivery` переопределяет её: партии в один торгующий инвентарь проверяются вместе через `CanAddAll` инвентаря. Совместность считают верификаторы инвентаря (`CanPlaceAll`).

Своя логика выдачи, делящая ресурс с другими элементами, тоже должна переопределить проверку с резервом, иначе в наборе она проверяется сама по себе.

## Бридж с инвентарём

Опциональная интеграция с пакетом инвентарей — папка `InventoryBridge/`, за `#if USING_VORTEX_ITEMS && USING_VORTEX_SHOP`. Магазин ссылается на `InventorySystem`/`ItemsSystem` (сборки пустые при выключенном define, ссылка безвредна).

| Единица | Роль |
|---------|------|
| `TradingInventory` | Статик-событие `OnRequested` — «какой инвентарь сейчас торгует». Магазин не знает, где живёт инвентарь игрока; отвечает подписчик из L4 (из своего `IGameData`-модуля, активного персонажа и т.п.). Один активный процесс контроллера делает ответ однозначным |
| `AddToInventoryDelivery : DeliveryLogic` | Выдаёт купленный предмет (`[DbRecord]`) в торгующий инвентарь через `AddCount`. В наборе проверяется вместе с другими партиями в тот же инвентарь (`CanAddAll`) |
| `PayWithItemsPayment : PaymentLogic` | Оплата предметами-валютой (`[DbRecord]`, любой предмет — монеты, ключи): списание `RemoveCount` и возврат `AddCount` идут сквозь стеки |

L4 отвечает на событие как ему удобно — идентичность инвентаря не заводится (ни guid, ни маркеров): системные инвентари адресуются типом `IGameData`-модуля, эмбед — ссылкой через хозяина.

## Бридж с UI

Папка `UIBridge/` — готовая логика подтверждения через окно `UIProvider`.

| Единица | Роль |
|---------|------|
| `UIConfirmation : ConfirmationLogic` | Открывает заданное окно (`[DbRecord]` на `UserInterfaceData`) и ждёт вердикта; по ответу или отмене процесса окно закрывается. Ожидание одно на магазин — у контроллера один активный процесс |
| `UIConfirmationHandler` | Компонент окна: `Approve` / `Decline` вешаются на кнопки и передают вердикт. Как `IDataStorage` отдаёт подтверждаемый `ShopItemModel` для вью окна |

Вердикт приходит только через `Approve` / `Decline`. Окно, закрытое иначе (например, общей кнопкой закрытия `CallUIClose`), ожидание не завершает: магазин остаётся занятым (`IsBusy`) до отмены процесса. Закрытие окна подтверждения собирать на `Decline`.

## Файловая структура

```
ShopSystem/
├── IShopController.cs                    # контракт драйвера проводки
├── IShopTransactionsController.cs        # контракт писателя журнала
├── Bus/
│   ├── ShopBus.cs                        # проводка: покупка, выдача, отмена, каталог
│   └── ShopOperationsBus.cs              # учёт: запросы к индексам и журналу
├── Controllers/
│   ├── ShopController.cs                 # драйвер: стейт-машина, отмена, busy-guard
│   ├── ShopOperationsController.cs       # owner-ключ, свёртка журнала, индексы
│   └── ShopTransactionsController.cs     # сборка и запись события
├── Model/
│   ├── PurchaseState.cs                  # состояния покупки
│   ├── AfterpayMode.cs                   # политика после оплаты
│   ├── ShopItemModel.cs                  # запись каталога
│   ├── ShopOperation.cs                  # рантайм-модель покупки
│   ├── ShopOperations.cs                 # IGameData: журнал + индексы
│   ├── ShopTransactionEvent.cs           # событие журнала
│   └── Logics/
│       ├── PaymentLogic.cs               # abstract: списание / возврат
│       ├── DeliveryLogic.cs              # abstract: выдача
│       ├── ConfirmationLogic.cs          # abstract: подтверждение намерения
│       ├── DeliveryReservation.cs        # резерв совместной проверки выдачи
│       ├── BundleDelivery.cs             # набор: несколько товаров на покупку
│       └── Payments/
│           └── FreeLogic.cs              # нулевая цена
├── InventoryBridge/                      # за USING_VORTEX_ITEMS
│   ├── TradingInventory.cs               # событие «какой инвентарь торгует»
│   ├── InventoryRequest.cs               # пакет запроса инвентаря
│   ├── AddToInventoryDelivery.cs         # выдача предмета в инвентарь
│   └── PayWithItemsPayment.cs            # оплата предметами-валютой
├── UIBridge/
│   ├── UIConfirmation.cs                 # подтверждение через окно UIProvider
│   └── UIConfirmationHandler.cs          # кнопки и данные окна подтверждения
├── Presets/
│   ├── ShopItemPreset.cs                 # пресет товара
│   └── ShopSettings.cs                   # ICoreAsset: AfterpayMode
├── DefineSettings/
│   └── SdkSettings.Shop.cs               # тумблер USING_VORTEX_SHOP
└── ru.vortex.sdk.shopsystem.asmdef
```
