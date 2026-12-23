using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Цены из последнего ответа площадки, по guid товара. Живут до выхода из игры. Не удалось узнать цены — прежние
    /// остаются: заменяет их только полученный список.
    /// </summary>
    internal sealed class GoodsPrices
    {
        private const string LogTag = "[OnlineShop]";

        private Dictionary<string, GoodsPrice> _prices = new();

        /// <summary>Цена товара; <c>null</c> — площадка её не дала или цен ещё не было</summary>
        /// <param name="itemGuid">Guid товара</param>
        internal GoodsPrice Find(string itemGuid) => _prices.TryGetValue(itemGuid, out var price) ? price : null;

        /// <summary>
        /// Заменить все цены полученным списком: товар, которого в нём нет, остаётся без цены. Вторая цена того же товара
        /// отбрасывается с ошибкой в лог
        /// </summary>
        /// <param name="prices">Список площадки</param>
        /// <exception cref="ArgumentNullException">Списка нет</exception>
        /// <exception cref="ArgumentException">Цена в списке не задана; прежние цены не тронуты</exception>
        internal void Replace(IReadOnlyList<GoodsPrice> prices)
        {
            if (prices == null)
                throw new ArgumentNullException(nameof(prices), "Цены: списка нет.");

            var next = new Dictionary<string, GoodsPrice>(prices.Count);
            for (var i = 0; i < prices.Count; i++)
            {
                var price = prices[i];
                if (price == null)
                    throw new ArgumentException($"Цены: запись №{i} не задана.", nameof(prices));
                if (!next.TryAdd(price.ItemGuid, price))
                    Debug.LogError($"{LogTag} Две цены товара «{price.ItemGuid}»: оставлена " +
                                   $"«{next[price.ItemGuid].Formatted}», отброшена «{price.Formatted}».");
            }

            _prices = next;
        }
    }
}
