namespace Vortex.Sdk.OnlineShopSystem.Model.Enums
{
    /// <summary>
    /// Состояние модуля для переключателя в вёрстке: чего ждёт идущая оплата или чем кончилась последняя. Итог держится до
    /// следующей начатой покупки.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Число — номер состояния в <c>UIStateSwitcher</c>. Имена и значения не менять, новые — только в конец.</item>
    /// <item>Готов ли модуль и куплен ли товар, состояние не говорит. После <see cref="Processing"/> товар может прийти со
    /// сверкой, а состояние останется прежним.</item>
    /// </list>
    /// </remarks>
    public enum OnlineShopState
    {
        /// <summary>Покупок в этом запуске не было</summary>
        Idle = 0,

        /// <summary>Оплата идёт: ждёт ответа площадки</summary>
        Platform = 1,

        /// <summary>Оплата идёт: ждёт списка оплаченного</summary>
        PaidList = 2,

        /// <summary>Платёж принят</summary>
        Accepted = 3,

        /// <summary>Оплата обрабатывается: деньги списаны, права ещё нет</summary>
        Processing = 4,

        /// <summary>Покупка не подтверждена</summary>
        NotConfirmed = 5,

        /// <summary>Площадка отказала; причина — в итоге оплаты</summary>
        Refused = 6
    }
}
