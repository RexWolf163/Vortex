# ShopSystem

Sdk-пакет фреймворка Vortex: транзакционный движок покупок. Заказ → оплата → выдача, каждый переход фиксируется событием в append-only журнал внутри сейва. Проводка синхронная: покупка целиком проходит внутри одного вызова. Незавершённые покупки восстанавливаются после перезагрузки, открытую можно отменить с возвратом оплаты.

## Назначение

- Проведение покупки как стейт-машины с фиксацией каждого перехода в журнал
- Полиморфные логики оплаты и выдачи (`[SerializeReference]`) — обе стороны сделки определяет проект
- Необязательная логика подтверждения намерения перед заказом (UI-диалог)
- Политика поведения после оплаты (`AfterpayMode`), общая на игру: автовыдача с откатом, удержание для повтора, ожидание подтверждения игроком
- Восстановление незавершённых покупок при загрузке сейва — свёрткой журнала
- Отмена открытой покупки с возвратом оплаты
- Выдача логиками магазина вне покупки — без оплаты и журнала (см. [Выдача вне покупки](#выдача-вне-покупки))
- Рантайм-индексы для запросов: открытые / готовые к получению / зависшие покупки, история по покупке и по товару
- Готовые логики оплаты: `FreeLogic` (нулевая цена), `PayWithItemsPayment` (предметами-валютой, см. [Бридж с инвентарём](#бридж-с-инвентарём))
- Готовые логики выдачи: `BundleDelivery` (несколько товаров на одну покупку), `AddToInventoryDelivery` (предмет в инвентарь)
- Готовые логики подтверждения: `UIConfirmation` (окно `UIProvider`, см. [Бридж с UI](#бридж-с-ui))

Вне ответственности:

- Конкретные правила списания и выдачи (кошелёк, параметры героя) — наследники `PaymentLogic` / `DeliveryLogic` в проекте
- Витрина и UI покупки — потребитель подписывается на реактивное состояние операции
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
| UniTask | Только контракт загрузчика (`IProcess.RunAsync`) |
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
public void OnBuyClicked(string itemGuid)
{
    var operation = ShopBus.Buy(itemGuid, count: 1);
    if (operation == null) return;                 // неизвестный товар или вызов из подписчика магазина

    switch (operation.State.Value)
    {
        case PurchaseState.Delivered:  ui.ShowSuccess();              break;
        case PurchaseState.Ready:      ui.ShowClaimButton(operation); break;
        case PurchaseState.Pending:    ui.ShowRetryButton(operation); break;
        case PurchaseState.Cancelled:  ui.ShowRefusal();              break;
        case PurchaseState.NotStarted: Bind(operation);               break; // не прошла проверку или ждёт согласия
    }
}
```

К возврату из `Buy` покупка уже в итоговом состоянии. Исключение — товар с логикой подтверждения: `Buy` отдаёт запрос и возвращает операцию в `NotStarted`. По согласию покупка пройдёт целиком, итог придёт в `State` той же операции и в события `ShopOperationsBus`.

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

Возвращает оплату открытой покупки (`Paid` / `Ready` / `Pending`) либо закрывает заказ как `Cancelled` (`Ordered`). Покупку, которая ждёт подтверждения, отменять не нужно: она не начата.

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
| `ShopBus` | Проводка | `Buy`, `ConfirmDelivery`, `RetryDelivery`, `CancelWithRefund`, `RestoreOperation`, `CanDeliver`, `Deliver`, каталог |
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
Buy: CanPay → CanDelivery ──отказ──► NotStarted (в журнал не пишется)
   │ пройдены
   ├─ логика подтверждения задана: Request, вызов окончен, NotStarted
   │     └─ согласие ──► CanPay → CanDelivery ещё раз ──отказ──► NotStarted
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
| Логика подтверждения (`ConfirmationLogic`) | Подтверждение намерения перед заказом. Необязательна: `null` — без подтверждения. Магазин отдаёт запрос с колбеком согласия и не ждёт: колбек вызван — покупка проводится, не вызван — остаётся `NotStarted`. Вызывается только в пути покупки, витриной — нет |
| Операция (`ShopOperation`) | Рантайм-модель покупки с реактивным `State` (`EnumData<PurchaseState>`) |
| Опорные значения (`PayValue` / `BuyValue`) | При заказе — `GetCount()` логик, то есть значение на пачку (у `FreeLogic` — 1). Встроенные логики инвентаря при оплате и выдаче переписывают их итогом сделки (× число пачек), в наборе `BuyValue` остаётся от последнего элемента, который его пишет. Поэтому события одной покупки могут нести разные значения. Логикам проекта поля доступны только для чтения |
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
| `NotStarted` | Покупка не начата: не прошла предпроверки, ждёт подтверждения или не подтверждена. **В журнал не пишется** | — |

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
3. **Каждый шаг выполняется не больше одного раза за проводку** и заканчивается переходом или равновесием. Возврат оплаты терминализует всегда: успех → `Refunded`, отказ → `Failed`.
4. **Операции не вкладываются.** `Buy` / `ConfirmDelivery` / `RetryDelivery` / `CancelWithRefund` / `RestoreOperation` / `Deliver`, вызванные из подписчика событий магазина, отклоняются с предупреждением: отмена посреди выдачи дала бы и возврат, и товар. Нужна следующая операция — вызвать её после завершения текущей. `CanDeliver` ничего не меняет и доступна всегда.
5. **Логики синхронные.** Списание, выдача и возврат завершаются внутри вызова. Ответ `false` от `MakePay` означает, что ничего не списано.

## Контракт

### Вход

- Ассет `ShopSettings` с выбранным `AfterpayMode` (создаётся автоматически, см. «Использование»)
- Ассеты `ShopItemPreset` с заполненными логиками оплаты и выдачи, зарегистрированные в `Database`
- Драйвер `ShopController`, назначенный `ShopBus` в `DriverConfig`
- Загруженная игровая сессия: журнал живёт в `GameModel`

### Выход

- `ShopBus.Buy` → `ShopOperation` с реактивным `State`, либо `null` (неизвестный товар или вызов изнутри другой операции)
- `ShopBus.CanDeliver` / `ShopBus.Deliver` → `bool`: вместится ли список логик выдачи и выдан ли он целиком
- Журнал `ShopOperations.Events` в теле сейва
- Запросы `ShopOperationsBus` — срезы по индексам
- Статик-события `ShopOperationsBus`: `OnOperationStateChanged` (любой коммит), `OnNewOperationStarted` (создание), `OnOperationCompleted` (терминал)

### Гарантии

- Каждый переход состояния фиксируется ровно одним событием со сквозным монотонным `Sequence`
- Событие самодостаточно: содержит guid покупки и товара, состояние, значения сделки и три оси времени (UTC-секунды, `PlayTime`, `AppTime`)
- Журнал закрыт owner-ключом: мутация возможна только из контроллера пакета
- Индексы полностью восстанавливаются из журнала при каждой загрузке; при нарушении сквозной нумерации в лог пишется ошибка
- Проводка всегда завершается: шаги идут один за другим, без повторов и ожидания
- Списание, записи и выдача проходят за один вызов, без ожидания между ними
- Исключение логики или подписчика событий магазина останавливает проводку и пишется в лог, покупка остаётся в последнем состоянии. В предпроверке — `NotStarted`, в журнал не пишется; в оплате — `Ordered`; в выдаче или возврате из `Paid` — `Paid`; в выдаче из `Pending` / `Ready` — в своём равновесии. Открытые покупки видны в `GetOpen` и доигрываются при загрузке

### Ограничения

- **Только синхронные логики.** Логика, ответа которой нужно ждать, не поддерживается.
- **Один запрос подтверждения.** Окно показывает последний запрос, новый заменяет прежний.
- **`NotStarted` не журналируется.** Покупка, отклонённая предпроверками или не подтверждённая, не попадает ни в один индекс. Причина отказа не сообщается.
- **Политика не снапшотится.** Открытая покупка доигрывает по текущему значению `AfterpayMode`, а не по тому, что действовало при заказе.
- **Одна логика оплаты на товар.** Комбинации правил собираются внутри одной логики.
- **Исключение в выдаче или возврате из `Paid` оставляет покупку оплаченной и невыданной.** До загрузки сейва её повторно запускает только `RestoreOperation`.
- **Набор не атомарен.** У логик выдачи нет отката: если элемент `BundleDelivery` отказал после оплаты, уже выданные элементы остаются у игрока. Совместную предпроверку дают только логики, переопределившие проверку с резервом (см. [Набор](#набор-bundledelivery)).
- **Выдача вне покупки нигде не учитывается.** `Deliver` не пишет в журнал, не поднимает событий `ShopOperationsBus` и не доигрывается при загрузке: учёт и повтор — на вызывающей системе.
- **Статики `ShopBus` не защищены от отсутствующего драйвера:** обращение до регистрации даёт `NullReferenceException`.

## API Reference

```csharp
// ── Проводка ──────────────────────────────────────────────────────────────
// Первый параметр — guid ТОВАРА (ShopItemModel.GuidPreset), не покупки
ShopOperation ShopBus.Buy(string itemGuid, int count);

void ShopBus.ConfirmDelivery(ShopOperation operation);   // из Ready
void ShopBus.RetryDelivery(ShopOperation operation);     // из Pending
void ShopBus.CancelWithRefund(ShopOperation operation);  // отмена открытой + возврат
void ShopBus.RestoreOperation(ShopOperation operation);  // доигрывание открытой

// Выдача вне покупки: без оплаты и журнала. itemGuid передаётся логикам как есть, в каталоге его может не быть
bool ShopBus.CanDeliver(string itemGuid, IReadOnlyList<DeliveryLogic> logics, int count);  // только проверка
bool ShopBus.Deliver(string itemGuid, IReadOnlyList<DeliveryLogic> logics, int count);     // проверка и выдача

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

    public override bool CanPay(string guid, int count) => Wallet.Gold >= price * count;

    public override bool MakePay(ShopOperation operation) => Wallet.TrySpend(price * operation.RequestedCount);

    // Сумма — от своей цены, как у PayWithItemsPayment: PayValue может быть и на пачку, и итогом
    // сделки (см. «Опорные значения»)
    public override bool MakeRefund(ShopOperation operation) => Wallet.Refund(price * operation.RequestedCount);
}

// ── Логика выдачи (реализуется в проекте) ────────────────────────────────
public class ItemDelivery : DeliveryLogic
{
    [SerializeField] private string itemId;
    [SerializeField] private int amount = 1;

    public override int GetCount() => amount;

    public override bool CanDelivery(string guid, int count) => Inventory.HasSlots(amount * count);

    public override bool MakeDelivery(ShopOperation operation)
        => Inventory.Give(itemId, amount * operation.RequestedCount);

    // Необязательно: проверка в наборе вместе с другими элементами, делящими тот же ресурс
    public override bool CanDelivery(string guid, int count, DeliveryReservation reservation)
    {
        var claimed = reservation.Claims<List<int>>(Inventory);   // слоты, заявленные до этого элемента
        var mine = amount * count;
        if (!Inventory.HasSlots(claimed.Sum() + mine))
            return false;
        claimed.Add(mine);
        return true;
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
| Операция вызвана из подписчика событий магазина | Предупреждение в лог; `Buy` → `null`, `Deliver` → `false`, остальные — без действия |
| Предпроверка отклонила покупку | `NotStarted`, в журнал не пишется, в индексах отсутствует |
| Логика бросила исключение | Логируется, проводка останавливается, покупка остаётся в текущем состоянии (подробно — «Гарантии») |
| Отмена покупки, которая ждёт подтверждения (`NotStarted`) | Ничего не происходит: покупка не начата |
| Пока окно подтверждения было открыто, валюта потрачена или место занято | По согласию предпроверки идут заново: покупка остаётся `NotStarted`, списания нет |
| Окно подтверждения закрыто без ответа | Покупка не начинается, магазин свободен |
| Возврат отклонён логикой | Покупка закрывается как `Failed` и попадает в `GetStuck` |
| Товар пропал/сломан к моменту восстановления | Лог ошибки, покупка не прогоняется и остаётся в текущем состоянии |
| Нарушена сквозная нумерация журнала | Ошибка в лог один раз, свёртка продолжается |
| Запрос к `ShopOperationsBus` до загрузки сессии | `GetOpen` → `null`, остальные геттеры → `null` |
| Огромная цена × количество пачек | Опорные значения и все умножения бриджа считаются в `long` (`PayValue`/`BuyValue`, агрегатные операции инвентаря). Переполнение `int` в отрицательное (и бесплатная покупка на нём) исключено |
| `BundleDelivery` пуст или с пустым элементом (утрачен тип) | Ошибка в лог, `CanDelivery` → `false`: покупка не начинается |
| Элемент `BundleDelivery` отказал после оплаты | Ошибка с индексом элемента; выданные ранее остаются; покупка идёт по `AfterpayMode`. `RetryDelivery` в том же сеансе выдаёт только оставшиеся элементы, после перезапуска — все заново |
| Выдаваемое не вмещается в инвентарь | `CanDelivery` отклоняет покупку **до оплаты** (`CanAdd` — тихая проба без создания предмета, по верификаторам). Стандартное «нет места». При оплате из того же инвентаря непотраченная валюта на момент проверки считается занимающей место — сперва освободить, потом купить. `AddCount` вдобавок атомарен (откат), так что дублирования нет и на редком пути отказа после оплаты. В наборе элементы `AddToInventoryDelivery` проверяются вместе: партии в один инвентарь делят одно место (см. [Набор](#набор-bundledelivery)) |
| В `AddToInventoryDelivery` не выбран предмет или его нет в базе | Ошибка в лог, `CanDelivery` → `false`: покупка отклоняется **до оплаты**. В наборе это отклоняет всю покупку |
| `Deliver`: хотя бы одна логика не проходит проверку | `false`, не выдано ничего |
| `Deliver`: логика отказала или бросила исключение посреди списка | Ошибка в лог, `false`; выданное ранее остаётся у игрока, повторный вызов выдаст его ещё раз |
| `CanDeliver` / `Deliver`: список пуст или в нём пустой элемент | Ошибка в лог, `false` |

## Набор (`BundleDelivery`)

Одна покупка выдаёт несколько товаров. Набор — логика выдачи со списком других логик выдачи (`[SerializeReference] DeliveryLogic[]`), у каждой свои настройки: предмет в инвентарь, параметр героя — что угодно. Наборы вкладываются друг в друга.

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
- `DeliveryLogic.CanDelivery(guid, count, reservation)` — проверка с резервом. По умолчанию вызывает обычную `CanDelivery`: логика ни с кем ресурс не делит. Логика, делящая ресурс, переопределяет её: проверяет себя вместе с заявками и при успехе дописывает свою.
- `AddToInventoryDelivery` переопределяет её: партии в один торгующий инвентарь проверяются вместе через `CanAddAll` инвентаря. Совместность считают верификаторы инвентаря (`CanPlaceAll`).

Своя логика выдачи, делящая ресурс с другими элементами, тоже должна переопределить проверку с резервом, иначе в наборе она проверяется сама по себе.

## Выдача вне покупки

Система, которая выдаёт товары по своим правилам (например, модуль платежей за реальные деньги), пользуется теми же логиками выдачи, что и магазин, без заказа и оплаты:

```csharp
if (!ShopBus.CanDeliver(goodsGuid, logics, count)) { ui.ShowNoRoom(); return; }

if (ShopBus.Deliver(goodsGuid, logics, count))
    MarkAsDelivered(goodsGuid);       // учёт — у вызывающей системы
```

| Действие | Поведение |
|----------|-----------|
| `CanDeliver` | Совместная проверка списка с общим резервом, как у набора. Ничего не меняет, доступна и изнутри другой операции магазина |
| `Deliver` | Сначала та же проверка: не проходит хотя бы одна логика — не выдаётся ничего. Затем выдача по порядку списка |

Отдельно вызывать `CanDeliver` перед `Deliver` не обязательно: она нужна, чтобы заранее показать отказ.

Логики получают `ShopOperation` с новым `PurchaseGuid` на каждый вызов. Операция остаётся `NotStarted`, наружу не отдаётся и в индексы не попадает. Поэтому память уже выданных элементов, которая защищает `RetryDelivery` набора, между вызовами `Deliver` не действует.

## Бридж с инвентарём

Опциональная интеграция с пакетом инвентарей — папка `InventoryBridge/`, за `#if USING_VORTEX_ITEMS && USING_VORTEX_SHOP`. Магазин ссылается на `InventorySystem`/`ItemsSystem` (сборки пустые при выключенном define, ссылка безвредна).

| Единица | Роль |
|---------|------|
| `TradingInventory` | Статик-событие `OnRequested` — «какой инвентарь сейчас торгует». Магазин не знает, где живёт инвентарь игрока; отвечает подписчик из L4 (из своего `IGameData`-модуля, активного персонажа и т.п.). Проводка одной покупки не прерывается другой, поэтому ответ однозначен |
| `AddToInventoryDelivery : DeliveryLogic` | Выдаёт купленный предмет (`[DbRecord]`) в торгующий инвентарь через `AddCount`. В наборе проверяется вместе с другими партиями в тот же инвентарь (`CanAddAll`) |
| `PayWithItemsPayment : PaymentLogic` | Оплата предметами-валютой (`[DbRecord]`, любой предмет — монеты, ключи): списание `RemoveCount` и возврат `AddCount` идут сквозь стеки |

L4 отвечает на событие как ему удобно — идентичность инвентаря не заводится (ни guid, ни маркеров): системные инвентари адресуются типом `IGameData`-модуля, эмбед — ссылкой через хозяина.

## Бридж с UI

Папка `UIBridge/` — готовая логика подтверждения через окно `UIProvider`.

| Единица | Роль |
|---------|------|
| `UIConfirmation : ConfirmationLogic` | Открывает заданное окно (`[DbRecord]` на `UserInterfaceData`) и запоминает запрос; по ответу окно закрывается, согласие проводит покупку. Запрос один на магазин |
| `UIConfirmationHandler` | Компонент окна: `Approve` / `Decline` вешаются на кнопки и передают вердикт. Как `IDataStorage` отдаёт подтверждаемый `ShopItemModel` для вью окна |

Согласие — только `Approve`. Окно, закрытое иначе (`CallUIClose`, закрытие всех окон), покупку не начинает и магазин не держит. Порядок вызовов на кнопке не важен: `Approve` сработает и до, и после закрытия окна.

## Файловая структура

```
ShopSystem/
├── IShopController.cs                    # контракт драйвера проводки
├── IShopTransactionsController.cs        # контракт писателя журнала
├── Bus/
│   ├── ShopBus.cs                        # проводка: покупка, выдача (в т.ч. вне покупки), отмена, каталог
│   └── ShopOperationsBus.cs              # учёт: запросы к индексам и журналу
├── Controllers/
│   ├── ShopController.cs                 # драйвер: стейт-машина, отмена, запрет вложенных операций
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
