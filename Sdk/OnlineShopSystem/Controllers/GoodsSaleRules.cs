using Vortex.Sdk.OnlineShopSystem.Bus;
using Vortex.Sdk.OnlineShopSystem.Model;
using Vortex.Sdk.OnlineShopSystem.Model.Enums;

namespace Vortex.Sdk.OnlineShopSystem.Controllers
{
    /// <summary>
    /// Показывается ли товар на витрине и продаётся ли: одни правила для запуска покупки, витрины и карточки. Готовность
    /// площадки и идущую оплату не учитывает.
    /// </summary>
    internal static class GoodsSaleRules
    {
        /// <summary>
        /// Есть ли у товара место на витрине: не снят с продажи и настроен без ошибки. За запуск не меняется
        /// </summary>
        /// <param name="goods">Товар каталога</param>
        internal static bool IsOnShowcase(OnlineGoods goods) => GetShowcaseProblem(goods) == null;

        /// <summary>Состояние товара на витрине. Спрашивать при готовом модуле: до этого цен и прав нет</summary>
        /// <param name="goods">Товар каталога</param>
        /// <param name="reason">Почему не продаётся, для лога; <c>null</c> — продаётся</param>
        internal static GoodsSaleState GetState(OnlineGoods goods, out string reason)
        {
            if (goods is PermanentsGoods permanent)
            {
                if (permanent.OverrideMode == GoodsOverride.AlwaysDenied)
                {
                    reason = "товар закрыт настройкой";
                    return GoodsSaleState.NotForSale;
                }

                if (OnlineShopBus.IsOwned(goods.Guid))
                {
                    reason = "товар уже есть у игрока";
                    return GoodsSaleState.Owned;
                }
            }

            reason = GetShowcaseProblem(goods) ??
                     (OnlineShopBus.GetPrice(goods.Guid) == null ? "у товара нет цены" : null);
            return reason == null ? GoodsSaleState.ForSale : GoodsSaleState.NotForSale;
        }

        private static string GetShowcaseProblem(OnlineGoods goods) =>
            goods.HiddenInShowcase ? "товар снят с продажи"
            : OnlineShopBus.Catalog.IsBroken(goods.Guid) ? "товар настроен с ошибкой"
            : null;
    }
}
