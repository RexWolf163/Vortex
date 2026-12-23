namespace Vortex.Sdk.OnlineShopSystem.Model.Enums
{
    /// <summary>
    /// Сколько применений каждого товара из запроса получить. Одно применение выдаёт все компоненты товара разом.
    /// </summary>
    /// <remarks>
    /// Имена и значения не менять, новые — только в конец: значение хранится в вёрстке.
    /// </remarks>
    public enum ReceiveAmount
    {
        /// <summary>По одному применению каждого товара</summary>
        One = 0,

        /// <summary>Все доступные применения каждого товара</summary>
        All = 1
    }
}
