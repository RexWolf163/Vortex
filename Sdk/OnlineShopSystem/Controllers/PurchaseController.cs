using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vortex.Core.AppSystem.Bus;
using Vortex.Core.SaveSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;
using Vortex.Sdk.OnlineShopSystem.Providers;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Покупка от запуска до итога, сверка при запуске и по просьбе игрока.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Право даёт только список оплаченного; ответ площадки решает, что увидит игрок и повторять ли запрос
    /// списка.</item>
    /// <item>Цены запрашиваются, только когда список оплаченного получен. Без цен ничего не продаётся, поэтому
    /// оплаченное раньше — до переустановки, на другом устройстве — нельзя купить второй раз.</item>
    /// <item>После каждого <c>await</c> проверяется остановка: остановленный контроллер ничего не пишет и не
    /// отмечает.</item>
    /// </list>
    /// </remarks>
    internal sealed class PurchaseController : IPurchaseController
    {
        private const string LogTag = "[OnlineShop]";

        private OnlineShopProvider _provider;
        private ProviderCalls _calls;
        private PaidListSync _sync;
        private PriceRequest _prices;

        /// <inheritdoc/>
        public PaymentWaiting LastPayment { get; private set; }

        private bool IsPaying => LastPayment is { Result: null };

        /// <summary>
        /// Запустить: подключение к площадке, первая сверка и цены идут отдельной задачей, вызывающий её не ждёт. Без
        /// провайдера покупки и сверка отклоняются
        /// </summary>
        /// <param name="provider">Провайдер; <c>null</c> — покупок за деньги нет</param>
        internal void Start(OnlineShopProvider provider)
        {
            if (provider == null)
                return;

            _provider = provider;
            _calls = new ProviderCalls(provider);
            _sync = new PaidListSync(provider, _calls);
            _prices = new PriceRequest(provider, _calls);
            provider.LogTakenIds();
            App.OnExit += StopCalls;
            ConnectAsync().Forget(Debug.LogException);
        }

        /// <inheritdoc/>
        public bool Buy(string itemGuid)
        {
            var refusal = GetRefusal(itemGuid);
            if (refusal != null)
            {
                Debug.LogWarning($"{LogTag} Покупка товара «{itemGuid}» не начата: {refusal}.");
                return false;
            }

            // Ожидание записано раньше вызова площадки: покупка, начатая из самого провайдера, получит отказ
            var payment = new PaymentWaiting(itemGuid);
            LastPayment = payment;
            OnlineShopBus.MarkPaymentChanged(payment);
            PayAsync(payment).Forget(Debug.LogException);
            return true;
        }

        /// <inheritdoc/>
        public bool RestorePurchases()
        {
            var refusal = GetRefusal();
            if (refusal != null)
            {
                Debug.LogWarning($"{LogTag} Сверка покупок не начата: {refusal}.");
                return false;
            }

            if (!_sync.IsRunning)
                RestoreAsync().Forget(Debug.LogException);
            return true;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            App.OnExit -= StopCalls;
            StopCalls();
        }

        private void StopCalls() => _calls?.Dispose();

        private string GetRefusal(string itemGuid)
        {
            var refusal = GetRefusal();
            if (refusal != null)
                return refusal;

            var goods = OnlineShopBus.Catalog.Find(itemGuid);
            if (goods == null)
                return "товара нет в каталоге";

            return GoodsSaleRules.GetState(goods, out var reason) == GoodsSaleState.ForSale ? null : reason;
        }

        private string GetRefusal()
        {
            if (!OnlineShopBus.IsReady)
                return "модуль не готов";
            if (_calls == null)
                return "провайдер площадки не задан";
            if (!_calls.IsReady)
                return "площадка не готова";
            return IsPaying ? $"оплата товара «{LastPayment.ItemGuid}» не закончена" : null;
        }

        // Кадр в начале: подключение не должно идти внутри загрузки приложения, даже если площадка начинает его синхронно
        private async UniTask ConnectAsync()
        {
            await UniTask.NextFrame();
            if (!await _calls.WaitReadyAsync())
                return;

            // Во время паузы список могла получить сверка по просьбе игрока — тогда повторять незачем
            for (var retry = 0; !_calls.IsStopped && !_sync.IsApplied; retry++)
            {
                await _sync.RunAsync();
                if (_calls.IsStopped || _sync.IsApplied)
                    break;

                if (retry >= _provider.RetryCount)
                {
                    Debug.LogWarning($"{LogTag} Список оплаченного не получен, товары не продаются до сверки по кнопке " +
                                     "«Восстановить покупки» или перезапуска игры.");
                    return;
                }

                await _calls.PauseAsync();
            }

            await RequestPricesAsync();
        }

        private async UniTask RestoreAsync()
        {
            await _sync.RunAsync();
            await RequestPricesAsync();
        }

        private async UniTask RequestPricesAsync()
        {
            if (!_calls.IsStopped && _sync.IsApplied)
                await _prices.RunAsync();
        }

        private async UniTask PayAsync(PaymentWaiting payment)
        {
            var answer = PaymentResult.NoResult();
            try
            {
                answer = await _calls.PayAsync(payment.ItemGuid);
                if (_calls.IsStopped)
                    return;

                payment.SetStage(PaymentWaitingStage.PaidList);
                OnlineShopBus.MarkPaymentChanged(payment);

                var result = await CheckPaidAsync(payment, answer);
                if (_calls.IsStopped)
                    return;

                Finish(payment, answer, result);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                // Без итога покупки были бы закрыты до перезапуска
                if (!_calls.IsStopped && payment.Result == null)
                    Finish(payment, answer, answer.Outcome == PaymentOutcome.Paid
                        ? PurchaseResult.Processing()
                        : PurchaseResult.NotConfirmed());
            }
        }

        /// <summary>Искать платёж в правах после новой сверки; «оплачено» — с повторами из настроек провайдера</summary>
        /// <returns>Итог; <c>null</c> — вызовы остановлены</returns>
        private async UniTask<PurchaseResult> CheckPaidAsync(PaymentWaiting payment, PaymentResult answer)
        {
            // Нужно, когда площадка не назвала id. Сверка, начатая до покупки, может принять старый платёж того же
            // расходника: он не должен сойти за новый, поэтому принятые id берутся после неё, прямо перед своей
            await _sync.WaitIdleAsync();
            var known = GetAcceptedIds();

            for (var retry = 0;; retry++)
            {
                var list = await _sync.RunAsync();
                if (_calls.IsStopped)
                    return null;

                if (IsAccepted(payment.ItemGuid, answer.PaymentId, known))
                    return PurchaseResult.Accepted();

                if (IsListed(payment.ItemGuid, answer.PaymentId, known, list))
                {
                    Debug.LogError($"{LogTag} Товар «{payment.ItemGuid}» оплачен, но право по платежу не записано; " +
                                   "причина — выше в логе.");
                    return PurchaseResult.Processing();
                }

                switch (answer.Outcome)
                {
                    case PaymentOutcome.Refused:
                        return PurchaseResult.Refused(answer.RefuseReason);
                    case PaymentOutcome.NoResult:
                        return PurchaseResult.NotConfirmed();
                }

                if (retry >= _provider.RetryCount)
                    return PurchaseResult.Processing();

                await _calls.PauseAsync();
                if (_calls.IsStopped)
                    return null;

                payment.SetRetryNumber(retry + 1);
                OnlineShopBus.MarkPaymentChanged(payment);
            }
        }

        // Площадка назвала id — ищется только он: другой новый платёж мог остаться от прошлой покупки
        private static bool IsAccepted(string itemGuid, string paymentId, HashSet<string> known)
        {
            var rights = GlobalSaveController.Get<GoodsRightsData>();
            if (paymentId != null)
                return rights.FindItemGuid(paymentId) == itemGuid;

            if (!rights.Payments.TryGetValue(itemGuid, out var payments))
                return false;

            foreach (var id in payments)
                if (!known.Contains(id))
                    return true;

            return false;
        }

        private static bool IsListed(string itemGuid, string paymentId, HashSet<string> known,
            ProviderAnswer<PaidRecord> list)
        {
            if (!list.HasAnswer)
                return false;

            foreach (var record in list.Items)
                if (paymentId != null
                        ? record.PaymentId == paymentId
                        : record.ItemGuid == itemGuid && !known.Contains(record.PaymentId))
                    return true;

            return false;
        }

        private static void Finish(PaymentWaiting payment, PaymentResult answer, PurchaseResult result)
        {
            payment.SetResult(result);
            OnlineShopBus.MarkPaymentChanged(payment);
            Debug.Log($"{LogTag} Покупка товара «{payment.ItemGuid}» закончена: {result.Outcome}, причина отказа — " +
                      $"{result.RefuseReason}, ответ площадки — {answer.Outcome}, платёж — «{answer.PaymentId ?? "не назван"}».");
        }

        private static HashSet<string> GetAcceptedIds()
        {
            var ids = new HashSet<string>();
            foreach (var payments in GlobalSaveController.Get<GoodsRightsData>().Payments.Values)
                ids.UnionWith(payments);
            return ids;
        }
    }
}
