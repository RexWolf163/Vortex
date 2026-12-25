using UnityEngine;
using Vortex.BattleSystem.Examples.AbilityLogics.Inventory.Controllers;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;

namespace Vortex.BattleSystem.Examples.AbilityLogics.Inventory.Bootstrap
{
    /// <summary>
    /// Самозапуск на сессию: переносит расход боя в инвентарь игрока, когда законченный бой сохраняется.
    /// </summary>
    /// <remarks>
    /// Перенос — на входе в «сохранение», вместе с переносом итога в персонажей: после выключения расширений у боя уже
    /// нет. Бой, закрытый иначе («начать заново», выход из игры, загрузка сохранения), расход отбрасывает вместе с собой.
    /// </remarks>
    internal static class BattleInventorySession
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            BattleBus.OnStateChanged -= OnStateChanged;
            BattleBus.OnStateChanged += OnStateChanged;
        }

        private static void OnStateChanged(BattleState previous, BattleState next)
        {
            if (next == BattleState.Saving)
                BattleInventoryController.Transfer();
        }
    }
}
