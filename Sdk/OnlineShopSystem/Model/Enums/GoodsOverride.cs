namespace Vortex.Sdk.OnlineShopSystem.Model.Enums
{
    /// <summary>
    /// Доступность постоянного товара, заданная настройкой. Числа хранятся в ассетах: не менять.
    /// </summary>
    public enum GoodsOverride : byte
    {
        /// <summary>Не задана: решает оплата</summary>
        None = 0,

        /// <summary>Товар есть у игрока всегда, без оплаты</summary>
        AlwaysOwned = 1,

        /// <summary>Товара у игрока нет, даже оплаченного, и купить его нельзя</summary>
        AlwaysDenied = 2
    }
}
