using UnityEngine;
using Vortex.BattleSystem.Examples.BattleUi.Config;

namespace Vortex.BattleSystem.Examples.BattleUi.View
{
    /// <summary>
    /// Место окна под поле боя: создаёт в себе префаб из настроек (<see cref="BattleSystemBattleUiSettings.View"/>).
    /// Данные боя поле берёт у шины боя само
    /// </summary>
    public class BattleViewContainer : MonoBehaviour
    {
        private void Start() => Instantiate(BattleSystemBattleUiSettings.Load().View, transform);
    }
}
