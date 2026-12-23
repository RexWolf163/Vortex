using System;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Ответ провайдера на запуск оплаты: исход, причина отказа и id платежа, если площадка его назвала.
    /// Значение по умолчанию намеренно означает «нет результата» без id.
    /// </summary>
    public readonly struct PaymentResult
    {
        private PaymentResult(PaymentOutcome outcome, PaymentRefuseReason refuseReason, string paymentId)
        {
            if (paymentId is { Length: 0 })
                throw new ArgumentException("Ответ на оплату: id платежа пуст. Площадка его не назвала — null.",
                    nameof(paymentId));

            Outcome = outcome;
            RefuseReason = refuseReason;
            PaymentId = paymentId;
        }

        /// <summary>Чем закончился запуск оплаты</summary>
        public PaymentOutcome Outcome { get; }

        /// <summary>Причина отказа; <see cref="PaymentRefuseReason.None"/> — отказа не было</summary>
        public PaymentRefuseReason RefuseReason { get; }

        /// <summary>
        /// Id платежа — тот же, что придёт в списке оплаченного (<see cref="PaidRecord.PaymentId"/>);
        /// <c>null</c> — площадка его не назвала
        /// </summary>
        public string PaymentId { get; }

        /// <summary>Оплата прошла</summary>
        /// <param name="paymentId">Id платежа; <c>null</c> — площадка его не назвала</param>
        /// <exception cref="ArgumentException">Id — пустая строка</exception>
        public static PaymentResult Paid(string paymentId = null) =>
            new(PaymentOutcome.Paid, PaymentRefuseReason.None, paymentId);

        /// <summary>Отказ: площадка точно сообщила, что денег не взяла</summary>
        /// <param name="reason">Причина; площадка её не назвала — <see cref="PaymentRefuseReason.Other"/></param>
        /// <param name="paymentId">Id платежа; <c>null</c> — площадка его не назвала</param>
        /// <exception cref="ArgumentException">Причины нет, она вне перечисления, или id — пустая строка</exception>
        public static PaymentResult Refused(PaymentRefuseReason reason, string paymentId = null) =>
            reason != PaymentRefuseReason.None && Enum.IsDefined(typeof(PaymentRefuseReason), reason)
                ? new PaymentResult(PaymentOutcome.Refused, reason, paymentId)
                : throw new ArgumentException($"Ответ на оплату: отказ с недопустимой причиной «{reason}».",
                    nameof(reason));

        /// <summary>
        /// Нет результата: вышло время, ожидание остановлено, связь оборвалась после запуска оплаты или платёж отложен
        /// </summary>
        /// <param name="paymentId">Id платежа; <c>null</c> — площадка его не назвала</param>
        /// <exception cref="ArgumentException">Id — пустая строка</exception>
        public static PaymentResult NoResult(string paymentId = null) =>
            new(PaymentOutcome.NoResult, PaymentRefuseReason.None, paymentId);
    }
}
