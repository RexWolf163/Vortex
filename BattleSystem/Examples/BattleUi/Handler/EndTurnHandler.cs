using Vortex.BattleSystem.Examples.BattleUi.Controllers;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Vortex.BattleSystem.Examples.BattleUi.Handler
{
    /// <summary>
    /// Кнопка «Передать ход» вне меню действий: <see cref="EndTurn"/> назначается в вёрстке
    /// </summary>
    public class EndTurnHandler : MonoBehaviour
    {
        /// <summary>
        /// Передать ход. Ввод игрока закрыт (<see cref="PlayerChoiceController.IsInputOpen"/>) — ничего
        /// </summary>
        [Button]
        public void EndTurn() => PlayerChoiceController.EndTurn();
    }
}
