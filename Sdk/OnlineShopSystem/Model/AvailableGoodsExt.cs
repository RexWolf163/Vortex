using System.Collections.Generic;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Чтение списка доступного к получению.
    /// </summary>
    internal static class AvailableGoodsExt
    {
        /// <summary>Сколько применений товара в списке; 0 — товара в нём нет</summary>
        /// <param name="available">Список доступного</param>
        /// <param name="itemGuid">Guid товара</param>
        internal static int CountOf(this IReadOnlyList<AvailableGoods> available, string itemGuid)
        {
            foreach (var goods in available)
                if (goods.ItemGuid == itemGuid)
                    return goods.Count;

            return 0;
        }
    }
}
