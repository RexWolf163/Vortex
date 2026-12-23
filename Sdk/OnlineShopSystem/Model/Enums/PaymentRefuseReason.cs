namespace Vortex.Sdk.OnlineShopSystem.Model.Enums
{
    /// <summary>
    /// Причина, по которой площадка не взяла деньги. Имена и значения не менять, новые — только в конец:
    /// показ обязан обрабатывать и незнакомое значение.
    /// </summary>
    public enum PaymentRefuseReason
    {
        /// <summary>Отказа не было; отказ с этим значением — ошибка</summary>
        None = 0,

        /// <summary>Игрок отменил оплату</summary>
        Cancelled = 1,

        /// <summary>Не хватает средств</summary>
        InsufficientFunds = 2,

        /// <summary>
        /// Страница оплаты не открылась: нет связи. Обрыв после запуска оплаты — не отказ, а
        /// <see cref="PaymentOutcome.NoResult"/>
        /// </summary>
        NoConnection = 3,

        /// <summary>Площадка этот товар сейчас не продаёт</summary>
        ItemUnavailable = 4,

        /// <summary>Другая причина или площадка её не назвала</summary>
        Other = 5
    }
}
