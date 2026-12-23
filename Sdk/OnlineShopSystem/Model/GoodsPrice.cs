using System;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Цена товара на площадке: товар и готовая строка для показа. Товар без цены в список цен не попадает.
    /// Неизменяема.
    /// </summary>
    public sealed class GoodsPrice
    {
        /// <param name="itemGuid">Guid товара каталога</param>
        /// <param name="formatted">Строка цены от площадки</param>
        /// <exception cref="ArgumentException">Guid товара или строка цены пусты</exception>
        public GoodsPrice(string itemGuid, string formatted)
        {
            if (string.IsNullOrEmpty(itemGuid))
                throw new ArgumentException("Цена без guid товара.", nameof(itemGuid));
            if (string.IsNullOrEmpty(formatted))
                throw new ArgumentException($"Цена товара «{itemGuid}» — пустая строка.", nameof(formatted));

            ItemGuid = itemGuid;
            Formatted = formatted;
        }

        /// <summary>Guid товара каталога</summary>
        public string ItemGuid { get; }

        /// <summary>
        /// Строка цены, собранная площадкой по правилам региона («$12.99», «499 руб.»). Только для показа: не
        /// разбирать и не сравнивать
        /// </summary>
        public string Formatted { get; }
    }
}
