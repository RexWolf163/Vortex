#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using Vortex.Core.Extensions.LogicExtensions;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;

namespace Vortex.Sdk.OnlineShopSystem.Providers
{
    /// <summary>
    /// Площадка для редактора: ответ на оплату выбирается в ассете, денег нет. В сборку класс не попадает.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Купленное хранится в <c>EditorPrefs</c> этого проекта и переживает перезапуск игры и редактора.</item>
    /// <item>Платёж помнит id товара на площадке, а не guid: сменить id в таблице — значит увидеть прежний платёж
    /// неопознанным, как на настоящей площадке.</item>
    /// <item>Подтверждённый расходник из списка пропадает, постоянный товар остаётся.</item>
    /// </list>
    /// </remarks>
    [Serializable]
    internal sealed class TestOnlineShopProvider : OnlineShopProvider
    {
        private const string LogTag = "[OnlineShop][Test]";

        [SerializeField, InfoBox("$GetScenarioNote")]
        private Scenario scenario = Scenario.Paid;

        [SerializeField, ShowIf(nameof(scenario), Scenario.Refused)]
        private PaymentRefuseReason refuseReason = PaymentRefuseReason.Cancelled;

        [SerializeField, Min(0f), Tooltip("Через сколько секунд площадка отвечает.")]
        private float answerDelay = 1f;

        [SerializeField, Min(0), Tooltip("Сколько запросов списка новый платёж в нём не виден.")]
        private int hiddenRequests;

        [SerializeField, Tooltip("В id нового платежа есть недопустимый символ: модуль такой платёж не примет.")]
        private bool brokenPaymentId;

        [SerializeField, Tooltip("На список оплаченного и цены площадка отвечает «ответа нет».")]
        private bool noConnection;

        [SerializeField, Tooltip("Цена каждого товара. Пусто — цен на площадке нет, ничего не продаётся.")]
        private string price = "0.99 $";

        private static string StorageKey => $"Vortex.OnlineShop.Test.{PlayerSettings.productGUID}";

        /// <inheritdoc/>
        public override bool IsReady => true;

        /// <inheritdoc/>
        public override UniTask WaitReadyAsync(CancellationToken token) => UniTask.CompletedTask;

        /// <inheritdoc/>
        public override async UniTask<PaymentResult> PayAsync(string itemGuid, CancellationToken stopWaiting)
        {
            var platformId = FindPlatformId(itemGuid);
            if (platformId == null)
                return PaymentResult.Refused(PaymentRefuseReason.ItemUnavailable);

            await DelayAsync(stopWaiting);
            if (scenario == Scenario.Refused)
                return PaymentResult.Refused(refuseReason);

            string paymentId = null;
            if (scenario != Scenario.SilentUnpaid)
                paymentId = AddPayment(platformId);

            switch (scenario)
            {
                case Scenario.Paid:
                    return PaymentResult.Paid(paymentId);
                case Scenario.PaidWithoutId:
                    return PaymentResult.Paid();
                case Scenario.SilentPaid:
                case Scenario.SilentUnpaid:
                    await UniTask.WaitUntilCanceled(stopWaiting);
                    return PaymentResult.NoResult();
                default:
                    throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Неизвестный сценарий.");
            }
        }

        /// <inheritdoc/>
        public override async UniTask<ProviderAnswer<PaidRecord>> GetPaidAsync(CancellationToken token)
        {
            await DelayAsync(token);
            if (noConnection)
                return ProviderAnswer<PaidRecord>.NoAnswer;

            var storage = Load();
            var records = new List<PaidRecord>();
            foreach (var payment in storage.payments)
            {
                if (payment.hiddenRequests > 0)
                {
                    payment.hiddenRequests--;
                    continue;
                }

                var itemGuid = FindItemGuid(payment.platformId);
                records.Add(itemGuid == null
                    ? PaidRecord.Unrecognized(payment.id)
                    : PaidRecord.Recognized(payment.id, itemGuid));
            }

            Save(storage);
            return ProviderAnswer<PaidRecord>.Received(records);
        }

        /// <inheritdoc/>
        public override async UniTask ConfirmDeliveryAsync(string paymentId, GoodsKind kind, CancellationToken token)
        {
            await DelayAsync(token);
            switch (kind)
            {
                case GoodsKind.Permanent:
                    break;
                case GoodsKind.Consumable:
                    var storage = Load();
                    storage.payments.RemoveAll(payment => payment.id == paymentId);
                    Save(storage);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "Неизвестный вид товара.");
            }

            Debug.Log($"{LogTag} Платёж «{paymentId}» закрыт, вид — {kind}.");
        }

        /// <inheritdoc/>
        public override async UniTask<ProviderAnswer<GoodsPrice>> GetPricesAsync(CancellationToken token)
        {
            await DelayAsync(token);
            if (noConnection)
                return ProviderAnswer<GoodsPrice>.NoAnswer;

            var prices = new List<GoodsPrice>();
            if (!string.IsNullOrEmpty(price))
                foreach (var entry in GetGoods())
                    prices.Add(new GoodsPrice(entry.ItemGuid, price));
            return ProviderAnswer<GoodsPrice>.Received(prices);
        }

        private UniTask DelayAsync(CancellationToken token) =>
            UniTask.Delay(TimeSpan.FromSeconds(answerDelay), DelayType.Realtime, cancellationToken: token);

        private string AddPayment(string platformId)
        {
            var id = Crypto.GetNewGuid();
            if (brokenPaymentId)
                id += '\u0001';

            var storage = Load();
            storage.payments.Add(new Payment { id = id, platformId = platformId, hiddenRequests = hiddenRequests });
            Save(storage);
            return id;
        }

        private static Storage Load() =>
            JsonUtility.FromJson<Storage>(EditorPrefs.GetString(StorageKey, string.Empty)) ?? new Storage();

        private static void Save(Storage storage) => EditorPrefs.SetString(StorageKey, JsonUtility.ToJson(storage));

        [Button("Вернуть деньги за всё")]
        [Tooltip("Список оплаченного становится пустым. Постоянные товары модуль отзовёт при следующей сверке, принятые " +
                 "расходники останутся.")]
        private void RefundAll() => EditorPrefs.DeleteKey(StorageKey);

        private string GetScenarioNote() => scenario switch
        {
            Scenario.Paid => "Оплата проходит, площадка называет id платежа.",
            Scenario.PaidWithoutId => "Оплата проходит, id платежа площадка не называет.",
            Scenario.Refused => "Площадка отказывает, деньги не взяты.",
            Scenario.SilentPaid => "Деньги взяты, но площадка не отвечает до предела ожидания.",
            Scenario.SilentUnpaid => "Площадка не отвечает до предела ожидания, деньги не взяты.",
            _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Неизвестный сценарий.")
        };

        /// <summary>Чем кончается оплата. Числа хранятся в ассете: не менять</summary>
        private enum Scenario
        {
            Paid = 0,
            PaidWithoutId = 1,
            Refused = 2,
            SilentPaid = 3,
            SilentUnpaid = 4
        }

        [Serializable]
        private sealed class Storage
        {
            public List<Payment> payments = new();
        }

        [Serializable]
        private sealed class Payment
        {
            public string id;
            public string platformId;
            public int hiddenRequests;
        }
    }
}
#endif
