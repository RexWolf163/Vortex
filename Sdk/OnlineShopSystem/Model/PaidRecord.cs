using System;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Строка списка оплаченного: одна запись — одна оплаченная покупка. Возвращённых и ещё не завершённых
    /// платежей в списке нет. Неизменяема.
    /// </summary>
    public sealed class PaidRecord
    {
        private PaidRecord(string paymentId, string itemGuid)
        {
            if (string.IsNullOrEmpty(paymentId))
                throw new ArgumentException("Запись об оплате без id платежа.", nameof(paymentId));

            PaymentId = paymentId;
            ItemGuid = itemGuid;
        }

        /// <summary>
        /// Id платежа: свой у каждой записи, не меняется от запроса к запросу и не зависит от таблицы товаров провайдера
        /// </summary>
        public string PaymentId { get; }

        /// <summary>Guid товара каталога; <c>null</c> — товар не опознан</summary>
        public string ItemGuid { get; }

        /// <summary>
        /// Провайдер опознал товар: его id на площадке есть в таблице товаров провайдера. Есть ли такой товар в каталоге,
        /// запись не знает
        /// </summary>
        public bool IsRecognized => ItemGuid != null;

        /// <summary>Платёж за товар из таблицы провайдера</summary>
        /// <param name="paymentId">Id платежа</param>
        /// <param name="itemGuid">Guid товара каталога</param>
        /// <exception cref="ArgumentException">Id платежа или guid товара пуст</exception>
        public static PaidRecord Recognized(string paymentId, string itemGuid) =>
            string.IsNullOrEmpty(itemGuid)
                ? throw new ArgumentException($"Запись об оплате «{paymentId}» без guid товара.", nameof(itemGuid))
                : new PaidRecord(paymentId, itemGuid);

        /// <summary>
        /// Платёж за товар, которого в таблице провайдера нет. Скрывать такой платёж нельзя: товар мог быть куплен до
        /// правки таблицы, и без записи право на него отзовётся
        /// </summary>
        /// <param name="paymentId">Id платежа</param>
        /// <exception cref="ArgumentException">Id платежа пуст</exception>
        public static PaidRecord Unrecognized(string paymentId) => new(paymentId, null);
    }
}
