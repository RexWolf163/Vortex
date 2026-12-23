namespace Vortex.Sdk.OnlineShopSystem.Model.Enums
{
    /// <summary>
    /// Чего ждёт оплата. Значения «ожидания нет» здесь нет: идёт ли оплата, говорит итог ожидания
    /// (<see cref="PaymentWaiting.Result"/>); после итога этап остаётся последним.
    /// Имена и значения не менять, новые — только в конец.
    /// </summary>
    public enum PaymentWaitingStage
    {
        /// <summary>Ответа площадки: с него начинается каждая оплата</summary>
        Platform = 0,

        /// <summary>Списка оплаченного</summary>
        PaidList = 1
    }
}
