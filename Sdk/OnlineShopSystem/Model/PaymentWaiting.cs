using System;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Ход одной оплаты и её итог: товар, чего ждёт оплата, номер повтора, чем кончилась. На каждую покупку — новый
    /// экземпляр.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Меняет данные только ведущий покупку. Сам экземпляр об изменениях не сообщает: для этого есть событие шины
    /// модуля.</item>
    /// <item>Итог записывается один раз; после него экземпляр не меняется, остальное остаётся последним.</item>
    /// </list>
    /// </remarks>
    public sealed class PaymentWaiting
    {
        /// <param name="itemGuid">Guid покупаемого товара</param>
        /// <exception cref="ArgumentException">Guid пустой</exception>
        internal PaymentWaiting(string itemGuid)
        {
            if (string.IsNullOrEmpty(itemGuid))
                throw new ArgumentException("Ожидание оплаты: guid товара пуст.", nameof(itemGuid));

            ItemGuid = itemGuid;
        }

        /// <summary>Guid покупаемого товара</summary>
        public string ItemGuid { get; }

        /// <summary>Чего ждёт оплата; начинается с ответа площадки</summary>
        public PaymentWaitingStage Stage { get; internal set; }

        /// <summary>Сколько повторных запросов списка оплаченного начато; 0 — повторов не было</summary>
        public int RetryNumber { get; internal set; }

        /// <summary>Итог покупки; <c>null</c> — оплата ещё идёт</summary>
        public PurchaseResult Result { get; internal set; }

        /// <summary>
        /// Состояние для переключателя: чего ждёт оплата, а после итога — чем кончилась. <see cref="OnlineShopState.Idle"/>
        /// у оплаты не бывает
        /// </summary>
        public OnlineShopState State => Result == null ? GetState(Stage) : GetState(Result.Outcome);

        private static OnlineShopState GetState(PaymentWaitingStage stage) => stage switch
        {
            PaymentWaitingStage.Platform => OnlineShopState.Platform,
            PaymentWaitingStage.PaidList => OnlineShopState.PaidList,
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, "Ожидание оплаты: неизвестный этап.")
        };

        private static OnlineShopState GetState(PurchaseOutcome outcome) => outcome switch
        {
            PurchaseOutcome.Accepted => OnlineShopState.Accepted,
            PurchaseOutcome.Processing => OnlineShopState.Processing,
            PurchaseOutcome.NotConfirmed => OnlineShopState.NotConfirmed,
            PurchaseOutcome.Refused => OnlineShopState.Refused,
            _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Ожидание оплаты: неизвестный итог.")
        };
    }
}
