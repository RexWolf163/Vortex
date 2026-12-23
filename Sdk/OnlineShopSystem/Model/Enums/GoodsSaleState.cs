namespace Vortex.Sdk.OnlineShopSystem.Model.Enums
{
    /// <summary>
    /// Состояние карточки товара на витрине. Число — номер состояния в <c>UIStateSwitcher</c>: имена и значения не менять.
    /// </summary>
    internal enum GoodsSaleState
    {
        /// <summary>Не продаётся: нет цены, товар закрыт настройкой, снят с продажи или настроен с ошибкой</summary>
        NotForSale = 0,

        /// <summary>Продаётся</summary>
        ForSale = 1,

        /// <summary>Постоянный товар уже есть у игрока</summary>
        Owned = 2
    }
}
