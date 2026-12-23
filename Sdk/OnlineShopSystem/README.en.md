# OnlineShopSystem

Vortex framework Sdk package: real-money purchases through the store of a given edition (Steam, an app store, your own server). The module starts a payment, grants and revokes rights to goods based on the store's list of paid items, keeps those rights in the global storage, and delivers the contents of goods through `ShopSystem` logics. A store is plugged in as a provider selected in the settings asset.

## Purpose

- A catalog with two kinds of goods: permanent (`PermanentsGoods`) and consumable (`ConsumeGoods`)
- A purchase from the click to the outcome, including waiting for the store and repeating the paid-list request
- Rights to goods kept outside save slots: they survive a new game, a load and a restart
- Checking rights against the store at launch and on "Restore purchases": picks up what was bought outside the game, revokes what was refunded
- Receiving the contents of goods into the current game — at once, by a button or automatically, tracking what has been delivered and written to a save
- Access to permanent goods without payment: an edition setting and a separate editor-only setting
- Ready-made views and handlers for layout: showcase, card, unreceived goods, state switchers
- A test store for the editor

Out of scope:

- Purchases for in-game currency — `ShopSystem`
- Talking to a particular store — a subclass of `OnlineShopProvider`
- Confirmation, waiting and result windows — layout driven by `OnlineShopState`
- Verifying that payments are genuine — the provider and its server

## Dependencies

| Dependency | Purpose |
|------------|---------|
| `ru.vortex.sdk.shopsystem` | `DeliveryLogic`, `ShopBus.CanDeliver` / `Deliver` — the contents of goods and their delivery |
| `ru.vortex.sdk.game.core` | `GameController` — game session and requested save |
| `ru.vortex.save` | `GlobalSaveController` — storage of rights, `SaveController` — the moment a save is written |
| `ru.vortex.database` | Checking that the items used by goods exist in the database |
| `ru.vortex.apploader` | `Loader` — the catalog is filled during loading |
| `ru.vortex.app` | `App.OnExit` — stops requests on exit |
| `ru.vortex.system`, `ru.vortex.extensions`, `ru.vortex.extenums` | `IDataStorage`, `IntData`, `Crypto`, `SwitcherState` |
| `ru.vortex.unity.app` | `TimeController` — events are sent once per frame |
| `ru.vortex.unity.ui.misc` | `Pool`, `UIComponent`, `UIStateSwitcher` |
| `ru.vortex.unity.editortools` | Inspector attributes |
| `ru.vortex.unity.CoreAssetsSystem` | `ICoreAsset` — settings asset auto-creation |
| `ru.vortex.unity.datatests.selfcheck` | `ISelfCheck` — self-check of goods, settings and cards |
| UniTask | Asynchronous provider operations |
| Sirenix Odin Inspector | Logic and provider pickers, inspector hints |

Assembly: `ru.vortex.sdk.onlineshopsystem`. Enabled by the `onlineShopSdk` switch in the `SdkSettings` asset (symbol `USING_VORTEX_ONLINE_SHOP`); it compiles only together with the shop (`shopSdk`). `SdkSettings` is swapped per edition, so set the switch in every variant.

> ⚠️ **Do not disable the package or the shop in an edition that has already had purchases.** Without them the rights module does not exist, and the very first write of the global storage erases the player's rights. If an edition has no purchases, keep the package enabled and leave the `provider` field empty.

## Quick start

1. Enable `shopSdk` and `onlineShopSdk` in `SdkSettings`.
2. Make sure `GlobalSaveController` has a driver assigned in `DriverConfig`: the module does not start without the global storage.
3. Open the `Resources/Settings/OnlineShopSettings` asset. It is created automatically; if it is missing — `Tools → Vortex → Debug → Check Core Assets`.
4. Create goods: `Assets → Create → Vortex → Online Shop → Permanent Goods` or `Consumable Goods`, in any `Resources` folder.
5. In the settings, select the edition provider (`provider`) and the test one (`testProvider`); in the edition provider's table, list the goods and their ids in the store.
6. Assemble the showcase from the ready-made components (see [Layout](#layout)).
7. Run `Tools → Vortex → Tests → Self Checks`.

## Goods

| Kind | Behaviour |
|------|-----------|
| `PermanentsGoods` | Bought once and owned until the store refunds the money. Its components can be received at most `usesLimit` times across all games and slots |
| `ConsumeGoods` | Bought any number of times. Each payment lets the player receive the components once |

| Field | Purpose |
|-------|---------|
| `guid` | Goods identifier. Player rights and the provider table refer to it. Created together with the asset |
| `Name`, `description`, `icon` | Display. One second after `Name` is typed, the asset file gets the same name without punctuation |
| `components` | `ShopSystem` delivery logics (`DeliveryLogic`), delivered together. A consumable needs at least one; a permanent item may have none — then only ownership matters |
| `hiddenInShowcase` | Withdraw from sale. Rights and receiving of what has already been bought remain |
| `usesLimit` | Permanent goods only: how many times in total the components can be received |
| `overrideMode` | Permanent goods only: access in this edition, stronger than payment |
| `editorOwned` | Permanent goods only: the player owns the goods in the editor; the field does not exist in a build |

**A copied asset keeps the guid of the original.** If the copy is to become new goods, press "Новый guid" (New guid) in it: with two identical guids the catalog does not load and the module does not start.

**Goods that have been sold** must not be deleted, nor have their guid or kind changed — buyers would lose their rights. To stop selling, enable `hiddenInShowcase`.

Misconfigured goods (a consumable without components, a missing logic, a bundle that is empty or nested in itself, an item that is not selected or not in the database) stay in the catalog but are not shown, sold or delivered. The reason is an error in the log during loading. What has already been bought is not lost: it can be received once the asset is fixed.

### Does the player own the goods

There is one answer — `OnlineShopBus.IsOwned`. The checks run in order, until the first answer:

1. `overrideMode`: `AlwaysOwned` — yes, `AlwaysDenied` — no, even if paid.
2. In the editor: `editorOwned` is on — yes.
3. There is an accepted payment.

Goods opened by a setting cannot be bought: the player already has them. Change `overrideMode` and `editorOwned` before starting the game: the module does not report changes made while it is running.

### Editions

Goods and settings depend on the edition, so they are separate assets rather than `Database` records. `AssetSwapSystem` swaps them:

- variants are copies of the asset in an `Editor` folder, outside `Resources`;
- a variant has the same guid and kind as the original;
- the file name is the same: the swap uses it to find the pair. A variant file is not renamed after `Name`. If the original has been renamed, rename its variants too;
- a swap replaces the whole asset, including `testProvider` and `editorOwned`.

The order of goods in the catalog and on the showcase follows the file name.

## Usage

### Check ownership

```csharp
private void OnEnable()
{
    OnlineShopBus.OnRightsChanged += Refresh;
    Refresh();
}

private void OnDisable() => OnlineShopBus.OnRightsChanged -= Refresh;

private void Refresh() => dlcContent.SetActive(OnlineShopBus.IsOwned(goodsGuid));
```

Until the module is ready (`IsReady`), `IsOwned` returns `false`, meaning "not known yet". When the module becomes ready, `OnRightsChanged` fires once, so the subscription above is enough. For layout without code there are `GoodsGateHandler` and `GoodsAnyGateHandler`.

### Buy

```csharp
// false — the purchase has not started: no events will follow, the reason is a warning in the log
public void OnBuyClicked() => OnlineShopBus.Buy(goodsGuid);

private void OnPaymentChanged(PaymentWaiting payment)
{
    if (payment.Result == null)
        return; // still running

    switch (payment.Result.Outcome)
    {
        case PurchaseOutcome.Accepted:     ShowThanks();                             break;
        case PurchaseOutcome.Processing:   ShowProcessing();                         break;
        case PurchaseOutcome.Refused:      ShowRefused(payment.Result.RefuseReason); break;
        case PurchaseOutcome.NotConfirmed: ShowNotConfirmed();                       break;
    }
}
```

`OnPaymentChanged` fires for every stage of a payment. Take the goods and the outcome from the argument: by then `LastPayment` may already refer to the next purchase. Show an unfamiliar refusal reason as a generic one.

Call `Buy` directly from the button click: on the web a payment window can only be opened that way.

### Receive the contents

```csharp
OnlineShopBus.Receive(new[] { goodsGuid }, ReceiveAmount.One); // one use of the goods
OnlineShopBus.ReceiveAll();                                    // everything available
```

Both operations return how many uses were delivered. If it is fewer than requested, the reason is in the log. For layout there is `GoodsReceiveHandler`.

## Architecture

```
OnlineGoods (Resources) ──► catalog ◄── OnlineShopLoader (loader stage)
                               │              │ separate task, from the next frame
                               ▼              ▼
  UI ──► OnlineShopBus ──► purchase and check ──► OnlineShopProvider ──► store
              │                │
              │                ▼ list of paid items
              │        GoodsRightsData ◄──► GlobalSaveController
              │                │
              └──────► receiving ──► ShopBus.Deliver ──► GameController.RequestSave
```

### Launch

The loader stage waits for the global storage and the database, fills the catalog, reads the rights and hands control to the next system right away. Connecting to the store, the check and the prices run as a separate task: **online requests do not delay game loading**.

1. The module is ready (`IsReady`): ownership and available uses are already known from the global storage, no connection needed.
2. The store is ready: the list of paid items is requested and the rights are checked against it.
3. The list has been received: prices are requested. Nothing is sold before prices arrive, so something bought earlier, for example before a reinstall, cannot be paid for twice.

### Purchase

```
Buy ──► Platform ──store answer or waiting limit──► PaidList
                                                       │ fresh list of paid items
        ┌──────────────────────────────────────────────┤
        │ payment listed, right written                 │ payment not listed
        ▼                                               ▼
     Accepted                    store refused ──► Refused
                                 no answer ──────► NotConfirmed
                                 "paid" ──► repeated requests ──► Processing
```

Only the list of paid items grants a right, not the answer to the payment. After any answer the module requests the list again. If the store said "paid" but the payment is not listed, the request is repeated according to the provider settings. When the repeats run out the outcome is `Processing`: the goods arrive with the next check.

While a payment has no outcome, another one cannot be started, and a check requested by the button is refused as well. Waiting cannot be interrupted from code: it is bounded by the provider limits. The layout may let the player leave the window earlier — the purchase finishes in the background.

### Rights and the check

- A new payment in the list — the right is added.
- Permanent goods are missing from a received list although they are in the provider table — the right is revoked. Contents already delivered stay with the player, and so does the use counter: buying again does not let the player receive the same thing once more.
- No answer — rights do not change.
- An accepted payment for a consumable stays accepted even after a refund.
- A payment is confirmed in the store only once the right has been written to disk.

### Receiving

One use delivers all components of the goods together. Before delivery, room is checked for all components at once: if there is not enough, nothing is delivered.

After delivery the module asks for a save (`GameController.RequestSave`); the save itself is written by the subscriber of `GameController.OnRequestedSave` (see the `Sdk/Core` README). The counter of spent uses grows only when a save has been written: requested, manual or automatic. Loading a save made before receiving gives the unwritten use back — the goods can be received again.

Receiving is possible only while the game is running or paused.

## Layout

| Component | Where | What it does |
|-----------|-------|--------------|
| `GoodsShowcaseView` | Showcase, with a `Pool` | One card per catalog item, except hidden and misconfigured ones |
| `GoodsCardView` | `Pool` item prefab | Name, description, icon, price, "Buy" button, goods state |
| `AvailableGoodsView` | List of unreceived goods, with a `Pool` | One card per item that can be received |
| `AvailableGoodsCardView` | `Pool` item prefab | Name, icon, number of available uses |
| `GoodsReceiveHandler` | A card or any object | Receiving: the `Receive` method for a button, or on its own (`isAutomatic`) |
| `OnlineShopStateHandler` | Purchase window | A switcher driven by `OnlineShopState` |
| `RestorePurchasesHandler` | Button | The `Restore` method — "Restore purchases" |
| `AvailableCountHandler` | Counter | An `IntData` source: how many uses are waiting to be received |
| `GoodsGateHandler` | Any object | `SwitcherState.On` if the player owns the selected permanent item |
| `GoodsAnyGateHandler` | Any object | `SwitcherState.On` if the player owns at least one permanent item |

Layout requirements:

- turn localization off on the `UIComponent` that shows the price and on the one that shows the number of uses, otherwise the finished string is sent for translation as a key;
- disable the "Buy" buttons in the `Platform` and `PaidList` states: a card does not know about another card's purchase, and `Buy` is refused at that time.

**Automatic receiving** (`isAutomatic`) runs when the handler is enabled, when more uses become available, on a new game and on a load. With `usesLimit` above 1 and the `One` mode, every time the handler is enabled it spends one use. If there was not enough room, the handler waits for the next such event: it does not learn that room has been freed.

### States for switchers

`OnlineShopState` is the progress of the last purchase. The outcome is kept until the next one.

| State | № | Meaning |
|-------|---|---------|
| `Idle` | 0 | No purchases in this launch |
| `Platform` | 1 | Waiting for the store's answer |
| `PaidList` | 2 | Waiting for the list of paid items |
| `Accepted` | 3 | The payment is accepted |
| `Processing` | 4 | Money has been taken, the right has not arrived yet |
| `NotConfirmed` | 5 | The purchase is not confirmed |
| `Refused` | 6 | The store refused |

Card states (`GoodsCardView`): `NotForSale` (0) — not sold, `ForSale` (1) — sold, `Owned` (2) — the player already has it. Until prices arrive, goods for sale are shown as `NotForSale`.

## Settings

`OnlineShopSettings`:

| Field | Purpose |
|-------|---------|
| `provider` | The store of the edition. Empty — no real-money purchases, which is not an error |
| `testProvider` | Editor only. When set, it works **instead of** `provider`. Clear it to try the real store in the editor |

Fields shared by all providers:

| Field | Default | Purpose |
|-------|---------|---------|
| `goods` | — | The "goods → id in the store" table. Goods missing from the table are not sold in this edition |
| `waitLimit` | 600 s | How long to wait for the payment result |
| `requestLimit` | 30 s | How long to wait for an answer to other requests |
| `retryCount` | 5 | How many times to repeat a request that did not bring the needed answer |
| `retryPause` | 3 s | Pause between repeats |

Time is real: pausing the game does not stop it.

**Changing an id in the store.** Goods are sold by the first row that mentions them. To change the id, put the new one in the first row and keep the old one as a separate row below: old payments are recognized by it.

## Providers

| Provider | Where | What it does |
|----------|-------|--------------|
| `TestOnlineShopProvider` | This package, editor only | A payment with a chosen outcome, delay, lost connection, refund. Purchases are kept in the project's `EditorPrefs` |
| `SteamDlcProvider` | `Vortex/Steam/SteamExtensions/OnlineShop` | Ownership of Steam DLC. Does not sell from the game |

### Your own provider

A subclass of `OnlineShopProvider` in a separate assembly:

```csharp
[Serializable]
public sealed class MyStoreProvider : OnlineShopProvider
{
    public override bool IsReady => MyStore.IsConnected;

    public override UniTask WaitReadyAsync(CancellationToken token) =>
        UniTask.WaitUntil(() => IsReady, cancellationToken: token);

    public override async UniTask<PaymentResult> PayAsync(string itemGuid, CancellationToken stopWaiting)
    {
        var platformId = FindPlatformId(itemGuid);
        if (platformId == null)
            return PaymentResult.Refused(PaymentRefuseReason.ItemUnavailable);

        var answer = await MyStore.Pay(platformId, stopWaiting);
        return answer.IsPaid ? PaymentResult.Paid(answer.PaymentId)
            : answer.IsCancelled ? PaymentResult.Refused(PaymentRefuseReason.Cancelled)
            : PaymentResult.NoResult(); // doubt is not a refusal
    }

    public override async UniTask<ProviderAnswer<PaidRecord>> GetPaidAsync(CancellationToken token)
    {
        var purchases = await MyStore.GetPurchases(token);
        if (purchases == null)
            return ProviderAnswer<PaidRecord>.NoAnswer; // not an empty list: that would revoke rights

        var records = new List<PaidRecord>();
        foreach (var purchase in purchases)
        {
            var itemGuid = FindItemGuid(purchase.ItemId);
            records.Add(itemGuid == null
                ? PaidRecord.Unrecognized(purchase.PaymentId)
                : PaidRecord.Recognized(purchase.PaymentId, itemGuid));
        }

        return ProviderAnswer<PaidRecord>.Received(records);
    }

    public override async UniTask ConfirmDeliveryAsync(string paymentId, GoodsKind kind, CancellationToken token)
    {
        switch (kind)
        {
            case GoodsKind.Permanent:  await MyStore.Acknowledge(paymentId, token); break;
            case GoodsKind.Consumable: await MyStore.Consume(paymentId, token);     break;
            default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown goods kind.");
        }
    }

    public override async UniTask<ProviderAnswer<GoodsPrice>> GetPricesAsync(CancellationToken token)
    {
        var prices = new List<GoodsPrice>();
        foreach (var entry in GetGoods())
        {
            var price = await MyStore.GetPrice(entry.PlatformId, token);
            if (price == null)
                return ProviderAnswer<GoodsPrice>.NoAnswer;
            prices.Add(new GoodsPrice(entry.ItemGuid, price));
        }

        return ProviderAnswer<GoodsPrice>.Received(prices);
    }
}
```

Main rules (the full list is in the XML documentation of `OnlineShopProvider`):

1. **`[Serializable]` on every class**; `[MovedFrom]` when renaming or moving it.
2. **The class always compiles**; only method bodies go under the store's symbol. If the class is missing from the build, the asset loses its provider.
3. **The list of paid items is complete.** Permanent goods stay in it until refunded. No connection, no sign-in or partial data — `NoAnswer`, not an empty list.
4. **A payment id is permanent** and unique per paid unit. It is not derived from the goods guid or the table.
5. **A payment for goods outside the table** is returned through `Unrecognized`, not skipped.
6. **A refusal only when the store definitely took no money.** Any doubt — `NoResult`.
7. **A payment is closed only in `ConfirmDeliveryAsync`**; turn auto-completion off in the store's SDK. A repeated call is harmless. Permanent goods are never consumed.
8. **An expected failure is a return value.** The module treats an exception as an implementation error and logs it.

A provider adds its own table rules by overriding `SelfCheck` (under `UNITY_EDITOR`).

## Testing in the editor

- **The whole purchase.** Select `TestOnlineShopProvider` in `testProvider`, fill in its table and scenario. The "Вернуть деньги за всё" (Refund everything) button clears the list of payments; rights are revoked at the next check.
- **Ownership without a purchase.** `editorOwned` on the goods. Such goods cannot be bought in the editor: turn the field off to test a purchase.
- **Self-check.** Issues are shown under the fields of goods and settings; the full run is `Tools → Vortex → Tests → Self Checks`. It covers the guid, folder, variant pair, goods contents, provider table, missing classes and price localization.

## Contract

### Input

- A `GlobalSaveController` driver in `DriverConfig`
- The `OnlineShopSettings` asset in `Resources/Settings`
- Goods in `Resources` folders, outside `Editor` folders
- A `GameController.OnRequestedSave` subscriber that writes the save; a ready-made one is `AutoSaveWriter` in the `UIs/SaveLoad` package. Without it, what has been received waits for a manual save or an autosave
- For `AddToInventoryDelivery` in goods — a `TradingInventory` responder (see the `ShopSystem` README)

### Output

- `OnlineShopBus` — operations, state, events
- `GoodsRightsData` — a global storage module, key `Vortex.OnlineShop`

### Guarantees

- Events fire once per frame, at its end, and never from inside a bus operation. Order: prices, rights, available uses, payment
- The outcome of every started purchase arrives in `OnPaymentChanged`, unless the application is closed first
- One payment counts once
- A failure of one item, subscriber or delivery logic is logged and does not affect the others
- If the module fails to start, the game keeps loading, just without purchases

### Limitations

- **One store per edition and one payment at a time.**
- **No quantity:** `Buy` purchases a single unit.
- **A purchase made outside the game shows up after a check:** at launch or on "Restore purchases".
- **Prices are requested once per launch.**
- **What has been delivered is not taken back:** a refund ends ownership but does not remove items.
- **The set of components is not atomic.** If a logic refuses halfway through, whatever was delivered before stays with the player, the use is not counted, and a retry delivers those components again.
- **Resetting the global storage** erases rights and counters. Rights to permanent goods come back with a check, and their contents can be received anew. Unreceived consumables already closed in the store do not come back.

## Edge cases

| Situation | Behaviour |
|-----------|-----------|
| Launch without a connection | Ownership and receiving work from the stored rights. Sales are closed |
| The store is ready but the paid list never arrived after all repeats | A warning in the log; sales are closed until "Restore purchases" or a restart |
| Prices never arrived after all repeats | A warning in the log; sales are closed until the next check |
| The provider threw an exception while connecting | An error in the log; no more connection attempts until a restart |
| `Buy` while the module or the store is not ready, another payment is running, or the goods have no price | `false`, a warning in the log, no events |
| `IsOwned` for a consumable or unknown goods | `false` and an error in the log |
| An empty guid in an operation or a query | `ArgumentException` |
| An operation before the module starts | `InvalidOperationException`; reads return empty results |
| Two goods with the same guid | The module does not start, an error in the log |
| Goods without a guid | Skipped, an error in the log |
| The game is closed in the middle of a payment | The check picks the payment up at the next launch |
| A right to goods no longer in the catalog | Kept, an error in the log |
| `Receive` from inside a delivery logic | Refused, an error in the log |

## API Reference

```csharp
// ── State ─────────────────────────────────────────────────────────────────
bool                          OnlineShopBus.IsReady;      // rights and catalog are loaded; no connection required
IReadOnlyList<OnlineGoods>    OnlineShopBus.Goods;        // the whole catalog, hidden and misconfigured included
IReadOnlyList<AvailableGoods> OnlineShopBus.Available;    // what can be received: goods and number of uses
PaymentWaiting                OnlineShopBus.LastPayment;  // the last payment; Result == null — still running
OnlineShopState               OnlineShopBus.State;        // the same, for a switcher

OnlineGoods OnlineShopBus.GetGoods(string itemGuid);      // null — not in the catalog
GoodsPrice  OnlineShopBus.GetPrice(string itemGuid);      // null — no price
bool        OnlineShopBus.IsOwned(string itemGuid);       // permanent goods only

// ── Operations ────────────────────────────────────────────────────────────
bool OnlineShopBus.Buy(string itemGuid);                  // false — not started, the reason is in the log
bool OnlineShopBus.RestorePurchases();                    // true — a check is running
int  OnlineShopBus.Receive(IReadOnlyList<string> itemGuids, ReceiveAmount amount);
int  OnlineShopBus.ReceiveAll();                          // how many uses were delivered

// ── Events (the subscriber unsubscribes itself) ───────────────────────────
event Action                 OnlineShopBus.OnRightsChanged;    // set of purchases; also once on readiness
event Action                 OnlineShopBus.OnAvailableChanged; // available uses, both ways; also once on readiness
event Action                 OnlineShopBus.OnPricesChanged;
event Action<PaymentWaiting> OnlineShopBus.OnPaymentChanged;   // stage, repeat or outcome
```

An event means "re-read the state": whoever subscribes later reads it on their own. Receiving raises `OnAvailableChanged` too, so receiving one use on every event means receiving everything.

## File structure

```
OnlineShopSystem/
├── Bus/
│   └── OnlineShopBus.cs                  # the single access point
├── Bootstrap/
│   └── OnlineShopLoader.cs               # self-start and loader stage
├── Controllers/
│   ├── PurchaseController.cs             # purchase, first check, check by button
│   ├── PaidListSync.cs                   # rights checked against the paid list
│   ├── PriceRequest.cs                   # price request
│   ├── ProviderCalls.cs                  # provider calls: limits, stopping
│   ├── ReceiveController(.Receive).cs    # ownership, available uses, receiving
│   ├── GoodsRightsController.cs          # writer of rights
│   ├── GoodsRightsRules.cs               # ownership, available count, revocation
│   ├── GoodsSaleRules.cs                 # showcase and sale
│   ├── UnsavedUsesController.cs          # uses not yet written to a save
│   ├── PaymentWaitingController.cs       # writer of payment progress
│   ├── AnnouncedPayments.cs              # has the set of payments changed
│   ├── ReceiveSession.cs                 # is the game running
│   ├── IPurchaseController.cs            # purchase contract for the bus
│   └── IReceiveController.cs             # receiving contract for the bus
├── Model/
│   ├── OnlineGoods.cs                    # goods: common part; PermanentsGoods, ConsumeGoods — kinds
│   ├── OnlineGoodsRules.cs               # goods validity
│   ├── GoodsCatalog.cs, GoodsPrices.cs   # catalog and prices
│   ├── GoodsRightsData.cs                # rights in the global storage
│   ├── PaymentWaiting.cs                 # payment progress; PurchaseResult — its outcome
│   ├── PaidRecord.cs, GoodsPrice.cs,     # provider answers
│   │   PaymentResult.cs, ProviderAnswer.cs
│   └── Enums/
├── Providers/
│   ├── OnlineShopProvider.cs             # store contract
│   └── TestOnlineShopProvider.cs         # store for the editor
├── Presets/
│   ├── OnlineShopSettings.cs             # ICoreAsset: providers
│   └── …                                 # editor checks and goods lookup
├── Handlers/                             # receiving, check, switchers, counter
├── Views/                                # showcase, unreceived goods, cards
├── DefineSettings/
│   └── SdkSettings.OnlineShop.cs         # USING_VORTEX_ONLINE_SHOP switch
└── ru.vortex.sdk.onlineshopsystem.asmdef
```
