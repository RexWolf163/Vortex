using System;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Итог покупки для игрока: исход и причина отказа. Появляется, когда ожидание оплаты закончено; товар знает само
    /// ожидание. Неизменяем.
    /// </summary>
    public sealed class PurchaseResult
    {
        private PurchaseResult(PurchaseOutcome outcome, PaymentRefuseReason refuseReason)
        {
            Outcome = outcome;
            RefuseReason = refuseReason;
        }

        /// <summary>Чем кончилась покупка</summary>
        public PurchaseOutcome Outcome { get; }

        /// <summary>Причина отказа площадки; <see cref="PaymentRefuseReason.None"/> — отказа не было</summary>
        public PaymentRefuseReason RefuseReason { get; }

        /// <summary>Покупка не подтверждена</summary>
        internal static PurchaseResult NotConfirmed() => new(PurchaseOutcome.NotConfirmed, PaymentRefuseReason.None);

        /// <summary>Платёж принят</summary>
        internal static PurchaseResult Accepted() => new(PurchaseOutcome.Accepted, PaymentRefuseReason.None);

        /// <summary>Оплата обрабатывается</summary>
        internal static PurchaseResult Processing() => new(PurchaseOutcome.Processing, PaymentRefuseReason.None);

        /// <summary>Отказ площадки</summary>
        /// <param name="reason">Причина из ответа площадки</param>
        /// <exception cref="ArgumentException">Причины нет</exception>
        internal static PurchaseResult Refused(PaymentRefuseReason reason) =>
            reason == PaymentRefuseReason.None
                ? throw new ArgumentException("Итог покупки: отказ без причины.", nameof(reason))
                : new PurchaseResult(PurchaseOutcome.Refused, reason);
    }
}
