# ShopSystem

Vortex framework Sdk package: transactional purchase engine. Order → payment → delivery, with every transition recorded as an event in an append-only journal stored inside the save. Unfinished purchases are restored after a reload; an in-flight purchase can be interrupted with a refund.

## Purpose

- Running a purchase as a state machine, recording every transition into the journal
- Polymorphic payment and delivery logics (`[SerializeReference]`) — both sides of the deal are defined by the project
- Optional intent-confirmation logic before the order (UI dialog, server ack)
- Post-payment policy (`AfterpayMode`), global per game: auto-delivery with rollback, hold for retry, or wait for player confirmation
- Restoring unfinished purchases on save load by folding the journal
- Cancelling an in-flight purchase: interrupting the process via token and refunding the payment
- Runtime indexes for queries: open / ready-to-claim / stuck purchases, history per purchase and per item
- Built-in payment logics: `FreeLogic` (zero price)
- Built-in delivery logics: `BundleDelivery` (several goods per purchase)
- Built-in confirmation logics: `UIConfirmation` (a `UIProvider` window, see [UI bridge](#ui-bridge))

Out of scope:

- Concrete charge and delivery rules (wallet, inventory, entitlements) — subclasses of `PaymentLogic` / `DeliveryLogic` in the project
- Storefront and purchase UI — consumers subscribe to the reactive operation state
- Server-side payment verification: the package knows nothing about protocols; network logic reconciles the charge by `PurchaseGuid` on its own
- Composing several payment rules — an item has a single payment logic and a single delivery logic; several payment rules are implemented as one combined logic. On the delivery side the composition is built in: `BundleDelivery` (see [Bundle](#bundle-bundledelivery)). A quantity cap is not a logic but an item property (`LimitedProperty`), honored by inventory delivery via the `CanAdd` verifiers

## Dependencies

| Dependency | Purpose |
|------------|---------|
| `ru.vortex.system` | `SystemController`, `Singleton`, `ISystemDriver` |
| `ru.vortex.database` | `Database`, `Record` — item catalog |
| `ru.vortex.extensions` | `ListData` / `EnumData`, `InitValve`, `Crypto`, `[POCO]` |
| `ru.vortex.unity.database` | `RecordPreset<T>` — item preset |
| `ru.vortex.unity.extensions` | `SoData` — `RecordPreset` base |
| `ru.vortex.unity.editortools` | `[ToggleButton]` in the `SdkSettings` toggle |
| `ru.vortex.unity.CoreAssetsSystem` | `ICoreAsset` — settings asset auto-creation |
| `ru.vortex.sdk.game.core` | `GameController`, `GameModel.IGameData`, `PlayTime` / `AppTime` |
| `ru.vortex.apploader` | `Loader` — the catalog is filled as a loader stage (`RunAsync`) |
| `ru.vortex.uiprovider` | `UIProvider` — the `UIConfirmation` window |
| `ru.vortex.sdk.itemssystem`, `ru.vortex.sdk.inventorysystem` | Inventory bridge (behind `USING_VORTEX_ITEMS`) |
| UniTask | Asynchronous payment and delivery logics |
| Sirenix Odin Inspector | `[SerializeReference]` picker, `[InfoBox]`, `[HideReferenceObjectPicker]` |

Assembly: `ru.vortex.sdk.shopsystem`. The entire package is guarded by `#if USING_VORTEX_SHOP`; the symbol is toggled by the `shopSdk` switch in the `SdkSettings` asset.

## Usage

### 1. Settings asset

`ShopSettings` implements `ICoreAsset` and is created automatically in `Assets/Resources/Settings/`. If auto-creation is disabled — `Tools → Vortex → Debug → Check Core Assets`. The asset holds the `AfterpayMode` choice.

### 2. Driver registration

In the `DriverConfig` asset: **Reload** → pick `ShopController` as the driver for the `ShopBus` system → **Save Config**. Without an entry in the config `SetDriver` rejects the registration, and bus calls fail with `NullReferenceException`.

### 3. Logics and items

Implement `PaymentLogic` and `DeliveryLogic` subclasses (see API Reference) and mark the classes `[Serializable]` — otherwise they will not appear in the `[SerializeReference]` picker.

Item: `Assets → Create → Database → ShopItem`. Set both logics in the preset and, if needed, a confirmation logic (`ConfirmationLogic`; empty — no confirmation) and `hiddenInShowcase`. The preset is registered in `Database` like any other record.

### 4. Purchase

```csharp
public async void OnBuyClicked(string itemGuid)
{
    if (ShopBus.IsBusy)
    {
        ui.ShowBusyHint();
        return;
    }

    var operation = await ShopBus.Buy(itemGuid, count: 1);
    if (operation == null) return;                 // unknown item

    switch (operation.State.Value)
    {
        case PurchaseState.Delivered: ui.ShowSuccess();              break;
        case PurchaseState.Ready:     ui.ShowClaimButton(operation); break;
        case PurchaseState.Pending:   ui.ShowRetryButton(operation); break;
        case PurchaseState.NotStarted:
        case PurchaseState.Cancelled: ui.ShowRefusal();              break;
    }
}
```

### 5. UI reacting to state

`ShopOperation.State` is reactive — the UI subscribes instead of polling:

```csharp
private void Bind(ShopOperation operation)
{
    operation.State.OnUpdate += OnStateChanged;
}

private void OnStateChanged(PurchaseState state) => view.Apply(state);
```

### 6. Unfinished purchases

Restoration of open purchases starts automatically on load: `Ordered` and `Paid` are run to completion, `Pending` gets one delivery attempt (under the `AfterpayMode` policy), `Ready` is left alone. The UI presents whatever stopped at equilibrium:

```csharp
foreach (var operation in ShopOperationsBus.GetReady())
    ui.AddClaimCard(operation);       // → ShopBus.ConfirmDelivery(operation)

foreach (var operation in ShopOperationsBus.GetOpen())
    if (operation.State.Value == PurchaseState.Pending)
        ui.AddRetryCard(operation);   // → ShopBus.RetryDelivery(operation)
```

### 7. Cancellation

```csharp
ShopBus.CancelWithRefund(operation);
```

Interrupts the process if it is running for this purchase, waits for it to unwind, and then refunds the payment (`Paid` / `Ready` / `Pending`) or closes the order as `Cancelled` (`Ordered`).

## Architecture

### Configuration and catalog

```
ShopItemPreset (ScriptableObject)             ← designer config
   ├─ [SerializeReference] PaymentLogic       ← charge / refund
   ├─ [SerializeReference] DeliveryLogic      ← delivery
   ├─ [SerializeReference] ConfirmationLogic  ← intent confirmation (optional)
   └─ hiddenInShowcase
            │  CopyFrom when the record is built (RecordTypes.Singleton)
            ▼
      ShopItemModel : Record  ──────────────► catalog: ShopBus.Instance.ShopItems
```

### Two buses

Transaction handling and bookkeeping are separated: one bus changes the state of the deal, the other only reads data.

| Bus | Domain | Members |
|-----|--------|---------|
| `ShopBus` | Transaction | `Buy`, `BuyForget`, `ConfirmDelivery`, `RetryDelivery`, `CancelWithRefund`, `RestoreOperation`, `IsBusy`, catalog |
| `ShopOperationsBus` | Bookkeeping (read-only) + reactive | `GetOpen`, `GetReady`, `GetStuck`, `GetOperation`, `GetHistory`, `GetPurchaseHistory`, `GetGoodsHistory`; events `OnOperationStateChanged`, `OnNewOperationStarted`, `OnOperationCompleted` |

### Data and restoration

```
ShopController (ShopBus driver)
       │  every state transition
       ▼
ShopTransactionEvent ──► ShopOperations.Events      ← journal, part of the save body
                                │
                                │  folded on NewGame / OnLoad
                                ▼
        Operations          — folded purchase by PurchaseGuid
        Transactions        — events by PurchaseGuid
        GoodsOperations     — purchases by ItemGuid
                                │
                                ▼
                    open purchases are resumed automatically
```

The journal `Events` is the source of truth. All three indexes are derived from it, are not part of the save, and are rebuilt on every load. The journal and the index lists are locked with the controller's owner key: they cannot be modified from outside the package.

### State machine

```
Buy: CanPay → CanDelivery → Confirm (if set) ──refused──► NotStarted (not journaled)
   │ all passed
   ▼
Ordered ──payment ok──► Paid ──┬─ AfterpayMode.Ready ───────► Ready ──ConfirmDelivery──► Delivered
   │                           │
   │ payment refused           ├─ delivery succeeded ───────► Delivered
   ▼                           │
Cancelled                      └─ delivery unavailable/failed:
                                     Pending  → Pending ──RetryDelivery──► Delivered
                                     Rollback → refund ──► Refunded (ok) / Failed (refused)
                                     Ready    → state unchanged
```

`Ordered` and `Paid` are advanced automatically. `Ready` and `Pending` are equilibrium states: the automatic run stops there. `Ready` is moved only by `ConfirmDelivery`. `Pending` is moved by `RetryDelivery`, and also by restoration on load — with one delivery attempt. `CancelWithRefund` sends both to a refund.

## Key concepts

| Concept | Description |
|---------|-------------|
| Item (`ShopItemModel`) | Immutable catalog record with two logics. Built from `ShopItemPreset`, record type is `Singleton` |
| Payment logic (`PaymentLogic`) | Charge and refund. Mandatory; a free item uses `FreeLogic`, not `null` |
| Delivery logic (`DeliveryLogic`) | Handing the item to the player. Mandatory; several goods per purchase — `BundleDelivery` |
| Confirmation logic (`ConfirmationLogic`) | Intent confirmation before the order. Optional: `null` — no confirmation; refusal → `NotStarted`. Called only on the purchase path, never by the storefront |
| Operation (`ShopOperation`) | Runtime purchase model with a reactive `State` (`EnumData<PurchaseState>`) |
| Reference values (`PayValue` / `BuyValue`) | At order time — the logics' `GetCount()`, i.e. the per-pack value (`FreeLogic` gives 1). A logic may overwrite them on payment or delivery: the built-in inventory logics write the deal total (× pack count); in a bundle `BuyValue` keeps the value of the last element that writes it. So events of one purchase may carry different values |
| Event (`ShopTransactionEvent`) | Immutable journal record: state, deal values, three time axes |
| Journal (`Events`) | Append-only event list with a continuous `Sequence`. Source of truth, part of the save |
| Policy (`AfterpayMode`) | What to do after payment if delivery did not happen. Global per game |

## Purchase states

| State | Meaning | Terminal |
|-------|---------|----------|
| `Ordered` | Order created, pre-checks and confirmation passed, payment not attempted | — |
| `Paid` | Payment confirmed | — |
| `Ready` | Paid, delivery awaits player confirmation | — (equilibrium) |
| `Pending` | Delivery failed, purchase held for retry | — (equilibrium) |
| `Delivered` | Item handed over | yes |
| `Refunded` | Payment returned | yes |
| `Cancelled` | Payment did not go through, nothing charged | yes |
| `Failed` | Neither deliverable nor refundable: item has no logics, or the refund was refused | yes |
| `NotStarted` | Aborted at pre-checks or confirmation refused. **Not written to the journal** | — |

## AfterpayMode policy

Applies to automatic delivery from `Paid`, to `RetryDelivery`, and to the delivery attempt for `Pending` on restoration: under `Rollback` a failed retry refunds the payment, under `Pending` and `Ready` the purchase stays `Pending`. Only `ConfirmDelivery` is not subject to the policy: on failure the purchase stays `Ready`.

| Mode | Behaviour |
|------|-----------|
| `Rollback` | Auto-delivery. On refusal — refund (`Refunded`; `Failed` if the refund is refused) |
| `Pending` | Auto-delivery. On refusal — hold in `Pending` for an external retry |
| `Ready` | No auto-delivery: `Paid` goes straight to `Ready`, the player initiates delivery |

## Critical requirements

1. **Both logics are mandatory.** An item without `PaymentLogic` or `DeliveryLogic` is non-functional: the purchase is closed as `Failed` before any charge. A free item is built with a dedicated logic (`FreeLogic`), not a `null` reference.
2. **Delivery from `Ready` is initiated by the player only.** Restoration and the automatic run never advance `Ready` — otherwise confirmation would be bypassed on reload.
3. **Every step must either change the state or end in equilibrium.** A logic returning `false` without a following transition would loop the automatic run. That is why the refund always terminalizes: success → `Refunded`, refusal → `Failed`.
4. **One active interactive process.** `Buy` / `BuyForget` / `ConfirmDelivery` / `RetryDelivery` are rejected while a previous one is running. Pre-check with `ShopBus.IsBusy`. Restoration after load is not covered by this flag (see "Limitations").
5. **Cancellation does not cancel the refund.** The cancellation token is passed to `CanPay` / `MakePay` / `CanDelivery` / `MakeDelivery`, but **not** to `MakeRefund`: a compensating action must run to completion.
6. **For non-network payments keep the `Ordered → Paid` transition synchronous.** Network logic must be able to reconcile by `PurchaseGuid` after an interruption or restart.

## Contract

### Input

- A `ShopSettings` asset with the chosen `AfterpayMode` (auto-created, see "Usage")
- `ShopItemPreset` assets with both logics filled in, registered in `Database`
- The `ShopController` driver assigned to `ShopBus` in `DriverConfig`
- A loaded game session: the journal lives in `GameModel`

### Output

- `ShopBus.Buy` / `BuyForget` → `ShopOperation` with a reactive `State`, or `null` (busy or unknown item)
- The `ShopOperations.Events` journal inside the save body
- `ShopOperationsBus` queries — slices over the indexes
- `ShopOperationsBus` static events: `OnOperationStateChanged` (any commit), `OnNewOperationStarted` (creation), `OnOperationCompleted` (terminal)

### Guarantees

- Every state transition is recorded by exactly one event with a continuous monotonic `Sequence`
- An event is self-contained: purchase and item guids, state, deal values, and three time axes (UTC seconds, `PlayTime`, `AppTime`)
- The journal is locked with an owner key: mutation is possible only from within the package controller
- Indexes are fully rebuilt from the journal on every load; a break in the continuous numbering is reported to the log
- The automatic run terminates on a terminal state, on equilibrium (`Ready` / `Pending`), or on cancellation. The exception is a logic exception in delivery or refund from `Paid` (see "Limitations")
- A logic exception in the other steps does not break the process: it is logged, the purchase stays in its current state. In a pre-check or confirmation — the purchase does not start and is not journaled (the returned operation stays in its initial `Ordered`); in payment — the purchase stays `Ordered` and appears in `GetOpen`; in delivery from `Pending` / `Ready` — it stays in its equilibrium
- Cancellation leaves no intermediate states: the process unwinds to a state boundary, and only then the refund decision is made

### Limitations

- **One active process.** Parallel interactive purchases are not supported.
- **`NotStarted` is not journaled.** A purchase rejected by pre-checks does not enter any index.
- **The policy is not snapshotted.** An open purchase finishes under the current `AfterpayMode` value, not the one in effect when it was ordered.
- **One payment logic per item.** Rule combinations are assembled inside a single logic.
- **An exception in delivery or refund from `Paid` is a deliberate fail-fast.** Under the `Rollback` and `Pending` policies the purchase stays `Paid` and the automatic run repeats the step with no exit: with synchronous logics the main thread hangs and the error repeats in the log. This way a post-payment delivery failure cannot pass silently in testing. If such a purchase made it into a save (asynchronous payment), the hang repeats on load. Under the `Ready` policy no logic is called from `Paid`.
- **A bundle is not atomic.** Delivery logics have no rollback: if a `BundleDelivery` element refuses after payment, the elements already delivered stay with the player. A joint pre-check comes only from logics that override the reservation-aware check (see [Bundle](#bundle-bundledelivery)).
- **`ShopBus` statics are not guarded against a missing driver** (except `IsBusy`): access before registration throws `NullReferenceException`.
- **Restoration is not cancellable and does not take `IsBusy`.** It runs on a local token, is not affected by `CancelWithRefund`, and does not block interactive calls. With the built-in synchronous logics it finishes inside the load; with asynchronous ones it may run in parallel with an interactive process.

## API Reference

```csharp
// ── Transaction ───────────────────────────────────────────────────────────
// The first parameter is the ITEM guid (ShopItemModel.GuidPreset), not the purchase guid
UniTask<ShopOperation> ShopBus.Buy(string itemGuid, int count);
ShopOperation          ShopBus.BuyForget(string itemGuid, int count);

void ShopBus.ConfirmDelivery(ShopOperation operation);   // from Ready
void ShopBus.RetryDelivery(ShopOperation operation);     // from Pending
void ShopBus.CancelWithRefund(ShopOperation operation);  // interrupt + refund
void ShopBus.RestoreOperation(ShopOperation operation);  // resume an open purchase

bool ShopBus.IsBusy;                                     // busy pre-check
IReadOnlyDictionary<string, ShopItemModel> ShopBus.Instance.ShopItems;

// Readiness: InitValve exposes Subscribe/Unsubscribe only, there is no += operator
ShopBus.OnReady.Subscribe(OnShopReady);

// ── Bookkeeping (read-only) ───────────────────────────────────────────────
IReadOnlyList<ShopOperation> ShopOperationsBus.GetOpen();    // Ordered/Paid/Ready/Pending
IReadOnlyList<ShopOperation> ShopOperationsBus.GetReady();   // awaiting confirmation
IReadOnlyList<ShopOperation> ShopOperationsBus.GetStuck();   // Failed — for support

ShopOperation                       ShopOperationsBus.GetOperation(string purchaseGuid);
ListData<ShopTransactionEvent>      ShopOperationsBus.GetHistory();
ListData<ShopTransactionEvent>      ShopOperationsBus.GetPurchaseHistory(string purchaseGuid);
ListData<ShopOperation>             ShopOperationsBus.GetGoodsHistory(string itemGuid);

ShopOperationsBus.OnReady.Subscribe(OnDataReady);

// ── Operation reactivity (bus static events; the subscriber unsubscribes itself) ──
// Raised on a successful commit write; NOT replayed over history on load (index rebuild).
ShopOperationsBus.OnOperationStateChanged += op => { }; // any commit: state change OR creation
ShopOperationsBus.OnNewOperationStarted   += op => { }; // "clean" creation — the operation's first commit
ShopOperationsBus.OnOperationCompleted    += op => { }; // "clean" terminal: Delivered/Refunded/Cancelled/Failed

// ── Payment logic (implemented in the project) ───────────────────────────
public class GoldPayment : PaymentLogic
{
    [SerializeField] private int price = 100;

    public override int GetCount() => price;

    public override UniTask<bool> CanPay(string guid, int count, CancellationToken ct)
        => UniTask.FromResult(Wallet.Gold >= price * count);

    public override UniTask<bool> MakePay(ShopOperation operation, CancellationToken ct)
        => UniTask.FromResult(Wallet.TrySpend(price * operation.RequestedCount));

    // No cancellation token: the refund must run to completion. The amount comes from the logic's own
    // price, as in PayWithItemsPayment: a logic may overwrite PayValue with the deal total (see "Reference values")
    public override UniTask<bool> MakeRefund(ShopOperation operation)
        => UniTask.FromResult(Wallet.Refund(price * operation.RequestedCount));
}

// ── Delivery logic (implemented in the project) ──────────────────────────
public class ItemDelivery : DeliveryLogic
{
    [SerializeField] private string itemId;
    [SerializeField] private int amount = 1;

    public override int GetCount() => amount;

    public override UniTask<bool> CanDelivery(string guid, int count, CancellationToken ct)
        => UniTask.FromResult(Inventory.HasSlots(amount * count));

    public override UniTask<bool> MakeDelivery(ShopOperation operation, CancellationToken ct)
        => UniTask.FromResult(Inventory.Give(itemId, amount * operation.RequestedCount));

    // Optional: the check inside a bundle together with other elements sharing the same resource
    public override UniTask<bool> CanDelivery(string guid, int count, DeliveryReservation reservation,
        CancellationToken ct)
    {
        var claimed = reservation.Claims<List<int>>(Inventory);   // slots claimed before this element
        var mine = amount * count;
        if (!Inventory.HasSlots(claimed.Sum() + mine))
            return UniTask.FromResult(false);
        claimed.Add(mine);
        return UniTask.FromResult(true);
    }
}
```

## Edge cases

| Situation | Behaviour |
|-----------|-----------|
| `ShopSettings` asset missing | Exception when the driver connects (fail-fast at startup) |
| Driver not assigned in `DriverConfig` | `SetDriver` returns `false`; `ShopBus` static calls → `NullReferenceException` |
| Two presets with the same guid | Exception while filling the catalog (`RunAsync`, a loader stage): the catalog is filled partially, `OnReady` never opens |
| Unknown `itemGuid` in `Buy` | Error logged, returns `null` |
| Item without payment or delivery logic | Purchase is immediately closed as `Failed` with a journal record, nothing charged |
| Repeated call while a process is active | Warning logged; `Buy` / `BuyForget` → `null`, `Confirm` / `Retry` → no action |
| Pre-check rejected the purchase | `NotStarted`, not journaled, absent from the indexes |
| A logic threw an exception | Logged; the purchase stays in its current state (details — "Guarantees"). In delivery or refund from `Paid` under `Rollback` / `Pending` — the step repeats with no exit (fail-fast, see "Limitations") |
| Cancellation during payment | The logic receives `OperationCanceledException`; depending on the state — refund or `Cancelled` |
| Cancellation before the order is recorded (`BuyForget`, pre-checks or confirmation running) | The process is interrupted, `Cancelled` is journaled without a preceding `Ordered` |
| Refund refused by the logic | The purchase is closed as `Failed` and appears in `GetStuck` |
| Item missing/broken at restoration time | Error logged, the purchase is not advanced and stays in its current state |
| Journal numbering continuity broken | Error logged once, folding continues |
| `ShopOperationsBus` queried before the session is loaded | `GetOpen` → `null`, other getters → `null` |
| Huge price × pack count | Reference values and all bridge multiplications are computed in `long` (`PayValue`/`BuyValue`, inventory aggregate ops). `int` overflow into negative (and the free purchase it would cause) is ruled out |
| `BundleDelivery` is empty or has an empty element (type lost) | Error logged, `CanDelivery` → `false`: the purchase does not start |
| A `BundleDelivery` element refused after payment | Error with the element index; the elements already delivered stay; the purchase follows `AfterpayMode`. `RetryDelivery` in the same session delivers only the remaining elements; after a restart — all of them again |
| Delivered goods do not fit the inventory | `CanDelivery` rejects the purchase **before payment** (`CanAdd` — a silent probe, no item creation, via the verifiers). Standard "no room". When paying from the same inventory, the unspent currency counts as occupying space at check time — free space first, then buy. `AddCount` is additionally atomic (rollback), so there is no duplication even on the rare post-payment rejection path. In a bundle, `AddToInventoryDelivery` elements are checked together: batches into one inventory share the same room (see [Bundle](#bundle-bundledelivery)) |

## Bundle (`BundleDelivery`)

One purchase hands out several goods. The bundle is a delivery logic holding a list of other delivery logics (`[SerializeReference] DeliveryLogic[]`), each with its own settings: an inventory item, a hero parameter, a DLC — anything. Bundles nest.

| Step | Behaviour |
|------|-----------|
| `CanDelivery` (before payment) | Joint check: all elements, nested bundles included, are checked with one reservation (`DeliveryReservation`); one refusal — the purchase does not start |
| `MakeDelivery` | Elements are delivered in list order; on the first refusal — Error with the index and `false` |
| Repeated delivery (`RetryDelivery`) | Elements already delivered for this `PurchaseGuid` are skipped. The memory lives until the end of the session and is cleared on full delivery |
| `GetCount()` | `1` — the bundle is one pack; each element's quantity is set by its own logic |
| `GetItemGuid()` | `null` — the logic is not item-bound; the contents for UI are `Items` |

Delivery logics have no rollback, so a refusal in the middle of a bundle leaves the elements already delivered with the player. The pre-check of all elements before payment makes this path rare; the delivered-element memory is therefore not saved, and after a restart `RetryDelivery` delivers the whole bundle again.

**Joint check.** Bundle elements may share one resource: inventory room, a per-item limit. Checked separately, they would pass the pre-check but not fit together: the first would be delivered, the second would refuse after payment, and under `Rollback` the player would get both the refund and the delivered goods. That is why the bundle checks its elements with a shared reservation:

- `DeliveryReservation` — claims of the elements that already passed the check. Stored per "resource + claim type" pair; what the resource is, only the logic writing the claim knows. The reservation lives for one check and books nothing for real.
- `DeliveryLogic.CanDelivery(guid, count, reservation, ct)` — the reservation-aware check. By default it calls the plain `CanDelivery`: the logic shares no resource. A logic that shares a resource overrides it: checks itself together with the claims and, on success, appends its own.
- `AddToInventoryDelivery` overrides it: batches into one trading inventory are checked together through the inventory's `CanAddAll`. The joint math is done by the inventory verifiers (`CanPlaceAll`).

A custom delivery logic sharing a resource with other elements must override the reservation-aware check too; otherwise inside a bundle it is checked on its own.

## Inventory bridge

Optional integration with the inventory package — the `InventoryBridge/` folder, behind `#if USING_VORTEX_ITEMS && USING_VORTEX_SHOP`. The shop references `InventorySystem`/`ItemsSystem` (those assemblies are empty when their define is off, so the reference is harmless).

| Unit | Role |
|------|------|
| `TradingInventory` | Static event `OnRequested` — "which inventory is trading now." The shop does not know where the player inventory lives; a subscriber in L4 answers (from its own `IGameData` module, the active character, etc.). The controller's single active process makes the answer unambiguous |
| `AddToInventoryDelivery : DeliveryLogic` | Delivers the bought item (`[DbRecord]`) into the trading inventory via `AddCount`. In a bundle it is checked together with the other batches into the same inventory (`CanAddAll`) |
| `PayWithItemsPayment : PaymentLogic` | Payment with currency-items (`[DbRecord]`, any item — coins, keys): removal `RemoveCount` and refund `AddCount` go through stacks |

L4 answers the event however it likes — no inventory identity is introduced (no guid, no markers): systemic inventories are addressed by the `IGameData` module type, embedded ones by reference through the host.

## UI bridge

The `UIBridge/` folder — a ready confirmation logic through a `UIProvider` window.

| Unit | Role |
|------|------|
| `UIConfirmation : ConfirmationLogic` | Opens the given window (`[DbRecord]` on `UserInterfaceData`) and waits for the verdict; the window closes on the answer or on process cancellation. One pending wait per shop — the controller has one active process |
| `UIConfirmationHandler` | Window component: `Approve` / `Decline` are wired to buttons and pass the verdict. As `IDataStorage` it provides the `ShopItemModel` being confirmed to the window views |

The verdict comes only through `Approve` / `Decline`. A window closed any other way (for example, by the generic `CallUIClose` button) does not end the wait: the shop stays busy (`IsBusy`) until the process is cancelled. Wire the confirmation window's close action to `Decline`.

## File structure

```
ShopSystem/
├── IShopController.cs                    # transaction driver contract
├── IShopTransactionsController.cs        # journal writer contract
├── Bus/
│   ├── ShopBus.cs                        # transaction: purchase, delivery, cancel, catalog
│   └── ShopOperationsBus.cs              # bookkeeping: index and journal queries
├── Controllers/
│   ├── ShopController.cs                 # driver: state machine, cancellation, busy guard
│   ├── ShopOperationsController.cs       # owner key, journal folding, indexes
│   └── ShopTransactionsController.cs     # event assembly and writing
├── Model/
│   ├── PurchaseState.cs                  # purchase states
│   ├── AfterpayMode.cs                   # post-payment policy
│   ├── ShopItemModel.cs                  # catalog record
│   ├── ShopOperation.cs                  # runtime purchase model
│   ├── ShopOperations.cs                 # IGameData: journal + indexes
│   ├── ShopTransactionEvent.cs           # journal event
│   └── Logics/
│       ├── PaymentLogic.cs               # abstract: charge / refund
│       ├── DeliveryLogic.cs              # abstract: delivery
│       ├── ConfirmationLogic.cs          # abstract: intent confirmation
│       ├── DeliveryReservation.cs        # joint delivery-check reservation
│       ├── BundleDelivery.cs             # bundle: several goods per purchase
│       └── Payments/
│           └── FreeLogic.cs              # zero price
├── InventoryBridge/                      # behind USING_VORTEX_ITEMS
│   ├── TradingInventory.cs               # "which inventory is trading" event
│   ├── InventoryRequest.cs               # inventory request packet
│   ├── AddToInventoryDelivery.cs         # item delivery into the inventory
│   └── PayWithItemsPayment.cs            # payment with currency-items
├── UIBridge/
│   ├── UIConfirmation.cs                 # confirmation through a UIProvider window
│   └── UIConfirmationHandler.cs          # buttons and data of the confirmation window
├── Presets/
│   ├── ShopItemPreset.cs                 # item preset
│   └── ShopSettings.cs                   # ICoreAsset: AfterpayMode
├── DefineSettings/
│   └── SdkSettings.Shop.cs               # USING_VORTEX_SHOP toggle
└── ru.vortex.sdk.shopsystem.asmdef
```
