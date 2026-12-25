using System.Collections.Generic;
using Vortex.BattleSystem.Examples.AbilityLogics.Inventory.Model;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.Sdk.InventorySystem.Controllers;
using Vortex.Sdk.ShopSystem.InventoryBridge;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Inventory.Controllers
{
    /// <summary>
    /// Правила локального инвентаря боя (<see cref="BattleInventory"/>): сколько предметов доступно, расход в бою и
    /// перенос расхода в настоящий инвентарь игрока.
    /// </summary>
    /// <remarks>Вызывать, пока бой загружен: в «выключен» у боя расширений нет, и запрос бросит исключение.</remarks>
    internal static class BattleInventoryController
    {
        private static BattleInventory Local => BattleBus.Data.GetExtension<BattleInventory>();

        /// <summary>Доступно в бою: запас в инвентаре игрока без потраченного в этом бою</summary>
        /// <param name="itemGuid">Идентификатор пресета предмета</param>
        /// <returns>Количество; инвентаря нет — 0 и ошибка в лог</returns>
        internal static long CountOf(string itemGuid)
        {
            var inventory = TradingInventory.GetInventory();
            if (inventory != null)
                return inventory.CountOf(itemGuid) - Local.Spent.GetValueOrDefault(itemGuid);
            AbilityLogicsTools.Error("Инвентарь боя: на запрос инвентаря игрока никто не ответил — предметов нет.");
            return 0;
        }

        /// <summary>Потратить в бою. Настоящий инвентарь не меняется</summary>
        /// <param name="itemGuid">Идентификатор пресета предмета</param>
        /// <param name="amount">Сколько единиц</param>
        /// <returns>Потрачено; доступно меньше — <c>false</c>, расход прежний</returns>
        internal static bool Spend(string itemGuid, long amount)
        {
            if (CountOf(itemGuid) < amount)
                return false;
            var spent = Local.Spent;
            spent[itemGuid] = spent.GetValueOrDefault(itemGuid) + amount;
            return true;
        }

        /// <summary>
        /// Перенести расход в инвентарь игрока и обнулить его. Предмета в инвентаре уже меньше, чем потрачено, — он
        /// остаётся как есть, ошибка в лог
        /// </summary>
        internal static void Transfer()
        {
            var spent = Local.Spent;
            if (spent.Count == 0)
                return;

            var inventory = TradingInventory.GetInventory();
            foreach (var (itemGuid, amount) in spent)
                if (inventory == null || !inventory.RemoveCount(itemGuid, amount))
                    AbilityLogicsTools.Error(
                        $"Инвентарь боя: расход предмета «{itemGuid}» ({amount}) не перенесён — инвентаря игрока нет " +
                        "или предмета в нём уже меньше.");
            spent.Clear();
        }
    }
}
