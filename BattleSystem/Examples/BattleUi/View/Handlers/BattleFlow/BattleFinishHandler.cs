using UnityEngine;
using Vortex.BattleSystem.Examples.Battle.Bus;
using Vortex.BattleSystem.Examples.Battle.Model.Enums;

namespace Vortex.BattleSystem.Examples.BattleUi.View.Handlers.BattleFlow
{
    /// <summary>
    /// Досрочное завершение боя — команды для кнопок и UnityEvent (на кнопки — через <c>SetActionComponent</c>):
    /// <see cref="Win"/> — победа, <see cref="Fail"/> — поражение. Окно итогов откроется как после обычного конца боя.
    /// Бой не идёт — ничего
    /// </summary>
    public class BattleFinishHandler : MonoBehaviour
    {
        /// <summary>
        /// Завершить идущий бой победой
        /// </summary>
        public void Win() => Finish(BattleSides.Player);

        /// <summary>
        /// Завершить идущий бой поражением
        /// </summary>
        public void Fail() => Finish(BattleSides.Enemy);

        private static void Finish(int winner)
        {
            if (BattleBus.Data.State == BattleState.Battle)
                BattleBus.Finish(winner);
        }
    }
}
