namespace Vortex.Sdk.OnlineShopSystem.Model.Enums
{
    /// <summary>
    /// Какой товар получает хэндлер получения. Числа хранятся в вёрстке: не менять.
    /// </summary>
    public enum ReceiveTarget
    {
        /// <summary>Товар, выбранный в инспекторе</summary>
        Selected = 0,

        /// <summary>Товар карточки, на которой стоит хэндлер</summary>
        FromCard = 1,

        /// <summary>Все доступные к получению товары</summary>
        AllAvailable = 2
    }
}
