using System;
using System.Collections.Generic;
using Vortex.BattleSystem.Examples.Squad.Model;
using Vortex.Sdk.InventorySystem.Controllers;
using Vortex.Sdk.ShopSystem.InventoryBridge;

namespace Vortex.BattleSystem.Examples.Squad.Controllers
{
    /// <summary>
    /// Цена эволюции: хватает ли предметов и списание. Инвентарь игрока берётся запросом <see cref="TradingInventory"/>
    /// на каждую операцию.
    /// </summary>
    internal static class StagePriceController
    {
        /// <summary>Хватает ли у игрока предметов на всю цену; ничего не меняет</summary>
        /// <param name="price">Цена; пустая — хватает всегда</param>
        /// <returns>false — не хватает или инвентаря нет: последнее — ошибка в лог</returns>
        internal static bool CanPay(IReadOnlyList<StagePrice> price)
        {
            if (price.Count == 0)
                return true;

            var inventory = TradingInventory.GetInventory();
            if (inventory == null)
            {
                SquadTools.Error("Цену эволюции не проверить: на запрос инвентаря игрока никто не ответил.");
                return false;
            }

            foreach (var (itemGuid, count) in Sum(price))
                if (inventory.CountOf(itemGuid) < count)
                    return false;
            return true;
        }

        /// <summary>Списать цену целиком; вызывается сразу после успешной <see cref="CanPay"/></summary>
        /// <param name="price">Цена</param>
        /// <exception cref="InvalidOperationException">Инвентарь отказал после проверки: проверка и списание
        /// разошлись</exception>
        internal static void Pay(IReadOnlyList<StagePrice> price)
        {
            if (price.Count == 0)
                return;

            var inventory = TradingInventory.GetInventory();
            foreach (var (itemGuid, count) in Sum(price))
                if (!inventory.RemoveCount(itemGuid, count))
                    throw new InvalidOperationException(
                        $"Инвентарь не списал предмет «{itemGuid}» ({count}), хотя проверка цены прошла.");
        }

        /// <summary>Количества по предметам: строки с одним предметом складываются</summary>
        private static Dictionary<string, long> Sum(IReadOnlyList<StagePrice> price)
        {
            var total = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var row in price)
            {
                total.TryGetValue(row.ItemGuid, out var count);
                total[row.ItemGuid] = count + row.Count;
            }

            return total;
        }
    }
}
