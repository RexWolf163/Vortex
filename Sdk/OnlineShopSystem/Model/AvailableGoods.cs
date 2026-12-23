using System;

namespace Vortex.Sdk.OnlineShopSystem.Model
{
    /// <summary>
    /// Доступное к получению по одному товару: сколько применений ещё не потрачено — купленных или открытых
    /// настройкой товара. Хватает ли сейчас места и идёт ли игровая сессия, не говорит. Неизменяемо.
    /// </summary>
    public sealed class AvailableGoods
    {
        /// <param name="itemGuid">Guid товара каталога</param>
        /// <param name="count">Число применений, не меньше 1</param>
        /// <exception cref="ArgumentException">Guid товара пуст</exception>
        /// <exception cref="ArgumentOutOfRangeException">Число меньше 1</exception>
        internal AvailableGoods(string itemGuid, int count)
        {
            if (string.IsNullOrEmpty(itemGuid))
                throw new ArgumentException("Доступное к получению без guid товара.", nameof(itemGuid));
            if (count < 1)
                throw new ArgumentOutOfRangeException(nameof(count), count,
                    $"Доступное к получению по товару «{itemGuid}»: число применений меньше 1.");

            ItemGuid = itemGuid;
            Count = count;
        }

        /// <summary>Guid товара каталога</summary>
        public string ItemGuid { get; }

        /// <summary>Число применений, не меньше 1</summary>
        public int Count { get; }
    }
}
